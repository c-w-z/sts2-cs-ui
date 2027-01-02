using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using MegaCrit.Sts2.Core.Nodes.Screens.InspectScreens;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;

namespace CsUi;

/// <summary>
/// Where gold, potions and relics lie on the table as small cards: in rows on the left side, or along the far edge
/// during fights and events and in front of a painting. On other screens they go back to the vanilla bar. See
/// <see cref="CardRows"/> for large collections. What does not even fit then goes to a <see cref="RelicPile"/>.
/// </summary>
[HarmonyPatch]
internal static class FarSide
{
    private const float Top = TableView.FarEdge + 30f;

    // In front of a painting there is only one row, right of the character. Relics always get some of it.
    private const float LeftInStrip = 224f;
    private const float RelicsInStrip = 3f * CardRows.Pitch;

    // The list of the players is in the corner of the painting then, below the name of an Ancient.
    private const float PlayersOverStrip = 136f;

    // The sides at the far edge, in stage pixels: up to the map, or up to the roll of the map and the deck.
    // The gold has the first column for itself, next to the side of the screen.
    private const float ScreenMargin = 28f;
    private const float RightAtMap = -444f;
    private const float RightAtEdge = 486f;

    // On the map and in rooms, more relics lie on the right side, between the roll of the map and the legend. The wares of
    // a merchant are left of it.
    private const float LeftOfMore = 540f;
    private const float FirstRowOfMore = -338f;
    private const float LimitOfMore = -104f;

    // Only the first row goes along the whole edge during fights.
    private const float RightOfNearRows = 60f;

    // The last cards end above the player's character. The list of the players needs room between them. Next to the page of
    // an event there is no other place for them, so they always have a few rows there.
    private const float Limit = -10f;
    private const float HighestLimit = -160f;
    private const float HeadGap = 12f;
    private const float LimitInFight = -195f;
    private const float NearMargin = 6f;
    private const float ListPitch = 70f;
    private const float ListTop = 20f;

    private const int MostPotionsInRow = 9;
    private const int MaxPotionRows = 3;

    // Creatures that reach up to the cards keep this distance. They are measured a moment after they appear.
    private const float CreatureGap = 26f;
    private const float SettleTime = 0.3f;

    // Next to the Kaiser Crab there is only room for one row, between the bases and the hand. It goes on from the energy to
    // the map, this far from the right side of the screen.
    private const float RightAtCrab = 446f;

    // How much darker everything gets behind a few things to choose from, and how fast.
    public const float Shade = 0.66f;
    private const float ShadeSpeed = 3.5f;

    // The color of the vanilla backstop.
    private const float BackstopAlpha = 0.85f;

    // In stage pixels.
    private static readonly List<Vector2> Places = new();
    private static readonly List<Rect2> Creatures = new();

    private static float _shade;
    private static float _backstop;
    private static Crowd _crowd;
    private static NCombatRoom? _room;
    private static int _creatures;
    private static float _settling;
    private static bool _isCovered;
    private static bool _arePlayersCovered;

    /// <summary>Everything that the places depend on. The version changes when creatures were measured.</summary>
    private readonly record struct Crowd(
        Vector2 View, bool IsFight, bool IsCrab, bool IsEvent, bool IsUp, int Energies, int Belongings, int Relics, int Counters,
        int Players, float Marks, float Head, int Version);

    public static bool IsOnTable { get; private set; }

    /// <summary>Whether the run is over. Its last page covers the table.</summary>
    public static bool IsEnding => EndingPage.Current is { } page && GodotObject.IsInstanceValid(page) && page.IsInsideTree();

    /// <summary>Whether everything lies on the strip of the table in front of a painting: <see cref="LookingUp"/>.</summary>
    public static bool IsUp { get; private set; }

    /// <summary>Whether the player looks at the fight before choosing something.</summary>
    public static bool IsPeeking { get; private set; }

    /// <summary>Whether relics without a counter are in a pile on the first place of the relics.</summary>
    public static bool IsPiled { get; private set; }

    /// <summary>The screen row below the last cards.</summary>
    public static float Bottom { get; private set; }

