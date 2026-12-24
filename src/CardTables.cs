using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;

namespace CsUi;

/// <summary>
/// Screens that show cards clear the table of the fight and lay the cards on it. Their prompt is a title bar at the
/// lower edge, and the cards that are about to change are shown in the window of a verb.
/// </summary>
[HarmonyPatch]
internal static class CardTables
{
    private const double FadeTime = 0.25;
    private const float EnchantmentTile = 56f;
    private static readonly Color Dim = new(0.012f, 0.03f, 0.04f, 0.72f);
    private static readonly Color TextColor = new("b4e4e6");
    private static readonly Color HintColor = new("8fbcc4");
    private static readonly StyleBoxFlat SlotBox = MakeSlotBox();
    private static readonly Vector2 SlotSize = new(258f, 356f);

    private static StyleBoxFlat MakeSlotBox()
    {
        StyleBoxFlat box = new()
        {
            BgColor = new Color(0.004f, 0.012f, 0.018f, 0.72f),
            BorderColor = new Color("5f9ea6"),
            ShadowColor = new Color(0.72f, 0.96f, 0.98f, 0.10f),
            ShadowSize = 10,
        };
        box.SetBorderWidthAll(2);
        box.SetCornerRadiusAll(7);
        return box;
    }

    /// <summary>Lays the empty table behind a screen. The peek button hides it with the cards.</summary>
    public static void LayTable(Control screen, NPeekButton? peek = null)
    {
        ColorRect table = Backdrop.LayTable(screen);
        table.Modulate = Colors.Transparent;
        table.CreateTween().TweenProperty(table, "modulate:a", 1f, FadeTime);
        peek?.AddTargets(table);
    }

    /// <summary>Prints the prompt and the labels that most of these screens have.</summary>
    public static void PrintLabels(Control screen)
    {
        if (screen.GetNodeOrNull<Control>("BottomText") is { } prompt)
        {
            ColorRect strip = prompt.GetNode<ColorRect>("ColorRect");
            strip.Color = Colors.White;
            strip.Material = VerbWindow.MakeTitleStrip();
            RichTextLabel text = prompt.GetNode<RichTextLabel>("%BottomLabel");
            MarginContainer margins = text.GetParent<MarginContainer>();
            margins.AddThemeConstantOverride("margin_left", 40);
            margins.AddThemeConstantOverride("margin_right", 40);
            margins.AddThemeConstantOverride("margin_top", 7);
            margins.AddThemeConstantOverride("margin_bottom", 17);
            text.AddThemeColorOverride("default_color", TextColor);
            text.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
            text.ApplyLocaleFontSubstitution(FontType.Bold, "normal_font");
        }
        if (screen.GetNodeOrNull<Label>("%ViewUpgradesLabel") is { } label)
        {
            PrintHint(label);
        }
    }

    /// <summary>Small text on the table that explains a key or a box.</summary>
    public static void PrintHint(Label label)
    {
        label.AddThemeColorOverride("font_color", HintColor);
        label.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        label.AddThemeColorOverride("font_outline_color", Skin.Ink);
    }

