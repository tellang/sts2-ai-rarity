"""Build src/tiers.json from AI pick records and player stats.

Usage: python3 tools/make_tiers.py <clone of https://github.com/hmty-CHEN/AlphaDefect-Public>

Cards: SpireNet v2.2 pick rates (data/spirenet), with the same cut-offs as AI Decision Tutor.
Colorless cards and Ancient relics: AlphaDefect pick rates.
Other relics: Spire Codex player tiers, because the AI takes nearly every relic it is offered.
Each card gets four letters: act 1, act 2, act 3, whole run.
Upgrades: the top 10% of a character's campfire upgrades by Elo (data/upgrades_*.json) rise two tiers, the top 40% one.
"""
import collections
import gzip
import json
import sys
from pathlib import Path

LEAST_OFFERS = 50
LEAST_UPGRADES = 100
UPGRADE_STEPS = ((0.9, 2), (0.6, 1))
TIERS = ((0.7, "S"), (0.5, "A"), (0.3, "B"), (0.15, "C"), (0.05, "D"), (0, "F"))
here = Path(__file__).parents[1]
root = Path(sys.argv[1])
with gzip.open(here / "data/spirenet/card-picks-v1.json.gz") as file:
    spirenet = {character["id"]: character for character in json.load(file)["characters"]}
stats = json.loads((root / "paper/data/choice_stats.json").read_text())
later = json.loads((root / "paper/data/choices_v0113_raw.json").read_text())


def lines(name):
    with gzip.open(root / f"data/evaluation/routine_eval_{name}.jsonl.gz", "rt") as file:
        return [json.loads(line) for line in file]


records = {
    "IRONCLAD": later["ironclad"], "FOOL": later["fool"], "NECROBINDER": later["necro"],
    "REGENT": lines("regent"), "SILENT": lines("silent"), "DEFECT": lines("machineA_2026-10-29_to_11-03"),
}


def card_rates(character):
    total = collections.defaultdict(lambda: [0] * 6)
    for floor in spirenet[character]["floors"]:
        for card in floor["cards"]:
            total[card["id"]][floor["act"] - 1] += card["offered"]
            total[card["id"]][floor["act"] + 2] += card["picked"]
    return {name: acts for name, acts in total.items() if sum(acts[:3]) >= LEAST_OFFERS}


pools = {name for character in spirenet for name in card_rates(character)}


def tier(rate):
    return next(name for least, name in TIERS if rate >= least)


def rates(character, kind):
    first, *_, last = stats[character.capitalize()]["versions"]
    total = collections.defaultdict(lambda: [0] * 6)
    for record in records[character]:
        if first <= record["version"] <= last and record.get(kind):
            for name, acts in record[kind].items():
                total[name] = [old + new for old, new in zip(total[name], acts)]
    return {name: acts for name, acts in total.items() if name[0] != "_" and sum(acts[:3]) >= LEAST_OFFERS}


def by_act(acts):
    whole = tier(sum(acts[3:]) / sum(acts[:3]))
    return "".join(tier(acts[act + 3] / acts[act]) if acts[act] >= LEAST_OFFERS else whole for act in range(3)) + whole


def upgrades(character):
    rows = json.loads((here / f"data/upgrades_{character.lower()}.json").read_text())["rows"]
    rows = sorted((row["elo"], row["id"]) for row in rows if row["picks"] >= LEAST_UPGRADES)
    steps = {name: next((step for share, step in UPGRADE_STEPS if place / len(rows) >= share), 0) for place, (_, name) in enumerate(rows)}
    return {name: step for name, step in sorted(steps.items()) if step}


result = {"cards": {}, "upgrades": {}, "relics": {}, "offers": {}}
for character in records:
    # SpireNet records only character cards, so AlphaDefect fills in the rest.
    cards = {name: acts for name, acts in rates(character, "cards").items() if name not in pools} | card_rates(character)
    result["cards"][character] = {name: by_act(acts) for name, acts in sorted(cards.items())}
    result["offers"][character] = {name: sum(acts[:3]) for name, acts in sorted(cards.items())}
    result["upgrades"][character] = upgrades(character)
    file, = (root / "paper/data/codex").glob(f"relics_{character.lower()}_*.json")
    players = {row["id"]: row["tier"] for row in json.loads(file.read_text())["rows"] if row["tier"] and row["picks"] >= LEAST_OFFERS}
    ancient = {name: by_act(acts)[3] for name, acts in rates(character, "ancient").items()}
    result["relics"][character] = dict(sorted((players | ancient).items()))
    print(character, "cards", [collections.Counter(tiers[act] for tiers in result["cards"][character].values()) for act in range(3)], "relics", collections.Counter(result["relics"][character].values()),
          "ancient", len(ancient))
(here / "src/tiers.json").write_text(json.dumps(result, separators=(",", ":")))
