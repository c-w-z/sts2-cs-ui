using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// Paper cards: a picture on top, title and text in ink on paper below. The strip at the foot has the color of
/// the character that the card belongs to, or of bone if it belongs to nobody, and the paper shows the rarity. Curses
/// are printed on black paper. Cards that lie on the table are small and only show picture, title and
/// cost. Ancient cards, and cards whose whole face another mod replaces, keep the vanilla layout, and so do all cards if
/// the player chose that in <see cref="CardStyles"/>.
/// </summary>
[HarmonyPatch(typeof(NCard))]
internal static class CardPatches
{
    // Card space: the origin is the card center and the vanilla card is 300x422. Paper cards are 270 wide, close to the
    // proportions of a Cultist Simulator card.

    // The quad of card_shadow.gdshader.
    private static readonly Rect2 ShadowRect = new Rect2(-150f, -211f, 300f, 422f).Grow(40f);

    private static readonly Layout Paper = new()
    {
        WidthScale = 0.9f,
        // Reaches a little under the paper around the frame's window.
        Portrait = new Rect2(-132f, -207f, 264f, 208f),
        Title = new Rect2(-129f, 0f, 258f, 48f),
        TitleSize = 33,
        Text = new Rect2(-122f, 46f, 244f, 130f),
        TextSize = 23,
        PlaqueY = 173f,
        LockY = -199f,
        Cost = new Vector2(-150f, -228f),
        Star = new Vector2(-152f, -180f),
        TextMaterial = Skin.InkText,
        TextShadow = Colors.Transparent,
        CardShadow = ShadowOf(new Vector2(135f, 210f)),
    };

    private static readonly Layout Small = Paper with
    {
        Title = new Rect2(-126f, 1f, 252f, 168f),
        TitleSize = 62,
        TitleWraps = true,
        HasText = false,
        Cost = new Vector2(-136f, -212f),
        Star = new Vector2(-136f, -128f),
        CostScale = 1.6f,
    };

    private static readonly Layout Vanilla = new()
    {
        WidthScale = 1f,
        Portrait = new Rect2(-125f, -168f, 250f, 190f),
        Title = new Rect2(-105f, -204f, 210f, 54f),
        TitleSize = 26,
        TitleOutline = 12,
        Text = new Rect2(-122f, 37f, 243f, 136f),
        TextSize = 21,
        PlaqueY = 1f,
        LockY = -175f,
        Cost = new Vector2(-166f, -227f),
        CostOutline = 16,
        Star = new Vector2(-186f, -189f),
        TextShadow = new Color(0f, 0f, 0f, 0.2f),
        CardShadow = ShadowOf(new Vector2(145f, 206f)),
    };

    private static readonly Color DarkSheen = new("3a2d47");
    private static readonly Color CurseFoot = new("8d7fa3");

    // Other mods use Priority.Last for the same methods.
    private const int AfterOthers = Priority.Last - 100;

    // Materials are shared between cards so they still batch.
    private static readonly Dictionary<(CardRarity Rarity, Color Foot, int Mark), ShaderMaterial> Frames = new();
    private static readonly Dictionary<Color, ShaderMaterial> Portraits = new();
    private static readonly HashSet<NCard> SmallCards = new();
    private static Texture2D? _vanillaPlate;
    private static readonly Shader AncientCut = Skin.LoadShader("ancient_cut");
    private static readonly string[] CutParameters =
    [
        "mask_texture", "mask_region", "mask_offset",
        "glass_mask", "glass_rect", "glass_add", "glass_corner_color", "glass_corner_weight",
    ];
    private static readonly System.Action<NCard> UpdateTitle = AccessTools.MethodDelegate<System.Action<NCard>>(
        AccessTools.Method(typeof(NCard), "UpdateTitleLabel"));
    // As dark as the ink shader makes colors.
    private static readonly Color CopyInk = new(0.55f, 0.55f, 0.55f);
    // By the material of the group.
    private static readonly ConditionalWeakTable<ShaderMaterial, ShaderMaterial> Cuts = new();