    // Everything here lives as long as the interface. Mods take the relics out of it and put them into a frame of their own.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NGlobalUi), nameof(NGlobalUi._Ready))]
    private static void AfterReady(NGlobalUi __instance)
    {
        NGlobalUi ui = __instance;
        IsOnTable = IsUp = false;
        (_shade, _backstop) = (0f, 1f);
        (_crowd, _room, _isCovered, _arePlayersCovered, GivesWay) = (default, null, false, false, false);
        RelicFrame.Reset();
        NRelicInventory relics = ui.RelicInventory;
        SceneTree tree = ui.GetTree();
        GoldCard? gold = null;
        TableThings? things = null;
        (RelicCards.Pile, PlayerBlock.Own) = (null, null);
        Layers.RaiseTips();
        void Update()
        {
            RelicCards.Pile ??= new RelicPile(ui, ui.TopBar.Gold.GetNode<Label>("%GoldLabel").GetThemeFont("font"));
            gold ??= new GoldCard(ui);
            if (things == null)
            {
                things = new TableThings(ui);
                // The pointer finds the players before the things on the table, but after the menus of potions.
                ui.MoveChild(ui.MultiplayerPlayerContainer, ui.TimeoutOverlay.GetIndex() - 1);
            }
            FarSide.Update(ui, gold, things, (float)tree.Root.GetProcessDeltaTime());
        }
        tree.ProcessFrame += Update;
        ui.TreeExiting += () =>
        {
            tree.ProcessFrame -= Update;
            Layers.Lying = Layers.Screens;
            SmallCard.AreCovered = false;
            LookingUp.LookDown();
        };
        // Containers lay out their children first and then tell about it.
        relics.SortChildren += () => RelicCards.Update(relics, 0f);
    }

    private static void Update(NGlobalUi ui, GoldCard gold, TableThings things, float delta)
    {
        TablePan.Update(ui, delta);
        LookingUp.Update(ui, delta);
        CardSpread.Update();
        EventPage.Update();
        MapFront.Update(ui);
        object? screen = ActiveScreenContext.Instance.GetCurrentScreen();
        Layers.Lying = ui.MapScreen.Visible || RelicCards.Pile is { IsShading: true } ? Layers.Screens : Layers.Table;
        if (IsOnTable && screen is (NInspectRelicScreen or NInspectCardScreen))
        {
            // It covers everything for a moment.
            SmallCard.AreCovered = true;
            LayButtons(ui, true);
            UpdateCards(ui, gold, delta);
            return;
        }
        bool isEnding = screen is NGameOverScreen;
        bool isPile = screen is NCardPileScreen or (NCardsViewScreen and not NDeckViewScreen);
        // Mods have piles that also open above the map.
        bool isMapOpen = ui.MapScreen.IsOpen && (CardSpread.IsShown || isPile || ActiveScreenContext.Instance.IsCurrent(ui.MapScreen));
        // The window with the rewards stands on the table, and a few things to choose from are held up in front of it.
        Control? offer = screen is NCardRewardSelectionScreen or NChooseACardSelectionScreen or NChooseABundleSelectionScreen
            or NChooseARelicSelection or NCardGridSelectionScreen ? (Control)screen : null;
        bool isInFront = screen is NRewardsScreen || offer != null || isPile;
        bool isUp = LookingUp.IsBehind && !ui.MapScreen.IsOpen && !isEnding
            && (CardSpread.IsShown || isInFront || LookingUp.IsShown);
        bool isRoom = isUp || RoomTable.IsShown || ((CardSpread.IsShown || isInFront) && RoomTable.IsBehind && !ui.MapScreen.IsOpen);
        bool isOnTable = isMapOpen
            || isRoom
            || isEnding
            || CardSpread.IsShown
            || (NCombatRoom.Instance is { } room && TablePatch.TableOf(room) != null
                && (isInFront || screen == room || screen is NEventRoom));
        if (isOnTable)
        {
            // Everything stays where it was at the end of a run, although creatures come and go.
            bool isFight = isEnding ? _crowd.IsFight : !isMapOpen && !isRoom && NCombatRoom.Instance != null;
            if (isFight && !isEnding)
            {
                MeasureCreatures(NCombatRoom.Instance!, delta);
            }
            bool isEvent = isEnding ? _crowd.IsEvent : !isUp && ((isRoom && EventPage.IsBehind) || screen is NEventRoom);
            Arrange(ui, isFight, isEvent, isUp, things);
        }
        if (isOnTable != IsOnTable)
        {
            IsOnTable = isOnTable;
            gold.SetOnTable(isOnTable);
            RelicFrame.SetOnTable(ui.RelicInventory, isOnTable);
            RelicCards.SetOnTable(ui.RelicInventory, isOnTable);
            PotionCards.SetOnTable(ui.TopBar, isOnTable);
            things.SetOnTable(isOnTable);
        }
        things.SetInFront(isOnTable && _crowd.IsCrab);
        if (isUp != IsUp)
        {
            IsUp = isUp;
            ui.TopBar.UpdateNavigation();
        }
        LayOnTable(ui.TopBar, isOnTable, Layers.Lying);
        LayOnTable(ui.DebugInfo, isOnTable, Layers.Lying);
        LayButtons(ui, isOnTable);
        Darken(ui, offer, delta);
        Cover(
            ui, isEnding || isPile || (offer is NCardGridSelectionScreen && !IsPeeking), RelicCards.Pile is { IsOpen: true });
        ui.CapstoneContainer.GetNode<CanvasItem>("CapstoneBackstop").SelfModulate =
            new Color(1f, 1f, 1f, isPile && IsOnTable ? Shade / BackstopAlpha : 1f);
        SmallCard.AreCovered = _isCovered;
        if (isOnTable)
        {
            UpdateCards(ui, gold, delta);
            things.Update((isMapOpen || isRoom) && !isEnding, delta);
            // The hand does this during fights.
            if (NPlayerHand.Instance == null)
            {
                CardSlots.Update(delta);
            }
        }
    }

