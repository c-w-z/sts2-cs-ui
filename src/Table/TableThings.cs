using System.Collections.Generic;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.TopBar;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// What replaces the vanilla bar while the table is on the screen. The deck and the map are things on the right side of
/// the table, which are still the vanilla buttons. The base of the player stands on the left while there is no fight.
/// Room, floor and boss lie on the map with the modifiers next to it, the ascension is a flame next to the health of the
/// player, and below the settings in the corner are the clock and the note that the game was saved. In the fight
/// with the Kaiser Crab, which covers the far side, the deck and the map lie in front of its right claw.
/// </summary>
internal sealed class TableThings
{
    // The icons of the bar are smaller on the table.
    private const float IconScale = 0.72f;
    private const float BarHeight = 80f;
    // The roll does not lie quite across: its right end is closer to the player at the far edge, and further away in front
    // of the crab. The first one matches how far the other one turns things on the screen.
    private const float RollSkew = 0.23f;
    private const float IconsTurn = 0.12f;

    // Modifiers lie in two rows.
    private const float ModifierPitch = 40f;
    private const float ModifiersGap = 10f;

    private const float FlameScale = 0.8f;
    private static readonly Vector2 FlameFromPlate = new(80f, 0f);
    // Vanilla hangs it on the lower right corner of the portrait. Here it is in the middle.
    private static readonly Vector4 FlameOffsets = new(15f, 13f, -15f, -13f);

    private static readonly Vector2 DeckPlace = new(752f, -470f);
    private static readonly Vector2 MapPlace = new(596f, -470f);
    // From the lower right corner of the screen.
    private static readonly Vector2 DeckInFront = new(-90f, -316f);
    private static readonly Vector2 MapInFront = new(-310f, -278f);

    private const float ClockScale = 0.8f;
    private const float ClockTop = 56f;
    private const float SavedTop = 124f;

    private readonly NTopBar _bar;
    private readonly Control _icons;
    private readonly Container _modifiers;
    private readonly Control _portrait;
    private readonly Control _flame;
    // Tells that there are no achievements in this run.
    private readonly Control _lock;
    private readonly Vector4 _flameInBar;
    private readonly TableThing _deck;
    private readonly TableThing _map;
    private readonly PlayerToken _token;
    private readonly List<CanvasItem> _hidden = new();
    private bool _isOnTable;
    private bool _areInFront;
    private (float Pan, float Drop, Vector2 View) _placed;

    public TableThings(NGlobalUi ui)
    {
        _bar = ui.TopBar;
        // The icons lie on the map, which is one of the buttons on the right.
        _bar.MoveChild(_bar.LeftContainer, _bar.RightContainer.GetIndex());
        _icons = _bar.LeftContainer.GetNode<Control>("RoomIcons");
        _modifiers = _bar.GetNode<Container>("%Modifiers");
        _portrait = _bar.LeftContainer.GetNode<Control>("PortraitContainer");
        _flame = _bar.GetNode<Control>("%AscensionIcon");
        _lock = _bar.GetNode<Control>("%AchievementLock");
        Padlock.Print((TextureRect)_lock, Aspects.NumberColor);
        _flameInBar = OffsetsOf(_flame);
        _deck = new TableThing(_bar.Deck, TableThing.Kind.Deck, new Vector2(46f, 62f), 30f);
        _map = new TableThing(_bar.Map, TableThing.Kind.Map, new Vector2(110f, 31f), 48f);
        _token = new PlayerToken(ui);
        _bar.RightContainer.SortChildren += Place;
        // Vanilla slides the bar away for some pages and back after them, but the table stays where it is.
        _bar.ItemRectChanged += Place;
        _bar.LeftContainer.SortChildren += PlaceIcons;
        _modifiers.SortChildren += PlaceIcons;
        // They cover a part of the map, which can be opened there as well.
        foreach (NClickableControl icon in new NClickableControl[] { _bar.RoomIcon, _bar.FloorIcon, _bar.BossIcon })
        {
            icon.Released += _ => PressMap();
            // They are a part of the map, so it is what lights up.
            icon.MouseEntered += () => _map.SetLit(true);
            icon.MouseExited += () => _map.SetLit(false);
        }
    }

    private void PressMap()
    {
        if (_isOnTable && _bar.Map.IsEnabled)
        {
            _bar.Map.ForceClick();
        }
    }

    /// <summary>How much room the modifiers need at the far edge, left of the map.</summary>
    public float ModifiersWidth => _modifiers.Visible ? ModifierColumns * ModifierPitch + ModifiersGap : 0f;

    private int ModifierColumns => (_modifiers.GetChildCount() + 1) / 2;

    private static Vector4 OffsetsOf(Control part) => new(part.OffsetLeft, part.OffsetTop, part.OffsetRight, part.OffsetBottom);

    private static void SetOffsets(Control part, Vector4 offsets) =>
        (part.OffsetLeft, part.OffsetTop, part.OffsetRight, part.OffsetBottom) = (offsets.X, offsets.Y, offsets.Z, offsets.W);

