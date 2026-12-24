using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;

namespace CsUi;

/// <summary>
/// The far side of the table, where gold, potions and relics lie as small cards during a fight. They go back to the
/// vanilla bar whenever another screen covers the fight. Cards never overlap: larger collections get smaller cards and
/// more rows.
/// </summary>
[HarmonyPatch(typeof(NRelicInventory))]
internal static class FarSide
{
    private const float Top = 122f;
    private const float HalfWidth = 824f;
    private const float Pitch = 101f;
    private const float RowGap = 9f;
    private const float ManyScale = 0.84f;

    // Space between the potions and the relics, in cards.
    private const float RelicGap = 0.4f;

    private static int _belongings;
    private static int _columns;
    private static int _firstRow;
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
        void Update()
        {
            gold ??= new GoldCard(ui);
            FarSide.Update(ui, gold, (float)tree.Root.GetProcessDeltaTime());
        }
        tree.ProcessFrame += Update;
        __instance.TreeExiting += () => tree.ProcessFrame -= Update;
        // Containers lay out their children first and then tell about it.
        __instance.SortChildren += () => RelicCards.Update(__instance, 0f);
    }

    private static void Update(NGlobalUi ui, GoldCard gold, float delta)
    {
        bool isOnTable = NCombatRoom.Instance is { } room && TablePatch.HasFarSide(room)
            && ActiveScreenContext.Instance.IsCurrent(room);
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
        }
        if (isOnTable)
        {
            gold.Update(delta);
            RelicCards.Update(ui.RelicInventory, delta);
            PotionCards.Update(ui.TopBar, delta);
        }
    }

    private static void Measure(Vector2 view, int belongings, int relics)
    {
        _view = view;
        _belongings = belongings;
        Scale = 1f;
        _columns = ColumnsAt(1f);
        if (relics > _columns - belongings - 1)
        {
            Scale = ManyScale;
            _columns = ColumnsAt(ManyScale);
        }
        _firstRow = Mathf.Max(_columns - belongings - 1, 0);
        int rows = relics <= _firstRow ? 1 : 1 + Mathf.CeilToInt((relics - _firstRow) / (float)_columns);
        Bottom = RowAt(rows - 1) + HeightAt(Scale) / 2f;
    }

    private static int ColumnsAt(float scale) =>
        Mathf.FloorToInt((HalfWidth * 2f - SmallCard.Size.X * scale) / (Pitch * scale)) + 1;

    private static float HeightAt(float scale) =>
        SmallCard.Size.Y * scale * TableView.FlatnessAt(Top - _view.Y / 2f);

    private static float RowAt(int row) => Top + HeightAt(Scale) / 2f + row * (HeightAt(Scale) + RowGap);

    /// <summary>Where the gold (0) and the potions lie.</summary>
    public static Vector2 PlaceOfBelonging(int index) => PlaceAt(index, 0);

    public static Vector2 PlaceOfRelic(int index)
    {
        if (index < _firstRow)
        {
            return PlaceAt(_belongings + RelicGap + index, 0);
        }
        index -= _firstRow;
        return PlaceAt(index % _columns, 1 + index / _columns);
    }

    private static Vector2 PlaceAt(float column, int row)
    {
        float y = RowAt(row);
        float x = -HalfWidth + (SmallCard.Size.X / 2f + column * Pitch) * Scale;
        return new Vector2(_view.X / 2f + TableView.Towards(x, RowAt(0) - _view.Y / 2f, y - _view.Y / 2f), y);
    }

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