    private sealed record Layout
    {
        public required float WidthScale { get; init; }
        public required Rect2 Portrait { get; init; }
        public required Rect2 Title { get; init; }
        public required int TitleSize { get; init; }
        public int TitleOutline { get; init; }
        public bool TitleWraps { get; init; }
        public bool HasText { get; init; } = true;
        public required Rect2 Text { get; init; }
        public required int TextSize { get; init; }
        public required float PlaqueY { get; init; }
        public required float LockY { get; init; }
        public required Vector2 Cost { get; init; }
        public int CostOutline { get; init; }
        public float CostScale { get; init; } = 1f;
        public required Vector2 Star { get; init; }
        public Material? TextMaterial { get; init; }
        public required Color TextShadow { get; init; }
        public required Material CardShadow { get; init; }
    }

    private static ShaderMaterial ShadowOf(Vector2 halfCard)
    {
        ShaderMaterial material = new() { Shader = Skin.CardShadow };
        material.SetShaderParameter("half_card", halfCard);
        return material;
    }

    // Runs before the vanilla body, which ends with a Reload() that needs the nodes set up here.
    [HarmonyPrefix]
    [HarmonyPatch(nameof(NCard._Ready))]
    private static void BeforeReady(NCard __instance)
    {
        TextureRect portrait = __instance.GetNode<TextureRect>("%Portrait");
        portrait.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        portrait.StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered;

        // Ink on paper needs a heavier title than the outlined vanilla one.
        Label title = __instance.GetNode<Label>("%TitleLabel");
        title.AddThemeFontOverride("font", __instance.GetNode<Label>("%EnergyLabel").GetThemeFont("font"));
        title.ApplyLocaleFontSubstitution(FontType.Bold, "font");

        _vanillaPlate ??= __instance.GetNode<NinePatchRect>("%TypePlaque").Texture;
        TextureRect shadow = __instance.GetNode<TextureRect>("CardContainer/Shadow");
        shadow.Texture = Skin.BlankCard;
        shadow.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        shadow.StretchMode = TextureRect.StretchModeEnum.Scale;
        shadow.Modulate = Colors.White;
        Place(shadow, ShadowRect);

        TextureRect highlight = __instance.GetNode<TextureRect>("%Highlight");
        highlight.PivotOffset = highlight.Size / 2f;

        WatchPicture(__instance);
    }

    /// <summary>The pool of the game cuts all signals of a card and its parts when the card goes back to it.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(NCard.OnReturnedFromPool))]
    private static void AfterReturnedFromPool(NCard __instance)
    {
        if (__instance.IsNodeReady())
        {
            WatchPicture(__instance);
        }
    }

    /// <summary>
    /// Full-art mods hide the picture or the group around it, some of them long after Reload(). Deferred, because Reload()
    /// itself toggles the picture before it settles.
    /// </summary>
    private static void WatchPicture(NCard card)
    {
        card.GetNode<CanvasItem>("%Portrait").VisibilityChanged += OnChanged;
        card.GetNode<CanvasItem>("%PortraitCanvasGroup").VisibilityChanged += OnChanged;

        void OnChanged()
        {
            if (IsPaper(card) != WantsPaper(card))
            {
                Callable.From(() => SyncLayout(card)).CallDeferred();
            }
        }
    }

    // A label that is not in the tree keeps the minimum size of its last text and font, and cannot get smaller than that.
    [HarmonyPostfix]
    [HarmonyPatch(nameof(NCard._EnterTree))]
    private static void AfterEnterTree(NCard __instance) => Callable.From(() => FitTitle(__instance)).CallDeferred();

