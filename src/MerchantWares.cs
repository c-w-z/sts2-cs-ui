using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// The merchant's wares: relics and potions are small cards, the removal of a card is a verb, and every price is a coin
/// aspect on a black plate. Reduced prices are written on a slip of paper.
/// </summary>
[HarmonyPatch]
internal static class MerchantWares
{
    // Vanilla draws slots at 0.65 of their size.
    private const float SmallScale = 1.54f;
    public static readonly Vector2 SmallSize = SmallCard.Size * SmallScale;

    private const string UsedName = "CsUiUsed";
    private const string PlateName = "CsUiPlate";
    private const string CoinPath = "res://images/atlases/ui_atlas.sprites/top_bar/top_bar_gold.tres";

    private const float CoinSize = 48f;
    private const float PlateHeight = 60f;
    private const float PlatePadding = 13f;
    private const float PriceGap = 9f;
    private const float PriceMargin = 12f;
    private const float SmallPriceMargin = 7f;
    private const int PriceSize = 40;
    private const float CardHeight = 422f;

    private const float VerbWidth = 225f;
    private const float VerbTitleWidth = 330f;
    private const float VerbTitleHeight = 44f;
    private const float RingDelay = 0.4f;
    private const float RingTime = 0.6f;

    // The main color of the coin, which is part of an atlas.
    public static readonly Color CoinColor = new("e2cb1c");
    private static readonly Color CoinTooFew = new("77776f");
    private static readonly Color PriceTooHigh = new("f2606a");
    private static readonly Color RemovalColor = new("f2606a");
    private static readonly Color TitleColor = new("9fdfe2");

    /// <summary>The coin of the vanilla prices, to print onto a tile.</summary>
    public static TextureRect MakeCoin(float tileSize)
    {
        TextureRect coin = new()
        {
            Texture = ResourceLoader.Load<Texture2D>(CoinPath),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = Vector2.One * tileSize,
        };
        PrepareCoin(coin, tileSize);
        return coin;
    }