    /// <summary>Draws a slot on the table for every card of a row.</summary>
    public static Control LaySlots(Control row, int count, float pitch)
    {
        Control slots = new() { Name = "CsUiSlots", MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddSibling(slots);
        row.GetParent().MoveChild(slots, row.GetIndex());
        slots.SetAnchorsPreset(Control.LayoutPreset.Center);
        slots.OffsetLeft = slots.OffsetRight = 0f;
        slots.OffsetTop = slots.OffsetBottom = row.OffsetTop;
        for (int i = 0; i < count; i++)
        {
            Panel slot = new()
            {
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Size = SlotSize,
                Position = new Vector2((i - (count - 1) / 2f) * pitch, 0f) - SlotSize / 2f,
            };
            slot.AddThemeStyleboxOverride("panel", SlotBox);
            slots.AddChild(slot);
        }
        return slots;
    }

    /// <summary>
    /// While the player looks at the fight, these screens show piles of their own. They have to cover those of the fight.
    /// </summary>
    private static void AlignPiles(Control screen, NPeekButton peek)
    {
        if (screen.GetNodeOrNull<NCombatPilesContainer>("%CombatPiles") is not { } piles)
        {
            return;
        }
        peek.Toggled += _ =>
        {
            if (peek.IsPeeking && NCombatRoom.Instance?.Ui is { } fight)
            {
                piles.DrawPile.GlobalPosition = fight.DrawPile.GlobalPosition;
                piles.DiscardPile.GlobalPosition = fight.DiscardPile.GlobalPosition;
                piles.ExhaustPile.GlobalPosition = fight.ExhaustPile.GlobalPosition;
            }
        };
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardGridSelectionScreen), "ConnectSignalsAndInitGrid")]
    private static void AfterSelectionGrid(NCardGridSelectionScreen __instance, NPeekButton ____peekButton)
    {
        LayTable(__instance, ____peekButton);
        PrintLabels(__instance);
        AlignPiles(__instance, ____peekButton);
        foreach (Control container in __instance.GetChildren().OfType<Control>())
        {
            if (container.GetNodeOrNull<ColorRect>("Background") is { } background)
            {
                background.Color = Dim;
                PreviewWindow.Open(__instance, container);
            }
        }
    }

    /// <summary>What an enchantment does is a sheet of paper, like a hover tip.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NDeckEnchantSelectScreen), nameof(NDeckEnchantSelectScreen._Ready))]
    private static void AfterEnchant(Control ____enchantmentDescriptionContainer, TextureRect ____enchantmentIcon)
    {
        Control container = ____enchantmentDescriptionContainer;
        container.GetNode<CanvasItem>("ColorRect").Visible = false;
        ColorRect paper = Paper.Make();
        container.AddChild(paper);
        container.MoveChild(paper, 0);
        Paper.PrintTitle(container.GetNode<Label>("%EnchantmentTitle"), Skin.Ink);
        Paper.PrintText(container.GetNode<RichTextLabel>("%EnchantmentDescription"));
        MarginContainer margins = container.GetNode<MarginContainer>("MarginContainer");
        margins.AddThemeConstantOverride("margin_left", 18);
        margins.AddThemeConstantOverride("margin_top", 14);
        margins.AddThemeConstantOverride("margin_right", 20);
        margins.AddThemeConstantOverride("margin_bottom", 16);
        margins.GetNode("HBoxContainer").Set("theme_override_constants/separation", 16);

        Color color = MainColor.Of(____enchantmentIcon.Texture);
        ShaderMaterial print = SmallCard.IconPrint(color);
        print.SetShaderParameter("inset", 0.76f);
        print.SetShaderParameter("middle", Vector2.One * EnchantmentTile / 2f);
        ____enchantmentIcon.Material = print;
        ____enchantmentIcon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        ____enchantmentIcon.StretchMode = TextureRect.StretchModeEnum.Scale;
        ____enchantmentIcon.CustomMinimumSize = Vector2.One * EnchantmentTile;
        ____enchantmentIcon.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        ColorRect tile = Aspects.MakeTile(EnchantmentTile);
        tile.ShowBehindParent = true;
        ____enchantmentIcon.AddChild(tile);
        Aspects.Print(tile, ____enchantmentIcon, color, Aspects.Pattern.Circle);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardsViewScreen), "ConnectSignals")]
    private static void AfterView(NCardsViewScreen __instance)
    {
        CardSpread.Lay(__instance);
        PrintLabels(__instance);
    }

    // Vanilla paints the bar behind the sort buttons in the color of the character.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NDeckViewScreen), nameof(NDeckViewScreen._Ready))]
    private static void AfterDeck(Control ____bg) => ____bg.Material = VerbWindow.MakeTitleStrip();

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardPileScreen), nameof(NCardPileScreen._Ready))]
    private static void AfterPile(NCardPileScreen __instance)
    {
        __instance.GetNode<CanvasItem>("Background").SelfModulate = Colors.Transparent;
        CardSpread.Lay(__instance);
        PrintLabels(__instance);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardRewardSelectionScreen), nameof(NCardRewardSelectionScreen._Ready))]
    private static void AfterReward(NCardRewardSelectionScreen __instance)
    {
        LayTable(__instance);
        PrintHint(__instance.GetNode<Label>("%InspectPrompt/Label"));
    }

    // Rerolls can change the number of cards.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardRewardSelectionScreen), nameof(NCardRewardSelectionScreen.RefreshOptions))]
    private static void AfterRewardOptions(Control ____cardRow, System.Collections.ICollection ____options)
    {
        Control ui = ____cardRow.GetParent<Control>();
        if (ui.GetNodeOrNull<Control>("CsUiSlots") is { } old)
        {
            ui.RemoveChild(old);
            old.QueueFree();
        }
        LaySlots(____cardRow, ____options.Count, 350f);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NChooseACardSelectionScreen), nameof(NChooseACardSelectionScreen._Ready))]
    private static void AfterChoice(NChooseACardSelectionScreen __instance, Control ____cardRow, NPeekButton ____peekButton)
    {
        LayTable(__instance, ____peekButton);
        ____peekButton.AddTargets(LaySlots(____cardRow, ____cardRow.GetChildCount(), 340f));
        PrintHint(__instance.GetNode<Label>("%InspectPrompt/HBoxContainer/Label"));
        AlignPiles(__instance, ____peekButton);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NChooseABundleSelectionScreen), nameof(NChooseABundleSelectionScreen._Ready))]
    private static void AfterBundles(NChooseABundleSelectionScreen __instance, NPeekButton ____peekButton) =>
        LayTable(__instance, ____peekButton);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCardRewardAlternativeButton), nameof(NCardRewardAlternativeButton._Ready))]
    private static void BeforeAlternative(NCardRewardAlternativeButton __instance)
    {
        TextureRect image = __instance.GetNode<TextureRect>("Image");
        image.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        Rect2 pill = new Rect2(Vector2.Zero, __instance.CustomMinimumSize).Grow(-5f);
        PaperButton.Print(image, pill);
        PaperButton.PrintLabel(__instance.GetNode<Label>("Label"), pill.GrowIndividual(-20f, 0f, -20f, 0f));
    }
}