    /// <summary>Other mods lay a copy of the title over it, with a material of its own that is not ink.</summary>
    [HarmonyPostfix]
    [HarmonyPriority(AfterOthers)]
    [HarmonyPatch("UpdateTitleLabel")]
    private static void AfterUpdateTitle(MegaLabel ____titleLabel)
    {
        for (int i = 0; i < ____titleLabel.GetChildCount(); i++)
        {
            if (____titleLabel.GetChild(i) is Label copy)
            {
                copy.SelfModulate = ____titleLabel.Material == null ? Colors.White : CopyInk;
            }
        }
    }

    // Runs after other mods, so that a face replaced during Reload() is already in place.
    [HarmonyPostfix]
    [HarmonyPriority(AfterOthers)]
    [HarmonyPatch("Reload")]
    private static void AfterReload(NCard __instance)
    {
        if (__instance.Model != null && __instance.IsNodeReady())
        {
            ApplyLayout(__instance);
        }
    }

    [HarmonyPostfix]
    [HarmonyPriority(AfterOthers)]
    [HarmonyPatch("UpdatePortrait")]
    private static void AfterUpdatePortrait(NCard __instance) => Restore(__instance);

    // RitsuLib puts the frames of cards from other mods back after this one as well.
    [HarmonyPostfix]
    [HarmonyPriority(AfterOthers)]
    [HarmonyPatch("ReloadOverlay")]
    private static void AfterReloadOverlay(NCard __instance) => Restore(__instance);

    private static void Restore(NCard card)
    {
        CutPicture(card);
        CutEffects(card.OverlayContainer, SmallCards.Contains(card));
        if (IsPaper(card) && WantsPaper(card))
        {
            PrintPaper(card);
        }
    }

    /// <summary>
    /// Vanilla draws the picture of a card as a group, which the border of an ancient card cuts out. A card on the table is
    /// a group itself, and Godot cannot draw one in another. There the picture is cut out without the group.
    /// </summary>
    private static void CutPicture(NCard card)
    {
        CanvasGroup group = card.GetNode<CanvasGroup>("%PortraitCanvasGroup");
        TextureRect picture = card.GetNode<TextureRect>("%AncientPortrait");
        Rid item = group.GetCanvasItem();
#if GAME_111
        // The glass on the edge is not a part of the group yet, and reads the screen, which it cannot do on the table.
        TextureRect glass = card.GetNode<TextureRect>("%AncientBorderGlassOverlay");
        RenderingServer.CanvasItemSetVisible(glass.GetCanvasItem(), glass.Visible && !SmallCards.Contains(card));
#endif
        if (!SmallCards.Contains(card))
        {
            RenderingServer.CanvasItemSetCanvasGroupMode(
                item, RenderingServer.CanvasGroupMode.Transparent, group.ClearMargin, true, group.FitMargin, group.UseMipmaps);
            RenderingServer.CanvasItemSetMaterial(picture.GetCanvasItem(), picture.Material?.GetRid() ?? default);
            return;
        }
        RenderingServer.CanvasItemSetCanvasGroupMode(item, RenderingServer.CanvasGroupMode.Disabled);
        // The rectangle that Godot added for the picture of the group.
        RenderingServer.CanvasItemClear(item);
        if (picture.Material == null && group.Material is ShaderMaterial mask
            && mask.GetShaderParameter("mask_texture").VariantType != Variant.Type.Nil)
        {
            ShaderMaterial cut = CutFor(mask);
#if GAME_111
            cut.SetShaderParameter("glass_mask", ((ShaderMaterial)glass.Material).GetShaderParameter("mask"));
#endif
            RenderingServer.CanvasItemSetMaterial(picture.GetCanvasItem(), cut.GetRid());
        }
    }

