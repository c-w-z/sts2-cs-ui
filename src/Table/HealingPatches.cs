using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.sts2.Core.Nodes.TopBar;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace CsUi;

/// <summary>On the table, small cards show the healing: <see cref="PlayerToken"/>. Vanilla fills the screen with smoke.</summary>
[HarmonyPatch]
internal static class HealingPatches
{
    // Seconds until the card is in the character, in the fast mode and otherwise.
    private const float ShortSleep = 1f;
    private const float Sleep = 1.5f;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(HealRestSiteOption), nameof(HealRestSiteOption.DoLocalPostSelectVfx))]
    private static bool BeforeSleep(CancellationToken ct, ref Task __result)
    {
        if (!FarSide.IsOnTable)
        {
            return true;
        }
        HealRestSiteOption.PlayRestSiteHealSfx();
        __result = Cmd.CustomScaledWait(ShortSleep, Sleep, ignoreCombatEnd: false, ct);
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerFullscreenHealVfx), nameof(PlayerFullscreenHealVfx.Play))]
    private static bool BeforeSmoke(decimal healAmount)
    {
        if (LookingUp.IsBehind)
        {
            // Ancients heal before the player can see it, at the start of a run even before there is a table.
            PlayerToken.Missed = (int)healAmount;
        }
        return !FarSide.IsOnTable;
    }
}

/// <summary>The flame of the ascension is at the lower edge of the screen, where vanilla has no room for its tip.</summary>
[HarmonyPatch(typeof(NTopBarPortraitTip), "OnFocus")]
internal static class FlameTip
{
    [HarmonyPostfix]
    private static void AfterFocus(NTopBarPortraitTip __instance)
    {
        if (FarSide.IsOnTable)
        {
            TipPlace.Above(__instance);
        }
    }
}
