using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace CsUi;

/// <summary>
/// The event with the fake merchant, on the same table as the usual shop: <see cref="ShopTable"/>. He only has relics,
/// which lie in the middle of the table. A foul potion that hits him starts a fight.
/// </summary>
[HarmonyPatch]
internal static class FakeMerchantTable
{
    private const int Columns = 3;

    // In stage pixels. The width is the one at the first row.
    private const float FirstRow = -170f;
    private const float RowHeight = 300f;
    private const float ColumnWidth = 250f;
    private const float Scale = 1.2f;
    private const float HeldScale = 1.35f;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NFakeMerchant), nameof(NFakeMerchant.Initialize))]
    private static void AfterInitialize(NFakeMerchant __instance) => ShopTable.BringMerchant(__instance);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NFakeMerchant), nameof(NFakeMerchant._Ready))]
    private static void AfterReady(NFakeMerchant __instance, FakeMerchant ____event)
    {
        NMerchantInventory shop = __instance.Inventory;
        Filters.TintRoom(__instance.GetNode<CanvasItem>("SceneContainer"), CanvasItem.PropertyName.Modulate);
        // Nobody is left to sell anything after the fight.
        shop.Visible = !____event.StartedFight;
        ShopTable.Open(__instance, __instance.MerchantButton, shop, ____event.StartedFight ? new() : Place(shop));
        LinkFocus(shop);
    }

    private static List<ShopTable.Ware> Place(NMerchantInventory shop) => shop.GetAllSlots()
        .Select((slot, i) =>
        {
            float row = FirstRow + i / Columns * RowHeight;
            float x = (i % Columns - (Columns - 1) / 2f) * ColumnWidth;
            return new ShopTable.Ware
            {
                Slot = slot,
                Place = new Vector2(TableView.Towards(x, FirstRow, row), row),
                Scale = Scale,
                HeldScale = HeldScale,
                Half = MerchantWares.SmallSize / 2f,
            };
        })
        .ToList();

    /// <summary>Vanilla leads controllers through rows of two, three and one.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NFakeMerchantInventory), "UpdateNavigation")]
    private static void LinkFocus(NMerchantInventory __instance)
    {
        List<List<Control>> rows = __instance.GetAllSlots()
            .Chunk(Columns)
            .Select(row => row.Where(slot => slot.Entry.IsStocked).ToList<Control>())
            .Where(row => row.Count > 0)
            .ToList();
        FocusRows.Link(rows, below: null);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NFakeMerchant), "OpenInventory")]
    private static bool BeforeOpen(NFakeMerchant __instance) => ShopTable.NeedsOpening(__instance.Inventory);

    /// <summary>He does not sell anything between the hit and the fight.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NFakeMerchant), nameof(NFakeMerchant.FoulPotionThrown))]
    private static void BeforeFight(NFakeMerchant __instance) =>
        __instance.Inventory.MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Disabled;
}
