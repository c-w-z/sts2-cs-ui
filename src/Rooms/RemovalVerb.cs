using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace CsUi;

/// <summary>The removal of a card as a verb block on the table. Its ring closes once when it was used.</summary>
internal sealed class RemovalVerb
{
    public const float Radius = 92f;

    private const float IconPart = 0.9405f;
    private const float RingDelay = 0.4f;
    private const float RingTime = 0.6f;
    private const float PriceScale = 0.62f;
    private const float NameGap = 2f;
    private static readonly Vector2 NameSize = new(230f, 30f);
    private static readonly Color Coral = new("f2606a");

    private readonly LyingVerb _verb;
    private readonly Control _hitbox;
    private bool _isUsed;

    public RemovalVerb(NMerchantCardRemoval slot)
    {
        slot.GetNode<CanvasItem>("%Visual").Visible = false;
        _hitbox = slot.Hitbox;
        _verb = new LyingVerb(slot, "CsUiVerb", Coral);
        _verb.Print(VerbGlyph.Make(VerbGlyph.Kind.TornCard), IconPart);
        string name = new LocString("merchant_room", "MERCHANT.cardRemovalService.title").GetFormattedText();
        _verb.AddName(name, NameSize, NameGap, 22, 14);
        Control price = MerchantWares.PriceOf(slot);
        price.Scale = Vector2.One * PriceScale;
        _verb.Hang(price, NameSize.Y + 4f);
        // Some rules of a run forbid it from the start.
        if (!slot.Entry.IsStocked)
        {
            _isUsed = true;
            _verb.Spend();
        }
    }

    /// <summary>The slot is in the middle of the top of the block, at this place on the stage.</summary>
    public void Place(Vector2 stage)
    {
        Rect2 disc = _verb.Place(stage, Radius, stage);
        _hitbox.PivotOffset = Vector2.Zero;
        _hitbox.Scale = Vector2.One;
        _hitbox.Position = disc.Position - stage;
        _hitbox.Size = disc.Size with { Y = disc.Size.Y + NameSize.Y };
    }

    public void SetLit(bool isLit) => _verb.Light = isLit ? 1f : 0f;

    /// <summary>Vanilla may tell more than once that it was used.</summary>
    public void Use()
    {
        if (_isUsed)
        {
            return;
        }
        _isUsed = true;
        SetLit(false);
        Callable turn = Callable.From<float>(part => _verb.Ring = part);
        Tween tween = _hitbox.CreateTween();
        // The screen where the card was chosen still covers the shop.
        tween.TweenInterval(RingDelay);
        tween.TweenMethod(turn, 0f, 1f, RingTime);
        tween.TweenCallback(Callable.From(_verb.Spend));
        tween.TweenMethod(turn, 1f, 0f, RingTime);
    }
}
