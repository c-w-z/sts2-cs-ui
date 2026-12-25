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
    private static readonly Color Yellow = new("e3bd1e");

    private readonly Control _vanilla;
    private readonly Font _font;
    private readonly Control _holder;
    private readonly SmallCard _card;
    private readonly List<FlyingCard> _changes = new();
    private Player? _player;
    private int _gold;
    private int? _shown;

    public GoldCard(NGlobalUi ui)
    {
        _vanilla = ui.TopBar.Gold;
        _font = _vanilla.GetNode<Label>("%GoldLabel").GetThemeFont("font");
        (_holder, _card) = FlyingCard.Make(ui.RelicInventory, "CsUiGold", _font, MakeCoin());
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

    private TextureRect MakeCoin() => SmallCard.MakeIcon(_vanilla.GetNode<TextureRect>("GoldIcon").Texture, Yellow, CoinSize);

    public void SetOnTable(bool isOnTable)
    {
        // Some game modes have no gold, so only what was taken from the bar goes back.
        (_holder.Visible, _vanilla.Visible) = isOnTable ? (_vanilla.Visible, false) : (false, _holder.Visible);
        Release();
        _player ??= LocalContext.GetMe(RunManager.Instance.DebugOnlyGetState()!)!;
        _gold = _player.Gold;
        foreach (FlyingCard change in _changes)
        {
            change.Remove();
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
            FlyingCard change = _changes[i];
            bool isMoving = change.Amount > 0
                ? change.Bring(FarSide.PlaceOfBelonging(0), isAbsorbed: false, delta)
                : change.TakeAway(delta);
            if (isMoving)
            {
                arrived -= Mathf.Max(change.Amount, 0);
            }
            else
            {
                change.Remove();
                _changes.RemoveAt(i);
            }
        }
        if (_shown != arrived)
        {
            _shown = arrived;
            _card.Print($"{arrived}", Yellow, SmallCard.Pattern.Sunburst);
        }
        _card.Lie(FarSide.PlaceOfBelonging(0), 1f, delta);
    }

    private void Start(int amount)
    {
        FlyingCard change = new(_holder, _font, MakeCoin(), Yellow, amount);
        if (amount < 0)
        {
            change.StartAt(FarSide.PlaceOfBelonging(0));
        }
        _changes.Add(change);
    }

    private void Release()
    {
        _card.IsHeld = false;
        NHoverTipSet.Remove(_holder);
    }
}
