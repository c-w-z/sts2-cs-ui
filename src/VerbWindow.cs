using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace CsUi;

/// <summary>
/// The window of a verb, standing upright in front of the player: a title bar with a lit line, a body and a dark foot.
/// </summary>
internal static class VerbWindow
{
    /// <summary>Matches verb_window.gdshader.</summary>
    private enum Kind
    {
        Window,
        TitleStrip,
        Chart,
    }

    public const float TitleHeight = 62f;

    private const float TileSize = 68f;
    private const float IconShare = 0.74f;
    private static readonly Vector2 TilePosition = new(-16f, -14f);
    private static readonly Color TitleColor = new("9fdfe2");
    private static readonly Shader Window = Skin.LoadShader("verb_window");

    /// <summary>Lays a window behind the other children of a control and fills the control with it.</summary>
    public static ColorRect Open(Control parent, float title = TitleHeight, float foot = 0f)
    {
        ColorRect window = new()
        {
            Name = "CsUiWindow",
            Material = MakeMaterial(title, foot, lineStart: 20f, Kind.Window),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        window.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        parent.AddChild(window);
        parent.MoveChild(window, 0);
        return window;
    }

    /// <summary>The material of a title bar without a window below it, for a ColorRect of any size.</summary>
    public static ShaderMaterial MakeTitleStrip() => MakeMaterial(0f, 0f, lineStart: 14f, Kind.TitleStrip);

    /// <summary>A faint star chart in the middle of a control, behind its other children.</summary>
    public static void EngraveChart(Control parent, float size)
    {
        ColorRect chart = new()
        {
            Material = MakeMaterial(0f, 0f, 0f, Kind.Chart),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        parent.AddChild(chart);
        parent.MoveChild(chart, 0);
        chart.SetAnchorsPreset(Control.LayoutPreset.Center);
        chart.OffsetLeft = chart.OffsetTop = -size / 2f;
        chart.OffsetRight = chart.OffsetBottom = size / 2f;
    }

    /// <summary>Hangs the tile of the verb over the upper left corner of a window.</summary>
    public static void HangTile(ColorRect window, Texture2D icon, Color color)
    {
        ColorRect tile = Aspects.MakeTile(TileSize);
        tile.Position = TilePosition;
        TextureRect print = new()
        {
            Texture = icon,
            Material = SmallCard.IconPrint(color),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = tile.Size * IconShare,
            Position = tile.Size * (1f - IconShare) / 2f,
        };
        tile.AddChild(print);
        window.AddChild(tile);
        Aspects.Print(tile, print, color, Aspects.Pattern.Rays);
        ((ShaderMaterial)window.Material).SetShaderParameter("line_start", TilePosition.X + TileSize + 6f);
    }

    /// <summary>The bold, pale title on dark ground.</summary>
    public static void PrintTitle(Label title)
    {
        Paper.PrintTitle(title, TitleColor);
        title.AddThemeColorOverride("font_outline_color", Skin.Ink);
        title.AddThemeConstantOverride("outline_size", 6);
        title.VerticalAlignment = VerticalAlignment.Center;
    }

    private static ShaderMaterial MakeMaterial(float title, float foot, float lineStart, Kind kind)
    {
        ShaderMaterial material = new() { Shader = Window };
        material.SetShaderParameter("title", title);
        material.SetShaderParameter("foot", foot);
        material.SetShaderParameter("line_start", lineStart);
        material.SetShaderParameter("kind", (int)kind);
        return material;
    }
}

/// <summary>The title that many screens show above a choice, as the title bar of a verb's window.</summary>
[HarmonyPatch(typeof(NCommonBanner), nameof(NCommonBanner._Ready))]
internal static class BannerPatch
{
    private const float Top = 32f;
    private static readonly Vector2 Size = new(600f, 68f);

    private static void Prefix(NCommonBanner __instance)
    {
        Control banner = __instance;
        banner.SelfModulate = Colors.Transparent;
        ColorRect strip = new()
        {
            Material = VerbWindow.MakeTitleStrip(),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        banner.AddChild(strip);
        banner.MoveChild(strip, 0);
        Label label = banner.GetNode<Label>("%Label");
        VerbWindow.PrintTitle(label);
        Place(strip, Size.X, Size.Y);
        Place(label, Size.X - 48f, Size.Y - 8f);
    }

    private static void Place(Control control, float width, float height)
    {
        control.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        control.OffsetLeft = -width / 2f;
        control.OffsetRight = width / 2f;
        control.OffsetTop = Top;
        control.OffsetBottom = Top + height;
    }
}