    /// <summary>
    /// The effects of afflictions are cut out with a white card, which makes a group too. On a small card they are cut
    /// along the rectangle of that white card, which is not drawn.
    /// </summary>
    private static void CutEffects(Node node, bool isSmall)
    {
        if (node is Control { ClipChildren: not CanvasItem.ClipChildrenMode.Disabled } mask)
        {
            Rid item = mask.GetCanvasItem();
            bool isHidden = isSmall && mask.ClipChildren == CanvasItem.ClipChildrenMode.Only;
            RenderingServer.CanvasItemSetCanvasGroupMode(
                item, isSmall ? RenderingServer.CanvasGroupMode.Disabled : (RenderingServer.CanvasGroupMode)mask.ClipChildren);
            RenderingServer.CanvasItemSetClip(item, isSmall || mask.ClipContents);
            RenderingServer.CanvasItemSetSelfModulate(item, isHidden ? Colors.Transparent : mask.SelfModulate);
        }
        for (int i = 0; i < node.GetChildCount(); i++)
        {
            CutEffects(node.GetChild(i), isSmall);
        }
    }

    private static ShaderMaterial CutFor(ShaderMaterial mask) => Cuts.GetValue(mask, static mask =>
    {
        ShaderMaterial cut = new() { Shader = AncientCut };
        foreach (string parameter in CutParameters)
        {
            Variant value = mask.GetShaderParameter(parameter);
            if (value.VariantType != Variant.Type.Nil)
            {
                cut.SetShaderParameter(parameter, value);
            }
        }
        return cut;
    });

    /// <summary>Switches between the full face and the one for cards on the table.</summary>
    public static void SetSmall(NCard card, bool isSmall)
    {
        bool isChanged = isSmall ? SmallCards.Add(card) : SmallCards.Remove(card);
        if (isChanged && GodotObject.IsInstanceValid(card) && card.Model != null)
        {
            ApplyLayout(card);
        }
    }

    private static bool WantsPaper(NCard card) =>
        CardStyles.Current != CardStyle.Vanilla
        && card.Model is { Rarity: not CardRarity.Ancient }
        && card.GetNode<CanvasItem>("%Portrait").Visible && card.GetNode<CanvasItem>("%PortraitCanvasGroup").Visible;

    private static Layout LayoutOf(NCard card) =>
        !WantsPaper(card) ? Vanilla : SmallCards.Contains(card) ? Small : Paper;

    private static bool IsPaper(NCard card) =>
        card.GetNode<MegaLabel>("%TitleLabel").MaxFontSize != Vanilla.TitleSize;

    private static void SyncLayout(NCard card)
    {
        if (!GodotObject.IsInstanceValid(card) || card.Model == null || IsPaper(card) == WantsPaper(card))
        {
            return;
        }
        ApplyLayout(card);
    }

    // The labels only fit their font size when the text changes. A label also never gets smaller than its text, so the
    // title is placed without text first, and once more when the font has its new size.
    private static void PlaceTitle(MegaLabel title, Layout layout)
    {
        string text = title.Text;
        title.Text = "";
        title.AutowrapMode = layout.TitleWraps ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
        title.MaxFontSize = layout.TitleSize;
        Place(title, layout.Title);
        title.SetTextAutoSize(text);
        Place(title, layout.Title);
    }

    private static void FitTitle(NCard card)
    {
        if (!GodotObject.IsInstanceValid(card) || !card.IsNodeReady() || card.Model == null)
        {
            return;
        }
        MegaLabel title = card.GetNode<MegaLabel>("%TitleLabel");
        Layout layout = LayoutOf(card);
        // The font may need a fraction of a pixel more than the layout has.
        if (title.Position != layout.Title.Position || title.Size.DistanceTo(layout.Title.Size) > 0.5f)
        {
            PlaceTitle(title, layout);
            UpdateTitle(card);
        }
    }

    private static void PlaceDescription(MegaRichTextLabel description, Layout layout)
    {
        string text = description.Text;
        description.Text = "";
        description.MaxFontSize = layout.TextSize;
        Place(description, layout.Text);
        description.SetTextAutoSize(text);
    }

