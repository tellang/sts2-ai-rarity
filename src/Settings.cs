using System.Linq;
using BaseLib.Config;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace AiTier;

[ConfigHoverTipsByDefault]
public sealed class Settings : SimpleModConfig
{
    [ConfigSection("ShowOn")]
    public static bool ShowCards { get; set; } = true;
    public static bool ShowRelics { get; set; } = true;

    [ConfigSection("CardEffects")]
    public static bool FullArt { get; set; } = true;
    public static bool Foil { get; set; } = true;
    public static bool WornLowTiers { get; set; } = true;
    public static bool Motion { get; set; } = true;

    public Settings()
    {
        Look.SetMotion(Motion);
        ConfigChanged += (_, _) => Look.SetMotion(Motion);
        OnConfigReloaded += () => Look.SetMotion(Motion);
    }

    public override void SetupConfigUI(Control optionContainer)
    {
        var preview = new Preview();
        EventHandler changed = (_, _) => preview.Redraw();
        ConfigChanged += changed;
        OnConfigReloaded += preview.Redraw;
        preview.Row.TreeExiting += () =>
        {
            ConfigChanged -= changed;
            OnConfigReloaded -= preview.Redraw;
        };
        optionContainer.AddChild(preview.Row);
        var note = CreateRawLabelControl($"[center]{GetLabelText("Basis")}[/center]", 22);
        note.CustomMinimumSize = new Vector2(0, 56);
        optionContainer.AddChild(note);
        base.SetupConfigUI(optionContainer);
    }
}

