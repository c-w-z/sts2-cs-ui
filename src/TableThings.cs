using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.TopBar;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// What replaces the vanilla bar while the table is on the screen. The deck and the map are things on the right side of
/// the table, which are still the vanilla buttons. The base of the player stands on the left while there is no fight.
/// Floor, boss, clock and settings stay in the corners, without a bar behind them.
/// </summary>
internal sealed class TableThings
{
    private readonly NTopBar _bar;
    private readonly TableThing _deck;
    private readonly TableThing _map;
    private readonly PlayerToken _token;
    private readonly List<CanvasItem> _hidden = new();
    private bool _isOnTable;
    private float _pan;

    public TableThings(NGlobalUi ui)
    {
        _bar = ui.TopBar;
        _deck = new TableThing(_bar.Deck, TableThing.Kind.Deck, new Vector2(752f, -402f), new Vector2(46f, 62f), 30f);
        _map = new TableThing(_bar.Map, TableThing.Kind.Map, new Vector2(596f, -402f), new Vector2(72f, 17f), 34f);
        _token = new PlayerToken(ui);
        _bar.RightContainer.SortChildren += Place;
    }

    public void SetOnTable(bool isOnTable)
    {
        _isOnTable = isOnTable;
        _bar.GetNode<CanvasItem>("%BgImage").Visible = !isOnTable;
        if (isOnTable)
        {
            Hide(_bar.LeftContainer.GetNodeOrNull<CanvasItem>("CsUiWho"));
            Hide(_bar.Hp);
            // The portrait also tells the ascension.
            if (!_bar.GetNode<CanvasItem>("%AscensionIcon").Visible)
            {
                Hide(_bar.LeftContainer.GetNode<CanvasItem>("PortraitContainer"));
            }
        }
        else
        {
            foreach (CanvasItem part in _hidden)
            {
                part.Visible = true;
            }
            _hidden.Clear();
        }
        _deck.SetOnTable(isOnTable);
        _map.SetOnTable(isOnTable);
        _token.IsShown = false;
        _bar.RightContainer.QueueSort();
    }

    private void Hide(CanvasItem? part)
    {
        if (part is { Visible: true })
        {
            part.Visible = false;
            _hidden.Add(part);
        }
    }

    public void Update(bool isMapOpen)
    {
        _token.IsShown = isMapOpen;
        _token.Update();
        if (_pan != TableView.Pan)
        {
            _pan = TableView.Pan;
            _deck.Place();
            _map.Place();
        }
    }

