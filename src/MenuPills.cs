using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>A pill that hangs on a control of vanilla, because vanilla moves and scales that control.</summary>
internal static class HangingPill
{
    public enum State
    {
        Resting,
        Lit,
        Pressed,
        Spent,
    }

    private const string Pill = "CsUiPill";
    private const string Glow = "CsUiGlow";
    private static readonly StringName Value = "v";
    private static readonly StringName Saturation = "s";

    /// <summary>Hangs a pill in the middle of a control, below what the control draws itself.</summary>
    public static void Hang(Control on, Vector2 size)
    {
        PaperButton.Print(Add(on, Pill, size), new Rect2(Vector2.Zero, size));
        TextureRect glow = Add(on, Glow, size);
        PaperButton.PrintGlow(glow, new Rect2(Vector2.Zero, size));
        glow.Visible = false;
    }

    private static TextureRect Add(Control on, string name, Vector2 size)
    {
        TextureRect image = new()
        {
            Name = name,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ShowBehindParent = true,
        };
        on.AddChild(image);
        image.SetAnchorsPreset(Control.LayoutPreset.Center);
        image.OffsetLeft = -size.X / 2f;
        image.OffsetTop = -size.Y / 2f;
        image.OffsetRight = size.X / 2f;
        image.OffsetBottom = size.Y / 2f;
        return image;
    }

    /// <summary>Whether the pointer or the controller is on the pill, which stays true while it is pressed.</summary>
    public static bool IsLit(Control on) => on.GetNodeOrNull<CanvasItem>(Glow) is { Visible: true };

    /// <summary>Shows a state, or does nothing while the control has no pill yet.</summary>
    public static void Show(Control on, State state)
    {
        if (on.GetNodeOrNull<CanvasItem>(Pill) is not { } pill)
        {
            return;
        }
        ShaderMaterial material = (ShaderMaterial)pill.Material;
        material.SetShaderParameter(Value, state switch
        {
            State.Lit => 1.4f,
            State.Pressed => 0.7f,
            State.Spent => 0.5f,
            _ => 1f,
        });
        material.SetShaderParameter(Saturation, state == State.Spent ? 0f : 1f);
        on.GetNode<CanvasItem>(Glow).Visible = state is State.Lit or State.Pressed;
    }
}

/// <summary>The entries of the main menu as pills of paper, hanging behind their labels.</summary>
[HarmonyPatch]
internal static class MenuPills
{
    private const float RowHeight = 58f;
    private const int FontSize = 29;
    private const float TextWidth = 252f;
    public static readonly Vector2 Size = new(292f, 47f);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMainMenu), nameof(NMainMenu._Ready))]
    private static void Hang(NMainMenu __instance)
    {
        // Vanilla's marks point at the text, inside of the pill.
        __instance.GetNode<CanvasItem>("%ButtonReticleLeft").Visible = false;
        __instance.GetNode<CanvasItem>("%ButtonReticleRight").Visible = false;
        foreach (Node child in __instance.GetNode("MainMenuTextButtons").GetChildren())
        {
            if (child is NMainMenuTextButton button)
            {
                button.CustomMinimumSize = new Vector2(Size.X, RowHeight);
                Label label = button.GetChild<Label>(0);
                PrintEntry(label);
                HangingPill.Hang(label, Size);
            }
        }
        Control dot = __instance.GetNode<Control>("%TimelineNotificationDot");
        dot.SetAnchorsPreset(Control.LayoutPreset.Center);
        dot.Position += new Vector2(Size.X / 2f - 34f, 0f);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMainMenuTextButton), "RefreshLabel")]
    private static void AfterText(MegaLabel? ___label)
    {
        if (___label != null)
        {
            PrintEntry(___label);
        }
    }

    private static void PrintEntry(Label label)
    {
        label.AddThemeFontOverride("font", GD.Load<Font>(WareCard.FontPath));
        // Abandoning a run destroys it.
        Paper.PrintTitle(label, label.GetParent().Name == "AbandonRunButton" ? Paper.Warning : Skin.Ink);
        float width = label.GetThemeFont("font").GetStringSize(label.Text, fontSize: FontSize).X;
        label.AddThemeFontSizeOverride("font_size", Mathf.FloorToInt(FontSize * Mathf.Min(1f, TextWidth / width)));
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMainMenuTextButton), "OnFocus")]
    private static void AfterFocus(NMainMenuTextButton __instance) => Show(__instance, HangingPill.State.Lit);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMainMenuTextButton), "OnUnfocus")]
    private static void AfterUnfocus(NMainMenuTextButton __instance) => Show(__instance, HangingPill.State.Resting);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMainMenuTextButton), "AnimPressDown")]
    private static void AfterPress(NMainMenuTextButton __instance) => Show(__instance, HangingPill.State.Pressed);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMainMenuTextButton), "AnimRelease")]
    private static void AfterRelease(NMainMenuTextButton __instance) => Show(
        __instance,
        HangingPill.IsLit(__instance.GetChild<Control>(0)) ? HangingPill.State.Lit : HangingPill.State.Resting);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMainMenuTextButton), "OnEnable")]
    private static void AfterEnable(NMainMenuTextButton __instance) => Show(__instance, HangingPill.State.Resting);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMainMenuTextButton), "OnDisable")]
    private static void AfterDisable(NMainMenuTextButton __instance) => Show(__instance, HangingPill.State.Spent);

    private static void Show(NMainMenuTextButton button, HangingPill.State state)
    {
        Control label = button.GetChild<Control>(0);
        // Vanilla makes disabled entries almost invisible, but the pill already looks spent.
        label.Modulate = Colors.White;
        HangingPill.Show(label, button.IsEnabled ? state : HangingPill.State.Spent);
    }
}
