using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.TreasureRoomRelic;
using MegaCrit.Sts2.Core.Nodes.TopBar;

namespace CsUi;

/// <summary>
/// The table is wider than the screen. It slides sideways to the cards that are spread out on its right half, and back.
/// A sideways flick on any free part of it does the same as the deck and the back button. Everything on the table moves
/// by the distance that fits its row.
/// </summary>
[HarmonyPatch]
internal static class TablePan
{
    /// <summary>The middle of the right half, in units of the table from the middle of the left half.</summary>
    public static float Station { get; private set; } = StandardStation;
    public const float StandardStation = 2150f;

    // The rows that the creatures and the hand move with, in stage pixels.
    private const float CreatureRow = 112f;
    private const float HandRow = 442f;
    private const float ToolRow = 474f;
    private const float PlayersRow = 0f;

    private const float ToolsLeft = 56f;
    private const float ToolsNextToBack = 170f;

    // A flick is this long, and clearly more sideways than the strokes that scroll the map or the cards.
    private const float FlickLength = 50f;
    private const float FlickSlope = 1.7f;

    private const float Speed = 9f;

    // The back button of the map is gone after this part of the way to the cards.
    private const float BackPart = 0.3f;

    private static readonly Action<NTopBarDeckButton> PressDeck = AccessTools.MethodDelegate<Action<NTopBarDeckButton>>(
        AccessTools.Method(typeof(NTopBarDeckButton), "OnRelease"));
    private static readonly AccessTools.FieldRef<NMapScreen, Tween?> MapTween =
        AccessTools.FieldRefAccess<NMapScreen, Tween?>("_tween");

    private static readonly Action<NMultiplayerPlayerStateContainer> PlacePlayers =
        AccessTools.MethodDelegate<Action<NMultiplayerPlayerStateContainer>>(
            AccessTools.Method(typeof(NMultiplayerPlayerStateContainer), "UpdatePosition"));

    private static Vector2? _pressedAt;
    private static bool _wasMapOpen;
    private static (float Width, float Pan) _mapPlace;
    private static NCombatRoom? _room;
    private static float _creatureShift;
    private static float _playersPan;

    /// <summary>How far the hand, the piles and the energy are from their vanilla places.</summary>
    public static float HandShift { get; private set; }

    /// <summary>Lets the player flick the table by a control that covers it.</summary>
    public static void Listen(Control surface) => surface.GuiInput += OnInput;

