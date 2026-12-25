using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;

namespace CsUi;

/// <summary>
/// The left side of the table, where gold, potions and relics lie as small cards. They keep their places while fights
/// and the map come and go. On other screens they go back to the vanilla bar. Cards never overlap: larger collections
/// get smaller cards.
/// </summary>
[HarmonyPatch(typeof(NRelicInventory))]
internal static class FarSide
{
    private const float Top = 122f;
    private const float HalfWidth = 824f;
    private const float Pitch = 101f;
    private const float RowGap = 9f;

    // The far rows end at the map, and the near ones at the player's base. Stage pixels from the middle.
    private const float FarRowsEnd = -452f;
    private const float NearRowsEnd = -588f;
    private const float NearRowsStart = -285f;
    private const float LastRow = 205f;

    // How much darker everything gets behind a few things to choose from, and how fast.
    private const float Shade = 0.66f;
    private const float ShadeSpeed = 3.5f;

    // The color of the vanilla backstop.
    private const float BackstopAlpha = 0.85f;

    // What vanilla draws in front of the backstop.
    private static readonly NodePath[] InFront =
        ["TopBar", "RelicInventory", "CsUiGold", "CsUiPlayer", "MultiplayerPlayerContainer"];

    private static readonly float[] Scales = [1f, 0.84f, 0.7f, 0.58f];
    private static readonly List<Vector2> Places = new();

    private static float _shade;
    private static float _backstop;
    private static int _belongings;
    private static Vector2 _view;

    public static bool IsOnTable { get; private set; }

    /// <summary>The size of the cards.</summary>
    public static float Scale { get; private set; } = 1f;

    /// <summary>The screen row below the last cards.</summary>
    public static float Bottom { get; private set; }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NRelicInventory._Ready))]
    private static void AfterReady(NRelicInventory __instance)
    {
        IsOnTable = false;
        (_shade, _backstop) = (0f, 1f);
        NGlobalUi ui = __instance.GetParent<NGlobalUi>();
        SceneTree tree = __instance.GetTree();
        GoldCard? gold = null;
        TableThings? things = null;
        void Update()
        {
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
        bool isMapOpen = ui.MapScreen.IsOpen && (CardSpread.IsShown || ActiveScreenContext.Instance.IsCurrent(ui.MapScreen));
        // The window with the rewards stands on the table, and a few things to choose from are held up in front of it.
        object? screen = ActiveScreenContext.Instance.GetCurrentScreen();
        Control? offer = screen is NCardRewardSelectionScreen or NChooseACardSelectionScreen or NChooseABundleSelectionScreen
            or NChooseARelicSelection ? (Control)screen : null;
        bool isInFront = screen is NRewardsScreen || offer != null;
        bool isRoom = RoomTable.IsShown || ((CardSpread.IsShown || isInFront) && RoomTable.IsBehind && !ui.MapScreen.IsOpen);
        bool isOnTable = isMapOpen
            || isRoom
            || CardSpread.IsShown
            || (NCombatRoom.Instance is { } room && TablePatch.HasFarSide(room)
                && (isInFront || ActiveScreenContext.Instance.IsCurrent(room)));
        if (isOnTable)
        {
            Measure(ui.GetViewportRect().Size, 1 + ui.TopBar.PotionContainer.Holders.Count, ui.RelicInventory.RelicNodes.Count);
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
            things.Update(isMapOpen || isRoom);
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
        bool isPeeking = offer?.GetNodeOrNull<NPeekButton>("%PeekButton") is { IsPeeking: true };
        if (isPeeking)
        {
            CardSpread.CoverPiles(offer!);
        }
        float shade = !IsOnTable ? 0f
            : Mathf.MoveToward(_shade, offer != null && !isPeeking ? Shade : 0f, delta * ShadeSpeed);
        float backstop = IsOnTable ? shade / BackstopAlpha : 1f;
        if (backstop != _backstop)
        {
            _backstop = backstop;
            ui.Overlays.GetNode<CanvasItem>("OverlayBackstop").SelfModulate = new Color(1f, 1f, 1f, backstop);
        }
        if (shade != _shade)
        {
            _shade = shade;
            foreach (NodePath path in InFront)
            {
                // Vanilla fades the list of the other players.
                CanvasItem part = ui.GetNode<CanvasItem>(path);
                part.Modulate = new Color(1f - shade, 1f - shade, 1f - shade, part.Modulate.A);
            }
        }
    }

    private static void Measure(Vector2 view, int belongings, int relics)
    {
        if (view == _view && belongings == _belongings && belongings + relics == Places.Count)
        {
            return;
        }
        _view = view;
        _belongings = belongings;
        foreach (float scale in Scales)
        {
            Scale = scale;
            if (Fill(belongings + relics))
            {
                break;
            }
        }
        Bottom = Places[^1].Y + HeightAt(Scale) / 2f;
    }

    /// <summary>Returns whether there is room for all cards. The rest continues in the last row.</summary>
    private static bool Fill(int count)
    {
        Places.Clear();
        float pitch = Pitch * Scale;
        for (int row = 0; ; row++)
        {
            float y = Top + HeightAt(Scale) / 2f + row * (HeightAt(Scale) + RowGap) - _view.Y / 2f;
            bool isLast = y + HeightAt(Scale) + RowGap > LastRow;
            float end = y < NearRowsStart ? FarRowsEnd : NearRowsEnd;
            for (float x = TableView.Towards(-HalfWidth, Top - _view.Y / 2f, y) + SmallCard.Size.X * Scale / 2f;
                 isLast || x + SmallCard.Size.X * Scale / 2f <= end;
                 x += pitch)
            {
                if (Places.Count == count)
                {
                    return true;
                }
                if (isLast && x + SmallCard.Size.X * Scale / 2f > end && Scale > Scales[^1])
                {
                    return false;
                }
                Places.Add(new Vector2(_view.X / 2f + x, _view.Y / 2f + y));
            }
        }
    }

    private static float HeightAt(float scale) =>
        SmallCard.Size.Y * scale * TableView.FlatnessAt(Top - _view.Y / 2f);

    /// <summary>The screen row below the last card between two columns of the screen, or 0.</summary>
    public static float BottomBetween(float left, float right)
    {
        float halfWidth = SmallCard.Size.X * Scale / 2f;
        float bottom = 0f;
        foreach (Vector2 place in Places)
        {
            if (place.X + halfWidth > left && place.X - halfWidth < right)
            {
                bottom = Mathf.Max(bottom, place.Y + HeightAt(Scale) / 2f);
            }
        }
        return bottom;
    }

    /// <summary>Where the gold (0) and the potions lie.</summary>
    public static Vector2 PlaceOfBelonging(int index) => Places[Mathf.Min(index, Places.Count - 1)];

    /// <summary>A new relic waits on the last place until the next frame.</summary>
    public static Vector2 PlaceOfRelic(int index) => Places[Mathf.Min(_belongings + index, Places.Count - 1)];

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
