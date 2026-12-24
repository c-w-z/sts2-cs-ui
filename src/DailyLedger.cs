using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.DailyRun;

namespace CsUi;

/// <summary>
/// The daily run screen: today's challenge as the window of a verb, with the card of the character in the body and the
/// modifiers in the foot, and the leaderboard as a sheet of paper from a ledger.
/// </summary>
[HarmonyPatch]
internal static class DailyLedger
{
    private static readonly Rect2 Window = new(135f, 130f, 820f, 720f);
    private const float WindowFoot = 316f;
    private const float Padding = 26f;

    // In the leaderboard, which covers the right half of the screen.
    private static readonly Rect2 Sheet = new(48f, 130f, 690f, 720f);
    private const float HeadHeight = 70f;
    private const float FootHeight = 66f;
    private const float FootInset = 4f;
    private const float RowWidth = 620f;
    private const float RowHeight = 47f;

    private const int TitleSize = 32;
    private const int DateSize = 24;
    private const int RankSize = 22;
    private const int RankWidth = 102;
    private const float NameGap = 10f;

    private const float WarningTile = 66f;

    private static readonly Shader Sun = Skin.LoadShader("day_glyph");
    private static readonly Color TileColor = new("e2cb1c");
    private static readonly Color WarningColor = new("f2743a");
    private static readonly Color Disclaimer = new("f2868a");
    private static readonly Color FootColor = new(0.62f, 0.55f, 0.42f, 0.34f);
    private static readonly Color InkText = new("2a5c61");
    private static readonly Color Rule = new("b9ae8f");
    private static readonly Color EvenRow = new(0.62f, 0.55f, 0.42f, 0.13f);
    private static readonly Color OwnRow = new(0.09f, 0.76f, 0.82f, 0.3f);
    private static readonly Color Won = new("2f8f5a");

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NDailyRunScreen), nameof(NDailyRunScreen._Ready))]
    private static void BeforeReady(NDailyRunScreen __instance)
    {
        Control screen = __instance;
        Backdrop.LayTable(screen);
        SetChallenge(screen, screen.GetNode<Control>("ChallengeContainer"));
        SetLeaderboard(screen.GetNode<Control>("%Leaderboards"));

        Label disclaimer = screen.GetNode<Label>("%Disclaimer");
        Paper.PrintTitle(disclaimer, Disclaimer);
        disclaimer.AddThemeColorOverride("font_outline_color", Skin.Ink);
        disclaimer.AddThemeConstantOverride("outline_size", 6);
        PrintWarning(screen.GetNode<Control>("%ScoreWarning"));
        WaitingNotice.Print(screen.GetNode<Control>("%ReadyAndWaitingPanel"), screen.GetNode<Label>("%ReadyAndWaitingPanel/WaitingForReady"));
    }

    private static void SetChallenge(Control screen, Control challenge)
    {
        Control window = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        challenge.AddChild(window);
        challenge.MoveChild(window, 0);
        Place(window, Window);
        WindowTile.Hang(VerbWindow.Open(window, VerbWindow.TitleHeight, WindowFoot), new ShaderMaterial { Shader = Sun }, TileColor);

        Label title = screen.GetNode<Label>("%Title");
        VerbWindow.PrintTitle(title);
        title.AddThemeFontSizeOverride("font_size", TitleSize);
        title.HorizontalAlignment = HorizontalAlignment.Left;
        Place(title, new Rect2(Window.Position + new Vector2(66f, 2f), new Vector2(360f, VerbWindow.TitleHeight - 14f)));

        RichTextLabel date = screen.GetNode<RichTextLabel>("%Date");
        SettingsWindow.PrintLight(date, Colors.White);
        date.AddThemeFontSizeOverride("normal_font_size", DateSize);
        Place(date, new Rect2(Window.Position + new Vector2(0f, 78f), new Vector2(Window.Size.X, 36f)));

        // The time that is left stands on a black plate, like above a verb that is running.
        RichTextLabel time = screen.GetNode<RichTextLabel>("%TimeLeft");
        SettingsWindow.PrintLight(time, Aspects.NumberColor);
        time.AddThemeFontSizeOverride("normal_font_size", 22);
        time.AddThemeFontSizeOverride("bold_font_size", 22);
        Rect2 plate = new(Window.End.X - 320f, Window.Position.Y - 19f, 296f, 38f);
        Panel ground = new() { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = time.Visible };
        ground.AddThemeStyleboxOverride("panel", Skin.Plate);
        challenge.AddChild(ground);
        challenge.MoveChild(ground, time.GetIndex());
        Place(ground, plate);
        Place(time, plate);
        time.VisibilityChanged += () => ground.Visible = time.Visible;

        Place(challenge.GetNode<Control>("CenterContainer"), new Rect2(Window.Position + new Vector2(0f, 122f), new Vector2(Window.Size.X, 272f)));

        Label heading = screen.GetNode<Label>("%ModifiersLabel");
        VerbWindow.PrintTitle(heading);
        heading.Modulate = Colors.White;
        heading.AddThemeFontSizeOverride("font_size", 26);
        float foot = Window.End.Y - WindowFoot;
        Place(heading, new Rect2(Window.Position.X + Padding, foot + 12f, Window.Size.X - 2f * Padding, 40f));
        Control rows = screen.GetNode<Control>("%ModifiersContainer");
        rows.AddThemeConstantOverride("separation", 16);
        Place(rows, new Rect2(Window.Position.X + Padding, foot + 62f, Window.Size.X - 2f * Padding, WindowFoot - 76f));
    }

    private static void SetLeaderboard(Control board)
    {
        ColorRect paper = Paper.Make();
        board.AddChild(paper);
        board.MoveChild(paper, 0);
        Place(paper, Sheet);
        paper.AddChild(Paper.MakeLine(new Rect2(30f, HeadHeight, Sheet.Size.X - 60f, 1.5f)));
        ColorRect foot = new() { Color = FootColor, MouseFilter = Control.MouseFilterEnum.Ignore };
        paper.AddChild(foot);
        foot.Position = new Vector2(FootInset, Sheet.Size.Y - FootHeight);
        foot.Size = new Vector2(Sheet.Size.X - 2f * FootInset, FootHeight - FootInset);

        Label title = board.GetNode<Label>("%Title");
        Paper.PrintTitle(title, Skin.Ink);
        title.AddThemeFontSizeOverride("font_size", TitleSize);
        title.HorizontalAlignment = HorizontalAlignment.Left;
        title.VerticalAlignment = VerticalAlignment.Center;
        Place(title, new Rect2(Sheet.Position + new Vector2(34f, 10f), new Vector2(290f, HeadHeight - 14f)));

        Control days = board.GetNode<Control>("DayPaginator");
        days.Scale = Vector2.One;
        Place(days, new Rect2(Sheet.End.X - 348f, Sheet.Position.Y + 5f, 330f, 64f));
        PrintDay(days.GetNode<MegaLabel>("%Label"));
        PrintDay(days.GetNode<MegaLabel>("%VfxLabel"));

        Control panel = board.GetNode<Control>("Panel");
        float top = Sheet.Position.Y + HeadHeight + 6f;
        Place(panel, new Rect2(Sheet.Position.X + (Sheet.Size.X - RowWidth) / 2f, top, RowWidth, Sheet.End.Y - FootHeight - top));
        foreach (Node line in board.GetNode("%Separators").GetChildren())
        {
            ((CanvasItem)line).Visible = false;
        }
        PrintNotice(board.GetNode<Label>("%NoScoresIndicator"));
        PrintNotice(board.GetNode<Label>("%NoFriendsIndicator"));
        RichTextLabel loading = board.GetNode<RichTextLabel>("%LoadingText");
        SettingsWindow.PrintLight(loading, InkText);

        // Paging happens in the foot of the sheet.
        Control global = board.GetNode<Control>("%GlobalTickbox");
        global.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        global.OffsetLeft = -global.CustomMinimumSize.X / 2f;
        global.OffsetRight = global.CustomMinimumSize.X / 2f;
        global.OffsetTop = (FootHeight - global.CustomMinimumSize.Y) / 2f;
        global.OffsetBottom = global.OffsetTop + global.CustomMinimumSize.Y;
        Label globalName = global.GetNode<Label>("Label");
        Paper.PrintTitle(globalName, Skin.Ink);
        globalName.Modulate = Colors.White;
        PlaceArrow(board.GetNode<Control>("%LeftArrow"), Sheet.Position.X + 48f);
        PlaceArrow(board.GetNode<Control>("%RightArrow"), Sheet.End.X - 48f);
    }

    /// <summary>The sign that today's score is already uploaded, as an aspect.</summary>
    private static void PrintWarning(Control sign)
    {
        ShaderMaterial print = SmallCard.IconPrint(WarningColor);
        print.SetShaderParameter("inset", 0.6f);
        print.SetShaderParameter("middle", sign.Size / 2f);
        sign.Material = print;
        ColorRect tile = Aspects.MakeTile(WarningTile);
        tile.ShowBehindParent = true;
        tile.Position = (sign.Size - tile.Size) / 2f;
        sign.AddChild(tile);
        Aspects.Print(tile, sign, WarningColor, Aspects.Pattern.Rays);
    }

    private static void PlaceArrow(Control arrow, float middle)
    {
        Vector2 size = arrow.Size;
        Place(arrow, new Rect2(new Vector2(middle, Sheet.End.Y - FootHeight / 2f) - size / 2f, size));
    }

    private static void PrintDay(MegaLabel day)
    {
        Paper.PrintTitle(day, InkText);
        day.MaxFontSize = 21;
        day.MinFontSize = 14;
    }

    private static void PrintNotice(Label notice)
    {
        Paper.PrintTitle(notice, InkText);
        notice.AddThemeFontSizeOverride("font_size", 26);
    }

    private static void Place(Control control, Rect2 rect)
    {
        control.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        control.Position = rect.Position;
        control.Size = rect.Size;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NDailyRunScreen), "InitializeDisplay")]
    private static void AfterDisplay(MegaRichTextLabel ____dateLabel) => ____dateLabel.Modulate = SettingsWindow.Text;

    /// <summary>
    /// The leaderboard and its arrows also belong to the screen after a run, which has a dark ground instead of paper.
    /// </summary>
    private static bool IsOnPaper(Node node)
    {
        for (Node? parent = node; parent != null; parent = parent.GetParent())
        {
            if (parent is NDailyRunLeaderboard)
            {
                return parent.GetParent() is NDailyRunScreen ||
                    parent.GetParent()?.GetParent() is MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen.NGameOverScreen;
            }
        }
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NLeaderboardPageArrow), nameof(NLeaderboardPageArrow._Ready))]
    private static void BeforePageArrow(NLeaderboardPageArrow __instance) => PrintArrow(__instance);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NLeaderboardDayArrow), nameof(NLeaderboardDayArrow._Ready))]
    private static void BeforeDayArrow(NLeaderboardDayArrow __instance) => PrintArrow(__instance);

    private static void PrintArrow(Control arrow)
    {
        if (!IsOnPaper(arrow))
        {
            return;
        }
        TextureRect image = arrow.GetNode<TextureRect>("Image");
        PaperWidgets.Blank(image);
        image.Material = null;
        image.UseParentMaterial = true;
        arrow.Material = PaperWidgets.MakeArrow(hasDisc: true);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NDailyRunLeaderboard), "FillEntries")]
    private static void AfterFill(NDailyRunLeaderboard __instance, VBoxContainer ____scoreContainer)
    {
        if (!IsOnPaper(__instance))
        {
            return;
        }
        int index = 0;
        foreach (Node child in ____scoreContainer.GetChildren())
        {
            // Rows from before are deleted at the end of the frame.
            if (child.IsQueuedForDeletion())
            {
                continue;
            }
            switch (child)
            {
                case NDailyRunLeaderboardHeader header:
                    PrintHeader(header);
                    break;
                case NDailyRunLeaderboardRow row:
                    PrintRow(row, isEven: index++ % 2 == 0);
                    break;
                case ColorRect line:
                    line.SelfModulate = Rule;
                    line.CustomMinimumSize = new Vector2(0f, 1f);
                    line.GetNode<CanvasItem>("Shadow").Visible = false;
                    break;
            }
        }
    }

    private static void PrintHeader(Control header) => Paper.PrintTitle(header.GetNode<Label>("%Name"), Skin.Ink);

    private static void PrintRow(Control row, bool isEven)
    {
        row.CustomMinimumSize = new Vector2(RowWidth, RowHeight);
        Label name = row.GetNode<Label>("%Name");
        bool isYou = name.Modulate == StsColors.blue;
        name.Modulate = Colors.White;
        if (isYou || isEven)
        {
            Color band = isYou ? OwnRow : EvenRow;
            row.Draw += () => row.DrawRect(new Rect2(Vector2.Zero, row.Size), band);
        }
        Paper.PrintTitle(name, Skin.Ink);
        name.CustomMinimumSize = new Vector2(name.CustomMinimumSize.X - NameGap, 0f);
        name.OffsetLeft = NameGap;
        foreach (string number in (string[])["%Floor", "%Badges", "%Time"])
        {
            Paper.PrintTitle(row.GetNode<Label>(number), InkText);
        }
        Label rank = row.GetNode<Label>("%Rank");
        Paper.PrintTitle(rank, Aspects.NumberColor);
        rank.AddThemeStyleboxOverride("normal", Skin.Plate);
        // Global ranks can have many digits.
        rank.AddThemeFontSizeOverride("font_size", Mathf.Min(RankSize, RankWidth / rank.Text.Length));
        rank.HorizontalAlignment = HorizontalAlignment.Center;
        rank.CustomMinimumSize = new Vector2(rank.CustomMinimumSize.X, 34f);
        rank.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.GetNode<CanvasItem>("%Tick").Modulate = Won;
    }
}