/// <summary>One card and one relic per tier, redrawn when a setting changes.</summary>
public sealed class Preview
{
    private const float CardScale = 0.55f;
    private static readonly (string Tier, string Rate)[] Steps = [("S", "70%+"), ("A", "50%+"), ("B", "30%+"), ("C", "15%+"), ("D", "5%+"), ("F", "< 5%")];
    private readonly List<(NCard Card, TextureRect Relic, string Tier)> _shown = [];
    // Card art does not draw inside the masked scroll area, so the cards get their own viewport.
    private readonly SubViewport _screen = new() { TransparentBg = true, Disable3D = true, Size2DOverrideStretch = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
    private readonly HBoxContainer _slots = new();
    public readonly TextureRect Row = new()
    {
        CustomMinimumSize = new Vector2(0, 404), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    public Preview()
    {
        Row.AddChild(_screen);
        _screen.AddChild(_slots);
        Row.Texture = _screen.GetTexture();
        Row.Resized += () =>
        {
            _slots.Size = Row.Size;
            _screen.Size2DOverride = (Vector2I)Row.Size;
            _screen.Size = (Vector2I)(Row.Size * 2);
        };
        foreach (var (tier, rate) in Steps)
        {
            var slot = new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
            _slots.AddChild(slot);
            var model = ModelDb.AllCards.First(card => card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare && Tiers.OfCard(card.Id.Entry, false, "IRONCLAD", 3) == tier);
            var card = NCard.Create(model, ModelVisibility.Visible)!;
            Look.FixTier(card, tier);
            slot.AddChild(card);
            card.Scale = Vector2.One * CardScale;
            var relic = new TextureRect
            {
                Texture = ModelDb.AllRelics.First(relic => Tiers.Of(relic) == tier).Icon,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            slot.AddChild(relic);
            var name = Text(slot, $"{tier}  {rate}");
            slot.Resized += () =>
            {
                float middle = slot.Size.X / 2;
                name.Position = new Vector2(middle - name.Size.X / 2, 0);
                card.Position = new Vector2(middle, 176);
                relic.Size = new Vector2(72, 72);
                relic.Position = new Vector2(middle - 36, 318);
            };
            _shown.Add((card, relic, tier));
        }
        Row.Ready += Redraw;
    }

    public void Redraw()
    {
        foreach (var (card, relic, tier) in _shown)
        {
            card.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
            Look.DressRelic(relic, relic, tier);
        }
    }

    private static Label Text(Control slot, string text)
    {
        var label = new Label { Text = text, Size = new Vector2(160, 36), HorizontalAlignment = HorizontalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", 26);
        slot.AddChild(label);
        return label;
    }
}

// The mod ships without a pck, so the settings text is added from code.
[HarmonyPatch(typeof(LocManager), "SetLanguageInternal")]
public static class SettingsText
{
    public static void Postfix() => Add();

    public static void Add()
    {
        if (LocManager.Instance is not { } manager) return;
        string[][] rows = manager.Language switch { "kor" => Korean, "zhs" => Chinese, _ => English };
        var text = new Dictionary<string, string> { ["AITIER.mod_title"] = rows[0][0], ["AITIER-BASIS.title"] = rows[0][1], ["AITIER-SHOW_ON.title"] = rows[0][2], ["AITIER-CARD_EFFECTS.title"] = rows[0][3] };
        foreach (string[] row in rows.Skip(1))
        {
            text[$"AITIER-{row[0]}.title"] = row[1];
            text[$"AITIER-{row[0]}.hover.desc"] = row[2];
        }
        manager.GetTable("settings_ui").MergeWith(text);
    }

    private static readonly string[][] English =
    [
        ["AI Rarity", "%: how often the AI takes the card when offered. Most relics use player stats.", "Show on", "Card effects"],
        ["SHOW_CARDS", "Cards", "Rewards, shop, deck, hand and compendium."],
        ["SHOW_RELICS", "Relics", "Outlines the icon in its tier color."],
        ["FULL_ART", "Full art (S)", "Removes the frame and fills the card with its art."],
        ["FOIL", "Foil (S, A, B)", "Shine over the art. The name keeps its color when this is off."],
        ["WORN_LOW_TIERS", "Faded (D, F)", "D yellows like an old photo. F turns black and white, and F cards look worn out."],
        ["MOTION", "Animation", "When off, foil and rainbow colors stay still."],
    ];

    private static readonly string[][] Korean =
    [
        ["AI 레어도", "%는 카드가 나왔을 때 AI가 고른 비율. 고대 유물 외에는 플레이어 통계 기준", "표시", "카드 효과"],
        ["SHOW_CARDS", "카드", "보상, 상점, 덱, 손패, 도감에 모두 적용"],
        ["SHOW_RELICS", "유물", "아이콘 테두리에 등급 색 표시"],
        ["FULL_ART", "전체 일러스트 (S)", "틀 없이 일러스트로 카드를 채움"],
        ["FOIL", "광택 (S, A, B)", "일러스트 위에 광택 추가. 꺼도 이름 색은 유지"],
        ["WORN_LOW_TIERS", "빛바램 (D, F)", "D는 누렇게 바랜 색, F는 흑백. F 카드는 가장자리가 해진 모습"],
        ["MOTION", "움직임", "끄면 광택과 무지개색이 멈춤"],
    ];

    private static readonly string[][] Chinese =
    [
        ["AI 稀有度", "百分比为卡牌出现时 AI 的选取率；除先古遗物外，遗物评级来自玩家数据", "显示", "卡牌效果"],
        ["SHOW_CARDS", "卡牌", "奖励、商店、牌组、手牌和图鉴中都会显示"],
        ["SHOW_RELICS", "遗物", "用评级颜色给图标描边"],
        ["FULL_ART", "全图卡面（S）", "去掉边框，卡图铺满整张卡"],
        ["FOIL", "闪卡（S、A、B）", "给卡图加上闪光，关闭后卡名颜色不变"],
        ["WORN_LOW_TIERS", "褪色（D、F）", "D 级像旧照片一样泛黄，F 级变成黑白，F 级卡牌边缘还会磨损"],
        ["MOTION", "动态效果", "关闭后闪光和彩虹色保持静止"],
    ];
}
