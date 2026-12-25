using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace CsUi;

/// <summary>
/// What the player pressed last, with any device. What the player gets for it comes out of it, and what it costs goes
/// into it.
/// </summary>
[HarmonyPatch]
internal static class LastClick
{
    // Older ones have nothing to do with what happens now.
    private const ulong Memory = 6000;

    private static Vector2 _place;
    private static ulong _time;

    /// <summary>Its middle on the screen. Nothing during fights, where cards and creatures give and take.</summary>
    public static Vector2? Place =>
        CombatManager.Instance.IsInProgress || _time == 0 || Time.GetTicksMsec() - _time > Memory ? null : _place;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NClickableControl), "OnReleaseHandler")]
    private static void BeforeRelease(NClickableControl __instance) => Note(
        __instance is NRestSiteButton button && RestVerbs.VerbOf(button) is { } verb
            ? verb.Middle
            : __instance.GetGlobalRect().GetCenter());

    // Wares listen to the mouse themselves.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMerchantSlot), "OnSelected")]
    private static void BeforeBuy(NMerchantSlot __instance) => Note(__instance.Hitbox.GetGlobalRect().GetCenter());

    private static void Note(Vector2 place) => (_place, _time) = (place, Time.GetTicksMsec());
}
