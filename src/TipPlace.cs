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

    /// <summary>Moves the tips of a control above it, as far as the screen allows.</summary>
    public static void Above(Control owner)
    {
        if (!ActiveTips().TryGetValue(owner, out NHoverTipSet? tips))
        {
            return;
        }
        Control text = tips.GetChild<Control>(0);
        Rect2 place = owner.GetGlobalRect();
        float right = owner.GetViewportRect().Size.X - ScreenMargin - text.Size.X;
        text.GlobalPosition = new Vector2(
            Mathf.Clamp(place.GetCenter().X - text.Size.X / 2f, ScreenMargin, right),
            Mathf.Max(place.Position.Y - Gap - text.Size.Y, ScreenMargin));
    }
}
