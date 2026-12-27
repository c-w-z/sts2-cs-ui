using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.ProfileScreen;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>The profile that is played is a verb on the table of the main menu. The vanilla button lies over it.</summary>
[HarmonyPatch(typeof(NOpenProfileScreenButton))]
internal static class ProfileVerb
{
    private const float Radius = 112f;
    // On the cloth, where everything looks lower than it is.
    private const float TextGap = 6f;
    private const float TextWidth = 264f;
    private const float TitleHeight = 42f;
    private const float DescriptionHeight = 34f;
    private const int TitleSize = 32;
    private const int DescriptionSize = 24;
    private const int SmallestText = 12;

    // From the middle of the screen, left of the title. The disc is as far from the wood on the left as from the far one.
    private static readonly Vector2 Place = new(-688f, -320f);

    private static readonly ConditionalWeakTable<NOpenProfileScreenButton, LyingVerb> Verbs = new();

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NOpenProfileScreenButton._Ready))]
    private static void AfterReady(NOpenProfileScreenButton __instance, NProfileIcon ____profileIcon, MegaLabel ____title, MegaLabel ____description)
    {
        Control row = __instance.GetNode<Control>("HBoxContainer");
        Control hotkey = __instance.GetNode<Control>("%HotkeyIcon").GetParent<Control>();
        row.Visible = false;

        Texture2D icon = ____profileIcon.GetNode<TextureRect>("Icon").Texture;
        LyingVerb verb = new(__instance, "CsUiVerb", Skin.Flat(MainColor.Of(icon))) { Ground = Ground.Plain };
        verb.Print(icon, 1f, MenuPapers.ProfileInk);
        Verbs.Add(__instance, verb);

        Paper.PrintTitle(____title, Skin.LightTitle);
        Paper.PrintTitle(____description, Skin.LightText);
        ____description.ApplyLocaleFontSubstitution(FontType.Regular, "font");

        Rect2 disc = verb.Place(Place, Radius);
        // The text is printed on the cloth in front of the disc. Unlike a control, this keeps a shear.
        Vector2 front = new(TableView.Towards(Place.X, Place.Y, disc.End.Y), disc.End.Y);
        Node2D cloth = new() { Name = "CsUiText", Transform = TableView.LyingAt(front).Translated(-disc.Position) };
        __instance.AddChild(cloth);
        Print(____title, TextGap, TitleHeight, TitleSize);
        Print(____description, TextGap + TitleHeight, DescriptionHeight, DescriptionSize);

        // Vanilla shows either the description or the key of the controller.
        float flatness = TableView.FlatnessAt(front.Y);
        hotkey.Reparent(__instance, keepGlobalTransform: false);
        hotkey.Size = hotkey.CustomMinimumSize;
        hotkey.Position = front - disc.Position + new Vector2(-hotkey.Size.X / 2f, (TextGap + TitleHeight) * flatness);
        __instance.SetAnchorsPreset(Control.LayoutPreset.Center);
        __instance.OffsetLeft = disc.Position.X;
        __instance.OffsetTop = disc.Position.Y;
        __instance.OffsetRight = disc.End.X;
        __instance.OffsetBottom = disc.End.Y + (TextGap + TitleHeight + DescriptionHeight) * flatness;

        void Print(MegaLabel label, float top, float height, int largest)
        {
            label.Reparent(cloth, keepGlobalTransform: false);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            // Otherwise a long text would widen the label instead of getting smaller.
            label.ClipText = true;
            label.MaxFontSize = largest;
            label.MinFontSize = SmallestText;
            label.AutoSizeEnabled = true;
            label.Position = new Vector2(-TextWidth / 2f, top);
            label.Size = new Vector2(TextWidth, height);
            string text = label.Text;
            label.Text = "";
            label.SetTextAutoSize(text);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch("OnFocus")]
    private static void AfterFocus(NOpenProfileScreenButton __instance, Tween? ____tween) => Light(__instance, ____tween, 1f);

    [HarmonyPostfix]
    [HarmonyPatch("OnUnfocus")]
    private static void AfterUnfocus(NOpenProfileScreenButton __instance, Tween? ____tween) => Light(__instance, ____tween, 0f);

    private static void Light(NOpenProfileScreenButton button, Tween? growth, float light)
    {
        // What lies on the table does not grow.
        growth?.Kill();
        if (Verbs.TryGetValue(button, out LyingVerb? verb))
        {
            verb.Light = light;
        }
    }
}
