using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace CsUi;

/// <summary>
/// The titles at the start of a fight and of every turn. Only the first one is on the dark band of the title of an act:
/// the enemies act while the title of a turn is still there, and a band would cover them. Their fades stay vanilla.
/// </summary>
[HarmonyPatch]
internal static class TurnTitles
{
    private const int NameSize = 72;
    private const int SmallestNameSize = 40;
    private const int NumberSize = 32;
    private const int NameOutline = 16;
    private const int NumberOutline = 10;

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
        MegaLabel name = __instance.GetNode<MegaLabel>("Label");
        PrintName(name);
        Outline(name, NameOutline);
        Label number = __instance.GetNode<Label>("TurnNumber");
        Paper.PrintTitle(number, Skin.LightTitle);
        number.AddThemeFontSizeOverride("font_size", NumberSize);
        Outline(number, NumberOutline);
        // After a short turn of the enemies, their title is still fading in the same place.
        foreach (NEnemyTurnBanner last in __instance.GetParent().GetChildren().OfType<NEnemyTurnBanner>())
        {
            last.Visible = false;
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NEnemyTurnBanner), nameof(NEnemyTurnBanner._Ready))]
    private static void BeforeEnemyTurn(NEnemyTurnBanner __instance)
    {
        MegaLabel name = __instance.GetNode<MegaLabel>("Label");
        PrintName(name);
        Outline(name, NameOutline);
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

    private static void Outline(Label label, int size)
    {
        label.AddThemeColorOverride("font_outline_color", Skin.Ink);
        label.AddThemeConstantOverride("outline_size", size);
    }

    private static void PrintName(MegaLabel name)
    {
        Paper.PrintTitle(name, ActTitle.NameColor);
        name.AddThemeFontSizeOverride("font_size", NameSize);
        name.MinFontSize = SmallestNameSize;
        name.MaxFontSize = NameSize;
    }
}
