using Godot;
using MegaCrit.Sts2.Core.Entities.RestSite;

namespace CsUi;

/// <summary>
/// What is drawn on the tile of an option of the rest site. Options of other mods show a print of their picture.
/// </summary>
internal readonly record struct RestPrint(Color Color, Ground Ground, Texture2D Texture, ShaderMaterial Material)
{
    private const float PaleInk = 0.35f;
    private const float LeastSaturation = 0.55f;
    private const float Brightness = 0.9f;

    private static readonly StringName FlatColor = "flat_color";
    private static readonly StringName Saturation = "s";
    private static readonly Shader Print = Skin.LoadShader("option_print");

    public static RestPrint Of(RestSiteOption option)
    {
        if (DrawingOf(option.OptionId) is { } drawing)
        {
            return new RestPrint(drawing.Color, drawing.Ground, Skin.BlankSquare, drawing.MakeInk());
        }
        Texture2D icon = option.Icon;
        ShaderMaterial print = Skin.MakeFilter(Print, PictureKind.Icon);
        Color color = ColorOf(icon);
        print.SetShaderParameter(FlatColor, color);
        return new RestPrint(color, Ground.Rays, icon, print);
    }

    /// <summary>The tiles of verbs have strong colors, so a dull picture only gives its hue.</summary>
    private static Color ColorOf(Texture2D? icon)
    {
        if (icon == null || MainColor.OfPicture(icon) is not { } color || color == MainColor.Neutral)
        {
            return MainColor.Neutral;
        }
        color.ToHsv(out float hue, out float saturation, out _);
        return Color.FromHsv(hue, Mathf.Max(saturation, LeastSaturation), Brightness);
    }

    /// <summary>Puts the drawing onto a picture that is as large as the tile, around the origin of its parent.</summary>
    public void On(TextureRect picture, float tile, bool isPale = false)
    {
        picture.Texture = Texture;
        picture.Material = Material;
        picture.Size = Vector2.One * tile;
        picture.Position = -picture.Size / 2f;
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

    private static Glyph? DrawingOf(string option) => option switch
    {
        "HEAL" => LicensedArt.Dream,
        "MEND" => LicensedArt.Heart,
        "SMITH" => LicensedArt.Forge,
        "KINDLE" => LicensedArt.Lantern,
        "DIG" => VerbArt.Spade,
        "LIFT" => VerbArt.Kettlebell,
        "COOK" => VerbArt.Pot,
        "HATCH" => VerbArt.Egg,
        "CLONE" => VerbArt.TwoCards,
        "EVOLVE" => VerbArt.Feather,
        "RESTORE" => VerbArt.Bone,
        _ => null,
    };
}