    private static void LayButtons(NGlobalUi ui, bool isOnTable)
    {
        LayOnTable(ui.TopBar.Pause, isOnTable, MapFront.Buttons);
        LayOnTable(ui.MultiplayerPlayerContainer, isOnTable, MapFront.Buttons);
    }

    private static void LayOnTable(CanvasItem part, bool isOnTable, int layer)
    {
        if (isOnTable)
        {
            Layers.Put(part, layer);
        }
        else
        {
            Layers.Return(part);
        }
    }

    private static void UpdateCards(NGlobalUi ui, GoldCard gold, float delta)
    {
        gold.Update(delta);
        RelicCards.Update(ui.RelicInventory, delta);
        PotionCards.Update(ui.TopBar, delta);
    }

    /// <summary>
    /// Takes the pointer away from what lies behind a screen that covers most of the table. Godot looks for the pointer in
    /// the order of the tree, where these come after the screens. The players also come after relics that are spread out.
    /// </summary>
    private static void Cover(NGlobalUi ui, bool isCovered, bool arePlayersCovered)
    {
        if (isCovered == _isCovered && arePlayersCovered == _arePlayersCovered)
        {
            return;
        }
        (_isCovered, _arePlayersCovered) = (isCovered, arePlayersCovered);
        UpdatePointer(ui);
    }

    /// <summary>Whether the pointer is on a button in front of the things on the table, so that they do not take it.</summary>
    public static bool GivesWay { get; private set; }

    /// <summary>Set by <see cref="PointerOrder"/>.</summary>
    public static void GiveWay(NGlobalUi ui, bool givesWay)
    {
        if (givesWay == GivesWay)
        {
            return;
        }
        GivesWay = givesWay;
        ui.TopBar.MouseBehaviorRecursive = BehaviorFor(givesWay);
        UpdatePointer(ui);
    }

    private static Control.MouseBehaviorRecursiveEnum BehaviorFor(bool isIgnored) =>
        isIgnored ? Control.MouseBehaviorRecursiveEnum.Disabled : Control.MouseBehaviorRecursiveEnum.Inherited;

