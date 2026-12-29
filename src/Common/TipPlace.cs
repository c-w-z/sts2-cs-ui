using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.HoverTips;

namespace CsUi;

/// <summary>Places the hover tips of controls that this mod moves.</summary>
internal static class TipPlace
{
    private const float Gap = 14f;
    private const float ScreenMargin = 24f;

    private static readonly AccessTools.FieldRef<Dictionary<Control, NHoverTipSet>> ActiveTips =
        AccessTools.StaticFieldRefAccess<Dictionary<Control, NHoverTipSet>>(
            AccessTools.Field(typeof(NHoverTipSet), "_activeHoverTips"));

    public static NHoverTipSet? Of(Control owner) => ActiveTips().GetValueOrDefault(owner);

    /// <summary>
    /// Moves the tips of a control above it, or above a row of the screen, as far as the screen allows. Pictures of cards
    /// are next to the text.
    /// </summary>
    public static void Above(Control owner, float? row = null)
    {
        if (Of(owner) is not { } tips)
        {
            return;
        }
        Control text = tips.GetChild<Control>(0);
        Control cards = tips.GetChild<Control>(1);
        Rect2 place = owner.GetGlobalRect();
        float bottom = (row ?? place.Position.Y) - Gap;
        if (TipStack.Of(tips) is { } stack && !stack.FitInto(bottom - ScreenMargin))
        {
            stack.MoveBeside(place.Expand(new Vector2(place.Position.X, bottom)));
            return;
        }
        float width = text.Size.X + (cards.GetChildCount() > 0 ? cards.Size.X : 0f);
        float right = owner.GetViewportRect().Size.X - ScreenMargin - width;
        text.GlobalPosition = new Vector2(
            Mathf.Clamp(place.GetCenter().X - text.Size.X / 2f, ScreenMargin, right),
            Mathf.Max(bottom - text.Size.Y, ScreenMargin));
        cards.GlobalPosition = new Vector2(
            text.GlobalPosition.X + text.Size.X, Mathf.Max(bottom - cards.Size.Y, ScreenMargin));
    }
}
