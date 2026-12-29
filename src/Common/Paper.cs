using Godot;

namespace CsUi;

/// <summary>Sheets of worn ivory paper, and text that is printed on them.</summary>
internal static class Paper
{
    public const string NodeName = "CsUiPaper";

    /// <summary>For titles that warn, and for buttons that destroy something.</summary>
    public static readonly Color Warning = new("9a2620");

    private static readonly Color Line = new("b9ae8f");
    private static readonly Vector2 ClipSize = new(22f, 46f);

    private static int _sheets;

    /// <summary>A sheet for a control of any size. Its shadow reaches a little out of the control.</summary>
    public static ColorRect Make()
    {
        // The seed makes the edges of every sheet different.
        _sheets = (_sheets + 1) % 64;
        ShaderMaterial material = new() { Shader = Skin.TipPaper };
        material.SetShaderParameter("seed", _sheets);
        return new ColorRect { Name = NodeName, Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };
    }

    /// <summary>
    /// A sheet that stays right behind the things in a container, also when other mods put something between the container
    /// and its background. Its place is measured from the container, which does not arrange it.
    /// </summary>
    public static ColorRect MakeBehind(Container things)
    {
        Node2D ground = new() { ShowBehindParent = true };
        things.AddChild(ground, false, Node.InternalMode.Front);
        ColorRect paper = Make();
        ground.AddChild(paper);
        return paper;
    }

    /// <summary>A steel clip that holds something to the edge of a sheet.</summary>
    public static ColorRect MakeClip(Vector2 position) => new()
    {
        Material = Skin.PaperClip,
        MouseFilter = Control.MouseFilterEnum.Ignore,
        Position = position,
        Size = ClipSize,
    };

    /// <summary>A thin line between two parts of a sheet.</summary>
    public static ColorRect MakeLine(Rect2 rect) => new()
    {
        Color = Line,
        MouseFilter = Control.MouseFilterEnum.Ignore,
        Position = rect.Position,
        Size = rect.Size,
    };

    /// <summary>A bold title in one color. Also removes the outline and the shadow that vanilla text has.</summary>
    public static void PrintTitle(Label title, Color color)
    {
        title.SetBold("font");
        PrintPlain(title, color);
    }

    /// <summary>Text in one color, in the font that it has.</summary>
    public static void PrintPlain(Label label, Color color)
    {
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        label.AddThemeConstantOverride("outline_size", 0);
        label.AddThemeConstantOverride("shadow_outline_size", 0);
    }

    /// <summary>
    /// Body text in dark teal. The colors of highlighted words become dark versions of themselves. Use
    /// <see cref="Skin.HistoryText"/> where inline icons are white shapes.
    /// </summary>
    public static void PrintText(RichTextLabel text, Material? ink = null)
    {
        text.Material = ink ?? Skin.TipText;
        text.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        text.AddThemeConstantOverride("outline_size", 0);
    }
}
