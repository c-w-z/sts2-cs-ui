using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.InspectScreens;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;

namespace CsUi;

/// <summary>
/// Where gold, potions and relics lie on the table as small cards: in rows on the left side, or along the far edge
/// during fights. On other screens they go back to the vanilla bar. See <see cref="CardRows"/> for large collections.
/// What does not even fit then goes to a <see cref="RelicPile"/>.
/// </summary>
[HarmonyPatch(typeof(NRelicInventory))]
internal static class FarSide
{
    private const float Top = 122f;

    // The sides at the far edge, in stage pixels: up to the map, or up to the roll of the map and the deck during fights.
    private const float Left = -838f;
    private const float RightAtMap = -450f;
    private const float RightInFight = 512f;

    // Only the first row goes along the whole edge during fights.
    private const float RightOfNearRows = 60f;

    // The last cards end above the player's character. The list of the players needs room below them.
    private const float Limit = -10f;
    private const float HighestLimit = -160f;
    private const float HeadGap = 12f;
    private const float LimitInFight = -195f;
    private const float ListEnd = 190f;
    private const float ListPitch = 70f;

    private const float MaxPotionsWidth = 9f * CardRows.Pitch;
    private const int MaxPotionRows = 3;
    private const float PotionPitch = 46f;
    private const float GroupGap = 20f;

    // Creatures that reach up to the cards keep this distance. They are measured a moment after they appear.
    private const float CreatureGap = 26f;
    private const float SettleTime = 0.3f;

    // How much darker everything gets behind a few things to choose from, and how fast.
    private const float Shade = 0.66f;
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

    /// <summary>Everything that the places depend on. The version changes when creatures were measured.</summary>
    private readonly record struct Crowd(
        Vector2 View, bool IsFight, int Belongings, int Relics, int Counters, int Players, float Head, int Version);

    public static bool IsOnTable { get; private set; }

    /// <summary>Whether the player looks at the fight before choosing something.</summary>
    public static bool IsPeeking { get; private set; }

    /// <summary>Whether relics without a counter are in a pile on the first place of the relics.</summary>
    public static bool IsPiled { get; private set; }

