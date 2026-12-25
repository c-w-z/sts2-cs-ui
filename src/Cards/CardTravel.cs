using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;

namespace CsUi;

/// <summary>
/// How cards move between the hand and the blocks of the piles. Drawn cards come out of the block of the draw pile.
/// Discarded cards slide over the table to the side of a block, which then pulls them in.
/// </summary>
[HarmonyPatch]
internal static class CardTravel
{
    // Drawn cards grow on the block, and leave it a little before they have their full size.
    private const float DrawTime = 0.46f;
    private const float DrawnScale = 0.05f;
    private const float GrowingPart = 0.45f;
    private const float RestingPart = 0.24f;

    // Where a card stops before the block pulls it in.
    private const float Reach = 128f;
    private const float SlidingScale = 0.42f;
    private const float PulledScale = 0.03f;

    // Seconds, and how much longer the way over the whole table takes.
    private const float SlideTime = 0.24f;
    private const float SlideTimePerScreen = 0.22f;
    private const float PullTime = 0.17f;
    private const float FastPart = 0.6f;
    private const float InstantTime = 0.01f;

    private static readonly ConditionalWeakTable<NCard, object> Drawn = new();
    private static readonly Action<NCardFlyVfx, TaskCompletionSource> SetCompletion =
        AccessTools.MethodDelegate<Action<NCardFlyVfx, TaskCompletionSource>>(
            AccessTools.PropertySetter(typeof(NCardFlyVfx), nameof(NCardFlyVfx.SwooshAwayCompletion)));

    [HarmonyPostfix]
    [HarmonyPatch(typeof(CardPileCmd), "CreateCardNodeAndUpdateVisuals")]
    private static void AfterCreateCard(
        NCard __result, PileType? oldPileType, PileType targetPileType, bool owningPlayerIsLocal)
    {
        if (owningPlayerIsLocal && targetPileType == PileType.Hand && oldPileType is { } from
            && PileBlocks.MiddleOf(from) is { } middle)
        {
            __result.GlobalPosition = middle;
            __result.Visible = false;
            Drawn.AddOrUpdate(__result, middle);
        }
    }

