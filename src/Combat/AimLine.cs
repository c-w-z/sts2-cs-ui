using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace CsUi;

/// <summary>
/// With a controller, beads of light lead from a card or a potion to its target, instead of the painted arrow. With the
/// mouse the player holds the card itself: <see cref="TableDrag"/>.
/// </summary>
[HarmonyPatch(typeof(NTargetingArrow))]
internal static class AimLine
{
    private const int BeadSize = 46;
    private const int RingSize = 84;

    // How far behind the target vanilla puts the middle of the arrowhead.
    private const float HeadBehind = 88f;
    private const float HeadScale = 0.95f;

    private static readonly Shader Look = Skin.LoadShader("aim");
    private static readonly Texture2D BlankBead = Skin.Blank(BeadSize, BeadSize);
    private static readonly Texture2D BlankRing = Skin.Blank(RingSize, RingSize);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NTargetingArrow._Ready))]
    private static void AfterReady(Sprite2D[] ____segments, Sprite2D ____arrowHead)
    {
        ShaderMaterial bead = new() { Shader = Look };
        foreach (Sprite2D segment in ____segments)
        {
            (segment.Texture, segment.Material) = (BlankBead, bead);
        }
        ShaderMaterial ring = new() { Shader = Look };
        ring.SetShaderParameter("is_ring", true);
        (____arrowHead.Texture, ____arrowHead.Material) = (BlankRing, ring);
        ____arrowHead.Offset = new Vector2(0f, -HeadBehind / HeadScale);
    }

    /// <summary>Vanilla draws it in front of the card that it comes from.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(NTargetingArrow.StartDrawingFrom), typeof(Control), typeof(bool))]
    private static void AfterStart(NTargetingArrow __instance) => Layers.Put(__instance, Layers.Effects);
}
