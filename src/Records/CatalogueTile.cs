using Godot;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace CsUi;

/// <summary>Tiles with a drawn glyph, for the groups of a collection and for filters that are on or off.</summary>
internal static class CatalogueTile
{
    /// <summary>Matches catalogue_tile.gdshader.</summary>
    public enum Glyph
    {
        None,
        Gate,
        Ring,
        Diamond,
        Star,
        Coin,
        Eye,
        Moon,
        Dots,
        Blades,
        Shield,
        BurningStar,
    }

    public static readonly Color Common = new("b9b39a");
    public static readonly Color Uncommon = new("18c1d0");
    public static readonly Color Rare = new("e2cb1c");
    public static readonly Color Other = new("d765c0");

    private static readonly StringName Lit = "lit";
    private static readonly StringName Hover = "hover";
    private static readonly Shader Tile = Skin.LoadShader("catalogue_tile");

    public static ShaderMaterial MakeMaterial(Glyph glyph, Color color, float size)
    {
        ShaderMaterial material = new() { Shader = Tile };
        material.SetShaderParameter("flat_color", color);
        material.SetShaderParameter("border", NCardHighlight.playableColor);
        material.SetShaderParameter("glyph", (int)glyph);
        material.SetShaderParameter("size", size);
        return material;
    }

    public static ColorRect Make(Glyph glyph, Color color, float size) => new()
    {
        Name = "CsUiTile",
        Material = MakeMaterial(glyph, color, size),
        MouseFilter = Control.MouseFilterEnum.Ignore,
        Size = Vector2.One * size,
    };

    public static void SetLit(CanvasItem tile, bool isLit) =>
        ((ShaderMaterial)tile.Material).SetShaderParameter(Lit, isLit ? 1f : 0f);

    public static void SetHovered(CanvasItem tile, bool isHovered) =>
        ((ShaderMaterial)tile.Material).SetShaderParameter(Hover, isHovered ? 1f : 0f);
}
