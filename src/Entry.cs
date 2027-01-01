using System.Linq;
using System.Reflection;
using System.Text.Json;
using BaseLib.Config;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.RelicCollection;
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
        // Nobody picks a starting relic.
        if (relic.Rarity == RelicRarity.Starter) return null;
        string id = relic.Id.Entry;
        // A relic with no record for this character uses another character's.
        if (Character() is { } character && Table.Relics.TryGetValue(character, out var relics) && relics.TryGetValue(id, out string? tier)) return tier;
        return Table.Relics.Values.Select(all => all.GetValueOrDefault(id)).FirstOrDefault(other => other != null);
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
    private const string FoilName = "AiTierFoil", OutlineName = "AiTierOutline";

    // C cards keep the game's own look. C relics get a black outline as thick as the others.
    private static readonly Dictionary<string, Color> Colors = new()
    {
        ["S"] = Godot.Colors.White, ["A"] = new("ffbf3f"), ["B"] = new("a970ff"), ["C"] = new("14100c"), ["D"] = new("85592f"), ["F"] = new("7c7c82"),
    };
    // The banner can be gold or light blue, so names are brighter and have a dark outline.
    private static readonly Color NameOutline = new("14100c");
    private static readonly Dictionary<string, Color> Names = new()
    {
        ["S"] = Godot.Colors.White, ["A"] = new("ffdf6b"), ["B"] = new("d9a8ff"), ["D"] = new("dcbf8c"), ["F"] = new("a0a0a0"),
    };

    // Multiplying leaves the dark outline of the name dark.
    private static readonly ShaderMaterial Rainbow = Material("""
        shader_type canvas_item;
        uniform float motion = 1.0;
        varying float x;
        void vertex() { x = VERTEX.x; }
        void fragment() {
            vec3 hue = 0.62 + 0.38 * cos(6.28318 * (x / 260.0 - TIME * 0.18 * motion + vec3(0.0, 0.33, 0.67)));
            COLOR.rgb *= hue * 1.25;
        }
        """);

    // Fills the shape of a relic with one color, or with the rainbow for S.
    private static readonly ShaderMaterial Shape = ShapeMaterial(0f), RainbowShape = ShapeMaterial(1f);

    // Every part of an F card wears away in the same spots, so "place" is the pixel's position from the card's center. Below zero the paper is gone.
    private const string Wear = """
        uniform vec4 part;
        varying vec2 place;
        const vec3 HOLES[5] = { vec3(112.0, -98.0, 5.0), vec3(-122.0, -38.0, 4.0), vec3(129.0, 92.0, 3.5), vec3(-127.0, 138.0, 5.0), vec3(38.0, -52.0, 3.5) };
        float spot(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
        float noise(vec2 p) {
            vec2 cell = floor(p), f = smoothstep(0.0, 1.0, fract(p));
            return mix(mix(spot(cell), spot(cell + vec2(1.0, 0.0)), f.x), mix(spot(cell + vec2(0.0, 1.0)), spot(cell + 1.0), f.x), f.y);
        }
        float from_edge() {
            vec2 corner = abs(place) - vec2(150.0, 211.0) + 30.0;
            return 30.0 - length(max(corner, 0.0)) - min(max(corner.x, corner.y), 0.0);
        }
        float paper_left() {
            float left = from_edge() - 1.0 - 3.0 * noise(place / 7.0) - 9.0 * smoothstep(0.6, 0.95, noise(place / 17.0 + 4.0));
            for (int i = 0; i < 5; i++) left = min(left, length(place - HOLES[i].xy) - HOLES[i].z + 3.0 * (noise(place / 3.0) - 0.5));
            return left;
        }

        """;
    private const string WearPlace = " place = VERTEX * part.zw + part.xy; ";
    private const string WearCut = """
            float left = paper_left();
            float flakes = 0.6 * noise(place / 9.0 + 2.0) + 0.4 * noise(place / 3.0);
            float peeled = smoothstep(0.0, 0.05, flakes - 0.6 - 0.4 * smoothstep(3.0, 24.0, from_edge()));
            float bare = max(0.55 * peeled, 0.8 - 0.8 * smoothstep(0.8, 2.6, left));
            COLOR.rgb = mix(COLOR.rgb, vec3(0.66, 0.64, 0.58), bare);
            COLOR.a *= smoothstep(-0.7, 0.7, left);

        """;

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
        ["S"] = FoilMaterial("S", 0.6f, 1f, 1f), ["A"] = FoilMaterial("A", 0.75f, 0f, 1f), ["B"] = FoilMaterial("B", 0.5f, 0f, 0f), 
    };
    private static readonly ShaderMaterial Faded = Fade(0.92f, new Color(1.08f, 0.88f, 0.6f)), Worn = Fade(1f, new Color(0.6f, 0.6f, 0.62f)), Ragged = Fade(1f, new Color(0.66f, 0.66f, 0.68f), true), WornRelic = Fade(1f, new Color(0.92f, 0.92f, 0.95f));
    private static readonly Dictionary<(ulong, StringName), ShaderMaterial?> WornParts = [];
    private static readonly Dictionary<(Shader, string), Shader> Toned = [];
    private static readonly Dictionary<Shader, Shader> Untoned = [];
    private static readonly StringName Dressed = "AiTierDressed", FullArt = "AiTierFullArt", Fixed = "AiTierFixed", Whole = "AiTierWhole";

    public static void SetMotion(bool on)
    {
        Rainbow.SetShaderParameter("motion", on ? 1f : 0f);
        RainbowShape.SetShaderParameter("motion", on ? 1f : 0f);
        Foils["S"].SetShaderParameter("motion", on ? 1f : 0f);
        Foils["A"].SetShaderParameter("motion", on ? 1f : 0f);
    }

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
            SetFoil(portrait, Settings.Foil ? tier : null);
            SetFade(portrait, tier == "D" ? Faded : tier != "F" ? null : portrait == face.Portrait ? Ragged : Worn);
        }
        if (tier is "D" or "F")
            face.Frame.SelfModulate = face.Banner.SelfModulate = face.PortraitBorder.SelfModulate = tier == "D" ? new Color(0.85f, 0.77f, 0.64f) : new Color(0.62f, 0.62f, 0.62f);

        if (tier == "F")
        {
            Ragged.SetShaderParameter("part", PlaceInCard(card, face.Portrait));
            WearOut(card, face.Frame);
            WearOut(card, face.PortraitBorder);
        }

        if (tier == "S" && Settings.FullArt) SetFullArt(card, face, card.Model!);
        else if (card.HasMeta(FullArt)) UnsetFullArt(card, face);
    }

    /// <summary>Undoes only what this mod changed. Card nodes are pooled, and other mods change the same parts.</summary>
    public static void Undress(NCard card, Face face)
    {
        if (!card.HasMeta(Dressed)) return;
        if (card.HasMeta(FullArt)) UnsetFullArt(card, face);
        if (face.Title.Material == Rainbow) face.Title.Material = null;
        foreach (var portrait in new[] { face.Portrait, face.AncientPortrait })
        {
            SetFoil(portrait, null);
            SetFade(portrait, null);
        }
        face.Frame.SelfModulate = face.Banner.SelfModulate = face.PortraitBorder.SelfModulate = Godot.Colors.White;
        Mend(face.Frame);
        Mend(face.PortraitBorder);
        card.RemoveMeta(Dressed);
    }

    /// <summary>Uses the Ancient card layout, whose parts are already in every card node, hidden.</summary>
    private static void SetFullArt(NCard card, Face face, CardModel model)
    {
        // Leave cards that already have full art: Ancient cards and other art mods.
        if (model.Rarity == CardRarity.Ancient || (!card.HasMeta(FullArt) && (face.AncientPortrait.Visible || !face.Frame.Visible))) return;
        card.SetMeta(FullArt, true);
        card.AddToGroup(FullArt);
        ShowFullArt(face, true);
        face.AncientBorder.Texture = model.AncientBorder;
        // CardModel.AncientTextBg throws for cards that are not Ancient.
        string type = model.Type is CardType.Attack or CardType.Power ? model.Type.ToString().ToLowerInvariant() : "skill";
        face.AncientTextBg.Texture = ResourceLoader.Load<Texture2D>($"res://images/atlases/compressed_atlas.sprites/ancient_text_bg_{type}.tres");
        face.AncientPortrait.StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered;
        Fit(card);
        // This mask rounds the corners of the art.
        face.Art.Material = PreloadManager.Cache.GetMaterial("res://scenes/cards/card_canvas_group_mask_material.tres");
    }

    private static void UnsetFullArt(NCard card, Face face)
    {
        card.RemoveMeta(FullArt);
        card.RemoveFromGroup(FullArt);
        ShowFullArt(face, false);
        face.AncientPortrait.StretchMode = TextureRect.StretchModeEnum.Scale;
        face.Art.Material = null;
    }

    public static bool HasFullArt(NCard card) => card.HasMeta(FullArt);

    public static void KeepLayout(NCard card, Face face)
    {
        if (card.HasMeta(FullArt)) ShowFullArt(face, true);
        if (!card.HasMeta(Dressed) || card.GetMeta(Dressed).AsString() != "F") return;
        WearOut(card, face.Frame);
        WearOut(card, face.PortraitBorder);
    }

    /// <summary>Uses the large art, unless another mod replaced the normal one.</summary>
    public static void UseLargeArt(NCard card)
    {
        if (Art(card).Texture is AtlasTexture { Atlas: { } atlas } && atlas.ResourcePath.StartsWith("res://images/atlases/card_atlas", StringComparison.Ordinal)) Art(card).Texture = card.Model!.BigPortrait;
        Fit(card);
    }

    public static Texture2D WholeArt(NCard card) => Art(card).Texture;

    public static Vector2 ArtSize(NCard card) => WholeArt(card).GetSize();

    public static Rect2 ArtPlace(NCard card) => card.GetGlobalTransform().AffineInverse() * FullPortrait(card).GetGlobalTransform() * new Rect2(Vector2.Zero, FullPortrait(card).Size);

    public static void Fit(NCard card) => FullPortrait(card).Texture = Framing.Crop(card.Model!.Id.Entry, Art(card).Texture, FullPortrait(card).Size);

    /// <summary>Shows a new placement on every copy of the card on screen.</summary>
    public static void Refit(string id, SceneTree tree)
    {
        foreach (var card in tree.GetNodesInGroup(FullArt).OfType<NCard>())
            if (card.Model?.Id.Entry == id) Fit(card);
    }

    // The normal portrait is hidden on a full-art card, and still holds the whole art.
    private static TextureRect Art(NCard card) => card.GetNode<TextureRect>("%Portrait");

    private static TextureRect FullPortrait(NCard card) => card.GetNode<TextureRect>("%AncientPortrait");

    private static void ShowFullArt(Face face, bool full)
    {
        face.Frame.Visible = face.Banner.Visible = face.Portrait.Visible = face.PortraitBorder.Visible = !full;
        face.AncientPortrait.Visible = face.AncientBorder.Visible = face.AncientTextBg.Visible = face.AncientBanner.Visible = full;
    }

    private static void SetFade(TextureRect portrait, ShaderMaterial? fade)
    {
        if (portrait.Material == null || portrait.Material == Faded || portrait.Material == Worn || portrait.Material == Ragged) portrait.Material = fade;
    }

    /// <summary>Wears down one part of the card. The game shares its materials between cards, so worn parts get a copy.</summary>
    private static void WearOut(NCard card, TextureRect part)
    {
        if (part.Material is not ShaderMaterial whole || whole.HasMeta(Whole)) return;
        var key = (whole.GetInstanceId(), part.Name);
        if (!WornParts.TryGetValue(key, out var worn))
        {
            string? code = Extend(whole.Shader.Code, Wear, WearCut, WearPlace);
            if (code != null)
            {
                worn = (ShaderMaterial)whole.Duplicate();
                worn.Shader = new Shader { Code = code };
                worn.SetShaderParameter("part", PlaceInCard(card, part));
                // The game disposes its material objects when the room changes. Metadata keeps the material itself alive.
                worn.SetMeta(Whole, whole);
            }
            WornParts[key] = worn;
        }
        if (worn != null) part.Material = worn;
    }

    private static void Mend(TextureRect part)
    {
        if (part.Material is { } material && material.HasMeta(Whole)) part.Material = material.GetMeta(Whole).As<Material>();
    }

    private static Vector4 PlaceInCard(NCard card, CanvasItem part)
    {
        var place = part.GetTransform();
        for (var parent = part.GetParent(); parent != card; parent = parent.GetParent())
            if (parent is CanvasItem item) place = item.GetTransform() * place;
        return new Vector4(place.Origin.X, place.Origin.Y, place.Scale.X, place.Scale.Y);
    }

    /// <summary>Adds lines to a game shader, so its own effects keep working.</summary>
    private static string? Extend(string code, string helpers, string fragment, string vertex = "")
    {
        int start = code.IndexOf("void fragment()", StringComparison.Ordinal);
        if (start < 0) return null;
        int end = code.IndexOf('{', start);
        for (int depth = 0; end < code.Length; end++)
        {
            if (code[end] == '{') depth++;
            else if (code[end] == '}' && --depth == 0) break;
        }
        code = code[..start] + code[start..end] + fragment + code[end..];
        int place = code.IndexOf("void vertex()", StringComparison.Ordinal);
        if (place >= 0) code = code.Insert(code.IndexOf('{', place) + 1, vertex);
        else if (vertex.Length > 0) helpers += $"void vertex() {{{vertex}}}\n";
        return code.Insert(code.IndexOf(';', code.IndexOf("shader_type", StringComparison.Ordinal)) + 1, "\n" + helpers);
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

    /// <param name="back">The relic image drawn furthest back. The outline goes behind it.</param>
    public static void DressRelic(TextureRect back, TextureRect icon, RelicModel? relic) => DressRelic(back, icon, relic == null ? null : Tiers.Of(relic) ?? "C");

    public static void DressRelic(TextureRect back, TextureRect icon, string? tier)
    {
        if (!Settings.ShowRelics) tier = null;
        SetTone(icon, Settings.WornLowTiers && tier is "D" or "F" ? tier : null);
        var outline = back.GetNodeOrNull<Control>(OutlineName);
        if (outline == null)
        {
            if (tier == null) return;
            outline = new Control { Name = OutlineName, MouseFilter = Control.MouseFilterEnum.Ignore, ShowBehindParent = true };
            outline.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            outline.Draw += () => DrawOutline(outline, back.Texture);
            back.AddChild(outline);
        }
        outline.Visible = tier != null;
        if (tier == null) return;
        outline.SetMeta(Dressed, tier);
        outline.Material = tier == "S" ? RainbowShape : Shape;
        outline.QueueRedraw();
    }

    // The game's relic shader also shows used and pulsing relics, so the color change is added to it.
    private static void SetTone(TextureRect icon, string? tier)
    {
        if (icon.Material is ShaderMaterial material && material != Faded && material != WornRelic)
        {
            var plain = Untoned.GetValueOrDefault(material.Shader, material.Shader);
            var wanted = plain;
            if (tier != null && !Toned.TryGetValue((plain, tier), out wanted!))
            {
                string tone = tier == "D" ? "vec3(1.08, 0.88, 0.6)" : "vec3(0.92, 0.92, 0.95)";
                string? code = Extend(plain.Code, "", $"    COLOR.rgb = mix(COLOR.rgb, vec3(dot(COLOR.rgb, vec3(0.299, 0.587, 0.114))), {(tier == "D" ? "0.92" : "1.0")}) * {tone};\n");
                Toned[(plain, tier)] = wanted = code == null ? plain : new Shader { Code = code };
                Untoned[wanted] = plain;
            }
            if (material.Shader != wanted) material.Shader = wanted;
        }
        else icon.Material = tier == null ? null : tier == "D" ? Faded : WornRelic;
    }

    /// <summary>Draws the relic's shape in a ring of small offsets, so the color follows its edge.</summary>
    private static void DrawOutline(Control outline, Texture2D? texture)
    {
        if (texture == null) return;
        string tier = outline.GetMeta(Dressed).AsString();
        Vector2 size = texture.GetSize() * Math.Min(outline.Size.X / texture.GetWidth(), outline.Size.Y / texture.GetHeight());
        void Ring(float reach, float alpha)
        {
            for (int i = 0; i < 16; i++)
                outline.DrawTextureRect(texture, new Rect2((outline.Size - size) / 2 + Vector2.FromAngle(i * Mathf.Tau / 16) * reach * size.X, size), false, new Color(Colors[tier], alpha));
        }
        if (tier is "S" or "A")
        {
            Ring(0.11f, 0.05f);
            Ring(0.08f, 0.08f);
        }
        Ring(0.045f, 1f);
    }

    private static ShaderMaterial Fade(float gray, Color tone, bool ragged = false)
    {
        const string code = """
            shader_type canvas_item;
            uniform float gray;
            uniform vec3 tone;
            void fragment() {
                float luma = dot(COLOR.rgb, vec3(0.299, 0.587, 0.114));
                COLOR.rgb = mix(COLOR.rgb, vec3(luma), gray) * tone;
            }
            """;
        var material = Material(ragged ? Extend(code, Wear, WearCut, WearPlace)! : code);
        material.SetShaderParameter("gray", gray);
        material.SetShaderParameter("tone", new Vector3(tone.R, tone.G, tone.B));
        return material;
    }

    private static ShaderMaterial Material(string code) => new() { Shader = new Shader { Code = code } };

    private static ShaderMaterial ShapeMaterial(float rainbow)
    {
        var material = Material("""
            shader_type canvas_item;
            uniform float rainbow;
            uniform float motion = 1.0;
            varying float x;
            varying vec4 tint;
            void vertex() { x = VERTEX.x; tint = COLOR; }
            void fragment() {
                vec3 hue = 0.62 + 0.38 * cos(6.28318 * (x / 90.0 - TIME * 0.18 * motion + vec3(0.0, 0.33, 0.67)));
                COLOR = vec4(mix(tint.rgb, hue * 1.25, rainbow), texture(TEXTURE, UV).a * tint.a);
            }
            """);
        material.SetShaderParameter("rainbow", rainbow);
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
    [HarmonyPriority(Priority.Last), HarmonyAfter("Gurio.SkinChanger")]
    public static void Postfix(NCard __instance, Label ____titleLabel, TextureRect ____portrait, TextureRect ____ancientPortrait, TextureRect ____frame, TextureRect ____banner,
        TextureRect ____portraitBorder, TextureRect ____ancientBorder, TextureRect ____ancientTextBg, Control ____ancientBanner, CanvasItem ____portraitCanvasGroup)
    {
        if (!__instance.IsNodeReady()) return;
        Look.Dress(__instance, new Face(____titleLabel, ____portrait, ____ancientPortrait, ____frame, ____banner, ____portraitBorder, ____ancientBorder, ____ancientTextBg, ____ancientBanner, ____portraitCanvasGroup));
        FramingPatch.Redrawn(__instance);
    }
}

// Skin Changer lays the card out again each time it moves to another part of the screen.
[HarmonyPatch(typeof(NCard), nameof(NCard._EnterTree))]
public static class CardMovePatch
{
    [HarmonyPriority(Priority.Last), HarmonyAfter("Gurio.SkinChanger")]
    public static void Postfix(NCard __instance, Label ____titleLabel, TextureRect ____portrait, TextureRect ____ancientPortrait, TextureRect ____frame, TextureRect ____banner,
        TextureRect ____portraitBorder, TextureRect ____ancientBorder, TextureRect ____ancientTextBg, Control ____ancientBanner, CanvasItem ____portraitCanvasGroup)
    {
        Look.KeepLayout(__instance, new Face(____titleLabel, ____portrait, ____ancientPortrait, ____frame, ____banner, ____portraitBorder, ____ancientBorder, ____ancientTextBg, ____ancientBanner, ____portraitCanvasGroup));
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
        TextureRect back = __instance.Outline.Visible ? __instance.Outline : __instance.Icon;
        Look.DressRelic(back, __instance.Icon, ____model);
    }
}

// The compendium blacks out relics that were never seen, so their tier stays hidden too.
[HarmonyPatch(typeof(NRelicCollectionEntry), nameof(NRelicCollectionEntry._Ready))]
public static class UnseenRelicPatch
{
    public static void Postfix(NRelicCollectionEntry __instance, Control ____relicNode)
    {
        if (__instance.ModelVisibility == ModelVisibility.NotSeen && ____relicNode is NRelic relic) Look.DressRelic(relic.Outline, relic.Icon, tier: null);
    }
}

[HarmonyPatch(typeof(NEventOptionButton), nameof(NEventOptionButton._Ready))]
public static class EventOptionPatch
{
    public static void Postfix(NEventOptionButton __instance)
    {
        if (__instance.Option.Relic is { } relic && __instance.GetNodeOrNull<TextureRect>("%RelicIcon") is { } icon) Look.DressRelic(icon, icon, relic);
    }
}

[HarmonyPatch(typeof(RelicReward), nameof(RelicReward.CreateIcon))]
public static class RelicRewardPatch
{
    public static void Postfix(TextureRect __result, RelicModel? ____relic) => Look.DressRelic(__result, __result, ____relic);
}
