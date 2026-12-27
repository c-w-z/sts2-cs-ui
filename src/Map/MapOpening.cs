using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;

namespace CsUi;

/// <summary>
/// The map opens like the way into the Mansus: a hole of light grows in the table until all of the sheet is there. The map
/// is seen from close at first, and moves away behind the hole. Vanilla fades the map instead. Its fades go on, but are
/// not seen.
/// </summary>
[HarmonyPatch]
internal static class MapOpening
{
    // Seconds. Vanilla hides the map 0.35 seconds after it starts to close.
    private const float OpenTime = 0.6f;
    private const float CloseTime = 0.25f;

    // Loading makes the first frame long, which must not skip a part of the opening.
    private const float LongestStep = 1f / 30f;

    private const float CloseUp = 1.3f;

    // The table has almost come up over the painting of an Ancient.
    private const float AlmostDown = 0.05f;

    // From the middle of the screen to beyond the sides of the sheet where it is widest.
    private const float SheetReach = 700f;
    // The outline is this uneven, and the hole is this much narrower than high. Matches the shader.
    private const float Unevenness = 200f;
    private const float Slimness = 0.8f;

    private static readonly ShaderMaterial Hole = new() { Shader = Skin.LoadShader("map_opening") };
    private static readonly StringName Reach = "reach";
    private static readonly StringName Veil = "veil";
    private static readonly StringName Zoom = "zoom";

    private static readonly AccessTools.FieldRef<NMapScreen, Tween?> ScrollTween =
        AccessTools.FieldRefAccess<NMapScreen, Tween?>("_actAnimTween");

    private static NMapScreen? _map;
    private static Control _sheet = null!;
    private static Control _places = null!;

    // From 0, where the hole is closed, to 1, where the map is drawn as always.
    private static float _open;
    private static bool _isOpening;
    private static bool _isDrawn;
    private static float _fullReach;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen._Ready))]
    private static void AfterReady(NMapScreen __instance, Control ____mapContainer, Control ____points)
    {
        (_map, _sheet, _places) = (__instance, ____mapContainer, ____points);
        (_open, _isDrawn) = (0f, false);
        RenderingServer.FramePreDraw += Update;
        __instance.TreeExiting += () =>
        {
            RenderingServer.FramePreDraw -= Update;
            _map = null;
        };
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.Open))]
    private static void BeforeOpen(NMapScreen __instance, out bool __state)
    {
        __state = !__instance.IsOpen;
        if (!__instance.Visible)
        {
            _open = 0f;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.Open))]
    private static void AfterOpen(
        NMapScreen __instance, bool __state, RunState ____runState, Dictionary<MapCoord, NMapPoint> ____mapPointDictionary)
    {
        if (!__state || __instance != _map)
        {
            return;
        }
        _isOpening = true;
        if (_open == 0f)
        {
            // Vanilla may scroll from the boss down to the first places at the start of an act.
            NMapPoint? boss = ScrollTween(__instance) != null
                ? ____mapPointDictionary.Values.OfType<NBossMapPoint>().FirstOrDefault()
                : null;
            Aim(__instance, boss ?? Current(____runState, ____mapPointDictionary));
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.Close))]
    private static void BeforeClose(
        NMapScreen __instance, bool animateOut, RunState ____runState, Dictionary<MapCoord, NMapPoint> ____mapPointDictionary)
    {
        if (!__instance.IsOpen || !animateOut || __instance != _map)
        {
            return;
        }
        _isOpening = false;
        if (_open == 1f)
        {
            Aim(__instance, Current(____runState, ____mapPointDictionary));
        }
    }

    /// <summary>The place where the player is, or where the first ones to choose from are.</summary>
    private static NMapPoint? Current(RunState run, Dictionary<MapCoord, NMapPoint> places) =>
        places.GetValueOrDefault(run.CurrentMapCoord ?? run.Map.StartingMapPoint.coord);

    private static void Aim(NMapScreen map, NMapPoint? place)
    {
        Vector2 view = map.GetViewportRect().Size;
        Vector2 middle = place == null ? view / 2f : MapTable.MiddleOf(place, view);
        // The place may be scrolled off the screen.
        middle = middle.Clamp(new Vector2(0f, view.Y / 2f + TableView.FarEdge), view);
        Vector2 farthest = new(
            (Mathf.Abs(middle.X - view.X / 2f) + SheetReach) / Slimness,
            Mathf.Max(middle.Y, view.Y - middle.Y));
        _fullReach = farthest.Length() + Unevenness;
        Hole.SetShaderParameter("view", view);
        Hole.SetShaderParameter("middle", middle);
    }

    /// <summary>Runs after vanilla has set its fades for the frame.</summary>
    private static void Update()
    {
        NMapScreen map = _map!;
        if (!map.IsVisibleInTree())
        {
            Show(false);
            return;
        }
        bool isWaiting = _isOpening && _open == 0f && LookingUp.Part > AlmostDown;
        if (!isWaiting)
        {
            float delta = Mathf.Min((float)map.GetProcessDeltaTime(), LongestStep);
            _open = Mathf.MoveToward(_open, _isOpening ? 1f : 0f, delta / (_isOpening ? OpenTime : CloseTime));
        }
        if (_open == 1f)
        {
            Show(false);
            return;
        }
        Show(true);
        RenderingServer.CanvasItemSetModulate(_sheet.GetCanvasItem(), Colors.White);
        RenderingServer.CanvasItemSetModulate(_places.GetCanvasItem(), Colors.White);
        // Slow as a point of light, and fast when it is large.
        Hole.SetShaderParameter(Reach, _fullReach * _open * Mathf.Sqrt(_open));
        Hole.SetShaderParameter(Veil, 1f - Mathf.SmoothStep(0.35f, 0.95f, _open));
        Hole.SetShaderParameter(Zoom, Mathf.Lerp(CloseUp, 1f, Mathf.SmoothStep(0f, 1f, _open)));
    }

    private static void Show(bool isDrawn)
    {
        if (_isDrawn == isDrawn)
        {
            return;
        }
        _isDrawn = isDrawn;
        _sheet.Material = isDrawn ? Hole : null;
        // The control draws nothing itself. Without fitEmpty, Godot would leave it out.
        RenderingServer.CanvasItemSetCanvasGroupMode(
            _sheet.GetCanvasItem(),
            isDrawn ? RenderingServer.CanvasGroupMode.Transparent : RenderingServer.CanvasGroupMode.Disabled,
            fitEmpty: true);
        if (!isDrawn)
        {
            // Godot leaves the white rectangle there that it used to draw the group.
            RenderingServer.CanvasItemClear(_sheet.GetCanvasItem());
            RenderingServer.CanvasItemSetModulate(_sheet.GetCanvasItem(), _sheet.Modulate);
            RenderingServer.CanvasItemSetModulate(_places.GetCanvasItem(), _places.Modulate);
        }
    }
}