/// <summary>The window around the cards that are about to change. It grows with the number of cards.</summary>
internal static class PreviewWindow
{
    private const float CardHalfWidth = 150f;
    private const float Side = 70f;
    private const float MinHalfWidth = 380f;
    private const float TitleLeft = 64f;
    private const float Above = 211f + 34f + VerbWindow.TitleHeight;
    private const float Below = 211f + 46f;
    private const string Icons = "res://images/ui/reward_screen/";
    private static readonly Shader LitArrow = Skin.LoadShader("lit_arrow");

    public static void Open(Control screen, Control container)
    {
        Control holder = new() { Name = "CsUiPreview", MouseFilter = Control.MouseFilterEnum.Ignore };
        container.AddChild(holder);
        container.MoveChild(holder, container.GetNode("Background").GetIndex() + 1);
        holder.SetAnchorsPreset(Control.LayoutPreset.Center);
        holder.OffsetTop = -Above;
        holder.OffsetBottom = Below;
        ColorRect window = VerbWindow.Open(holder);
        Label title = new()
        {
            Position = new Vector2(TitleLeft, 0f),
            HorizontalAlignment = HorizontalAlignment.Left,
            ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        window.AddChild(title);
        title.AddThemeFontOverride("font", screen.GetNode<RichTextLabel>("%BottomLabel").GetThemeFont("normal_font"));
        title.AddThemeFontSizeOverride("font_size", 30);
        VerbWindow.PrintTitle(title);
        container.VisibilityChanged += () => OnVisibilityChanged(screen, container, holder, title);
        if (container.GetNodeOrNull<Control>("TransformPreview") is { } preview)
        {
            PrintArrows(preview);
        }
    }

    private static void HangTile(Control screen, ColorRect window)
    {
        (Texture2D icon, Color color) = screen switch
        {
            NDeckUpgradeSelectScreen => (Load("reward_icon_card_upgrade.png"), new Color("7fcf5a")),
            NDeckEnchantSelectScreen when screen.GetNode<TextureRect>("%EnchantmentIcon").Texture is { } enchantment =>
                (enchantment, MainColor.Of(enchantment)),
            _ => (Load("reward_icon_card.png"), new Color("a452f2")),
        };
        VerbWindow.HangTile(window, icon, color);
    }

    private static Texture2D Load(string icon) => ResourceLoader.Load<Texture2D>(Icons + icon);

    private static void OnVisibilityChanged(Control screen, Control container, Control holder, Label title)
    {
        if (!container.IsInsideTree() || screen.GetNodeOrNull<Control>("BottomText") is not { } prompt)
        {
            return;
        }
        // The window repeats the prompt in its title.
        prompt.Modulate = container.Visible ? Colors.Transparent : Colors.White;
        if (container.Visible)
        {
            if (holder.GetNode<ColorRect>("CsUiWindow") is var window && !window.HasNode("CsUiAspect"))
            {
                HangTile(screen, window);
            }
            title.Text = screen.GetNode<RichTextLabel>("%BottomLabel").GetParsedText();
            holder.Visible = false;
            // Vanilla places and scales the cards until the end of this frame.
            container.GetTree().Connect(
                SceneTree.SignalName.ProcessFrame,
                Callable.From(() => Fit(container, holder, title)),
                (uint)GodotObject.ConnectFlags.OneShot);
        }
    }

    private static void Fit(Control container, Control holder, Label title)
    {
        if (!GodotObject.IsInstanceValid(holder) || !holder.IsInsideTree())
        {
            return;
        }
        float middle = container.GetGlobalRect().GetCenter().X;
        float half = MinHalfWidth;
        foreach (NPreviewCardHolder card in container.FindChildren("*", owned: false).OfType<NPreviewCardHolder>())
        {
            Transform2D place = card.GetGlobalTransform();
            half = Mathf.Max(half, Mathf.Abs(place.Origin.X - middle) + CardHalfWidth * place.Scale.X + Side);
        }
        half = Mathf.Min(half, container.Size.X / 2f - 20f);
        holder.OffsetLeft = -half;
        holder.OffsetRight = half;
        title.Size = new Vector2(half * 2f - TitleLeft - 24f, VerbWindow.TitleHeight - 8f);
        holder.Visible = true;
    }

    /// <summary>Replaces the painted arrows between two cards.</summary>
    public static void PrintArrows(Control preview)
    {
        Control arrows = preview.GetNode<Control>("Arrows");
        foreach (CanvasItem painted in arrows.GetChildren().OfType<CanvasItem>())
        {
            painted.Visible = false;
        }
        Vector2 size = new(200f, 64f);
        arrows.AddChild(new ColorRect
        {
            Material = new ShaderMaterial { Shader = LitArrow },
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = size,
            Position = -size / 2f,
        });
    }
}

/// <summary>The arrows between a card and its upgraded or enchanted version, which fights show as well.</summary>
[HarmonyPatch]
internal static class PreviewArrowPatches
{
    private static IEnumerable<MethodBase> TargetMethods() =>
    [
        AccessTools.Method(typeof(NUpgradePreview), nameof(NUpgradePreview._Ready)),
        AccessTools.Method(typeof(NEnchantPreview), nameof(NEnchantPreview._Ready)),
    ];

