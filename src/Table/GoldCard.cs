using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Runs;

namespace CsUi;

/// <summary>
/// The player's gold as a small card. What the player gets or pays is a small card of its own, which goes from the
/// pointer to the gold or back. The number grows when the new gold is there.
/// </summary>
internal sealed class GoldCard
{
    private const float CoinSize = 62f;
    private const int AmountSize = 36;

    // Seconds that new gold is held up before it falls, and that gold needs to get where it belongs.
    private const float HoldTime = 0.3f;
    private const float WayTime = 0.35f;

    private static readonly Color Yellow = new("e3bd1e");

    private readonly NGlobalUi _ui;
    private readonly Control _vanilla;
    private readonly Font _font;
    private readonly Control _holder;
    private readonly SmallCard _card;
    private readonly List<Change> _changes = new();
    private Player? _player;
    private int _gold;
    private int? _shown;

    /// <summary>Gold on its way.</summary>
    private sealed class Change
    {
        public required Control Holder { get; init; }
        public required SmallCard Card { get; init; }
        public required Vector2 Pointer { get; init; }
        public required int Amount { get; init; }
        public float Time { get; set; }
    }

    public GoldCard(NGlobalUi ui)
    {
        _ui = ui;
        _vanilla = ui.TopBar.Gold;
        _font = _vanilla.GetNode<Label>("%GoldLabel").GetThemeFont("font");
        (_holder, _card) = Make("CsUiGold");
        _holder.Visible = false;
        _holder.MouseEntered += () =>
        {
            _card.IsHeld = true;
            HoverTip tip = new(
                new LocString("static_hover_tips", "MONEY_POUCH.title"),
                new LocString("static_hover_tips", "MONEY_POUCH.description"));
            NHoverTipSet.CreateAndShow(_holder, tip)?.SetGlobalPosition(_card.BelowHeld);
        };
        _holder.MouseExited += Release;
    }

    private (Control Holder, SmallCard Card) Make(string name)
    {
        Control holder = new() { Name = name };
        _ui.RelicInventory.AddSibling(holder);
        SmallCard card = new(holder, _font, AmountSize) { IsShown = true };
        holder.AddChild(new TextureRect
        {
            Texture = _vanilla.GetNode<TextureRect>("GoldIcon").Texture,
            Material = SmallCard.IconPrint(Yellow),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = Vector2.One * CoinSize,
            Position = SmallCard.PrintMiddle - Vector2.One * CoinSize / 2f,
        });
        return (holder, card);
    }

    public void SetOnTable(bool isOnTable)
    {
        // Some game modes have no gold, so only what was taken from the bar goes back.
        (_holder.Visible, _vanilla.Visible) = isOnTable ? (_vanilla.Visible, false) : (false, _holder.Visible);
        Release();
        _player ??= LocalContext.GetMe(RunManager.Instance.DebugOnlyGetState()!)!;
        _gold = _player.Gold;
        foreach (Change change in _changes)
        {
            change.Holder.QueueFree();
        }
        _changes.Clear();
    }

    public void Update(float delta)
    {
        if (_player!.Gold != _gold)
        {
            if (_holder.Visible)
            {
                Start(_player.Gold - _gold);
            }
            _gold = _player.Gold;
        }
        int arrived = _gold;
        for (int i = _changes.Count - 1; i >= 0; i--)
        {
            if (Move(_changes[i], delta))
            {
                arrived -= Mathf.Max(_changes[i].Amount, 0);
            }
            else
            {
                _changes[i].Holder.QueueFree();
                _changes.RemoveAt(i);
            }
        }
        if (_shown != arrived)
        {
            _shown = arrived;
            _card.Print($"{arrived}", Yellow, SmallCard.Pattern.Sunburst);
        }
        _card.Lie(FarSide.PlaceOfBelonging(0), FarSide.Scale, delta);
    }

    private void Start(int amount)
    {
        (Control holder, SmallCard card) = Make("CsUiGoldChange");
        holder.MouseFilter = Control.MouseFilterEnum.Ignore;
        card.Print(amount > 0 ? $"+{amount}" : $"{amount}", Yellow, SmallCard.Pattern.Sunburst);
        Vector2 pointer = PointerOn(holder);
        if (amount < 0)
        {
            card.Lie(FarSide.PlaceOfBelonging(0), FarSide.Scale, 0f);
        }
        _changes.Add(new Change { Holder = holder, Card = card, Pointer = pointer, Amount = amount });
    }

    /// <summary>What the player just clicked, or chose with a controller.</summary>
    private static Vector2 PointerOn(Control control) =>
        NControllerManager.Instance is { IsUsingDirectionalNavigation: true }
            ? control.GetViewport().GuiGetFocusOwner()?.GetGlobalRect().GetCenter() ?? control.GetViewportRect().GetCenter()
            : control.GetViewport().GetMousePosition();

    /// <summary>Returns false when the gold has arrived.</summary>
    private static bool Move(Change change, float delta)
    {
        change.Time += delta;
        bool isGain = change.Amount > 0;
        if (isGain && change.Time > HoldTime)
        {
            change.Card.Lie(FarSide.PlaceOfBelonging(0), FarSide.Scale, delta);
            change.Holder.ZIndex = 3;
            return change.Time < HoldTime + WayTime;
        }
        change.Card.Carry(change.Pointer, Vector2.One, 0f, delta);
        change.Holder.ZIndex = 3;
        if (!isGain)
        {
            change.Holder.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(2f - 2f * change.Time / WayTime, 0f, 1f));
        }
        return isGain || change.Time < WayTime;
    }

    private void Release()
    {
        _card.IsHeld = false;
        NHoverTipSet.Remove(_holder);
    }
}
