using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace CsUi;

/// <summary>
/// The perspective of the table. Matches table_view.gdshaderinc, which explains the units: stage positions are pixels
/// from the center of the screen, depth and height are measured on the table.
/// </summary>
internal static class TableView
{
    public const float Focal = 1400f;

    private const float Horizon = -300f;
    private const float Camera = 500f;
    private const float Convergence = 0.0003f;

    public static float DepthAt(float y, float height) => Focal * (Camera - height) / (y - Horizon);

    public static float RowAt(float depth, float height) => Horizon + Focal * (Camera - height) / depth;

    /// <summary>How far something that leans on the table shears sideways per pixel of its height.</summary>
    public static float ShearAt(float x) => x * Convergence;
}

/// <summary>A stone block on the table: the base of a creature or the energy counter.</summary>
internal sealed class StoneBlock
{
    // Wide creatures get a wide block instead of one that reaches into the hand.
    private const float MaxHalfDepth = 112f;
    private const float Ring = 1.45f;
    private const float Margin = 24f;

    // Blocks far from the middle would show mostly their side, so they turn towards the player a little.
    private const float Lean = 0.35f;

    private static readonly StringName Origin = "origin";
    private static readonly StringName Size = "size";
    private static readonly StringName Footprint = "footprint";

    private readonly float _height;

    public ColorRect Node { get; }
    public ShaderMaterial Material { get; }

    public StoneBlock(string name, float height, Color color)
    {
        _height = height;
        Material = new ShaderMaterial { Shader = Skin.StoneBlock };
        Material.SetShaderParameter("height", height);
        Material.SetShaderParameter("flat_color", color);
        Node = new ColorRect { Name = name, Material = Material, MouseFilter = Control.MouseFilterEnum.Ignore };
    }

    /// <summary>
    /// Places the block so that the middle of its top is at a stage position. Returns the front of the block, which is
    /// the one face that perspective leaves rectangular. The parent's origin is at <paramref name="parent"/> on the stage.
    /// </summary>
    public Rect2 Place(Vector2 top, float halfWidth, Vector2 parent)
    {
        float depth = TableView.DepthAt(top.Y, _height);
        float unit = depth / TableView.Focal;
        float x = top.X * Lean * unit;
        Vector2 turn = new(top.X * (1f - Lean), 0f);
        float halfX = halfWidth * unit;
        float halfDepth = Mathf.Min(halfX, MaxHalfDepth);

        float near = TableView.Focal / (depth - halfDepth * Ring);
        float reach = halfX * Ring;
        float upper = Mathf.Min(
            TableView.RowAt(depth + halfDepth * Ring, 0f),
            TableView.RowAt(depth + halfDepth, _height));
        Rect2 area = new Rect2(
            new Vector2(Mathf.Min((x - reach) * near, (x - reach) * unit), upper),
            Vector2.Zero)
            .Expand(new Vector2((x - reach) * near, upper))
            .Expand(new Vector2((x + reach) * near, TableView.RowAt(depth - halfDepth * Ring, 0f)))
            .Expand(new Vector2((x - reach) / unit, upper))
            .Expand(new Vector2((x + reach) / unit, upper))
            .Grow(Margin);

        Node.Position = area.Position + turn - parent;
        Node.Size = area.Size;
        Material.SetShaderParameter(Origin, area.Position);
        Material.SetShaderParameter(Size, area.Size);
        Material.SetShaderParameter(Footprint, new Vector4(x, depth, halfX, halfDepth));

        float front = TableView.Focal / (depth - halfDepth);
        return new Rect2(
            (x - halfX) * front + turn.X,
            TableView.RowAt(depth - halfDepth, _height),
            halfX * 2f * front,
            _height * front);
    }
}

/// <summary>
/// Shears cards that lean on the table. Only the drawing changes: positions, hitboxes and the vanilla tweens stay as
/// they are. Cards stand upright again in the first frame that nobody asks for a shear.
/// </summary>
internal static class CardTilt
{
    private static readonly List<NCard> Tilted = new();
    private static readonly List<NCard> Wanted = new();

    public static void Lean(NCard? card, float shear)
    {
        if (card == null || !card.IsNodeReady())
        {
            return;
        }
        Wanted.Add(card);
        Draw(card.Body, shear);
    }

    /// <summary>Shears around the row that is <paramref name="pivot"/> pixels below the top of the control.</summary>
    public static void Draw(Control control, float shear, float pivot = 0f) =>
        RenderingServer.CanvasItemSetTransform(
            control.GetCanvasItem(),
            control.GetTransform() * new Transform2D(Vector2.Right, new Vector2(shear, 1f), new Vector2(-shear * pivot, 0f)));

    public static void EndFrame()
    {
        foreach (NCard card in Tilted)
        {
            if (!Wanted.Contains(card) && GodotObject.IsInstanceValid(card))
            {
                Draw(card.Body, 0f);
            }
        }
        Tilted.Clear();
        Tilted.AddRange(Wanted);
        Wanted.Clear();
    }
}
