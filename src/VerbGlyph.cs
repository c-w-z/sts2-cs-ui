using Godot;

namespace CsUi;

/// <summary>Ink drawings for the tiles of verbs, on any blank texture. Matches room_glyph.gdshader.</summary>
internal static class VerbGlyph
{
    public enum Kind
    {
        TornCard,
        Moon,
        Hammer,
        Spade,
        Dumbbell,
        Pot,
        Egg,
        TwoCards,
        Heart,
        Flame,
        Feather,
        Bone,
    }

    private static readonly Shader Glyph = Skin.LoadShader("room_glyph");

    public static ShaderMaterial Make(Kind kind)
    {
        ShaderMaterial material = new() { Shader = Glyph };
        material.SetShaderParameter("kind", (int)kind);
        return material;
    }
}