    private void Place()
    {
        if (!_isOnTable)
        {
            return;
        }
        _deck.Place();
        _map.Place();
        Control clock = _bar.Timer;
        clock.Position = clock.Position with { X = _bar.Pause.Position.X - clock.Size.X - 8f };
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
    private readonly Vector2 _place;
    private readonly Vector2 _extent;
    private readonly float _height;
    private readonly MegaLabel? _count;
    private Vector4 _countOffsets;

    /// <summary>The place is the middle of the thing on the stage, the extent is half of its size on the table.</summary>
    public TableThing(NTopBarButton button, Kind kind, Vector2 place, Vector2 extent, float height)
    {
        _button = button;
        _place = place;
        _extent = extent;
        _height = height;
        _holder = button.GetNode<Control>("Control");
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
        button.MouseEntered += () => _material.SetShaderParameter("lit", 0.9f);
        button.MouseExited += () => _material.SetShaderParameter("lit", 0f);
    }

    public void SetOnTable(bool isOnTable)
    {
        _thing.Visible = isOnTable;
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

    public void Place()
    {
        Vector2 view = _button.GetViewportRect().Size;
        float depth = TableView.DepthAt(_place.Y, 0f);
        float unit = depth / TableView.Focal;
        float far = TableView.RowAt(depth + _extent.Y, _height);
        float near = TableView.RowAt(depth - _extent.Y, 0f);
        float x = _place.X * unit - TableView.Pan;
        Rect2 body = new((x - _extent.X) / unit, far, _extent.X * 2f / unit, near - far);
        Rect2 area = body.Grow(Margin);
        _button.Position = body.Position + view / 2f - _button.GetParent<Control>().GlobalPosition;
        _button.Size = body.Size;
        _material.SetShaderParameter("origin", area.Position);
        _material.SetShaderParameter("size", area.Size);
        _material.SetShaderParameter("footprint", new Vector4(x, depth, _extent.X, _extent.Y));
        _material.SetShaderParameter("height", _height);
        _thing.Size = area.Size;
        _thing.Position = area.Position + view / 2f - _button.GlobalPosition - _holder.Position;
        _holder.PivotOffset = _button.Size / 2f;
        if (_count != null)
        {
            _count.GlobalPosition = _button.GlobalPosition + new Vector2((body.Size.X - PlateSize.X) / 2f, body.Size.Y - 10f);
            _count.Size = PlateSize;
        }
    }
}

/// <summary>The base of the player with the health around it, for the time between fights.</summary>
internal sealed class PlayerToken
{
    private const float Radius = 92f;
    private const float IconSize = 104f;
    private static readonly Vector2 Top = new(-738f, 262f);
    private static readonly Vector2 PlateSize = new(112f, 30f);

    private readonly NTopBar _bar;
    private readonly Control _holder;
    private readonly StoneBlock _block = new("CsUiToken", MainColor.Neutral);
    private readonly TextureRect _picture;
    private readonly Label _number;
    private Vector2 _view;
    private float _pan;
    private Player? _player;
    private float _health = -1f;

    public PlayerToken(NGlobalUi ui)
    {
        _bar = ui.TopBar;
        _holder = new Control { Name = "CsUiPlayer", Visible = false };
        ui.RelicInventory.AddSibling(_holder);
        _holder.AddChild(_block.Node);
        _picture = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = Vector2.One * IconSize,
        };
        _holder.AddChild(_picture);
        _number = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _number.AddThemeFontOverride("font", _bar.GetNode<Label>("%HpLabel").GetThemeFont("font"));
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

    public bool IsShown
    {
        set
        {
            if (_holder.Visible != value)
            {
                _holder.Visible = value;
                NHoverTipSet.Remove(_holder);
            }
        }
    }

    public void Update()
    {
        if (!_holder.Visible)
        {
            return;
        }
        if (_player == null)
        {
            _player = LocalContext.GetMe(MegaCrit.Sts2.Core.Runs.RunManager.Instance.DebugOnlyGetState()!)!;
            _picture.Texture = _player.Character.IconTexture;
            _block.Material.SetShaderParameter("flat_color", Skin.Flat(_player.Character.NameColor));
            _block.Material.SetShaderParameter("health_color", HealthBarPatches.Coral);
        }
        Vector2 view = _holder.GetViewportRect().Size;
        if (view != _view || _pan != TableView.Pan)
        {
            _view = view;
            _pan = TableView.Pan;
            Place();
        }
        float health = _player.Creature.CurrentHp / Mathf.Max(_player.Creature.MaxHp, 1f);
        if (!Mathf.IsEqualApprox(health, _health))
        {
            _health = health;
            _block.Material.SetShaderParameter("health", new Vector4(health, health, 0f, health));
        }
        string text = _bar.GetNode<Label>("%HpLabel").Text;
        if (_number.Text != text)
        {
            _number.Text = text;
        }
    }

    private void Place()
    {
        Vector2 middle = _view / 2f;
        Vector2 top = Top + new Vector2(TableView.PanAt(Top.Y), 0f);
        Rect2 disc = _block.Place(top, Radius, top - new Vector2(Radius, Radius));
        _holder.Position = middle + top - new Vector2(Radius, Radius);
        _holder.Size = new Vector2(Radius * 2f, disc.End.Y - Top.Y + Radius);
        _picture.Scale = TableView.Lying(1f, Top.Y);
        _picture.Position = new Vector2(Radius, Radius) - _picture.Size * _picture.Scale / 2f;
        _number.Size = PlateSize;
        _number.Position = new Vector2(Radius - PlateSize.X / 2f, _holder.Size.Y - PlateSize.Y / 2f);
    }
}
