using System.Collections.Generic;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace CsUi;

/// <summary>
/// The titles at the start of a fight and of every turn, on the same dark band as the title of an act. Their fades stay
/// vanilla.
/// </summary>
[HarmonyPatch]
internal static class TurnTitles
{
    // The band is where vanilla has it at the start of a fight, so that it stays when the first turn begins.
    private const float BandTop = 0.366f;
    private const float BandBottom = 0.532f;

    private const int NameSize = 72;
    private const int SmallestNameSize = 40;
    private const int NumberSize = 32;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCombatStartBanner), nameof(NCombatStartBanner._Ready))]
    private static void BeforeStart(NCombatStartBanner __instance)
    {
        __instance.GetNode<CanvasItem>("ColorRect").Material = ActTitle.Band;
        PrintName(__instance.GetNode<MegaLabel>("Label"));
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NPlayerTurnBanner), nameof(NPlayerTurnBanner._Ready))]
    private static void BeforePlayerTurn(NPlayerTurnBanner __instance)
    {
        LayBand(__instance);
        PrintName(__instance.GetNode<MegaLabel>("Label"));
        Label number = __instance.GetNode<Label>("TurnNumber");
        Paper.PrintTitle(number, ActTitle.NumberColor);
        number.AddThemeFontSizeOverride("font_size", NumberSize);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NEnemyTurnBanner), nameof(NEnemyTurnBanner._Ready))]
    private static void BeforeEnemyTurn(NEnemyTurnBanner __instance)
    {
        LayBand(__instance);
        MegaLabel name = __instance.GetNode<MegaLabel>("Label");
        PrintName(name);
        name.Modulate = Colors.White;
    }

    /// <summary>Vanilla turns the title of the enemies red.</summary>
    [HarmonyPatch]
    private static class EnemyColor
    {
        private static MethodBase TargetMethod() =>
            AccessTools.AsyncMoveNext(AccessTools.Method(typeof(NEnemyTurnBanner), "Display"));

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
            instructions.MethodReplacer(
                AccessTools.PropertyGetter(typeof(Colors), nameof(Colors.Red)),
                AccessTools.Method(typeof(EnemyColor), nameof(Coral)));

        private static Color Coral() => HealthBarPatches.Coral;
    }

    private static void LayBand(Control banner)
    {
        // The shader expects the faint color that vanilla fades its bands to.
        ColorRect band = new()
        {
            Name = "CsUiBand",
            Color = new Color(1f, 1f, 1f, 0.25f),
            Material = ActTitle.Band,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorRight = 1f,
            AnchorTop = BandTop,
            AnchorBottom = BandBottom,
        };
        banner.AddChild(band);
        banner.MoveChild(band, 0);
    }

    private static void PrintName(MegaLabel name)
    {
        Paper.PrintTitle(name, ActTitle.NameColor);
        name.AddThemeFontSizeOverride("font_size", NameSize);
        name.MinFontSize = SmallestNameSize;
        name.MaxFontSize = NameSize;
    }
}
