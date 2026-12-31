using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.TreasureRoomRelic;
using MegaCrit.Sts2.Core.Runs;

namespace CsUi;

/// <summary>
/// The relics of the chest as small cards. They come out of the verb and lie down in front of it, and the one that is
/// pointed at is picked up. When a hand takes a relic, or players fight for it, it stands up and vanilla moves it.
/// </summary>
[HarmonyPatch]
internal static class TreasureRelics
{
    private static readonly ConditionalWeakTable<NTreasureRoomRelicHolder, TreasureRelic> Relics = new();

    /// <summary>The relics of the last chest that was opened.</summary>
    public static List<TreasureRelic> InUse { get; } = new();

    public static TreasureRelic? Of(NTreasureRoomRelicHolder holder) =>
        Relics.TryGetValue(holder, out TreasureRelic? relic) ? relic : null;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTreasureRoomRelicHolder), nameof(NTreasureRoomRelicHolder.Initialize))]
    private static void AfterInitialize(NTreasureRoomRelicHolder __instance, RelicModel relic) =>
        Relics.AddOrUpdate(__instance, new TreasureRelic(__instance, relic, Of(__instance)?.VanillaMiddle));

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTreasureRoomRelicCollection), nameof(NTreasureRoomRelicCollection.AnimIn))]
    private static void AfterAnimIn(NTreasureRoomRelicCollection __instance)
    {
        InUse.Clear();
        foreach (NTreasureRoomRelicHolder holder in __instance.HoldersInUse)
        {
            if (Of(holder) is { } relic)
            {
                InUse.Add(relic);
                relic.Rise();
            }
        }
    }

    /// <summary>Tips go next to the card that is held. Vanilla puts them below the icon, where its name is.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.SetAlignmentForRelic))]
    private static bool BeforeAlignTips(NHoverTipSet __instance, NRelic relic)
    {
        if (relic.GetParent() is not NTreasureRoomRelicHolder holder || Of(holder) is not { } card)
        {
            return true;
        }
        __instance.SetAlignment(card.HeldArea, HoverTip.GetHoverTipAlignment(holder));
        return false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTreasureRoomRelicHolder), "OnFocus")]
    private static void AfterFocus(NTreasureRoomRelicHolder __instance, Tween? ____tween) => Hold(__instance, ____tween, true);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTreasureRoomRelicHolder), "OnUnfocus")]
    private static void AfterUnfocus(NTreasureRoomRelicHolder __instance, Tween? ____tween) => Hold(__instance, ____tween, false);

    // Vanilla would only grow the relic a little.
    private static void Hold(NTreasureRoomRelicHolder holder, Tween? tween, bool isHeld)
    {
        if (Of(holder) is { } relic)
        {
            tween?.Kill();
            relic.Hold(isHeld);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTreasureRoomRelicHolder), "OnPress")]
    private static void AfterPress(Tween? ____tween) => ____tween?.Kill();

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NTreasureRoomRelicHolder), "OnRelease")]
    private static void AfterRelease(Tween? ____tween) => ____tween?.Kill();
}

/// <summary>
/// One relic. The holder covers as much as the card does while it is held, so that a finger on the card always holds it,
/// and there is no gap to the neighbors. Only the relic in it moves.
/// </summary>
internal sealed class TreasureRelic
{
    // Several relics are smaller than a single one. Stage pixels.
    private const float OnlyScale = 1.4f;
    private const float Scale = 1.15f;
    private const float HeldScale = 1.7f;
    private const float TakenScale = 1.4f;
    private const float Pitch = 158f;
    private const float Row = 168f;
    private const float FarRow = 108f;
    private const float NearRow = 268f;
    private const int LongestRow = 6;

    // Vanilla draws relics here at twice their size.
    private const float RelicScale = 2f;
    private const float TipGap = 20f;
    private const float VotesTop = 8f;
    private const float VotesHeight = 30f;

    // Vanilla lets the relics jump up during this time.
    private const float RiseTime = 1.05f;
    private const float RiseStart = 0.25f;
    private const float RiseEnd = 0.8f;
    private const float RiseHeight = 70f;
    private const float FirstScale = 0.4f;

    private readonly NTreasureRoomRelicHolder _holder;
    private readonly Node _home;
    private readonly Control _card;
    private readonly Vector2 _place;
    private readonly float _scale;
    private float _rise = 1f;
    private bool _isHeld;
    private bool _isTaken;

    /// <summary>Where vanilla has the middle of the relic, in stage pixels.</summary>
    public Vector2 VanillaMiddle { get; }

    /// <summary>Where the middle of the relic is on the table, in stage pixels.</summary>
    public Vector2 Middle => _place;

    /// <summary>The size of what the pointer finds around the middle.</summary>
    public Vector2 Touch { get; }

