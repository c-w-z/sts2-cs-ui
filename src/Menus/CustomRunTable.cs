using System;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.CustomRun;

namespace CsUi;

/// <summary>
/// The custom run screen as a table: a window for the mode and the seed, the ascension, and the cards of the characters
/// on the left, and a window that lists the modifiers on the right.
/// </summary>
[HarmonyPatch(typeof(NCustomRunScreen))]
internal static class CustomRunTable
{
    private const float LeftMiddle = 520f;
    private const float WindowHalfWidth = 370f;
    private const float WindowBottom = 563f;
    private const float WindowTop = 398f;
    private const float WindowTopWithPlayers = 100f;
    private const float SettingsTop = 480f;
    private const float SettingsHeight = 64f;
    private const float PlayersTop = 170f;
    private const float PlayersHeight = 300f;
    private const float AscensionBottom = 772f;
    private const float CardsBottom = 958f;
    private const float RowWidth = 860f;

    // A strip that scrolls has arrows at its ends, which stay clear of the button that leads back.
    private const float StripMiddle = 538f;
    private const float StripScale = 0.84f;
    private const float StripGap = 10f;

    // Without other players the window is low, and everything on the left moves up to the middle.
    private const float AloneShift = -122f;

    private static readonly Rect2 ListWindow = new(-8f, 100f, 796f, 850f);
    private const float ListTitleLeft = 62f;
    private const float ScrollbarInset = 34f;