    /// <summary>The screen row below the last cards.</summary>
    public static float Bottom { get; private set; }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NRelicInventory._Ready))]
    private static void AfterReady(NRelicInventory __instance)
    {
        IsOnTable = false;
        (_shade, _backstop) = (0f, 1f);
        (_crowd, _room) = (default, null);
        NGlobalUi ui = __instance.GetParent<NGlobalUi>();
        SceneTree tree = __instance.GetTree();
        GoldCard? gold = null;
        TableThings? things = null;
        RelicCards.Pile = null;
        void Update()
        {
            RelicCards.Pile ??= new RelicPile(ui, ui.TopBar.Gold.GetNode<Label>("%GoldLabel").GetThemeFont("font"));
            gold ??= new GoldCard(ui);
            things ??= new TableThings(ui);
            FarSide.Update(ui, gold, things, (float)tree.Root.GetProcessDeltaTime());
        }
        tree.ProcessFrame += Update;
        __instance.TreeExiting += () => tree.ProcessFrame -= Update;
        // Containers lay out their children first and then tell about it.
        __instance.SortChildren += () => RelicCards.Update(__instance, 0f);
    }

    private static void Update(NGlobalUi ui, GoldCard gold, TableThings things, float delta)
    {
        TablePan.Update(ui, delta);
        CardSpread.Update();
        object? screen = ActiveScreenContext.Instance.GetCurrentScreen();
        if (IsOnTable && screen is (NInspectRelicScreen or NInspectCardScreen))
        {
            // It covers everything for a moment.
            ui.Overlays.ZIndex = 0;
            return;
        }
        bool isMapOpen = ui.MapScreen.IsOpen && (CardSpread.IsShown || ActiveScreenContext.Instance.IsCurrent(ui.MapScreen));
        // The window with the rewards stands on the table, and a few things to choose from are held up in front of it.
        Control? offer = screen is NCardRewardSelectionScreen or NChooseACardSelectionScreen or NChooseABundleSelectionScreen
            or NChooseARelicSelection || (screen is NCardGridSelectionScreen && !CardSpread.IsOpen) ? (Control)screen : null;
        bool isInFront = screen is NRewardsScreen || offer != null;
        bool isRoom = RoomTable.IsShown || ((CardSpread.IsShown || isInFront) && RoomTable.IsBehind && !ui.MapScreen.IsOpen);
        bool isOnTable = isMapOpen
            || isRoom
            || CardSpread.IsShown
            || (NCombatRoom.Instance is { } room && TablePatch.HasFarSide(room)
                && (isInFront || ActiveScreenContext.Instance.IsCurrent(room)));
        if (isOnTable)
        {
            Arrange(ui, !isMapOpen && !isRoom && NCombatRoom.Instance != null, things.Head, delta);
        }
        if (isOnTable != IsOnTable)
        {
            IsOnTable = isOnTable;
            gold.SetOnTable(isOnTable);
            RelicCards.SetOnTable(ui.RelicInventory, isOnTable);
            PotionCards.SetOnTable(ui.TopBar, isOnTable);
            things.SetOnTable(isOnTable);
        }
        Darken(ui, offer, delta);
        if (isOnTable)
        {
            gold.Update(delta);
            RelicCards.Update(ui.RelicInventory, delta);
            PotionCards.Update(ui.TopBar, delta);
            things.Update(isMapOpen || isRoom, delta);
            // The hand does this during fights.
            if (NPlayerHand.Instance == null)
            {
                CardSlots.Update(delta);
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
        // Vanilla draws the bar and the relics in front of its backstop. Here they are on the table, so they get dark
        // with it. Everything that opens after the overlays has to stay in front of them.
        bool isLeaving = shade > 0f && ActiveScreenContext.Instance.GetCurrentScreen() is (NCombatRoom or IOverlayScreen);
        ui.Overlays.ZIndex = IsOnTable && (offer != null || isLeaving) ? 1 : 0;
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

    private static void Arrange(NGlobalUi ui, bool isFight, float head, float delta)
    {
        if (isFight)
        {
            MeasureCreatures(NCombatRoom.Instance!, delta);
        }
        Crowd crowd = new(
            ui.GetViewportRect().Size,
            isFight,
            1 + ui.TopBar.PotionContainer.Holders.Count,
            ui.RelicInventory.RelicNodes.Count,
            RelicCards.CountersIn(ui.RelicInventory),
            ui.MultiplayerPlayerContainer.GetChildCount(),
            head,
            isFight ? _crowd.Version : 0);
        if (crowd == _crowd)
        {
            return;
        }
        _crowd = crowd;
        Places.Clear();
        float row = Top - crowd.View.Y / 2f;
        row = LayBelongings(row + CardRows.HeightAt(row) / 2f);
        // Relics go on in the row of the gold and the potions during fights.
        CardRows.Region region = isFight
            ? new(row, LimitInFight, LeftAt, RightAt, Places[^1].X + SmallCard.Size.X / 2f + GroupGap)
            : new(CardRows.Next(row), LimitFor(crowd), LeftAt, RightAt);
        IsPiled = !CardRows.Lay(Places, crowd.Relics, region);
        if (IsPiled)
        {
            CardRows.Lay(Places, 1 + crowd.Counters, region, minPitch: 4f);
        }
        float bottom = 0f;
        foreach (Vector2 place in Places)
        {
            bottom = Mathf.Max(bottom, crowd.View.Y / 2f + place.Y + CardRows.HeightAt(place.Y) / 2f);
        }
        if (bottom != Bottom)
        {
            Bottom = bottom;
            ui.RelicInventory.EmitSignal(NRelicInventory.SignalName.RelicsChanged);
        }
    }

    private static float LimitFor(Crowd crowd) => Mathf.Max(
        HighestLimit, Mathf.Min(Limit, Mathf.Min(crowd.Head - HeadGap, ListEnd - ListPitch * crowd.Players)));

    /// <summary>Lays gold and potions in as few rows as possible. Returns the last one.</summary>
    private static float LayBelongings(float row)
    {
        float width = RightAt(row) - LeftAt(row);
        width = (_crowd.IsFight ? Mathf.Min(width, MaxPotionsWidth) : width) - SmallCard.Size.X;
        Places.Add(new Vector2(LeftAt(row) + SmallCard.Size.X / 2f, row));

        // Nothing covers the gold, so there are fewer potions next to it than in the other rows.
        int potions = _crowd.Belongings - 1;
        int first = (int)((width - CardRows.Pitch) / PotionPitch) + 1;
        int most = (int)(width / PotionPitch) + 1;
        int more = potions <= first ? 0 : Mathf.Min(Mathf.CeilToInt((float)(potions - first) / most), MaxPotionRows - 1);
        first = more == 0 ? potions : first;
        LayPotions(row, first, CardRows.Pitch, width);
        for (int left = potions - first; more > 0; more--)
        {
            row = CardRows.Next(row);
            int count = Mathf.CeilToInt((float)left / more);
            LayPotions(row, count, 0f, width);
            left -= count;
        }
        return row;
    }

    private static void LayPotions(float row, int count, float from, float to)
    {
        float pitch = Mathf.Min(CardRows.Pitch, (to - from) / Mathf.Max(count - 1, 1));
        for (int i = 0; i < count; i++)
        {
            Places.Add(new Vector2(LeftAt(row) + SmallCard.Size.X / 2f + from + i * pitch, row));
        }
    }

    private static float Towards(float x, float row) => TableView.Towards(x, Top - _crowd.View.Y / 2f, row);

    private static float LeftAt(float row) => Towards(Left, row);

    private static float RightAt(float row)
    {
        if (!_crowd.IsFight)
        {
            return Towards(RightAtMap, row);
        }
        float height = CardRows.HeightAt(row);
        float right = row - height < Top - _crowd.View.Y / 2f ? RightInFight : RightOfNearRows;
        foreach (Rect2 creature in Creatures)
        {
            if (creature.Position.Y - CreatureGap < row + height / 2f)
            {
                right = Mathf.Min(right, creature.Position.X - CreatureGap);
            }
        }
        return right;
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

    /// <summary>Where the gold (0) and the potions lie.</summary>
    public static Vector2 PlaceOfBelonging(int index) => PlaceOf(index);

    /// <summary>
    /// Where relics lie, or the pile (0) and those with counters. A new relic waits on the last place until the next frame.
    /// </summary>
    public static Vector2 PlaceOfRelic(int index) => PlaceOf(_crowd.Belongings + index);

    /// <summary>The list of other players starts here, and so do some parts of the map.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(NRelicInventory.GetBottomOfInventory))]
    private static void AfterGetBottom(ref Vector2 __result)
    {
        if (IsOnTable)
        {
            __result.Y = Bottom;
        }
    }
}
