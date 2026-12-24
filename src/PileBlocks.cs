using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// The draw, discard and exhaust piles as verb blocks at the ends of the hand. The ring of a block shows which part of
/// all cards is in the pile. The vanilla buttons keep their clicks, counts and animations.
/// </summary>
[HarmonyPatch]
internal static class PileBlocks
{
    private const float Radius = 74f;

    // The middle of the blocks, from the bottom corners of the screen.
    private static readonly Vector2 DrawCorner = new(150f, 100f);
    private static readonly Vector2 DiscardCorner = new(242f, 100f);
    private static readonly Vector2 ExhaustCorner = new(84f, 100f);
    private static readonly Vector2 HiddenBy = new(300f, 60f);

    private const float GlyphSize = 50f;
    private const int NumberSize = 25;
    private static readonly Vector2 PlateSize = new(54f, 32f);
    private static readonly Color Ring = new("a9e6ea");

    private static readonly Action<NCombatCardPile> PlaceAgain = AccessTools.MethodDelegate<Action<NCombatCardPile>>(
        AccessTools.Method(typeof(NCombatCardPile), "SetAnimInOutPositions"));
    private static readonly AccessTools.FieldRef<NCombatCardPile, Vector2> ShowPosition =
        AccessTools.FieldRefAccess<NCombatCardPile, Vector2>("_showPosition");
    private static readonly AccessTools.FieldRef<NCombatCardPile, Tween?> PositionTween =
        AccessTools.FieldRefAccess<NCombatCardPile, Tween?>("_positionTween");
    private static readonly AccessTools.FieldRef<NCombatCardPile, int> CurrentCount =
        AccessTools.FieldRefAccess<NCombatCardPile, int>("_currentCount");

    private static readonly List<Pile> Piles = new();

    private sealed class Pile
    {
        public required NCombatCardPile Button { get; init; }
        public required PileType Type { get; init; }
        public required StoneBlock Block { get; init; }
        public required Control Glyph { get; init; }
        public required Control Count { get; init; }
        public Player? Player { get; set; }
        public float Shown { get; set; } = -1f;

        /// <summary>The middle of the tile when the block is in its place, in the viewport.</summary>
        public Vector2 Middle { get; set; }
    }

    /// <summary>Where the cards of a pile come from and go to. Null where there is no block for it.</summary>
    public static Vector2? MiddleOf(PileType type) => Piles.Find(pile => pile.Type == type) is { } pile
        ? pile.Middle + new Vector2(TablePan.HandShift, 0f)
        : null;

    /// <summary>Fits the blocks to their places, which move with the table.</summary>
    public static void Lay()
    {
        foreach (Pile pile in Piles)
        {
            if (pile.Button.IsInsideTree())
            {
                Lay(pile);
            }
        }
    }

    private static void Lay(Pile pile)
    {
        NCombatCardPile button = pile.Button;
        Vector2 stage = pile.Middle + new Vector2(TablePan.HandShift, 0f) - button.GetViewportRect().Size / 2f;
        Rect2 disc = pile.Block.Place(stage, Radius, stage - button.Size / 2f);
        Vector2 lying = TableView.Lying(1f, stage.Y);
        pile.Glyph.Position = (button.Size - pile.Glyph.Size) / 2f;
        pile.Glyph.Scale = lying;
        pile.Count.Position = new Vector2(button.Size.X / 2f, disc.End.Y - stage.Y + button.Size.Y / 2f) - PlateSize / 2f;
        pile.Count.Scale = lying;
    }

