using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// An event is a page in front of the table: the story is printed on a sheet of paper, the painting is a print that is
/// clipped to it, and the choices are strips of paper below. The character stands to the left of it.
/// </summary>
[HarmonyPatch(typeof(NEventLayout))]
internal static class EventPage
{
    /// <summary>The left side of the page in stage pixels, right of the character.</summary>
    public const float Left = -604f;

    /// <summary>The left side of the story before a fight, in stage pixels.</summary>
    public const float LeftOverFight = StoryMiddle - StoryWidth / 2f - StoryMargin;

    // Between the player and the enemies.
    private const float StoryMiddle = -62f;
    private const float StoryWidth = 680f;
    private const float StoryMargin = 38f;

    // The layout is moved up by this in the vanilla scene. Places below are measured on a screen of 1920x1080.
    private static readonly Vector2 LayoutOffset = new(0f, -39f);

    private static readonly Vector2 Stage = new(1920f, 1080f);
    private static readonly Rect2 Print = new(Stage.X / 2f + Left, 176f, 552f, 676f);
    private const float PrintMargin = 13f;
    private const float PrintTilt = -1.2f;
    private const float PictureScale = 0.744f;
    // The middle of what the paintings show, in the texture. The rest of them is mostly dark, for the vanilla text.
    private static readonly Vector2 PictureMiddle = new(790f, 640f);
    private static readonly Vector2 ClipPosition = new(504f, -20f);

    private const float ColumnLeft = 958f;
    // Below the cards at the far edge of the table.
    private const float ColumnTop = 162f;
    private const float ColumnBottom = 1052f;
    private const float ColumnWidth = EventOptions.Width;
    private const float TextWidth = 868f;
    private const float MinTextHeight = 250f;
    private const int Separation = 12;

    // How far the sheet reaches over the text.
    private const float SheetLeft = 92f;
    private const float SheetTop = 22f;
    private const float SheetBottom = 26f;
    private const float OptionGap = 22f;

    // Free space next to the page on narrow screens, where the page is smaller.
    private const float ScreenMargin = 24f;
    // The row of the table that the page moves with.
    private const float PanRow = 300f;

    private const int TextSize = 26;
    private const int SmallestTextSize = 17;
    private const int TitleSize = 40;

    private static readonly Color SharedColor = new("6f8686");
    private static readonly ShaderMaterial PrintSheet = new() { Shader = Skin.LoadShader("event_print") };
    private static readonly ShaderMaterial Picture = Skin.MakeFilter(Skin.LoadShader("event_picture"), PictureKind.Room);
    private static readonly StringName[] FontSizes =
    [
        "normal_font_size", "bold_font_size", "italics_font_size", "bold_italics_font_size", "mono_font_size",
    ];

    private static readonly ConditionalWeakTable<NEventLayout, Page> Pages = new();

    private static NEventLayout? _layout;
    private static Vector2 _view;
    private static float _pan;
    private static float _drop;

    /// <summary>Whether the player is at an event with a page, even if another screen covers it.</summary>
    public static bool IsBehind => GodotObject.IsInstanceValid(_layout) && _layout!.IsInsideTree();

