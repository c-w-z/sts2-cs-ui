using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;

namespace CsUi;

/// <summary>
/// Lays the long map flat on the table and lets its far end hang over the far edge. Vanilla keeps scrolling a flat map
/// that nobody sees: its positions on the screen are the positions on the sheet, and everything is moved from there to
/// its place on the table. Matches the functions for the sheet in table_view.gdshaderinc.
/// Other mods move places at any time, always on the flat map, and <see cref="MapGuests"/> has what they add to it.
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

    // Everything on the sheet that the pointer can find.
    private static readonly Dictionary<Control, Place> Flat = new();

    private sealed class Place
    {
        /// <summary>Where vanilla or another mod has it on the flat map, from the middle of the map.</summary>
        public required Vector2 Position { get; set; }

        /// <summary>What vanilla scales it by, also while it pulses.</summary>
        public required Vector2 Scale { get; set; }

        /// <summary>What the view of the table scales it by.</summary>
        public Vector2 Lying { get; set; } = Vector2.One;

        /// <summary>The offsets and the scale that it was given here. With others, someone else has moved it since.</summary>
        public Vector2 LaidAt { get; set; }

        public Vector2 LaidScale { get; set; }

        public bool IsCutOff { get; set; }
    }

    private static Control _points = null!;
    private static int _flatReaders;

    private static Vector2 _laidAt;
    private static Vector2 _laidView;
    private static float _laidPan;

    /// <summary>
    /// False while another mod shows a map of its own, for which it hides the background of the vanilla one. That map stays
    /// flat, as the mod made it.
    /// </summary>
    public static bool IsLying { get; private set; } = true;

    private static float DepthOf(float y, Vector2 view) => TableView.NearDepth + (view.Y - y) * Unit;

    /// <summary>From a position on the flat map to the one on the table, both on the screen.</summary>
    public static Vector2 ToScreen(Vector2 flat, Vector2 view)
    {
        if (!IsLying)
        {
            return flat;
        }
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
        if (!IsLying)
        {
            return screen;
        }
        float depth = TableView.DepthAt(Mathf.Max(screen.Y - view.Y / 2f, TableView.FarEdge), 0f);
        return new Vector2(
            ((screen.X - view.X / 2f) * depth / TableView.Focal + TableView.Pan) / Unit + view.X / 2f,
            view.Y - (depth - TableView.NearDepth) / Unit);
    }

    /// <summary>The farthest row on the flat map that is still seen where the sheet hangs over the edge.</summary>
    public static float LastRow(Vector2 view) =>
        view.Y - (TableView.FarEdgeDepth + LastTurn * Bend - TableView.NearDepth) / Unit;

    // Other mods move the places, draw the ways again or hide the map after vanilla has made it.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.SetMap))]
    private static void AfterSetMap(
        NMapScreen __instance,
        NMapBg ____mapBgContainer,
        RunState ____runState,
        Dictionary<MapCoord, NMapPoint> ____mapPointDictionary,
        Dictionary<(MapCoord, MapCoord), IReadOnlyList<TextureRect>> ____paths)
    {
        Flat.Clear();
        _laidView = Vector2.Zero;
        IsLying = ____mapBgContainer.Visible;
        CutOff();
        if (!IsLying)
        {
            return;
        }
        foreach (NMapPoint point in ____mapPointDictionary.Values)
        {
            Vector2 offset = OffsetOf(point);
            Vector2 scale = point.Scale;
            Flat[point] = new Place { Position = offset, Scale = scale, LaidAt = offset, LaidScale = scale };
        }
        MapPaths.Print(____runState, ____mapPointDictionary, ____paths);
        MapGuests.Print(__instance);
    }

    /// <summary>Lays something that another mod added down like a place. The middle is the one of the flat map.</summary>
    public static void Add(Control thing, Vector2 middle)
    {
        thing.PivotOffset = thing.Size / 2f;
        Flat[thing] = new Place { Position = middle - thing.PivotOffset, Scale = Vector2.One };
    }

    /// <summary>The middle of a place on the flat map, from the middle of the map.</summary>
    public static Vector2? FlatMiddleOf(NMapPoint point) =>
        Flat.TryGetValue(point, out Place? place) ? place.Position + point.PivotOffset : null;

    // Like the paths, the vanilla points are anchored to the center of the map.
    private static Vector2 OffsetOf(Control thing) => new(thing.OffsetLeft, thing.OffsetTop);

    /// <summary>Takes over where someone else has put a place, or how large. Returns whether that happened.</summary>
    private static bool Follow(Control thing, Place place)
    {
        // What was added here is moved by nobody else.
        if (thing is not NMapPoint)
        {
            return false;
        }
        Vector2 offset = OffsetOf(thing);
        Vector2 scale = thing.Scale;
        bool isMoved = offset != place.LaidAt;
        bool isScaled = scale != place.LaidScale;
        if (isMoved)
        {
            place.Position = offset;
        }
        if (isScaled)
        {
            place.Scale = scale;
        }
        return isMoved || isScaled;
    }

    // After mods that move the places in every frame.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen._Process))]
    private static void AfterProcess(NMapScreen __instance, Control ____mapContainer)
    {
        if (!IsLying || !__instance.IsVisibleInTree())
        {
            return;
        }
        Vector2 view = __instance.GetViewportRect().Size;
        Vector2 at = ____mapContainer.Position;
        bool isNewView = view != _laidView;
        bool isScrolled = isNewView || at != _laidAt || TableView.Pan != _laidPan;
        (_laidAt, _laidView, _laidPan) = (at, view, TableView.Pan);
        Vector2 origin = _points.GlobalPosition;
        foreach ((Control thing, Place place) in Flat)
        {
            if (isNewView)
            {
                MapEmblems.SetView(thing, view);
            }
            if (Follow(thing, place) || isScrolled)
            {
                Lay(thing, place, origin);
            }
        }
        if (isScrolled)
        {
            CutOff();
        }
    }

    /// <summary>Where the middle of a place is on the screen, also before it was laid there.</summary>
    public static Vector2 MiddleOf(NMapPoint point, Vector2 view) => ToScreen(
        _points.GlobalPosition + view / 2f + Flat[point].Position + point.PivotOffset, view);

    private static void Lay(Control point, Place place, Vector2 origin)
    {
        Vector2 flat = origin + _laidView / 2f + place.Position + point.PivotOffset;
        float depth = DepthOf(flat.Y, _laidView);
        // As if the sheet did not bend. The shaders of the emblems move what is on the bend.
        Vector2 middle = ToScreen(flat.X, depth, 0f, _laidView);
        float size = Unit * TableView.Focal / depth * (point is NBossMapPoint or NAncientMapPoint ? 1f : PlaceScale);
        point.Position = middle - origin - point.PivotOffset;
        place.Lying = TableView.Lying(size, middle.Y - _laidView.Y / 2f);
        point.Scale = place.Scale * place.Lying;
        (place.LaidAt, place.LaidScale) = (OffsetOf(point), point.Scale);

        // What hangs behind the edge can neither be seen nor chosen. Mods may have hidden other places.
        bool isCutOff = middle.Y + point.Size.Y / 2f * point.Scale.Y <= TopRow + _laidView.Y / 2f;
        if (isCutOff != place.IsCutOff)
        {
            place.IsCutOff = isCutOff;
            point.Visible = !isCutOff;
        }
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
                __state.LaidScale = __instance.Scale;
            }
        }
    }

    /// <summary>Cuts the places off where the sheet bends out of sight.</summary>
    private static void CutOff()
    {
        Rid item = _points.GetCanvasItem();
        Vector2 top = new(-Reach, TopRow + _points.GetViewportRect().Size.Y / 2f - _points.GlobalPosition.Y);
        RenderingServer.CanvasItemSetCustomRect(item, IsLying, new Rect2(top, 2f * Reach, 2f * Reach));
        RenderingServer.CanvasItemSetClip(item, IsLying);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen._Ready))]
    private static void AfterReady(NMapScreen __instance, NMapMarker ____marker, Control ____points)
    {
        _points = ____points;
        Flat.Clear();
        ____points.Draw += CutOff;
        MapGuests.Find();
        TablePan.Listen(__instance);
        MapPawn pawn = new(____marker);
        void Update()
        {
            if (IsLying && ____marker.IsVisibleInTree())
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
        if (IsLying && ____isDragging && inputEvent is InputEventMouseMotion motion)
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
        float limit = LimitNow();
        ____targetDragPos.Y = Mathf.Min(____targetDragPos.Y, limit);
        ____mapContainer.Position = ____mapContainer.Position with { Y = Mathf.Min(____mapContainer.Position.Y, limit) };
    }
#endif

    /// <summary>
    /// Vanilla code that reads the position of a place needs the one on the flat map. So does code of other mods, which
    /// <see cref="MapGuests"/> patches with this.
    /// </summary>
    [HarmonyPatch]
    public static class FlatPlaces
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
        [
#if !GAME_111
            AccessTools.Method(typeof(NMapScreen), "GetRowScrollPos"),
#endif
            AccessTools.Method(typeof(NMapMarker), nameof(NMapMarker.SetMapPoint)),
        ];

        public static void Prefix()
        {
            // One of these methods may call another.
            if (_flatReaders++ > 0 || Flat.Count == 0)
            {
                return;
            }
            Vector2 middle = _points.GetViewportRect().Size / 2f;
            foreach ((Control thing, Place place) in Flat)
            {
                if (thing is NMapPoint)
                {
                    Follow(thing, place);
                    thing.Position = middle + place.Position;
                    (place.LaidAt, place.LaidScale) = (OffsetOf(thing), thing.Scale);
                }
            }
        }

        public static void Finalizer()
        {
            if (--_flatReaders > 0 || _laidView == Vector2.Zero)
            {
                return;
            }
            Vector2 origin = _points.GlobalPosition;
            foreach ((Control thing, Place place) in Flat)
            {
                Follow(thing, place);
                Lay(thing, place, origin);
            }
        }
    }

    private static float LimitNow() => IsLying ? Limit : VanillaLimit;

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
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = AccessTools.Method(typeof(MapTable), nameof(LimitNow));
                }
                yield return instruction;
            }
        }
    }
}
