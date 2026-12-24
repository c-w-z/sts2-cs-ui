using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.HoverTips;

namespace CsUi;

/// <summary>
/// Keeps vanilla's flat grid working while its cards lie on the table: vanilla finds the cards where it left them, and
/// each <see cref="Spread"/> moves them back afterwards.
/// </summary>
[HarmonyPatch]
internal static class SpreadPatches
{
    private static readonly AccessTools.FieldRef<NCardGrid, int> FirstCard =
        AccessTools.FieldRefAccess<NCardGrid, int>("_slidingWindowCardIndex");
    private static readonly Action<NCardGrid> ReuseRow = AccessTools.MethodDelegate<Action<NCardGrid>>(
        AccessTools.Method(typeof(NCardGrid), "AllocateCardHolders"));
    private static readonly AccessTools.FieldRef<NCardHolder, Tween?> HoverTween =
        AccessTools.FieldRefAccess<NCardHolder, Tween?>("_hoverTween");

    // Vanilla reads and writes positions on the flat grid.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCardGrid), nameof(NCardGrid._Process))]
    private static void BeforeProcess(NCardGrid __instance)
    {
        if (CardSpread.Find(__instance) is { } spread)
        {
            foreach ((NGridCardHolder holder, Vector2 position) in spread.Flat)
            {
                holder.Position = position;
            }
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardGrid), nameof(NCardGrid._Process))]
    private static void AfterProcess(NCardGrid __instance)
    {
        if (CardSpread.Find(__instance) is not { } spread)
        {
            return;
        }
        // Vanilla reuses one row per frame, and forgets the rest when the grid comes to rest.
        for (int i = 0; i < spread.Rows.Count; i++)
        {
            int first = FirstCard(__instance);
            ReuseRow(__instance);
            if (FirstCard(__instance) == first)
            {
                break;
            }
        }
        spread.Remember();
        spread.Place();
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCardGrid), "InitGrid", [])]
    private static void BeforeInit(NCardGrid __instance)
    {
        if (CardSpread.Find(__instance) is { } spread)
        {
            spread.Forget();
        }
    }

    // The pointer can already be over a new card, which is then picked up before the grid's next frame.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardGrid), "InitGrid", [])]
    private static void AfterInit(NCardGrid __instance)
    {
        if (CardSpread.Find(__instance) is { } spread)
        {
            spread.Remember();
        }
    }

    // Vanilla puts a grid that is shorter than the screen in the middle.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardGrid), "ScrollLimitTop", MethodType.Getter)]
    private static void AfterLimitTop(NCardGrid __instance, ref float __result) =>
        __result = CardSpread.Find(__instance) == null ? __result : 0f;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardGrid), "ScrollLimitBottom", MethodType.Getter)]
    private static void AfterLimitBottom(NCardGrid __instance, ref float __result)
    {
        if (CardSpread.Find(__instance) is { } spread)
        {
            __result = Mathf.Min(spread.Grid.Size.Y - spread.Scroll.Size.Y - Mathf.Max(spread.RowsDown, 0f), 0f);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCardGrid), "ProcessGuiFocus")]
    private static void BeforeGuiFocus(NCardGrid __instance, Control focusedControl)
    {
        if (CardSpread.Find(__instance) is { } spread && focusedControl is NGridCardHolder holder
            && spread.Flat.TryGetValue(holder, out Vector2 position))
        {
            holder.Position = position;
        }
    }

    /// <summary>Vanilla reuses rows that leave the screen, which is larger here.</summary>
    [HarmonyTranspiler]
    [HarmonyPatch(typeof(NCardGrid), "AllocateCardHolders")]
    private static IEnumerable<CodeInstruction> UseWholeGrid(IEnumerable<CodeInstruction> instructions)
    {
        MethodInfo vanilla = AccessTools.Method(typeof(CanvasItem), nameof(CanvasItem.GetViewportRect));
        foreach (CodeInstruction instruction in instructions)
        {
            if (instruction.Calls(vanilla))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = AccessTools.Method(typeof(SpreadPatches), nameof(AreaOf));
            }
            yield return instruction;
        }
    }

    private static Rect2 AreaOf(CanvasItem grid)
    {
        Rect2 view = grid.GetViewportRect();
        return CardSpread.Find((NCardGrid)grid) == null ? view : new Rect2(view.Position, view.Size.X, Spread.GridHeight);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCardHolder), "DoCardHoverEffects")]
    private static void BeforeHover(NCardHolder __instance, bool isHovered)
    {
        if (isHovered && __instance is NGridCardHolder { CardNode: { } card } holder && CardSpread.Find(holder) is { } spread)
        {
            spread.Held = holder;
            CardTilt.Forget(card);
            // Vanilla places the hover tips next to the card.
            spread.Place(holder);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCardHolder), "DoCardHoverEffects")]
    private static void AfterHover(NCardHolder __instance, bool isHovered)
    {
        if (!isHovered && __instance is NGridCardHolder { CardNode: not null } holder && CardSpread.Find(holder) is { } spread)
        {
            HoverTween(holder)?.Kill();
            spread.Held = spread.Held == holder ? null : spread.Held;
            spread.Place(holder);
        }
    }

    /// <summary>The hitbox of a card that is picked up stays on the table, but its tips belong next to the card.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.SetAlignmentForCardHolder))]
    private static void BeforeTips(NCardHolder holder)
    {
        if (CardSpread.Find(holder)?.Held == holder)
        {
            Spread.ResetHitbox((NGridCardHolder)holder);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.SetAlignmentForCardHolder))]
    private static void AfterTips(NCardHolder holder)
    {
        if (CardSpread.Find(holder) is { } spread && spread.Held == holder)
        {
            spread.Place((NGridCardHolder)holder);
        }
    }
}
