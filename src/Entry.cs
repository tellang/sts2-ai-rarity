using System.Linq;
using System.Reflection;
using System.Text.Json;
using BaseLib.Config;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;

namespace AiTier;

[ModInitializer("Init")]
public static class Entry
{
    public static void Init()
    {
        new Harmony("tellang.aitier").PatchAll(typeof(Entry).Assembly);
        SettingsText.Add();
        ModConfigRegistry.Register("AiTier", new Settings());
    }
}

public sealed record TierTable(
    Dictionary<string, Dictionary<string, string>> Cards,
    Dictionary<string, Dictionary<string, int>> Upgrades,
    Dictionary<string, Dictionary<string, string>> Relics,
    Dictionary<string, Dictionary<string, int>> Offers);

// tools/make_tiers.py writes the table.
public static class Tiers
{
    private const string Order = "FDCBAS";
    // A card has four letters: acts 1 to 3, then the whole run, which is used outside a run.
    private const int WholeRun = 3;
    private static readonly TierTable Table = Read();
    // A card with no record for this character uses the character that was offered it most.
    private static readonly Dictionary<string, string> MostOffered = Table.Offers
        .SelectMany(character => character.Value.Select(card => (Character: character.Key, Card: card.Key, Offered: card.Value)))
        .GroupBy(offer => offer.Card)
        .ToDictionary(offers => offers.Key, offers => offers.MaxBy(offer => offer.Offered).Character);

    public static string? Of(CardModel card) =>
        OfCard(card.Id.Entry, card.CurrentUpgradeLevel > 0, Character(), Run() is { } run ? Math.Clamp(run.CurrentActIndex, 0, WholeRun - 1) : WholeRun);

    public static string? OfCard(string id, bool upgraded, string? character, int act)
    {
        if (character == null || !Table.Cards.TryGetValue(character, out var cards) || !cards.ContainsKey(id))
            if (!MostOffered.TryGetValue(id, out character)) return null;
        int place = Order.IndexOf(Table.Cards[character][id][act]);
        if (upgraded) place += Table.Upgrades[character].GetValueOrDefault(id);
        return Order[Math.Min(place, Order.Length - 1)].ToString();
    }

    public static string? Of(RelicModel relic)
    {
        string id = relic.Id.Entry;
        if (Character() is { } character && Table.Relics.TryGetValue(character, out var relics)) return relics.GetValueOrDefault(id);
        return Table.Relics.Values.Select(all => all.GetValueOrDefault(id)).FirstOrDefault(tier => tier != null);
    }

    private static RunState? Run() => RunManager.Instance is { IsInProgress: true } manager ? manager.DebugOnlyGetState() : null;

    private static string? Character() => Run() is { } run ? LocalContext.GetMe(run)?.Character.Id.Entry : null;

    private static TierTable Read()
    {
        using var stream = typeof(Tiers).Assembly.GetManifestResourceStream("tiers.json")!;
        return JsonSerializer.Deserialize<TierTable>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }
}

public static class Look
{
    private const string FoilName = "AiTierFoil", PlateName = "AiTierPlate";

    // C keeps the game's own look. S is white because the rainbow shader multiplies it.
    private static readonly Dictionary<string, Color> Colors = new()
    {
        ["S"] = Godot.Colors.White, ["A"] = new("ffbf3f"), ["B"] = new("a970ff"), ["D"] = new("6f5d4c"), ["F"] = new("4a3f38"),
    };
    // The banner can be gold or light blue, so names are brighter and have a dark outline.
    private static readonly Color NameOutline = new("14100c");
    private static readonly Dictionary<string, Color> Names = new()
    {
        ["S"] = Godot.Colors.White, ["A"] = new("ffdf6b"), ["B"] = new("d9a8ff"), ["D"] = new("cfc8bd"), ["F"] = new("a39a8f"),
    };

    // For names and relic plates. Multiplying leaves the dark outline dark.
    private static readonly ShaderMaterial Rainbow = Material("""
        shader_type canvas_item;
        uniform float width = 260.0;
        uniform float motion = 1.0;
        varying float x;
        void vertex() { x = VERTEX.x; }
        void fragment() {
            vec3 hue = 0.62 + 0.38 * cos(6.28318 * (x / width - TIME * 0.18 * motion + vec3(0.0, 0.33, 0.67)));
            COLOR.rgb *= hue * 1.25;
        }
        """);

    private static readonly ShaderMaterial RainbowPlate = PlateMaterial();