    private static void UpdatePointer(NGlobalUi ui)
    {
        Control?[] parts =
        [
            ui.RelicInventory, ui.TopBar.LeftContainer, ui.TopBar.Deck, ui.TopBar.Map, ui.MultiplayerPlayerContainer,
            ui.GetNodeOrNull<Control>("CsUiGold"), ui.GetNodeOrNull<Control>("CsUiPile"), ui.GetNodeOrNull<Control>("CsUiPlayer"),
        ];
        foreach (Control? part in parts)
        {
            if (part != null)
            {
                part.MouseBehaviorRecursive = BehaviorFor(
                    _isCovered || GivesWay || (_arePlayersCovered && part == ui.MultiplayerPlayerContainer));
            }
        }
    }

    /// <summary>Screens in front of the table do not darken it, except for those with a few things to choose from.</summary>
    private static void Darken(NGlobalUi ui, Control? offer, float delta)
    {
        IsPeeking = offer?.GetNodeOrNull<NPeekButton>("%PeekButton") is { IsPeeking: true };
        if (IsPeeking)
        {
            CoverPiles(offer!);
        }
        float shade = !IsOnTable ? 0f
            : Mathf.MoveToward(_shade, offer != null && !IsPeeking ? Shade : 0f, delta * ShadeSpeed);
        float backstop = IsOnTable ? shade / BackstopAlpha : 1f;
        if (backstop != _backstop)
        {
            _backstop = backstop;
            ui.Overlays.GetNode<CanvasItem>("OverlayBackstop").SelfModulate = new Color(1f, 1f, 1f, backstop);
        }
        _shade = shade;
    }

    /// <summary>While the player looks at the fight, these screens show piles of their own in front of those of the fight.</summary>
    private static void CoverPiles(Control screen)
    {
        if (NCombatRoom.Instance?.Ui is { } fight
            && screen.GetNodeOrNull<NCombatPilesContainer>("%CombatPiles") is { } piles)
        {
            piles.DrawPile.GlobalPosition = fight.DrawPile.GlobalPosition;
            piles.DiscardPile.GlobalPosition = fight.DiscardPile.GlobalPosition;
            piles.ExhaustPile.GlobalPosition = fight.ExhaustPile.GlobalPosition;
        }
    }

    private static void Arrange(NGlobalUi ui, bool isFight, bool isEvent, bool isUp, TableThings things)
    {
        Crowd crowd = new(
            ui.GetViewportRect().Size,
            isFight,
            isFight && NCombatRoom.Instance is { } room && TablePatch.CrabIn(room) != null,
            isEvent,
            isUp,
            isFight ? EnergyCards.Count : 0,
            1 + ui.TopBar.PotionContainer.Holders.Count,
            ui.RelicInventory.RelicNodes.Count,
            RelicCards.CountersIn(ui.RelicInventory),
            ui.MultiplayerPlayerContainer.GetChildCount(),
            things.ModifiersWidth,
            things.Head,
            isFight ? _crowd.Version : 0);
        if (crowd == _crowd)
        {
            return;
        }
        _crowd = crowd;
        Places.Clear();
        if (crowd.IsCrab)
        {
            LayInFrontOfCrab(crowd);
        }
        else
        {
            LayInRows(crowd);
        }
        // The list of the players begins at the top when no cards lie on the left side.
        float bottom = crowd.View.Y / 2f + Top;
        foreach (Vector2 place in crowd.IsCrab ? [] : Places)
        {
            if (place.X > RightAtEdge)
            {
                continue;
            }
            bottom = Mathf.Max(bottom, crowd.View.Y / 2f + place.Y + CardRows.HeightAt(place.Y) / 2f);
        }
        bottom = crowd.IsUp ? PlayersOverStrip : bottom;
        if (bottom != Bottom)
        {
            Bottom = bottom;
            ui.RelicInventory.EmitSignal(NRelicInventory.SignalName.RelicsChanged);
        }
    }

