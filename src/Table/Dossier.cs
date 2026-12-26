using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.RunHistoryScreen;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace CsUi;

/// <summary>
/// The right half of the table is the file of this run. Next to the deck stands a sheet with everything else that a
/// player has, and with what happened on every floor. It can show any player.
/// </summary>
[HarmonyPatch]
internal sealed class Dossier
{
    /// <summary>The part of the screen on the right that the sheet needs.</summary>
    public const float Width = 580f;

    private const float SheetWidth = 540f;
    private const float Right = 18f;
    private const float Top = 126f;
    private const float Bottom = 22f;
    // The row of the table that the sheet slides with.
    private const float PanRow = 0f;

    private const float SideMargin = 26f;
    private const float ScrollbarWidth = 48f;
    private const float InnerWidth = SheetWidth - SideMargin - ScrollbarWidth;
    private const float ScrollbarInset = 34f;
    private const float PaddingTop = 26f;
    private const float PaddingBottom = 24f;
    private const int SectionGap = 16;

    private const float NumberTile = 40f;
    private const int NameSize = 28;
    private const int NumberSize = 26;

    private const float RowHeight = 58f;
    private const float PlaceSize = 60f;
    private const int PlaceNameSize = 21;
    private const int GainSize = 18;
    private const int FloorWidth = 34;

    private static readonly Color GoldColor = new("e7ca20");
    private static readonly Color GoldInk = new("9a7412");
    private static readonly Color Loss = new("b3262e");
    private static readonly Color Gain = new("2f7d4e");
    private static readonly Color Soft = new("4d6266");

    private static readonly ConditionalWeakTable<NDeckViewScreen, Dossier> All = new();
    private static readonly AccessTools.FieldRef<NDeckViewScreen, Player> PlayerOf =
        AccessTools.FieldRefAccess<NDeckViewScreen, Player>("_player");
    private static readonly AccessTools.FieldRef<NDeckViewScreen, CardPile> PileOf =
        AccessTools.FieldRefAccess<NDeckViewScreen, CardPile>("_pile");

    private readonly NDeckViewScreen _screen;
    private readonly ColorRect _sheet;
    private readonly VBoxContainer _content;
    private readonly NScrollableContainer _page;
    private readonly RunHistory _run;
    private readonly RunState _state;
    private readonly List<Control> _faces = [];
    private readonly List<Control> _rules = [];
    private readonly List<Control> _floors = [];
    private Control? _relics;

    private Dossier(NDeckViewScreen screen)
    {
        _screen = screen;
        _state = RunManager.Instance.DebugOnlyGetState()!;
        _run = HistoryOf(_state);
        _sheet = Paper.Make();
        _sheet.Name = "CsUiDossier";
        _sheet.MouseFilter = Control.MouseFilterEnum.Stop;
        screen.AddChild(_sheet);
        _sheet.AnchorLeft = _sheet.AnchorRight = 1f;
        _sheet.AnchorBottom = 1f;
        _sheet.OffsetTop = Top;
        _sheet.OffsetBottom = -Bottom;

        _page = new NScrollableContainer { Name = "CsUiPage" };
        Control mask = new()
        {
            Name = "Mask",
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Pass,
        };
        _page.AddChild(mask);
        _content = new VBoxContainer
        {
            Name = "Content",
            Position = new Vector2(SideMargin, PaddingTop),
            Size = new Vector2(InnerWidth, 0f),
        };
        _content.AddThemeConstantOverride("separation", SectionGap);
        mask.AddChild(_content);
        Control scrollbar = PreloadManager.Cache.GetScene("res://scenes/ui/scrollbar.tscn").Instantiate<Control>();
        scrollbar.Name = "Scrollbar";
        _page.AddChild(scrollbar);
        float height = screen.GetViewportRect().Size.Y - Top - Bottom;
        mask.Size = new Vector2(SheetWidth - ScrollbarWidth, height);
        scrollbar.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        scrollbar.Position = new Vector2(SheetWidth - ScrollbarWidth, ScrollbarInset);
        scrollbar.Size = new Vector2(ScrollbarWidth, height - 2f * ScrollbarInset);
        _sheet.AddChild(_page);
        _page.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _page.DisableScrollingIfContentFits();
        _page.UpdatePadding(PaddingTop, PaddingBottom);

        Fill(PlayerOf(screen));
        Slide();
    }

    /// <summary>Adds the sheet to a deck that is laid on the right half of the table.</summary>
    public static Control Open(NDeckViewScreen screen)
    {
        Dossier dossier = new(screen);
        All.Add(screen, dossier);
        return dossier._sheet;
    }

