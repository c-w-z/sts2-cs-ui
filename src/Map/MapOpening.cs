using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;

namespace CsUi;

/// <summary>
/// The map opens like the way into the Mansus: a hole of light grows in the table until all of the sheet is there. Vanilla
/// fades the map instead. Its fades go on, but are not seen. At the start of an act, where vanilla scrolls from the boss
/// down to the first places, the hole opens at the boss, and the camera starts close to it and moves back on the way.
/// </summary>
[HarmonyPatch]
internal static class MapOpening
{
    // Seconds. Vanilla hides the map 0.35 seconds after it starts to close, and starts to scroll after 0.5 or 1.
    private const float OpenTime = 0.35f;
    private const float FirstOpenTime = 1.1f;
    private const float CloseTime = 0.25f;

    private const float CloseUp = 1.25f;
    private const float CameraSpeed = 8f;

    // While the camera is close, what is this near to the sides is off the screen: the buttons, the legend and the tools.
    private const float OuterPart = 0.13f;
    private const float PointerStep = 8f;

    // Vanilla scrolls the map to here at the start of an act.
    private const float FirstPlace = -600f;

    // From the middle of the screen to beyond the sides of the sheet where it is widest.
    private const float SheetReach = 700f;
    // The outline is this uneven, and the hole is this much narrower than high. Matches the shader.
    private const float Unevenness = 130f;
    private const float Slimness = 0.8f;

    private static readonly ShaderMaterial Hole = new() { Shader = Skin.LoadShader("map_opening") };
    private static readonly StringName Reach = "reach";
    private static readonly StringName Veil = "veil";
    private static readonly StringName Camera = "camera";

    private static readonly AccessTools.FieldRef<NMapScreen, Tween?> ScrollTween =
        AccessTools.FieldRefAccess<NMapScreen, Tween?>("_actAnimTween");

    private static NMapScreen? _map;
    private static Control _sheet = null!;
    private static Control _places = null!;

    // From 0, where the hole is closed, to 1, where the map is drawn as always.
    private static float _open;
    private static float _openTime;
    private static bool _isOpening;
    private static bool _isDrawn;
    private static float _fullReach;

    private static float _zoom = 1f;
    private static Vector2 _lookAt;
    private static float _scrollStart;
    private static Vector2 _pointerStart;
    private static bool _isHurrying;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen._Ready))]
    private static void AfterReady(NMapScreen __instance, Control ____mapContainer, Control ____points)
    {
        (_map, _sheet, _places) = (__instance, ____mapContainer, ____points);
        (_open, _isDrawn, _zoom) = (0f, false, 1f);
        RenderingServer.FramePreDraw += Update;
        __instance.TreeExiting += () =>
        {
            RenderingServer.FramePreDraw -= Update;
            SetZoom(__instance, 1f);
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
        bool isStartOfAct = ScrollTween(__instance) != null;
        _openTime = isStartOfAct ? FirstOpenTime : OpenTime;
        if (_open == 0f)
        {
            NMapPoint? boss = isStartOfAct ? ____mapPointDictionary.Values.OfType<NBossMapPoint>().FirstOrDefault() : null;
            Aim(__instance, boss ?? Current(____runState, ____mapPointDictionary));
        }
        if (isStartOfAct)
        {
            _lookAt = (Vector2)Hole.GetShaderParameter("middle");
            _lookAt.X = __instance.GetViewportRect().Size.X / 2f;
            _scrollStart = _sheet.Position.Y;
            _pointerStart = __instance.GetViewport().GetMousePosition();
            _isHurrying = false;
            SetZoom(__instance, CloseUp);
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
            SetZoom(map, 1f);
            return;
        }
        float delta = (float)map.GetProcessDeltaTime();
        MoveBack(map, delta);
        float target = _isOpening ? 1f : 0f;
        if (_open != target)
        {
            _open = Mathf.MoveToward(_open, target, delta / (_isOpening ? _openTime : CloseTime));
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

    /// <summary>The player moves the pointer to where something is that is off the screen now.</summary>
    private static bool IsReachingOut(NMapScreen map)
    {
        Vector2 pointer = map.GetViewport().GetMousePosition();
        Vector2 view = map.GetViewportRect().Size;
        Rect2 inner = new(view * OuterPart, view * (1f - 2f * OuterPart));
        return pointer.DistanceTo(_pointerStart) > PointerStep && !inner.HasPoint(pointer);
    }

    /// <summary>The camera keeps up with the scrolling, and hurries when the player takes over or opens something else.</summary>
    private static void MoveBack(NMapScreen map, float delta)
    {
        if (_zoom == 1f)
        {
            return;
        }
        _isHurrying |= !_isOpening
            || ScrollTween(map) == null
            || NCapstoneContainer.Instance?.InUse == true
            || IsReachingOut(map);
        float zoom;
        if (!_isHurrying)
        {
            float left = Mathf.Clamp((_sheet.Position.Y - FirstPlace) / (_scrollStart - FirstPlace), 0f, 1f);
            zoom = Mathf.Min(_zoom, 1f + (CloseUp - 1f) * left);
        }
        else
        {
            zoom = Mathf.Lerp(_zoom, 1f, 1f - Mathf.Exp(-CameraSpeed * delta));
        }
        SetZoom(map, zoom < 1.001f ? 1f : zoom);
    }

    // Godot moves clicks along with everything that is drawn.
    private static void SetZoom(NMapScreen map, float zoom)
    {
        if (_zoom != zoom)
        {
            _zoom = zoom;
            map.GetViewport().CanvasTransform = new Transform2D(0f, Vector2.One * zoom, 0f, _lookAt * (1f - zoom));
            Hole.SetShaderParameter(Camera, new Vector3(_lookAt.X, _lookAt.Y, zoom));
        }
    }
}
