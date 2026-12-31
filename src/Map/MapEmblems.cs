using System;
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
/// Places on the map, printed like the doors of the Mansus: the vanilla icon in blue ink on a disc of one pale color.
/// Places out of reach sink into the blue of the chart, the next ones shine in a pale light, and visited ones are ivory.
/// Vanilla keeps moving and scaling them.
/// </summary>
[HarmonyPatch]
internal static class MapEmblems
{
    private const float NormalRadius = 32f;
    private const float AncientRadius = 78f;
    private const float BossRadius = 166f;
    private const float SampleRadius = 21f;
    private const float BarRadius = 16f;
    private const float BetweenRadius = 23f;

    // How far the light around an emblem reaches.
    private const float Spill = 1.7f;

    private static readonly Shader EmblemShader = Skin.LoadShader("map_emblem");
    private static readonly Shader InkShader = Skin.LoadShader("map_ink");
    private static readonly ShaderMaterial Ring = new() { Shader = Skin.LoadShader("map_ring") };

    private static readonly Color BlueInk = new("18264a");
    private static readonly Color BossColor = new("e6b0cb");
    private static readonly Color AncientColor = new("badcff");
    private static readonly Color BetweenColor = new("dfe6e4");

    private static readonly Action<NBossMapPoint> RefreshBoss =
        AccessTools.MethodDelegate<Action<NBossMapPoint>>(AccessTools.Method(typeof(NBossMapPoint), "RefreshColorInstantly"));

    private static readonly ConditionalWeakTable<Control, Emblem> Emblems = new();

    private sealed record Emblem(ShaderMaterial Disc, ShaderMaterial? Ink)
    {
        public bool IsPointedAt { get; set; }

        /// <summary>Set where vanilla changes the icon.</summary>
        public TextureRect? Icon { get; init; }
    }

    // Vanilla uses this icon until the player knows what an unknown place was.
    private const string UnknownIcon = "map_unknown.tres";
    // The history has light shapes with a dark question mark for unknown places that were a fight, a shop or a treasure.
    private const string FoundIcon = "run_history/unknown_";
    private const float SignScale = 1.3f;
    private const float IconScale = 0.82f;

    private static Color ColorOf(MapPointType kind) => kind switch
    {
        MapPointType.Monster => new Color("e8dfb8"),
        MapPointType.Elite => new Color("e2a3ea"),
        MapPointType.RestSite => new Color("f6a593"),
        MapPointType.Shop => new Color("8fdfc4"),
        MapPointType.Treasure => new Color("86cdf0"),
        MapPointType.Boss => BossColor,
        MapPointType.Ancient => AncientColor,
        _ => new Color("f4de83"),
    };

    /// <summary>An emblem in the legend.</summary>
    public static void PrintSample(TextureRect icon, MapPointType kind)
    {
        ShaderMaterial ink = MakeInk(icon.Size);
        PrintSign(ink, icon.Texture, 0.72f);
        icon.Material = ink;
        AddDisc(icon, icon.Size / 2f, SampleRadius, ColorOf(kind)).SetShaderParameter("state", 1);
    }

    /// <summary>An emblem of the short map on the top bar.</summary>
    public static void PrintOnBar(TextureRect icon, MapPointType kind)
    {
        bool isLarge = kind is MapPointType.Boss or MapPointType.Ancient;
        ShaderMaterial ink = MakeInk(icon.Size);
        PrintSign(ink, icon.Texture, isLarge ? 0.44f : 0.5f);
        icon.Material = ink;
        AddDisc(icon, icon.Size / 2f, BarRadius, ColorOf(kind)).SetShaderParameter("state", 1);
    }

