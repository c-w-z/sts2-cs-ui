using System;
using Godot;

namespace CsUi;

/// <summary>A stone block on a disc on the table: the base of a creature, or the body of a <see cref="LyingVerb"/>.</summary>
internal sealed class StoneBlock
{
    /// <summary>The corners of the foot almost touch the rim of the disc.</summary>
    private const float DiscToFoot = 1.52f;
    private const float HeightToFoot = 0.2f;

    /// <summary>How wide the tile looks, in radii of the disc. The shader has the same part of the foot.</summary>
    public const float TilePart = 2f * 0.65f / DiscToFoot;

    // Room for the rings and the glow around the disc.
    private const float Margin = 40f;

    private static readonly StringName Origin = "origin";
    private static readonly StringName Size = "size";
    private static readonly StringName Footprint = "footprint";
    private static readonly StringName Height = "height";

    public ColorRect Node { get; }
    public ShaderMaterial Material { get; }

    // What the shader knows.
    private Vector2 _origin;
    private Vector2 _size;
    private Vector4 _footprint;
    private float _height;

    /// <summary>
    /// The point of the disc that is nearest to the player, on the stage. The block leans towards the side of the screen
    /// that it is on, so labels below it go under this point instead of under the middle of its top.
    /// </summary>
    public Vector2 Front { get; private set; }

    public StoneBlock(string name, Color color)
    {
        Material = new ShaderMaterial { Shader = Skin.StoneBlock };
        Material.SetShaderParameter("flat_color", color);
        Node = new ColorRect { Name = name, Material = Material, MouseFilter = Control.MouseFilterEnum.Ignore };
    }

    /// <summary>
    /// Places the block so that the middle of its top is at a stage position. Returns the area of the disc on the stage.
    /// The parent's origin is at <paramref name="parent"/> on the stage, or else at the corner of the disc.
    /// </summary>
    public Rect2 Place(Vector2 top, float radius, Vector2? parent)
    {
        float foot = radius / DiscToFoot;
        float height = foot * HeightToFoot;
        float depth = TableView.DepthAt(top.Y, height);
        float unit = depth / TableView.Focal;
        float x = top.X * unit;
        radius *= unit;

        float middle = TableView.RowAt(depth, 0f);
        float far = TableView.RowAt(depth + radius, 0f);
        float near = TableView.RowAt(depth - radius, 0f);
        float reach = radius / unit;
        Rect2 disc = new(top.X - reach, far, reach * 2f, near - far);
        Front = new Vector2(TableView.Towards(top.X, top.Y, near), near);
        Rect2 area = disc.Expand(new Vector2(top.X, middle - radius)).Grow(Margin);

        Node.Position = area.Position - (parent ?? disc.Position);
        Node.Size = area.Size;
        Set(Origin, ref _origin, area.Position);
        Set(Size, ref _size, area.Size);
        Set(Footprint, ref _footprint, new Vector4(x, depth, foot * unit, radius));
        Set(Height, ref _height, height);
        return disc;
    }

    private void Set<[MustBeVariant] T>(StringName parameter, ref T known, T value)
        where T : IEquatable<T>
    {
        if (!known.Equals(value))
        {
            known = value;
            Material.SetShaderParameter(parameter, Variant.From(value));
        }
    }
}
