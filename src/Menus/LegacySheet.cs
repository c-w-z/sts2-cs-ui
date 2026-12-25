using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace CsUi;

/// <summary>
/// The character select screen as the choice of a legacy: a row of cards in a dark tray in front of the painting, and
/// the chosen one described on a sheet of paper that its relic is clipped to.
/// </summary>
[HarmonyPatch(typeof(NCharacterSelectScreen))]
internal static class LegacySheet
{
    // Places in the info panel, which vanilla slides in from the left. The sheet grows upwards from its lower edge.
    private const float TextLeft = 84f;
    private const float TextWidth = 474f;
    private const float SheetLeft = -28f;
    private const float SheetRight = 584f;
    private const float SheetBottom = 290f;
    private const float PaddingTop = 18f;
    private const float FootHeight = 64f;
    private const float FootGap = 16f;
    private const float FootInset = 4f;
    private const float WornEdge = 2.5f;

    private const float TitleHeight = 66f;
    private const float RelicHeight = 150f;
    private const float RelicCardScale = 1.1f;
    private const float RelicCardTilt = -4f;
    private const float AspectSize = 42f;
    private const float AspectIconScale = 0.76f;
    private const int NumberSize = 28;
    private const int RelicTextSize = 24;

    private const float RowDrop = 14f;
    private const float RowWidth = 1800f;
    private const float TrayTop = -112f;
    private const float TrayOverhang = 20f;
    private const float PlayersBottom = 200f;
    private const float PlayersRight = 1500f;

    // The ascension hangs below the sheet.
    private const float AscensionLeft = 252f;
    private const float AscensionBottom = -240f;

    // The middle of the card in the row of the relic. It reaches over the left edge of the sheet.
    private static readonly Vector2 RelicCardMiddle = new(-122f, 72f);
    private static readonly Vector2 NoticeShift = new(340f, -170f);
    private static readonly Vector2 ClipPosition = new(-108f, -20f);

    private static readonly Color FootColor = new(0.62f, 0.55f, 0.42f, 0.34f);
    private static readonly Color HealthColor = new("f2606a");
    private static readonly Color GoldColor = new("e2cb1c");
    private static readonly Color NumberColor = new("2a5c61");
    private static readonly Color TextColor = new("fff6e2");
    private static readonly Color UnknownRelic = new("7d8a86");