    public void SetOnTable(bool isOnTable)
    {
        _isOnTable = isOnTable;
        _bar.GetNode<CanvasItem>("%BgImage").Visible = !isOnTable;
        if (isOnTable)
        {
            Hide(_bar.LeftContainer.GetNodeOrNull<CanvasItem>("CsUiWho"));
            Hide(_bar.Hp);
            // The character stands on the table. Only the ascension and the lock are left of the portrait.
            foreach (CanvasItem part in _flame.GetParent().GetChildren().OfType<CanvasItem>()
                .Where(part => part != _flame && part != _lock))
            {
                Hide(part);
            }
            SetOffsets(_flame, FlameOffsets);
        }
        else
        {
            foreach (CanvasItem part in _hidden)
            {
                part.Visible = true;
            }
            _hidden.Clear();
            SetOffsets(_flame, _flameInBar);
            _portrait.Visible = true;
            _portrait.Modulate = Colors.White;
            _bar.LeftContainer.QueueSort();
            _modifiers.GetParent<Container>().QueueSort();
            _modifiers.QueueSort();
        }
        _deck.SetOnTable(isOnTable);
        _map.SetOnTable(isOnTable);
        _token.IsShown = false;
        _bar.RightContainer.QueueSort();
    }

    /// <summary>Lays the deck and the map near the player, or back at the far edge.</summary>
    public void SetInFront(bool areInFront)
    {
        if (_areInFront != areInFront)
        {
            _areInFront = areInFront;
            Place();
        }
    }

    private void Hide(CanvasItem? part)
    {
        if (part is { Visible: true })
        {
            part.Visible = false;
            _hidden.Add(part);
        }
    }

    /// <summary>The row above the player's character, in stage pixels.</summary>
    public float Head => _token.Head;

    public void Update(bool hasToken, float delta)
    {
        _token.IsShown = hasToken;
        _token.Update(delta);
        PlaceFlame();
        (float Pan, float Drop, Vector2 View) now = (TableView.Pan, TableView.Drop, _bar.GetViewportRect().Size);
        if (_placed != now)
        {
            _placed = now;
            Place();
        }
    }

    /// <summary>The flame follows the plate with the health of the player.</summary>
    private void PlaceFlame()
    {
        Vector2? plate = _token.Plate;
        float shown = 1f;
        if (plate == null && !FarSide.IsEnding && NCombatRoom.Instance?.CreatureNodes
            .FirstOrDefault(node => LocalContext.IsMe(node.Entity)) is { } player)
        {
            CanvasItem display = player.GetNode<CanvasItem>("%HealthBar");
            Control number = player.GetNode<Control>("%HealthBar/%HealthBar/%HpLabel");
            shown = display.Visible ? display.Modulate.A : 0f;
            plate = number.GetGlobalTransform() * (number.Size / 2f) + PlayerEntrance.OffsetOf(player);
        }
        _portrait.Visible = (_flame.Visible || _lock.Visible) && plate != null;
        if (_portrait.Visible)
        {
            _portrait.Modulate = new Color(1f, 1f, 1f, shown);
            _portrait.Scale = Vector2.One * FlameScale;
            _portrait.GlobalPosition = plate!.Value + FlameFromPlate - _portrait.Size * FlameScale / 2f;
        }
    }

    private void PlaceIcons()
    {
        if (!_isOnTable)
        {
            return;
        }
        // Vanilla stretches it over the rest of the bar, where it would take the pointer from the cards.
        _icons.Size = new Vector2(_icons.GetCombinedMinimumSize().X, BarHeight);
        Vector2 half = _icons.Size * IconScale / 2f;
        _icons.Scale = Vector2.One * IconScale;
        float turn = _areInFront ? -IconsTurn : IconsTurn;
        _icons.Rotation = turn;
        _icons.GlobalPosition = _map.Area.GetCenter() - half.Rotated(turn);

        int columns = ModifierColumns;
        _modifiers.Scale = Vector2.One * IconScale;
        _modifiers.GlobalPosition = new Vector2(
            _map.Area.Position.X - ModifiersGap - columns * ModifierPitch,
            _map.Area.GetCenter().Y - (ModifierPitch + BarHeight * IconScale) / 2f);
        for (int i = 0; i < _modifiers.GetChildCount(); i++)
        {
            _modifiers.GetChild<Control>(i).Position = new Vector2(i % columns, i / columns) * ModifierPitch / IconScale;
        }
    }

    // Leave the clock and pause button their corner even when the table is narrower.
    public static float CornerInset(float width) => Mathf.Max(0f, 960f - width / 2f);

