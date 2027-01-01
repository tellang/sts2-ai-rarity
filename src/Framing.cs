using System.Linq;
using System.Text.Json;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Screens;

namespace AiTier;

/// <summary>Which part of the art a full-art card shows. X and Y go from 0 (left, top) to 1 (right, bottom).</summary>
public sealed record Placement(float X, float Y, float Zoom);

public static class Framing
{
    public const float MinZoom = 1f, MaxZoom = 2f;
    private static readonly Placement Center = new(0.5f, 0.5f, 1f);
    private static readonly string File = Path.Combine(OS.GetUserDataDir(), "mod_configs", "AiTierArt.json");
    private static readonly Dictionary<string, Placement> Placements = Read();

    public static Texture2D? Crop(string card, Texture2D? art, Vector2 space)
    {
        if (art == null || !Placements.TryGetValue(card, out var placement)) return art;
        return new AtlasTexture { Atlas = art, Region = Window(art.GetSize(), space, placement), FilterClip = true };
    }

    public static void Pan(string card, Vector2 art, Vector2 space, Vector2 drag)
    {
        var placement = Placements.GetValueOrDefault(card, Center);
        var window = Window(art, space, placement);
        Put(card, art, window.GetCenter() - drag * window.Size / space, placement.Zoom, space);
    }

    public static float ZoomOf(string card) => Placements.GetValueOrDefault(card, Center).Zoom;

    public static void Zoom(string card, Vector2 art, Vector2 space, float zoom)
    {
        var center = Window(art, space, Placements.GetValueOrDefault(card, Center)).GetCenter();
        Put(card, art, center, Math.Clamp(zoom, MinZoom, MaxZoom), space);
    }

    /// <summary>Where the whole art would lie around the card, with the shown part exactly on it.</summary>
    public static Rect2 Whole(string card, Vector2 art, Vector2 space)
    {
        var window = Window(art, space, Placements.GetValueOrDefault(card, Center));
        var scale = space / window.Size;
        return new Rect2(-window.Position * scale, art * scale);
    }

    public static void Reset(string card) => Placements.Remove(card);

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(File)!);
            System.IO.File.WriteAllText(File + ".new", JsonSerializer.Serialize(Placements));
            System.IO.File.Move(File + ".new", File, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Warn($"AiTier could not save {File}: {e.Message}"); }
    }

    private static Rect2 Window(Vector2 art, Vector2 space, Placement placement)
    {
        var size = space / (Math.Max(space.X / art.X, space.Y / art.Y) * placement.Zoom);
        return new Rect2((art - size) * new Vector2(placement.X, placement.Y), size);
    }

    private static void Put(string card, Vector2 art, Vector2 center, float zoom, Vector2 space)
    {
        var size = Window(art, space, new Placement(0, 0, zoom)).Size;
        var free = art - size;
        var start = center - size / 2;
        Placements[card] = new Placement(Share(start.X, free.X), Share(start.Y, free.Y), zoom);
    }

    // The art fits one side exactly until it is zoomed in, so that side cannot move.
    private static float Share(float start, float free) => free < 0.5f ? 0.5f : Math.Clamp(start / free, 0f, 1f);

    private static Dictionary<string, Placement> Read()
    {
        if (!System.IO.File.Exists(File)) return [];
        try
        {
            return (JsonSerializer.Deserialize<Dictionary<string, Placement?>>(System.IO.File.ReadAllText(File)) ?? []).Where(entry => entry.Value != null)
                .ToDictionary(entry => entry.Key, entry => new Placement(Math.Clamp(entry.Value!.X, 0, 1), Math.Clamp(entry.Value.Y, 0, 1), Math.Clamp(entry.Value.Zoom, MinZoom, MaxZoom)));
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            Log.Warn($"AiTier could not read {File}: {e.Message}");
            return [];
        }
    }
}

/// <summary>A crop editor for full-art cards on the screen that shows one card up close.</summary>
[HarmonyPatch(typeof(NInspectCardScreen))]
public static class FramingPatch
{
    private static readonly Dictionary<NInspectCardScreen, FramingEditor> Editors = [];

    [HarmonyPatch("_Ready"), HarmonyPostfix]
    public static void Add(NInspectCardScreen __instance, NCard ____card)
    {
        Editors[__instance] = new FramingEditor(__instance, ____card);
        __instance.TreeExiting += () => Editors.Remove(__instance);
    }

    [HarmonyPatch("UpdateCardDisplay"), HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyAfter("Gurio.SkinChanger")]
    public static void Show(NInspectCardScreen __instance) => Editors.GetValueOrDefault(__instance)?.Show();

    /// <summary>Skin Changer redraws the card alone when another skin is picked.</summary>
    public static void Redrawn(NCard card) => Editors.Values.FirstOrDefault(editor => editor.Edits(card))?.Show();

    [HarmonyPatch("Close"), HarmonyPrefix]
    public static void Close(NInspectCardScreen __instance) => Editors.GetValueOrDefault(__instance)?.Stop();
}

