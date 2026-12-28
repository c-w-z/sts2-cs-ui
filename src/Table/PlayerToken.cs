using System.Collections.Generic;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Runs;

namespace CsUi;

/// <summary>
/// The base of the player with the health around it, for the time between fights. The character stands on it. In front of
/// a painting everything is smaller and further to the left, on the strip of the table that is left there.
/// <see cref="PlayerEntrance"/> takes it to its place in a fight.
/// </summary>
internal sealed class PlayerToken
{
    /// <summary>The middle of the top of the base, in stage pixels.</summary>
    private static readonly Vector2 Top = new(-738f, 262f);

    // The illustration of an event begins at the same place on the stage even on a narrow screen.
    public static Vector2 AtWidth(float width) => Top with { X = Mathf.Max(Top.X, (EventPage.Left - width / 2f) / 2f) };

    /// <summary>How large the block of another player looks at a stage row, compared to the own one.</summary>
    public static float ScaleAt(float row) => TableView.Towards(1f, Top.Y, row);

    // The same on the strip in front of a painting, from the left side of the screen, and how much smaller it is there.
    private static readonly Vector2 TopInStrip = new(106f, -471f);
    private const float ScaleInStrip = 0.78f;
    private const float LargestInStrip = 84f;

    private const float AboveHead = 46f;
    // Where health comes from when the player pressed nothing.
    private const float Aside = 170f;

    private readonly NTopBar _bar;
    private readonly Font _font;
    private readonly Control _holder;
    private readonly List<FlyingCard> _healing = new();
    private Player? _player;
    private PlayerBlock? _block;
    private Vector2 _view;
    private float _pan;
    private float _drop;
    // Where the middle of the top is now, without the slide of the table, and the scale of everything.
    private Vector2 _top = Top;
    private float _scale = 1f;
    private int _health;

    public PlayerToken(NGlobalUi ui)
    {
        _bar = ui.TopBar;
        _font = _bar.GetNode<Label>("%HpLabel").GetThemeFont("font");
        _holder = new Control { Name = "CsUiPlayer", Visible = false };
        ui.RelicInventory.AddSibling(_holder);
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
                _block?.Play("Idle");
            }
        }
    }

    /// <summary>The middle of the plate with the health on the screen, while it is there.</summary>
    public Vector2? Plate => _block != null && _holder.IsVisibleInTree() ? _holder.Position + _block.Plate : null;

    /// <summary>The row above the head of the character where there is no painting, in stage pixels.</summary>
    public float Head => Top.Y - (_block?.Height ?? 0f);

    private void Clear()
    {
        foreach (FlyingCard card in _healing)
        {
            card.Remove();
        }
        _healing.Clear();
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
            _player = LocalContext.GetMe(RunManager.Instance.DebugOnlyGetState()!)!;
            _health = _player.Creature.CurrentHp;
            PlayerBlock.Own = _block = new PlayerBlock(_holder, _player, _font);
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
            Glyph drawing = LicensedArt.Health;
            Vector2 from = LastClick.Place ?? _view / 2f + _top + new Vector2(Aside, _drop);
            TextureRect picture = SmallCard.MakePicture(drawing);
            _healing.Add(new FlyingCard(_holder, _font, picture, drawing.Color, drawing.Ground, healed, from));
        }
        else if (health < _health && health > 0)
        {
            _block?.Play("Hit");
        }
        _health = health;
        _block!.ShowHealth(health - Heal(delta));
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
            _block!.Flash();
        }
        return coming;
    }

    private void Place()
    {
        float up = LookingUp.Part;
        Vector2 place = AtWidth(_view.X);
        _top = place.Lerp(TopInStrip - new Vector2(_view.X / 2f, 0f), up);
        float smaller = Mathf.Min(ScaleInStrip, LargestInStrip / PlayerBlock.Radius);
        float room = _view.X / 2f + place.X - 12f;
        _scale = Mathf.Lerp(Mathf.Min(1f, room / PlayerBlock.Radius), smaller, up);
        Vector2 top = _top + new Vector2(TableView.PanAt(_top.Y), 0f);
        // The area is as large as the disc, so that the map can be dragged right above it.
        Rect2 disc = _block!.Place(top, _scale);
        _holder.Position = _view / 2f + disc.Position + new Vector2(0f, _drop);
        _holder.Size = disc.Size;
    }
}