    private static readonly Shader Foil = new()
    {
        Code = """
            shader_type canvas_item;
            render_mode blend_add;
            uniform float strength;
            uniform float rainbow;
            uniform float motion;
            uniform vec3 tint : source_color;
            float hash(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
            void fragment() {
                float slope = UV.x + UV.y * 0.55;
                vec3 hue = 0.5 + 0.5 * cos(6.28318 * (slope * 1.4 - TIME * 0.08 * motion + vec3(0.0, 0.33, 0.67)));
                float sweep = pow(0.5 + 0.5 * cos(6.28318 * (slope * 0.7 - TIME * 0.16 * motion - 0.45 * (1.0 - motion))), 14.0);
                vec2 at = UV * vec2(38.0, 28.0);
                vec2 cell = floor(at);
                float dot_size = 1.0 - smoothstep(0.1, 0.42, length(fract(at) - 0.5));
                float glitter = step(0.93, hash(cell)) * dot_size * pow(0.5 + 0.5 * sin(TIME * 2.2 + hash(cell + 7.0) * 6.28318), 6.0);
                COLOR = vec4(mix(tint, hue, rainbow) * strength * (0.22 + 0.55 * sweep + 1.1 * glitter * motion), 1.0);
            }
            """,
    };

    private static readonly Dictionary<string, ShaderMaterial> Foils = new()
    {
        ["S"] = FoilMaterial("S", 0.6f, 1f, 1f), ["A"] = FoilMaterial("A", 0.75f, 0f, 1f), ["B"] = FoilMaterial("B", 0.5f, 0f, 0f), ["F"] = Scratches(),
    };
    private static readonly ShaderMaterial Faded = Fade(0.55f, 0.85f), Worn = Fade(1f, 0.62f);
    private static readonly StringName Dressed = "AiTierDressed", FullArt = "AiTierFullArt", Fixed = "AiTierFixed";

    public static void SetMotion(bool on)
    {
        Rainbow.SetShaderParameter("motion", on ? 1f : 0f);
        RainbowPlate.SetShaderParameter("motion", on ? 1f : 0f);
        Foils["S"].SetShaderParameter("motion", on ? 1f : 0f);
        Foils["A"].SetShaderParameter("motion", on ? 1f : 0f);
    }

    private static readonly Dictionary<string, StyleBoxFlat> Plates = Colors.ToDictionary(color => color.Key, color => Plate(color.Key, color.Value));

    /// <summary>The settings preview shows a set tier, whatever the current run is.</summary>
    public static void FixTier(NCard card, string tier) => card.SetMeta(Fixed, tier);

    public static void Dress(NCard card, Face face)
    {
        string? tier = null;
        if (Settings.ShowCards && card.Visibility == ModelVisibility.Visible && card.Model != null)
            tier = card.HasMeta(Fixed) ? card.GetMeta(Fixed).AsString() : Tiers.Of(card.Model);
        if (tier == "C" || (tier is "D" or "F" && !Settings.WornLowTiers)) tier = null;
        if (card.HasMeta(Dressed) && card.GetMeta(Dressed).AsString() != tier) Undress(card, face);
        if (tier == null) return;
        card.SetMeta(Dressed, tier);

        // The game sets the name color again on every update.
        if (tier == "S") face.Title.Material = Rainbow;
        face.Title.AddThemeColorOverride("font_color", Names[tier]);
        face.Title.AddThemeColorOverride("font_outline_color", NameOutline);
        foreach (var portrait in new[] { face.Portrait, face.AncientPortrait })
        {
            SetFoil(portrait, tier is "D" or "F" || Settings.Foil ? tier : null);
            SetFade(portrait, tier);
        }
        if (tier is "D" or "F")
            face.Frame.SelfModulate = face.Banner.SelfModulate = face.PortraitBorder.SelfModulate = tier == "D" ? new Color(0.86f, 0.83f, 0.8f) : new Color(0.68f, 0.64f, 0.6f);

        if (tier == "S" && Settings.FullArt) SetFullArt(card, face, card.Model!);
        else if (card.HasMeta(FullArt)) UnsetFullArt(card, face);
    }

    /// <summary>Undoes only what this mod changed. Card nodes are pooled, and other mods change the same parts.</summary>
    public static void Undress(NCard card, Face face)
    {
        if (!card.HasMeta(Dressed)) return;
        card.RemoveMeta(Dressed);
        if (face.Title.Material == Rainbow) face.Title.Material = null;
        foreach (var portrait in new[] { face.Portrait, face.AncientPortrait })
        {
            SetFoil(portrait, null);
            SetFade(portrait, null);
        }
        face.Frame.SelfModulate = face.Banner.SelfModulate = face.PortraitBorder.SelfModulate = Godot.Colors.White;
        if (card.HasMeta(FullArt)) UnsetFullArt(card, face);
    }

