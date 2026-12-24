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
    private const float NearDepth = 5713f;
    private const float EdgeRow = -448f;

    // Vanilla scrolls until the end of the map is in the middle of the screen. Here the end comes to rest at the far edge.
    private const float VanillaLimit = 1800f;
    private const float Limit = 1130f;

    // Pixels on the screen cover more of the sheet than they do in vanilla.
    private const float ExtraDrag = 0.7f;

    // Flat emblems look smaller than upright ones.
    private const float PlaceScale = 1.3f;
    private const float FadeDepth = 60f;

    private static readonly Dictionary<NMapPoint, (Vector2 Position, Vector2 Scale)> Flat = new();
    private static readonly float EdgeDepth = TableView.DepthAt(EdgeRow, 0f);

    private static Vector2 _laidAt;
    private static Vector2 _laidView;
    private static float _laidPan;

    private static float DepthOf(float y, Vector2 view) => NearDepth + (view.Y - y) * Unit;

    /// <summary>From a position on the flat map to the one on the table, both on the screen.</summary>
    public static Vector2 ToScreen(Vector2 flat, Vector2 view)
    {
        float depth = DepthOf(flat.Y, view);
        return new Vector2(((flat.X - view.X / 2f) * Unit - TableView.Pan) * TableView.Focal / depth, 0f)
            + new Vector2(view.X / 2f, TableView.RowAt(depth, 0f) + view.Y / 2f);
    }

    public static Vector2 ToFlat(Vector2 screen, Vector2 view)
    {
        float depth = TableView.DepthAt(screen.Y - view.Y / 2f, 0f);
        return new Vector2(
            ((screen.X - view.X / 2f) * depth / TableView.Focal + TableView.Pan) / Unit + view.X / 2f,
            view.Y - (depth - NearDepth) / Unit);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.SetMap))]
    private static void AfterSetMap(Dictionary<MapCoord, NMapPoint> ____mapPointDictionary)
    {
        Flat.Clear();
        foreach (NMapPoint point in ____mapPointDictionary.Values)
        {
            Flat[point] = (point.Position, point.Scale);
        }
        _laidView = Vector2.Zero;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen._Process))]
    private static void AfterProcess(NMapScreen __instance, Control ____mapContainer)
    {
        Vector2 view = __instance.GetViewportRect().Size;
        if (__instance.IsVisibleInTree()
            && (____mapContainer.Position != _laidAt || view != _laidView || TableView.Pan != _laidPan))
        {
            (_laidAt, _laidView, _laidPan) = (____mapContainer.Position, view, TableView.Pan);
            foreach (NMapPoint point in Flat.Keys)
            {
                Lay(point);
            }
        }
    }

    private static void Lay(NMapPoint point)
    {
        (Vector2 position, Vector2 scale) = Flat[point];
        Vector2 origin = point.GetParent<Control>().GlobalPosition;
        Vector2 flat = origin + position + point.PivotOffset;
        float depth = DepthOf(flat.Y, _laidView);
        Vector2 middle = ToScreen(flat, _laidView);
        float size = Unit * TableView.Focal / depth * (point is NNormalMapPoint ? PlaceScale : 1f);
        point.Position = middle - origin - point.PivotOffset;
        point.Scale = scale * TableView.Lying(size, middle.Y - _laidView.Y / 2f);

        // What hangs behind the edge can neither be seen nor chosen.
        float inside = Mathf.Clamp((EdgeDepth - depth - point.Size.Y * 0.3f * Unit) / FadeDepth, 0f, 1f);
        point.Visible = inside > 0f;
        point.Modulate = new Color(1f, 1f, 1f, inside);
    }

    /// <summary>The marker of the player stands on the table, so only its foot follows the sheet.</summary>
    public static void StandUp(NMapMarker marker)
    {
        Transform2D flat = marker.GetTransform();
        Vector2 origin = marker.GetParent<Control>().GlobalPosition;
        Vector2 foot = origin + flat * new Vector2(marker.Size.X / 2f, marker.Size.Y);
        flat.Origin += ToScreen(foot, _laidView) - foot;
        RenderingServer.CanvasItemSetTransform(marker.GetCanvasItem(), flat);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen._Ready))]
    private static void AfterReady(NMapScreen __instance, NMapMarker ____marker)
    {
        TablePan.Listen(__instance);
        void Update()
        {
            if (____marker.IsVisibleInTree())
            {
                StandUp(____marker);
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

    /// <summary>Vanilla code that reads the position of a place needs the one on the flat map.</summary>
    [HarmonyPatch]
    private static class FlatPlaces
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
        [
            AccessTools.Method(typeof(NMapScreen), "GetRowScrollPos"),
            AccessTools.Method(typeof(NMapMarker), nameof(NMapMarker.SetMapPoint)),
        ];

        private static void Prefix()
        {
            foreach ((NMapPoint point, (Vector2 position, _)) in Flat)
            {
                point.Position = position;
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
            AccessTools.Method(typeof(NMapScreen), "GetRowScrollPos"),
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

/// <summary>Drawings lie on the sheet. The pen draws where the pointer touches it.</summary>
[HarmonyPatch]
internal static class MapInk
{
    private static readonly Shader Ink = Skin.LoadShader("map_drawing");

    [HarmonyPatch]
    private static class Pen
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
        [
            AccessTools.Method(typeof(NMapDrawings), nameof(NMapDrawings.BeginLineLocal)),
            AccessTools.Method(typeof(NMapDrawings), nameof(NMapDrawings.UpdateCurrentLinePositionLocal)),
        ];

        private static void Prefix(NMapDrawings __instance, ref Vector2 position)
        {
            Transform2D sheet = __instance.GetGlobalTransform();
            position = sheet.AffineInverse() * MapTable.ToFlat(sheet * position, __instance.GetViewportRect().Size);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapDrawings), nameof(NMapDrawings._Ready))]
    private static void AfterReady(NMapDrawings __instance) => __instance.ChildEnteredTree += player =>
    {
        TextureRect drawing = player.GetNode<TextureRect>("DrawViewportTextureRect");
        ShaderMaterial material = new() { Shader = Ink };
        drawing.Material = material;
        void Fit()
        {
            material.SetShaderParameter("size", drawing.Size);
            material.SetShaderParameter("view", drawing.GetViewportRect().Size);
        }
        drawing.Resized += Fit;
        drawing.Ready += Fit;
    };
}
