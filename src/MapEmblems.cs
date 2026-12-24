using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace CsUi;

/// <summary>
/// Places on the map as round emblems, like the doors of the Mansus: the vanilla icon in ink on a disc of one flat color.
/// Places out of reach sink into the blue of the chart, the next ones shine in a pale light, and visited ones are ivory.
/// Vanilla keeps moving and scaling them.
/// </summary>
[HarmonyPatch]
internal static class MapEmblems
{
    /// <summary>Matches map_emblem.gdshader.</summary>
    private enum Pattern
    {
        Plain,
        Rays,
        Dots,
        Sun,
    }

    private const float NormalRadius = 32f;
    private const float AncientRadius = 78f;
    private const float BossRadius = 166f;
    private const float SampleRadius = 21f;
    private const float BarRadius = 16f;

    // How far the light around an emblem reaches.
    private const float Spill = 1.7f;

    private static readonly Shader EmblemShader = Skin.LoadShader("map_emblem");
    private static readonly Shader InkShader = Skin.LoadShader("map_ink");
    private static readonly ShaderMaterial Ring = new() { Shader = Skin.LoadShader("map_ring") };

    private static readonly Color BossColor = new("f08aa0");
    private static readonly Color AncientColor = new("9fe0c0");

    private static readonly ConditionalWeakTable<NMapPoint, Emblem> Emblems = new();

    private sealed record Emblem(ShaderMaterial Disc, ShaderMaterial? Ink)
    {
        public bool IsPointedAt { get; set; }
    }

    private static (Color Color, Pattern Pattern) LooksOf(MapPointType kind) => kind switch
    {
        MapPointType.Monster => (new Color("d3c49b"), Pattern.Plain),
        MapPointType.Elite => (new Color("e25fc4"), Pattern.Rays),
        MapPointType.RestSite => (new Color("f4705c"), Pattern.Plain),
        MapPointType.Shop => (new Color("52cf94"), Pattern.Dots),
        MapPointType.Treasure => (new Color("7ccdf2"), Pattern.Dots),
        _ => (new Color("ecc92f"), Pattern.Plain),
    };

    /// <summary>An emblem in the legend.</summary>
    public static void PrintSample(TextureRect icon, MapPointType kind)
    {
        icon.Material = MakeInk(icon.Size, 0.72f);
        (Color color, Pattern pattern) = LooksOf(kind);
        ShaderMaterial disc = AddDisc(icon, icon.Size / 2f, SampleRadius, color, pattern);
        disc.SetShaderParameter("state", 1);
    }