    private static void Postfix(Control __instance) => PreviewWindow.PrintArrows(__instance);
}

/// <summary>Pills of ivory paper with only a sign on them, for square buttons.</summary>
[HarmonyPatch]
internal static class PaperGlyph
{
    /// <summary>Matches paper_glyph.gdshader.</summary>
    public enum Sign
    {
        Eye,
        Left,
        Right,
    }

    // Where the pill of the shader is in the flash of the peek button, which is a little larger than the button.
    private static readonly Rect2 PillInFlash = new(29f, 47f, 104f, 68f);
    private static readonly Shader Glyph = Skin.LoadShader("paper_glyph");

    /// <summary>Call this before the vanilla _Ready of the button, which keeps the material.</summary>
    public static void Print(TextureRect image, Sign sign)
    {
        ShaderMaterial material = new() { Shader = Glyph };
        material.SetShaderParameter("glyph", (int)sign);
        image.Texture = Skin.BlankSquare;
        image.Material = material;
    }

    /// <summary>The eye that hides the cards to look at the fight.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NPeekButton), nameof(NPeekButton._Ready))]
    private static void BeforePeek(NPeekButton __instance)
    {
        Print(__instance.GetNode<TextureRect>("%Visuals"), Sign.Eye);
        PaperButton.PrintGlow(__instance.GetNode<TextureRect>("%Flash"), PillInFlash);
    }
}
