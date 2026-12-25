using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Save;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using MegaCrit.Sts2.Core.Nodes.Screens.RunHistoryScreen;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace CsUi;

/// <summary>
/// The second page of the sheet at the end of a run: the relics and the deck, printed like in the run history. A button
/// in the foot of the sheet turns the page.
/// </summary>
internal sealed class EndingBelongings
{
    private const float Top = 100f;
    private const float SideMargin = 8f;
    private const float MaskWidth = EndingPage.Inset - SideMargin + EndingPage.InnerWidth + 2f;
    private const float ScrollbarWidth = 48f;
    private const float ScrollbarInset = 18f;
    private const float PaddingTop = 4f;
    private const float PaddingBottom = 18f;
    private const int SectionGap = 22;

    // Three columns of cards.
    private const int CardsInset = 8;
    private const float CardWidth = 278f;
    private const float CardTipGap = 22f;
    private const float ScreenMargin = 24f;

    private const float ButtonGap = 8f;
    private const float FadeOut = 0.1f;
    private const float FadeIn = 0.16f;

    // The mean color of tip_paper.gdshader.
    private static readonly Color PaperColor = new(0.968f, 0.953f, 0.898f);

    private static readonly char[] ListEnd = [' ', ',', '，', '、', '،'];
    private static readonly Regex CountSpace = new(@"(?<=\d) (?=\S)");

    private static EndingBelongings? _current;

    private readonly NGameOverScreen _screen;
    private readonly SerializablePlayer _player;
    private readonly NRunSummary _summary;
    private readonly Control _score;
    private readonly Control _quote;
    private readonly Control _badges;
    private readonly NButton _mainMenu;
    private readonly NButton _leaderboard;
    private readonly NViewRunButton _toggle;
    private readonly ColorRect _cover;
    private readonly List<Control> _entries = [];

    private NScrollableContainer? _page;
    private Control _relics = null!;
    private Control _cards = null!;
    private Control? _lastEntry;
    private Tween? _turn;
    private bool _isOpen;

