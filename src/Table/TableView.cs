using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;

namespace CsUi;

/// <summary>
/// The one angle that everything on the table is seen at. Matches table_view.gdshaderinc, which explains the units:
/// stage positions are pixels from the center of the screen, depth and height are measured on the table.
/// </summary>
internal static class TableView
{
    public const float Focal = 6176f;

    /// <summary>The row of the table's far edge.</summary>
    public const float FarEdge = -516f;

    /// <summary>The depth at the lower edge of a 16:9 screen.</summary>
    public const float NearDepth = 5713f;

    private const float Horizon = -4000f;
    private const float Camera = 4200f;

    // Things that are squeezed less than this do not lie on the table.
    private const float Upright = 0.85f;

    // Pixels. A picture of its own costs time, and nobody sees that the corners of a relic are closer to their true places.
    private const float LeastError = 0.75f;

    // How far the true sides of a thing can be from the parallel ones that it is drawn with, and room to read from.
    private const float Spill = 12f;
    private const float ClearMargin = 4f;

    public static readonly float FarEdgeDepth = DepthAt(FarEdge, 0f);

    private static readonly Shader Projection = Skin.LoadShader("lying_sheet");
    private static readonly Dictionary<Vector2, ShaderMaterial> Projections = new();
    private static readonly ConditionalWeakTable<Control, ShaderMaterial> Projected = new();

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

    /// <summary>How far the table is moved down on the screen, in pixels: <see cref="LookingUp"/>. Stage rows move along.</summary>
    public static float Drop { get; set; }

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

    /// <summary>Lays a node down with its origin at a stage position. Only nodes that are no controls keep the shear.</summary>
    public static Transform2D LyingAt(Vector2 at)
    {
        float flatness = FlatnessAt(at.Y);
        return new Transform2D(Vector2.Right, new Vector2(ShearAt(at) * flatness, flatness), at);
    }

    /// <summary>How far the sides of something on the table lean per pixel of height on the screen.</summary>
    public static float ShearAt(Vector2 at) => at.X / (at.Y - Horizon);

    /// <summary>Follows a line on the table that runs away from the player, from one stage row to another.</summary>
    public static float Towards(float x, float fromRow, float toRow) => x * (toRow - Horizon) / (fromRow - Horizon);

    /// <summary>How large something on the table looks at a stage row, compared to the far edge.</summary>
    public static float ScaleAt(float row) => Towards(1f, FarEdge, row);

    /// <summary>A position in the viewport of a node, in stage pixels.</summary>
    public static Vector2 ToStage(CanvasItem node, Vector2 position) => position - node.GetViewportRect().Size / 2f;

    /// <summary>
    /// Shears a control around the row that is <paramref name="pivot"/> below its top, by an amount in screen pixels.
    /// Only the drawing changes, and only until Godot next updates the control's transform. This is enough for labels and
    /// plates. Whatever has edges that are easy to see needs <see cref="Lay"/>.
    /// </summary>
    public static void Shear(Control control, float shear, float pivot)
    {
        Vector2 scale = control.GetGlobalTransform().Scale;
        float local = shear * scale.Y / Mathf.Max(scale.X, 0.001f);
        RenderingServer.CanvasItemSetTransform(
            control.GetCanvasItem(),
            control.GetTransform() * new Transform2D(Vector2.Right, new Vector2(local, 1f), new Vector2(-local * pivot, 0f)));
    }

    /// <summary>
    /// Draws a control and everything in it, also what other mods put there, as one picture in the view of the table. It
    /// needs the scale from <see cref="Lying"/>; with any other it stands upright. The area is the one of the thing in the
    /// control. Call it whenever Godot updates the control's transform. In the control nothing else can be a group that
    /// Godot draws as one picture.
    /// </summary>
    public static void Lay(Control control, Rect2 area, float shear)
    {
        Shear(control, shear, area.GetCenter().Y);
        Project(control, area, control.GetGlobalTransform().Scale);
    }

    /// <summary>Draws a control as usual again.</summary>
    public static void Stand(Control control)
    {
        Shear(control, 0f, 0f);
        Project(control, default, Vector2.One);
    }

    private static void Project(Control control, Rect2 area, Vector2 scale)
    {
        bool isProjected = Projected.TryGetValue(control, out ShaderMaterial? known);
        // How far a shear puts the corners from their true places: half of the width, by how much closer the near side is.
        Vector2 half = area.Size / 2f * scale.X;
        float error = half.X * half.Y / Focal;
        if (scale.Y >= scale.X * Upright || error < LeastError)
        {
            if (isProjected)
            {
                Projected.Remove(control);
                RenderingServer.CanvasItemSetCanvasGroupMode(control.GetCanvasItem(), RenderingServer.CanvasGroupMode.Disabled);
                // Godot added a rectangle for the picture.
                RenderingServer.CanvasItemClear(control.GetCanvasItem());
                control.QueueRedraw();
                RenderingServer.CanvasItemSetMaterial(control.GetCanvasItem(), control.Material?.GetRid() ?? default);
            }
            return;
        }
        Vector2 middle = area.GetCenter();
        if (!Projections.TryGetValue(middle, out ShaderMaterial? material))
        {
            material = new ShaderMaterial { Shader = Projection };
            material.SetShaderParameter("middle", middle);
            Projections[middle] = material;
        }
        if (known != material)
        {
            Projected.AddOrUpdate(control, material);
            RenderingServer.CanvasItemSetMaterial(control.GetCanvasItem(), material.GetRid());
            RenderingServer.CanvasItemSetCanvasGroupMode(
                control.GetCanvasItem(), RenderingServer.CanvasGroupMode.Transparent, ClearMargin, true, Spill);
        }
    }

    /// <summary>
    /// Draws a control somewhere else than where it is, until Godot next updates its transform. The pointer still finds it
    /// where it is. The place is the one of its middle in the parent. With the scale from <see cref="Lying"/> it lies there
    /// as with <see cref="Lay"/>.
    /// </summary>
    public static void DrawAt(Control control, Vector2 middle, Vector2 scale, float shear)
    {
        Vector2 half = control.Size / 2f;
        Vector2 down = new(shear * scale.Y, scale.Y);
        RenderingServer.CanvasItemSetTransform(
            control.GetCanvasItem(),
            new Transform2D(new Vector2(scale.X, 0f), down, middle - new Vector2(half.X * scale.X, 0f) - half.Y * down));
        Project(control, new Rect2(Vector2.Zero, control.Size), scale);
    }

    /// <summary>Shears a control that lies on the table around its middle, by the amount that fits its place.</summary>
    public static void ShearInPlace(Control control)
    {
        Vector2 middle = control.GetGlobalTransform() * (control.Size / 2f);
        Shear(control, ShearAt(ToStage(control, middle)), control.Size.Y / 2f);
    }
}
