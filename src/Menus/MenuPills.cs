using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>A pill that hangs on a control of vanilla, because vanilla moves and scales that control.</summary>
internal static class HangingPill
{
    private const string Pill = "CsUiPill";
    private const string Glow = "CsUiGlow";
    private static readonly StringName Owner = "csui_owner";

    /// <summary>Hangs a pill in the middle of a control, below what the control draws itself.</summary>
    public static void Hang(Control on, Vector2 size)
    {
        TextureRect pill = Add(on, Pill, size);
        PaperButton.Print(pill, new Rect2(Vector2.Zero, size));
        TextureRect glow = Add(on, Glow, size);
        PaperButton.PrintGlow(glow, new Rect2(Vector2.Zero, size), pill);
        glow.Visible = false;
        pill.Material.SetMeta(Owner, pill.GetInstanceId());
        glow.Material.SetMeta(Owner, glow.GetInstanceId());
    }

    /// <summary>
    /// Mods make new entries by duplicating one of vanilla, and Godot lets the copy use the same material. Without one of
    /// its own, both would light up together.
    /// </summary>
    private static ShaderMaterial OwnMaterial(CanvasItem image)
    {
        ulong id = image.GetInstanceId();
        if (image.Material.GetMeta(Owner).AsUInt64() != id)
        {
            image.Material = (Material)image.Material.Duplicate();
            image.Material.SetMeta(Owner, id);
        }
        return (ShaderMaterial)image.Material;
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
        PutInMiddle(image, size);
        return image;
    }

    private static void PutInMiddle(Control image, Vector2 size)
    {
        image.OffsetLeft = -size.X / 2f;
        image.OffsetTop = -size.Y / 2f;
        image.OffsetRight = size.X / 2f;
        image.OffsetBottom = size.Y / 2f;
    }

    public static bool IsOn(Control on) => on.HasNode(Pill);

    public static void Resize(Control on, Vector2 size)
    {
        foreach (string name in new[] { Pill, Glow })
        {
            TextureRect image = on.GetNode<TextureRect>(name);
            PutInMiddle(image, size);
            PaperButton.Place(OwnMaterial(image), new Rect2(Vector2.Zero, size));
        }
    }

    /// <summary>Whether the pointer or the controller is on the pill, which stays true while it is pressed.</summary>
    public static bool IsLit(Control on) => on.GetNodeOrNull<CanvasItem>(Glow) is { Visible: true };

    /// <summary>Shows a state, or does nothing while the control has no pill yet.</summary>
    public static void Show(Control on, PaperButton.State state)
    {
        if (on.GetNodeOrNull<CanvasItem>(Pill) is not { } pill)
        {
            return;
        }
        PaperButton.Show(OwnMaterial(pill), state);
        on.GetNode<CanvasItem>(Glow).Visible = state is PaperButton.State.Lit or PaperButton.State.Pressed;
    }
}

/// <summary>
/// The entries of the main menu as pills of paper, hanging behind their labels. Other mods add entries, so the rows get
/// lower when there are many. They always fit into the height that RitsuLib shows without scrolling.
/// </summary>
[HarmonyPatch]
internal static class MenuPills
{
    private const float RowHeight = 58f;
    private const int FontSize = 29;
    private const float TextWidth = 252f;
    private const float MinRowHeight = 34f;
    private const float RowGap = 11f;
    private const float TextPart = 0.9f;
    private const float MaxHeight = 474f;
    // Fewer entries are in the middle of this.
    private const float MinHeight = 464f;

    // From the middle of the screen.
    private const float Bottom = 526f;

    public static readonly Vector2 Size = new(292f, RowHeight - RowGap);

