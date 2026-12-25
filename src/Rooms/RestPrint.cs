using Godot;
using MegaCrit.Sts2.Core.Entities.RestSite;

namespace CsUi;

/// <summary>
/// What is drawn on the tile of an option of the rest site. Options of other mods show a print of their picture.
/// </summary>
internal readonly record struct RestPrint(Color Color, Texture2D Texture, ShaderMaterial? Material, float Part)
{
    // Drawings that leave room around them, in parts of the tile.
    private const float GlyphPart = 0.88f;
    private const float PaleInk = 0.35f;
    private static readonly Color PalePicture = new(0.55f, 0.55f, 0.55f);

    private static readonly StringName FlatColor = "flat_color";
    private static readonly StringName Saturation = "s";
    private static readonly Shader Print = Skin.LoadShader("option_print");

    public static RestPrint Of(RestSiteOption option)
    {
        if (option.OptionId == "MEND")
        {
            return new RestPrint(LicensedArt.HealthColor, LicensedArt.Health, null, 1f);
        }
        if (PictureOf(option.OptionId) is { } picture)
        {
            return new RestPrint(picture.Color, Skin.BlankSquare, picture.MakeInk(), 1f);
        }
        if (GlyphOf(option.OptionId) is { } glyph)
        {
            return new RestPrint(glyph.Color, Skin.BlankSquare, VerbGlyph.Make(glyph.Kind), GlyphPart);
        }
        Texture2D icon = option.Icon;
        ShaderMaterial print = new() { Shader = Print };
        Color color = MainColor.Of(icon);
        print.SetShaderParameter(FlatColor, color);
        return new RestPrint(color, icon, print, 1f);
    }

    /// <summary>Puts the drawing onto a picture that is as large as the tile, around the origin of its parent.</summary>
    public void On(TextureRect picture, float tile, bool isPale = false)
    {
        picture.Texture = Texture;
        picture.Material = Material;
        picture.Size = Vector2.One * tile * Part;
        picture.Position = -picture.Size / 2f;
        if (Material == null)
        {
            picture.SelfModulate = isPale ? PalePicture : Colors.White;
            return;
        }
        bool isInk = Material.Shader != Print;
        picture.SelfModulate = new Color(1f, 1f, 1f, isPale && isInk ? PaleInk : 1f);
        if (!isInk)
        {
            Material.SetShaderParameter(Saturation, isPale ? 0f : 1f);
        }
    }

    public static TextureRect MakePicture() => new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.Scale,
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    private static Glyph? PictureOf(string option) => option switch
    {
        "HEAL" => LicensedArt.Dream,
        "SMITH" => LicensedArt.Forge,
        "KINDLE" => LicensedArt.Lantern,
        _ => null,
    };

    private static (VerbGlyph.Kind Kind, Color Color)? GlyphOf(string option) => option switch
    {
        "DIG" => (VerbGlyph.Kind.Spade, new Color("d9a441")),
        "LIFT" => (VerbGlyph.Kind.Dumbbell, new Color("f0843a")),
        "COOK" => (VerbGlyph.Kind.Pot, new Color("e2cb1c")),
        "HATCH" => (VerbGlyph.Kind.Egg, new Color("18c1d0")),
        "CLONE" => (VerbGlyph.Kind.TwoCards, new Color("a452f2")),
        "EVOLVE" => (VerbGlyph.Kind.Feather, new Color("5a9cf0")),
        "RESTORE" => (VerbGlyph.Kind.Bone, new Color("a8a48f")),
        _ => null,
    };
}