    private static void LayInRows(Crowd crowd)
    {
        float row = Top;
        row = LayBelongings(row + CardRows.HeightAt(row) / 2f);
        // Relics go on in the row of the gold and the potions, except in rooms and on the map.
        bool isCrowded = crowd.IsFight || crowd.IsEvent || crowd.IsUp;
        CardRows.Region? more = isCrowded ? null : new(
            FirstRowOfMore, LimitOfMore, at => PlaceAt(LeftOfMore, at),
            at => crowd.View.X / 2f - ScreenMargin - CardRows.HalfWidthAt(at));
        CardRows.Region region = isCrowded
            ? new(
                row, crowd.IsUp ? row + CardRows.HeightAt(row) : crowd.IsFight ? LimitInFight : LimitFor(crowd), LeftAt, RightAt,
                Places[^1].X + CardRows.PitchAt(row, CardRows.Pitch))
            : new(CardRows.Next(row), LimitFor(crowd), LeftAt, RightAt);
        IsPiled = !CardRows.Lay(Places, crowd.Relics, region, more);
        if (IsPiled)
        {
            CardRows.Lay(Places, 1 + crowd.Counters, region, more, minPitch: 4f);
        }
    }

    private static void LayInFrontOfCrab(Crowd crowd)
    {
        Vector2 first = EnergyCards.PlaceAt(crowd.Energies, crowd.View);
        float row = first.Y;
        CardRows.Region region = new(
            row, row + CardRows.HeightAt(row) / 2f, _ => first.X,
            at => crowd.View.X / 2f - RightAtCrab - crowd.Marks - CardRows.HalfWidthAt(at));
        CardRows.Lay(Places, crowd.Belongings, region);
        region = region with { FirstLeft = Places[^1].X + CardRows.PitchAt(row, CardRows.Pitch) };
        IsPiled = !CardRows.Lay(Places, crowd.Relics, region);
        if (IsPiled)
        {
            CardRows.Lay(Places, 1 + crowd.Counters, region, minPitch: 4f);
        }
    }

    private static float LimitFor(Crowd crowd) => Mathf.Max(
        crowd.IsEvent ? HighestLimit : TableView.FarEdge,
        Mathf.Min(Limit, crowd.Head - HeadGap - (crowd.Players > 0 ? ListTop + ListPitch * crowd.Players : 0f)));

    /// <summary>
    /// Lays the gold and the potions. Potions only cover each other when they do not fit into all of their rows. Returns
    /// the last row.
    /// </summary>
    private static float LayBelongings(float row)
    {
        Places.Add(new Vector2(GoldAt(row), row));

        float width = RightAt(row) - LeftAt(row) - (_crowd.IsUp ? RelicsInStrip : 0f);
        float pitch = CardRows.PitchAt(row, CardRows.Pitch);
        int potions = _crowd.Belongings - 1;
        int most = (int)(width / pitch) + 1;
        // Near rows are short next to the page of an event.
        most = _crowd.IsEvent ? most : Mathf.Min(most, MostPotionsInRow);
        int rows = Mathf.Clamp(Mathf.CeilToInt((float)potions / most), 1, MostPotionRows(row));
        most = Mathf.Max(most, Mathf.CeilToInt((float)potions / rows));
        float part = Mathf.Min(1f, width / (Mathf.Max(most - 1, 1) * pitch));
        for (int i = 0; i < potions; i++)
        {
            if (i > 0 && i % most == 0)
            {
                row = CardRows.Next(row);
            }
            Places.Add(new Vector2(LeftAt(row) + i % most * CardRows.PitchAt(row, CardRows.Pitch * part), row));
        }
        return row;
    }

    /// <summary>How many rows of potions there is room for, above the list of the players in rooms and on the map.</summary>
    private static int MostPotionRows(float row)
    {
        if (_crowd.IsUp)
        {
            return 1;
        }
        if (_crowd.IsFight || _crowd.IsEvent)
        {
            return MaxPotionRows;
        }
        float limit = LimitFor(_crowd);
        int rows = 1;
        for (float next = CardRows.Next(row); rows < MaxPotionRows && next + CardRows.HeightAt(next) / 2f <= limit; next = CardRows.Next(next))
        {
            rows++;
        }
        return rows;
    }

    private static float Towards(float x, float row) => TableView.Towards(x, Top, row);