    /// <summary>Moves the sheet with the table.</summary>
    public static void Slide(Control screen)
    {
        if (screen is NDeckViewScreen deck && All.TryGetValue(deck, out Dossier? dossier))
        {
            dossier.Slide();
        }
    }

    private void Slide()
    {
        float away = (TablePan.Station - TableView.Pan) / TableView.UnitAt(PanRow);
        _sheet.OffsetRight = away - Right;
        _sheet.OffsetLeft = away - Right - SheetWidth;
    }

    private static RunHistory HistoryOf(RunState state) => new()
    {
        PlatformType = RunManager.Instance.NetService.Platform,
        GameMode = state.GameMode,
        Ascension = state.AscensionLevel,
        Players = [.. state.Players.Select(player => new RunHistoryPlayer { Id = player.NetId, Character = player.Character.Id })],
    };

    /// <summary>Shows the deck and the sheet of another player on the same screen.</summary>
    private void Show(Player player)
    {
        if (PlayerOf(_screen) == player)
        {
            return;
        }
        Action refresh = AccessTools.MethodDelegate<Action>(
            AccessTools.Method(typeof(NDeckViewScreen), "OnPileContentsChanged"), _screen);
        PileOf(_screen).ContentsChanged -= refresh;
        PlayerOf(_screen) = player;
        PileOf(_screen) = PileType.Deck.GetPile(player);
        PileOf(_screen).ContentsChanged += refresh;
        refresh();
        Fill(player);
        _page.InstantlyScrollToTop();
        if (NControllerManager.Instance is { IsUsingDirectionalNavigation: true })
        {
            _faces[_state.Players.ToList().IndexOf(player)].CallDeferred(Control.MethodName.GrabFocus);
        }
    }

    /// <summary>The last button above the cards leads to the sheet, and its left side leads back.</summary>
    private void LinkFocus()
    {
        Control sorter = _screen.GetNode<Control>("%AlphabeticalSorter");
        List<List<Control>> rows = [.. FocusRows.In(_relics!), .. _floors.Select(floor => new List<Control> { floor })];
        if (_rules.Count > 0)
        {
            rows.Insert(0, _rules);
        }
        if (_faces.Count > 0)
        {
            rows.Insert(0, _faces);
        }
        FocusRows.Link(rows, below: null, sorter);
        if (rows.Count > 0)
        {
            sorter.FocusNeighborRight = rows[0][0].GetPath();
        }
    }

    private void Fill(Player player)
    {
        foreach (Node old in _content.GetChildren())
        {
            _content.RemoveChild(old);
            old.QueueFree();
        }
        _faces.Clear();
        _rules.Clear();
        _floors.Clear();
        if (_state.Players.Count > 1)
        {
            _content.AddChild(MakePlayers(player));
            _content.AddChild(Shorten(MakeLabel(
                $"{PlatformUtil.GetPlayerName(_run.PlatformType, player.NetId)} · {player.Character.Title.GetFormattedText()}",
                NameSize, Skin.Ink)));
        }
        _content.AddChild(MakeNumbers(player));
        if (_state.Modifiers.Count > 0)
        {
            Control rules = RunRules.MakeRow(_state.Modifiers);
            _content.AddChild(rules);
            _rules.AddRange(rules.GetChildren().Cast<Control>());
        }
        AddRelics(player);
        AddFloors(player);
        _relics!.Connect(Container.SignalName.SortChildren, Callable.From(LinkFocus));
    }

    private Control MakePlayers(Player shown)
    {
        HFlowContainer row = new();
        row.AddThemeConstantOverride("h_separation", 6);
        foreach (Player player in _state.Players)
        {
            NRunHistoryPlayerIcon icon = PreloadManager.Cache.GetScene(NRunHistoryPlayerIcon.scenePath)
                .Instantiate<NRunHistoryPlayerIcon>();
            row.AddChild(icon);
            _faces.Add(icon);
            // It gets ready when the row is in the tree.
            icon.Ready += () =>
            {
                icon.LoadRun(_run.Players.First(entry => entry.Id == player.NetId), _run);
                if (player == shown)
                {
                    icon.Select();
                }
            };
            icon.Connect(NClickableControl.SignalName.Released, Callable.From<NButton>(_ => Show(player)));
        }
        return row;
    }