    private static void PrepareCoin(TextureRect coin, float tileSize)
    {
        ShaderMaterial print = new() { Shader = Skin.IconPrint };
        print.SetShaderParameter("inset", 0.72f);
        print.SetShaderParameter("middle", Vector2.One * tileSize / 2f);
        coin.Material = print;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMerchantSlot), "ConnectSignals")]
    private static void AfterConnect(NMerchantSlot __instance, NClickableControl ____hitbox, MegaLabel ____costLabel)
    {
        switch (__instance)
        {
            case NMerchantCard:
                PreparePrice(__instance, ____costLabel, CardHeight / 2f + PriceMargin);
                MarkSale(__instance.GetNode<Sprite2D>("%SaleVisual"), ____costLabel);
                break;
            case NMerchantRelic:
                PrepareSmall(__instance.GetNode<Control>("%RelicHolder"), ____costLabel, __instance);
                break;
            case NMerchantPotion:
                PrepareSmall(__instance.GetNode<Control>("%PotionHolder"), ____costLabel, __instance);
                break;
            case NMerchantCardRemoval:
                PrepareRemoval(__instance, ____hitbox, ____costLabel);
                break;
        }
    }

    private static void PrepareSmall(Control holder, MegaLabel price, NMerchantSlot slot)
    {
        holder.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        holder.PivotOffset = Vector2.Zero;
        holder.Size = Vector2.Zero;
        holder.Position = Vector2.Zero;
        holder.Scale = Vector2.One;
        PreparePrice(slot, price, SmallSize.Y / 2f + SmallPriceMargin);
    }

    private static void PrepareRemoval(NMerchantSlot slot, Control hitbox, MegaLabel price)
    {
        Sprite2D vanilla = slot.GetNode<Sprite2D>("%Visual");
        vanilla.SelfModulate = Colors.Transparent;
        vanilla.GetNode<CanvasItem>("%Visual2").Visible = false;
        ColorRect verb = VerbFront.Make(Vector2.Zero, VerbWidth / vanilla.Scale.X, RemovalColor);
        VerbFront.AddIcon(verb, Skin.BlankSquare, VerbGlyph.Make(VerbGlyph.Kind.TornCard));
        vanilla.AddChild(verb);

        float discBottom = VerbWidth * VerbFront.Extent / 2f;
        MegaLabel title = new()
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = new Vector2(-VerbTitleWidth / 2f, discBottom - 4f),
            Size = new Vector2(VerbTitleWidth, VerbTitleHeight),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MaxFontSize = 34,
            MinFontSize = 20,
        };
        title.AddThemeFontOverride("font", ResourceLoader.Load<Font>(WareCard.FontPath));
        slot.AddChild(title);
        Paper.PrintTitle(title, TitleColor);
        title.SetTextAutoSize(new LocString("merchant_room", "MERCHANT.cardRemovalService.title").GetFormattedText());
        PreparePrice(slot, price, discBottom + VerbTitleHeight + 6f);

        Vector2 size = Vector2.One * VerbWidth;
        hitbox.PivotOffset = Vector2.Zero;
        hitbox.Position = -size / 2f;
        hitbox.Size = size with { Y = size.Y + discBottom - size.Y / 2f + VerbTitleHeight };
    }

    private static void PreparePrice(NMerchantSlot slot, MegaLabel price, float top)
    {
        HBoxContainer row = slot.GetNode<HBoxContainer>("Cost");
        row.AddThemeConstantOverride("separation", (int)PriceGap);
        row.Position = row.Position with { X = -row.Size.X / 2f, Y = top };
        row.Size = row.Size with { Y = PlateHeight };
        Panel plate = new() { Name = PlateName, MouseFilter = Control.MouseFilterEnum.Ignore };
        plate.AddThemeStyleboxOverride("panel", Skin.Plate);
        slot.AddChild(plate);
        ColorRect slip = Paper.Make();
        slip.Visible = false;
        slot.AddChild(slip);
        slot.MoveChild(row, -1);

        TextureRect coin = row.GetChild<TextureRect>(0);
        coin.CustomMinimumSize = Vector2.One * CoinSize;
        coin.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        PrepareCoin(coin, CoinSize);
        ColorRect tile = Aspects.MakeTile(CoinSize);
        tile.ShowBehindParent = true;
        coin.AddChild(tile);

        Paper.PrintTitle(price, Aspects.NumberColor);
        price.MinFontSize = PriceSize;
        price.MaxFontSize = PriceSize;
        price.VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>A slip that is clipped to the corner of a card.</summary>
    private static void MarkSale(Sprite2D sale, Label price)
    {
        sale.SelfModulate = Colors.Transparent;
        Vector2 size = new(104f, 78f);
        ColorRect slip = Paper.Make();
        slip.Size = size;
        slip.Position = -size / 2f + new Vector2(-14f, -26f);
        slip.RotationDegrees = 7f;
        sale.AddChild(slip);
        Label percent = new()
        {
            Text = "%",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Size = size,
        };
        percent.AddThemeFontOverride("font", price.GetThemeFont("font"));
        percent.AddThemeFontSizeOverride("font_size", 58);
        slip.AddChild(percent);
        Paper.PrintTitle(percent, Paper.Warning);
        slip.AddChild(Paper.MakeClip(new Vector2(12f, -22f)));
    }

    private static void ShowPrice(NMerchantSlot slot, MegaLabel price, bool isAffordable, bool isOnSale = false)
    {
        Panel plate = slot.GetNode<Panel>(PlateName);
        ColorRect slip = slot.GetNode<ColorRect>(Paper.NodeName);
        plate.Visible = price.Visible && !isOnSale;
        slip.Visible = price.Visible && isOnSale;
        price.Modulate = Colors.White;
        price.AddThemeColorOverride("font_color", (isAffordable, isOnSale) switch
        {
            (true, true) => Skin.Ink,
            (true, false) => Aspects.NumberColor,
            (false, true) => Paper.Warning,
            (false, false) => PriceTooHigh,
        });
        TextureRect coin = slot.GetNode("Cost").GetChild<TextureRect>(0);
        Aspects.Print(
            coin.GetNode<ColorRect>("CsUiAspect"),
            coin,
            isAffordable ? CoinColor : CoinTooFew,
            Aspects.Pattern.Circle);

        float width = CoinSize + PriceGap + PlatePadding * 2f + price.GetThemeFont("font")
            .GetStringSize(price.Text, HorizontalAlignment.Left, -1, PriceSize).X;
        float top = slot.GetNode<Control>("Cost").Position.Y;
        plate.Position = slip.Position = new Vector2(-width / 2f, top);
        plate.Size = slip.Size = new Vector2(width, PlateHeight);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMerchantCard), "UpdateVisual")]
    private static void AfterUpdateCard(NMerchantCard __instance, MegaLabel ____costLabel, MerchantCardEntry? ____cardEntry)
    {
        if (____cardEntry?.CreationResult != null)
        {
            ShowPrice(__instance, ____costLabel, ____cardEntry.EnoughGold, ____cardEntry.IsOnSale);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMerchantRelic), "UpdateVisual")]
    private static void AfterUpdateRelic(
        NMerchantRelic __instance,
        MegaLabel ____costLabel,
        MerchantRelicEntry ____relicEntry,
        NRelic? ____relicNode,
        NClickableControl ____hitbox,
        ref Vector2 ____relicNodePosition)
    {
        if (____relicEntry.Model is not { } model || ____relicNode == null)
        {
            return;
        }
        ShowPrice(__instance, ____costLabel, ____relicEntry.EnoughGold);
        if (WareCard.In(____relicNode) == null)
        {
            ____relicNode.Icon.Visible = false;
            ____relicNode.Outline.Visible = false;
            LayWare(
                ____relicNode,
                model.BigIcon,
                model.Title.GetFormattedText(),
                SmallCard.Pattern.Rings);
        }
        FitHitbox(____hitbox);
        ____relicNodePosition = PrintCorner(__instance, ____relicNode.Icon.Size);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMerchantPotion), "UpdateVisual")]
    private static void AfterUpdatePotion(
        NMerchantPotion __instance,
        MegaLabel ____costLabel,
        MerchantPotionEntry ____potionEntry,
        NPotion? ____potionNode,
        NClickableControl ____hitbox,
        ref Vector2 ____potionNodePosition)
    {
        if (____potionEntry.Model is not { } model || ____potionNode == null)
        {
            return;
        }
        ShowPrice(__instance, ____costLabel, ____potionEntry.EnoughGold);
        if (WareCard.In(____potionNode) == null)
        {
            foreach (CanvasItem part in ____potionNode.GetChildren().OfType<CanvasItem>())
            {
                part.Visible = false;
            }
            LayWare(
                ____potionNode,
                model.LargeImage,
                model.Title.GetFormattedText(),
                SmallCard.Pattern.Bands);
        }
        FitHitbox(____hitbox);
        ____potionNodePosition = PrintCorner(__instance, ____potionNode.Size);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NBlitzMerchantSlot), nameof(NBlitzMerchantSlot.FillSlot))]
    private static void AfterFillBlitz(TextureRect ____icon) =>
        ____icon.Material = SmallCard.IconPrint(MainColor.Of(____icon.Texture));

    private static void LayWare(Control ware, Texture2D icon, string title, SmallCard.Pattern pattern)
    {
        ware.Position = Vector2.Zero;
        Control card = WareCard.Make(ware, icon, title, pattern);
        card.Position = -SmallCard.Size / 2f;
        card.Scale = Vector2.One * SmallScale;
    }

    private static void FitHitbox(Control hitbox)
    {
        hitbox.PivotOffset = Vector2.Zero;
        hitbox.Scale = Vector2.One;
        hitbox.Position = -SmallSize / 2f;
        hitbox.Size = SmallSize;
    }

    /// <summary>Where the icon of a sold ware starts to fly from, so that it leaves the middle of the card's print.</summary>
    private static Vector2 PrintCorner(NMerchantSlot slot, Vector2 iconSize) =>
        slot.GetGlobalTransform() * ((SmallCard.PrintMiddle - SmallCard.Size / 2f) * SmallScale) - iconSize / 2f;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMerchantCardRemoval), "UpdateVisual")]
    private static void AfterUpdateRemoval(
        NMerchantCardRemoval __instance,
        MegaLabel ____costLabel,
        MerchantCardRemovalEntry ____removalEntry,
        Sprite2D ____removalVisual)
    {
        ShowPrice(__instance, ____costLabel, ____removalEntry.EnoughGold);
        ColorRect verb = ____removalVisual.GetNode<ColorRect>("CsUiVerb");
        if (!____removalEntry.Used || verb.HasMeta(UsedName))
        {
            return;
        }
        // The ring closes around the verb once, then its stone goes dark.
        verb.SetMeta(UsedName, true);
        VerbFront.SetLit(verb, false);
        Tween tween = verb.CreateTween();
        // The screen where the card was chosen still covers the shop.
        tween.TweenInterval(RingDelay);
        tween.TweenProperty(verb.Material, VerbFront.Ring, 1f, RingTime);
        tween.TweenCallback(Callable.From(() => VerbFront.SetSpent(verb, true)));
        tween.TweenProperty(verb.Material, VerbFront.Ring, 0f, RingTime);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMerchantSlot), "OnFocus")]
    private static void AfterFocus(NMerchantSlot __instance) => SetHeld(__instance, true);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMerchantSlot), "OnUnfocus")]
    private static void AfterUnfocus(NMerchantSlot __instance) => SetHeld(__instance, false);

    private static void SetHeld(NMerchantSlot slot, bool isHeld)
    {
        switch (slot)
        {
            case NMerchantCard:
                Control holder = slot.GetNode<Control>("%CardHolder");
                if (holder.GetChildCount() > 0 && holder.GetChild(0) is NCard card)
                {
                    SetHighlight(card, isHeld);
                }
                break;
            case NMerchantRelic:
                SetBorder(slot.GetNode("%RelicHolder"), isHeld);
                break;
            case NMerchantPotion:
                SetBorder(slot.GetNode("%PotionHolder"), isHeld);
                break;
            case NMerchantCardRemoval removal:
                VerbFront.SetLit(removal.GetNode<ColorRect>("%Visual/CsUiVerb"), isHeld && removal.Entry.IsStocked);
                break;
        }
    }

    private static void SetBorder(Node holder, bool isHeld)
    {
        if (holder.GetChildCount() > 0 && WareCard.In(holder.GetChild(0)) is { } card)
        {
            SmallCard.SetBorder(card, isHeld);
        }
    }

    private static void SetHighlight(NCard card, bool isShown)
    {
        if (isShown)
        {
            card.CardHighlight.Modulate = NCardHighlight.playableColor;
            card.CardHighlight.AnimShow();
        }
        else
        {
            card.CardHighlight.AnimHide();
        }
    }

    /// <summary>A sold card flies into the deck without its highlight.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMerchantCard), "OnSuccessfulPurchase")]
    private static void BeforeCardSold(NCard? ____cardNode) => ____cardNode?.CardHighlight.AnimHideInstantly();
}