    private const string RelicPath = "InfoPanel/VBoxContainer/Relic";

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NCharacterSelectScreen._Ready))]
    private static void BeforeReady(NCharacterSelectScreen __instance)
    {
        Layout(__instance);
        PrintActs(__instance);
    }

    internal static void Layout(Control screen)
    {
        WriteSheet(screen.GetNode<Control>("InfoPanel"));

        Control row = screen.GetNode<Control>("CharSelectButtons");
        LayTray(screen, row);
        HBoxContainer buttons = row.GetNode<HBoxContainer>("ButtonContainer");
        buttons.OffsetTop += RowDrop;
        buttons.OffsetBottom += RowDrop;
        CharacterRow.Fit(buttons, RowWidth);

        Control ascension = screen.GetNode<Control>("%AscensionPanel");
        ascension.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        ascension.OffsetLeft = AscensionLeft - 960f;
        ascension.OffsetRight = ascension.OffsetLeft + AscensionWindow.Size.X;
        ascension.OffsetBottom = AscensionBottom;
        ascension.OffsetTop = AscensionBottom - AscensionWindow.Size.Y;

        // Beside each other instead of in one column, because the sheet is higher than the vanilla panel.
        Control players = screen.GetNode<Control>("RemotePlayerContainer");
        players.OffsetBottom = PlayersBottom;
        players.OffsetRight = PlayersRight;

        Control notice = screen.GetNode<Control>("ReadyAndWaitingPanel");
        WaitingNotice.Print(notice, screen.GetNode<Control>("%WaitingForPlayers"));
        // Next to the ascension, so that everybody still sees who chose what.
        notice.OffsetLeft += NoticeShift.X;
        notice.OffsetRight += NoticeShift.X;
        notice.OffsetTop += NoticeShift.Y;
        notice.OffsetBottom += NoticeShift.Y;
    }

    private static void WriteSheet(Control panel)
    {
        panel.GetNode<CanvasItem>("NinePatchRect").Visible = false;
        VBoxContainer column = panel.GetNode<VBoxContainer>("VBoxContainer");
        column.Alignment = BoxContainer.AlignmentMode.Begin;
        column.AddThemeConstantOverride("separation", 0);

        ColorRect paper = Paper.Make();
        panel.AddChild(paper);
        panel.MoveChild(paper, 0);
        ColorRect foot = new() { Color = FootColor, MouseFilter = Control.MouseFilterEnum.Ignore };
        paper.AddChild(foot);

        MegaLabel title = column.GetNode<MegaLabel>("Name");
        Paper.PrintTitle(title, Skin.Ink);
        title.CustomMinimumSize = new Vector2(TextWidth, TitleHeight);
        title.MaxFontSize = 46;
        title.MinFontSize = 24;

        RichTextLabel description = column.GetNode<RichTextLabel>("DescriptionLabel");
        PrintText(description);
        description.CustomMinimumSize = new Vector2(TextWidth, 0f);

        Control relic = column.GetNode<Control>("Relic");
        relic.CustomMinimumSize = new Vector2(0f, RelicHeight);
        relic.AddChild(Paper.MakeLine(new Rect2(0f, 13f, TextWidth, 1.5f)));
        MegaRichTextLabel relicText = relic.GetNode<MegaRichTextLabel>("Description");
        PrintText(relicText);
        relicText.Position = new Vector2(0f, 58f);
        relicText.Size = new Vector2(TextWidth, RelicHeight - 58f);
        relicText.MaxFontSize = RelicTextSize;
        relicText.MinFontSize = 16;
        MegaRichTextLabel relicTitle = relic.GetNode<MegaRichTextLabel>("Name/RichTextLabel");
        Paper.PrintText(relicTitle);
        relicTitle.ApplyLocaleFontSubstitution(FontType.Bold, "normal_font");
        relicTitle.AddThemeColorOverride("default_color", TextColor);
        relic.GetNode<Control>("Name").Position = new Vector2(0f, 20f);
        relic.GetNode<Control>("Name").Size = new Vector2(TextWidth, 36f);

        Control numbers = column.GetNode<Control>("HpGoldSpacer");
        column.MoveChild(numbers, column.GetChildCount() - 1);
        numbers.CustomMinimumSize = new Vector2(0f, FootHeight + FootGap);
        HBoxContainer aspects = numbers.GetNode<HBoxContainer>("HpGold");
        aspects.Alignment = BoxContainer.AlignmentMode.End;
        aspects.AddThemeConstantOverride("separation", 30);
        aspects.Position = new Vector2(0f, FootGap + (FootHeight - AspectSize) / 2f);
        aspects.Size = new Vector2(TextWidth, AspectSize);
        Control health = aspects.GetNode<Control>("Hp");
        PrintAspect(health, HealthColor, Aspects.Pattern.Circle);
        LicensedArt.CoverWithHealth(health.GetNode<TextureRect>("Icon"), AspectSize);
        PrintAspect(aspects.GetNode<Control>("Gold"), GoldColor, Aspects.Pattern.Rays);

        column.MinimumSizeChanged += Place;
        column.Resized += Place;
        Place();

        void Place()
        {
            float height = column.GetCombinedMinimumSize().Y;
            column.Position = new Vector2(TextLeft, SheetBottom - height);
            column.Size = new Vector2(TextWidth, height);
            paper.Position = new Vector2(SheetLeft, SheetBottom - height - PaddingTop);
            paper.Size = new Vector2(SheetRight - SheetLeft, height + PaddingTop);
            foot.Position = new Vector2(FootInset, paper.Size.Y - FootHeight);
            foot.Size = new Vector2(paper.Size.X - 2f * FootInset, FootHeight - WornEdge);
        }
    }

    private static void PrintText(RichTextLabel text)
    {
        text.AddThemeColorOverride("default_color", TextColor);
        Paper.PrintText(text, Skin.HistoryText);
    }

    private static void PrintAspect(Control group, Color color, Aspects.Pattern pattern)
    {
        group.AddThemeConstantOverride("separation", 8);
        TextureRect icon = group.GetNode<TextureRect>("Icon");
        icon.CustomMinimumSize = Vector2.One * AspectSize;
        ShaderMaterial print = SmallCard.IconPrint(color);
        print.SetShaderParameter("inset", AspectIconScale);
        print.SetShaderParameter("middle", Vector2.One * AspectSize / 2f);
        icon.Material = print;
        ColorRect tile = Aspects.MakeTile(AspectSize);
        tile.ShowBehindParent = true;
        icon.AddChild(tile);
        Aspects.Print(tile, icon, color, pattern);
        Label number = group.GetNode<Label>("Label");
        Paper.PrintTitle(number, NumberColor);
        number.AddThemeFontSizeOverride("font_size", NumberSize);
        number.VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// The dark tray below the hand of cards, over the whole width of the window. It is not in the row, because other mods
    /// replace the parent of the buttons.
    /// </summary>
    private static void LayTray(Control screen, Control row)
    {
        Panel tray = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        tray.AddThemeStyleboxOverride("panel", Backdrop.MakePanel());
        screen.AddChild(tray);
        screen.MoveChild(tray, row.GetIndex());
        tray.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        tray.OffsetLeft = -TrayOverhang;
        tray.OffsetRight = TrayOverhang;
        tray.OffsetTop = TrayTop;
        tray.OffsetBottom = TrayOverhang;
    }

    private static void PrintActs(Control screen)
    {
        RichTextLabel label = screen.GetNode<RichTextLabel>("ActLabel");
        label.AddThemeColorOverride("default_color", Aspects.NumberColor);
        label.AddThemeColorOverride("font_outline_color", Skin.Ink);
        label.AddThemeConstantOverride("outline_size", 8);
        TextureRect arrow = screen.GetNode<TextureRect>("%ActDropdown/Arrow");
        PaperWidgets.Blank(arrow);
        arrow.Material = PaperWidgets.MakeArrow(hasDisc: false);
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NCharacterSelectScreen.SelectCharacter))]
    private static void AfterSelect(
        NCharacterSelectScreen __instance, NCharacterSelectButton charSelectButton, MegaRichTextLabel ____relicTitle) =>
        ShowRelic(__instance, charSelectButton, ____relicTitle.Text);

    internal static void ShowRelic(Control screen, NCharacterSelectButton charSelectButton, string title)
    {
        Control relic = screen.GetNode<Control>(RelicPath);
        relic.Visible = !charSelectButton.IsRandom;
        if (relic.Visible)
        {
            // The small icon lies in an atlas, where its color cannot be measured.
            Texture2D icon = charSelectButton.Character.StartingRelics[0].BigIcon;
            ClipRelic(relic, icon, title, charSelectButton.IsLocked);
        }
    }

    private static void ClipRelic(Control relic, Texture2D icon, string name, bool isLocked)
    {
        relic.GetNode<CanvasItem>("Icon").Visible = false;
        if (WareCard.In(relic) is { } old)
        {
            relic.RemoveChild(old);
            old.QueueFree();
        }
        else
        {
            relic.AddChild(Paper.MakeClip(ClipPosition));
        }
        Control card = WareCard.Make(relic, icon, name, SmallCard.Pattern.Rings);
        // Below the clip.
        relic.MoveChild(card, 0);
        card.Position = RelicCardMiddle - SmallCard.Size / 2f;
        card.Scale = Vector2.One * RelicCardScale;
        card.RotationDegrees = RelicCardTilt;
        if (isLocked)
        {
            card.GetNode<CanvasItem>("CsUiIcon").SelfModulate = Skin.Ink;
            ((ShaderMaterial)card.GetNode<ColorRect>("CsUiCard").Material).SetShaderParameter("flat_color", UnknownRelic);
        }
    }
}