    private static Control MakeNumbers(Player player)
    {
        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 10);
        TextureRect heart = new() { CustomMinimumSize = Vector2.One * NumberTile, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        LicensedArt.Health.Cover(heart, NumberTile);
        row.AddChild(heart);
        row.AddChild(MakeLabel($"{player.Creature.CurrentHp}/{player.Creature.MaxHp}", NumberSize, Skin.Ink));
        ColorRect gold = RecordParts.MakeAspect(
            ResourceLoader.Load<Texture2D>("res://images/packed/sprite_fonts/gold_icon.png"), NumberTile, GoldColor, Aspects.Pattern.Rays);
        gold.CustomMinimumSize = gold.Size;
        gold.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(new Control { CustomMinimumSize = new Vector2(6f, 0f) });
        row.AddChild(gold);
        row.AddChild(MakeLabel($"{player.Gold}", NumberSize, Skin.Ink));
        row.AddChild(MakePotions(player));
        return row;
    }

    /// <summary>All places for potions, also the empty ones. Many of them use more than one row.</summary>
    private static Control MakePotions(Player player)
    {
        HFlowContainer places = new()
        {
            Alignment = FlowContainer.AlignmentMode.End,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        places.AddThemeConstantOverride("h_separation", 4);
        places.AddThemeConstantOverride("v_separation", 4);
        foreach (PotionModel? potion in player.PotionSlots)
        {
            NPotionHolder holder = NPotionHolder.Create(isUsable: false);
            places.AddChild(holder);
            holder.Ready += () =>
            {
                if (potion != null)
                {
                    NPotion picture = NPotion.Create(potion)!;
                    holder.AddPotion(picture);
                    picture.Position = Vector2.Zero;
                }
                RunJournal.PrintPotion(holder);
            };
        }
        return places;
    }

    private void AddRelics(Player player)
    {
        Node journal = PreloadManager.Cache.GetScene(NRunHistory.AssetPaths[0]).Instantiate();
        NRelicHistory relics = RunJournal.Take<NRelicHistory>(journal, "%RelicHistory", "MarginContainer/RelicsContainer", _content);
        journal.Free();
        RunJournal.PrintList(relics, 6);
        relics.GetNode<Control>("MarginContainer").AddThemeConstantOverride("margin_left", 0);
        relics.GetNode<Control>("MarginContainer").AddThemeConstantOverride("margin_right", 0);
        relics.LoadRelics(player, player.Relics.Select(relic => relic.ToSerializable()));
        RunJournal.TidyHeader(relics);
        _relics = relics.GetNode<Control>("MarginContainer/RelicsContainer");
    }

    /// <summary>The floors of every act, the last one first.</summary>
    private void AddFloors(Player player)
    {
        IReadOnlyList<IReadOnlyList<MapPointHistoryEntry>> acts = _state.MapPointHistory;
        int above = acts.Sum(act => act.Count);
        for (int act = acts.Count - 1; act >= 0; act--)
        {
            above -= acts[act].Count;
            VBoxContainer list = new();
            list.AddThemeConstantOverride("separation", 0);
            Label title = MakeLabel(_state.Acts[act].Title.GetFormattedText(), NumberSize, Skin.Ink);
            ColorRect line = Paper.MakeLine(default);
            title.AddChild(line);
            line.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
            line.OffsetTop = 1f;
            line.OffsetBottom = 2.5f;
            list.AddChild(title);
            list.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 8f) });
            for (int i = acts[act].Count - 1; i >= 0; i--)
            {
                MapPointHistoryEntry entry = acts[act][i];
                if (entry.PlayerStats.FirstOrDefault(stats => stats.PlayerId == player.NetId) is { } stats)
                {
                    list.AddChild(MakeFloor(entry, stats, above + i + 1));
                }
            }
            _content.AddChild(list);
        }
    }

    private Control MakeFloor(MapPointHistoryEntry entry, PlayerMapPointHistoryEntry stats, int floor)
    {
        HBoxContainer row = new() { CustomMinimumSize = new Vector2(InnerWidth, RowHeight) };
        row.AddThemeConstantOverride("separation", 6);
        Label number = MakeLabel($"{floor}", GainSize, Soft);
        number.CustomMinimumSize = new Vector2(FloorWidth, 0f);
        number.HorizontalAlignment = HorizontalAlignment.Right;
        row.AddChild(number);

        // Its tip tells everything that happened there.
        NMapPointHistoryEntry place = NMapPointHistoryEntry.Create(_run, entry, floor);
        place.Ready += () => place.SetPlayer(_run.Players.First(player => player.Id == stats.PlayerId));
        Control holder = new() { CustomMinimumSize = new Vector2(PlaceSize, RowHeight) };
        holder.AddChild(place);
        _floors.Add(place);
        place.Position = new Vector2(0f, (RowHeight - PlaceSize) / 2f);
        row.AddChild(holder);

        VBoxContainer lines = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            Alignment = BoxContainer.AlignmentMode.Center,
        };
        lines.AddThemeConstantOverride("separation", -4);
        row.AddChild(lines);
        HBoxContainer first = new();
        first.AddThemeConstantOverride("separation", 10);
        lines.AddChild(first);
        first.AddChild(Shorten(MakeLabel(NameOf(entry, stats), PlaceNameSize, Skin.Ink)));
        AddChange(first, stats.HpHealed + stats.MaxHpGained - stats.DamageTaken - stats.MaxHpLost, Gain, Loss);
        AddChange(first, stats.GoldGained - stats.GoldSpent - stats.GoldLost - stats.GoldStolen, GoldInk, GoldInk);
        string changes = string.Join(" · ", ChangesOf(stats));
        if (changes != "")
        {
            lines.AddChild(Shorten(MakeLabel(changes, GainSize, Soft)));
        }
        return row;
    }

    private static void AddChange(Control row, int change, Color gain, Color loss)
    {
        if (change != 0)
        {
            row.AddChild(MakeLabel($"{change:+0;-0}", PlaceNameSize, change > 0 ? gain : loss));
        }
    }

    private static string NameOf(MapPointHistoryEntry entry, PlayerMapPointHistoryEntry stats)
    {
        MapPointRoomHistoryEntry room = entry.Rooms[0];
        return room.RoomType switch
        {
            RoomType.Event => SaveUtil.EventOrDeprecated(room.ModelId!).Title.GetFormattedText(),
            RoomType.Shop => new LocString("static_hover_tips", "ROOM_MERCHANT.title").GetFormattedText(),
            RoomType.Treasure => new LocString("static_hover_tips", "ROOM_TREASURE.title").GetFormattedText(),
            RoomType.RestSite when stats.RestSiteChoices.Count > 0 => string.Join(
                ", ", stats.RestSiteChoices.Select(choice => new LocString("rest_site_ui", $"OPTION_{choice}.name").GetFormattedText())),
            RoomType.RestSite => new LocString("static_hover_tips", "ROOM_REST.title").GetFormattedText(),
            _ => SaveUtil.EncounterOrDeprecated(room.ModelId!).Title.GetFormattedText(),
        };
    }

    /// <summary>What the player got there, and which cards are gone.</summary>
    private static IEnumerable<string> ChangesOf(PlayerMapPointHistoryEntry stats) =>
    [
        .. stats.RelicChoices.Where(choice => choice.wasPicked).Select(choice => TitleOf(choice.choice)),
        .. stats.BoughtRelics.Select(TitleOf),
        .. stats.CardsGained.Select(card => TitleOf(card)),
        .. stats.PotionChoices.Where(choice => choice.wasPicked).Select(choice => TitleOf(choice.choice)),
        .. stats.BoughtPotions.Select(TitleOf),
        .. stats.UpgradedCards.Select(card => $"{TitleOf(card)}+"),
        .. stats.CardsRemoved.Select(card => $"−{TitleOf(card)}"),
    ];

    private static string TitleOf(SerializableCard card) => CardModel.FromSerializable(card).Title;

    private static string TitleOf(ModelId id) => ModelDb.GetByIdOrNull<AbstractModel>(id) switch
    {
        CardModel card => card.Title,
        RelicModel relic => relic.Title.GetFormattedText(),
        PotionModel potion => potion.Title.GetFormattedText(),
        _ => id.Entry,
    };

    private static Label MakeLabel(string text, int size, Color color)
    {
        Label label = new() { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontOverride("font", NRun.Instance!.GlobalUi.TopBar.Gold.GetNode<Label>("%GoldLabel").GetThemeFont("font"));
        Paper.PrintTitle(label, color);
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    private static Label Shorten(Label label)
    {
        label.ClipText = true;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return label;
    }

    /// <summary>The list of the other players leads to their files, which show more than the window of vanilla.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMultiplayerPlayerState), "OnRelease")]
    private static bool BeforeOpenPlayer(NMultiplayerPlayerState __instance)
    {
        if (!FarSide.IsOnTable || NTargetManager.Instance.IsInSelection
            || NTargetManager.Instance.LastTargetingFinishedFrame == __instance.GetTree().GetFrame())
        {
            return true;
        }
        NDeckViewScreen.ShowScreen(__instance.Player);
        return false;
    }
}