    /// <summary>Uses the Ancient card layout, whose parts are already in every card node, hidden.</summary>
    private static void SetFullArt(NCard card, Face face, CardModel model)
    {
        // Leave cards that already have full art: Ancient cards and other art mods.
        if (model.Rarity == CardRarity.Ancient || (face.AncientPortrait.Visible && !card.HasMeta(FullArt))) return;
        card.SetMeta(FullArt, true);
        ShowFullArt(face, true);
        face.AncientBorder.Texture = model.AncientBorder;
        // CardModel.AncientTextBg throws for cards that are not Ancient.
        string type = model.Type is CardType.Attack or CardType.Power ? model.Type.ToString().ToLowerInvariant() : "skill";
        face.AncientTextBg.Texture = ResourceLoader.Load<Texture2D>($"res://images/atlases/compressed_atlas.sprites/ancient_text_bg_{type}.tres");
        face.AncientPortrait.Texture = face.Portrait.Texture;
        face.AncientPortrait.StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered;
        // This mask rounds the corners of the art.
        face.Art.Material = PreloadManager.Cache.GetMaterial("res://scenes/cards/card_canvas_group_mask_material.tres");
    }

    private static void UnsetFullArt(NCard card, Face face)
    {
        card.RemoveMeta(FullArt);
        ShowFullArt(face, false);
        face.Art.Material = null;
    }

    private static void ShowFullArt(Face face, bool full)
    {
        face.Frame.Visible = face.Banner.Visible = face.Portrait.Visible = face.PortraitBorder.Visible = !full;
        face.AncientPortrait.Visible = face.AncientBorder.Visible = face.AncientTextBg.Visible = face.AncientBanner.Visible = full;
    }

    private static void SetFade(TextureRect portrait, string? tier)
    {
        var fade = tier == "D" ? Faded : tier == "F" ? Worn : null;
        if (portrait.Material == null || portrait.Material == Faded || portrait.Material == Worn) portrait.Material = fade;
    }

    private static void SetFoil(TextureRect portrait, string? tier)
    {
        var material = tier == null ? null : Foils.GetValueOrDefault(tier);
        var foil = portrait.GetNodeOrNull<ColorRect>(FoilName);
        if (foil == null)
        {
            if (material == null) return;
            foil = new ColorRect { Name = FoilName, MouseFilter = Control.MouseFilterEnum.Ignore };
            foil.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            portrait.AddChild(foil);
        }
        foil.Visible = material != null;
        foil.Material = material;
    }

    /// <param name="back">The relic image drawn furthest back. The plate goes behind it.</param>
    public static void Plate(Control back, RelicModel? relic) => Plate(back, relic == null ? null : Tiers.Of(relic));

    public static void Plate(Control back, string? tier)
    {
        if (tier == "C" || !Settings.ShowRelics) tier = null;
        var plate = back.GetNodeOrNull<Panel>(PlateName);
        if (plate == null)
        {
            if (tier == null) return;
            plate = new Panel { Name = PlateName, MouseFilter = Control.MouseFilterEnum.Ignore, ShowBehindParent = true };
            plate.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            back.AddChild(plate);
        }
        plate.Visible = tier != null;
        plate.Material = tier == "S" ? RainbowPlate : null;
        if (tier != null) plate.AddThemeStyleboxOverride("panel", Plates[tier]);
    }

    private static StyleBoxFlat Plate(string tier, Color color)
    {
        var box = new StyleBoxFlat { BgColor = new Color(color.Darkened(0.55f), 0.8f), BorderColor = color, AntiAliasing = true };
        box.SetCornerRadiusAll(12);
        box.SetBorderWidthAll(tier == "F" ? 1 : 3);
        if (tier is "S" or "A")
        {
            box.ShadowColor = new Color(color, 0.55f);
            box.ShadowSize = 7;
        }
        return box;
    }

    private static ShaderMaterial Fade(float gray, float light)
    {
        var material = Material("""
            shader_type canvas_item;
            uniform float gray;
            uniform float light;
            void fragment() {
                float luma = dot(COLOR.rgb, vec3(0.299, 0.587, 0.114));
                COLOR.rgb = mix(COLOR.rgb, luma * vec3(1.0, 0.94, 0.84), gray) * light;
            }
            """);
        material.SetShaderParameter("gray", gray);
        material.SetShaderParameter("light", light);
        return material;
    }

