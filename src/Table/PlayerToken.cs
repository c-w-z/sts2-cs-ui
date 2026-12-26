using System.Collections.Generic;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Runs;

namespace CsUi;

/// <summary>
/// The base of the player with the health around it, for the time between fights. The character stands on it, except in
/// multiplayer, where the list of players needs the room. In front of a painting everything is smaller and further to the
/// left, on the strip of the table that is left there. <see cref="PlayerEntrance"/> takes it to its place in a fight.
/// </summary>
internal sealed class PlayerToken
{
    /// <summary>The middle of the top of the base, in stage pixels.</summary>
    private static readonly Vector2 Top = new(-738f, 262f);

    // The illustration of an event begins at the same place on the stage even on a narrow screen.
    public static Vector2 AtWidth(float width) => Top with { X = Mathf.Max(Top.X, (EventPage.Left - width / 2f) / 2f) };

    // The same on the strip in front of a painting, from the left side of the screen, and how much smaller it is there.
    private static readonly Vector2 TopInStrip = new(106f, -471f);
    private const float ScaleInStrip = 0.78f;
    private const float LargestInStrip = 84f;

    private const float IconSize = 104f;
    private const float AboveHead = 46f;
    // Where health comes from when the player pressed nothing.
    private const float Aside = 170f;
    private static readonly Vector2 PlateSize = new(112f, 30f);

    private readonly NTopBar _bar;
    private readonly Font _font;
    private readonly Control _holder;
    private readonly StoneBlock _block = new("CsUiToken", MainColor.Neutral);
    private readonly Label _number;
    private readonly List<FlyingCard> _healing = new();
    private Player? _player;
    private NCreatureVisuals? _figure;
    // Vanilla plays the animations of creatures with this.
    private CreatureAnimator? _animator;
    private TextureRect? _picture;
    private Tween? _light;
    private float _radius;
    private Vector2 _view;
    private float _pan;
    private float _drop;
    // Where the middle of the top is now, without the slide of the table, and the scale of everything.
    private Vector2 _top = Top;
    private float _scale = 1f;
    private int _health;
    private Vector2 _shown = new(-1f, 0f);

    public PlayerToken(NGlobalUi ui)
    {
        _bar = ui.TopBar;
        _font = _bar.GetNode<Label>("%HpLabel").GetThemeFont("font");
        _holder = new Control { Name = "CsUiPlayer", Visible = false };
        ui.RelicInventory.AddSibling(_holder);
        _holder.AddChild(_block.Node);
        // Tweens need a value to start from.
        _block.Material.SetShaderParameter("lit", 0f);
        _number = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _number.AddThemeFontOverride("font", _font);
        Paper.PrintTitle(_number, Aspects.NumberColor);
        _number.AddThemeFontSizeOverride("font_size", 22);
        _number.AddThemeStyleboxOverride("normal", Skin.Plate);
        _holder.AddChild(_number);
        _holder.MouseEntered += () =>
        {
            HoverTip tip = new(
                new LocString("static_hover_tips", "HIT_POINTS.title"),
                new LocString("static_hover_tips", "HIT_POINTS.description"));
            NHoverTipSet.CreateAndShow(_holder, tip)?.SetGlobalPosition(_holder.GlobalPosition + new Vector2(_holder.Size.X, 0f));
        };
        _holder.MouseExited += () => NHoverTipSet.Remove(_holder);
    }

    /// <summary>Healing that may have happened before the player could see it.</summary>
    public static int Missed { private get; set; }

    public bool IsShown
    {
        set
        {
            if (_holder.Visible != value)
            {
                _holder.Visible = value;
                NHoverTipSet.Remove(_holder);
                // What happened in the meantime is not brought by small cards.
                _health = _player?.Creature.CurrentHp ?? 0;
                Clear();
                _animator?.SetTrigger("Idle");
            }
        }
    }

    /// <summary>The middle of the plate with the health on the screen, while it is there.</summary>
    public Vector2? Plate => _holder.IsVisibleInTree() ? _holder.Position + _number.Position + _number.Size / 2f : null;

    /// <summary>The row above the head of the character where there is no painting, in stage pixels.</summary>
    public float Head => _figure == null ? Top.Y : Top.Y + _figure.Bounds.Position.Y * CameraPatches.Zoom;

    private void Clear()
    {
        foreach (FlyingCard card in _healing)
        {
            card.Remove();
        }
        _healing.Clear();
    }