    private static void ApplyLayout(NCard card)
    {
        CardModel model = card.Model!;
        bool paper = WantsPaper(card);
        Layout layout = LayoutOf(card);
        CutPicture(card);
        CutEffects(card.OverlayContainer, SmallCards.Contains(card));

        TextureRect portrait = card.GetNode<TextureRect>("%Portrait");
        Place(portrait, layout.Portrait);
        MegaLabel title = card.GetNode<MegaLabel>("%TitleLabel");
        MegaRichTextLabel description = card.GetNode<MegaRichTextLabel>("%DescriptionLabel");
        // Vanilla text is light, which is right for the black paper of curses.
        bool isDark = paper && IsDark(model.Rarity);
        title.Material = isDark ? null : layout.TextMaterial;
        SetOutline(title, layout.TitleOutline, layout.TextShadow);
        if (title.MaxFontSize != layout.TitleSize)
        {
            PlaceTitle(title, layout);
            PlaceDescription(description, layout);
            // Other mods fit what they add to the title whenever vanilla writes it.
            UpdateTitle(card);
        }

        description.Visible = layout.HasText;
        description.Material = isDark ? null : layout.TextMaterial;
        description.AddThemeColorOverride("font_shadow_color", layout.TextShadow);

        SetOutline(card.GetNode<Label>("%EnergyLabel"), layout.CostOutline, layout.TextShadow);
        TextureRect energyIcon = card.GetNode<TextureRect>("%EnergyIcon");
        energyIcon.Position = layout.Cost;
        energyIcon.Scale = Vector2.One * layout.CostScale;
        Control starIcon = card.GetNode<Control>("%StarIcon");
        starIcon.Position = layout.Star;
        starIcon.Scale = Vector2.One * layout.CostScale;
        ModResources.PlaceCosts(card);

        Control cardLock = card.GetNode<Control>("%Lock");
        cardLock.Position = cardLock.Position with { Y = layout.LockY };

        // Paper cards print the type straight onto the band at the foot.
        NinePatchRect typePlaque = card.GetNode<NinePatchRect>("%TypePlaque");
        typePlaque.Position = typePlaque.Position with { Y = layout.PlaqueY };
        typePlaque.Modulate = layout.HasText ? Colors.White : Colors.Transparent;
        bool isVanilla = CardStyles.Current == CardStyle.Vanilla;
        typePlaque.Texture = isVanilla ? _vanillaPlate : Skin.TypePlate;
        typePlaque.SelfModulate = paper ? Colors.Transparent : isVanilla ? Colors.White : PrintColor(model.Type);

        // Hidden by color: full-art mods set Visible on these when they let go of a card.
        Color vanillaParts = paper ? Colors.Transparent : Colors.White;
        card.GetNode<TextureRect>("%PortraitBorder").SelfModulate = vanillaParts;
        card.GetNode<TextureRect>("%TitleBanner").SelfModulate = vanillaParts;

        // Overlays and effects are made for the vanilla width.
        Vector2 widthScale = new(layout.WidthScale, 1f);
        card.CardHighlight.Scale = widthScale;
        card.GetNode<CanvasItem>("CardContainer/Shadow").Material = layout.CardShadow;
        card.GetNode<Control>("%OverlayContainer").Scale = widthScale;
        card.GetNode<Control>("%CardVfxContainer").Scale = widthScale;

        if (!paper)
        {
            energyIcon.Texture = model.EnergyIcon;
            energyIcon.Material = null;
            typePlaque.Material = isVanilla ? model.BannerMaterial : null;
            return;
        }
        PrintPaper(card);
        if (card.Visibility == ModelVisibility.Visible && CardStyles.Current == CardStyle.Print)
        {
            portrait.Material = PortraitFor(PrintColor(portrait.Texture, model.Type));
        }
    }

