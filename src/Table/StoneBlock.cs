using Godot;

namespace CsUi;

/// <summary>A stone block on a disc on the table: the base of a creature, a pile of cards or an option of the rest site.</summary>
internal sealed class StoneBlock
{
    /// <summary>The corners of the foot almost touch the rim of the disc.</summary>
    private const float DiscToFoot = 1.52f;
    private const float HeightToFoot = 0.2f;

    // Room for the rings and the glow around the disc.
    private const float Margin = 40f;

    private static readonly StringName Origin = "origin";
    private static readonly StringName Size = "size";
    private static readonly StringName Footprint = "footprint";
    private static readonly StringName Height = "height";

    public ColorRect Node { get; }
    public ShaderMaterial Material { get; }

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
    /// The parent's origin is at <paramref name="parent"/> on the stage.
    /// </summary>
    public Rect2 Place(Vector2 top, float radius, Vector2 parent)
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

        Node.Position = area.Position - parent;
        Node.Size = area.Size;
        Material.SetShaderParameter(Origin, area.Position);
        Material.SetShaderParameter(Size, area.Size);
        Material.SetShaderParameter(Footprint, new Vector4(x, depth, foot * unit, radius));
        Material.SetShaderParameter(Height, height);
        return disc;
    }
}