    private static ShaderMaterial Scratches() => Material("""
        shader_type canvas_item;
        float hash(float n) { return fract(sin(n * 127.1) * 43758.5453); }
        void fragment() {
            float mark = 0.0;
            for (float i = 1.0; i < 10.0; i += 1.0) {
                vec2 start = vec2(hash(i), hash(i + 20.0));
                float angle = mix(0.5, 1.3, hash(i + 40.0));
                vec2 along = vec2(cos(angle), sin(angle));
                vec2 at = UV - start;
                float reach = clamp(dot(at, along), 0.0, 0.15 + 0.35 * hash(i + 60.0));
                mark = max(mark, 1.0 - smoothstep(0.001, 0.006, length(at - along * reach)));
            }
            vec2 edge = min(UV, 1.0 - UV);
            float grime = 1.0 - smoothstep(0.0, 0.28, min(edge.x, edge.y));
            COLOR = mix(vec4(0.12, 0.09, 0.06, grime * 0.6), vec4(0.85, 0.8, 0.72, 0.5), mark);
        }
        """);

    private static ShaderMaterial Material(string code) => new() { Shader = new Shader { Code = code } };

    private static ShaderMaterial PlateMaterial()
    {
        var material = (ShaderMaterial)Rainbow.Duplicate();
        material.SetShaderParameter("width", 90f);
        return material;
    }

    private static ShaderMaterial FoilMaterial(string tier, float strength, float rainbow, float motion)
    {
        var material = new ShaderMaterial { Shader = Foil };
        material.SetShaderParameter("strength", strength);
        material.SetShaderParameter("rainbow", rainbow);
        material.SetShaderParameter("motion", motion);
        material.SetShaderParameter("tint", Colors[tier]);
        return material;
    }
}

[HarmonyPatch(typeof(NCard), nameof(NCard.UpdateVisuals))]
public static class CardPatch
{
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(NCard __instance, Label ____titleLabel, TextureRect ____portrait, TextureRect ____ancientPortrait, TextureRect ____frame, TextureRect ____banner,
        TextureRect ____portraitBorder, TextureRect ____ancientBorder, TextureRect ____ancientTextBg, Control ____ancientBanner, CanvasItem ____portraitCanvasGroup)
    {
        if (__instance.IsNodeReady())
            Look.Dress(__instance, new Face(____titleLabel, ____portrait, ____ancientPortrait, ____frame, ____banner, ____portraitBorder, ____ancientBorder, ____ancientTextBg, ____ancientBanner, ____portraitCanvasGroup));
    }
}

// Put the card back before the game and other mods set it up again.
[HarmonyPatch(typeof(NCard), "Reload")]
public static class CardReloadPatch
{
    [HarmonyPriority(Priority.First)]
    public static void Prefix(NCard __instance, Label ____titleLabel, TextureRect ____portrait, TextureRect ____ancientPortrait, TextureRect ____frame, TextureRect ____banner,
        TextureRect ____portraitBorder, TextureRect ____ancientBorder, TextureRect ____ancientTextBg, Control ____ancientBanner, CanvasItem ____portraitCanvasGroup)
    {
        if (__instance.IsNodeReady())
            Look.Undress(__instance, new Face(____titleLabel, ____portrait, ____ancientPortrait, ____frame, ____banner, ____portraitBorder, ____ancientBorder, ____ancientTextBg, ____ancientBanner, ____portraitCanvasGroup));
    }
}

/// <summary>The parts of a card node that a tier changes.</summary>
public readonly record struct Face(Label Title, TextureRect Portrait, TextureRect AncientPortrait, TextureRect Frame, TextureRect Banner,
    TextureRect PortraitBorder, TextureRect AncientBorder, TextureRect AncientTextBg, Control AncientBanner, CanvasItem Art);

[HarmonyPatch(typeof(NRelic), "Reload")]
public static class RelicPatch
{
    public static void Postfix(NRelic __instance, RelicModel? ____model)
    {
        if (!__instance.IsNodeReady()) return;
        Control back = __instance.Outline.Visible ? __instance.Outline : __instance.Icon;
        Look.Plate(back, ____model);
    }
}

[HarmonyPatch(typeof(NEventOptionButton), nameof(NEventOptionButton._Ready))]
public static class EventOptionPatch
{
    public static void Postfix(NEventOptionButton __instance)
    {
        if (__instance.Option.Relic is { } relic && __instance.GetNodeOrNull<Control>("%RelicIcon") is { } icon) Look.Plate(icon, relic);
    }
}

[HarmonyPatch(typeof(RelicReward), nameof(RelicReward.CreateIcon))]
public static class RelicRewardPatch
{
    public static void Postfix(TextureRect __result, RelicModel? ____relic) => Look.Plate(__result, ____relic);
}
