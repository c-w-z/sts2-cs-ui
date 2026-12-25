using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Badges;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;

namespace CsUi;

/// <summary>
/// The end of a run as an ending: the table with everything on it gets dark. The character stands in a large picture card
/// in front of it, and a sheet of paper next to it tells what happened. The sheet unrolls when the run is counted.
/// </summary>
[HarmonyPatch(typeof(NGameOverScreen))]
internal static class EndingPage
{
    private static readonly Vector2 Stage = new(1920f, 1080f);
    private static readonly Rect2 Picture = new(116f, 102f, 660f, 940f);
    private const float PictureFoot = 84f;
    // Where the feet of the character are, and how far a party may spread.
    private static readonly Vector2 Ground = new(446f, 858f);
    private const float PartyWidth = 400f;

    internal static readonly Rect2 Sheet = new(838f, 102f, 966f, 940f);
    private const float ShortLost = 372f;
    private const float ShortWon = 520f;
    internal const float FootHeight = 96f;
    internal const float Inset = 58f;
    internal const float InnerWidth = 850f;

    // The banner is the origin of the title and of the quote. Vanilla moves it up by Rise when the run is counted, and
    // drops the quote to QuoteTop below it.
    private const float Rise = 32f;
    private const float QuoteTop = 156f;
    private const float TitleTop = 62f;
    private const float TitleHeight = 72f;
    private const float LineTop = 140f;

    private const float ArriveTime = 1.5f;
    private const string SheetName = "CsUiSheet";
    private const string TableName = "CsUiNight";
    private const string ShadeName = "CsUiShade";

    private static readonly Color InkText = new("2a5c61");
    private static readonly Color FootColor = new(0.62f, 0.55f, 0.42f, 0.34f);
    private static readonly Color Filled = new("18a5b4");
    private static readonly Color FilledShade = new("117782");
    internal static readonly Shader Print = Skin.LoadShader("ending_print");

    /// <summary>The last page that was opened. It may be gone already.</summary>
    public static NGameOverScreen? Current { get; private set; }

    // The buttons and the banner remember their places when they enter the tree.
    [HarmonyPostfix]
    [HarmonyPatch(nameof(NGameOverScreen.Create))]
    private static void AfterCreate(NGameOverScreen? __result)
    {
        if (__result == null)
        {
            return;
        }
        Current = __result;
        bool hasWon = IsVictory(__result);
        Control banner = __result.GetNode<Control>("%Banner");
        banner.CustomMinimumSize = Vector2.Zero;
        Place(banner, new Rect2(Sheet.Position.X, Sheet.Position.Y + 12f - TitleTop + Rise, Sheet.Size.X, 162f));

        Vector2 pill = new(280f, 62f);
        float middle = Sheet.GetCenter().X - pill.X / 2f;
        float shortFoot = Sheet.Position.Y + (hasWon ? ShortWon : ShortLost) - 82f;
        float foot = Sheet.End.Y - (FootHeight + pill.Y) / 2f;
        PlaceButton(__result, "%ContinueButton", new Rect2(new Vector2(middle, shortFoot), pill));
        PlaceButton(__result, "%LeaderboardButton", new Rect2(new Vector2(middle, foot), pill));
        // NReturnToMainMenuButton subtracts 140 from its resting position in _Ready.
        PlaceButton(__result, "%MainMenuButton", new Rect2(new Vector2(middle + 140f, foot), pill));
        PlaceButton(__result, "%ViewRunButton", new Rect2(new Vector2(middle - pill.X - 8f, foot), pill));
    }

    private static bool IsVictory(NGameOverScreen screen) =>
        RunManager.Instance.History?.Win ?? RunStateOf(screen).CurrentRoom?.IsVictoryRoom ?? false;

    private static readonly AccessTools.FieldRef<NGameOverScreen, RunState> RunStateOf =
        AccessTools.FieldRefAccess<NGameOverScreen, RunState>("_runState");

