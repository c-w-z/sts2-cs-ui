using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.InspectScreens;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;

namespace CsUi;

/// <summary>
/// The relics that there is no room for lie below each other in a pile. This is the card on top of it, with their number.
/// A click spreads them out in the middle of the table until the next click.
/// </summary>
internal sealed class RelicPile
{
    private const int CountSize = 34;
    private const float IconSize = 44f;
    private const float ShadeAlpha = 0.7f;
    private const float ShadeSpeed = 5f;

    // How thick the pile looks: the top card is a little higher than its place, and a few cards show below it.
    private const float Thickness = 9f;
    private const int Layers = 3;

    // Where the relics are spread out, in stage pixels: the rows, and the middle of the first and the last card.
    private const float FirstRow = -250f;
    private const float LastRow = 330f;
    private const float Left = -354f;
    private const float Right = 514f;

    private static readonly Vector2[] IconPlaces = [new(27f, 28f), new(65f, 34f), new(42f, 58f)];
    private static readonly Color Slate = new("8fa6a3");

    private readonly NGlobalUi _ui;
    private readonly Control _holder;
    private readonly SmallCard _card;
    private readonly TextureRect[] _icons = new TextureRect[3];
    private readonly ColorRect _shade;
    private readonly List<Vector2> _spread = new();
    private List<RelicModel> _relics = new();
    private IScreenContext? _screen;

    public bool IsOpen { get; private set; }

    /// <summary>Whether everything else is dark because the relics are spread out.</summary>
    public bool IsShading => _shade.Visible;

    public RelicPile(NGlobalUi ui, Font font)
    {
        _ui = ui;
        _holder = new Control { Name = "CsUiPile", Visible = false };
        ui.RelicInventory.AddSibling(_holder);
        _card = new SmallCard(_holder, font, CountSize) { IsShown = true };
        for (int i = 0; i < _icons.Length; i++)
        {
            _icons[i] = new TextureRect
            {
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Size = Vector2.One * IconSize,
                Position = IconPlaces[i] - Vector2.One * IconSize / 2f,
            };
            _holder.AddChild(_icons[i]);
        }
        _holder.MouseEntered += () => _card.IsHeld = true;
        _holder.MouseExited += () => _card.IsHeld = false;
        _holder.GuiInput += input => Toggle(_holder, input);

        _shade = new ColorRect { Name = "CsUiPileShade", Color = Colors.Black, Modulate = Colors.Transparent, Visible = false };
        ui.AddChild(_shade);
        ui.MoveChild(_shade, ui.RelicInventory.GetIndex());
        _shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _shade.GuiInput += input => Toggle(_shade, input);
    }

    private void Toggle(Control clicked, InputEvent input)
    {
        if (input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right })
        {
            return;
        }
        clicked.AcceptEvent();
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    private void Open()
    {
        IsOpen = true;
        _screen = ActiveScreenContext.Instance.GetCurrentScreen();
        NHotkeyManager.Instance!.PushHotkeyPressedBinding(MegaInput.cancel, _holder, Close, 0L);
        NHotkeyManager.Instance!.PushHotkeyPressedBinding(MegaInput.pauseAndBack, _holder, Close, 0L);
    }

    public void Close()
    {
        if (IsOpen)
        {
            IsOpen = false;
            NHotkeyManager.Instance!.RemoveHotkeyPressedBinding(MegaInput.cancel, _holder, Close);
            NHotkeyManager.Instance!.RemoveHotkeyPressedBinding(MegaInput.pauseAndBack, _holder, Close);
        }
    }

    /// <summary>Call this every frame with the relics in the pile, or none if there is no pile.</summary>
    public void Update(List<RelicModel> relics, Vector2 place, float delta)
    {
        IScreenContext? screen = ActiveScreenContext.Instance.GetCurrentScreen();
        // A relic that is looked at closely comes back to where it was.
        if (relics.Count == 0 || (screen != _screen && screen is not NInspectRelicScreen))
        {
            Close();
        }
        _shade.Modulate = _shade.Modulate with { A = Mathf.MoveToward(_shade.Modulate.A, IsOpen ? ShadeAlpha : 0f, delta * ShadeSpeed) };
        _shade.Visible = _shade.Modulate.A > 0f;
        _shade.MouseFilter = IsOpen ? Control.MouseFilterEnum.Stop : Control.MouseFilterEnum.Ignore;
        _holder.Visible = relics.Count > 0;
        if (relics.Count == 0)
        {
            _relics.Clear();
            return;
        }
        if (relics.Count != _relics.Count)
        {
            _relics = new List<RelicModel>(relics);
            Print();
        }
        _card.Lie(place - new Vector2(0f, Thickness), delta);
    }

    private void Print()
    {
        _card.Print($"×{_relics.Count}", Slate, Ground.Planks);
        for (int i = 0; i < _icons.Length; i++)
        {
            RelicModel? relic = i < _relics.Count ? _relics[i] : null;
            _icons[i].Texture = relic?.BigIcon;
            _icons[i].Material = relic == null ? null : SmallCard.IconPrint(MainColor.Of(relic.BigIcon), PictureKind.Relic);
        }
        _spread.Clear();
        CardRows.Region region = new(
            FirstRow, LastRow, row => TableView.Towards(Left, FirstRow, row), row => TableView.Towards(Right, FirstRow, row));
        CardRows.Lay(_spread, _relics.Count, region, minPitch: 4f);
    }

    /// <summary>Where one of the relics of the pile belongs on the screen, and whether it can be seen there.</summary>
    public (Vector2 Place, bool IsVisible) PlaceOf(int index, Vector2 pile)
    {
        if (IsOpen && index < _spread.Count)
        {
            return (_spread[index] + _ui.GetViewportRect().Size / 2f, true);
        }
        int layer = Mathf.Min(index, Layers - 1);
        return (pile - new Vector2(0f, Thickness * (Layers - 1 - layer) / Layers), index < Layers);
    }

    public void Hide()
    {
        Close();
        _holder.Visible = false;
        _shade.Visible = false;
        _shade.Modulate = Colors.Transparent;
    }
}
