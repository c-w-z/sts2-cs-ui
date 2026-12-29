using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace CsUi;

/// <summary>
/// The wares lie on the table from the start, and all that is seen of the merchant is the hand that points at them from
/// the other side. Buying does not need the vanilla rug to be open, which only happens for players without a mouse. The
/// ware that is pointed at is picked up. The wares of the fake merchant have places of their own:
/// <see cref="FakeMerchantTable"/>.
/// </summary>
[HarmonyPatch]
internal static class ShopTable
{
    // Rows of wares, by the middle of what lies there, in stage pixels.
    private const float CardRow = -226f;
    private const float ColorlessRow = 70f;
    private const float RelicRow = 38f;
    private const float PotionRow = 268f;
    private static readonly Vector2 RemovalPlace = new(704f, 84f);

    // Columns at the row of the cards. They spread out towards the player.
    private const float MiddleColumn = 46f;
    private const float ColumnWidth = 198f;
    private const int Columns = 5;

    private const float CardScale = 0.64f;
    private const float SmallScale = 0.94f;
    private const float PriceScale = 0.66f;
    private const float PriceGap = 5f;

    // A ware that is picked up stays below the bar, and its price above the bottom of the screen.
    private const float TopMargin = 84f;
    private const float BottomMargin = 84f;
    private const float SideMargin = 20f;
    private const float HeldPriceScale = 0.8f;
    private const float HeldPriceGap = 8f;

    // The merchant is behind the far edge. Potions can be thrown there, and a click makes him talk.
    private const float MerchantReach = 330f;
    private const float MerchantRow = -448f;
    private const float HotkeySize = 48f;

    /// <summary>In front of what is picked up, for the parts of a shop.</summary>
    public const int InFront = 2;

    // Where the hand waits, out of sight.
    private static readonly Vector2 HandRest = new(960f, -140f);

    private static readonly Vector2 HalfCard = new(150f, 211f);

    private static readonly AccessTools.FieldRef<NMerchantSlot, Tween?> HoverTween =
        AccessTools.FieldRefAccess<NMerchantSlot, Tween?>(AccessTools.Field(typeof(NMerchantSlot), "_hoverTween"));
    // The hand points at the upper right part of what is picked up, which has no text on it.
    private const float PointAside = 0.35f;
    private const float PointBelowTop = 70f;
    private const float FingerLeft = 30f;

    private static readonly AccessTools.FieldRef<NMerchantHand, Control?> HandGoal =
        AccessTools.FieldRefAccess<NMerchantHand, Control?>("_targetNode");
    private static readonly AccessTools.FieldRef<NMerchantHand, Vector2> HandOffset =
        AccessTools.FieldRefAccess<NMerchantHand, Vector2>("_targetOffset");
    private static readonly AccessTools.FieldRef<NMerchantHand, Vector2> HandStart =
        AccessTools.FieldRefAccess<NMerchantHand, Vector2>("_startPos");
    private static readonly AccessTools.FieldRef<NMerchantHand, Vector2> HandTarget =
        AccessTools.FieldRefAccess<NMerchantHand, Vector2>("_targetPos");
    private static readonly ConditionalWeakTable<NMerchantSlot, Ware> Wares = new();

    public sealed class Ware
    {
        public required NMerchantSlot Slot { get; init; }

        /// <summary>The middle of the ware on the stage, while the table is not moved.</summary>
        public required Vector2 Place { get; init; }
        public required float Scale { get; init; }

        /// <summary>The scale while it is picked up.</summary>
        public float HeldScale { get; init; } = 1f;

        /// <summary>Half of the ware at its full size.</summary>
        public required Vector2 Half { get; init; }

        /// <summary>The verb that removes cards does not lie, and cannot be picked up.</summary>
        public RemovalVerb? Verb { get; init; }
        public bool IsHeld { get; set; }
    }

    /// <summary>Whether a part of a shop belongs to a room with a table.</summary>
    public static bool IsOnTable(Node part) => RoomOf(part) != null;

    // On narrow screens the character occupies the usual place of the back button.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBackButton), "OnWindowChange")]
    private static void PlaceBack(NBackButton __instance, ref Vector2 ____showPos, ref Vector2 ____hidePos)
    {
        if (__instance.GetParent() is NMerchantInventory && IsOnTable(__instance)
            && __instance.GetViewportRect().Size is { X: < 1920f } view)
        {
            ____showPos.Y = ____hidePos.Y = view.Y - 142f;
            __instance.Position = __instance.IsEnabled ? ____showPos : ____hidePos;
        }
    }