    private void Place()
    {
        if (!_isOnTable)
        {
            return;
        }
        Vector2 corner = _bar.GetViewportRect().Size / 2f;
        Vector2 inset = new(CornerInset(corner.X * 2f) * (1f - LookingUp.Part), 0f);
        _deck.Place(_areInFront ? corner + DeckInFront : DeckPlace - inset);
        _map.SetSkew(_areInFront ? RollSkew : -RollSkew);
        _map.Place(_areInFront ? corner + MapInFront : MapPlace - inset);
        PlaceIcons();
        Control clock = _bar.Timer;
        clock.Scale = Vector2.One * ClockScale;
        clock.Position = new Vector2(_bar.Pause.Position.X + _bar.Pause.Size.X - clock.Size.X * ClockScale, ClockTop);
        Control saved = _bar.RightContainer.GetNode<Control>("SaveIndicator");
        saved.Scale = Vector2.One * ClockScale;
        saved.Position = new Vector2(_bar.Pause.Position.X + _bar.Pause.Size.X - saved.Size.X * ClockScale, SavedTop);
    }
}

/// <summary>A vanilla button of the bar as a thing on the table.</summary>
internal sealed class TableThing
{
    /// <summary>Matches table_thing.gdshader.</summary>
    public enum Kind
    {
        Deck,
        Map,
    }

    // Room for the light and the shadow.
    private const float Margin = 26f;
    private static readonly Vector2 PlateSize = new(52f, 26f);
    private static readonly Shader Look = Skin.LoadShader("table_thing");

    private readonly NTopBarButton _button;
    private readonly Control _holder;
    private readonly ColorRect _thing;
    private readonly ShaderMaterial _material;
    private readonly Vector2 _extent;
    private readonly float _height;
    private readonly MegaLabel? _count;
    private readonly Vector2 _leastSize;
    private Vector4 _countOffsets;

    /// <summary>The extent is half of its size on the table.</summary>
    public TableThing(NTopBarButton button, Kind kind, Vector2 extent, float height)
    {
        _button = button;
        _extent = extent;
        _height = height;
        _holder = button.GetNode<Control>("Control");
        _leastSize = button.CustomMinimumSize;
        _count = button.GetNodeOrNull<MegaLabel>("DeckCardCount");
        _material = new ShaderMaterial { Shader = Look };
        _material.SetShaderParameter("kind", (int)kind);
        _thing = new ColorRect
        {
            Name = "CsUiThing",
            Material = _material,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        _holder.AddChild(_thing);
        button.MouseEntered += () => SetLit(true);
        button.MouseExited += () => SetLit(false);
    }

    /// <summary>Where it is on the screen.</summary>
    public Rect2 Area { get; private set; }

    public void SetLit(bool isLit) => _material.SetShaderParameter("lit", isLit ? 0.9f : 0f);

    /// <summary>How much deeper the right end of the map lies than the left one.</summary>
    public void SetSkew(float skew) => _material.SetShaderParameter("skew", skew);

    public void SetOnTable(bool isOnTable)
    {
        _thing.Visible = isOnTable;
        _button.CustomMinimumSize = isOnTable ? Vector2.Zero : _leastSize;
        foreach (string part in new[] { "CsUiPill", "Icon" })
        {
            _holder.GetNode<CanvasItem>(part).SelfModulate = isOnTable ? Colors.Transparent : Colors.White;
        }
        if (_count == null)
        {
            return;
        }
        if (isOnTable)
        {
            _countOffsets = new Vector4(_count.OffsetLeft, _count.OffsetTop, _count.OffsetRight, _count.OffsetBottom);
        }
        else
        {
            (_count.OffsetLeft, _count.OffsetTop, _count.OffsetRight, _count.OffsetBottom) =
                (_countOffsets.X, _countOffsets.Y, _countOffsets.Z, _countOffsets.W);
        }
    }

    /// <summary>Puts the middle of the thing somewhere on the stage.</summary>
    public void Place(Vector2 place)
    {
        Vector2 view = _button.GetViewportRect().Size;
        float depth = TableView.DepthAt(place.Y, 0f);
        float unit = depth / TableView.Focal;
        float far = TableView.RowAt(depth + _extent.Y, _height);
        float near = TableView.RowAt(depth - _extent.Y, 0f);
        float x = place.X * unit - TableView.Pan;
        Rect2 body = new((x - _extent.X) / unit, far, _extent.X * 2f / unit, near - far);
        Vector2 middle = view / 2f + new Vector2(0f, TableView.Drop);
        Area = new Rect2(body.Position + middle, body.Size);
        Rect2 area = body.Grow(Margin);
        _button.Position = body.Position + middle - _button.GetParent<Control>().GlobalPosition;
        _button.Size = body.Size;
        _material.SetShaderParameter("origin", area.Position);
        _material.SetShaderParameter("size", area.Size);
        _material.SetShaderParameter("footprint", new Vector4(x, depth, _extent.X, _extent.Y));
        _material.SetShaderParameter("height", _height);
        _thing.Size = area.Size;
        _thing.Position = area.Position + middle - _button.GlobalPosition - _holder.Position;
        _holder.PivotOffset = _button.Size / 2f;
        if (_count != null)
        {
            // Under the edge that is nearest to the player, like the labels of the blocks.
            float front = x * TableView.Focal / (depth - _extent.Y);
            _count.GlobalPosition = middle + new Vector2(front - PlateSize.X / 2f, near - 10f);
            _count.Size = PlateSize;
        }
    }
}