    private sealed record Page(
        VBoxContainer Column, ColorRect Sheet, Label Title, RichTextLabel Text, Label Shared, Control Options);

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NEventLayout._Ready))]
    private static void BeforeReady(NEventLayout __instance)
    {
        if (__instance is NCombatEventLayout)
        {
            PrintOverFight(__instance);
        }
        else if (__instance.GetNodeOrNull<TextureRect>("%Portrait") is { } portrait
            && __instance.GetNodeOrNull<VBoxContainer>("VBoxContainer") is { } column)
        {
            RoomTable.Lay((Control)__instance.GetParent().Owner, 0);
            Page page = PrintPage(__instance, column);
            __instance.MoveChild(page.Sheet, 0);
            ClipPicture(__instance, portrait, 1);
            // They cover the table, which the player can flick wherever there is nothing to press.
            __instance.MouseFilter = Control.MouseFilterEnum.Ignore;
            __instance.GetParent<Control>().MouseFilter = Control.MouseFilterEnum.Ignore;
            if (__instance.GetNodeOrNull<Control>("%VfxContainer") is { } effects)
            {
                effects.MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Disabled;
            }
            Pages.Add(__instance, page);
            _layout = __instance;
            _view = Vector2.Zero;
            Update();
        }
    }

    /// <summary>Runs every frame of a run, after the table has moved.</summary>
    public static void Update()
    {
        if (!IsBehind)
        {
            return;
        }
        NEventLayout layout = _layout!;
        // The last page of a run covers the room with its own table, and a painting covers it with itself.
        Layers.Put(layout, FarSide.IsEnding || LookingUp.IsBehind ? Layers.Table : Layers.Screens);
        Vector2 view = layout.GetViewportRect().Size;
        if (view == _view && TableView.Pan == _pan && TableView.Drop == _drop)
        {
            return;
        }
        (_view, _pan, _drop) = (view, TableView.Pan, TableView.Drop);
        float scale = Mathf.Min(1f, (view.X / 2f - ScreenMargin - Left) / (ColumnLeft + ColumnWidth - Print.Position.X));
        Vector2 corner = view / 2f + new Vector2(Left, _drop)
            - new Vector2(Print.Position.X, Stage.Y / 2f) * scale;
        layout.Scale = Vector2.One * scale;
        layout.Position = corner + LayoutOffset * scale + new Vector2(TableView.PanAt(PanRow), 0f);
        // Rain and other effects still fill the screen.
        if (layout.GetNodeOrNull<Control>("%VfxContainer") is { } effects)
        {
            effects.Scale = Vector2.One / scale;
            effects.Position = -(corner / scale + LayoutOffset);
        }
    }

    private static Page PrintPage(NEventLayout layout, VBoxContainer column)
    {
        column.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        column.GrowHorizontal = Control.GrowDirection.End;
        column.Position = new Vector2(ColumnLeft, ColumnTop) - LayoutOffset;
        column.Size = new Vector2(ColumnWidth, 0f);
        column.AddThemeConstantOverride("separation", Separation);
        column.MouseFilter = Control.MouseFilterEnum.Ignore;

        MegaLabel title = column.GetNode<MegaLabel>("%Title");
        Paper.PrintTitle(title, Skin.Ink);
        // The story turns around by itself in languages that are read from right to left.
        HorizontalAlignment start = LocManager.Instance.IsRtl ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        title.HorizontalAlignment = start;
        title.MaxFontSize = TitleSize;
        title.CustomMinimumSize = title.CustomMinimumSize with { X = TextWidth };
        title.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;

        RichTextLabel text = column.GetNode<RichTextLabel>("%EventDescription");
        Paper.PrintText(text);
        text.HorizontalAlignment = HorizontalAlignment.Left;
        text.VerticalAlignment = VerticalAlignment.Top;
        text.MouseFilter = Control.MouseFilterEnum.Ignore;
        text.CustomMinimumSize = new Vector2(TextWidth, MinTextHeight);
        text.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;

        Label shared = column.GetNode<Label>("%SharedEventLabel");
        shared.AddThemeColorOverride("font_color", SharedColor);
        shared.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        shared.HorizontalAlignment = start;

        Control spacer = column.GetNode<Control>("Spacer");
        spacer.CustomMinimumSize = new Vector2(0f, SheetBottom + OptionGap - Separation * 2f);
        spacer.MouseFilter = Control.MouseFilterEnum.Ignore;
        Control options = column.GetNode<Control>("%OptionsContainer");
        options.MouseFilter = Control.MouseFilterEnum.Ignore;
        options.AddThemeConstantOverride("separation", Separation);

        ColorRect sheet = Paper.Make();
        layout.AddChild(sheet);
        ColorRect line = Paper.MakeLine(new Rect2(SheetLeft, SheetTop + title.CustomMinimumSize.Y + 2f, TextWidth, 1.5f));
        sheet.AddChild(line);

        Page page = new(column, sheet, title, text, shared, options);
        column.SortChildren += () => PlaceSheet(page);
        return page;
    }

    /// <summary>The sheet is as tall as what is printed on it.</summary>
    private static void PlaceSheet(Page page)
    {
        Control last = page.Shared.Visible ? page.Shared : page.Text;
        page.Sheet.Position = page.Column.Position - new Vector2(SheetLeft, SheetTop);
        page.Sheet.Size = new Vector2(
            SheetLeft + ColumnWidth, SheetTop + last.Position.Y + last.Size.Y + SheetBottom);
    }

    /// <summary>
    /// Moves the vanilla picture into a print. Effects that events add to the picture stay on the same spot of it.
    /// </summary>
    private static void ClipPicture(NEventLayout layout, TextureRect portrait, int index)
    {
        ColorRect print = new()
        {
            Name = "CsUiPrint",
            Material = PrintSheet,
            MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Disabled,
            Position = Print.Position - LayoutOffset,
            Size = Print.Size,
            PivotOffset = Print.Size / 2f,
            RotationDegrees = PrintTilt,
        };
        layout.AddChild(print);
        layout.MoveChild(print, index);
        // Unlike ClipContents, this also cuts along the edges of a rotated print. The margin covers the rough cut.
        ColorRect window = new()
        {
            ClipChildren = CanvasItem.ClipChildrenMode.Only,
            ShowBehindParent = true,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = Vector2.One * PrintMargin / 2f,
            Size = print.Size - Vector2.One * PrintMargin,
        };
        print.AddChild(window);

        portrait.Reparent(window, keepGlobalTransform: false);
        portrait.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        portrait.PivotOffset = Vector2.Zero;
        portrait.Scale = Vector2.One * PictureScale;
        portrait.Position = window.Size / 2f - PictureMiddle * PictureScale;
        portrait.Material = Picture;

        ColorRect clip = Paper.MakeClip(ClipPosition);
        clip.Scale = Vector2.One * 1.5f;
        print.AddChild(clip);
    }

    /// <summary>Long stories are printed smaller, so that all choices stay on the screen.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(NEventLayout.AddOptions))]
    private static void AfterAddOptions(NEventLayout __instance)
    {
        if (!Pages.TryGetValue(__instance, out Page? page))
        {
            return;
        }
        float room = RoomForText(page);
        SetTextSize(page.Text, SmallestTextSize);
        if (page.Text.GetContentHeight() > room)
        {
            foreach (NEventOptionButton button in __instance.OptionButtons)
            {
                EventOptions.Tighten(button);
            }
            room = RoomForText(page);
        }
        int size = TextSize;
        SetTextSize(page.Text, size);
        while (size > SmallestTextSize && page.Text.GetContentHeight() > room)
        {
            SetTextSize(page.Text, --size);
        }
        page.Text.CustomMinimumSize = new Vector2(TextWidth, Mathf.Min(MinTextHeight, room));
        page.Column.QueueSort();
    }

    private static float RoomForText(Page page)
    {
        float room = ColumnBottom - ColumnTop;
        foreach (Node node in page.Column.GetChildren())
        {
            if (node is Control { Visible: true } part)
            {
                room -= part == page.Text ? 0f : part.GetCombinedMinimumSize().Y + Separation;
            }
        }
        return room;
    }

    private static void SetTextSize(RichTextLabel text, int size)
    {
        foreach (StringName name in FontSizes)
        {
            text.AddThemeFontSizeOverride(name, size);
        }
    }

    /// <summary>Vanilla shows no health before the fight, because the bar at the top has it.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCombatEventLayout), nameof(NCombatEventLayout.SetEvent))]
    private static void AfterSetEvent(NCombatEventLayout __instance)
    {
        if (__instance.EmbeddedCombatRoom is not { } room || !TablePatch.HasFarSide(room))
        {
            return;
        }
        foreach (NCreature creature in room.CreatureNodes)
        {
            if (LocalContext.IsMe(creature.Entity))
            {
                NCreatureStateDisplay display = creature.GetNode<NCreatureStateDisplay>("%HealthBar");
                display.Visible = true;
                display.Modulate = Colors.White;
            }
        }
    }