    /// <summary>The textures and materials that vanilla and other mods set again whenever a card changes.</summary>
    private static void PrintPaper(NCard card)
    {
        CardModel model = card.Model!;
        TextureRect frame = card.GetNode<TextureRect>("%Frame");
        frame.Texture = Skin.BlankCard;
        int mark = !SmallCards.Contains(card) || card.Visibility != ModelVisibility.Visible ? 0 : model.Type switch
        {
            CardType.Attack => 1, CardType.Skill => 2, CardType.Power => 3, _ => 0
        };
        frame.Material = FrameFor(model.Rarity, FootColor(model), mark);
        TextureRect energyIcon = card.GetNode<TextureRect>("%EnergyIcon");
        energyIcon.Texture = Skin.BlankSquare;
        energyIcon.Material = Skin.CostPill;
        // Mods whose frames show the type hide it.
        CanvasItem typePlaque = card.GetNode<CanvasItem>("%TypePlaque");
        typePlaque.Visible = true;
        typePlaque.Material = null;
    }

    private static void SetOutline(Label label, int size, Color shadow)
    {
        label.AddThemeConstantOverride("outline_size", size);
        label.AddThemeConstantOverride("shadow_outline_size", size);
        label.AddThemeColorOverride("font_shadow_color", shadow);
    }

    private static void Place(Control control, Rect2 rect)
    {
        control.Position = rect.Position;
        control.Size = rect.Size;
    }

    private static ShaderMaterial FrameFor(CardRarity rarity, Color foot, int mark)
    {
        if (!Frames.TryGetValue((rarity, foot, mark), out ShaderMaterial? material))
        {
            material = new ShaderMaterial { Shader = Skin.CardFrame };
            material.SetShaderParameter("tint", PaperTint(rarity));
            if (IsDark(rarity))
            {
                material.SetShaderParameter("pale_tint", DarkSheen);
            }
            material.SetShaderParameter("foot", foot);
            material.SetShaderParameter("mark", mark);
            Frames[(rarity, foot, mark)] = material;
        }
        return material;
    }

    private static bool IsDark(CardRarity rarity) => rarity == CardRarity.Curse;

    // The pool that vanilla takes the frame from, so characters of other mods have their own color as well.
    // Darker colors stay darker, which keeps the gold of a character apart from the gold paper of rare cards.
    private static Color FootColor(CardModel card)
    {
        if (IsDark(card.Rarity))
        {
            return CurseFoot;
        }
        Color pool = card.VisualCardPool.DeckEntryCardColor;
        pool.ToHsv(out float hue, out float saturation, out float value);
        return saturation < 0.25f
            ? Skin.Flat(pool)
            : Color.FromHsv(hue, Mathf.Min(saturation, 0.85f), Mathf.Clamp(value, 0.6f, 0.93f));
    }

    private static ShaderMaterial PortraitFor(Color color)
    {
        if (!Portraits.TryGetValue(color, out ShaderMaterial? material))
        {
            material = new ShaderMaterial { Shader = Skin.CardPortrait };
            material.SetShaderParameter("flat_color", color);
            Portraits[color] = material;
        }
        return material;
    }

    /// <summary>The color that the picture of a card is printed in.</summary>
    public static Color PrintColor(Texture2D? picture, CardType type) =>
        (picture == null ? null : MainColor.OfPicture(picture)) ?? PrintColor(type);

    private static Color PrintColor(CardType type) => type switch
    {
        CardType.Attack => new Color("f2606a"),
        CardType.Skill => new Color("18c1d0"),
        CardType.Power => new Color("a452f2"),
        CardType.Curse => new Color("6d7f93"),
        CardType.Quest => new Color("e2cb1c"),
        _ => new Color("a39d85"),
    };

    private static Color PaperTint(CardRarity rarity) => rarity switch
    {
        CardRarity.Uncommon => new Color("a3d3e6"),
        CardRarity.Rare => new Color("f0cd62"),
        CardRarity.Event => new Color("bfe6c4"),
        CardRarity.Quest => new Color("f3c591"),
        CardRarity.Curse => new Color("1c1623"),
        CardRarity.Status => new Color("b3b1a9"),
        _ => new Color("f6f0dc"),
    };
}
