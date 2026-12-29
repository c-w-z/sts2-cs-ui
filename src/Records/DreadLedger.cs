#if !GAME_111
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Screens.Dread;

namespace CsUi;

[HarmonyPatch]
internal static class DreadLedger
{
    [HarmonyPostfix, HarmonyPatch(typeof(NDreadNameText), nameof(NDreadNameText.SetNameText), typeof(LocString), typeof(Color))]
    private static void NameInk(NDreadNameText __instance)
    {
        RichTextLabel title = __instance.GetNode<RichTextLabel>("Name");
        title.SelfModulate = Colors.White;
        title.AddThemeColorOverride("default_color", Skin.LightTitle);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NDreadInfoDisclaimer), nameof(NDreadInfoDisclaimer._Ready))]
    private static void Rules(NDreadInfoDisclaimer __instance)
    {
        BlitzSheet.Notice(__instance);
        Frame(__instance.GetNode<Control>("%LeftList"), -1);
        Frame(__instance.GetNode<Control>("%RightList"), 1);
    }

    private static void Frame(Control list, int side)
    {
        list.Position += new Vector2(side * 94, 0);
        Control frame = new() { Name = "CsUi" + list.Name, MouseFilter = Control.MouseFilterEnum.Ignore };
        list.GetParent().AddChild(frame);
        list.GetParent().MoveChild(frame, list.GetIndex());
        void Fit()
        {
            frame.Position = list.Position - new Vector2(20, 20);
            frame.Size = list.Size + new Vector2(40, 40);
        }
        list.Resized += Fit;
        Fit();
        ColorRect window = VerbWindow.Open(frame, 0);
        if (side != 0) VerbWindow.EngraveChart(window, 440);
        foreach (Node child in list.GetChildren())
            if (child is RichTextLabel text)
                text.AddThemeColorOverride("default_color", Skin.LightText);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NDreadScreen), "RefreshDreadRecordsUi")]
    private static void Records(NDreadScreen __instance, RichTextLabel ____scoreLabels)
    {
        if (__instance.GetNodeOrNull<Control>("CsUiScoreContainer") is { } panel)
            panel.Visible = ____scoreLabels.Text.Length != 0;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(NDreadInfoButton), nameof(NDreadInfoButton._Ready))]
    private static void Info(NDreadInfoButton __instance)
    {
        TextureRect icon = __instance.GetNode<TextureRect>("%Icon");
        icon.GetNode<Control>("Shadow").Hide();
        PaperGlyph.Print(icon, PaperGlyph.Sign.Eye);
        icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NDreadScreen), nameof(NDreadScreen._Ready))]
    private static void Screen(NDreadScreen __instance)
    {
        CharacterRow.Fit(__instance.GetNode<HBoxContainer>("CharSelectButtons/ButtonContainer"), 1800);
        Frame(__instance.GetNode<Control>("ScoreContainer"), 0);
        Control waiting = __instance.GetNode<Control>("ReadyAndWaitingPanel");
        WaitingNotice.Print(waiting, __instance.GetNode<Control>("%WaitingForPlayers"));
        waiting.Position -= new Vector2(0, 230);
        Control tickbox = __instance.GetNode<Control>("RotatingTickbox");
        VerbWindow.Open(tickbox, 0).SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, margin: -6);
        tickbox.GetNode<RichTextLabel>("Container/RotatingExplanation").AddThemeColorOverride("default_color", Aspects.NumberColor);
    }
}
#endif