    // The only thing that vanilla animates here is the scale, which belongs to the travel.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(CardPileCmd), "AppendPileLerpTween")]
    private static bool BeforeAppendTween(NCard cardNode, PileType typePile) =>
        typePile != PileType.Hand || !Drawn.TryGetValue(cardNode, out _);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPlayerHand), nameof(NPlayerHand.Add))]
    private static void AfterAddToHand(NPlayerHand __instance, NCard card, NHandCardHolder __result)
    {
        if (Drawn.TryGetValue(card, out object? middle))
        {
            Drawn.Remove(card);
            // Otherwise vanilla moves the holder at the same time, and the card with it.
            __result.Position = __result.TargetPosition;
            __result.Scale = HandPosHelper.GetScale(Math.Max(__instance.ActiveHolders.Count, 1));
            TaskHelper.RunSafely(Draw(__result, card, (Vector2)middle));
        }
    }

    /// <summary>Moves a card out of a block to its holder in the hand.</summary>
    private static async Task Draw(NHandCardHolder holder, NCard card, Vector2 middle)
    {
        float duration = DrawTime * Speed();
        float part = 0f;
        void Place()
        {
            if (GodotObject.IsInstanceValid(card) && GodotObject.IsInstanceValid(holder) && holder.CardNode == card && part < 1f)
            {
                card.GlobalPosition = middle.Lerp(holder.GlobalPosition, Mathf.SmoothStep(RestingPart, 1f, part));
                card.Scale = Vector2.One * Mathf.Lerp(DrawnScale, 1f, Mathf.SmoothStep(0f, GrowingPart, part));
                card.Visible = true;
            }
        }
        for (float time = 0f; time < duration; time += (float)holder.GetProcessDeltaTime())
        {
            part = time / duration;
            // After vanilla has moved the holder in this frame, which makes room for other cards.
            Callable.From(Place).CallDeferred();
            await holder.AwaitProcessFrame();
            // The card may have been played or discarded already.
            if (!GodotObject.IsInstanceValid(holder) || !GodotObject.IsInstanceValid(card) || holder.CardNode != card)
            {
                return;
            }
        }
        part = 1f;
        card.Visible = true;
        card.Position = Vector2.Zero;
        card.Scale = Vector2.One;
    }

    private static float Speed() => SaveManager.Instance.PrefsSave.FastMode switch
    {
        FastModeType.Instant => InstantTime,
        FastModeType.Fast => FastPart,
        _ => 1f,
    };

    // Vanilla takes cards out of the hand at their full size.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(CardPileCmd), "MoveCardNodeToNewPileBeforeTween")]
    private static void BeforeMoveCard(NCard cardNode, PileType newPileType, out Vector2? __state)
    {
        bool isLeaving = newPileType is PileType.Draw or PileType.Discard or PileType.Exhaust
            && NPlayerHand.Instance?.IsAncestorOf(cardNode) == true;
        __state = isLeaving ? cardNode.GetGlobalTransform().Scale : null;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(CardPileCmd), "MoveCardNodeToNewPileBeforeTween")]
    private static void AfterMoveCard(NCard cardNode, Vector2? __state)
    {
        if (__state is { } scale)
        {
            cardNode.Scale = scale;
            cardNode.CardHighlight.AnimHideInstantly();
            CardTilt.Lean(cardNode, TableView.ShearAt(TableView.ToStage(cardNode, cardNode.GlobalPosition)), isSmall: true);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCardFlyVfx), "PlayAnim")]
    private static bool InsteadOfFlying(
        NCardFlyVfx __instance,
        NCard ____card,
        bool ____isAddingToPile,
        ref NCardTrailVfx? ____vfx,
        CancellationTokenSource ____cancelToken,
        ref Task __result)
    {
        if (____card.Model?.Pile is not { } pile || PileBlocks.MiddleOf(pile.Type) is not { } middle)
        {
            return true;
        }
        ____vfx?.QueueFreeSafely();
        ____vfx = null;
        SfxCmd.PlayCardSwooshSfx(pile);
        __result = Travel(__instance, ____card, middle, ____isAddingToPile, ____cancelToken.Token);
        return false;
    }

    private static async Task Travel(
        NCardFlyVfx vfx, NCard card, Vector2 middle, bool isAddingToPile, CancellationToken cancelled)
    {
        TaskCompletionSource completion = new();
        SetCompletion(vfx, completion);
        Vector2 view = card.GetViewportRect().Size;
        Vector2 start = card.GlobalPosition;
        Vector2 beside = middle + new Vector2(middle.X > view.X / 2f ? -Reach : Reach, 0f);
        Vector2 startScale = card.Scale;
        Vector2 lying = TableView.Lying(SlidingScale, middle.Y - view.Y / 2f);
        float speed = Speed();
        float slide = (SlideTime + SlideTimePerScreen * start.DistanceTo(beside) / view.X) * speed;
        float pull = PullTime * speed;
        card.Rotation = 0f;

        for (float time = 0f; time < slide + pull;)
        {
            await vfx.AwaitProcessFrame();
            if (cancelled.IsCancellationRequested || !GodotObject.IsInstanceValid(card))
            {
                completion.TrySetResult();
                return;
            }
            time += (float)vfx.GetProcessDeltaTime();
            if (time < slide)
            {
                float way = Mathf.SmoothStep(0f, 1f, time / slide);
                card.GlobalPosition = start.Lerp(beside, way);
                card.Scale = startScale.Lerp(lying, Mathf.Min(way * 1.6f, 1f));
            }
            else
            {
                // Over the block, which is part of the UI in front of the table.
                Layers.Put(card, Layers.Falling);
                float way = Mathf.Min((time - slide) / pull, 1f);
                way *= way;
                card.GlobalPosition = beside.Lerp(middle, way);
                card.Scale = lying * Mathf.Lerp(1f, PulledScale, way);
            }
            CardTilt.Lean(card, TableView.ShearAt(card.GlobalPosition - view / 2f), isSmall: true);
        }

        card.Visible = false;
        Layers.Return(card);
        if (isAddingToPile)
        {
            card.Model?.Pile?.InvokeCardAddFinished();
        }
        completion.TrySetResult();
        CardTilt.Forget(card);
        card.QueueFreeSafely();
    }
}
