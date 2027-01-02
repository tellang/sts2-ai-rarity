# AI Rarity

[한국어](README.ko.md) | [English](README.md) | [简体中文](README.zh.md)

The more often an AI picks a card, the rarer this mod makes it look. The same card can change tier from act to act. Relics get an outline in their tier color. It doesn't replace any art, so your card art mods still work.

**[Subscribe on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3867713608)**

![Before, AI pick rate, after](workshop/previews/02-compare.jpg)

## Tiers by act

![Cards changing tier from act to act](docs/acts-eng.gif)

The AI drafts differently in each act. It takes Second Wind 4% of the time in Act 1 and 52% in Act 3, while Unrelenting drops from 77% to 21%. When you reach the next act, your cards change to match. 282 of the 480 character cards have a different tier in at least one act.

## Upgrades

![Cards that become S when upgraded](docs/upgrade.gif)

When an upgrade takes a card to S, the frame disappears and the art fills the card. In Act 2, Demon Form goes from A to S and Buffer from B to S. At a campfire you see both versions side by side before you confirm.

![Upgrading at a campfire](docs/smith.gif)

## Why I made it

An AI that wins 92% of its Ascension 10 runs drafts differently from people. Players take Stone Armor 19% of the time but the AI takes it 81% of the time. Accuracy goes the other way: 37% for players, 1% for the AI.

I wanted to know what the AI rates highly without looking up stats at every card reward, so I put its pick rate on the card as if it were rarity.

## Tiers

![Cards from S to F](docs/tiers.jpg)

| Tier | AI pick rate | Card |
| --- | --- | --- |
| S | 70% or more | Full art without a frame, rainbow foil |
| A | 50% or more | Gold name, gold foil |
| B | 30% or more | Purple name, light foil |
| C | 15% or more | Unchanged |
| D | 5% or more | Yellowed, like an old photo |
| F | Under 5% | Black and white, worn edges |

Tiers show in rewards, the shop, your deck, your hand and the compendium.

## Card art mods

If another mod changes a card's art, the effects go on top of the new art. All screenshots on this page use the default art. Cards that another mod already turned into full art keep their layout.

Tested with: [Skin Changer](https://steamcommunity.com/sharedfiles/filedetails/?id=3787302680), [SilentCardAnimerRework](https://steamcommunity.com/sharedfiles/filedetails/?id=3747583717), [IroncladFemPortraits](https://steamcommunity.com/sharedfiles/filedetails/?id=3779055290), [RegentFemPortraits](https://steamcommunity.com/sharedfiles/filedetails/?id=3747751411), [NecrobinderCardPortraits](https://steamcommunity.com/sharedfiles/filedetails/?id=3749627968), [Mechaneko Defect card art](https://steamcommunity.com/sharedfiles/filedetails/?id=3857096269)

## Adjusting S card art

![Adjusting the art of an S card](docs/adjust-eng.gif)

S cards show the middle of the art, cropped to the card. If that cuts off the character, open the card up close and press "Adjust art". Drag to move the art, and scroll or use the slider to zoom up to 2x. Each card keeps its own position, and "Reset" clears it.

## Data

![Tiers before and after upgrading](docs/upgrade-tiers.jpg)

- AI: [SpireNet v2.2](https://github.com/YuuLuo/spirenet) by YuuLuo
- Runs: 1,000 per character at Ascension 10, from the stats in [AI Decision Tutor](https://github.com/zyf072/Spire2_AIAdvisor) by zyf072
- Pick rate: how often the AI took the card when a card reward offered it
- Acts: pick rates are counted separately for each act. Outside a run, the compendium uses the rate for the whole run
- Upgrades: cards that players upgrade first at campfires go up one or two tiers when upgraded
- Colorless cards: pick rates from another AI, [AlphaDefect](https://github.com/hmty-CHEN/AlphaDefect-Public) by hmty-CHEN

Player numbers are Ascension 10 stats from [Spire Codex](https://spire-codex.com).

## Relics

![Relic tier colors](workshop/previews/05-relics.jpg)

The AI takes nearly every relic it is offered, so pick rate says little about them. Most relics use player stats from Spire Codex instead. With Ancient relics you pick one of several, so those use AlphaDefect's pick rates. Relics with too few records for your character use another character's tier. D relics turn yellow and F relics turn black and white. Starting relics have no tier.

## Settings

![Settings screen](workshop/previews/07-settings.jpg)

Open Mod Configuration (BaseLib) in the game settings. You can turn off cards or relics, and switch full art, foil, fading and animation one by one. The settings are in English, Korean and Simplified Chinese.

## Notes

- Tiers are averages over many runs. They do not look at your current deck.
- Cards from other mods, and cards offered fewer than 50 times, keep their normal look.
- Only the look changes. Card numbers and game rules stay the same.

## Install

Subscribe to [AI Rarity](https://steamcommunity.com/sharedfiles/filedetails/?id=3867713608) and [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) on the Workshop.

- Game version 0.115.0 or later (currently the public-beta branch)
- BaseLib 3.4.10 or later

### Manual install

If you can't use the Workshop, install from the zip file.

1. Download the zip from [Releases](https://github.com/tellang/sts2-ai-rarity/releases/latest) and unzip it.
2. Close the game and copy the `AiTier` folder into the game's `mods` folder. On Windows, `install.bat` does this for you (its messages are in Korean).
3. Install BaseLib too if you don't have it.

If you switch to the Workshop version later, delete `mods/AiTier` first.

## Build

You need the .NET 9 SDK, the game and BaseLib. Put the folders with the game DLLs and `BaseLib.dll` in `src/local.props`.

```xml
<Project>
  <PropertyGroup>
    <GameData>C:\Steam\steamapps\common\Slay the Spire 2\data_sts2_windows_x86_64</GameData>
    <BaseLib>C:\Steam\steamapps\workshop\content\2868840\3737335127</BaseLib>
  </PropertyGroup>
</Project>
```

```
dotnet build src -c Release
```

## Update the tier table

Clone [AlphaDefect-Public](https://github.com/hmty-CHEN/AlphaDefect-Public), then run this to rebuild `src/tiers.json`.

```
python3 tools/make_tiers.py <AlphaDefect-Public folder>
```

## Issues and pull requests

Report bugs in [Issues](https://github.com/tellang/sts2-ai-rarity/issues) with your game version, other mods and a screenshot. Pull requests are welcome.

## License

The code is under the [MIT license](LICENSE). Data sources and their licenses are in [THIRD_PARTY.txt](THIRD_PARTY.txt). Slay the Spire 2 belongs to Mega Crit, and this mod is not affiliated with them.
