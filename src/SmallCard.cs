using Godot;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// The face of a small card on the table, drawn behind the contents of a vanilla control. The control itself becomes
/// the card: it takes its size, lies at the angle of the table and stands up while it is held.
/// </summary>
internal sealed class SmallCard
{
    public enum Pattern
    {
        Rings,
        Bands,
        Sunburst,
    }

    // Match small_card.gdshader.
    public static readonly Vector2 Size = new(92f, 134f);
    public static readonly Vector2 PrintMiddle = new(46f, 43f);
    private const float Margin = 10f;

    public const float LiftedScale = 1.15f;
    private const float TipGap = 8f;

    private static readonly Rect2 NameRect = new(4f, 88f, 84f, 43f);
    private const int NameSize = 22;
    // Cards stand up at once and lie down gradually, like the cards in the hand.
    private const float LieDownSpeed = 8f;
    private const float UprightLimit = 0.002f;
    private const float MoveSpeed = 16f;

    private static readonly Color NameColor = new("1c1a16");

    private readonly Control _holder;
    private readonly ColorRect _face;
    private readonly ShaderMaterial _material;
    private readonly MegaLabel _name;
    private float _lift;
    private Vector2? _at;

    public bool IsHeld { get; set; }

    /// <summary>The place on the screen where the card lies when nobody holds it.</summary>
    public Vector2 Place { get; private set; }

    /// <summary>The place below the card, in line with its left side, while it is held up.</summary>
    public Vector2 BelowHeld => Place + new Vector2(-Size.X, Size.Y) * LiftedScale / 2f + new Vector2(0f, TipGap);

    public SmallCard(Control holder, Font font, int nameSize = NameSize)
    {
        _holder = holder;
        _material = new ShaderMaterial { Shader = Skin.SmallCard };
        _face = new ColorRect
        {
            Name = "CsUiCard",
            Material = _material,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = -Vector2.One * Margin,
            Size = Size + Vector2.One * Margin * 2f,
            Visible = false,
        };
        holder.AddChild(_face);
        holder.MoveChild(_face, 0);

        _name = new MegaLabel
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = NameRect.Position + Vector2.One * Margin,
            Size = NameRect.Size,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MaxFontSize = nameSize,
        };
        _name.AddThemeFontOverride("font", font);
        _name.AddThemeColorOverride("font_color", NameColor);
        _name.AddThemeConstantOverride("line_spacing", -4);
        _face.AddChild(_name);
        _name.ApplyLocaleFontSubstitution(FontType.Bold, "font");
    }

    public bool IsShown
    {
        get => _face.Visible;
        set
        {
            _face.Visible = value;
            _lift = 0f;
            _at = null;
        }
    }

    public void Print(string name, Color color, Pattern pattern)
    {
        _material.SetShaderParameter("flat_color", color);
        _material.SetShaderParameter("pattern", (int)pattern);
        _material.SetShaderParameter("empty", 0f);
        _name.SetTextAutoSize(name);
    }

    /// <summary>Shows a place where a card can lie.</summary>
    public void PrintEmpty()
    {
        _material.SetShaderParameter("empty", 1f);
        _name.SetTextAutoSize("");
    }

    /// <summary>Lays the card at a place on the screen, or holds it up there.</summary>
    public void Lie(Vector2 at, float scale, float delta)
    {
        Place = at;
        Vector2 stage = TableView.ToStage(_holder, at);
        _lift = IsHeld ? 1f : Mathf.Lerp(_lift, 0f, Mathf.Min(1f, delta * LieDownSpeed));
        _lift = _lift < UprightLimit ? 0f : _lift;
        MoveTo(
            at,
            TableView.Lying(scale, stage.Y).Lerp(Vector2.One * LiftedScale, _lift),
            IsHeld ? 0f : TableView.ShearAt(stage),
            delta);
        _holder.ZIndex = IsHeld ? 1 : 0;
    }

    public void MoveTo(Vector2 at, Vector2 scale, float shear, float delta)
    {
        _at = _at?.Lerp(at, 1f - Mathf.Exp(-MoveSpeed * delta)) ?? at;
        _holder.Size = Size;
        _holder.PivotOffset = Size / 2f;
        _holder.Scale = scale;
        Transform2D parent = _holder.GetParent<CanvasItem>().GetGlobalTransform();
        _holder.Position = parent.AffineInverse() * _at.Value - Size / 2f;
        TableView.Shear(_holder, shear, Size.Y / 2f);
    }

    /// <summary>The material that prints a painted icon onto a card.</summary>
    public static ShaderMaterial IconPrint(Color color)
    {
        ShaderMaterial material = new() { Shader = Skin.IconPrint };
        material.SetShaderParameter("flat_color", color);
        return material;
    }
}
