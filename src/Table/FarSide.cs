using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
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

    private static readonly float[] Scales = [1f, 0.84f, 0.7f, 0.58f];
    private static readonly List<Vector2> Places = new();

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
        // The window with the rewards stands on the table.
        bool isReward = ActiveScreenContext.Instance.GetCurrentScreen() is NRewardsScreen;
        bool isRoom = RoomTable.IsShown || ((CardSpread.IsShown || isReward) && RoomTable.IsBehind && !ui.MapScreen.IsOpen);
        bool isOnTable = isMapOpen
            || isRoom
            || CardSpread.IsShown
            || (NCombatRoom.Instance is { } room && TablePatch.HasFarSide(room)
                && (isReward || ActiveScreenContext.Instance.IsCurrent(room)));
        if (isOnTable)
        {
            Measure(ui.GetViewportRect().Size, 1 + ui.TopBar.PotionContainer.Holders.Count, ui.RelicInventory.RelicNodes.Count);
        }
        if (isOnTable != IsOnTable)
        {
            IsOnTable = isOnTable;
            // Screens in front of the table do not darken it.
            ui.Overlays.GetNode<CanvasItem>("OverlayBackstop").SelfModulate = isOnTable ? Colors.Transparent : Colors.White;
            gold.SetOnTable(isOnTable);
            RelicCards.SetOnTable(ui.RelicInventory, isOnTable);
            PotionCards.SetOnTable(ui.TopBar, isOnTable);
            things.SetOnTable(isOnTable);
        }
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