    /// <summary>The holder keeps its new place when it gets another relic, so its first one has to be known then.</summary>
    public TreasureRelic(NTreasureRoomRelicHolder holder, RelicModel relic, Vector2? vanillaMiddle)
    {
        VanillaMiddle = vanillaMiddle
            ?? new Vector2(holder.OffsetLeft + holder.OffsetRight, holder.OffsetTop + holder.OffsetBottom) / 2f;
        _holder = holder;
        _home = holder.GetParent();
#if GAME_111
        // The holder for a single relic lies in front of those for several, in the same container.
        int count = RunManager.Instance.TreasureRoomRelicSynchronizer.CurrentRelics!.Count;
        int index = count == 1 ? 0 : holder.GetIndex() - 1;
#else
        int count = _home.GetChildCount();
        int index = holder.GetIndex();
#endif
        int columns = count <= LongestRow ? count : (count + 1) / 2;
        bool isFar = index < columns;
        int inRow = isFar ? columns : count - columns;
        float row = count <= LongestRow ? Row : isFar ? FarRow : NearRow;
        float first = count <= LongestRow ? Row : FarRow;
        _place = new Vector2(TableView.Towards((index % columns - (inRow - 1) / 2f) * Pitch, first, row), row);
        _scale = TableView.Towards(count == 1 ? OnlyScale : Scale, first, row);
        Touch = new Vector2(
            Mathf.Min(Pitch, SmallCard.Size.X * HeldScale),
            count <= LongestRow ? SmallCard.Size.Y * HeldScale : NearRow - FarRow);

        NRelic node = holder.Relic;
        node.Icon.Visible = false;
        node.Outline.Visible = false;
        _card = WareCard.Make(node, relic.BigIcon, relic.Title.GetFormattedText(), Ground.Planks, PictureKind.Relic);
        _card.Position = node.PivotOffset - SmallCard.Size / 2f;
        _card.Scale = Vector2.One / RelicScale;

        holder.CustomMinimumSize = Vector2.Zero;
        holder.Rotation = 0f;
        holder.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        Place();
    }

    /// <summary>Where the card is on the screen while it is held, with room for its border.</summary>
    public Rect2 HeldArea
    {
        get
        {
            Vector2 size = SmallCard.Size * HeldScale;
            return new Rect2(_holder.GetGlobalRect().GetCenter() - size / 2f, size).GrowIndividual(TipGap, 0f, TipGap, 0f);
        }
    }

    public void Place()
    {
        if (_isTaken)
        {
            return;
        }
        if (_holder.GetParent() != _home)
        {
            _isTaken = true;
            SmallCard.SetBorder(_card, false);
            Draw(Vector2.Zero, Vector2.One * TakenScale, 0f);
            return;
        }
        Vector2 stage = _place + new Vector2(TableView.PanAt(_place.Y), 0f);
        Vector2 size = SmallCard.Size * TableView.Lying(_scale, stage.Y);
        _holder.Size = Touch;
        _holder.PivotOffset = Touch / 2f;
        Vector2 middle = _holder.GetViewportRect().Size / 2f;
        _holder.Position = _holder.GetParent<CanvasItem>().GetGlobalTransform().AffineInverse() * (stage + middle) - Touch / 2f;
        bool isHeld = _isHeld && RoomTable.IsShown;
        // Votes of other players hang below the card.
        float below = VotesTop + ((isHeld ? SmallCard.Size.Y * HeldScale : size.Y) - Touch.Y) / 2f;
        Control votes = _holder.VoteContainer;
        votes.OffsetLeft = -(Touch.X + size.X) / 2f;
        votes.OffsetTop = below;
        votes.OffsetBottom = below + VotesHeight;

        if (isHeld)
        {
            Draw(Vector2.Zero, Vector2.One * HeldScale, 0f);
            return;
        }
        Vector2 way = TreasureVerb.Place + new Vector2(TableView.PanAt(TreasureVerb.Place.Y), 0f) - stage;
        Vector2 offset = way * (1f - _rise) - new Vector2(0f, RiseHeight * Mathf.Sin(_rise * Mathf.Pi));
        float scale = _scale * Mathf.Lerp(FirstScale, 1f, _rise);
        Draw(offset, TableView.Lying(scale, stage.Y), TableView.ShearAt(stage + offset));
    }

    private void Draw(Vector2 offset, Vector2 scale, float shear)
    {
        NRelic relic = _holder.Relic;
        relic.Scale = scale * RelicScale;
        relic.Position = _holder.Size / 2f + offset - relic.PivotOffset;
        TableView.Lay(_card, new Rect2(Vector2.Zero, SmallCard.Size), shear);
    }

    public void Hold(bool isHeld)
    {
        if (_isTaken)
        {
            return;
        }
        _isHeld = isHeld;
        SmallCard.SetBorder(_card, isHeld);
        if (isHeld)
        {
            _holder.MoveToFront();
        }
        Place();
    }

    /// <summary>Lets the card come out of the verb.</summary>
    public void Rise()
    {
        // This tween is younger than the ones of vanilla, so it has the last word in every frame.
        _holder.CreateTween().TweenMethod(Callable.From<float>(SetTime), 0f, RiseTime, RiseTime);
        SetTime(0f);
    }

    private void SetTime(float time)
    {
        float part = Mathf.Clamp((time - RiseStart) / (RiseEnd - RiseStart), 0f, 1f);
        _rise = 1f - (1f - part) * (1f - part);
        Place();
    }
}
