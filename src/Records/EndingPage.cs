using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Badges;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;

namespace CsUi;

/// <summary>
/// The end of a run as an ending, on a table that is seen straight from above: a large black card with the character in its
/// picture, and an old sheet of paper next to it that tells what happened. The sheet unrolls when the run is counted.
/// </summary>
[HarmonyPatch(typeof(NGameOverScreen))]
internal static class EndingPage
{
    private static readonly Vector2 Stage = new(1920f, 1080f);
    private static readonly Rect2 Picture = new(130f, 66f, 640f, 930f);
    private const float PictureEdge = 44f;
    private const float PictureFoot = 72f;
    // The card was not put down quite straight.
    private const float PictureTurn = -0.036f;
    // Larger than any screen.
    private static readonly Vector2 GroundSize = new(3200f, 1600f);
    // Where the feet of the character are, and how far a party may spread.
    private static readonly Vector2 Ground = new(450f, 802f);
    private const float PartyWidth = 400f;
    private const float RulesInset = 60f;
    private const float RulesGap = 14f;

    internal static readonly Rect2 Sheet = new(838f, 62f, 966f, 868f);
    private const float ShortLost = 296f;
    private const float ShortWon = 440f;
    internal const float FootMargin = 22f;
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
    private const string GroundName = "CsUiGround";
    private const string InkName = "CsUiInk";

    private static readonly Color InkText = new("2a5c61");
    private static readonly Color Filled = new("18a5b4");
    private static readonly Color FilledShade = new("117782");
    internal static readonly Color CardText = new("f6f0de");
    internal static readonly Shader Print = Skin.LoadShader("ending_print");
    private static readonly Shader GroundLook = Skin.LoadShader("ending_ground");
    private static readonly Shader InkLook = Skin.LoadShader("ending_ink");
    private static readonly Shader SheetLook = Skin.LoadShader("old_paper");
    // The ink is dark on the cloth, and only a shade on what lies there.
    private const float InkBelow = 0.56f;
    private const float InkAbove = 0.3f;

    // Two buttons below the sheet are as wide as it.
    private const float ButtonGap = 20f;
    private const float ButtonHeight = 68f;
    internal static readonly Rect2 LeftButton = new(
        Sheet.Position.X, Sheet.End.Y + ButtonGap, (Sheet.Size.X - ButtonGap) / 2f, ButtonHeight);
    internal static readonly Rect2 RightButton = LeftButton with { Position = LeftButton.Position + new Vector2(LeftButton.Size.X + ButtonGap, 0f) };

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
        // Vanilla caches local button positions before the screen's _Ready, and the banner animates in global space.
        __result.SetAnchorsPreset(Control.LayoutPreset.Center);
        __result.OffsetLeft = -Stage.X / 2f;
        __result.OffsetRight = Stage.X / 2f;
        __result.OffsetTop = -Stage.Y / 2f;
        __result.OffsetBottom = Stage.Y / 2f;
        __result.PivotOffset = Stage / 2f;
        Fit(__result);
        bool hasWon = IsVictory(__result);
        Control banner = __result.GetNode<Control>("%Banner");
        banner.CustomMinimumSize = Vector2.Zero;
        Place(banner, new Rect2(Sheet.Position.X, Sheet.Position.Y + 12f - TitleTop + Rise, Sheet.Size.X, 162f));

