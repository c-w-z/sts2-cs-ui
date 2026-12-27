using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// A verb that lies on the table: a stone block with something on its tile, a ring around it, and labels at its near
/// edge. It is behind everything else in its parent. Verbs that face the player are <see cref="VerbFront"/>.
/// </summary>
internal sealed class LyingVerb
{
    private const float RingTime = 0.45f;
    private const float PlatePadding = 12f;

    /// <summary>The stone of a verb that cannot be used.</summary>
    public static readonly Color Spent = new("3b4a4d");
    private static readonly Color SpentPrint = new(1f, 1f, 1f, 0.35f);
    private static readonly Color RingLight = new("b8f5fa");

    private static readonly StringName FlatColor = "flat_color";
    private static readonly StringName HealthColor = "health_color";
    private static readonly StringName Health = "health";
    private static readonly StringName Lit = "lit";

    private readonly Control _parent;
    private readonly StoneBlock _stone;
    private readonly List<(TextureRect Print, float Part)> _prints = new();
    private readonly List<(Control Label, float Gap)> _labels = new();
    // The cloth in front of the disc, from the middle of its near edge. Unlike a control, this keeps a shear.
    private readonly Node2D _cloth = new() { Name = "CsUiCloth" };
    // Where the origin of the parent is on the stage.
    private Vector2 _origin;
    private float _ring;
    private float _light;
    private bool _isClosed;
    private Tween? _turn;

    public LyingVerb(Control parent, string name, Color color)
    {
        _parent = parent;
        _stone = new StoneBlock(name, color);
        RingColor = RingLight;
        // The ring of a block is closed at first.
        _stone.Material.SetShaderParameter(Health, Vector4.Zero);
        parent.AddChild(_stone.Node);
        parent.MoveChild(_stone.Node, 0);
        parent.AddChild(Top);
        parent.MoveChild(Top, 1);
        parent.AddChild(_cloth);
        parent.MoveChild(_cloth, 2);
    }

    /// <summary>What is on the tile, around its middle. Unlike a control, this keeps a shear.</summary>
    public Node2D Top { get; } = new() { Name = "CsUiTop" };

    public Color Color
    {
        set => _stone.Material.SetShaderParameter(FlatColor, value);
    }

    public Color RingColor
    {
        set => _stone.Material.SetShaderParameter(HealthColor, value);
    }

    public Ground Ground
    {
        set => _stone.Material.SetShaderParameter("ground", (int)value);
    }

    /// <summary>Someone stands on the tile, which is darker there.</summary>
    public bool IsOccupied
    {
        set => _stone.Material.SetShaderParameter("occupied", value ? 1f : 0f);
    }

    /// <summary>The part of the ring that is drawn.</summary>
    public float Ring
    {
        get => _ring;
        set
        {
            if (_ring != value)
            {
                _ring = value;
                _stone.Material.SetShaderParameter(Health, new Vector4(value, value, 0f, value));
            }
        }
    }

    /// <summary>How much the block glows.</summary>
    public float Light
    {
        get => _light;
        set
        {
            if (_light != value)
            {
                _light = value;
                _stone.Material.SetShaderParameter(Lit, value);
            }
        }
    }

    /// <summary>Prints a picture onto the middle of the tile, as large as a part of the tile.</summary>
    public void Print(Texture2D picture, float part, ShaderMaterial? ink = null) =>
        Print(new TextureRect { Texture = picture, Material = ink, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered }, part);

    /// <summary>The same with a drawing.</summary>
    public void Print(ShaderMaterial ink, float part) =>
        Print(new TextureRect { Texture = Skin.BlankSquare, Material = ink }, part);

    private void Print(TextureRect print, float part)
    {
        print.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        print.MouseFilter = Control.MouseFilterEnum.Ignore;
        Top.AddChild(print);
        _prints.Add((print, part));
    }

    /// <summary>Keeps a child of the parent under the middle of the near edge, also when its size changes.</summary>
    public void Hang(Control label, float gap)
    {
        _labels.Add((label, gap));
        label.Resized += () => PutUnder(label, gap);
    }

    /// <summary>
    /// Prints a label on the cloth, under the middle of the near edge, also when its size changes. The gap and the size are
    /// measured on the cloth, where everything looks lower than it is.
    /// </summary>
    public void PrintOnCloth(Label label, float gap)
    {
        if (label.GetParent() == null)
        {
            _cloth.AddChild(label);
        }
        else
        {
            label.Reparent(_cloth, keepGlobalTransform: false);
        }
        label.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Center;
        // Otherwise a long text would widen the label instead of getting smaller.
        label.ClipText = true;
        void Center() => label.Position = new Vector2(-label.Size.X / 2f, gap);
        label.Resized += Center;
        Center();
    }

    /// <summary>Writes the name of the verb under it. Long names are printed smaller.</summary>
    public MegaLabel AddName(string text, Vector2 size, float gap, int largest, int smallest)
    {
        MegaLabel name = new()
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = size,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MaxFontSize = largest,
            MinFontSize = smallest,
        };
        name.AddThemeFontOverride("font", ResourceLoader.Load<Font>(WareCard.FontPath));
        _parent.AddChild(name);
        Paper.PrintTitle(name, Skin.LightTitle);
        name.SetTextAutoSize(text);
        Hang(name, gap);
        return name;
    }

    /// <summary>The size of a black plate with a number, which is only wider than usual for large numbers.</summary>
    public static Vector2 PlateFor(Label number, Vector2 usual)
    {
        float text = number.GetThemeFont("font")
            .GetStringSize(number.Text, HorizontalAlignment.Left, -1, number.GetThemeFontSize("font_size")).X;
        return usual with { X = Mathf.Max(usual.X, text + PlatePadding * 2f) };
    }

    /// <summary>
    /// Lays the verb down with the middle of its top at a place on the stage. Returns the area of the disc on the stage.
    /// The origin of the parent is at <paramref name="origin"/> on the stage, or else at the corner of the disc.
    /// </summary>
    public Rect2 Place(Vector2 stage, float radius, Vector2? origin = null)
    {
        Rect2 disc = _stone.Place(stage, radius, origin);
        _origin = origin ?? disc.Position;
        Top.Transform = TableView.LyingAt(stage).Translated(-_origin);
        _cloth.Transform = TableView.LyingAt(_stone.Front).Translated(-_origin);
        foreach ((TextureRect print, float part) in _prints)
        {
            print.Size = Vector2.One * radius * StoneBlock.TilePart * part;
            print.Position = -print.Size / 2f;
        }
        foreach ((Control label, float gap) in _labels)
        {
            PutUnder(label, gap);
        }
        return disc;
    }

    private void PutUnder(Control label, float gap) =>
        label.Position = _stone.Front - _origin + new Vector2(-label.Size.X / 2f, gap);

    /// <summary>Closes the ring while the verb is carried out, or opens it again.</summary>
    public void CloseRing(bool isClosed)
    {
        if (_isClosed == isClosed)
        {
            return;
        }
        _isClosed = isClosed;
        _turn?.Kill();
        _turn = _stone.Node.CreateTween();
        _turn.TweenMethod(Callable.From<float>(part => Ring = part), Ring, isClosed ? 1f : 0f, RingTime);
    }

    /// <summary>Shows that the verb cannot be used again.</summary>
    public void Spend()
    {
        Color = Spent;
        Top.Modulate = SpentPrint;
    }
}