    /// <summary>The room with a table that a part of a shop belongs to.</summary>
    public static Control? RoomOf(Node part)
    {
        for (Node? node = part; node != null; node = node.GetParent())
        {
            if (node is NStandardMerchantRoom or NFakeMerchant)
            {
                return (Control)node;
            }
        }
        return null;
    }

    public static RemovalVerb? VerbOf(NMerchantSlot slot) => Wares.TryGetValue(slot, out Ware? ware) ? ware.Verb : null;

    /// <summary>Takes the vanilla rug away. Its containers stay, because vanilla looks for the slots in them.</summary>
    public static void ClearRug(NMerchantInventory shop)
    {
        shop.GetNode<CanvasItem>("Backstop").Visible = false;
        TextureRect rug = shop.GetNode<TextureRect>("%SlotsContainer");
        rug.Texture = null;
        rug.MouseFilter = Control.MouseFilterEnum.Ignore;
    }

    /// <summary>
    /// The merchant comes in front of the table, because vanilla puts what he says and what is thrown at him next to him,
    /// and the table takes the pointer. Call it before the room is in the tree.
    /// </summary>
    public static void BringMerchant(Control room)
    {
        NMerchantButton merchant = room.GetNode<NMerchantButton>("%MerchantButton");
        // The scene still needs %MerchantButton in _Ready, but it cannot own a detached node.
        Node owner = merchant.Owner;
        merchant.Owner = null;
        merchant.Reparent(room, keepGlobalTransform: false);
        merchant.Owner = owner;
        room.MoveChild(merchant, room.GetNode("SceneContainer").GetIndex() + 1);
        // Vanilla has it next to his feet, where the wares are.
        Control hotkey = merchant.GetNode<Control>("%HotkeyIcon");
        hotkey.OffsetLeft = hotkey.OffsetTop = -HotkeySize / 2f;
        hotkey.OffsetRight = hotkey.OffsetBottom = HotkeySize / 2f;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NStandardMerchantRoom), nameof(NStandardMerchantRoom.Create))]
    private static void AfterCreate(NStandardMerchantRoom? __result)
    {
        if (__result != null)
        {
            BringMerchant(__result);
        }
    }

    /// <summary>Vanilla shows the hit at the corner of the merchant, which is far from his hand.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(FoulPotion), "ShowPotionVfx")]
    private static void AfterHit(NMerchantButton? merchantButton)
    {
        if (merchantButton != null && RoomOf(merchantButton)?.GetChild(-1) is Node2D splash)
        {
            splash.GlobalPosition = merchantButton.GetGlobalRect().GetCenter();
            splash.ZIndex = InFront;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NStandardMerchantRoom), nameof(NStandardMerchantRoom._Ready))]
    private static void AfterReady(NStandardMerchantRoom __instance)
    {
        Open(__instance, __instance.MerchantButton, __instance.Inventory, Place(__instance.Inventory));
        Welcome(__instance.Inventory);
        foreach (NMerchantCard card in __instance.Inventory.GetAllSlots().OfType<NMerchantCard>())
        {
            card.OnInventoryOpened();
        }
    }

    /// <summary>Lays the table of the run into the room of a merchant, with the wares on it.</summary>
    public static void Open(Control room, NMerchantButton merchant, NMerchantInventory shop, List<Ware> wares)
    {
        Control scene = room.GetNode<Control>("SceneContainer");
        RoomTable.Lay(room, scene.GetIndex() + 1);
        scene.GetNode<CanvasItem>("%CharacterContainer").Visible = false;
        merchant.GetNode<CanvasItem>("%MerchantVisual").Visible = false;
        merchant.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        merchant.OffsetLeft = -MerchantReach;
        merchant.OffsetRight = MerchantReach;
        merchant.OffsetTop = 0f;
        merchant.OffsetBottom = room.GetViewportRect().Size.Y / 2f + MerchantRow;
        NMerchantHand hand = shop.MerchantHand;
        HandStart(hand) = HandTarget(hand) = HandRest;
        hand.GetParent<CanvasItem>().ZIndex = InFront;

        foreach (Ware ware in wares)
        {
            Wares.AddOrUpdate(ware.Slot, ware);
        }
        SceneTree tree = room.GetTree();
        void Update()
        {
            if (room.IsVisibleInTree())
            {
                foreach (Ware ware in wares)
                {
                    Lay(ware);
                }
                Point(hand);
            }
        }
        tree.ProcessFrame += Update;
        room.TreeExiting += () => tree.ProcessFrame -= Update;
        Update();
    }

    private static void Point(NMerchantHand hand)
    {
        if (HandGoal(hand) is NMerchantSlot slot && GodotObject.IsInstanceValid(slot)
            && Wares.TryGetValue(slot, out Ware? ware) && ware.Verb == null)
        {
            Vector2 half = ware.Half * slot.Scale;
            float below = Mathf.Min(PointBelowTop, half.Y);
            HandOffset(hand) = new Vector2(half.X * PointAside - FingerLeft, below - half.Y);
        }
    }

    private static void Welcome(NMerchantInventory shop) => TaskHelper.RunSafely(shop.ShowOpenInventory());

    private static List<Ware> Place(NMerchantInventory shop)
    {
        List<Ware> wares = new();
        void Row<T>(float row, float first, float step, float scale, Vector2 half, bool isColorless = false)
            where T : NMerchantSlot
        {
            NMerchantSlot[] slots =
            [
                .. shop.GetAllSlots().OfType<T>()
                    .Where(slot => typeof(T) != typeof(NMerchantCard) || slot.GetParent().Name == "ColorlessCards" == isColorless),
            ];
            for (int i = 0; i < slots.Length; i++)
            {
                float x = first + i * step;
                wares.Add(new Ware
                {
                    Slot = slots[i],
                    Place = new Vector2(TableView.Towards(x, CardRow, row), row),
                    Scale = scale,
                    Half = half,
                });
            }
        }

        int cards = shop.GetAllSlots().OfType<NMerchantCard>().Count(slot => slot.GetParent().Name != "ColorlessCards");
        float cardStep = ColumnWidth * Mathf.Min(1f, Columns / (float)Mathf.Max(cards, 1));
        float left = MiddleColumn - ColumnWidth * (Columns - 1) / 2f;
        Vector2 halfSmall = MerchantWares.SmallSize / 2f;
        Row<NMerchantCard>(CardRow, MiddleColumn - cardStep * (cards - 1) / 2f, cardStep, CardScale, HalfCard);
        Row<NMerchantCard>(ColorlessRow, left, ColumnWidth, CardScale, HalfCard, isColorless: true);
        // Everything in a column leans the same way, so small cards lie right below the last three cards.
        Row<NMerchantRelic>(RelicRow, MiddleColumn, ColumnWidth, SmallScale, halfSmall);
        Row<NMerchantPotion>(PotionRow, MiddleColumn, ColumnWidth, SmallScale, halfSmall);
        foreach (NMerchantCardRemoval removal in shop.GetAllSlots().OfType<NMerchantCardRemoval>())
        {
            wares.Add(new Ware
            {
                Slot = removal,
                Place = RemovalPlace,
                Scale = 1f,
                Half = Vector2.One * RemovalVerb.Radius,
                Verb = new RemovalVerb(removal),
            });
        }
        return wares;
    }

    private static void Lay(Ware ware)
    {
        NMerchantSlot slot = ware.Slot;
        if (!slot.Visible)
        {
            return;
        }
        Vector2 middle = slot.GetViewportRect().Size / 2f;
        Vector2 stage = ware.Place + new Vector2(TableView.PanAt(ware.Place.Y), 0f);
        if (ware.Verb is { } verb)
        {
            slot.Scale = Vector2.One;
            MoveTo(slot, stage + middle);
            verb.Place(stage);
            return;
        }

        bool isHeld = ware.IsHeld && RoomTable.IsShown;
        slot.ZIndex = isHeld ? 1 : 0;
        Vector2 lying = TableView.Lying(ware.Scale, stage.Y);
        float shear = TableView.ShearAt(stage);
        Control hitbox = slot.Hitbox;
        hitbox.PivotOffset = ware.Half;
        hitbox.Size = ware.Half * 2f;
        Control price = MerchantWares.PriceOf(slot);
        if (isHeld)
        {
            Vector2 at = HeldPlace(ware, stage + middle, middle * 2f);
            float scale = ware.HeldScale;
            slot.Scale = Vector2.One * scale;
            MoveTo(slot, at);
            // The pointer still finds the neighbors, which the ware covers.
            hitbox.Scale = lying / scale;
            hitbox.Position = (stage + middle - at) / scale - ware.Half;
            price.Scale = Vector2.One * HeldPriceScale / scale;
            price.Position = new Vector2(0f, ware.Half.Y + HeldPriceGap / scale);
            Lean(slot, 0f, isHeld: true);
            return;
        }
        slot.Scale = lying;
        MoveTo(slot, stage + middle);
        hitbox.Scale = Vector2.One;
        hitbox.Position = -ware.Half;
        // The price stands upright at the near edge.
        float near = ware.Half.Y * lying.Y + PriceGap;
        price.Scale = Vector2.One * PriceScale / lying;
        price.Position = new Vector2(shear * near, near) / lying;
        Lean(slot, shear, isHeld: false);
    }

    private static Vector2 HeldPlace(Ware ware, Vector2 at, Vector2 view)
    {
        Vector2 half = ware.Half * ware.HeldScale;
        Vector2 least = half + new Vector2(SideMargin, TopMargin);
        Vector2 most = view - half - new Vector2(SideMargin, BottomMargin);
        return at.Clamp(least, most);
    }

    private static void MoveTo(Control slot, Vector2 at) =>
        slot.Position = slot.GetParent<CanvasItem>().GetGlobalTransform().AffineInverse() * at;

    private static void Lean(NMerchantSlot slot, float shear, bool isHeld)
    {
        if (slot is NMerchantCard)
        {
            Control holder = slot.GetNode<Control>("%CardHolder");
            if (!isHeld && holder.GetChildCount() > 0 && holder.GetChild(0) is NCard card)
            {
                CardTilt.Lean(card, shear, isSmall: true);
            }
        }
        else if (MerchantWares.WareIn(slot) is { } ware)
        {
            TableView.Lay(ware, new Rect2(Vector2.Zero, ware.Size), shear);
        }
    }

    /// <summary>Picks a ware up, or lays it down again. Vanilla would only grow it a little.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMerchantSlot), "OnFocus")]
    private static void BeforeFocus(NMerchantSlot __instance) => Hold(__instance, true);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMerchantSlot), "OnFocus")]
    private static void AfterFocus(NMerchantSlot __instance) => Hold(__instance, true);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMerchantSlot), "OnUnfocus")]
    private static void AfterUnfocus(NMerchantSlot __instance) => Hold(__instance, false);

    private static void Hold(NMerchantSlot slot, bool isHeld)
    {
        if (Wares.TryGetValue(slot, out Ware? ware))
        {
            HoverTween(slot)?.Kill();
            ware.IsHeld = isHeld;
            Lay(ware);
        }
    }

    /// <summary>Vanilla places the tips of a ware next to this.</summary>
    private static Rect2 HeldArea(Ware ware)
    {
        Vector2 half = ware.Half * ware.HeldScale;
        return new Rect2(ware.Slot.GlobalPosition - half, half * 2f);
    }