    internal static void PlaceButton(Node screen, string path, Rect2 rect)
    {
        Control button = screen.GetNode<Control>(path);
        Place(button, rect);
        button.PivotOffset = rect.Size / 2f;
        Rect2 pill = new(Vector2.One * 5f, rect.Size - Vector2.One * 10f);
        TextureRect image = button.GetNode<TextureRect>("Image");
        PaperButton.Print(image, pill);
        // TweenMethod reads the initial values from the material, not the shader defaults.
        ShaderMaterial material = (ShaderMaterial)image.Material;
        material.SetShaderParameter("s", 1f);
        material.SetShaderParameter("v", 1f);
        PaperButton.PrintLabel(button.GetNode<Label>("%Label"), pill.GrowIndividual(-20f, 0f, -20f, 0f));
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NGameOverScreen._Ready))]
    private static void BeforeReady(NGameOverScreen __instance)
    {
        Node screen = __instance;
        screen.GetNode<CanvasItem>("%Backstop").Visible = false;
        screen.GetNode<ColorRect>("%FullBlackBackstop").Color = Colors.Transparent;
        screen.GetNode<ColorRect>("%SummaryBackstop").Color = Colors.Transparent;
        Control stage = screen.GetNode<Control>("%ScreenshakeContainer");

        // The table is the same one, without the creatures, or covers a room that has none. Small cards lie in front of it.
        ColorRect table = Backdrop.LayTable(stage);
        Backdrop.Widen((ShaderMaterial)table.Material);
        table.Name = TableName;
        table.Modulate = Colors.Transparent;
        Layers.Put(table, Layers.Table);
        Layers.Put(NRun.Instance!.GetNode<CanvasItem>("%RoomContainer"), Layers.Table);
        ColorRect shade = new()
        {
            Name = ShadeName,
            Color = new Color(0f, 0f, 0f, FarSide.Shade),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Modulate = Colors.Transparent,
        };
        stage.AddChild(shade);
        stage.MoveChild(shade, 1);
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        ShaderMaterial print = new() { Shader = Print };
        bool won = IsVictory(__instance);
        print.SetShaderParameter("won", won);
        print.SetShaderParameter("foot", PictureFoot);
        ColorRect picture = new()
        {
            Name = "CsUiPicture",
            Material = print,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Modulate = Colors.Transparent,
        };
        stage.AddChild(picture);
        stage.MoveChild(picture, 2);
        Place(picture, Picture);

        LaySheet(stage, won);
        PrintBanner(screen);
        PrintSummary(screen, won);
        PrintLeaderboard(screen.GetNode<Control>("%DailyRunLeaderboard"));
    }

    private static void LaySheet(Control stage, bool hasWon)
    {
        ColorRect sheet = Paper.Make();
        sheet.Name = SheetName;
        sheet.Modulate = Colors.Transparent;
        stage.AddChild(sheet);
        stage.MoveChild(sheet, stage.GetNode("%SummaryBackstop").GetIndex() + 1);
        Place(sheet, Sheet with { Size = new Vector2(Sheet.Size.X, hasWon ? ShortWon : ShortLost) });
        ColorRect foot = new() { Color = FootColor, MouseFilter = Control.MouseFilterEnum.Ignore };
        sheet.AddChild(foot);
        foot.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        foot.OffsetLeft = 4f;
        foot.OffsetRight = foot.OffsetBottom = -4f;
        foot.OffsetTop = -FootHeight;
    }

    private static void PrintBanner(Node screen)
    {
        Control banner = screen.GetNode<Control>("%Banner");
        banner.GetChild<CanvasItem>(0).Visible = false;
        MegaLabel title = banner.GetNode<MegaLabel>("%Label");
        Paper.PrintTitle(title, Skin.Ink);
        title.MaxFontSize = 46;
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        title.Position = new Vector2(Inset, TitleTop);
        title.Size = new Vector2(InnerWidth, TitleHeight);
        banner.AddChild(Paper.MakeLine(new Rect2(Inset, LineTop, InnerWidth, 1.5f)));

        MegaRichTextLabel quote = screen.GetNode<MegaRichTextLabel>("%DeathQuoteLabel");
        Paper.PrintText(quote);
        quote.AddThemeColorOverride("default_color", InkText);
        quote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        quote.FitContent = false;
        quote.MinFontSize = 17;
        quote.MaxFontSize = 25;
        quote.AutoSizeEnabled = true;
        quote.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        quote.Position = new Vector2(Inset, QuoteTop);
        quote.Size = new Vector2(InnerWidth, 98f);

        MegaRichTextLabel damage = screen.GetNode<MegaRichTextLabel>("%VictoryDamageLabel");
        Paper.PrintText(damage);
        damage.AddThemeColorOverride("default_color", InkText);
        Place(damage, new Rect2(Sheet.Position + new Vector2(Inset, 136f), new Vector2(InnerWidth, ShortWon - 136f - FootHeight - 14f)));
    }

    private static void PrintSummary(Node screen, bool hasWon)
    {
        float top = hasWon ? 126f : 216f;
        Vector2 size = new(Sheet.Size.X, Sheet.Size.Y - FootHeight - top);
        Place(screen.GetNode<Control>("%RunSummaryContainer").GetParent<Control>(), new Rect2(Sheet.Position + new Vector2(0f, top), size));
        Control summary = screen.GetNode<Control>("%RunSummaryContainer");
        summary.CustomMinimumSize = size;
        summary.AddThemeConstantOverride("margin_left", (int)Inset);
        summary.AddThemeConstantOverride("margin_right", (int)Inset);
        summary.GetNode<Control>("Container").AddThemeConstantOverride("separation", hasWon ? 14 : 10);
        screen.GetNode<Control>("%ScoreLineContainer").AddThemeConstantOverride("v_separation", 2);

        Control badges = screen.GetNode<Control>("%BadgeContainer");
        badges.ChildOrderChanged += () => Fit(badges);

        Control bar = screen.GetNode<Control>("%ScoreBar");
        bar.AddThemeConstantOverride("margin_top", 44);
        bar.GetNode<Control>("Padder").CustomMinimumSize = new Vector2(0f, 56f);
        ColorRect ground = bar.GetNode<ColorRect>("ScoreBg");
        ground.CustomMinimumSize = new Vector2(InnerWidth, 20f);
        ground.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        ground.Color = Skin.Ink;
        screen.GetNode<ColorRect>("%ScoreFg").Color = Filled;
        ColorRect shade = screen.GetNode<ColorRect>("%ScoreFg/Shadow");
        shade.Color = FilledShade;
        shade.OffsetTop = 13f;
        Label progress = screen.GetNode<Label>("%ScoreProgress");
        Label remaining = screen.GetNode<Label>("%UnlocksRemaining");
        Paper.PrintTitle(progress, InkText);
        Paper.PrintTitle(remaining, InkText);
        progress.OffsetTop = remaining.OffsetTop = 24f;
        progress.OffsetBottom = remaining.OffsetBottom = 58f;
        Paper.PrintTitle(screen.GetNode<Label>("%UnlockText"), new Color("8a5a12"));

        Control header = screen.GetNode<Control>("%DiscoveryHeader");
        Paper.PrintTitle(screen.GetNode<Label>("%DiscoveryLabel"), Skin.Ink);
        header.GetNode<CanvasItem>("NoiseMask").Modulate = header.GetNode<CanvasItem>("NoiseMask2").Modulate = InkText;
        Control finds = screen.GetNode<Control>("%DiscoveredContents");
        finds.AddThemeConstantOverride("separation", 34);
        foreach (Node find in finds.GetChildren())
        {
            TextureRect icon = find.GetNode<TextureRect>("HBoxContainer/DiscoveryIcon");
            find.GetNode<Control>("HBoxContainer").AddThemeConstantOverride("separation", 10);
            ScorePrints.PrintTile(icon, 48f);
            Paper.PrintTitle(find.GetNode<Label>("%Label"), Skin.Ink);
        }
        Label notice = screen.GetNode<Label>("%TestModeLabel");
        notice.CustomMinimumSize = new Vector2(InnerWidth, 0f);
        notice.AddThemeFontSizeOverride("font_size", 21);
        Paper.PrintTitle(notice, InkText);
    }

    /// <summary>Many badges become smaller, because they have to stay in one row.</summary>
    private static void Fit(Control badges)
    {
        int count = badges.GetChildCount();
        if (count == 0)
        {
            return;
        }
        Vector2 size = Vector2.One * Mathf.Min(ScorePrints.BadgePitch, Mathf.Floor(InnerWidth / count));
        foreach (Node badge in badges.GetChildren())
        {
            ((Control)badge).CustomMinimumSize = size;
        }
    }

    private static void PrintLeaderboard(Control board)
    {
        Place(board, new Rect2(Sheet.Position + new Vector2(Inset, 96f), new Vector2(InnerWidth, 736f)));
        Control panel = board.GetNode<Control>("Panel");
        panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        panel.Position = new Vector2(115f, 72f);
        panel.Size = new Vector2(620f, 586f);
        board.GetNode<CanvasItem>("%Separators").Modulate = Colors.Transparent;
        Paper.PrintTitle(board.GetNode<Label>("%NoScoresIndicator"), InkText);
        Paper.PrintTitle(board.GetNode<Label>("%NoFriendsIndicator"), InkText);
        SettingsWindow.PrintLight(board.GetNode<RichTextLabel>("%LoadingText"), InkText);
        Control days = board.GetNode<Control>("DayPaginator");
        days.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        days.Scale = Vector2.One;
        days.Position = new Vector2(235f, 0f);
        Paper.PrintTitle(days.GetNode<Label>("%Label"), InkText);
        Paper.PrintTitle(days.GetNode<Label>("%VfxLabel"), InkText);
        Control global = board.GetNode<Control>("%GlobalTickbox");
        global.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        global.Position = new Vector2(220f, 600f);
        Label label = global.GetNode<Label>("Label");
        Paper.PrintTitle(label, Skin.Ink);
        label.Modulate = Colors.White;
        foreach (string path in new[] { "%LeftArrow", "%RightArrow" })
        {
            Control arrow = board.GetNode<Control>(path);
            arrow.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
            arrow.Position = new Vector2(path == "%LeftArrow" ? 160f : 690f, 693f) - arrow.Size / 2f;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NGameOverScreen._Ready))]
    private static void AfterReady(NGameOverScreen __instance, Player ____localPlayer)
    {
        MegaLabel name = new()
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MaxFontSize = 42,
        };
        name.AddThemeFontOverride("font", __instance.GetNode<Label>("%Banner/%Label").GetThemeFont("font"));
        __instance.GetNode("%ScreenshakeContainer/CsUiPicture").AddChild(name);
        Paper.PrintTitle(name, Skin.Ink);
        name.Position = new Vector2(30f, Picture.Size.Y - PictureFoot + 6f);
        name.Size = new Vector2(Picture.Size.X - 60f, PictureFoot - 12f);
        name.SetTextAutoSize(____localPlayer.Character.Title.GetFormattedText());
    }

    [HarmonyPrefix]
    [HarmonyPatch("MoveCreaturesToDifferentLayerAndDisableUi")]
    private static void BeforeCreaturesMove(out List<Node2D>? __state) =>
        __state = NCombatRoom.Instance?.CreatureNodes.Where(c => c.Entity.Side != CombatSide.Player).Select(c => (Node2D)c.Visuals).ToList();

    /// <summary>The party walks into the picture, and the enemies fade with the fight.</summary>
    [HarmonyPostfix]
    [HarmonyPatch("MoveCreaturesToDifferentLayerAndDisableUi")]
    private static void AfterCreaturesMoved(NGameOverScreen __instance, List<Node2D>? __state, Control ____creatureContainer)
    {
        Tween tween = __instance.CreateTween().SetParallel();
        List<Node2D> party = [];
        foreach (Node2D figure in ____creatureContainer.GetChildren().OfType<Node2D>())
        {
            if (__state?.Contains(figure) == true)
            {
                tween.TweenProperty(figure, "modulate:a", 0f, ArriveTime * 0.6f);
                tween.TweenProperty(figure, "visible", false, 0f).SetDelay(ArriveTime * 0.6f);
            }
            else
            {
                party.Add(figure);
            }
        }
        if (party.Count > 0)
        {
            float first = party.Min(figure => figure.Position.X);
            float last = party.Max(figure => figure.Position.X);
            float squeeze = Mathf.Min(1f, PartyWidth / Mathf.Max(1f, last - first));
            Vector2 shift = ____creatureContainer.Size / 2f - Stage / 2f;
            foreach (Node2D figure in party)
            {
                Vector2 place = Ground + shift + new Vector2((figure.Position.X - (first + last) / 2f) * squeeze, 0f);
                tween.TweenProperty(figure, "position", place, ArriveTime).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
            }
        }
        Node stage = __instance.GetNode("%ScreenshakeContainer");
        tween.TweenProperty(stage.GetNode(TableName), "modulate", Colors.White, ArriveTime * 0.5f);
        tween.TweenProperty(stage.GetNode(ShadeName), "modulate", Colors.White, ArriveTime);
        tween.TweenProperty(stage.GetNode("CsUiPicture"), "modulate", Colors.White, ArriveTime * 0.6f).SetDelay(ArriveTime * 0.4f);
        tween.TweenProperty(stage.GetNode(SheetName), "modulate", Colors.White, 0.25f).SetDelay(ArriveTime);
    }

    [HarmonyPostfix]
    [HarmonyPatch("OpenSummaryScreen")]
    private static void AfterSummaryOpened(NGameOverScreen __instance)
    {
        Tween tween = __instance.CreateTween();
        tween.TweenProperty(__instance.GetNode($"%ScreenshakeContainer/{SheetName}"), "size:y", Sheet.Size.Y, 0.5f)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
    }

    /// <summary>Places something on the 16:9 stage in the middle of the screen, whatever the size of the window.</summary>
    internal static void Place(Control control, Rect2 rect)
    {
        control.SetAnchorsPreset(Control.LayoutPreset.Center);
        control.OffsetLeft = rect.Position.X - Stage.X / 2f;
        control.OffsetTop = rect.Position.Y - Stage.Y / 2f;
        control.OffsetRight = rect.End.X - Stage.X / 2f;
        control.OffsetBottom = rect.End.Y - Stage.Y / 2f;
    }
}