    private static readonly Color ModeColor = new("e2cb1c");
    private static readonly Color ModifiersColor = new("18c1d0");
    private static readonly Color DisclaimerColor = new("f2868a");
    private static readonly Color Placeholder = new("5f8289");

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NCustomRunScreen._Ready))]
    private static void BeforeReady(NCustomRunScreen __instance)
    {
        Control screen = __instance;
        Backdrop.LayTable(screen);
        SetLeft(screen.GetNode<Control>("LeftContainer"));
        SetRight(screen.GetNode<Control>("%RightContainer"));

        Label disclaimer = screen.GetNode<Label>("%Disclaimer");
        Paper.PrintTitle(disclaimer, DisclaimerColor);
        disclaimer.AddThemeColorOverride("font_outline_color", Skin.Ink);
        disclaimer.AddThemeConstantOverride("outline_size", 6);

        WaitingNotice.Print(screen.GetNode<Control>("%ReadyAndWaitingPanel"), screen.GetNode<Label>("%ReadyAndWaitingPanel/WaitingForReady"));
    }

    private static void SetLeft(Control left)
    {
        Control window = MakeHolder(left);
        ColorRect face = VerbWindow.Open(window);
        WindowTile.Hang(face, VerbGlyph.Make(VerbGlyph.Kind.Feather), ModeColor);

        Label title = left.GetNode<Label>("%CustomModeTitle");
        VerbWindow.PrintTitle(title);
        title.AddThemeFontSizeOverride("font_size", 32);
        title.HorizontalAlignment = HorizontalAlignment.Left;
        title.SetAnchorsPreset(Control.LayoutPreset.TopLeft);

        HBoxContainer settings = left.GetNode<HBoxContainer>("HBoxContainer");
        settings.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        settings.Position = new Vector2(LeftMiddle - 340f, SettingsTop);
        settings.Size = new Vector2(680f, SettingsHeight);
        Control dropdown = left.GetNode<Control>("%GameModeDropdown");
        dropdown.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        dropdown.Position = settings.Position;
        Label seed = left.GetNode<Label>("%SeedLabel");
        Paper.PrintTitle(seed, SettingsWindow.Title);
        PrintInput(left.GetNode<LineEdit>("%SeedInput"));

        Control ascension = left.GetNode<Control>("%AscensionPanel");
        ascension.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        ascension.Position = new Vector2(LeftMiddle - AscensionWindow.Size.X / 2f, AscensionBottom - AscensionWindow.Size.Y);
        ascension.Size = AscensionWindow.Size;

        HBoxContainer cards = left.GetNode<HBoxContainer>("CharSelectButtons/ButtonContainer");
        Control row = left.GetNode<Control>("CharSelectButtons");
        row.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        row.Position = new Vector2(LeftMiddle - row.Size.X / 2f, CardsBottom);
        cards.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        cards.OffsetTop = -cards.Size.Y;
        cards.OffsetBottom = 0f;
        CharacterRow.Fit(cards, RowWidth);
        cards.TreeEntered += () => Callable.From(PlaceStrip).CallDeferred();

        Control players = left.GetNode<Control>("%RemotePlayerContainer");
        players.Position = new Vector2(LeftMiddle - players.Size.X / 2f, PlayersTop);
        players.Size = new Vector2(players.Size.X, PlayersHeight);
        players.VisibilityChanged += Place;
        Place();

        void PlaceStrip()
        {
            if (!GodotObject.IsInstanceValid(cards) || CharacterRow.StripOf(cards) == null)
            {
                return;
            }
            // The strip and its arrows are placed around the middle of the row.
            row.PivotOffset = row.Size / 2f;
            row.Scale = Vector2.One * StripScale;
            row.Position = new Vector2(StripMiddle, CardsBottom + StripGap * StripScale) - row.Size / 2f;
        }

        void Place()
        {
            float top = players.Visible ? WindowTopWithPlayers : WindowTop;
            window.Position = new Vector2(LeftMiddle - WindowHalfWidth, top);
            window.Size = new Vector2(2f * WindowHalfWidth, WindowBottom - top);
            title.Position = window.Position + new Vector2(66f, 2f);
            title.Size = new Vector2(2f * WindowHalfWidth - 80f, VerbWindow.TitleHeight - 14f);
            left.OffsetTop = left.OffsetBottom = players.Visible ? 0f : AloneShift;
        }
    }

    private static void SetRight(Control right)
    {
        Control window = MakeHolder(right);
        window.Position = ListWindow.Position;
        window.Size = ListWindow.Size;
        WindowTile.Hang(VerbWindow.Open(window), VerbGlyph.Make(VerbGlyph.Kind.TwoCards), ModifiersColor);

        HBoxContainer head = right.GetNode<HBoxContainer>("HBoxContainer");
        head.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        head.Position = ListWindow.Position + new Vector2(ListTitleLeft, 1f);
        head.Size = new Vector2(ListWindow.Size.X - ListTitleLeft - 14f, 50f);
        Label title = right.GetNode<Label>("%ModifiersTitle");
        VerbWindow.PrintTitle(title);
        title.AddThemeFontSizeOverride("font_size", 32);
        title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        title.SizeFlagsVertical = Control.SizeFlags.Fill;

        Control list = right.GetNode<Control>("%ModifiersList");
        list.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        list.Position = ListWindow.Position + new Vector2(18f, VerbWindow.TitleHeight + 6f);
        list.Size = ListWindow.Size - new Vector2(80f, VerbWindow.TitleHeight + 16f);
        Control scrollbar = list.GetNode<Control>("ScrollContainer/Scrollbar");
        scrollbar.OffsetTop += ScrollbarInset;
        scrollbar.OffsetBottom -= ScrollbarInset;
        list.GetNode<Container>("ScrollContainer/Mask/Content").AddThemeConstantOverride("separation", 0);
    }

    private static Control MakeHolder(Control parent)
    {
        Control holder = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        parent.AddChild(holder);
        parent.MoveChild(holder, 0);
        return holder;
    }

    private static void PrintInput(LineEdit input)
    {
        StyleBoxFlat slot = (StyleBoxFlat)PaperWidgets.Slot.Duplicate();
        slot.ContentMarginLeft = slot.ContentMarginRight = 14f;
        slot.ContentMarginTop = slot.ContentMarginBottom = 8f;
        StyleBoxFlat lit = (StyleBoxFlat)slot.Duplicate();
        lit.DrawCenter = false;
        lit.BorderColor = PaperWidgets.Hover;
        input.AddThemeStyleboxOverride("normal", slot);
        input.AddThemeStyleboxOverride("read_only", slot);
        input.AddThemeStyleboxOverride("focus", lit);
        input.AddThemeColorOverride("font_color", Aspects.NumberColor);
        input.AddThemeColorOverride("font_uneditable_color", Aspects.NumberColor);
        input.AddThemeColorOverride("font_placeholder_color", Placeholder);
        input.AddThemeColorOverride("caret_color", Aspects.NumberColor);
        input.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCustomRunRandomizeButton), nameof(NCustomRunRandomizeButton._Ready))]
    private static void BeforeRandomize(NCustomRunRandomizeButton __instance)
    {
        TextureRect image = __instance.GetNode<TextureRect>("Background");
        PaperButton.Print(image, new Rect2(Vector2.Zero, __instance.CustomMinimumSize).Grow(-5f));
        MegaRichTextLabel label = __instance.GetNode<MegaRichTextLabel>("Label");
        label.AddThemeColorOverride("default_color", Skin.Ink);
        label.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        label.AddThemeConstantOverride("outline_size", 0);
        label.ApplyLocaleFontSubstitution(FontType.Bold, "normal_font");
        label.MaxFontSize = 22;
    }
}

/// <summary>A drawn sign on the tile over the corner of a window.</summary>
internal static class WindowTile
{
    public static void Hang(ColorRect window, Material glyph, Color color)
    {
        VerbWindow.HangTile(window, Skin.BlankSquare, color);
        window.GetChild(0).GetChild<TextureRect>(0).Material = glyph;
    }
}

/// <summary>The notice that other players are not ready yet, as a title bar across the screen.</summary>
internal static class WaitingNotice
{
    private const float HalfHeight = 36f;

