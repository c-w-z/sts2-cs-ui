using Godot;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;

namespace CsUi;

/// <summary>The player's gold as a small card. It repeats the vanilla label, which counts up and down by itself.</summary>
internal sealed class GoldCard
{
    private const float CoinSize = 62f;
    private const int AmountSize = 36;

    private static readonly Color Yellow = new("e3bd1e");

    private readonly Control _vanilla;
    private readonly Label _amount;
    private readonly Control _holder;
    private readonly SmallCard _card;
    private string _shown = "";

    public GoldCard(NGlobalUi ui)
    {
        _vanilla = ui.TopBar.Gold;
        _amount = _vanilla.GetNode<Label>("%GoldLabel");
        _holder = new Control { Name = "CsUiGold", Visible = false };
        ui.RelicInventory.AddSibling(_holder);
        _card = new SmallCard(_holder, _amount.GetThemeFont("font"), AmountSize) { IsShown = true };
        _holder.AddChild(new TextureRect
        {
            Texture = _vanilla.GetNode<TextureRect>("GoldIcon").Texture,
            Material = SmallCard.IconPrint(Yellow),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = Vector2.One * CoinSize,
            Position = SmallCard.PrintMiddle - Vector2.One * CoinSize / 2f,
        });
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

    public void SetOnTable(bool isOnTable)
    {
        // Some game modes have no gold, so only what was taken from the bar goes back.
        (_holder.Visible, _vanilla.Visible) = isOnTable ? (_vanilla.Visible, false) : (false, _holder.Visible);
        Release();
    }

    public void Update(float delta)
    {
        if (_shown != _amount.Text)
        {
            _shown = _amount.Text;
            _card.Print(_shown, Yellow, SmallCard.Pattern.Sunburst);
        }
        _card.Lie(FarSide.PlaceOfBelonging(0), FarSide.Scale, delta);
    }

    private void Release()
    {
        _card.IsHeld = false;
        NHoverTipSet.Remove(_holder);
    }
}
