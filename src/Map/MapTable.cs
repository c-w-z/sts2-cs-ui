using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace CsUi;

/// <summary>
/// Lays the long map flat on the table and lets its far end hang over the far edge. Vanilla keeps scrolling a flat map
/// that nobody sees: its positions on the screen are the positions on the sheet, and everything is moved from there to
/// its place on the table. Matches the functions for the sheet in table_view.gdshaderinc.
/// </summary>
[HarmonyPatch]
internal static class MapTable
{
    // One vanilla pixel in units of the table.
    private const float Unit = 0.85f;

    // Vanilla scrolls until the end of the map is in the middle of the screen. Here the end comes to rest at the far edge.
    private const float VanillaLimit = 1800f;
    private const float Limit = 962f;

    // Pixels on the screen cover more of the sheet than they do in vanilla.
    private const float ExtraDrag = 0.7f;

    // Flat emblems look smaller than upright ones.
    private const float PlaceScale = 1.3f;

    // The bend at the far edge of the table.
    private const float Bend = 240f;
    private const float TopRow = -545f;
    private static readonly float LastTurn = Mathf.Atan(TableView.FlatnessAt(TopRow));

    // Wider than any screen.
    private const float Reach = 10000f;

    private static readonly Dictionary<NMapPoint, Place> Flat = new();

    private sealed class Place
    {
        /// <summary>Where vanilla has it on the flat map.</summary>
        public required Vector2 Position { get; init; }

        /// <summary>What vanilla scales it by, also while it pulses.</summary>
        public required Vector2 Scale { get; set; }

        /// <summary>What the view of the table scales it by.</summary>
        public Vector2 Lying { get; set; } = Vector2.One;
    }

    private static Vector2 _laidAt;
    private static Vector2 _laidView;
    private static float _laidPan;

    private static float DepthOf(float y, Vector2 view) => TableView.NearDepth + (view.Y - y) * Unit;

    /// <summary>From a position on the flat map to the one on the table, both on the screen.</summary>
    public static Vector2 ToScreen(Vector2 flat, Vector2 view)
    {
        float depth = DepthOf(flat.Y, view);
        float past = depth - TableView.FarEdgeDepth;
        if (past <= 0f)
        {
            return ToScreen(flat.X, depth, 0f, view);
        }
        float turn = Mathf.Min(past / Bend, LastTurn);
        Vector2 bent = ToScreen(flat.X, TableView.FarEdgeDepth + Bend * Mathf.Sin(turn), Bend * (Mathf.Cos(turn) - 1f), view);
        return bent - new Vector2(0f, Mathf.Max(past - LastTurn * Bend, 0f) * 0.5f);
    }

    private static Vector2 ToScreen(float x, float depth, float height, Vector2 view) => view / 2f + new Vector2(
        ((x - view.X / 2f) * Unit - TableView.Pan) * TableView.Focal / depth,
        TableView.RowAt(depth, height));

    /// <summary>Pointers behind the edge of the table count as being on it.</summary>
    public static Vector2 ToFlat(Vector2 screen, Vector2 view)
    {
        float depth = TableView.DepthAt(Mathf.Max(screen.Y - view.Y / 2f, TableView.FarEdge), 0f);
        return new Vector2(
            ((screen.X - view.X / 2f) * depth / TableView.Focal + TableView.Pan) / Unit + view.X / 2f,
            view.Y - (depth - TableView.NearDepth) / Unit);
    }

