using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>The removal of a card as a verb block on the table. Its ring closes once when it was used.</summary>
internal sealed class RemovalVerb
{
    public const float Radius = 92f;

    private const float IconSize = 74f;
    private const float RingDelay = 0.4f;
    private const float RingTime = 0.6f;
    private const float PriceScale = 0.62f;
    private const float SpentIcon = 0.35f;
    private static readonly Vector2 NameSize = new(230f, 30f);
    private static readonly Color Coral = new("f2606a");
    private static readonly Color Spent = new("3b4a4d");
    private static readonly Color NameColor = new("9fdfe2");
    private static readonly StringName FlatColor = "flat_color";
    private static readonly StringName Health = "health";
    private static readonly StringName Lit = "lit";

    private readonly StoneBlock _block = new("CsUiVerb", Coral);
    private readonly TextureRect _icon;
    private readonly MegaLabel _name;
    private readonly Control _price;
    private readonly Control _hitbox;

    public RemovalVerb(NMerchantSlot slot)
    {
        slot.GetNode<CanvasItem>("%Visual").Visible = false;
        _hitbox = slot.Hitbox;
        _price = MerchantWares.PriceOf(slot);
        _block.Material.SetShaderParameter(Health, Vector4.Zero);
        _block.Material.SetShaderParameter("health_color", new Color("b8f5fa"));
        slot.AddChild(_block.Node);
        slot.MoveChild(_block.Node, 0);
        _icon = new TextureRect
        {
            Texture = Skin.BlankSquare,
            Material = VerbGlyph.Make(VerbGlyph.Kind.TornCard),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = Vector2.One * IconSize,
        };
        slot.AddChild(_icon);
        slot.MoveChild(_icon, 1);
        _name = new MegaLabel
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = NameSize,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MaxFontSize = 22,
            MinFontSize = 14,
        };
        _name.AddThemeFontOverride("font", ResourceLoader.Load<Font>(WareCard.FontPath));
        slot.AddChild(_name);
        Paper.PrintTitle(_name, NameColor);
        _name.SetTextAutoSize(new LocString("merchant_room", "MERCHANT.cardRemovalService.title").GetFormattedText());
    }

    /// <summary>The slot is in the middle of the top of the block, at this place on the stage.</summary>
    public void Place(Vector2 stage)
    {
        Rect2 disc = _block.Place(stage, Radius, stage);
        float bottom = disc.End.Y - stage.Y;
        _icon.Scale = TableView.Lying(1f, stage.Y);
        _icon.Position = -_icon.Size * _icon.Scale / 2f;
        _name.Position = new Vector2(-NameSize.X / 2f, bottom + 2f);
        _price.Scale = Vector2.One * PriceScale;
        _price.Position = new Vector2(0f, bottom + NameSize.Y + 4f);
        _hitbox.PivotOffset = Vector2.Zero;
        _hitbox.Scale = Vector2.One;
        _hitbox.Position = disc.Position - stage;
        _hitbox.Size = disc.Size with { Y = disc.Size.Y + NameSize.Y };
    }

    public void SetLit(bool isLit) => _block.Material.SetShaderParameter(Lit, isLit ? 1f : 0f);

    public void Use()
    {
        SetLit(false);
        Tween tween = _block.Node.CreateTween();
        // The screen where the card was chosen still covers the shop.
        tween.TweenInterval(RingDelay);
        tween.TweenMethod(Callable.From<float>(SetRing), 0f, 1f, RingTime);
        tween.TweenCallback(Callable.From(() =>
        {
            _block.Material.SetShaderParameter(FlatColor, Spent);
            _icon.SelfModulate = new Color(1f, 1f, 1f, SpentIcon);
        }));
        tween.TweenMethod(Callable.From<float>(SetRing), 1f, 0f, RingTime);
    }

    private void SetRing(float part) => _block.Material.SetShaderParameter(Health, new Vector4(part, part, 0f, part));
}
