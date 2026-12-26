using Godot;

namespace CsUi;

/// <summary>What screens outside of a fight lie on.</summary>
internal static class Backdrop
{
    // Larger than the 1920x1080 stage so ultrawide windows never show an edge.
    private static readonly Vector2 Size = new(3200f, 1600f);

    // Match table_view.gdshaderinc.
    private static readonly Vector2 Lamp = new(0.6f, 0.8f);
    public const float Fixed = 5f;
    public const float Raised = 12f;

    // The sides of the table of a run.
    private const float LeftSide = -1170f;
    private const float RightSide = TablePan.StandardStation + 1020f;

    /// <summary>
    /// Makes a table that of a run, with a second half: <see cref="TablePan"/>. No bar is above it, so it is also longer.
    /// </summary>
    public static void Widen(ShaderMaterial table)
    {
        table.SetShaderParameter("two_halves", true);
        table.SetShaderParameter("far_edge", TableView.FarEdge);
        table.SetShaderParameter("left_side", LeftSide);
        table.SetShaderParameter("right_side", RightSide);
    }

    /// <summary>
    /// The table of the fights, behind everything else on a screen. The screen has to cover the whole window. Hide the
    /// vanilla background yourself.
    /// </summary>
    public static ColorRect LayTable(Control screen, int index = 0)
    {
        ShaderMaterial material = new() { Shader = Skin.Table };
        material.SetShaderParameter("size", Size);
        ColorRect table = new()
        {
            Name = "CsUiBackdrop",
            Material = material,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        screen.AddChild(table);
        screen.MoveChild(table, index);
        table.SetAnchorsPreset(Control.LayoutPreset.Center);
        table.OffsetLeft = -Size.X / 2f;
        table.OffsetTop = -Size.Y / 2f;
        table.OffsetRight = Size.X / 2f;
        table.OffsetBottom = Size.Y / 2f;
        return table;
    }

    /// <summary>Gives a panel the shadow that table_view.gdshaderinc draws for things this far above what is behind them.</summary>
    public static void CastShadow(StyleBoxFlat panel, float lift)
    {
        panel.ShadowColor = new Color(0f, 0f, 0f, 0.6f);
        panel.ShadowSize = Mathf.RoundToInt(lift);
        panel.ShadowOffset = Lamp * lift;
    }

    /// <summary>A dark panel in the style of the windows of verbs, for lists and long text.</summary>
    public static StyleBoxFlat MakePanel()
    {
        StyleBoxFlat panel = new()
        {
            BgColor = new Color(0.027f, 0.055f, 0.075f, 0.93f),
            BorderColor = new Color("1d4c57"),
        };
        CastShadow(panel, Raised);
        panel.SetBorderWidthAll(2);
        panel.SetCornerRadiusAll(3);
        return panel;
    }
}