    /// <summary>Runs every frame of a fight.</summary>
    public static void Update()
    {
        foreach (Pile pile in Piles)
        {
            if (!pile.Button.IsVisibleInTree())
            {
                continue;
            }
            TableView.ShearInPlace(pile.Glyph);
            TableView.ShearInPlace(pile.Count);
            int all = pile.Player?.PlayerCombatState?.AllCards.Count() ?? 0;
            float part = all == 0 ? 0f : Mathf.Min(CurrentCount(pile.Button) / (float)all, 1f);
            if (part != pile.Shown)
            {
                pile.Shown = part;
                pile.Block.Material.SetShaderParameter("health", new Vector4(part, part, 0f, part));
            }
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCombatCardPile), "ConnectSignals")]
    private static void BeforeConnectSignals(NCombatCardPile __instance)
    {
        (PileType type, Color color, int kind) = __instance switch
        {
            NDrawPileButton => (PileType.Draw, new Color("18c1d0"), 0),
            NDiscardPileButton => (PileType.Discard, new Color("e58a35"), 1),
            _ => (PileType.Exhaust, new Color("a463e0"), 2),
        };
        // Vanilla anchors the piles to the corners, which moves them again when their container gets its size.
        __instance.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        __instance.GrowHorizontal = Control.GrowDirection.End;
        __instance.GrowVertical = Control.GrowDirection.End;
        float flatness = TableView.FlatnessAt(__instance.GetViewportRect().Size.Y / 2f - DrawCorner.Y);
        __instance.Size = new Vector2(Radius * 2f, Radius * 2f * flatness);
        __instance.PivotOffset = __instance.Size / 2f;

        // Vanilla enlarges the icon when the pile is hovered or gets a card, and the block with it.
        Control icon = __instance.GetNode<Control>("Icon");
        icon.SelfModulate = Colors.Transparent;
        icon.PivotOffset = __instance.Size / 2f;
        StoneBlock block = new("CsUiPile", color);
        block.Material.SetShaderParameter("health_color", Ring);
        block.Material.SetShaderParameter("health", Vector4.Zero);
        icon.AddChild(block.Node);
        ShaderMaterial drawing = new() { Shader = Skin.PileGlyph };
        drawing.SetShaderParameter("kind", kind);
        ColorRect glyph = new()
        {
            Name = "CsUiGlyph",
            Material = drawing,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = Vector2.One * GlyphSize,
            PivotOffset = Vector2.One * GlyphSize / 2f,
        };
        icon.AddChild(glyph);

        Pile pile = new() { Button = __instance, Type = type, Block = block, Glyph = glyph, Count = MakeCount(__instance) };
        Piles.Add(pile);
        Viewport viewport = __instance.GetViewport();
        void Reposition()
        {
            // Vanilla may still be sliding the pile to its old place.
            PositionTween(__instance)?.Kill();
            PlaceAgain(__instance);
            __instance.Position = ShowPosition(__instance);
        }
        viewport.SizeChanged += Reposition;
        __instance.TreeExiting += () =>
        {
            viewport.SizeChanged -= Reposition;
            Piles.Remove(pile);
        };
    }

    /// <summary>Puts the number on a black plate, like the health of a creature.</summary>
    private static Control MakeCount(NCombatCardPile button)
    {
        Control count = button.GetNode<Control>("CountContainer");
        if (count.GetNodeOrNull<CanvasItem>("Background") is { } background)
        {
            background.Visible = false;
        }
        count.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        count.Size = PlateSize;
        count.PivotOffset = PlateSize / 2f;
        Panel plate = new() { MouseFilter = Control.MouseFilterEnum.Ignore, Size = PlateSize };
        plate.AddThemeStyleboxOverride("panel", Skin.Plate);
        count.AddChild(plate);
        count.MoveChild(plate, 0);

        MegaLabel number = count.GetNode<MegaLabel>("Count");
        number.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        number.MinFontSize = NumberSize;
        number.MaxFontSize = NumberSize;
        number.AddThemeFontSizeOverride("font_size", NumberSize);
        number.AddThemeColorOverride("font_color", Aspects.NumberColor);
        number.AddThemeColorOverride("font_outline_color", Skin.Ink);
        number.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        return count;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NDrawPileButton), "SetAnimInOutPositions")]
    private static void AfterPlaceDraw(NCombatCardPile __instance, ref Vector2 ____showPosition, ref Vector2 ____hidePosition) =>
        Place(__instance, isLeft: true, DrawCorner, ref ____showPosition, ref ____hidePosition);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NDiscardPileButton), "SetAnimInOutPositions")]
    private static void AfterPlaceDiscard(NCombatCardPile __instance, ref Vector2 ____showPosition, ref Vector2 ____hidePosition) =>
        Place(__instance, isLeft: false, DiscardCorner, ref ____showPosition, ref ____hidePosition);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NExhaustPileButton), "SetAnimInOutPositions")]
    private static void AfterPlaceExhaust(NCombatCardPile __instance, ref Vector2 ____showPosition, ref Vector2 ____hidePosition) =>
        Place(__instance, isLeft: false, ExhaustCorner, ref ____showPosition, ref ____hidePosition);

    private static void Place(NCombatCardPile button, bool isLeft, Vector2 corner, ref Vector2 show, ref Vector2 hide)
    {
        if (Piles.Find(pile => pile.Button == button) is not { } pile)
        {
            return;
        }
        Vector2 view = button.GetViewportRect().Size;
        pile.Middle = new Vector2(isLeft ? corner.X : view.X - corner.X, view.Y - corner.Y);
        show = pile.Middle - button.Size / 2f;
        hide = show + new Vector2(isLeft ? -HiddenBy.X : HiddenBy.X, HiddenBy.Y);
        Lay(pile);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCombatCardPile), nameof(NCombatCardPile.Initialize))]
    private static void AfterInitialize(NCombatCardPile __instance, Player player)
    {
        if (Piles.Find(pile => pile.Button == __instance) is { } pile)
        {
            pile.Player = player;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCombatCardPile), "OnFocus")]
    private static void AfterFocus(NCombatCardPile __instance) => TipPlace.Above(__instance);
}

/// <summary>Moves the End Turn button above the piles on the right, clear of the powers of the enemies.</summary>
[HarmonyPatch]
internal static class ButtonPlaces
{
    // From the bottom right corner of the screen to the top left corner of the button.
    private static readonly Vector2 EndTurn = new(236f, 251f);
    private static readonly Vector2 Ping = new(396f, 241f);
    private static readonly Vector2 Hidden = new(0f, 340f);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NEndTurnButton), "ShowPos", MethodType.Getter)]
    private static void EndTurnShown(Viewport ____viewport, ref Vector2 __result) =>
        __result = ____viewport.GetVisibleRect().Size - EndTurn;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NEndTurnButton), "HidePos", MethodType.Getter)]
    private static void EndTurnHidden(Viewport ____viewport, ref Vector2 __result) =>
        __result = ____viewport.GetVisibleRect().Size - EndTurn + Hidden;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPingButton), "ShowPos", MethodType.Getter)]
    private static void PingShown(Viewport ____viewport, ref Vector2 __result) =>
        __result = ____viewport.GetVisibleRect().Size - Ping;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPingButton), "HidePos", MethodType.Getter)]
    private static void PingHidden(Viewport ____viewport, ref Vector2 __result) =>
        __result = ____viewport.GetVisibleRect().Size - Ping + Hidden;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NEndTurnButton), "OnFocus")]
    private static void AfterFocus(NEndTurnButton __instance) => TipPlace.Above(__instance);
}
