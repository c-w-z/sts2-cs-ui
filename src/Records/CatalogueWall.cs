using Godot;

namespace CsUi;

/// <summary>
/// The wall behind the pages of the compendium. It faces the player like the content, and moves with it when the page
/// scrolls.
/// </summary>
internal static class CatalogueWall
{
    /// <summary>Shelves behind rows of cards: the distance of the rows, the lower edge of the first, and what is below the last.</summary>
    public readonly record struct Shelves(float Pitch, float First, float Below);

    private static readonly Shader Wall = Skin.LoadShader("catalogue_wall");
    private static readonly StringName SizeName = "size";
    private static readonly StringName Moved = "moved";
    private static readonly StringName End = "end";
    private static readonly StringName Posts = "posts";

    /// <summary>
    /// Hangs the wall behind everything else on a screen that covers the window. The page is what moves when the player
    /// scrolls.
    /// </summary>
    public static void Hang(Control screen, Control page, Shelves? shelves = null)
    {
        ShaderMaterial material = new() { Shader = Wall };
        ColorRect wall = new() { Name = "CsUiWall", Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };
        screen.AddChild(wall);
        screen.MoveChild(wall, 0);
        wall.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        if (shelves is { } bookcase)
        {
            material.SetShaderParameter("pitch", bookcase.Pitch);
            material.SetShaderParameter("first", bookcase.First);
        }
        page.ItemRectChanged += Follow;
        wall.Resized += Follow;
        Follow();

        void Follow()
        {
            Vector2 at = page.GlobalPosition - wall.GlobalPosition;
            material.SetShaderParameter(SizeName, wall.Size);
            material.SetShaderParameter(Moved, at.Y);
            if (shelves is { } bookcase)
            {
                // A short list leaves the lower shelves empty.
                float rows = Mathf.Ceil((Mathf.Max(page.Size.Y - bookcase.Below, wall.Size.Y) - bookcase.First) / bookcase.Pitch - 0.01f);
                material.SetShaderParameter(End, bookcase.First + rows * bookcase.Pitch);
                material.SetShaderParameter(Posts, new Vector2(at.X, at.X + page.Size.X));
            }
        }
    }
}