    private static void OnInput(InputEvent input)
    {
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                _pressedAt = button.Pressed && CanFlick() ? button.GlobalPosition : null;
                break;
            case InputEventMouseMotion motion when _pressedAt is { } from:
                Vector2 way = motion.GlobalPosition - from;
                if (Mathf.Abs(way.X) > FlickLength && Mathf.Abs(way.X) > Mathf.Abs(way.Y) * FlickSlope)
                {
                    _pressedAt = null;
                    Flick(isToCards: way.X < 0f);
                }
                break;
        }
    }

    // The layouts of the relics are as large as the middle of the table.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTreasureRoomRelicCollection), nameof(NTreasureRoomRelicCollection._Ready))]
    private static void AfterRelicsReady(NTreasureRoomRelicCollection __instance)
    {
        foreach (Node layout in __instance.GetNode("Container").GetChildren())
        {
            ((Control)layout).MouseFilter = Control.MouseFilterEnum.Ignore;
        }
    }

    private static bool CanFlick() =>
        FarSide.IsOnTable
        && !NTargetManager.Instance.IsInSelection
        && (CardSpread.IsOpen || NPlayerHand.Instance is not ({ InCardPlay: true } or { IsInCardSelection: true }))
        && NMapScreen.Instance?.Drawings.GetLocalDrawingMode() is null or DrawingMode.None;

    private static void Flick(bool isToCards)
    {
        NCapstoneContainer container = NCapstoneContainer.Instance!;
        if (CardSpread.IsOpen)
        {
            if (!isToCards)
            {
                CardSpread.Leave();
            }
        }
        else if (isToCards && !container.InUse)
        {
            PressDeck(container.GetParent<NGlobalUi>().TopBar.Deck);
        }
    }

    /// <summary>Runs every frame of a run.</summary>
    public static void Update(NGlobalUi ui, float delta)
    {
        // Both halves must accommodate a full screen at the far edge, where the table looks narrowest.
        float extension = Mathf.Max(0f, ui.GetViewportRect().Size.X - 1920f) * TableView.UnitAt(TableView.FarEdge);
        float station = StandardStation + extension;
        if (Station != station)
        {
            TableView.Pan *= station / Station;
            Station = station;
            Skin.SetExtension(extension);
        }
        bool isMapOpen = ui.MapScreen.IsOpen;
        if (isMapOpen != _wasMapOpen || !FarSide.IsOnTable)
        {
            _mapPlace = default;
            _wasMapOpen = isMapOpen;
            _pressedAt = null;
        }
        float target = CardSpread.IsOpen ? Station : 0f;
        if (TableView.Pan != target)
        {
            float pan = Mathf.Lerp(TableView.Pan, target, 1f - Mathf.Exp(-Speed * delta));
            TableView.Pan = Mathf.Abs(pan - target) < 1f ? target : pan;
        }
        MoveRoom(NCombatRoom.Instance);
        MoveMap(ui.MapScreen);
        MovePlayers(ui.MultiplayerPlayerContainer);
#if !GAME_111
        // The small map of the shortest game mode lies on the far edge.
        SetX(ui.TopBar.BlitzMap, TableView.PanAt(TableView.FarEdge));
#endif
        // The back button of the map is only there when there is something to go back to.
        NBackButton back = ui.MapScreen.GetNode<NBackButton>("Back");
        bool hasBack = back.IsEnabled;
        // It is in the corner of the screen, where the deck has a back button of its own.
        float shown = 1f - Mathf.Min(1f, TableView.Pan / (Station * BackPart));
        back.Visible = shown > 0f;
        back.Modulate = new Color(1f, 1f, 1f, shown);
        SetX(ui.MapScreen.GetNode<Control>("%DrawingTools"), (hasBack ? ToolsNextToBack : ToolsLeft) + TableView.PanAt(ToolRow));
    }

    private static void MovePlayers(NMultiplayerPlayerStateContainer players)
    {
        if (TableView.Pan != _playersPan)
        {
            _playersPan = TableView.Pan;
            PlacePlayers(players);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMultiplayerPlayerStateContainer), "GetTargetPosition")]
    private static void AfterPlayersPlace(ref Vector2 __result) => __result.X += TableView.PanAt(PlayersRow);

    /// <summary>The list slides back after some pages, to the place that it had when they closed. This gives it the new one.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMultiplayerPlayerStateContainer), "UpdatePosition")]
    private static bool BeforePlayersMove(NMultiplayerPlayerStateContainer __instance, Tween? ____tween, bool ____hidden)
    {
        if (____hidden || ____tween == null || !____tween.IsRunning())
        {
            return true;
        }
        __instance.AnimShow();
        return false;
    }

    private static void MoveRoom(NCombatRoom? room)
    {
        if (room != _room)
        {
            (_room, _creatureShift, HandShift) = (room, 0f, 0f);
        }
        if (room == null || !room.IsNodeReady() || TablePatch.TableOf(room) == null)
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
        if (TablePatch.CrabIn(room) is { } crab)
        {
            crab.GlobalPosition += step * room.SceneContainer.Scale;
        }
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
        if (!map.IsOpen || _mapPlace == (map.Size.X, TableView.Pan) || MapTween(map)?.IsRunning() == true)
        {
            return;
        }
        _mapPlace = (map.Size.X, TableView.Pan);
        SetX(map.GetNode<Control>("%MapLegend"), MapLegend.PlaceOn(map.Size.X) + TableView.PanAt(MapLegend.Row));
        SetX(map.GetNode<Control>("%ShareButton"), map.Size.X - 220f + TableView.PanAt(ToolRow));
    }

    private static void SetX(Control part, float x)
    {
        if (part.Position.X != x)
        {
            part.Position = part.Position with { X = x };
        }
    }

    // Vanilla hides what is behind the map while another screen covers it.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapScreen), "OnCapstoneChanged")]
    private static void AfterCapstoneChanged(Control ____backstop) => ____backstop.Visible |= CardSpread.IsOpen;
}