    private static float _scale = 1f;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NMainMenu), nameof(NMainMenu._Ready))]
    private static void Hang(NMainMenu __instance)
    {
        // Vanilla's marks point at the text, inside of the pill.
        __instance.GetNode<CanvasItem>("%ButtonReticleLeft").Visible = false;
        __instance.GetNode<CanvasItem>("%ButtonReticleRight").Visible = false;
        Control entries = __instance.GetNode<Control>("MainMenuTextButtons");
        _scale = 1f;
        foreach (NMainMenuTextButton button in entries.GetChildren().OfType<NMainMenuTextButton>())
        {
            HangOn(button, entries);
        }
        entries.ChildEnteredTree += child =>
        {
            if (child is NMainMenuTextButton)
            {
                ArrangeLater(entries);
            }
        };
        ArrangeLater(entries);
        Control dot = __instance.GetNode<Control>("%TimelineNotificationDot");
        dot.SetAnchorsPreset(Control.LayoutPreset.Center);
        dot.Position += new Vector2(Size.X / 2f - 34f, 0f);
    }

    private static void HangOn(NMainMenuTextButton button, Control entries)
    {
        PrintEntry(button.GetChild<Label>(0));
        HangingPill.Hang(button.GetChild<Label>(0), Size);
        button.VisibilityChanged += () => ArrangeLater(entries);
    }

    /// <summary>An entry that another mod uses as a button somewhere else.</summary>
    public static void Print(NMainMenuTextButton button, Vector2 size)
    {
        Label label = button.GetChild<Label>(0);
        PrintEntry(label);
        if (HangingPill.IsOn(label))
        {
            HangingPill.Resize(label, size);
        }
        else
        {
            HangingPill.Hang(label, size);
        }
    }

    // Vanilla shows and hides several entries at once.
    private static void ArrangeLater(Control entries) => Callable.From(() => Arrange(entries)).CallDeferred();

    private static void Arrange(Control entries)
    {
        if (!GodotObject.IsInstanceValid(entries) || !entries.IsInsideTree())
        {
            return;
        }
        List<NMainMenuTextButton> buttons = [.. entries.GetChildren().OfType<NMainMenuTextButton>()];
        int count = buttons.Count(button => button.Visible);
        float height = Mathf.Clamp(MaxHeight / Mathf.Max(count, 1), MinRowHeight, RowHeight);
        _scale = (height - RowGap * height / RowHeight) / Size.Y;
        foreach (NMainMenuTextButton button in buttons)
        {
            Label label = button.GetChild<Label>(0);
            if (!HangingPill.IsOn(label))
            {
                HangOn(button, entries);
            }
            button.CustomMinimumSize = new Vector2(Size.X, height);
            HangingPill.Resize(label, new Vector2(Size.X, Size.Y * _scale));
            PrintEntry(label);
            // Labels never get lower by themselves, and one of them has a height of its own.
            label.CustomMinimumSize = Vector2.Zero;
            (label.AnchorTop, label.AnchorBottom) = (0.5f, 0.5f);
            label.OffsetTop = -height * TextPart / 2f;
            label.OffsetBottom = height * TextPart / 2f;
            label.PivotOffset = label.Size / 2f;
        }
        // RitsuLib replaces the container with one that places itself.
        if (entries is VBoxContainer)
        {
            entries.OffsetBottom = Bottom;
            entries.OffsetTop = Bottom - Mathf.Max(count * height, MinHeight);
        }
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
        label.SetBold("font", GD.Load<Font>(WareCard.FontPath));
        // Abandoning a run destroys it.
        Paper.PrintTitle(label, label.GetParent().Name == "AbandonRunButton" ? Paper.Warning : Skin.Ink);
        float width = label.GetThemeFont("font").GetStringSize(label.Text, fontSize: FontSize).X;
        label.AddThemeFontSizeOverride("font_size", Mathf.FloorToInt(FontSize * Mathf.Min(_scale, TextWidth / width)));
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMainMenuTextButton), "OnFocus")]
    private static void AfterFocus(NMainMenuTextButton __instance) => Show(__instance, PaperButton.State.Lit);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMainMenuTextButton), "OnUnfocus")]
    private static void AfterUnfocus(NMainMenuTextButton __instance) => Show(__instance, PaperButton.State.Resting);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMainMenuTextButton), "AnimPressDown")]
    private static void AfterPress(NMainMenuTextButton __instance) => Show(__instance, PaperButton.State.Pressed);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMainMenuTextButton), "AnimRelease")]
    private static void AfterRelease(NMainMenuTextButton __instance) => Show(
        __instance,
        HangingPill.IsLit(__instance.GetChild<Control>(0)) ? PaperButton.State.Lit : PaperButton.State.Resting);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMainMenuTextButton), "OnEnable")]
    private static void AfterEnable(NMainMenuTextButton __instance) => Show(__instance, PaperButton.State.Resting);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMainMenuTextButton), "OnDisable")]
    private static void AfterDisable(NMainMenuTextButton __instance) => Show(__instance, PaperButton.State.Spent);

    private static void Show(NMainMenuTextButton button, PaperButton.State state)
    {
        Control label = button.GetChild<Control>(0);
        // Vanilla makes disabled entries almost invisible, but the pill already looks spent.
        label.Modulate = Colors.White;
        HangingPill.Show(label, button.IsEnabled ? state : PaperButton.State.Spent);
    }
}
