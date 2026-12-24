using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.TopBar;

namespace CsUi;

/// <summary>
/// The table is wider than the screen. The player drags it sideways by any free part of it, and it moves on its own
/// when cards are spread out on its right half. Everything on it moves by the distance that fits its row.
/// </summary>
[HarmonyPatch]
internal static class TablePan
{
    /// <summary>The middle of the right half, in units of the table from the middle of the left half.</summary>
    public const float Station = 2150f;

    // The rows that the creatures and the hand move with, in stage pixels.
    private const float CreatureRow = 112f;
    private const float HandRow = 442f;
    private const float ToolRow = 474f;

    // A press becomes a drag after this many pixels, so that scrolling the map does not shake the table.
    private const float DragStart = 24f;

    // The deck comes out when the free half is dragged this far onto the screen.
    private const float OpenAt = 700f;
    private const float HomeAt = 150f;
    private const float LeaveAt = Station * 0.8f;
    private const float Speed = 9f;

    private static readonly Action<NTopBarDeckButton> PressDeck = AccessTools.MethodDelegate<Action<NTopBarDeckButton>>(
        AccessTools.Method(typeof(NTopBarDeckButton), "OnRelease"));
    private static readonly AccessTools.FieldRef<NMapScreen, Tween?> MapTween =
        AccessTools.FieldRefAccess<NMapScreen, Tween?>("_tween");

    private static float _target;
    private static float? _pressedAt;
    private static float _draggedTo;
    private static bool _isDragging;
    private static bool _isPullingCards;
    private static bool _wasMapOpen;
    private static float _mapPan;
    private static NCombatRoom? _room;
    private static float _creatureShift;

    /// <summary>How far the hand, the piles and the energy are from their vanilla places.</summary>
    public static float HandShift { get; private set; }

    /// <summary>Moves the table to the cards on its right half.</summary>
    public static void ShowCards()
    {
        if (!_isDragging)
        {
            _target = Station;
        }
    }

    public static void GoHome() => _target = 0f;

    /// <summary>Lets the player drag the table by a control that covers it.</summary>
    public static void Listen(Control surface) => surface.GuiInput += OnInput;