#if GAME_111
    [HarmonyPatch]
    private static class WareTips
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
        [
            AccessTools.DeclaredMethod(typeof(NMerchantCard), "CreateHoverTip"),
            AccessTools.DeclaredMethod(typeof(NMerchantRelic), "CreateHoverTip"),
            AccessTools.DeclaredMethod(typeof(NMerchantPotion), "CreateHoverTip"),
            AccessTools.DeclaredMethod(typeof(NMerchantCardRemoval), "CreateHoverTip"),
        ];

        private static void Postfix(NMerchantSlot __instance)
        {
            if (Wares.TryGetValue(__instance, out Ware? ware))
            {
                TipPlace.Of(__instance)?.SetAlignment(HeldArea(ware), HoverTip.GetHoverTipAlignment(__instance));
            }
        }
    }
#else
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMerchantSlot), "GetHoveredHitboxGlobalRect")]
    private static void AfterHitbox(NMerchantSlot __instance, ref Rect2 __result)
    {
        if (Wares.TryGetValue(__instance, out Ware? ware))
        {
            __result = HeldArea(ware);
        }
    }
#endif

    // The rug would slide in and out.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMerchantInventory), "DoOpenAnimation")]
    private static bool BeforeOpenAnimation(NMerchantInventory __instance, ref Task __result)
    {
        if (!IsOnTable(__instance))
        {
            return true;
        }
        __result = Task.CompletedTask;
        return false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMerchantInventory), "Close")]
    private static void AfterClose(NMerchantInventory __instance, Tween? ____inventoryTween)
    {
        if (IsOnTable(__instance))
        {
            ____inventoryTween?.Kill();
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NStandardMerchantRoom), nameof(NStandardMerchantRoom.OpenInventory))]
    private static bool BeforeOpen(NStandardMerchantRoom __instance) => NeedsOpening(__instance.Inventory);

    /// <summary>With a mouse there is nothing to open, so the merchant only talks.</summary>
    public static bool NeedsOpening(NMerchantInventory shop)
    {
        if (NControllerManager.Instance!.IsUsingDirectionalNavigation)
        {
            return true;
        }
        Welcome(shop);
        return false;
    }

    /// <summary>The tutorial tells the player to open the shop.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMerchantRoom), "MerchantFtueCheck")]
    private static bool BeforeTutorial(NMerchantRoom __instance, ref bool __result)
    {
        __result = false;
        return __instance is not NStandardMerchantRoom;
    }

    /// <summary>A sold card stands up before it flies into the deck.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMerchantCard), "OnSuccessfulPurchase")]
    private static void BeforeCardSold(NCard? ____cardNode)
    {
        if (____cardNode != null)
        {
            CardTilt.Forget(____cardNode);
        }
    }
}
