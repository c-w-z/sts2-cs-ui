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
/// The player's gold as a small card. What the player gets or pays are small cards, which fly from what the player pressed
/// onto the gold, one after the other, or from the gold into it. The number grows with every one that falls onto it.
/// </summary>
internal sealed class GoldCard
{
    private const float CoinSize = 62f;

    // Larger amounts are more cards.
    private static readonly int[] Steps = [5, 15, 40, 100];
    private const float Delay = 0.075f;
    private const float Spread = 26f;
    // Where gold comes from and goes to when the player pressed nothing, from its card on the table.
    private static readonly Vector2 Elsewhere = new(150f, 190f);
    private static readonly Color Yellow = new("e3bd1e");

    private readonly Control _vanilla;
    private readonly Font _font;
    private readonly Control _holder;
    private readonly SmallCard _card;
    private readonly List<FlyingCard> _changes = new();
    private Player? _player;
    private Vector2 _goal;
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
            bool isGain = change.Amount > 0;
            if (!isGain)
            {
                // The table may have moved since.
                change.From = Place;
            }
            if (isGain ? change.Fly(Place, null, delta) : change.Fly(_goal, Vector2.Zero, delta))
            {
                arrived -= Mathf.Max(change.Amount, 0);
                continue;
            }
            change.Remove();
            _changes.RemoveAt(i);
            if (isGain)
            {
                _card.Pop();
            }
        }
        if (_shown != arrived)
        {
            _shown = arrived;
            _card.Print($"{arrived}", Yellow, SmallCard.Pattern.Sunburst);
        }
        _card.Lie(FarSide.PlaceOfBelonging(0), 1f, delta);
    }

    private static Vector2 Place => FarSide.PlaceOfBelonging(0) + new Vector2(0f, TableView.Drop);

    private void Start(int amount)
    {
        Vector2 other = LastClick.Place ?? Place + (FarSide.IsUp ? Elsewhere with { Y = -Elsewhere.Y } : Elsewhere);
        _goal = amount < 0 ? other : _goal;
        int size = Mathf.Abs(amount);
        int count = 1;
        foreach (int step in Steps)
        {
            count += size >= step ? 1 : 0;
        }
        for (int i = 0; i < count; i++)
        {
            int part = size * (i + 1) / count - size * i / count;
            Vector2 from = amount < 0 ? Place : other + new Vector2((i - (count - 1) / 2f) * Spread, 0f);
            _changes.Add(new FlyingCard(_holder, _font, MakeCoin(), Yellow, part * Mathf.Sign(amount), from, i * Delay));
        }
        if (amount < 0)
        {
            _card.Pop();
        }
    }

    private void Release()
    {
        _card.IsHeld = false;
        NHoverTipSet.Remove(_holder);
    }
}