        float shortFoot = Sheet.Position.Y + (hasWon ? ShortWon : ShortLost) + ButtonGap;
        PlaceButton(__result, "%ContinueButton", LeftButton with { Position = new Vector2(Sheet.GetCenter().X - LeftButton.Size.X / 2f, shortFoot) });
        PlaceButton(__result, "%LeaderboardButton", LeftButton);
        // NReturnToMainMenuButton subtracts 140 from its resting position in _Ready.
        PlaceButton(__result, "%MainMenuButton", LeftButton with { Position = LeftButton.Position + new Vector2(140f, 0f) });
        PlaceButton(__result, "%ViewRunButton", RightButton);
    }

    // From the left side of the card to the right side of the sheet, with a margin.
    private const float NeededWidth = 1760f;

    private static void Fit(NGameOverScreen screen) =>
        screen.Scale = Vector2.One * Mathf.Min(1f, NGame.Instance!.GetViewportRect().Size.X / NeededWidth);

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

        // It covers the table with everything on it, also for the pointer. Vanilla has another cover above the picture.
        screen.GetNode<Control>("%SummaryBackstop").MouseFilter = Control.MouseFilterEnum.Ignore;
        NRun.Instance!.GlobalUi.TopBar.Pause.MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Disabled;
        ColorRect ground = LayGround(stage, new ShaderMaterial { Shader = GroundLook });
        ground.Name = GroundName;
        ground.MouseFilter = Control.MouseFilterEnum.Stop;
        stage.MoveChild(ground, 0);
        ColorRect ink = LayGround(stage, MakeInk(InkBelow));
        ink.Name = InkName;
        stage.MoveChild(ink, 1);
        ShaderMaterial above = MakeInk(InkAbove);
        above.SetShaderParameter("left", Sheet.Position.X - 40f - Stage.X / 2f);
        LayGround(screen, above).Name = InkName;
        Layers.Put(NRun.Instance.GetNode<CanvasItem>("%RoomContainer"), Layers.Table);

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
        picture.PivotOffset = Picture.Size / 2f;
        picture.Rotation = PictureTurn;
        AddRules(picture, RunStateOf(__instance).Modifiers);

        LaySheet(stage, won);
        PrintBanner(screen);
        PrintSummary(screen, won);
        PrintLeaderboard(screen.GetNode<Control>("%DailyRunLeaderboard"));
    }

    private static ShaderMaterial MakeInk(float strength)
    {
        ShaderMaterial ink = new() { Shader = InkLook };
        ink.SetShaderParameter("strength", strength);
        return ink;
    }

    /// <summary>Adds something above the others that covers the whole table.</summary>
    private static ColorRect LayGround(Node parent, ShaderMaterial look)
    {
        ColorRect ground = new() { Material = look, MouseFilter = Control.MouseFilterEnum.Ignore, Modulate = Colors.Transparent };
        parent.AddChild(ground);
        Place(ground, new Rect2((Stage - GroundSize) / 2f, GroundSize));
        return ground;
    }

    /// <summary>The modifiers of the run are printed at the lower edge of the picture.</summary>
    private static void AddRules(Control picture, IReadOnlyList<ModifierModel> modifiers)
    {
        if (modifiers.Count == 0)
        {
            return;
        }
        HFlowContainer rules = RunRules.MakeRow(modifiers);
        rules.Alignment = FlowContainer.AlignmentMode.Center;
        picture.AddChild(rules);
        rules.Size = new Vector2(Picture.Size.X - 2f * RulesInset, 0f);
        rules.Resized += () => rules.Position = new Vector2(
            RulesInset, Picture.Size.Y - PictureEdge - PictureFoot - RulesGap - rules.Size.Y);
    }

    private static void LaySheet(Control stage, bool hasWon)
    {
        ColorRect sheet = new()
        {
            Name = SheetName,
            Material = new ShaderMaterial { Shader = SheetLook },
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Modulate = Colors.Transparent,
        };
        stage.AddChild(sheet);
        stage.MoveChild(sheet, stage.GetNode("%SummaryBackstop").GetIndex() + 1);
        Place(sheet, Sheet with { Size = new Vector2(Sheet.Size.X, hasWon ? ShortWon : ShortLost) });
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
        Place(damage, new Rect2(Sheet.Position + new Vector2(Inset, 136f), new Vector2(InnerWidth, ShortWon - 136f - FootMargin)));
    }

    private static void PrintSummary(Node screen, bool hasWon)
    {
        float top = hasWon ? 126f : 216f;
        Vector2 size = new(Sheet.Size.X, Sheet.Size.Y - FootMargin - top);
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
        // The unused vanilla button hides just beyond a 16:9 screen. A taller screen exposes it.
        __instance.GetNode<Control>("%ViewRunButton").Visible = false;
        Viewport viewport = __instance.GetViewport();
        Control banner = __instance.GetNode<Control>("%Banner");
        Control sheet = __instance.GetNode<Control>($"%ScreenshakeContainer/{SheetName}");
        void Resize()
        {
            Fit(__instance);
            // NCommonBanner writes a viewport position into local coordinates on resize.
            float rise = sheet.Size.Y < Sheet.Size.Y ? Rise : 0f;
            banner.Position = Sheet.Position + new Vector2(0f, 12f - TitleTop + rise);
        }
        viewport.SizeChanged += Resize;
        __instance.TreeExiting += () => viewport.SizeChanged -= Resize;
        MegaLabel name = new()
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MaxFontSize = 42,
        };
        name.AddThemeFontOverride("font", __instance.GetNode<Label>("%Banner/%Label").GetThemeFont("font"));
        __instance.GetNode("%ScreenshakeContainer/CsUiPicture").AddChild(name);
        Paper.PrintTitle(name, CardText);
        name.Position = new Vector2(PictureEdge + 16f, Picture.Size.Y - PictureEdge - PictureFoot + 6f);
        name.Size = new Vector2(Picture.Size.X - 2f * PictureEdge - 32f, PictureFoot - 12f);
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
            foreach (Node2D figure in party)
            {
                Vector2 place = Ground + new Vector2((figure.Position.X - (first + last) / 2f) * squeeze, 0f);
                tween.TweenProperty(figure, "position", place, ArriveTime).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
            }
        }
        Node stage = __instance.GetNode("%ScreenshakeContainer");
        foreach (Node cover in new[] { stage.GetNode(GroundName), stage.GetNode(InkName), __instance.GetNode(InkName) })
        {
            tween.TweenProperty(cover, "modulate", Colors.White, ArriveTime * 0.6f);
        }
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