    private EndingBelongings(NGameOverScreen screen, SerializablePlayer player)
    {
        _screen = screen;
        _player = player;
        Node root = screen;
        _summary = root.GetNode<NRunSummary>("%RunSummaryContainer");
        _score = _summary.GetParent<Control>();
        _quote = root.GetNode<Control>("%DeathQuoteLabel");
        _badges = root.GetNode<Control>("%BadgeContainer");
        _mainMenu = root.GetNode<NButton>("%MainMenuButton");
        _leaderboard = root.GetNode<NButton>("%LeaderboardButton");
        _toggle = AddToggle(root);

        // The page fades through a blank sheet, because vanilla animates the modulate of what is printed on the first page.
        _cover = new ColorRect
        {
            Name = "CsUiBlankPage",
            Color = PaperColor,
            Modulate = Colors.Transparent,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        AddBelow(_cover, root.GetNode("%ContinueButton"));
        EndingPage.Place(_cover, PageRect());

        screen.Connect(Control.SignalName.FocusEntered, Callable.From(PassFocus));
        screen.Connect(Node.SignalName.TreeExiting, Callable.From(Forget));
    }

    private void Forget()
    {
        if (_current == this)
        {
            _current = null;
        }
    }

    private static Rect2 PageRect() => new(
        EndingPage.Sheet.Position + new Vector2(SideMargin, Top),
        new Vector2(EndingPage.Sheet.Size.X - 2f * SideMargin, EndingPage.Sheet.Size.Y - EndingPage.FootHeight - Top));

    /// <summary>
    /// Vanilla has a button for the run history that it never shows. A copy of it has a hotkey that no other button of
    /// this screen uses.
    /// </summary>
    private NViewRunButton AddToggle(Node root)
    {
        Control original = root.GetNode<Control>("%ViewRunButton");
        NViewRunButton toggle = (NViewRunButton)original.Duplicate();
        toggle.Name = "CsUiTurnPage";
        toggle.FocusMode = Control.FocusModeEnum.All;
        EndingPage.PlaceButton(toggle, ".", TogglePlace(_mainMenu.Size));
        original.GetParent().AddChild(toggle);
        toggle.Disable();
        toggle.Visible = false;
        toggle.Connect(NClickableControl.SignalName.Released, Callable.From<NButton>(_ => Turn(!_isOpen)));
        return toggle;
    }

    private static Rect2 TogglePlace(Vector2 size) => new(
        EndingPage.Sheet.GetCenter().X + size.X / 2f + ButtonGap,
        EndingPage.Sheet.End.Y - (EndingPage.FootHeight + size.Y) / 2f,
        size.X,
        size.Y);

    private static void AddBelow(Control layer, Node above)
    {
        Node parent = above.GetParent();
        parent.AddChild(layer);
        parent.MoveChild(layer, above.GetIndex());
    }

    private void ShowToggle()
    {
        PrintLabel();
        // Vanilla lets this button slide in from the side and hides it.
        EndingPage.Place(_toggle, TogglePlace(_toggle.Size));
        _toggle.Enable();
        _toggle.Visible = true;

        FrontButton.FocusMode = Control.FocusModeEnum.All;
        NodePath path = _toggle.GetPath();
        List<Control> last = _summary.DefaultFocusedControl is { } find
            ? find.GetParent().GetChildren().OfType<Control>().Where(item => item.Visible).ToList()
            : _badges.GetChildren().OfType<Control>().ToList();
        foreach (Control item in last)
        {
            item.FocusNeighborBottom = path;
        }
        if (last.Count == 0)
        {
            _screen.FocusNeighborTop = _screen.FocusNeighborBottom = path;
            _screen.FocusNeighborLeft = _screen.FocusNeighborRight = path;
        }
        LinkButtons();
    }

    /// <summary>The button in the middle of the foot. Daily runs lead to the leaderboard first.</summary>
    private NButton FrontButton => _mainMenu.IsEnabled ? _mainMenu : _leaderboard;

    private void PrintLabel()
    {
        string text = _isOpen
            ? new LocString("main_menu_ui", "LEADERBOARDS.scoreHeader").GetFormattedText()
            : Header("MULTIPLAYER_EXPANDED_STATE.relicHeader") + " · " + Header("MULTIPLAYER_EXPANDED_STATE.cardHeader");
        _toggle.GetNode<MegaLabel>("Label").SetTextAutoSize(text);
    }

    private static string Header(string key) => new LocString("gameplay_ui", key).GetFormattedText().StripBbCode();

    private void Turn(bool isOpen)
    {
        _isOpen = isOpen;
        PrintLabel();
        _turn?.Kill();
        _turn = _cover.CreateTween();
        _turn.TweenProperty(_cover, "modulate:a", 1f, FadeOut);
        _turn.TweenCallback(Callable.From(Swap));
        _turn.TweenProperty(_cover, "modulate:a", 0f, FadeIn);
    }

    private void Swap()
    {
        _page ??= MakePage();
        Control? focused = _screen.GetViewport().GuiGetFocusOwner();
        bool isFocusKept = focused == _toggle || focused == FrontButton;
        _page.Visible = _isOpen;
        _score.Visible = _quote.Visible = !_isOpen;
        // Select belongs to the entries here, and vanilla shows it on the button in the middle.
        FrontButton.GetNode<CanvasItem>("%HotkeyIcon").Modulate = _isOpen ? Colors.Transparent : Colors.White;
        LinkButtons();
        if (!isFocusKept)
        {
            (_isOpen ? Entry : _screen.FocusedControlFromTopBar ?? _screen).TryGrabFocus();
        }
    }

    /// <summary>Where the focus returns to on the second page.</summary>
    private Control Entry => _lastEntry ?? _entries.FirstOrDefault() ?? _toggle;

    /// <summary>Vanilla gives the focus to the screen itself when something in front of it was closed.</summary>
    private void PassFocus()
    {
        if (_isOpen && _page != null)
        {
            Callable.From(() => Entry.TryGrabFocus()).CallDeferred();
        }
    }

    private void LinkButtons()
    {
        NButton front = FrontButton;
        Control above = _isOpen
            ? _entries.LastOrDefault() ?? _toggle
            : _summary.DefaultFocusedControl ?? _badges.GetChildren().OfType<Control>().FirstOrDefault() ?? _toggle;
        Link(front, above, front, front, _toggle);
        Link(_toggle, above, _toggle, front, _toggle);
    }

    private static void Link(Control control, Control top, Control bottom, Control left, Control right)
    {
        control.FocusNeighborTop = top.GetPath();
        control.FocusNeighborBottom = bottom.GetPath();
        control.FocusNeighborLeft = left.GetPath();
        control.FocusNeighborRight = right.GetPath();
    }

    private NScrollableContainer MakePage()
    {
        Rect2 rect = PageRect();
        NScrollableContainer page = new() { Name = "CsUiBelongings" };
        Control mask = new()
        {
            Name = "Mask",
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Pass,
            Size = new Vector2(MaskWidth, rect.Size.Y),
        };
        page.AddChild(mask);
        VBoxContainer content = new()
        {
            Name = "Content",
            Position = new Vector2(EndingPage.Inset - SideMargin, PaddingTop),
            Size = new Vector2(EndingPage.InnerWidth, 0f),
        };
        content.AddThemeConstantOverride("separation", SectionGap);
        mask.AddChild(content);
        Control scrollbar = PreloadManager.Cache.GetScene("res://scenes/ui/scrollbar.tscn").Instantiate<Control>();
        scrollbar.Name = "Scrollbar";
        page.AddChild(scrollbar);
        scrollbar.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        scrollbar.Position = new Vector2(MaskWidth, ScrollbarInset);
        scrollbar.Size = new Vector2(ScrollbarWidth, rect.Size.Y - 2f * ScrollbarInset);

        // The lists only exist inside the scene of the run history.
        Node journal = PreloadManager.Cache.GetScene(NRunHistory.AssetPaths[0]).Instantiate();
        NRelicHistory relics = Take<NRelicHistory>(journal, "%RelicHistory", "MarginContainer/RelicsContainer", content);
        NDeckHistory deck = Take<NDeckHistory>(journal, "%DeckHistory", "MarginContainer/CardContainer", content);
        journal.Free();
        RunJournal.PrintList(relics, 6);
        RunJournal.PrintList(deck, 12);
        relics.GetNode<Control>("MarginContainer").AddThemeConstantOverride("margin_left", 0);
        relics.GetNode<Control>("MarginContainer").AddThemeConstantOverride("margin_right", 0);
        deck.GetNode<Control>("MarginContainer").AddThemeConstantOverride("margin_left", CardsInset);
        deck.GetNode<Control>("MarginContainer").AddThemeConstantOverride("margin_right", 0);

        AddBelow(page, _cover);
        EndingPage.Place(page, rect);
        page.DisableScrollingIfContentFits();
        page.UpdatePadding(PaddingTop, PaddingBottom);
        _relics = relics.GetNode<Control>("MarginContainer/RelicsContainer");
        _cards = deck.GetNode<Control>("MarginContainer/CardContainer");
        Fill(relics, deck);
        return page;
    }

    private static T Take<T>(Node journal, string path, string list, Node target)
        where T : Control
    {
        T section = journal.GetNode<T>(path);
        section.GetParent().RemoveChild(section);
        section.Owner = null;
        // Vanilla finds the list by its unique name.
        Node container = section.GetNode(list);
        container.Owner = section;
        container.UniqueNameInOwner = true;
        target.AddChild(section);
        return section;
    }

    private void Fill(NRelicHistory relics, NDeckHistory deck)
    {
        Player owner = Player.CreateForNewRun(
            SaveUtil.CharacterOrDeprecated(_player.CharacterId!),
            SaveManager.Instance.GenerateUnlockStateFromProgress(),
            _player.NetId);
        relics.LoadRelics(owner, _player.Relics);
        deck.LoadDeck(owner, _player.Deck);
        TidyHeader(relics);
        TidyHeader(deck);
        deck.Connect(NDeckHistory.SignalName.Hovered, Callable.From<NDeckHistoryEntry>(ShowCard));
        deck.Connect(NDeckHistory.SignalName.Unhovered, Callable.From<NDeckHistoryEntry>(NHoverTipSet.Remove));
        foreach (NDeckHistoryEntry card in _cards.GetChildren().OfType<NDeckHistoryEntry>())
        {
            Widen(card);
        }
        _entries.AddRange(_relics.GetChildren().Concat(_cards.GetChildren()).OfType<Control>());
        foreach (Control entry in _entries)
        {
            entry.Connect(Control.SignalName.FocusEntered, Callable.From(() => _lastEntry = entry));
        }
        _relics.Connect(Container.SignalName.SortChildren, Callable.From(LinkEntries));
        _cards.Connect(Container.SignalName.SortChildren, Callable.From(LinkEntries));
    }

    /// <summary>
    /// A line of the header does not end between a count and what it counts, and the list of counts has no comma at the end.
    /// </summary>
    private static void TidyHeader(Node list)
    {
        MegaRichTextLabel header = list.GetNode<MegaRichTextLabel>("Header");
        header.Text = CountSpace.Replace(header.Text.TrimEnd(ListEnd), "\u00a0");
    }

    private static void Widen(NDeckHistoryEntry card)
    {
        card.CustomMinimumSize = card.CustomMinimumSize with { X = CardWidth };
        MegaLabel name = card.GetNode<MegaLabel>("%Label");
        Control place = name.GetParent<Control>();
        place.Size = place.Size with { X = CardWidth - place.Position.X };
        name.Size = name.Size with { X = place.Size.X };
        name.SetTextAutoSize(name.Text);
    }

    /// <summary>The whole card beside the sheet, where it does not cover the list.</summary>
    private void ShowCard(NDeckHistoryEntry entry)
    {
        if (NHoverTipSet.CreateAndShow(entry, HoverTipFactory.FromCard(entry.Card)) is not { } tips)
        {
            return;
        }
        Transform2D view = _page!.GetGlobalTransform();
        Vector2 edge = view * new Vector2(-SideMargin - CardTipGap, 0f);
        tips.SetAlignment(new Rect2(edge, Vector2.Zero), HoverTipAlignment.Right);
        Control card = tips.GetChild<Control>(1);
        float middle = entry.GetGlobalRect().GetCenter().Y - card.Size.Y / 2f;
        float lowest = Mathf.Max(ScreenMargin, _page.GetViewportRect().Size.Y - ScreenMargin - card.Size.Y);
        card.GlobalPosition = card.GlobalPosition with { Y = Mathf.Clamp(middle, ScreenMargin, lowest) };
    }

    /// <summary>
    /// Leads the focus through the rows. By itself it would jump from the list to the buttons that lie over the rows below
    /// the visible part.
    /// </summary>
    private void LinkEntries()
    {
        List<List<Control>> rows = [.. RowsOf(_relics), .. RowsOf(_cards)];
        for (int i = 0; i < rows.Count; i++)
        {
            List<Control> row = rows[i];
            for (int j = 0; j < row.Count; j++)
            {
                Control entry = row[j];
                Link(
                    entry,
                    i > 0 ? Nearest(rows[i - 1], entry) : entry,
                    i < rows.Count - 1 ? Nearest(rows[i + 1], entry) : _toggle,
                    j > 0 ? row[j - 1] : entry,
                    j < row.Count - 1 ? row[j + 1] : entry);
            }
        }
    }

    private static IEnumerable<List<Control>> RowsOf(Control list) => list.GetChildren().OfType<Control>()
        .GroupBy(entry => entry.Position.Y)
        .OrderBy(row => row.Key)
        .Select(row => row.OrderBy(entry => entry.Position.X).ToList());

    private static Control Nearest(List<Control> row, Control entry)
    {
        float middle = entry.GetGlobalRect().GetCenter().X;
        return row.MinBy(other => Mathf.Abs(other.GetGlobalRect().GetCenter().X - middle))!;
    }

    /// <summary>The leaderboard takes the place of the first page and has a title of its own.</summary>
    private void Close()
    {
        bool hasFocus = _screen.GetViewport().GuiGetFocusOwner() is { } focused
            && (focused == _toggle || focused == _leaderboard || _page?.IsAncestorOf(focused) == true);
        if (_isOpen)
        {
            _isOpen = false;
            Swap();
        }
        _turn?.Kill();
        _cover.Modulate = Colors.Transparent;
        _toggle.Disable();
        _toggle.Visible = false;
        if (hasFocus)
        {
            _screen.TryGrabFocus();
        }
    }

    private bool TakesSelect(Control control) =>
        control == _toggle || control == FrontButton || _page?.IsAncestorOf(control) == true;

    [HarmonyPatch]
    private static class Patches
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(NGameOverScreen), nameof(NGameOverScreen._Ready))]
        private static void AfterReady(NGameOverScreen __instance, PostRunProgressUpdateResult ____result)
        {
            if (LocalContext.GetMe(____result.run) is { } player)
            {
                _current = new EndingBelongings(__instance, player);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(NGameOverScreen), "AnimateRunSummary")]
        private static void AfterSummary(ref Task __result) => __result = ShowAfter(__result);

        private static async Task ShowAfter(Task summary)
        {
            EndingBelongings? page = _current;
            await summary;
            if (page != null && page == _current)
            {
                page.ShowToggle();
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(NGameOverScreen), "ShowLeaderboard")]
        private static void BeforeLeaderboard() => _current?.Close();

        [HarmonyPostfix]
        [HarmonyPatch(typeof(NGameOverScreen), nameof(NGameOverScreen.FocusedControlFromTopBar), MethodType.Getter)]
        private static void AfterFocusFromTopBar(ref Control? __result)
        {
            if (_current is { _isOpen: true } page)
            {
                __result = page.Entry;
            }
        }

        /// <summary>
        /// The button in the middle is also pressed by the select key, wherever the focus is. An entry that has the focus
        /// keeps the key for itself.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(NClickableControl), nameof(NClickableControl._GuiInput))]
        private static void AfterInput(NClickableControl __instance, InputEvent inputEvent)
        {
            if (_current is { } page && inputEvent is not InputEventMouse && inputEvent.IsAction(MegaInput.select)
                && page.TakesSelect(__instance))
            {
                __instance.AcceptEvent();
            }
        }
    }
}