    /// <summary>An emblem of the short map on the top bar.</summary>
    public static void PrintOnBar(TextureRect icon, MapPointType kind)
    {
        bool isLarge = kind is MapPointType.Boss or MapPointType.Ancient;
        (Color color, Pattern pattern) = kind switch
        {
            MapPointType.Boss => (BossColor, Pattern.Plain),
            MapPointType.Ancient => (AncientColor, Pattern.Plain),
            _ => LooksOf(kind),
        };
        icon.Material = MakeInk(icon.Size, isLarge ? 0.44f : 0.5f);
        AddDisc(icon, icon.Size / 2f, BarRadius, color, pattern).SetShaderParameter("state", 1);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NNormalMapPoint), nameof(NNormalMapPoint._Ready))]
    private static void BeforeNormal(NNormalMapPoint __instance)
    {
        TextureRect icon = __instance.GetNode<TextureRect>("%Icon");
        icon.PivotOffset = icon.Size / 2f;
        icon.GetNode<CanvasItem>("%Outline").Visible = false;
        ShaderMaterial ink = MakeInk(icon.Size, 0.82f);
        icon.Material = ink;
        (Color color, Pattern pattern) = LooksOf(__instance.Point.PointType);
        Emblems.AddOrUpdate(__instance, new Emblem(AddDisc(icon, icon.Size / 2f, NormalRadius, color, pattern), ink));
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NAncientMapPoint), nameof(NAncientMapPoint._Ready))]
    private static void BeforeAncient(NAncientMapPoint __instance)
    {
        TextureRect icon = __instance.GetNode<TextureRect>("Icon");
        icon.PivotOffset = icon.Size / 2f;
        icon.GetNode<CanvasItem>("Outline").Visible = false;
        ShaderMaterial ink = MakeInk(icon.Size, 0.62f);
        ink.SetShaderParameter("bare", 2f);
        icon.Material = ink;
        ShaderMaterial disc = AddDisc(icon, icon.Size / 2f, AncientRadius, AncientColor, Pattern.Sun);
        Emblems.AddOrUpdate(__instance, new Emblem(disc, ink));
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NBossMapPoint), nameof(NBossMapPoint._Ready))]
    private static void BeforeBoss(NBossMapPoint __instance)
    {
        Node2D picture = __instance.GetNode<Node2D>("%SpriteContainer");
        ShaderMaterial disc = AddDisc(picture, Vector2.Zero, BossRadius, BossColor, Pattern.Sun);
        picture.MoveChild(picture.GetNode("CsUiEmblem"), 0);
        Emblems.AddOrUpdate(__instance, new Emblem(disc, null));
    }

    private static ShaderMaterial MakeInk(Vector2 size, float inset)
    {
        ShaderMaterial ink = new() { Shader = InkShader };
        ink.SetShaderParameter("middle", size / 2f);
        ink.SetShaderParameter("inset", inset);
        return ink;
    }

    private static ShaderMaterial AddDisc(Node picture, Vector2 middle, float radius, Color color, Pattern pattern)
    {
        float size = radius * 2f * Spill;
        ShaderMaterial material = new() { Shader = EmblemShader };
        material.SetShaderParameter("flat_color", color);
        material.SetShaderParameter("pattern", (int)pattern);
        material.SetShaderParameter("radius", radius);
        material.SetShaderParameter("size", size);
        picture.AddChild(new ColorRect
        {
            Name = "CsUiEmblem",
            Material = material,
            ShowBehindParent = true,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = middle - Vector2.One * size / 2f,
            Size = Vector2.One * size,
        });
        return material;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapPoint), nameof(NMapPoint.RefreshVisualsInstantly))]
    private static void AfterRefresh(NMapPoint __instance) => Refresh(__instance);

    private static void Refresh(NMapPoint point)
    {
        if (!Emblems.TryGetValue(point, out Emblem? emblem))
        {
            return;
        }
        int state = point.State switch
        {
            MapPointState.Travelable => 1,
            MapPointState.Traveled => 2,
            _ => 0,
        };
        emblem.Disc.SetShaderParameter("state", state);
        emblem.Disc.SetShaderParameter("lamp", emblem.IsPointedAt ? 1f : point.IsEnabled ? 0.6f : 0f);
        emblem.Ink?.SetShaderParameter("strength", state == 0 ? 0.8f : 1f);
    }

    /// <summary>Vanilla makes icons out of reach half transparent, but the emblem already shows it.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NNormalMapPoint), "UntravelableColor", MethodType.Getter)]
    private static void AfterUntravelableColor(ref Color __result) => __result = Colors.White;

    public static void PointAt(NMapPoint point, bool isPointedAt)
    {
        if (Emblems.TryGetValue(point, out Emblem? emblem) && emblem.IsPointedAt != isPointedAt)
        {
            emblem.IsPointedAt = isPointedAt;
            Refresh(point);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBossMapPoint), "RefreshColorInstantly")]
    private static void AfterBossColor(
        NBossMapPoint __instance,
        bool ____usesSpine,
        ShaderMaterial ____material,
        TextureRect ____placeholderImage,
        TextureRect ____placeholderOutline)
    {
        Color paper = __instance.State == MapPointState.Untravelable ? BossColor.Lerp(new Color("1f3d5c"), 0.52f) : BossColor;
        if (____usesSpine)
        {
            ____material.SetShaderParameter("black_layer_color", Skin.Ink);
            ____material.SetShaderParameter("map_color", paper);
        }
        else
        {
            ____placeholderImage.SelfModulate = Skin.Ink;
            ____placeholderOutline.SelfModulate = paper;
        }
    }

    /// <summary>The brush stroke around a visited place becomes a ring of light. Its animation stays.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMapCircleVfx), nameof(NMapCircleVfx._Ready))]
    private static void AfterCircle(NMapCircleVfx __instance, TextureRect ____image)
    {
        ____image.Visible = false;
        ColorRect ring = new() { Material = Ring, MouseFilter = Control.MouseFilterEnum.Ignore };
        __instance.AddChild(ring);
        ring.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }
}

/// <summary>Lights the emblems that the player points at. The legend also points at all places of its kind.</summary>
[HarmonyPatch]
internal static class MapPointedAt
{
    private static IEnumerable<MethodBase> TargetMethods() =>
    [
        AccessTools.Method(typeof(NNormalMapPoint), "AnimHover"),
        AccessTools.Method(typeof(NAncientMapPoint), "AnimHover"),
        AccessTools.Method(typeof(NBossMapPoint), "OnFocus"),
    ];

    private static void Postfix(NMapPoint __instance) => MapEmblems.PointAt(__instance, true);
}

[HarmonyPatch]
internal static class MapNotPointedAt
{
    private static IEnumerable<MethodBase> TargetMethods() =>
    [
        AccessTools.Method(typeof(NNormalMapPoint), "AnimUnhover"),
        AccessTools.Method(typeof(NAncientMapPoint), "AnimUnhover"),
        AccessTools.Method(typeof(NBossMapPoint), "OnUnfocus"),
    ];

    private static void Postfix(NMapPoint __instance) => MapEmblems.PointAt(__instance, false);
}
