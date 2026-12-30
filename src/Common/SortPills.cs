using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;

namespace CsUi;

/// <summary>
/// The buttons that sort cards as small pills around their name and arrow. In a list they are the titles of what is
/// below them, with a line to the edge. The search bar is a strip of paper with a line to write on.
/// </summary>
[HarmonyPatch]
internal static class SortPills
{
    private const float Height = 34f;

    // The top of the row of buttons above cards on the table. The relics are above it outside of fights and the map.
    private const float Top = 14f;
    private const float TopBelowRelics = 160f;
    private const float Pad = 16f;
    private const float ArrowSize = 22f;
    private const int Gap = 8;
    private const float SearchClearWidth = 44f;
    private static readonly Color Line = new("a88c5c", 0.6f);
    private static readonly Color Faded = new("6f8686");
    private static readonly Color Marked = new("8fd3d3");
    private static readonly Color LitInk = new("128a97");

    /// <summary>
    /// Vanilla scrolls the sort buttons with the cards. Here they stay above the table. Call this before the _Ready of the
    /// screen.
    /// </summary>
    public static void PinAboveTable(Control screen)
    {
        Control buttons = screen.GetNode<Control>("CardGrid/ScrollContainer/SortingOptions");
        buttons.Reparent(screen, keepGlobalTransform: false);
        float height = buttons.OffsetBottom - buttons.OffsetTop;
        buttons.OffsetTop = FarSide.IsOnTable ? Top : TopBelowRelics;
        buttons.OffsetBottom = buttons.OffsetTop + height;
        buttons.OffsetLeft = 0f;
        buttons.OffsetRight = FarSide.IsOnTable && !FarSide.IsEnding ? -Dossier.Width : 0f;
        buttons.MouseFilter = Control.MouseFilterEnum.Ignore;
        buttons.GetNode<CanvasItem>("SortingBg").Visible = false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardViewSortButton), nameof(NCardViewSortButton._Ready))]
    private static void AfterSort(NCardViewSortButton __instance, Control ____button, Label ____label, TextureRect ____sortIcon)
    {
        bool isTitle = __instance.GetParent() is VBoxContainer;
        // Vanilla keeps animating its image and its material.
        ____button.Visible = false;

        ShaderMaterial paper = PaperButton.MakePill();
        ColorRect pill = new() { Name = "CsUiPill", Material = paper, MouseFilter = Control.MouseFilterEnum.Ignore };
        __instance.AddChild(pill);
        __instance.MoveChild(pill, 0);
        pill.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        ColorRect line = new() { Color = Line, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = isTitle };
        __instance.AddChild(line);
        __instance.MoveChild(line, 0);

        Paper.PrintTitle(____label, Skin.Ink);
        ____label.CustomMinimumSize = Vector2.Zero;
        ____label.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        ____sortIcon.Modulate = Skin.Ink;
        ____sortIcon.CustomMinimumSize = Vector2.One * ArrowSize;
        ____sortIcon.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;

        HBoxContainer row = ____label.GetParent<HBoxContainer>();
        row.CustomMinimumSize = Vector2.Zero;
        row.AddThemeConstantOverride("separation", Gap);
        row.Alignment = isTitle ? BoxContainer.AlignmentMode.Begin : BoxContainer.AlignmentMode.Center;
        row.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        row.OffsetLeft = isTitle ? Pad : 0f;
        row.SortChildren += Place;

        __instance.Connect(NClickableControl.SignalName.Focused, Callable.From<NClickableControl>(_ => Show(PaperButton.State.Lit)));
        __instance.Connect(NClickableControl.SignalName.Unfocused, Callable.From<NClickableControl>(_ => Show(PaperButton.State.Resting)));
        __instance.Connect(NClickableControl.SignalName.MousePressed, Callable.From<InputEvent>(_ => Show(PaperButton.State.Pressed)));
        __instance.Connect(NClickableControl.SignalName.Released, Callable.From<NClickableControl>(_ => Show(PaperButton.State.Lit)));

        void Show(PaperButton.State state) => PaperButton.Show(paper, state);

        void Place()
        {
            float width = ____label.Size.X + Gap + ArrowSize + 2f * Pad;
            float middle = row.Size.Y / 2f;
            Rect2 rect = new(row.Position.X + ____label.Position.X - Pad, middle - Height / 2f, width, Height);
            PaperButton.Place(paper, rect);
            line.Position = new Vector2(rect.End.X + 8f, middle - 1f);
            line.Size = new Vector2(Mathf.Max(0f, __instance.Size.X - line.Position.X), 2f);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NSearchBar), nameof(NSearchBar._Ready))]
    private static void BeforeSearch(NSearchBar __instance)
    {
        ColorRect paper = Paper.Make();
        __instance.AddChild(paper);
        __instance.MoveChild(paper, 0);
        paper.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        ColorRect line = new() { Color = Skin.Ink, MouseFilter = Control.MouseFilterEnum.Ignore };
        paper.AddChild(line);
        line.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        line.OffsetLeft = 14f;
        line.OffsetRight = -SearchClearWidth;
        line.OffsetTop = -9.5f;
        line.OffsetBottom = -8f;

        LineEdit text = __instance.GetNode<LineEdit>("TextArea");
        StyleBoxEmpty margins = new() { ContentMarginLeft = 16f, ContentMarginRight = SearchClearWidth, ContentMarginBottom = 6f };
        text.AddThemeStyleboxOverride("normal", margins);
        text.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        text.AddThemeColorOverride("font_color", Skin.Ink);
        text.AddThemeColorOverride("font_selected_color", Skin.Ink);
        text.AddThemeColorOverride("font_placeholder_color", Faded);
        text.AddThemeColorOverride("caret_color", Skin.Ink);
        text.AddThemeColorOverride("selection_color", Marked);
        text.AddThemeFontSizeOverride("font_size", 22);
        text.FocusEntered += () => line.Color = LitInk;
        text.FocusExited += () => line.Color = Skin.Ink;

        TextureRect clear = __instance.GetNode<TextureRect>("ClearButton/Image");
        clear.SelfModulate = Skin.Ink;
        clear.Scale = Vector2.One;
        clear.SetAnchorsPreset(Control.LayoutPreset.Center);
        clear.CustomMinimumSize = Vector2.Zero;
        clear.OffsetLeft = clear.OffsetTop = -12f;
        clear.OffsetRight = clear.OffsetBottom = 12f;
    }
}
