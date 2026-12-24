using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Nodes.Screens;

namespace CsUi;

/// <summary>What the bestiary, the statistics and the run history are put together from.</summary>
[HarmonyPatch]
internal static class RecordParts
{
    /// <summary>The kind of the tile over the corner of a window, see desk_window.gdshader.</summary>
    public const int BookGlyph = 1;

    private const float IconShare = 0.78f;

    /// <summary>
    /// A layer behind the other children of a container. The container stretches the layer over its content, so what lies
    /// in the layer can reach out of it on all sides.
    /// </summary>
    public static Control AddLayer(Control container)
    {
        Control layer = new() { Name = "CsUiLayer", MouseFilter = Control.MouseFilterEnum.Ignore };
        container.AddChild(layer);
        container.MoveChild(layer, 0);
        return layer;
    }

    /// <summary>Fills a control with something that reaches out of it.</summary>
    public static void Spread(Control parent, Control child, float left, float top, float right, float bottom)
    {
        parent.AddChild(child);
        child.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        child.OffsetLeft = -left;
        child.OffsetTop = -top;
        child.OffsetRight = right;
        child.OffsetBottom = bottom;
    }

    /// <summary>A bold title of our own, for a window that has none in vanilla.</summary>
    public static Label MakeTitle(string text, int fontSize, Rect2 rect)
    {
        Label title = new()
        {
            Name = "CsUiTitle",
            Text = text,
            Position = rect.Position,
            Size = rect.Size,
            ClipText = true,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        title.AddThemeFontOverride("font", PreloadManager.Cache.GetAsset<Font>(WareCard.FontPath));
        title.AddThemeFontSizeOverride("font_size", fontSize);
        VerbWindow.PrintTitle(title);
        return title;
    }

    /// <summary>An aspect with an icon on it.</summary>
    public static ColorRect MakeAspect(Texture2D? icon, float size, Color color, Aspects.Pattern pattern)
    {
        ColorRect tile = Aspects.MakeTile(size);
        TextureRect print = new()
        {
            Name = "Icon",
            Texture = icon,
            Material = SmallCard.IconPrint(color),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = tile.Size * IconShare,
            Position = tile.Size * (1f - IconShare) / 2f,
        };
        tile.AddChild(print);
        Aspects.Print(tile, print, color, pattern);
        return tile;
    }

    /// <summary>A pill without color, because this button does nothing yet. Vanilla crosses it out in red instead.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NShareButton), nameof(NShareButton._Ready))]
    private static void BeforeShare(NShareButton __instance)
    {
        TextureRect image = __instance.GetNode<TextureRect>("%ButtonImage");
        image.Modulate = Colors.White;
        image.GetNode<CanvasItem>("Shadow").Visible = false;
        PaperButton.Print(image, new Rect2(0f, 2f, 180f, 60f));
        ShaderMaterial pill = (ShaderMaterial)image.Material;
        pill.SetShaderParameter("s", 0f);
        pill.SetShaderParameter(PaperWidgets.V, 0.5f);
        __instance.GetNode<CanvasItem>("%LabelContainer").Modulate = Colors.White with { A = 0.7f };
        __instance.GetNode<CanvasItem>("LabelContainer/HBoxContainer/Icon").SelfModulate = Skin.Ink;
        Paper.PrintTitle(__instance.GetNode<Label>("%Label"), Skin.Ink);
        if (__instance.GetNodeOrNull<CanvasItem>("TextureRect") is { } cross)
        {
            cross.Visible = false;
        }
    }
}