#if !GAME_111
    /// <summary>The health that is already there does not appear again when the fight starts.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.AnimateInStateDisplayForCombatStart))]
    private static bool BeforeAnimateIn(NCreature __instance) =>
        NEventRoom.Instance?.EmbeddedCombatRoom is not { } room || !TablePatch.HasFarSide(room)
        || !LocalContext.IsMe(__instance.Entity);
#endif

    /// <summary>The Architect only talks, so there is no story to print. Runs whenever the story changes.</summary>
    [HarmonyPostfix]
    [HarmonyPatch("AnimateIn")]
    private static void AfterAnimateIn(NEventLayout __instance)
    {
        if (__instance is NCombatEventLayout)
        {
            RichTextLabel text = __instance.GetNode<RichTextLabel>("%EventDescription");
            text.GetNode<CanvasItem>(Paper.NodeName).Visible = !string.IsNullOrWhiteSpace(text.GetParsedText());
        }
    }

    /// <summary>Before a fight, the story is a slip of paper over the enemies.</summary>
    private static void PrintOverFight(NEventLayout layout)
    {
        RichTextLabel text = layout.GetNode<RichTextLabel>("%EventDescription");
        Paper.PrintText(text);
        text.HorizontalAlignment = HorizontalAlignment.Left;
        text.MouseFilter = Control.MouseFilterEnum.Ignore;
        text.CustomMinimumSize = new Vector2(StoryWidth, 0f);
        text.OffsetLeft = StoryMiddle - StoryWidth / 2f;
        text.OffsetRight = StoryMiddle + StoryWidth / 2f;
        text.OffsetTop = 172f;
        text.OffsetBottom = text.OffsetTop;
        ColorRect sheet = Paper.Make();
        sheet.ShowBehindParent = true;
        text.AddChild(sheet);
        sheet.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        sheet.OffsetLeft = -StoryMargin;
        sheet.OffsetTop = -24f;
        sheet.OffsetRight = StoryMargin;
        sheet.OffsetBottom = 26f;

        Control options = layout.GetNode<Control>("%OptionsContainer");
        options.AddThemeConstantOverride("separation", Separation);
    }
}
