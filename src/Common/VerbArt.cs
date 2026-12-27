using Godot;

namespace CsUi;

/// <summary>
/// Our own drawings for verbs that have no picture in <see cref="LicensedArt"/>, in the same hand and in the colors of its
/// aspects. They come from glyphs/draw_verbs.py of sts2-modding.
/// </summary>
internal static class VerbArt
{
    public static readonly Glyph Spade = Make("dig", "d8db4c");
    public static readonly Glyph Kettlebell = Make("lift", "ff604f");
    public static readonly Glyph Pot = Make("cook", "2bd694");
    public static readonly Glyph Egg = Make("hatch", "1fdcff");
    public static readonly Glyph TwoCards = Make("clone", "b54efc");
    public static readonly Glyph Feather = Make("feather", "ff43f0");
    public static readonly Glyph Bone = Make("bone", "c0efff");
    public static readonly Glyph TornCard = Make("torn", "f2606a");

    private static Glyph Make(string name, string color) => new(LicensedArt.Load("verbs/" + name), new Color(color), Ground.Rays);
}