    /// <summary>The middle of a card in the column that has its left side here at the far edge.</summary>
    private static float PlaceAt(float left, float row) => Towards(left + SmallCard.Size.X / 2f, row);

    private static float GoldAt(float row) => PlaceAt((_crowd.IsUp ? LeftInStrip : ScreenMargin) - _crowd.View.X / 2f, row);

    private static bool IsFirst(float row) => row - CardRows.HeightAt(row) < Top;

    private static float LeftAt(float row)
    {
        float gold = GoldAt(row);
        // There are only a few columns next to the page of an event, so relics also lie below the gold while the screen
        // is wide enough: the columns run away from the player.
        bool isBelowGold = _crowd.IsEvent && !IsFirst(row)
            && gold - CardRows.HalfWidthAt(row) > NearMargin - _crowd.View.X / 2f;
        return isBelowGold ? gold : gold + CardRows.PitchAt(row, CardRows.Pitch);
    }

    private static float RightAt(float row)
    {
        if (!_crowd.IsFight && !_crowd.IsEvent && !_crowd.IsUp)
        {
            return PlaceAt(RightAtMap - SmallCard.Size.X, row);
        }
        float height = CardRows.HeightAt(row);
        float right = IsFirst(row) ? RightAtEdge - _crowd.Marks - (_crowd.IsUp ? 0f : TableThings.CornerInset(_crowd.View.X))
            : !_crowd.IsEvent ? RightOfNearRows
            : (_crowd.IsFight ? EventPage.LeftOverFight : EventPage.Left) - CardRows.Gap;
        if (!_crowd.IsFight)
        {
            return right - CardRows.HalfWidthAt(row);
        }
        foreach (Rect2 creature in Creatures)
        {
            if (creature.Position.Y - CreatureGap < row + height / 2f)
            {
                right = Mathf.Min(right, creature.Position.X - CreatureGap);
            }
        }
        return right - CardRows.HalfWidthAt(row);
    }

    /// <summary>Looks where creatures stand whenever some come or go. They also move while they fight.</summary>
    private static void MeasureCreatures(NCombatRoom room, float delta)
    {
        int count = 0;
        foreach (NCreature creature in room.CreatureNodes)
        {
            count += creature.Entity.IsAlive ? 1 : 0;
        }
        if (room != _room || count != _creatures)
        {
            if (room != _room)
            {
                Creatures.Clear();
            }
            (_room, _creatures, _settling) = (room, count, SettleTime);
        }
        if (_settling <= 0f || TableView.Pan != 0f || (_settling -= delta) > 0f)
        {
            return;
        }
        Creatures.Clear();
        foreach (NCreature creature in room.CreatureNodes)
        {
            if (creature.Entity.IsAlive)
            {
                Rect2 body = CardSlots.BodyOf(creature);
                Creatures.Add(new Rect2(TableView.ToStage(creature, body.Position), body.Size));
            }
        }
        _crowd = _crowd with { Version = _crowd.Version + 1, Relics = -1 };
    }

    private static Vector2 PlaceOf(int index) => Places[Mathf.Min(index, Places.Count - 1)] + _crowd.View / 2f;

    /// <summary>Whether a position on the screen is clearly beyond the cards, where potions are used.</summary>
    public static bool IsPastCards(CanvasItem node, Vector2 position, float margin) => LookingUp.IsStrip
        ? position.Y < LookingUp.EdgeOf(node) - margin
        : position.Y > Bottom + margin;

    /// <summary>Where the gold (0) and the potions lie.</summary>
    public static Vector2 PlaceOfBelonging(int index) => PlaceOf(index);

    /// <summary>
    /// Where relics lie, or the pile (0) and those with counters. A new relic waits on the last place until the next frame.
    /// </summary>
    public static Vector2 PlaceOfRelic(int index) => PlaceOf(_crowd.Belongings + index);

    /// <summary>The list of other players starts here, and so do some parts of the map.</summary>
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(NRelicInventory), nameof(NRelicInventory.GetBottomOfInventory))]
    private static void AfterGetBottom(ref Vector2 __result)
    {
        if (IsOnTable)
        {
            __result.Y = Bottom;
        }
    }
}