/// <summary>The character of the day as an upright card, with the ascension as an aspect next to it.</summary>
[HarmonyPatch(typeof(NDailyRunCharacterContainer))]
internal static class DailyCharacterPatches
{
    private const float CardScale = 1.36f;
    private const float TileSize = 46f;
    private const float IconScale = 0.76f;
    private const float TextLeft = 160f;

    private static readonly Vector2 Size = new(330f, 206f);
    private static readonly Color FlameColor = new("f2743a");

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NDailyRunCharacterContainer._Ready))]
    private static void BeforeReady(NDailyRunCharacterContainer __instance)
    {
        Control container = __instance;
        container.CustomMinimumSize = Size;
        container.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        container.GetNode<CanvasItem>("%CharacterIconContainer").Visible = false;

        Control names = container.GetNode<Control>("VBoxContainer");
        names.Position = new Vector2(TextLeft, 26f);
        names.Size = new Vector2(Size.X - TextLeft, 78f);
        PrintName(container.GetNode<Label>("%PlayerNameLabel"), SettingsWindow.Text, 22);
        PrintName(container.GetNode<Label>("%CharacterNameLabel"), SettingsWindow.Title, 28);

        TextureRect flame = container.GetNode<TextureRect>("%AscensionIcon");
        flame.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        flame.Position = new Vector2(TextLeft, 116f);
        flame.Size = Vector2.One * TileSize;
        ShaderMaterial print = SmallCard.IconPrint(FlameColor);
        print.SetShaderParameter("inset", IconScale);
        print.SetShaderParameter("middle", Vector2.One * TileSize / 2f);
        flame.Material = print;
        ColorRect tile = Aspects.MakeTile(TileSize);
        tile.ShowBehindParent = true;
        flame.AddChild(tile);
        Aspects.Print(tile, flame, FlameColor, Aspects.Pattern.Rays);

        MegaLabel level = container.GetNode<MegaLabel>("%AscensionNumberLabel");
        PaperWidgets.PrintValue(level);
        level.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        level.Position = new Vector2(TileSize + 10f, 0f);
        level.Size = new Vector2(70f, TileSize);
        level.HorizontalAlignment = HorizontalAlignment.Left;
        level.MaxFontSize = 32;
        level.MinFontSize = 24;

        Control ready = container.GetNode<Control>("%ReadyIndicator");
        ready.SelfModulate = Aspects.NumberColor;
        ready.Position = new Vector2(TextLeft + 92f, 106f);
    }

    private static void PrintName(Label label, Color color, int size)
    {
        Paper.PrintTitle(label, color);
        label.AddThemeFontSizeOverride("font_size", size);
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        label.ClipText = true;
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NDailyRunCharacterContainer.Fill))]
    private static void AfterFill(
        NDailyRunCharacterContainer __instance, CharacterModel character, MegaLabel ____characterNameLabel, MegaLabel ____playerNameLabel)
    {
        ____characterNameLabel.Modulate = Colors.White;
        ____playerNameLabel.Modulate = Colors.White;
        Control card = CharacterCards.MakeCard(__instance, character);
        card.Scale = Vector2.One * CardScale;
        card.Position = new Vector2(12f, (Size.Y - SmallCard.Size.Y * CardScale) / 2f) + SmallCard.Size * (CardScale - 1f) / 2f;
    }
}

/// <summary>The modifiers of the day as rows with the same tiles as in the custom run.</summary>
[HarmonyPatch(typeof(NDailyRunScreenModifier), nameof(NDailyRunScreenModifier.Fill))]
internal static class DailyModifierPatch
{
    private const string TileName = "CsUiModifier";

    [HarmonyPostfix]
    private static void AfterFill(NDailyRunScreenModifier __instance, ModifierModel modifier, TextureRect ____icon, MegaRichTextLabel ____description)
    {
        Control row = __instance;
        ____icon.Visible = false;
        if (row.GetNodeOrNull(TileName) is { } old)
        {
            row.RemoveChild(old);
            old.QueueFree();
        }
        Control tile = ModifierRows.MakeTile(modifier);
        tile.Name = TileName;
        row.AddChild(tile);
        row.MoveChild(tile, 0);
        ModifierRows.PrintName(____description, modifier, "gold");
    }
}
