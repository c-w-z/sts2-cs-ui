using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace CsUi;

/// <summary>
/// What other mods add to the map, beyond the places and the ways that vanilla knows: <see cref="MapTable"/> and
/// <see cref="MapPaths"/> treat those alike, whoever made them. None of these mods has to be installed, so everything here
/// goes through reflection, and what does not look as expected stays the way it is.
/// </summary>
internal static class MapGuests
{
    public static readonly ShaderMaterial Inked = MakeDrawing(false);
    public static readonly ShaderMaterial Colored = MakeDrawing(true);

    // Layers with lines that are drawn between places of the flat map. The color of a route tells it from the ways.
    private static readonly (string Path, ShaderMaterial Material)[] Drawings =
    [
        ("TheMap/Paths/ThingsJourneyRailwayTracks", Inked),
        ("TheMap/Points/ThingsJourneyRailwayStations", Inked),
        ("TheMap/BigPartyRoute", Colored),
    ];

    // Methods that read where the places are on the flat map, and run seldom.
    private static readonly (string Type, string Method)[] FlatReaders =
    [
        ("BigParty.MapGps", "DrawRoute"),
        ("Gravity.GravityMapView", "Open"),
        ("Gravity.GravityMapView", "ScrollToFocusedPoint"),
    ];

    private static bool _isFound;

    private static ShaderMaterial MakeDrawing(bool keepsColor)
    {
        ShaderMaterial drawing = Skin.MakeFilter(Skin.LoadShader("map_guest"), PictureKind.Map);
        drawing.SetShaderParameter("keeps_color", keepsColor);
        return drawing;
    }

    /// <summary>Mods are loaded in any order, but all of them before the first map.</summary>
    public static void Find()
    {
        if (_isFound)
        {
            return;
        }
        _isFound = true;
        Harmony harmony = new("CsUi.MapGuests");
        foreach ((string type, string method) in FlatReaders)
        {
            if (MethodOf(type, method) is { } reader)
            {
                harmony.Patch(
                    reader,
                    prefix: new HarmonyMethod(typeof(MapTable.FlatPlaces), nameof(MapTable.FlatPlaces.Prefix)),
                    finalizer: new HarmonyMethod(typeof(MapTable.FlatPlaces), nameof(MapTable.FlatPlaces.Finalizer)));
            }
        }
        ThingsRails.Patch(harmony);
        ThingsRoads.Patch(harmony);
    }

    /// <summary>Lays everything down that other mods have added to a new map.</summary>
    public static void Print(NMapScreen map)
    {
        foreach ((string path, ShaderMaterial material) in Drawings)
        {
            if (map.GetNodeOrNull<CanvasItem>(path) is { } drawing && drawing.Material != material)
            {
                drawing.Material = material;
                MapChart.ShowEverywhere(drawing);
            }
        }
        ThingsRoads.Print(map);
    }