    private void MakeFigure(Player player)
    {
        _player = player;
        _health = player.Creature.CurrentHp;
        _block.Material.SetShaderParameter("health_color", HealthBarPatches.Coral);
        if (player.RunState.Players.Count == 1 && player.Creature.CreateVisuals() is { } figure)
        {
            _figure = figure;
            _holder.AddChild(figure);
            _holder.MoveChild(figure, _block.Node.GetIndex() + 1);
            figure.Bounds.Visible = false;
            figure.Scale = Vector2.One * CameraPatches.Zoom;
            if (figure.HasSpineAnimation)
            {
                _animator = player.Character.GenerateAnimator(figure.SpineBody!, player.Creature);
            }
            _block.Material.SetShaderParameter("flat_color", Skin.Flat(player.Character.CardPool.DeckEntryCardColor));
            _block.Material.SetShaderParameter("occupied", 1f);
            _radius = CreatureBases.RadiusFor(figure.Bounds.Size.X) * CameraPatches.Zoom;
            return;
        }
        _block.Material.SetShaderParameter("flat_color", Skin.Flat(player.Character.NameColor));
        _radius = CreatureBases.RadiusFor(0f);
        _picture = new TextureRect
        {
            Texture = player.Character.IconTexture,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = Vector2.One * IconSize,
        };
        _holder.AddChild(_picture);
        _holder.MoveChild(_picture, _block.Node.GetIndex() + 1);
    }

    public void Update(float delta)
    {
        if (!_holder.Visible)
        {
            return;
        }
        Layers.Put(_holder, Layers.Lying);
        if (_player == null)
        {
            MakeFigure(LocalContext.GetMe(RunManager.Instance.DebugOnlyGetState()!)!);
        }
        Vector2 view = _holder.GetViewportRect().Size;
        if (view != _view || _pan != TableView.Pan || _drop != TableView.Drop)
        {
            (_view, _pan, _drop) = (view, TableView.Pan, TableView.Drop);
            Place();
        }
        int health = _player!.Creature.CurrentHp;
        int healed = health > _health ? health - _health : _healing.Count == 0 ? Missed : 0;
        Missed = 0;
        if (healed > 0)
        {
            TextureRect picture = SmallCard.MakePicture(LicensedArt.Health);
            Vector2 from = LastClick.Place ?? _view / 2f + _top + new Vector2(Aside, _drop);
            _healing.Add(new FlyingCard(_holder, _font, picture, LicensedArt.HealthColor, healed, from));
        }
        else if (health < _health && health > 0)
        {
            _animator?.SetTrigger("Hit");
        }
        _health = health;
        Show(health - Heal(delta));
    }

    /// <summary>
    /// Health comes as small cards that fall into the character from above. Returns how much is still on its way.
    /// </summary>
    private int Heal(float delta)
    {
        int coming = 0;
        float height = (Top.Y - Head) * _scale;
        Vector2 head = _view / 2f + _top + new Vector2(TableView.PanAt(_top.Y), _drop - height - AboveHead);
        for (int i = _healing.Count - 1; i >= 0; i--)
        {
            if (_healing[i].Fly(head, new Vector2(0f, AboveHead + height / 2f), delta))
            {
                coming += _healing[i].Amount;
                continue;
            }
            _healing[i].Remove();
            _healing.RemoveAt(i);
            _light?.Kill();
            _light = _holder.CreateTween();
            _light.TweenProperty(_block.Material, "shader_parameter/lit", 1f, 0.08);
            _light.TweenProperty(_block.Material, "shader_parameter/lit", 0f, 0.5);
        }
        return coming;
    }

    private void Show(int health)
    {
        Vector2 shown = new(health, _player!.Creature.MaxHp);
        if (shown == _shown)
        {
            return;
        }
        _shown = shown;
        float part = health / Mathf.Max(shown.Y, 1f);
        _block.Material.SetShaderParameter("health", new Vector4(part, part, 0f, part));
        _number.Text = $"{health}/{_player.Creature.MaxHp}";
    }

    private void Place()
    {
        float up = LookingUp.Part;
        Vector2 place = AtWidth(_view.X);
        _top = place.Lerp(TopInStrip - new Vector2(_view.X / 2f, 0f), up);
        float smaller = Mathf.Min(ScaleInStrip, LargestInStrip / _radius);
        float room = _view.X / 2f + place.X - 12f;
        _scale = Mathf.Lerp(Mathf.Min(1f, room / _radius), smaller, up);
        Vector2 top = _top + new Vector2(TableView.PanAt(_top.Y), 0f);
        // The area is as large as the disc, so that the map can be dragged right above it.
        Rect2 disc = _block.Place(top, _radius * _scale, Vector2.Zero);
        Vector2 corner = top - disc.Position;
        _block.Node.Position -= disc.Position;
        _holder.Position = _view / 2f + disc.Position + new Vector2(0f, _drop);
        _holder.Size = disc.Size;
        if (_picture != null)
        {
            _picture.Scale = TableView.Lying(_scale, _top.Y);
            _picture.Position = corner - _picture.Size * _picture.Scale / 2f;
        }
        if (_figure != null)
        {
            Rect2 body = _figure.Bounds.GetRect();
            _figure.Scale = Vector2.One * CameraPatches.Zoom * _scale;
            _figure.Position = corner + new Vector2(-body.GetCenter().X * _figure.Scale.X, CreatureBases.FeetForward * _scale);
        }
        _number.Size = PlateSize;
        _number.Position = new Vector2(disc.Size.X / 2f - PlateSize.X / 2f, _holder.Size.Y - PlateSize.Y / 2f);
    }
}
