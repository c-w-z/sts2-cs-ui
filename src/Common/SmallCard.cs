using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// The face of a small card on the table, drawn behind the contents of a vanilla control. The control itself becomes
/// the card: it takes its size, lies at the angle of the table and stands up while it is held.
/// </summary>
internal sealed class SmallCard
{
    // Match small_card.gdshader. On the table, it is as large as this at the far edge.
    public static readonly Vector2 Size = new(92f, 134f);
    public static readonly Vector2 PrintMiddle = new(46f, 43f);
    private const float Margin = 16f;

    public const float LiftedScale = 1.35f;
    private const float TipGap = 8f;

    /// <summary>The name of the node that the card is drawn on, in the control that is the card.</summary>
    public const string FaceName = "CsUiCard";

    // Held cards stay on the screen, with their border.
    private const float HeldMargin = 14f;

    private static readonly Rect2 NameRect = new(4f, 88f, 84f, 43f);
    // The label rounds its lines, so the name is measured for a little less than its room.
    private static readonly Vector2 Printable = NameRect.Size - Vector2.One;
    private const int NameSize = 22;
    private const int SmallestName = 10;
    private const int LineSpacing = -4;
    // What TextServer.AutowrapMode.WordSmart does.
    private const TextServer.LineBreakFlag LineBreaks =
        TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Adaptive;

    // Scripts from here on break between any two letters.
    private const char FirstWideLetter = '\u2e80';

    // A card is either upright or flat on the table, because anything between looks like a card that changes its shape.
    // It is picked up at once, and falls back onto the table from the size that it was held at.
    private const float FallSpeed = 10f;
    private const float LandedLimit = 0.002f;

    // Cards move like on springs: they go a little too far, and pop when they are picked up or fall onto something.
    private const float Stiffness = 25f;
    private const float Damping = 0.78f;
    private const float PopStiffness = 36f;
    private const float PopDamping = 0.38f;
    private const float PickUpPop = 0.12f;
    private const float LandingPop = 0.16f;
    // How far away a card has to come from to fall, and when it has arrived.
    private const float FallDistance = 140f;
    private const float ArrivedDistance = 10f;
    private const float LongestStep = 1f / 120f;

    private static readonly Color NameColor = new("1c1a16");
    private static readonly StringName Border = "border";

    private readonly Control _holder;
    private readonly ColorRect _face;
    private readonly ShaderMaterial _material;
    private readonly MegaLabel _name;
    private readonly int _nameSize;
    private float _lift;
    private bool _hasBorder;
    private Vector2? _at;
    private Vector2 _speed;
    private float _pop;
    private float _popSpeed;
    private bool _isFalling;
    private Vector2 _slide;

    /// <summary>Whether a screen covers all cards, so that none of them can be held up.</summary>
    public static bool AreCovered { get; set; }

    public bool IsHeld { get; set; }

    /// <summary>
    /// Whether the pointer still finds the card where it lies while it is held up. Then a card that is larger than its
    /// place does not get in the way of the ones that it covers.
    /// </summary>
    public bool KeepsItsPlace { get; init; }

    /// <summary>The place on the screen where the card lies when nobody holds it.</summary>
    public Vector2 Place { get; private set; }

    /// <summary>The place below the card, in line with its left side, while it is held up.</summary>
    public Vector2 BelowHeld => HeldPlace + _slide + new Vector2(-Size.X, Size.Y) * LiftedScale / 2f + new Vector2(0f, TipGap);

    /// <summary>Whether the card lies where it belongs.</summary>
    public bool IsAtRest => _lift == 0f && _speed.LengthSquared() < 1f && _at is { } at && at.DistanceSquaredTo(Place) < 1f;

    /// <summary>The screen row above cards that are held up at the lower edge of the screen.</summary>
    public static float AboveHeldAtEdge(Control holder) =>
        holder.GetViewportRect().Size.Y - HeldMargin - Size.Y * LiftedScale - TipGap;

    private Vector2 HeldPlace
    {
        get
        {
            float reach = HeldMargin + Size.Y * LiftedScale / 2f;
            return Place with { Y = Mathf.Clamp(Place.Y + _slide.Y, reach, _holder.GetViewportRect().Size.Y - reach) - _slide.Y };
        }
    }

    public SmallCard(Control holder, Font font, int nameSize = NameSize)
    {
        _holder = holder;
        _nameSize = nameSize;
        (_face, _name) = MakeFace(font);
        _material = (ShaderMaterial)_face.Material;
        _face.Visible = false;
        holder.AddChild(_face);
        holder.MoveChild(_face, 0);
        _name.SetBold("font");
    }

