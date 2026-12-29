using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;

namespace CsUi;

/// <summary>
/// Paintings that fill the screen, seen as if the player looked up from the table: only a low strip of its far side is
/// left at the lower edge of the screen, with everything that lies there. The player looks down again at the map, at the
/// deck and at relics that are spread out: then the painting leaves upwards, and the table is back in its place.
/// </summary>
[HarmonyPatch]
internal static class LookingUp
{
    // The row of the table at the lower edge of the screen, in stage pixels.
    private const float LastRow = -394f;

    // The painting and what belongs to it are higher than in vanilla, where a bar covers the upper part and nothing the
    // lower one.
    public const float Lift = 110f;

    private const float Speed = 9f;

    // The room behind the table only gets dark when the upper side of what the table is drawn on is off the screen.
    private const float DarkBelow = 0.16f;

    private static readonly StringName Room = "room";

    private static Control? _screen;
    private static Control? _holder;
    private static ShaderMaterial? _table;
    private static bool _isNew;
    private static bool _isUp;
    private static Vector2 _view;
    private static float _drop;

    /// <summary>Whether there is such a painting, even if another screen covers it.</summary>
    public static bool IsBehind => GodotObject.IsInstanceValid(_screen) && _screen!.IsInsideTree();

    /// <summary>Whether such a painting is on the screen, and nothing in front of it.</summary>
    public static bool IsShown =>
        IsBehind && ActiveScreenContext.Instance.GetCurrentScreen() is { } screen && (screen == _screen || screen is NEventRoom);

    /// <summary>From 0, where the player looks at the table, to 1.</summary>
    public static float Part { get; private set; }

    /// <summary>Whether what lies on the table is at the lower edge of the screen, or on its way there.</summary>
    public static bool IsStrip => Part > 0f;

    /// <summary>The screen row of the far edge of the table.</summary>
    public static float EdgeOf(CanvasItem node) => node.GetViewportRect().Size.Y / 2f + TableView.FarEdge + TableView.Drop;

    /// <summary>Lays the strip in front of everything that comes before an index on a screen with a painting.</summary>
    public static void Lay(Control screen, int index)
    {
        _holder = new Control { Name = "CsUiStrip", MouseFilter = Control.MouseFilterEnum.Ignore };
        _table = RoomTable.LayIn(_holder, 0);
        screen.AddChild(_holder);
        screen.MoveChild(_holder, index);
        _holder.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        Layers.Put(screen, Layers.Table);
        (_screen, _isNew, _view) = (screen, true, Vector2.Zero);
    }

    /// <summary>Puts the table in its place at once.</summary>
    public static void LookDown() => TableView.Drop = Part = 0f;

    /// <summary>Runs every frame of a run.</summary>
    public static void Update(NGlobalUi ui, float delta)
    {
        if (!IsBehind)
        {
            LookDown();
            return;
        }
        Vector2 view = _screen!.GetViewportRect().Size;
        float distance = view.Y / 2f - LastRow;
        bool isUp = !ui.MapScreen.IsOpen && !CardSpread.IsOpen && !FarSide.IsEnding && RelicCards.Pile is not { IsOpen: true };
        if (_isUp && !isUp)
        {
            // It is gone from under the pointer.
            NHoverTipSet.Remove(ui.TopBar.Map);
        }
        _isUp = isUp;
        float target = isUp ? distance : 0f;
        float drop = Mathf.Lerp(TableView.Drop, target, 1f - Mathf.Exp(-Speed * delta));
        // There was no table before the first room of a run.
        bool isThere = Mathf.Abs(drop - target) < 0.5f || (_isNew && !FarSide.IsOnTable);
        _isNew = false;
        TableView.Drop = drop = isThere ? target : drop;
        if (drop == _drop && view == _view)
        {
            return;
        }
        (_drop, _view) = (drop, view);
        Part = drop / distance;
        _screen.Position = new Vector2(0f, drop - distance - Lift);
        _holder!.Position = new Vector2(0f, distance + Lift);
        _table!.SetShaderParameter(Room, Mathf.Max(0f, 1f - Part / DarkBelow));
    }

    /// <summary>There is no room for tips below things on the strip.</summary>
    [HarmonyPostfix]
#if GAME_111
    [HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.CreateAndShow),
        typeof(Control), typeof(IEnumerable<IHoverTip>), typeof(HoverTipAlignment))]
#else
    [HarmonyPatch(typeof(NHoverTipSet), "CreateAndRegister")]
#endif
    private static void AfterTip(Control owner)
    {
        if (IsStrip)
        {
            // Those who ask for tips place them after this.
            Callable.From(() => PlaceTip(owner)).CallDeferred();
        }
    }

    private static void PlaceTip(Control owner)
    {
        if (!IsStrip || !GodotObject.IsInstanceValid(owner) || !owner.IsInsideTree()
            || owner.GetGlobalRect().GetCenter().Y < EdgeOf(owner))
        {
            return;
        }
        // Empty places for potions are not picked up.
        bool isHeld = owner.HasNode(SmallCard.FaceName) && owner is not NPotionHolder { Potion: null };
        TipPlace.Above(owner, isHeld ? SmallCard.AboveHeldAtEdge(owner) : null);
    }

    /// <summary>The way back from the potions to the screen is up, not down over the relics.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTopBar), "UpdateNavigation")]
    private static void AfterNavigation(NTopBar __instance)
    {
        if (FarSide.IsUp)
        {
            foreach (Control thing in __instance.GetAllNavigableElements())
            {
                thing.FocusNeighborTop = __instance.ActiveScreenProxy.GetPath();
            }
        }
    }

#if GAME_111
    /// <summary>The potions link themselves, later than the bar.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPotionContainer), "UpdateNavigation")]
    private static void AfterPotionNavigation()
    {
        if (NRun.Instance?.GlobalUi.TopBar is { } bar)
        {
            AfterNavigation(bar);
        }
    }
#endif
}
