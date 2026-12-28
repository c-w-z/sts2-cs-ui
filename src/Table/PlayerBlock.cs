using Godot;
using MegaCrit.Sts2.Core.Entities.Players;

namespace CsUi;

/// <summary>
/// The block of a player outside of a fight: the character stands on it, the ring around it and a plate show the health,
/// and there is a place for a small tile on its corner. It is the same for the own player (<see cref="PlayerToken"/>) and
/// for all others (<see cref="RestSeats"/>).
/// </summary>
internal sealed class PlayerBlock
{
    private const float PortraitPart = 1.322f;
    private const float PlateGap = -15f;
    private static readonly Vector2 PlateSize = new(112f, 33f);

    // On the table from the middle of the block, in parts of the radius of its disc, and the radius at which things in the
    // corner have their full size. Blocks are as large as their characters, and look the same apart from that.
    private static readonly Vector2 CornerPart = new(0.74f, 0.6f);
    private const float CornerRadius = 108f;

    private const float FlashTime = 0.08f;
    private const float GlowTime = 0.5f;

    private readonly Control _parent;
    private readonly Player _player;
    private readonly LyingVerb _verb;
    private readonly StandingFigure? _figure;
    private readonly Label _number;
    private Vector2 _shown = new(-1f, 0f);
    private float _light;
    private Tween? _flash;

    /// <summary>The font is the one of the health in the bar at the top.</summary>
    public PlayerBlock(Control parent, Player player, Font font)
    {
        (_parent, _player) = (parent, player);
        _verb = new LyingVerb(parent, "CsUiToken", Skin.Flat(player.Character.NameColor)) { RingColor = HealthBarPatches.Coral };
        _figure = StandingFigure.On(_verb, parent, player);
        if (_figure == null)
        {
            _verb.Print(player.Character.IconTexture, PortraitPart);
        }
        Radius = _figure?.Radius ?? CreatureBases.RadiusFor(0f);
        parent.AddChild(Corner);
        _number = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _number.AddThemeFontOverride("font", font);
        Paper.PrintTitle(_number, Aspects.NumberColor);
        _number.AddThemeFontSizeOverride("font_size", 22);
        _number.AddThemeStyleboxOverride("normal", Skin.Plate);
        _number.Size = PlateSize;
        parent.AddChild(_number);
        _verb.Hang(_number, PlateGap);
    }

    /// <summary>The block of the own player during this run, once it is on the table.</summary>
    public static PlayerBlock? Own { get; set; }

    /// <summary>The radius of the disc at its full size.</summary>
    public float Radius { get; }

    /// <summary>How far the head of the character is above the block, at its full size.</summary>
    public float Height => _figure?.Height ?? 0f;

    /// <summary>The right corner that is nearest to the player. What is in it lies on the table.</summary>
    public Node2D Corner { get; } = new() { Name = "CsUiCorner" };

    /// <summary>The middle of the top of the block on the screen.</summary>
    public Vector2 Middle => _verb.Top.GlobalPosition;

    /// <summary>The middle of the plate with the health, in the parent.</summary>
    public Vector2 Plate => _number.Position + _number.Size / 2f;

    /// <summary>The part of the parent that the character covers.</summary>
    public Rect2? FigureArea => _figure?.Area;

    /// <summary>How much the block glows.</summary>
    public float Light
    {
        set
        {
            _light = value;
            _flash?.Kill();
            _verb.Light = value;
        }
    }

    /// <summary>Lights up for a moment, when something falls into it.</summary>
    public void Flash()
    {
        _flash?.Kill();
        Callable glow = Callable.From<float>(light => _verb.Light = light);
        _flash = _parent.CreateTween();
        _flash.TweenMethod(glow, _verb.Light, 1f, FlashTime);
        _flash.TweenMethod(glow, 1f, _light, GlowTime);
    }

    public void Play(string trigger) => _figure?.Play(trigger);

    /// <summary>Prints a label on the cloth below the plate.</summary>
    public void PrintBelow(Label label, float gap) => _verb.PrintOnCloth(label, gap);

    public void ShowHealth(int health)
    {
        Vector2 shown = new(health, _player.Creature.MaxHp);
        if (shown == _shown)
        {
            return;
        }
        _shown = shown;
        _verb.Ring = health / Mathf.Max(shown.Y, 1f);
        _number.Text = $"{health}/{_player.Creature.MaxHp}";
        _number.Size = LyingVerb.PlateFor(_number, PlateSize);
    }

    /// <summary>
    /// Lays the middle of its top at a place on the stage. Returns the area of the disc on the stage. The origin works as
    /// in <see cref="LyingVerb.Place"/>.
    /// </summary>
    public Rect2 Place(Vector2 stage, float scale, Vector2? origin = null)
    {
        float radius = Radius * scale;
        Rect2 disc = _verb.Place(stage, radius, origin);
        Vector2 from = origin ?? disc.Position;
        _figure?.Place(stage - from, scale);
        Corner.Transform = _verb.Top.Transform
            * new Transform2D(0f, Vector2.One * radius / CornerRadius, 0f, CornerPart * radius);
        return disc;
    }
}