    private static (ColorRect Face, MegaLabel Name) MakeFace(Font font)
    {
        ColorRect face = new()
        {
            Name = FaceName,
            Material = new ShaderMaterial { Shader = Skin.SmallCard },
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = -Vector2.One * Margin,
            Size = Size + Vector2.One * Margin * 2f,
        };
        MegaLabel name = new()
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = NameRect.Position + Vector2.One * Margin,
            Size = NameRect.Size,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            // Otherwise a long text makes the label taller, and then it seems to fit.
            ClipText = true,
            AutoSizeEnabled = false,
        };
        name.AddThemeFontOverride("font", font);
        name.AddThemeColorOverride("font_color", NameColor);
        name.AddThemeConstantOverride("line_spacing", LineSpacing);
        face.AddChild(name);
        return (face, name);
    }

    /// <summary>
    /// A small card that stands upright, for screens without a table. Its size is <see cref="Size"/>: scale it as a
    /// whole. The parent has to be in the tree. Without an icon, the caller draws the print. A sealed card has a padlock
    /// instead of its icon. The tint is for icons that vanilla blackens.
    /// </summary>
    public static Control MakeUpright(
        Control parent, Texture2D? icon, string name, Color color, Ground ground, PictureKind kind, Font font, Color? tint = null)
    {
        Control card = new() { Size = Size, PivotOffset = Size / 2f, MouseFilter = Control.MouseFilterEnum.Ignore };
        (ColorRect face, MegaLabel label) = MakeFace(font);
        card.AddChild(face);
        if (icon != null)
        {
            TextureRect image = MakeIcon(icon, color, kind, 66f);
            image.SelfModulate = tint ?? Colors.White;
            if (ground == Ground.Sealed)
            {
                Padlock.Print(image);
            }
            card.AddChild(image);
        }
        parent.AddChild(card);
        label.SetBold("font");
        ShaderMaterial material = (ShaderMaterial)face.Material;
        material.SetShaderParameter("flat_color", color);
        material.SetShaderParameter("ground", (int)ground);
        Fit(label, name, NameSize);
        return card;
    }

    /// <summary>The bright border of a card that is hovered or picked up, for upright cards.</summary>
    public static void SetBorder(Control uprightCard, bool hasBorder) =>
        ((ShaderMaterial)uprightCard.GetNode<ColorRect>(FaceName).Material).SetShaderParameter(
            Border, hasBorder ? NCardHighlight.playableColor : Colors.Transparent);

    /// <summary>An icon that is printed in the color of the card, for its upper part.</summary>
    public static TextureRect MakeIcon(Texture2D icon, Color color, PictureKind kind, float size) => new()
    {
        Texture = icon,
        Material = IconPrint(color, kind),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        MouseFilter = Control.MouseFilterEnum.Ignore,
        Size = Vector2.One * size,
        Position = PrintMiddle - Vector2.One * size / 2f,
    };

    /// <summary>A drawing that covers the whole print of a card.</summary>
    public static TextureRect MakePicture(Glyph drawing) => new()
    {
        Texture = Skin.BlankSquare,
        Material = drawing.MakeInk(PrintMiddle / Mathf.Max(PrintMiddle.X, PrintMiddle.Y)),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        MouseFilter = Control.MouseFilterEnum.Ignore,
        Size = PrintMiddle * 2f,
    };

    public bool IsShown
    {
        get => _face.Visible;
        set
        {
            _face.Visible = value;
            if (!value)
            {
                TableView.Stand(_holder);
            }
            _lift = 0f;
            _at = null;
            _speed = Vector2.Zero;
            (_pop, _popSpeed, _isFalling) = (0f, 0f, false);
        }
    }

    public void Print(string name, Color color, Ground ground)
    {
        _material.SetShaderParameter("flat_color", color);
        _material.SetShaderParameter("ground", (int)ground);
        _material.SetShaderParameter("empty", 0f);
        Fit(_name, name, _nameSize);
    }

    /// <summary>
    /// Prints a name as large as it fits. A long word is printed smaller, and only broken if it would be too small to
    /// read. Vanilla breaks every long word, and measures lines a little too low, which hides the last one.
    /// </summary>
    private static void Fit(MegaLabel label, string name, int largest)
    {
        if (label.Text == name)
        {
            return;
        }
        Font font = label.GetThemeFont("font");
        float widest = name.Replace("-", "- ").Split(' ')
            .Where(word => word.All(letter => letter < FirstWideLetter))
            .Select(word => font.GetStringSize(word, HorizontalAlignment.Left, -1, largest).X)
            .DefaultIfEmpty(0f)
            .Max();
        int size = Mathf.FloorToInt(largest * Mathf.Min(1f, Printable.X / Mathf.Max(widest, 1f)));
        size = size < SmallestName ? largest : size;
        while (size > SmallestName && HeightOf(name, font, size) > Printable.Y)
        {
            size--;
        }
        label.Text = name;
        label.AddThemeFontSizeOverride("font_size", size);
    }

    private static float HeightOf(string name, Font font, int size)
    {
        float all = font.GetMultilineStringSize(
            name, HorizontalAlignment.Center, Printable.X, size, brkFlags: LineBreaks).Y;
        int lines = Mathf.RoundToInt(all / font.GetStringSize(name, HorizontalAlignment.Left, -1, size).Y);
        // The label gives its lines whole pixels.
        return lines * font.GetHeight(size) + (lines - 1) * LineSpacing;
    }

    /// <summary>Shows a place where a card can lie.</summary>
    public void PrintEmpty()
    {
        _material.SetShaderParameter("empty", 1f);
        _name.Text = "";
    }

    /// <summary>
    /// Lays the card at a place on the table where it rests, or holds it up there. The place is the one on the screen while
    /// the table is not moved.
    /// </summary>
    public void Lie(Vector2 at, float delta)
    {
        Place = at;
        _slide = new Vector2(TableView.PanAt(TableView.ToStage(_holder, at).Y), TableView.Drop);
        if (IsHeld && !AreCovered)
        {
            if (_lift < 1f)
            {
                _at = HeldPlace;
                _speed = Vector2.Zero;
                _lift = 1f;
                Pop(PickUpPop);
            }
            Layers.Put(_holder, Layers.Held);
            SetBorder(true);
            MoveTo(HeldPlace, Vector2.One * LiftedScale, 0f, delta);
            return;
        }
        SetBorder(false);
        _lift = Mathf.Lerp(_lift, 0f, Mathf.Min(1f, delta * FallSpeed));
        _lift = _lift < LandedLimit || AreCovered ? 0f : _lift;
        // At once, or it would still be in front of a screen while it falls, and then jump behind it.
        Layers.Put(_holder, Layers.Lying);
        Vector2 stage = TableView.ToStage(_holder, at + new Vector2(_slide.X, 0f));
        float scale = Mathf.Lerp(TableView.ScaleAt(stage.Y), LiftedScale, _lift);
        MoveTo(at, TableView.Lying(scale, stage.Y), TableView.ShearAt(stage), delta);
    }

    /// <summary>Moves a card that is picked up.</summary>
    public void Carry(Vector2 at, Vector2 scale, float shear, float delta)
    {
        _slide = Vector2.Zero;
        SetBorder(true);
        MoveTo(at, scale, shear, delta);
    }

    /// <summary>Shows a card at a place without any motion of its own.</summary>
    public void Put(Vector2 at, Vector2 scale, float shear)
    {
        _slide = Vector2.Zero;
        _at = at;
        _speed = Vector2.Zero;
        Show(scale, shear);
    }

    /// <summary>Grows for a moment, like something that was hit.</summary>
    public void Pop(float strength = LandingPop) => _popSpeed += strength * PopStiffness;

    private void SetBorder(bool hasBorder)
    {
        if (_hasBorder != hasBorder)
        {
            _hasBorder = hasBorder;
            _material.SetShaderParameter(Border, hasBorder ? NCardHighlight.playableColor : Colors.Transparent);
        }
    }

    private void MoveTo(Vector2 at, Vector2 scale, float shear, float delta)
    {
        Spring(at, delta);
        Show(scale * (1f + _pop), shear);
    }

    private void Spring(Vector2 target, float delta)
    {
        Vector2 at = _at ?? target;
        int steps = Mathf.CeilToInt(delta / LongestStep);
        float step = steps > 0 ? delta / steps : 0f;
        for (int i = 0; i < steps; i++)
        {
            _speed += (((target - at) * Stiffness) - (_speed * (2f * Damping))) * (Stiffness * step);
            at += _speed * step;
            _popSpeed -= ((_pop * PopStiffness) + (_popSpeed * (2f * PopDamping))) * (PopStiffness * step);
            _pop += _popSpeed * step;
        }
        _at = at;
        float distance = at.DistanceTo(target);
        if (distance > FallDistance)
        {
            _isFalling = true;
        }
        else if (_isFalling && distance < ArrivedDistance)
        {
            _isFalling = false;
            Pop();
        }
    }

    private void Show(Vector2 scale, float shear)
    {
        float row = TableView.ToStage(_holder, Place).Y;
        Vector2 body = KeepsItsPlace ? TableView.Lying(TableView.ScaleAt(row), row) : scale;
        bool isRedrawn = _holder.Size != Size || _holder.Scale != body;
        _holder.Size = Size;
        _holder.PivotOffset = Size / 2f;
        _holder.Scale = body;
        Transform2D parent = _holder.GetParent<CanvasItem>().GetGlobalTransform().AffineInverse();
        Vector2 middle = parent * (_at!.Value + _slide);
        _holder.Position = (KeepsItsPlace ? parent * (Place + _slide) : middle) - Size / 2f;
        Draw(middle, scale, shear);
        if (isRedrawn)
        {
            // Godot redraws the control later in this frame, which resets the drawing.
            Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(_holder) && _holder.IsInsideTree())
                {
                    Draw(middle, scale, shear);
                }
            }).CallDeferred();
        }
    }

    private void Draw(Vector2 middle, Vector2 scale, float shear)
    {
        if (KeepsItsPlace)
        {
            TableView.DrawAt(_holder, middle, scale, shear);
        }
        else
        {
            TableView.Lay(_holder, new Rect2(Vector2.Zero, Size), shear);
        }
    }

    /// <summary>The material that prints a painted icon onto a card.</summary>
    public static ShaderMaterial IconPrint(Color color, PictureKind kind)
    {
        ShaderMaterial material = Skin.MakeFilter(Skin.IconPrint, kind);
        material.SetShaderParameter("flat_color", color);
        return material;
    }
}
