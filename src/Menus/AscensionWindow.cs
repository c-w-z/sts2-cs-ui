using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Runs;

namespace CsUi;

/// <summary>
/// The ascension as the window of a verb: a flame in the corner, the name of the level in the title bar, and the level
/// in a black slot between two arrows, next to what it does.
/// </summary>
[HarmonyPatch(typeof(NAscensionPanel))]
internal static class AscensionWindow
{
    public static readonly Vector2 Size = new(660f, 164f);

    /// <summary>The window ends this far above the lower edge of the panel, to leave room for a card that is held up.</summary>
    public const float Lift = 18f;

    private const float TitleHeight = 50f;
    private const float TileSize = 62f;
    private const float IconShare = 0.742f;
    private const float TitleLeft = 62f;
    private const float Padding = 14f;
    private const float ArrowWidth = 46f;
    private const float SlotWidth = 72f;
    private const float SlotHeight = 54f;
    private const float GlyphSize = 38f;
    private const int TextSize = 24;

#if GAME_111
    private const string LevelPath = "AscensionIconContainer";
    private const string NumberPath = "AscensionIcon/AscensionLevel";
#else
    private const string LevelPath = "AscensionContainer";
    private const string NumberPath = "AscensionLevel";
#endif

    private static readonly Vector2 TilePosition = new(-14f, -12f);
    private static readonly Color Alone = new("f2743a");
    private static readonly Color Together = new("18c1d0");
    private static readonly Color TextColor = new("a9ccd2");

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NAscensionPanel._Ready))]
    private static void BeforeReady(NAscensionPanel __instance)
    {
        // The buttons keep the material that they find in their _Ready, which runs before the one of the panel.
        __instance.GetNode<CanvasItem>("Background").Visible = false;

        Control window = new() { Name = "CsUiAscension", MouseFilter = Control.MouseFilterEnum.Ignore };
        __instance.AddChild(window);
        __instance.MoveChild(window, 0);
        window.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        window.OffsetLeft = -Size.X / 2f;
        window.OffsetRight = Size.X / 2f;
        window.OffsetTop = -Size.Y - Lift;
        window.OffsetBottom = -Lift;
        ColorRect face = VerbWindow.Open(window, TitleHeight);
        ((ShaderMaterial)face.Material).SetShaderParameter("line_start", TitleLeft - 8f);

        HBoxContainer row = __instance.GetNode<HBoxContainer>("HBoxContainer");
        row.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        row.OffsetLeft = -Size.X / 2f + Padding;
        row.OffsetRight = Size.X / 2f - Padding;
        row.OffsetTop = -Size.Y - Lift + TitleHeight;
        row.OffsetBottom = -Lift;
        row.AddThemeConstantOverride("separation", 0);
        Control text = row.GetNode<Control>("AscensionDescription");
        row.MoveChild(text, row.GetChildCount() - 1);
        text.CustomMinimumSize = Vector2.Zero;
        text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        PlaceGlyph(row, "GlyphHolderLeft", "%LeftTabIcon");
        PlaceGlyph(row, "GlyphHolderRight", "%RightTabIcon");
        row.GetNode<Control>("LeftArrowContainer").CustomMinimumSize = new Vector2(ArrowWidth, 0f);
        row.GetNode<Control>("RightArrowContainer").CustomMinimumSize = new Vector2(ArrowWidth, 0f);

        Control level = row.GetNode<Control>(LevelPath);
        level.CustomMinimumSize = new Vector2(SlotWidth, 0f);
        Panel slot = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        slot.AddThemeStyleboxOverride("panel", PaperWidgets.Slot);
        level.AddChild(slot);
        level.MoveChild(slot, 0);
        slot.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.HcenterWide);
        slot.OffsetTop = -SlotHeight / 2f;
        slot.OffsetBottom = SlotHeight / 2f;
        MegaLabel number = level.GetNode<MegaLabel>(NumberPath);
        PaperWidgets.PrintValue(number);
        number.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        MegaRichTextLabel description = text.GetNode<MegaRichTextLabel>("Description");
        description.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        description.OffsetLeft = Padding;
        description.OffsetTop = 6f;
        description.OffsetBottom = -10f;
        description.VerticalAlignment = VerticalAlignment.Center;
        description.AddThemeColorOverride("default_color", TextColor);
        description.AddThemeFontSizeOverride("normal_font_size", TextSize);
        description.AddThemeFontSizeOverride("bold_font_size", TextSize);
        description.AutoSizeEnabled = true;
        description.MaxFontSize = TextSize;
        description.MinFontSize = 15;

        // A copy keeps the font that vanilla chose for the level.
        MegaLabel title = new()
        {
            Name = "CsUiTitle",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = new Vector2(TitleLeft, 2f),
            Size = new Vector2(Size.X - TitleLeft - Padding, TitleHeight - 14f),
            MinFontSize = 18,
            MaxFontSize = 27,
        };
        title.AddThemeFontOverride("font", number.GetThemeFont("font"));
        window.AddChild(title);
        VerbWindow.PrintTitle(title);
    }

    private static void PlaceGlyph(HBoxContainer row, string holderName, string iconName)
    {
        Control icon = row.GetNode<Control>(iconName);
        icon.CustomMinimumSize = Vector2.One * GlyphSize;
        icon.SetAnchorsPreset(Control.LayoutPreset.Center);
        icon.OffsetLeft = icon.OffsetTop = -GlyphSize / 2f;
        icon.OffsetRight = icon.OffsetBottom = GlyphSize / 2f;
        Control holder = row.GetNode<Control>(holderName);
        holder.CustomMinimumSize = new Vector2(GlyphSize, 0f);
        holder.Visible = icon.Visible;
        icon.VisibilityChanged += () => holder.Visible = icon.Visible;
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NAscensionPanel._Ready))]
#if GAME_111
    private static void AfterReady(NAscensionPanel __instance)
    {
        // Only now, because vanilla looks for the level on the flame.
        Control level = __instance.GetNode<Control>("HBoxContainer/" + LevelPath);
        Control number = level.GetNode<Control>(NumberPath);
        TextureRect flame = level.GetNode<TextureRect>("AscensionIcon");
        number.Reparent(level, keepGlobalTransform: false);
        number.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        flame.Scale = Vector2.One;
#else
    private static void AfterReady(NAscensionPanel __instance, TextureRect ____standardIcon, TextureRect ____blitzIcon)
    {
#endif
        ColorRect tile = Aspects.MakeTile(TileSize);
        tile.Position = TilePosition;
        __instance.GetNode("CsUiAscension").AddChild(tile);
        ShaderMaterial print = SmallCard.IconPrint(Alone, PictureKind.Icon);
#if GAME_111
        Hang(flame);
#else
        Hang(____standardIcon);
        Hang(____blitzIcon);
#endif

        void Hang(TextureRect icon)
        {
            icon.Material = print;
            Aspects.Seat(tile, icon, IconShare);
        }
    }

#if GAME_111
    [HarmonyPostfix]
    [HarmonyPatch("SetFireRed")]
    private static void AfterFireRed(NAscensionPanel __instance) => Print(FlameOf(__instance), Alone);

    [HarmonyPostfix]
    [HarmonyPatch("SetFireBlue")]
    private static void AfterFireBlue(NAscensionPanel __instance) => Print(FlameOf(__instance), Together);

    private static TextureRect FlameOf(NAscensionPanel panel) =>
        Aspects.TileOf(panel.GetNode("CsUiAscension"))!.GetNode<TextureRect>("AscensionIcon");
#else
    [HarmonyPostfix]
    [HarmonyPatch("SetFireRed")]
    private static void AfterFireRed(TextureRect ____standardIcon) => Print(____standardIcon, Alone);

    [HarmonyPostfix]
    [HarmonyPatch("SetFireBlue")]
    private static void AfterFireBlue(TextureRect ____standardIcon) => Print(____standardIcon, Together);
#endif

    private static void Print(TextureRect icon, Color color) =>
        Aspects.Print(icon.GetParent<ColorRect>(), icon, color, Ground.Rays);

    [HarmonyPostfix]
    [HarmonyPatch("RefreshAscensionText")]
#if GAME_111
    private static void AfterRefreshText(NAscensionPanel __instance, MegaRichTextLabel ____info) => PrintLevel(
        __instance, ____info, AscensionHelper.GetTitle(__instance.Ascension), AscensionHelper.GetDescription(__instance.Ascension));
#else
    private static void AfterRefreshText(NAscensionPanel __instance, MegaRichTextLabel ____info, GameMode ____gameMode) => PrintLevel(
        __instance,
        ____info,
        AscensionHelper.GetTitle(__instance.Ascension, ____gameMode),
        AscensionHelper.GetDescription(__instance.Ascension, ____gameMode));
#endif

    private static void PrintLevel(NAscensionPanel panel, MegaRichTextLabel info, LocString title, LocString description)
    {
        panel.GetNode<MegaLabel>("CsUiAscension/CsUiTitle").SetTextAutoSize(title.GetFormattedText());
        info.SetTextAutoSize(description.GetFormattedText());
    }
}

/// <summary>The arrows of the panel. Their _Ready runs before the one of the panel and keeps the material.</summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Nodes.CommonUi.NGoldArrowButton), "_Ready")]
internal static class AscensionArrowPatch
{
    private const float ImageSize = 64f;

    [HarmonyPrefix]
    private static void BeforeReady(MegaCrit.Sts2.Core.Nodes.CommonUi.NGoldArrowButton __instance)
    {
        bool isRight = __instance.Name == "RightArrow";
        if (__instance.GetParent()?.GetParent()?.GetParent() is not NAscensionPanel)
        {
            return;
        }
        TextureRect image = __instance.GetNode<TextureRect>("TextureRect");
        PaperWidgets.Blank(image);
        image.Material = PaperWidgets.MakeArrow(hasDisc: true);
        image.FlipH = isRight;
        image.PivotOffset = Vector2.One * ImageSize / 2f;
        image.OffsetLeft = image.OffsetTop = -ImageSize / 2f;
        image.OffsetRight = image.OffsetBottom = ImageSize / 2f;
    }
}
