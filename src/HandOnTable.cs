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
    private static void Postfix(NPlayerHand __instance)
    {
        SceneTree tree = __instance.GetTree();
        void Update()
        {
            LeanHand(__instance);
            CreatureBases.Update();
            EnergyPatches.Update();
            CardSlots.Update((float)tree.Root.GetProcessDeltaTime());
            CardTilt.EndFrame();
        }

        tree.ProcessFrame += Update;
        __instance.TreeExiting += () =>
        {
            tree.ProcessFrame -= Update;
            CardSlots.Clear();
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
    private const float CardScale = 0.5f;
    private const float Spacing = 152f;

    // Large hands move closer together to stay between the energy block and the End Turn button.
    private const float MaxWidth = 1120f;

    // The middle of the cards, up from the bottom of the screen.
    private const float RowY = -98f;
    private const float StageHalfHeight = 540f;

    [HarmonyPostfix]
    [HarmonyPatch(nameof(HandPosHelper.GetPosition))]
    private static void AfterGetPosition(int handSize, int cardIndex, ref Vector2 __result)
    {
        float spacing = handSize < 2 ? 0f : Mathf.Min(Spacing, MaxWidth / (handSize - 1));
        __result = new Vector2((cardIndex - (handSize - 1) / 2f) * spacing, RowY);
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(HandPosHelper.GetAngle))]
    private static void AfterGetAngle(ref float __result) => __result = 0f;

    [HarmonyPostfix]
    [HarmonyPatch(nameof(HandPosHelper.GetScale))]
    private static void AfterGetScale(ref Vector2 __result) =>
        __result = TableView.Lying(CardScale, StageHalfHeight + RowY);
}
