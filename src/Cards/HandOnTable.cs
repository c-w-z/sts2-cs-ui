using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace CsUi;

/// <summary>
/// The hand lies in a row of small cards on the near side of the table, and the hovered card is picked up. Also runs
/// the per-frame work of everything on the table.
/// </summary>
[HarmonyPatch(typeof(NPlayerHand), nameof(NPlayerHand._Ready))]
internal static class HandOnTable
{
    private static readonly System.Action<NPlayerHand> Refresh = AccessTools.MethodDelegate<System.Action<NPlayerHand>>(
        AccessTools.Method(typeof(NPlayerHand), "RefreshLayout"));

    private static void Postfix(NPlayerHand __instance)
    {
        SceneTree tree = __instance.GetTree();
        void Resize()
        {
            HandPatches.View = __instance.GetViewportRect().Size;
            Refresh(__instance);
        }
        Resize();
        tree.Root.SizeChanged += Resize;
        void Update()
        {
            float delta = (float)tree.Root.GetProcessDeltaTime();
            LeanHand(__instance);
            CreatureBases.Update();
            PileBlocks.Update();
            CardSlots.Update(delta);
            EnergyCards.Update(delta);
            CardTilt.EndFrame();
        }

        tree.ProcessFrame += Update;
        __instance.TreeExiting += () =>
        {
            tree.ProcessFrame -= Update;
            tree.Root.SizeChanged -= Resize;
            CardSlots.Clear();
            EnergyCards.Clear();
        };
    }

    private static void LeanHand(NPlayerHand hand)
    {
        Control container = hand.CardHolderContainer;
        for (int i = 0; i < container.GetChildCount(); i++)
        {
            if (container.GetChild(i) is NHandCardHolder holder && holder != hand.FocusedHolder)
            {
                CardTilt.Lean(
                    holder.CardNode,
                    TableView.ShearAt(TableView.ToStage(holder, holder.GlobalPosition)),
                    isSmall: true);
            }
        }
    }
}

/// <summary>Replaces the vanilla fan with a row of small cards, seen at the angle of the table.</summary>
[HarmonyPatch(typeof(HandPosHelper))]
internal static class HandPatches
{
    private const float CardWidth = 270f;
    private const float CardScale = 0.5f;
    private const float Spacing = 152f;

    // The largest hands shrink a little to fit between the energy block and the End Turn button without overlapping.
    public static Vector2 View { private get; set; } = new(1920f, 1080f);
    private static float MaxWidth => Mathf.Min(1300f, View.X - 620f);
    private const float MinGap = 8f;

    // How far cards make room for the one that is picked up between them.
    private const float FocusShift = 72f;

    // The middle of the cards, up from the bottom of the screen.
    private const float RowY = -98f;

    [HarmonyPostfix]
    [HarmonyPatch(nameof(HandPosHelper.GetPosition))]
    private static void AfterGetPosition(int handSize, int cardIndex, ref Vector2 __result)
    {
        __result = new Vector2((cardIndex - (handSize - 1) / 2f) * SpacingOf(handSize), RowY);
    }

    private static float ScaleOf(int handSize) =>
        Mathf.Min(CardScale, (MaxWidth - (handSize - 1) * MinGap) / (handSize * CardWidth));

    private static float SpacingOf(int handSize) =>
        handSize < 2 ? 0f : Mathf.Min(Spacing, (MaxWidth - CardWidth * ScaleOf(handSize)) / (handSize - 1));

    /// <summary>Vanilla squeezes the neighbors of the hovered card together. Here each side moves as one.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPlayerHand), "RefreshLayout")]
    private static void AfterRefreshLayout(NPlayerHand __instance)
    {
        IReadOnlyList<NHandCardHolder> holders = __instance.ActiveHolders;
        if (__instance.FocusedHolder is not { } focused)
        {
            return;
        }
        float width = (holders.Count - 1) * SpacingOf(holders.Count) + CardWidth * ScaleOf(holders.Count);
        float shift = Mathf.Clamp((MaxWidth - width) / 2f, 0f, FocusShift);
        Vector2 aside = new(-shift, 0f);
        for (int i = 0; i < holders.Count; i++)
        {
            if (holders[i] == focused)
            {
                aside = -aside;
            }
            else
            {
                holders[i].SetTargetPosition(HandPosHelper.GetPosition(holders.Count, i) + aside);
            }
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(HandPosHelper.GetAngle))]
    private static void AfterGetAngle(ref float __result) => __result = 0f;

    [HarmonyPostfix]
    [HarmonyPatch(nameof(HandPosHelper.GetScale))]
    private static void AfterGetScale(int handSize, ref Vector2 __result) =>
        __result = TableView.Lying(ScaleOf(handSize), View.Y / 2f + RowY);
}