    private static void OnInput(InputEvent input)
    {
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                if (button.Pressed)
                {
                    _pressedAt = CanDrag() ? button.GlobalPosition.X : null;
                    _draggedTo = button.GlobalPosition.X;
                }
                else
                {
                    Release();
                }
                break;
            case InputEventMouseMotion motion when _pressedAt is { } from:
                _isDragging |= Mathf.Abs(motion.GlobalPosition.X - from) > DragStart;
                if (_isDragging)
                {
                    float row = motion.GlobalPosition.Y - ((SceneTree)Engine.GetMainLoop()).Root.GetVisibleRect().Size.Y / 2f;
                    Drag((motion.GlobalPosition.X - _draggedTo) * TableView.UnitAt(row));
                }
                _draggedTo = motion.GlobalPosition.X;
                break;
        }
    }

    private static bool CanDrag() =>
        FarSide.IsOnTable
        && !NTargetManager.Instance.IsInSelection
        && NPlayerHand.Instance is not ({ InCardPlay: true } or { IsInCardSelection: true })
        && NMapScreen.Instance?.Drawings.GetLocalDrawingMode() is null or DrawingMode.None;

    private static void Drag(float distance)
    {
        _target = Mathf.Clamp(_target - distance, 0f, CardSpread.IsOpen ? Station : OpenAt);
        TableView.Pan = _target;
        if (_target >= OpenAt && !CardSpread.IsOpen && NCapstoneContainer.Instance is { InUse: false } container)
        {
            _isPullingCards = true;
            PressDeck(container.GetParent<NGlobalUi>().TopBar.Deck);
        }
    }

    private static void Release()
    {
        _pressedAt = null;
        if (!_isDragging)
        {
            return;
        }
        _isDragging = false;
        bool isPullingCards = _isPullingCards;
        _isPullingCards = false;
        if (CardSpread.IsOpen)
        {
            if (_target < (isPullingCards ? OpenAt : LeaveAt))
            {
                NCapstoneContainer.Instance!.Close();
            }
            else
            {
                _target = Station;
            }
        }
        else if (_target < HomeAt)
        {
            _target = 0f;
        }
    }

    /// <summary>Runs every frame of a run.</summary>
    public static void Update(NGlobalUi ui, float delta)
    {
        bool isMapOpen = ui.MapScreen.IsOpen;
        if (isMapOpen != _wasMapOpen || !FarSide.IsOnTable)
        {
            _wasMapOpen = isMapOpen;
            _isDragging = false;
            _pressedAt = null;
            _target = CardSpread.IsOpen ? _target : 0f;
        }
        if (!CardSpread.IsOpen && NPlayerHand.Instance is { IsInCardSelection: true })
        {
            _target = 0f;
        }
        if (TableView.Pan != _target)
        {
            float pan = Mathf.Lerp(TableView.Pan, _target, 1f - Mathf.Exp(-Speed * delta));
            TableView.Pan = Mathf.Abs(pan - _target) < 1f ? _target : pan;
        }
        MoveRoom(NCombatRoom.Instance);
        MoveMap(ui.MapScreen);
    }

    private static void MoveRoom(NCombatRoom? room)
    {
        if (room != _room)
        {
            (_room, _creatureShift, HandShift) = (room, 0f, 0f);
        }
        if (room == null || !room.IsNodeReady() || !TablePatch.HasFarSide(room))
        {
            return;
        }
        MoveCreatures(room, TableView.PanAt(CreatureRow));
        float shift = TableView.PanAt(HandRow);
        if (shift != HandShift)
        {
            room.Ui.Position += new Vector2(shift - HandShift, 0f);
            HandShift = shift;
            // It waits beyond the right side of the screen until it is needed.
            room.Ui.Hand.GetNode<CanvasItem>("%SelectModeConfirmButton").Visible = shift == 0f || room.Ui.Hand.IsInCardSelection;
            PileBlocks.Lay();
            EnergyPatches.Lay();
        }
    }

    private static void MoveCreatures(NCombatRoom room, float shift)
    {
        if (shift == _creatureShift)
        {
            return;
        }
        Vector2 step = new(shift - _creatureShift, 0f);
        _creatureShift = shift;
        room.CombatVfxContainer.Position += step;
        step /= room.SceneContainer.Scale;
        room.BackCombatVfxContainer.Position += step;
        room.GetNode<Control>("%AllyContainer").Position += step;
        room.GetNode<Control>("%EnemyContainer").Position += step;
        CreatureBases.MarkDirty();
    }

    // Vanilla places the creatures anew, and measures how far they reach on the screen.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCombatRoom), "AdjustCreatureScaleForAspectRatio")]
    private static void BeforeAdjust(NCombatRoom __instance, out float __state)
    {
        __state = _creatureShift;
        if (__instance == _room)
        {
            MoveCreatures(__instance, 0f);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCombatRoom), "AdjustCreatureScaleForAspectRatio")]
    private static void AfterAdjust(NCombatRoom __instance, float __state)
    {
        if (__instance == _room)
        {
            MoveCreatures(__instance, __state);
        }
    }

    /// <summary>What lies next to the map. Vanilla slides the legend in when the map opens.</summary>
    private static void MoveMap(NMapScreen map)
    {
        if (!map.IsOpen || TableView.Pan == _mapPan || MapTween(map)?.IsRunning() == true)
        {
            return;
        }
        _mapPan = TableView.Pan;
        SetX(map.GetNode<Control>("%MapLegend"), map.Size.X * 0.8f + TableView.PanAt(0f));
        SetX(map.GetNode<Control>("%DrawingTools"), 56f + TableView.PanAt(ToolRow));
        SetX(map.GetNode<Control>("%ShareButton"), map.Size.X - 220f + TableView.PanAt(ToolRow));
    }

    private static void SetX(Control part, float x) => part.Position = part.Position with { X = x };

    // Vanilla hides what is behind the map while another screen covers it.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapScreen), "OnCapstoneChanged")]
    private static void AfterCapstoneChanged(Control ____backstop) => ____backstop.Visible |= CardSpread.IsOpen;
}
