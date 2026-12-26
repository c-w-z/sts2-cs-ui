using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Credits;

namespace CsUi;

[HarmonyPatch(typeof(NCreditsScreen), nameof(NCreditsScreen._Ready))]
internal static class CreditsLedger
{
    private static void Postfix(NCreditsScreen __instance)
    {
        __instance.GetNode<Control>("Bg").Hide();
        Backdrop.LayTable(__instance);
        Control ledger = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        __instance.AddChild(ledger);
        __instance.MoveChild(ledger, 1);
        ledger.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        ledger.OffsetLeft = 144;
        ledger.OffsetRight = -144;
        ledger.OffsetTop = -40;
        ledger.OffsetBottom = 40;
        ColorRect window = VerbWindow.Open(ledger, 0);
        VerbWindow.EngraveChart(window, 1040);
        Control roll = __instance.GetNode<Control>("%ScreenContents");
        foreach (Label header in roll.FindChildren("*", "Label"))
        {
            VerbWindow.PrintTitle(header);
            ColorRect strip = new()
            {
                Material = VerbWindow.MakeTitleStrip(),
                MouseFilter = Control.MouseFilterEnum.Ignore,
                ShowBehindParent = true,
            };
            header.AddChild(strip);
            strip.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
            strip.OffsetLeft = -510;
            strip.OffsetRight = 510;
            strip.OffsetTop = -31;
            strip.OffsetBottom = 31;
        }
        foreach (RichTextLabel entry in roll.FindChildren("*", "RichTextLabel"))
        {
            Color ink = entry.Name.ToString().EndsWith("Roles") ? Skin.LightText : new("f6f0de");
            entry.AddThemeColorOverride("default_color", ink);
            entry.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
            entry.AddThemeConstantOverride("outline_size", 0);
        }
    }
}