public sealed class FramingEditor
{
    private const float WheelStep = 1.06f;
    private readonly NCard _card;
    // The whole art, dimmed, behind the card. The card covers the part that is kept.
    private readonly TextureRect _whole = new() { Visible = false, Modulate = new Color(1, 1, 1, 0.35f), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly Control _guide = new() { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
    // Takes drags anywhere on the screen, so a drag that starts beside the card does not close it.
    private readonly Control _handle = new() { Visible = false, MouseDefaultCursorShape = Control.CursorShape.Move };
    private readonly HBoxContainer _bar = new() { Visible = false, Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly Label _hint = new();
    private readonly HSlider _zoom = new() { MinValue = Framing.MinZoom, MaxValue = Framing.MaxZoom, Step = 0.01, CustomMinimumSize = new Vector2(220, 0), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, FocusMode = Control.FocusModeEnum.None };
    private readonly Button _start = Button(), _reset = Button(), _done = Button();
    private bool _editing;

    private string Id => _card.Model!.Id.Entry;

    public FramingEditor(Control screen, NCard card)
    {
        _card = card;
        card.AddChild(_whole);
        card.MoveChild(_whole, 0);
        card.AddChild(_guide);
        screen.AddChild(_handle);
        screen.MoveChild(_handle, card.GetIndex() + 1);
        _handle.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        screen.AddChild(_bar);
        _bar.AddThemeConstantOverride("separation", 20);
        // Between the top of the card and the skin picker that Skin Changer puts above it.
        _bar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.HcenterWide);
        (_bar.OffsetTop, _bar.OffsetBottom) = (-476, -438);
        foreach (var part in new Control[] { _start, _hint, _zoom, _reset, _done }) _bar.AddChild(part);

        _start.Pressed += () => SetEditing(true);
        _done.Pressed += () => SetEditing(false);
        _reset.Pressed += () => { Framing.Reset(Id); Refresh(); };
        _zoom.ValueChanged += zoom => ZoomTo((float)zoom);
        _guide.Draw += DrawGuide;
        _handle.GuiInput += Drag;
    }

    public bool Edits(NCard card) => card == _card;

    public void Show()
    {
        if (Look.HasFullArt(_card)) Look.UseLargeArt(_card);
        SetEditing(_editing);
    }

    public void Stop()
    {
        SetEditing(false);
        _bar.Visible = false;
    }

    private void SetEditing(bool on)
    {
        bool usable = Look.HasFullArt(_card);
        if (_editing && !on) Framing.Save();
        _editing = on;
        _bar.Visible = usable;
        _handle.Visible = _guide.Visible = _whole.Visible = _hint.Visible = _zoom.Visible = _reset.Visible = _done.Visible = usable && on;
        _start.Visible = !on;
        if (!usable) return;
        (_start.Text, _hint.Text, _reset.Text, _done.Text) = LocManager.Instance?.Language switch
        {
            "kor" => ("그림 위치 조정", "끌어서 이동, 휠로 확대", "원래대로", "완료"),
            "zhs" => ("调整卡图", "拖动移动，滚轮缩放", "还原", "完成"),
            _ => ("Adjust art", "Drag to move, scroll to zoom", "Reset", "Done"),
        };
        var font = _card.GetNode<Label>("%TitleLabel").GetThemeFont("font");
        foreach (var text in new Control[] { _start, _hint, _reset, _done })
        {
            text.AddThemeFontOverride("font", font);
            text.AddThemeFontSizeOverride("font_size", 22);
        }
        if (on) Refresh();
    }

    private void Drag(InputEvent input)
    {
        switch (input)
        {
            case InputEventMouseMotion { ButtonMask: MouseButtonMask.Left } motion:
                Framing.Pan(Id, Look.ArtSize(_card), _guide.Size, motion.Relative / _card.Scale);
                Refresh();
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true }:
                ZoomTo(Framing.ZoomOf(Id) * WheelStep);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true }:
                ZoomTo(Framing.ZoomOf(Id) / WheelStep);
                break;
        }
    }

    private void ZoomTo(float zoom)
    {
        Framing.Zoom(Id, Look.ArtSize(_card), _guide.Size, zoom);
        Refresh();
    }

    private void Refresh()
    {
        Look.Refit(Id, _card.GetTree());
        var place = Look.ArtPlace(_card);
        (_guide.Position, _guide.Size) = (place.Position, place.Size);
        var whole = Framing.Whole(Id, Look.ArtSize(_card), place.Size);
        (_whole.Texture, _whole.Position, _whole.Size) = (Look.WholeArt(_card), place.Position + whole.Position, whole.Size);
        _zoom.SetValueNoSignal(Framing.ZoomOf(Id));
        _guide.QueueRedraw();
    }

    private void DrawGuide()
    {
        var (size, line) = (_guide.Size, new Color(1, 1, 1, 0.45f));
        for (int i = 1; i < 3; i++)
        {
            _guide.DrawLine(new Vector2(size.X * i / 3, 0), new Vector2(size.X * i / 3, size.Y), line);
            _guide.DrawLine(new Vector2(0, size.Y * i / 3), new Vector2(size.X, size.Y * i / 3), line);
        }
        _guide.DrawRect(new Rect2(Vector2.Zero, size), Godot.Colors.White, false, 2);
    }

    private static Button Button()
    {
        var button = new Button { FocusMode = Control.FocusModeEnum.None };
        foreach (var (state, color) in new[] { ("normal", "26303fee"), ("hover", "3a4a60ee"), ("pressed", "1a212cee") })
        {
            var box = new StyleBoxFlat { BgColor = new Color(color), ContentMarginLeft = 18, ContentMarginRight = 18, ContentMarginTop = 4, ContentMarginBottom = 4 };
            box.SetCornerRadiusAll(8);
            button.AddThemeStyleboxOverride(state, box);
        }
        return button;
    }
}
