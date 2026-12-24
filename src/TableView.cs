using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace CsUi;

/// <summary>
/// The one angle that everything on the table is seen at. Matches table_view.gdshaderinc, which explains the units:
/// stage positions are pixels from the center of the screen, depth and height are measured on the table.
/// </summary>
internal static class TableView
{
    public const float Focal = 6176f;

    private const float Horizon = -4000f;
    private const float Camera = 4200f;

    private static float _pan;

    /// <summary>How far the table is moved to the left, in its units.</summary>
    public static float Pan
    {
        get => _pan;
        set
        {
            if (_pan != value)
            {
                _pan = value;
                Skin.SetPan(value);
            }
        }
    }

    /// <summary>How far something on the table is moved sideways on the screen, at a stage row.</summary>
    public static float PanAt(float row) => -_pan / UnitAt(row);

    /// <summary>One pixel on the screen in units of the table, at a stage row.</summary>
    public static float UnitAt(float row) => DepthAt(row, 0f) / Focal;

    public static float DepthAt(float y, float height) => Focal * (Camera - height) / (y - Horizon);

    public static float RowAt(float depth, float height) => Horizon + Focal * (Camera - height) / depth;

    /// <summary>How tall something that lies on the table looks compared to its width, at a stage row.</summary>
    public static float FlatnessAt(float y) => (y - Horizon) / Focal;

    /// <summary>The scale of something that lies on the table at a stage row.</summary>
    public static Vector2 Lying(float scale, float y) => new(scale, scale * FlatnessAt(y));

    /// <summary>How far the sides of something on the table lean per pixel of height on the screen.</summary>
    public static float ShearAt(Vector2 at) => at.X / (at.Y - Horizon);

    /// <summary>Follows a line on the table that runs away from the player, from one stage row to another.</summary>
    public static float Towards(float x, float fromRow, float toRow) => x * (toRow - Horizon) / (fromRow - Horizon);

    /// <summary>A position in the viewport of a node, in stage pixels.</summary>
    public static Vector2 ToStage(CanvasItem node, Vector2 position) => position - node.GetViewportRect().Size / 2f;

    /// <summary>
    /// Shears a control around the row that is <paramref name="pivot"/> below its top, by an amount in screen pixels.
    /// Only the drawing changes, and only until Godot next updates the control's transform.
    /// </summary>
    public static void Shear(Control control, float shear, float pivot)
    {
        Vector2 scale = control.GetGlobalTransform().Scale;
        float local = shear * scale.Y / Mathf.Max(scale.X, 0.001f);
        RenderingServer.CanvasItemSetTransform(
            control.GetCanvasItem(),
            control.GetTransform() * new Transform2D(Vector2.Right, new Vector2(local, 1f), new Vector2(-local * pivot, 0f)));
    }

    /// <summary>Shears a control that lies on the table around its middle, by the amount that fits its place.</summary>
    public static void ShearInPlace(Control control)
    {
        Vector2 middle = control.GetGlobalTransform() * (control.Size / 2f);
        Shear(control, ShearAt(ToStage(control, middle)), control.Size.Y / 2f);
    }
}

/// <summary>A stone block on a disc on the table: the base of a creature or the energy counter.</summary>
internal sealed class StoneBlock
{
    /// <summary>The corners of the foot almost touch the rim of the disc.</summary>
    private const float DiscToFoot = 1.52f;
    private const float HeightToFoot = 0.2f;

    // Room for the rings, the beads and the glow around the disc.
    private const float Margin = 40f;

    private static readonly StringName Origin = "origin";
    private static readonly StringName Size = "size";
    private static readonly StringName Footprint = "footprint";
    private static readonly StringName Height = "height";

    public ColorRect Node { get; }
    public ShaderMaterial Material { get; }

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

/// <summary>
/// Shears cards that lie on the table. Positions, hitboxes and the vanilla tweens stay as they are. Cards straighten
/// and get their full face back in the first frame that nobody asks for a shear.
/// </summary>
internal static class CardTilt
{
    private static readonly List<NCard> Tilted = new();
    private static readonly List<NCard> Wanted = new();

    public static void Lean(NCard? card, float shear, bool isSmall = false)
    {
        if (card == null || !card.IsNodeReady())
        {
            return;
        }
        Wanted.Add(card);
        CardPatches.SetSmall(card, isSmall);
        TableView.Shear(card.Body, shear, 0f);
    }

    /// <summary>For cards that go back to the pool, which must not be touched afterwards.</summary>
    public static void Forget(NCard card)
    {
        CardPatches.SetSmall(card, false);
        TableView.Shear(card.Body, 0f, 0f);
        Tilted.Remove(card);
        Wanted.Remove(card);
    }

    public static void EndFrame()
    {
        foreach (NCard card in Tilted)
        {
            if (Wanted.Contains(card))
            {
                continue;
            }
            CardPatches.SetSmall(card, false);
            if (GodotObject.IsInstanceValid(card))
            {
                TableView.Shear(card.Body, 0f, 0f);
            }
        }
        Tilted.Clear();
        Tilted.AddRange(Wanted);
        Wanted.Clear();
    }
}