    public static void Print(Control panel, Control text)
    {
        panel.GetNode<CanvasItem>("Background").Visible = false;
        ColorRect strip = new() { Material = VerbWindow.MakeTitleStrip(), MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddChild(strip);
        panel.MoveChild(strip, 0);
        strip.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.HcenterWide);
        strip.OffsetTop = -HalfHeight;
        strip.OffsetBottom = HalfHeight;
        text.AddThemeColorOverride("default_color", SettingsWindow.Title);
        text.AddThemeColorOverride("font_color", SettingsWindow.Title);
        text.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        text.AddThemeConstantOverride("outline_size", 0);
        text.AddThemeFontSizeOverride("font_size", 32);
    }
}

/// <summary>
/// Modifiers as rows with an aspect tile, whose color tells good ones from bad ones. Rows that are on are lit.
/// </summary>
[HarmonyPatch]
internal static class ModifierRows
{
    public const float TileSize = 42f;

    private const float IconShare = 0.8f;
    private const string BandName = "CsUiBand";
    private const int TextSize = 22;

    private static readonly Color Lit = new("18c1d0", 0.17f);
    private static readonly Color Separator = new("5f9aa3", 0.16f);
    private static readonly Color HoverColor = new("8fd3d3", 0.2f);

    // The color tag that vanilla puts around the name, and the colors for the name and for the tile.
    private static readonly (string Tag, string Name, Color Tile) Good = ("green", "8fe0b0", new Color("3fce8e"));
    private static readonly (string Tag, string Name, Color Tile) Bad = ("red", "f2868a", new Color("f2606a"));
    private static readonly (string Tag, string Name, Color Tile) Other = ("blue", "9fdfe2", new Color("18c1d0"));

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NRunModifierTickbox), nameof(NRunModifierTickbox._Ready))]
    private static void BeforeReady(NRunModifierTickbox __instance)
    {
        ColorRect band = new() { Name = BandName, Color = Lit, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        __instance.AddChild(band);
        __instance.MoveChild(band, 0);
        __instance.GetNode<ColorRect>("Highlight").Color = HoverColor;
        __instance.AddThemeConstantOverride("margin_top", 5);
        __instance.AddThemeConstantOverride("margin_bottom", 5);
        Control row = __instance;
        row.Draw += () => row.DrawLine(new Vector2(0f, row.Size.Y), row.Size, Separator, 1f);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NRunModifierTickbox), nameof(NRunModifierTickbox._Ready))]
    private static void AfterReady(NRunModifierTickbox __instance, MegaRichTextLabel ____label)
    {
        if (__instance.Modifier is not { } modifier)
        {
            return;
        }
        PrintName(____label, modifier, LooksOf(modifier).Tag);
        HBoxContainer row = __instance.GetNode<HBoxContainer>("HBoxContainer");
        row.AddThemeConstantOverride("separation", 10);
        Control holder = MakeTile(modifier);
        row.AddChild(holder);
        row.MoveChild(holder, 1);
    }

    private static (string Tag, string Name, Color Tile) LooksOf(ModifierModel modifier)
    {
        return ModelDb.GoodModifiers.Any(IsSame) ? Good : ModelDb.BadModifiers.Any(IsSame) ? Bad : Other;

        bool IsSame(ModifierModel other) => other.GetType() == modifier.GetType();
    }

    /// <summary>Prints a text in which vanilla put a tag around the name of a modifier.</summary>
    public static void PrintName(MegaRichTextLabel label, ModifierModel modifier, string tag)
    {
        SettingsWindow.PrintLight(label, SettingsWindow.Text);
        label.AddThemeFontSizeOverride("normal_font_size", TextSize);
        label.Text = label.Text
            .ReplaceFirst($"[{tag}]", $"[color=#{LooksOf(modifier).Name}]")
            .ReplaceFirst($"[/{tag}]", "[/color]");
    }

    /// <summary>The aspect tile of a modifier in the middle of a holder for containers.</summary>
    public static Control MakeTile(ModifierModel modifier)
    {
        Color color = LooksOf(modifier).Tile;
        Control holder = new()
        {
            CustomMinimumSize = Vector2.One * TileSize,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        ColorRect tile = Aspects.MakeTile(TileSize);
        TextureRect icon = new()
        {
            Texture = modifier.Icon,
            Material = SmallCard.IconPrint(color),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = tile.Size * IconShare,
            Position = tile.Size * (1f - IconShare) / 2f,
        };
        tile.AddChild(icon);
        holder.AddChild(tile);
        Aspects.Print(tile, icon, color, Aspects.Pattern.Circle);
        return holder;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTickbox), nameof(NTickbox.IsTicked), MethodType.Setter)]
    private static void AfterTick(NTickbox __instance, bool value)
    {
        if (__instance is NRunModifierTickbox && __instance.GetNodeOrNull<ColorRect>(BandName) is { } band)
        {
            band.Visible = value;
        }
    }

    private static string ReplaceFirst(this string text, string old, string replacement)
    {
        int at = text.IndexOf(old, StringComparison.Ordinal);
        return at < 0 ? text : string.Concat(text.AsSpan(0, at), replacement, text.AsSpan(at + old.Length));
    }
}
