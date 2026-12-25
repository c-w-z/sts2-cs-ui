using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Nodes.Vfx;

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

    private const float HotkeySize = 48f;

    private static NSpeechBubbleVfx? _words;

    /// <summary>
    /// The merchant comes in front of the table, because vanilla puts what he says and what is thrown at him next to him.
    /// Runs before the event is in the tree.
    /// </summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NFakeMerchant), nameof(NFakeMerchant.Initialize))]
    private static void AfterInitialize(NFakeMerchant __instance)
    {
        NMerchantButton merchant = __instance.GetNode<NMerchantButton>("%MerchantButton");
        merchant.Reparent(__instance, keepGlobalTransform: false);
        __instance.MoveChild(merchant, __instance.GetNode("SceneContainer").GetIndex() + 1);
        // Vanilla has it next to his feet, where the wares are.
        Control hotkey = merchant.GetNode<Control>("%HotkeyIcon");
        hotkey.OffsetLeft = hotkey.OffsetTop = -HotkeySize / 2f;
        hotkey.OffsetRight = hotkey.OffsetBottom = HotkeySize / 2f;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NFakeMerchant), nameof(NFakeMerchant._Ready))]
    private static void AfterReady(NFakeMerchant __instance, FakeMerchant ____event)
    {
        NMerchantInventory shop = __instance.Inventory;
        __instance.GetNode<CanvasItem>("SceneContainer").Modulate = MerchantBoard.RoomTint;
        // Nobody is left to sell anything after the fight.
        shop.Visible = !____event.StartedFight;
        ShopTable.Open(__instance, __instance.MerchantButton, shop, ____event.StartedFight ? new() : Place(shop));
        LinkFocus(shop);
        // The hand comes before it in the tree, and does not cover it.
        shop.GetNode<CanvasItem>("%Dialogue").ZIndex = ShopTable.InFront;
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

    /// <summary>Vanilla shows the hit at the corner of the merchant, which is far from his hand.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(FoulPotion), "ShowPotionVfx")]
    private static void AfterHit(NMerchantButton? merchantButton)
    {
        if (merchantButton?.GetParent() is NFakeMerchant room && room.GetChild(-1) is Node2D splash)
        {
            splash.GlobalPosition = merchantButton.GetGlobalRect().GetCenter();
            splash.ZIndex = ShopTable.InFront;
        }
    }

    /// <summary>What he says without being asked is written on the same slip as the rest.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMerchantButton), nameof(NMerchantButton.PlayDialogue))]
    private static void AfterSpeech(NMerchantButton __instance, NSpeechBubbleVfx? __result)
    {
        if (__result == null || __instance.GetParent() is not NFakeMerchant room)
        {
            return;
        }
        RichTextLabel text = __result.GetNode<RichTextLabel>("%Text");
        MerchantWords.PrintSlip(__result.GetNode<Sprite2D>("%Bubble"), text, text);
        __result.GetNode<Control>("%Container").Position = Vector2.Zero;
        __result.GlobalPosition = new Vector2(room.GetViewportRect().Size.X / 2f, 0f) + MerchantWords.AcrossTable;
        __result.ZIndex = ShopTable.InFront;
        room.Inventory.GetNode<CanvasItem>("%Dialogue").Visible = false;
        _words = __result;
    }

    /// <summary>Only the latest slip is on the screen.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMerchantDialogue), "ShowRandom")]
    private static void AfterShow(NMerchantDialogue __instance)
    {
        __instance.Visible = true;
        if (GodotObject.IsInstanceValid(_words))
        {
            _words!.Visible = false;
        }
    }
}