    /// <summary>The question mark is a light sign on a dark disc, and would be a dark disc on a pale one.</summary>
    private static void PrintSign(ShaderMaterial ink, Texture2D? icon, float scale)
    {
        bool isSign = icon?.ResourcePath.EndsWith(UnknownIcon) == true;
        ink.SetShaderParameter("is_sign", isSign);
        ink.SetShaderParameter("is_shape", icon?.ResourcePath.Contains(FoundIcon) == true);
        ink.SetShaderParameter("inset", isSign ? scale * SignScale : scale);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NNormalMapPoint), nameof(NNormalMapPoint._Ready))]
    private static void BeforeNormal(NNormalMapPoint __instance)
    {
        TextureRect icon = __instance.GetNode<TextureRect>("%Icon");
        icon.PivotOffset = icon.Size / 2f;
        icon.GetNode<CanvasItem>("%Outline").Visible = false;
        ShaderMaterial ink = MakeInk(icon.Size);
        icon.Material = ink;
        ShaderMaterial disc = AddDisc(icon, icon.Size / 2f, NormalRadius, ColorOf(__instance.Point.PointType));
        MapCoord place = __instance.Point.coord;
        disc.SetShaderParameter("seed", (float)(place.col * 5 + place.row * 3));
        Emblems.AddOrUpdate(__instance, new Emblem(disc, ink) { Icon = icon });
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NAncientMapPoint), nameof(NAncientMapPoint._Ready))]
    private static void BeforeAncient(NAncientMapPoint __instance)
    {
        TextureRect icon = __instance.GetNode<TextureRect>("Icon");
        icon.PivotOffset = icon.Size / 2f;
        icon.GetNode<CanvasItem>("Outline").Visible = false;
        ShaderMaterial ink = MakeInk(icon.Size);
        ink.SetShaderParameter("inset", 0.62f);
        ink.SetShaderParameter("bare", 2f);
        icon.Material = ink;
        ShaderMaterial disc = AddDisc(icon, icon.Size / 2f, AncientRadius, AncientColor);
        Emblems.AddOrUpdate(__instance, new Emblem(disc, ink));
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NBossMapPoint), nameof(NBossMapPoint._Ready))]
    private static void BeforeBoss(NBossMapPoint __instance)
    {
        Node2D picture = __instance.GetNode<Node2D>("%SpriteContainer");
        ShaderMaterial disc = AddDisc(picture, Vector2.Zero, BossRadius, BossColor);
        picture.MoveChild(picture.GetNode("CsUiEmblem"), 0);
        Emblems.AddOrUpdate(__instance, new Emblem(disc, null));
        Filters.Follow(__instance, () => RefreshBoss(__instance));
    }

    /// <summary>Something that another mod put between two places. It is smaller than they are.</summary>
    public static void PrintBetween(Control thing, TextureRect icon)
    {
        ShaderMaterial ink = MakeInk(icon.Size);
        icon.Material = ink;
        Emblems.AddOrUpdate(thing, new Emblem(AddDisc(icon, icon.Size / 2f, BetweenRadius, BetweenColor), ink));
    }

    public static void ShowBetween(Control thing, bool isOpen, bool isLit)
    {
        if (Emblems.TryGetValue(thing, out Emblem? emblem))
        {
            emblem.Disc.SetShaderParameter("state", isOpen ? 1 : 0);
            emblem.Disc.SetShaderParameter("lamp", isLit ? 1f : isOpen ? 0.6f : 0f);
        }
    }

    private static ShaderMaterial MakeInk(Vector2 size)
    {
        ShaderMaterial ink = Skin.MakeFilter(InkShader, PictureKind.Map);
        ink.SetShaderParameter("middle", size / 2f);
        return ink;
    }

    private static ShaderMaterial AddDisc(Node picture, Vector2 middle, float radius, Color color)
    {
        float size = radius * 2f * Spill;
        ShaderMaterial material = new() { Shader = EmblemShader };
        material.SetShaderParameter("flat_color", color);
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

    /// <summary>Lets places bend with the sheet at the far edge of the table. Vanilla's pictures of bosses cannot.</summary>
    public static void SetView(Control point, Vector2 view)
    {
        Ring.SetShaderParameter("view", view);
        if (point is not NBossMapPoint && Emblems.TryGetValue(point, out Emblem? emblem))
        {
            emblem.Disc.SetShaderParameter("view", view);
            emblem.Ink?.SetShaderParameter("view", view);
        }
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
        emblem.Ink?.SetShaderParameter("strength", state == 0 ? 0.88f : 1f);
        if (emblem.Icon is { } icon)
        {
            PrintSign(emblem.Ink!, icon.Texture, IconScale);
        }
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
        if (!Filters.IsOn(PictureKind.Boss))
        {
            return;
        }
        Color paper = __instance.State == MapPointState.Untravelable ? BossColor.Lerp(new Color("456e8c"), 0.3f) : BossColor;
        if (____usesSpine)
        {
            ____material.SetShaderParameter("black_layer_color", BlueInk);
            ____material.SetShaderParameter("map_color", paper);
        }
        else
        {
            ____placeholderImage.SelfModulate = BlueInk;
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
