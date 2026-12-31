using System.IO;
using Godot;

namespace CsUi;

/// <summary>Shared palette, shaders and blank textures. Everything is drawn by shaders on blank textures.</summary>
internal static class Skin
{
    // Shaders that name a global parameter need it before they are compiled.
    private static readonly StringName Pan = AddGlobal("csui_pan");
    private static readonly StringName Extension = AddGlobal("csui_extension");
    private static readonly StringName FilterMask =
        AddGlobal("csui_filters", RenderingServer.GlobalShaderParameterType.Int, 1 << (int)PictureKind.Own);
    private static readonly StringName Kind = "picture_kind";

    public static readonly Color Ink = new("080d11");

    /// <summary>For text on dark ground. Numbers there are <see cref="Aspects.NumberColor"/>.</summary>
    public static readonly Color LightTitle = new("9fdfe2");
    public static readonly Color LightText = new("8fbcc4");

    public static readonly Shader Aspect = LoadShader("aspect");
    public static readonly Shader CardFrame = LoadShader("card_frame");
    public static readonly Shader CardPortrait = LoadShader("card_portrait");
    public static readonly Shader CardShadow = LoadShader("card_shadow");
    public static readonly Shader CardSlot = LoadShader("card_slot");
    public static readonly Shader EndTurn = LoadShader("end_turn");
    public static readonly Shader IconPrint = LoadShader("icon_print");
    public static readonly Shader PaperButton = LoadShader("paper_button");
    public static readonly Shader PileGlyph = LoadShader("pile_glyph");
    public static readonly Shader PillGlow = LoadShader("pill_glow");
    public static readonly Shader SmallCard = LoadShader("small_card");
    public static readonly Shader StoneBlock = LoadShader("stone_block");
    public static readonly Shader Table = LoadShader("table");
    public static readonly Shader TipPaper = LoadShader("tip_paper");

    public static readonly ShaderMaterial BlockBadge = new() { Shader = LoadShader("block_badge") };
    public static readonly ShaderMaterial CostPill = new() { Shader = LoadShader("cost_pill") };
    public static readonly ShaderMaterial InkText = new() { Shader = LoadShader("ink_text") };
    public static readonly ShaderMaterial PaperClip = new() { Shader = LoadShader("paper_clip") };
    public static readonly ShaderMaterial TipText = MakeTipText(inkIcons: false);
    public static readonly ShaderMaterial HistoryText = MakeTipText(inkIcons: true);

    // Only the aspect ratio matters: the shaders draw from UV, never from texels.
    public static readonly Texture2D BlankCard = Blank(150, 211);
    public static readonly Texture2D BlankSquare = Blank(16, 16);
    public static readonly Texture2D BlankSlab = Blank(32, 16);

    /// <summary>The black plate behind the health number.</summary>
    public static readonly StyleBoxFlat Plate = MakePlate();

    /// <summary>White nine-patch with an ink border for Ancient cards, tinted through SelfModulate.</summary>
    public static readonly Texture2D TypePlate = MakeTypePlate();

    /// <summary>Nine-patches of the health bar: the groove in the stone, what fits in it, a color strip and the block outline.</summary>
    public const int BarPatchMargin = 4;
    public static readonly Texture2D BarGroove = MakeBar(new Color("0a1519"), new Color("132a30"), 3);
    public static readonly Texture2D BarMask = MakeBar(Colors.White, Colors.White, 0);
    public static readonly Texture2D BarStrip = MakeStrip();
    public static readonly Texture2D BarOutline = MakeBar(Colors.White, Colors.Transparent, 2);

    // Makes the fields above ready before any member is used.
    static Skin()
    {
    }

    private static StringName AddGlobal(StringName name) =>
        AddGlobal(name, RenderingServer.GlobalShaderParameterType.Float, 0f);

    private static StringName AddGlobal(StringName name, RenderingServer.GlobalShaderParameterType type, Variant value)
    {
        RenderingServer.GlobalShaderParameterAdd(name, type, value);
        return name;
    }

    /// <summary>Tells all shaders how far the table is moved to the left, in its units.</summary>
    public static void SetPan(float pan) => RenderingServer.GlobalShaderParameterSet(Pan, pan);

    public static void SetExtension(float width) => RenderingServer.GlobalShaderParameterSet(Extension, width);

    /// <summary>Tells all shaders which filters are on. For <see cref="Filters"/>.</summary>
    public static void SetFilters(int mask) => RenderingServer.GlobalShaderParameterSet(FilterMask, mask);

    /// <summary>A material that prints a picture of the game, unless the player turned that off for its kind.</summary>
    public static ShaderMaterial MakeFilter(Shader shader, PictureKind kind)
    {
        ShaderMaterial material = new() { Shader = shader };
        material.SetShaderParameter(Kind, (int)kind);
        return material;
    }

    /// <summary>Turns a character or pool color into one of the flat, saturated print colors.</summary>
    public static Color Flat(Color color)
    {
        color.ToHsv(out float hue, out float saturation, out _);
        return saturation < 0.25f ? new Color("a8a48f") : Color.FromHsv(hue, Mathf.Min(saturation, 0.78f), 0.93f);
    }

    // Shaders live in the DLL, where Godot cannot resolve their include.
    public static Shader LoadShader(string name) =>
        new()
        {
            ResourceName = name,
            Code = LoadText(name)
                .Replace("#include \"table_view.gdshaderinc\"", LoadText("table_view"))
                .Replace("#include \"filters.gdshaderinc\"", LoadText("filters")),
        };

    private static string LoadText(string name)
    {
        using Stream stream = typeof(Skin).Assembly.GetManifestResourceStream(name)
            ?? throw new FileNotFoundException($"Embedded shader '{name}' is missing.");
        using StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }

    private static ShaderMaterial MakeTipText(bool inkIcons)
    {
        ShaderMaterial text = new() { Shader = InkText.Shader };
        text.SetShaderParameter("ink", new Color("2a5c61"));
        text.SetShaderParameter("faded", new Color("6f8686"));
        text.SetShaderParameter("depth", 3.2f);
        text.SetShaderParameter("brightness", 0.62f);
        text.SetShaderParameter("ink_icons", inkIcons ? 1f : 0f);
        return text;
    }

    private static StyleBoxFlat MakePlate()
    {
        StyleBoxFlat plate = new() { BgColor = new Color("04070a") };
        plate.SetCornerRadiusAll(9);
        return plate;
    }

    public static ImageTexture Blank(int width, int height)
    {
        using Image image = Image.CreateEmpty(width, height, false, Image.Format.L8);
        image.Fill(Colors.White);
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture MakeTypePlate()
    {
        const int width = 40;
        const int height = 37;
        using Image image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        image.FillRect(new Rect2I(0, 5, width, height - 10), Ink);
        image.FillRect(new Rect2I(3, 8, width - 6, height - 16), Colors.White);
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture MakeBar(Color border, Color fill, int width)
    {
        const int size = 16;
        using Image image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        image.Fill(border);
        image.FillRect(new Rect2I(width, width, size - width * 2, size - width * 2), fill);
        return ImageTexture.CreateFromImage(image);
    }

    // A flat print with a darker lower edge.
    private static ImageTexture MakeStrip()
    {
        const int size = 16;
        using Image image = Image.CreateEmpty(size, size, false, Image.Format.Rgb8);
        image.Fill(Colors.White);
        image.FillRect(new Rect2I(0, size - 7, size, 7), new Color(0.78f, 0.78f, 0.8f));
        return ImageTexture.CreateFromImage(image);
    }
}