/// <summary>The lines that count a run, and its badges as aspects.</summary>
[HarmonyPatch]
internal static class ScorePrints
{
    public const float BadgePitch = 66f;

    private const float RowHeight = 46f;
    private const float RowTile = 38f;
    private const float RowPadding = 14f;
    private const float IconShare = 0.76f;
    private static readonly Color Band = new(0.62f, 0.55f, 0.42f, 0.16f);
    private static readonly Color BronzeTile = new("b87a48");
    private static readonly Color SilverTile = new("a9bcc4");
    private static readonly Color GoldTile = new("e6c91f");

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NScoreLine), nameof(NScoreLine.Create))]
    private static void AfterScoreLine(NScoreLine __result)
    {
        Control line = __result;
        line.CustomMinimumSize = new Vector2(850f, RowHeight);
        line.Draw += () =>
        {
            if (line.GetIndex() % 2 == 0)
            {
                line.DrawRect(new Rect2(Vector2.Zero, line.Size), Band);
            }
        };
        TextureRect icon = line.GetNode<TextureRect>("%Icon");
        PrintTile(icon, RowTile);
        Control before = new() { CustomMinimumSize = new Vector2(RowPadding - 8f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
        line.AddChild(before);
        line.MoveChild(before, 0);
        line.AddChild(new Control { CustomMinimumSize = new Vector2(RowPadding, 0f), MouseFilter = Control.MouseFilterEnum.Ignore });
        Paper.PrintTitle(line.GetNode<Label>("%Label"), new Color("2a5c61"));
        Paper.PrintTitle(line.GetNode<Label>("%Score"), Skin.Ink);
    }

    /// <summary>Turns an icon in a row into an aspect of this size.</summary>
    public static void PrintTile(TextureRect icon, float size)
    {
        Color color = MainColor.Of(icon.Texture);
        ShaderMaterial print = SmallCard.IconPrint(color);
        print.SetShaderParameter("inset", IconShare);
        print.SetShaderParameter("middle", Vector2.One * size / 2f);
        icon.Material = print;
        icon.CustomMinimumSize = Vector2.One * size;
        icon.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        ColorRect tile = Aspects.MakeTile(size);
        tile.ShowBehindParent = true;
        icon.AddChild(tile);
        Aspects.Print(tile, icon, color, Aspects.Pattern.Circle);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBadge), nameof(NBadge.Create), typeof(Badge))]
    private static void AfterBadge(NBadge? __result, Badge badgeModel) => PrintBadge(__result, badgeModel.Rarity);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBadge), nameof(NBadge.Create), typeof(string), typeof(BadgeRarity))]
    private static void AfterStoredBadge(NBadge? __result, BadgeRarity rarity) => PrintBadge(__result, rarity);

    private static void PrintBadge(Control? badge, BadgeRarity rarity)
    {
        if (badge == null)
        {
            return;
        }
        Color color = rarity switch
        {
            BadgeRarity.Gold => GoldTile,
            BadgeRarity.Silver => SilverTile,
            _ => BronzeTile,
        };
        badge.GetNode<CanvasItem>("%BadgeHolder").SelfModulate = Colors.Transparent;
        TextureRect icon = badge.GetNode<TextureRect>("%Icon");
        ColorRect tile = Aspects.MakeTile(BadgePitch);
        tile.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, margin: 4);
        icon.GetParent().AddChild(tile);
        icon.GetParent().MoveChild(tile, 0);
        ShaderMaterial print = SmallCard.IconPrint(color);
        icon.Material = print;
        icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, margin: 10);
        Aspects.Print(tile, icon, color, Aspects.Pattern.Circle);
    }
}