    /// <summary>The farthest row on the flat map that is still seen where the sheet hangs over the edge.</summary>
    public static float LastRow(Vector2 view) =>
        view.Y - (TableView.FarEdgeDepth + LastTurn * Bend - TableView.NearDepth) / Unit;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.SetMap))]
    private static void AfterSetMap(Dictionary<MapCoord, NMapPoint> ____mapPointDictionary)
    {
        Flat.Clear();
        foreach (NMapPoint point in ____mapPointDictionary.Values)
        {
            // Like the paths, the vanilla points are anchored to the center of the map.
            Flat[point] = new Place { Position = new Vector2(point.OffsetLeft, point.OffsetTop), Scale = point.Scale };
        }
        _laidView = Vector2.Zero;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen._Process))]
    private static void AfterProcess(NMapScreen __instance, Control ____mapContainer, Control ____points)
    {
        Vector2 view = __instance.GetViewportRect().Size;
        if (__instance.IsVisibleInTree()
            && (____mapContainer.Position != _laidAt || view != _laidView || TableView.Pan != _laidPan))
        {
            bool isNewView = view != _laidView;
            (_laidAt, _laidView, _laidPan) = (____mapContainer.Position, view, TableView.Pan);
            foreach (NMapPoint point in Flat.Keys)
            {
                if (isNewView)
                {
                    MapEmblems.SetView(point, view);
                }
                Lay(point);
            }
            CutOff(____points);
        }
    }

    /// <summary>Where the middle of a place is on the screen, also before it was laid there.</summary>
    public static Vector2 MiddleOf(NMapPoint point, Vector2 view) => ToScreen(
        point.GetParent<Control>().GlobalPosition + view / 2f + Flat[point].Position + point.PivotOffset, view);

    private static void Lay(NMapPoint point)
    {
        Place place = Flat[point];
        Vector2 origin = point.GetParent<Control>().GlobalPosition;
        Vector2 flat = origin + _laidView / 2f + place.Position + point.PivotOffset;
        float depth = DepthOf(flat.Y, _laidView);
        // As if the sheet did not bend. The shaders of the emblems move what is on the bend.
        Vector2 middle = ToScreen(flat.X, depth, 0f, _laidView);
        float size = Unit * TableView.Focal / depth * (point is NNormalMapPoint ? PlaceScale : 1f);
        point.Position = middle - origin - point.PivotOffset;
        place.Lying = TableView.Lying(size, middle.Y - _laidView.Y / 2f);
        point.Scale = place.Scale * place.Lying;

        // What hangs behind the edge can neither be seen nor chosen.
        point.Visible = middle.Y + point.Size.Y / 2f * point.Scale.Y > TopRow + _laidView.Y / 2f;
    }

    /// <summary>Other places pulse inside, but this one scales itself every frame, and reads its scale back.</summary>
    [HarmonyPatch(typeof(NAncientMapPoint), nameof(NAncientMapPoint._Process))]
    private static class AncientPulse
    {
        private static void Prefix(NAncientMapPoint __instance, out Place? __state)
        {
            if (Flat.TryGetValue(__instance, out __state))
            {
                __instance.Scale = __state.Scale;
            }
        }

        private static void Postfix(NAncientMapPoint __instance, Place? __state)
        {
            if (__state != null)
            {
                __state.Scale = __instance.Scale;
                __instance.Scale = __state.Scale * __state.Lying;
            }
        }
    }

    /// <summary>Cuts the places off where the sheet bends out of sight.</summary>
    private static void CutOff(Control places)
    {
        Rid item = places.GetCanvasItem();
        Vector2 top = new(-Reach, TopRow + places.GetViewportRect().Size.Y / 2f - places.GlobalPosition.Y);
        RenderingServer.CanvasItemSetCustomRect(item, true, new Rect2(top, 2f * Reach, 2f * Reach));
        RenderingServer.CanvasItemSetClip(item, true);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen._Ready))]
    private static void AfterReady(NMapScreen __instance, NMapMarker ____marker, Control ____points)
    {
        ____points.Draw += () => CutOff(____points);
        TablePan.Listen(__instance);
        MapPawn pawn = new(____marker);
        void Update()
        {
            if (____marker.IsVisibleInTree())
            {
                Vector2 flat = ____marker.GlobalPosition + ____marker.PivotOffset * ____marker.Scale;
                float depth = DepthOf(flat.Y, _laidView);
                pawn.Lay(ToScreen(flat.X, depth, 0f, _laidView), Unit * TableView.Focal / depth, _laidView);
            }
        }
        RenderingServer.FramePreDraw += Update;
        __instance.TreeExiting += () => RenderingServer.FramePreDraw -= Update;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapScreen), "ProcessMouseEvent")]
    private static void AfterMouse(InputEvent inputEvent, bool ____isDragging, ref Vector2 ____targetDragPos)
    {
        if (____isDragging && inputEvent is InputEventMouseMotion motion)
        {
            ____targetDragPos.Y += motion.Relative.Y * ExtraDrag;
        }
    }

    /// <summary>Other players point at places on the sheet, whatever it looks like on their screens.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.GetNetPositionFromScreenPosition))]
    private static void BeforeSendingCursor(NMapScreen __instance, ref Vector2 screenPosition) =>
        screenPosition = ToFlat(screenPosition, __instance.GetViewportRect().Size);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.GetScreenPositionFromNetPosition))]
    private static void AfterReceivingCursor(NMapScreen __instance, ref Vector2 __result) =>
        __result = ToScreen(__result, __instance.GetViewportRect().Size);

#if GAME_111
    /// <summary>Vanilla opens the map at the row of the player without a limit.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.Open))]
    private static void AfterOpen(Control ____mapContainer, ref Vector2 ____targetDragPos)
    {
        ____targetDragPos.Y = Mathf.Min(____targetDragPos.Y, Limit);
        ____mapContainer.Position = ____mapContainer.Position with { Y = Mathf.Min(____mapContainer.Position.Y, Limit) };
    }
#endif

    /// <summary>Vanilla code that reads the position of a place needs the one on the flat map.</summary>
    [HarmonyPatch]
    private static class FlatPlaces
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
        [
#if !GAME_111
            AccessTools.Method(typeof(NMapScreen), "GetRowScrollPos"),
#endif
            AccessTools.Method(typeof(NMapMarker), nameof(NMapMarker.SetMapPoint)),
        ];

        private static void Prefix()
        {
            foreach ((NMapPoint point, Place place) in Flat)
            {
                point.Position = point.GetViewportRect().Size / 2f + place.Position;
            }
        }

        private static void Finalizer()
        {
            if (_laidView != Vector2.Zero)
            {
                foreach (NMapPoint point in Flat.Keys)
                {
                    Lay(point);
                }
            }
        }
    }

    [HarmonyPatch]
    private static class ScrollLimit
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
        [
            AccessTools.Method(typeof(NMapScreen), "UpdateScrollPosition"),
#if !GAME_111
            AccessTools.Method(typeof(NMapScreen), "GetRowScrollPos"),
#endif
            AccessTools.AsyncMoveNext(AccessTools.Method(typeof(NMapScreen), "StartOfActAnim")),
        ];

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldc_R4 && (float)instruction.operand == VanillaLimit)
                {
                    instruction.operand = Limit;
                }
                yield return instruction;
            }
        }
    }
}