    private static Type? TypeOf(string name)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.GetType(name) is { } type)
            {
                return type;
            }
        }
        return null;
    }

    private static MethodInfo? MethodOf(string type, string method) =>
        TypeOf(type)?.GetMethod(method, AccessTools.allDeclared);

    /// <summary>The railway of an act of the mod Things. It asks for the places in every frame.</summary>
    private static class ThingsRails
    {
        public static void Patch(Harmony harmony)
        {
            if (MethodOf("STS2_Things.Map.Journey.NJourneyRailwayLayer", "TryGetLivePointLocalCenter") is { } reader
                && reader.GetParameters() is [{ } coord, { } middle]
                && coord.ParameterType == typeof(MapCoord) && middle.ParameterType == typeof(Vector2).MakeByRefType())
            {
                harmony.Patch(reader, postfix: new HarmonyMethod(typeof(ThingsRails), nameof(AfterFinding)));
            }
        }

        private static void AfterFinding(
            Node2D __instance, Dictionary<MapCoord, NMapPoint> ____points, MapCoord __0, ref Vector2 __1, bool __result)
        {
            if (__result && MapTable.FlatMiddleOf(____points[__0]) is { } middle)
            {
                __1 = __instance.GetParent<Control>().Size / 2f + middle;
            }
        }
    }

    /// <summary>The roads that Things sells between two places of a row. Each has a lock that can be clicked.</summary>
    private static class ThingsRoads
    {
        private const string Layer = "TheMap/Points/ThingsCrossroads";
        // The ways to both sides of a lock can be clicked too, except next to the places.
        private const float PlaceRoom = 100f;

        private static readonly ConditionalWeakTable<Control, IReadOnlyList<TextureRect>> Ways = new();

        // Null if the mod is not there or looks different.
        private static Members? _members;

        private sealed record Members(
            FieldInfo Roads, PropertyInfo A, PropertyInfo B, PropertyInfo Button, FieldInfo Dots,
            FieldInfo Icon, FieldInfo Outline, FieldInfo IsPointedAt, PropertyInfo IsOpen, PropertyInfo IsProposed,
            MethodInfo CenterIcon);

        public static void Patch(Harmony harmony)
        {
            Type? layer = TypeOf("STS2_Things.Map.NCrossroadLayer");
            Type? button = TypeOf("STS2_Things.Map.NCrossroadButton");
            Type? road = layer?.GetNestedType("RoadVisual", AccessTools.all);
            if (layer?.GetField("_roadVisuals", AccessTools.all) is { } roads
                && layer.GetMethod("UpdateRoadPlacement", AccessTools.all) is { } place
                && road?.GetProperty("A") is { } a && road.GetProperty("B") is { } b
                && road.GetProperty("Button") is { } buttonOf && road.GetField("Dots") is { } dots
                && button?.GetField("_icon", AccessTools.all) is { } icon
                && button.GetField("_outline", AccessTools.all) is { } outline
                && button.GetField("_focused", AccessTools.all) is { } isPointedAt
                && button.GetProperty("IsOpenRoad") is { } isOpen
                && button.GetProperty("IsProposalActive") is { } isProposed
                && button.GetMethod("CenterIcon") is { } centerIcon
                && button.GetMethod("RefreshVisualState") is { } refresh)
            {
                _members = new Members(
                    roads, a, b, buttonOf, dots, icon, outline, isPointedAt, isOpen, isProposed, centerIcon);
                harmony.Patch(place, prefix: new HarmonyMethod(typeof(ThingsRoads), nameof(InsteadOfPlacing)));
                harmony.Patch(refresh, postfix: new HarmonyMethod(typeof(ThingsRoads), nameof(AfterRefresh)));
            }
        }

        /// <summary>The mod follows the places on the screen, but only ten times a second.</summary>
        private static bool InsteadOfPlacing() => !MapTable.IsLying;

        public static void Print(NMapScreen map)
        {
            if (_members == null || map.GetNodeOrNull(Layer) is not { } layer)
            {
                return;
            }
            Control paths = map.GetNode<Control>("TheMap/Paths");
            foreach (object road in (IEnumerable)_members.Roads.GetValue(layer)!)
            {
                NClickableControl button = (NClickableControl)_members.Button.GetValue(road)!;
                if (_members.Icon.GetValue(button) is not TextureRect icon
                    || MapTable.FlatMiddleOf((NMapPoint)_members.A.GetValue(road)!) is not { } start
                    || MapTable.FlatMiddleOf((NMapPoint)_members.B.GetValue(road)!) is not { } end)
                {
                    continue;
                }
                foreach (TextureRect dot in (IEnumerable)_members.Dots.GetValue(road)!)
                {
                    dot.Visible = false;
                }
                if (_members.Outline.GetValue(button) is TextureRect outline)
                {
                    outline.Visible = false;
                }
                button.Size = new Vector2(
                    Mathf.Max(button.Size.Y, start.DistanceTo(end) - PlaceRoom), button.Size.Y);
                _members.CenterIcon.Invoke(button, null);
                MapTable.Add(button, (start + end) / 2f);
                MapEmblems.PrintBetween(button, icon);
                // Roads that are open are ways like all others.
                if (!(bool)_members.IsOpen.GetValue(button)!)
                {
                    Ways.AddOrUpdate(button, MapPaths.AddClosed(paths, start, end));
                }
                AfterRefresh(button);
            }
        }

        private static void AfterRefresh(NClickableControl __instance)
        {
            bool isLit = (bool)_members!.IsPointedAt.GetValue(__instance)! || (bool)_members.IsProposed.GetValue(__instance)!;
            MapEmblems.ShowBetween(__instance, __instance.IsEnabled || (bool)_members.IsOpen.GetValue(__instance)!, isLit);
            if (Ways.TryGetValue(__instance, out IReadOnlyList<TextureRect>? way))
            {
                MapPaths.ShowClosed(way, __instance.IsEnabled);
            }
        }
    }
}
