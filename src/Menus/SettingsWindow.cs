using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;

namespace CsUi;

/// <summary>
/// The settings as a window of a verb: the tabs are the pills of the clock in its head, and in every row a line leads
/// from the name of the setting to its value.
/// </summary>
[HarmonyPatch]
internal static class SettingsWindow
{
    // What the vanilla layout of tabs, rows and scrollbar needs, measured from the middle of the screen.
    private const float HalfWidth = 712f;
    private const float Top = 58f;
    private const float Bottom = 1046f;
    private const float Head = 116f;
    private const float ScreenHeight = 1080f;

    private static readonly Shader Window = Skin.LoadShader("desk_window");
    private static readonly Color Leader = new("a88c5c", 0.55f);
    private static readonly Color Separator = new("5f9aa3", 0.12f);

    // Narrower than in vanilla, which has one tab less.
    private const float TabWidth = 216f;
    // From the sides of the window to the first and the last tab.
    private const float TabInset = 20f;
    private const int MinTabFontSize = 12;

    private const float LeaderGap = 22f;
    private const int RowMargin = 12;
    private static readonly StringName Printed = "csui_printed";
    private const float ScrollbarInset = 28f;
    private static readonly Color OtherInput = new(1f, 1f, 1f, 0.4f);
    private static readonly Vector2 PromptHalfSize = new(430f, 74f);

    /// <summary>A window behind a list. The head has room for a title or for buttons.</summary>
    public static ColorRect MakeWindow(float head, Color tile, int glyph)
    {
        ShaderMaterial material = new() { Shader = Window };
        material.SetShaderParameter("head", head);
        material.SetShaderParameter("tile_color", new Vector3(tile.R, tile.G, tile.B));
        material.SetShaderParameter("glyph", glyph);
        return new ColorRect { Name = "CsUiWindow", Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };
    }

    /// <summary>Plain light text on a window.</summary>
    public static void PrintLight(RichTextLabel text, Color color)
    {
        text.AddThemeColorOverride("default_color", color);
        text.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        text.AddThemeConstantOverride("outline_size", 0);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NSettingsScreen), nameof(NSettingsScreen._Ready))]
    private static void BeforeScreen(NSettingsScreen __instance)
    {
        ColorRect window = MakeWindow(Head, new Color("e2cb1c"), glyph: 0);
        __instance.AddChild(window);
        __instance.MoveChild(window, 0);
        window.AnchorLeft = 0.5f;
        window.AnchorRight = 0.5f;
        window.AnchorBottom = 1f;
        window.OffsetLeft = -HalfWidth;
        window.OffsetRight = HalfWidth;
        window.OffsetTop = Top;
        window.OffsetBottom = Bottom - ScreenHeight;

        // Other mods add tabs, and a controller shows a sign on each side of them.
        // The node is a container, but its class in vanilla is not.
        Control tabs = __instance.GetNode<Control>("%SettingsTabManager");
        tabs.Connect(Container.SignalName.SortChildren, Callable.From(() => FitTabs(tabs)));

        foreach (Node panel in __instance.GetNode("ScrollContainer/Mask/Clipper").GetChildren())
        {
            if (panel is not NInputSettingsPanel && panel.GetNodeOrNull<Control>("VBoxContainer") is { } rows)
            {
                PrintRows(rows);
            }
        }

        Control scrollbar = __instance.GetNode<Control>("ScrollContainer/Scrollbar");
        scrollbar.OffsetTop += ScrollbarInset;
        scrollbar.OffsetBottom -= ScrollbarInset;

        Control toast = __instance.GetNode<Control>("%Toast");
        toast.SelfModulate = Colors.Transparent;
        ColorRect sheet = Paper.Make();
        toast.AddChild(sheet);
        toast.MoveChild(sheet, 0);
        sheet.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        RichTextLabel message = toast.GetNode<RichTextLabel>("Label");
        Paper.PrintText(message);
    }

    // The rows end where the window ends, with a short fade.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NSettingsGradientMask), "OnResized")]
    private static void AfterMask(NSettingsGradientMask __instance, GradientTexture2D ____texture)
    {
        float edge = (ScreenHeight - Bottom + 6f) / __instance.Size.Y;
        // The points sort themselves, so the upper one has to move first.
        ____texture.Gradient.SetOffset(1, edge + 20f / __instance.Size.Y);
        ____texture.Gradient.SetOffset(0, edge);
    }

    private static void PrintRows(Control rows)
    {
        foreach (Node child in rows.GetChildren())
        {
            PrintRow(child);
        }
        // Other mods add rows later, and may fill them afterwards.
        rows.ChildEnteredTree += child => Callable.From(() =>
        {
            if (GodotObject.IsInstanceValid(child) && child.IsInsideTree() && !IsPrinted(child))
            {
                PrintRow(child);
            }
        }).CallDeferred();
    }

    // Mods also duplicate rows of vanilla, and the copy has the same mark, but not the line.
    private static bool IsPrinted(Node child) => child.GetMeta(Printed, 0ul).AsUInt64() == child.GetInstanceId();

    private static void PrintRow(Node child)
    {
        child.SetMeta(Printed, child.GetInstanceId());
        if (child is ColorRect divider)
        {
            divider.Color = Separator;
        }
        else if (child is Control row && row.IsClass("MarginContainer"))
        {
            if (FindName(row) is { } name)
            {
                PrintName(row, name);
            }
            else if (row.GetChildCount() == 1 && row.GetChild(0) is Control line && FindName(line) is { } nested)
            {
                PrintForeignRow(row, line, nested);
            }
        }
    }

    private static void PrintName(Control row, RichTextLabel name)
    {
        PrintLight(name, Skin.LightTitle);
        row.Draw += () => DrawLeader(row, name);
        name.Finished += row.QueueRedraw;
        name.ItemRectChanged += row.QueueRedraw;
    }

    /// <summary>
    /// A row of a mod that does not copy one of vanilla: the name and a button share a container, and the button is not one
    /// of the settings buttons.
    /// </summary>
    private static void PrintForeignRow(Control row, Control line, RichTextLabel name)
    {
        PrintName(line, name);
        // Like the rows of vanilla.
        row.AddThemeConstantOverride("margin_left", RowMargin);
        row.AddThemeConstantOverride("margin_right", RowMargin);
        foreach (NButton button in line.GetChildren().OfType<NButton>().Where(button => button is not NSettingsButton))
        {
            PrintButton(button);
            button.Focused += _ =>
            {
                ShowButton(button, PaperButton.State.Lit);
                // Vanilla shows the corners only to players with a controller.
                if (button.GetNodeOrNull<NSelectionReticle>("SelectionReticle") is { } corners)
                {
                    corners.Visible = NControllerManager.Instance is { IsUsingDirectionalNavigation: true };
                }
            };
            button.Unfocused += _ => ShowButton(button, PaperButton.State.Resting);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NSettingsSlider), "ConnectSignals")]
    private static void BeforeSlider(NSettingsSlider __instance) => PaperWidgets.PrintValue(__instance.GetNode<Label>("SliderValue"));

    private static RichTextLabel? FindName(Control row)
    {
        foreach (Node child in row.GetChildren())
        {
            if (child is RichTextLabel name)
            {
                return name;
            }
        }
        return null;
    }

    private static void DrawLeader(Control row, RichTextLabel name)
    {
        // Vanilla mirrors the rows for languages that read from right to left.
        if (row.IsLayoutRtl() || row.GetChildCount() < 2 || row.GetChild(row.GetChildCount() - 1) is not Control value)
        {
            return;
        }
        float from = name.Position.X + name.GetContentWidth() + LeaderGap;
        float to = value.Position.X - LeaderGap;
        if (value is NSettingsTickbox)
        {
            to = value.Position.X + value.Size.X / 2f - 32f - LeaderGap;
        }
        else if (value is NSettingsSlider && value.GetNodeOrNull<Control>("SliderValue") is { } number)
        {
            to = value.Position.X + number.Position.X - LeaderGap / 2f;
        }
        if (to - from < LeaderGap)
        {
            return;
        }
        float y = Mathf.Round(row.Size.Y / 2f);
        row.DrawLine(new Vector2(from, y), new Vector2(to, y), Leader, 1.5f);
        row.DrawSetTransform(new Vector2(to, y), Mathf.Pi / 4f);
        row.DrawRect(new Rect2(-3f, -3f, 6f, 6f), Leader with { A = 1f });
        row.DrawSetTransform(Vector2.Zero);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NInputSettingsPanel), nameof(NInputSettingsPanel._Ready))]
    private static void BeforeInput(NInputSettingsPanel __instance)
    {
        PrintRows(__instance.GetNode<Control>("VBoxContainer"));
        PrintLight(__instance.GetNode<RichTextLabel>("%SteamInputPrompt"), Skin.LightText);
        foreach (Node header in __instance.GetNode("VBoxContainer/Header").GetChildren())
        {
            Paper.PrintTitle((Label)header, Skin.LightTitle);
        }
        foreach (string divider in new[] { "PaddedDivider", "PaddedDivider2" })
        {
            __instance.GetNode<ColorRect>($"VBoxContainer/{divider}/ShowCountDivider").Color = Separator;
        }

        Control prompt = __instance.GetNode<Control>("%ListeningPrompt");
        prompt.CustomMinimumSize = Vector2.Zero;
        prompt.OffsetLeft = -PromptHalfSize.X;
        prompt.OffsetRight = PromptHalfSize.X;
        prompt.OffsetTop = -PromptHalfSize.Y;
        prompt.OffsetBottom = PromptHalfSize.Y;
        ColorRect sheet = prompt.GetNode<ColorRect>("ColorRect");
        sheet.Color = Colors.White;
        sheet.Material = Paper.Make().Material;
        RichTextLabel listening = prompt.GetNode<RichTextLabel>("%ListeningLabel");
        Paper.PrintText(listening);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NInputSettingsEntry), nameof(NInputSettingsEntry._Ready))]
    private static void BeforeEntry(NInputSettingsEntry __instance)
    {
        Paper.PrintPlain(__instance.GetNode<Label>("%InputLabel"), Skin.LightTitle);
        Paper.PrintPlain(__instance.GetNode<Label>("%MKbBindingInputLabel"), Aspects.NumberColor);
        Paper.PrintPlain(__instance.GetNode<Label>("%KbModeBindingInputLabel"), Aspects.NumberColor);
        Paper.PrintPlain(__instance.GetNode<Label>("%MissingControllerBindingLabel"), Aspects.NumberColor);
    }

    // Keys stand in brackets, like the ones on the pills of the clock. Vanilla paints the ones of the input that is not in
    // use dark red.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NInputSettingsEntry), "UpdateInput")]
    private static void AfterUpdateInput(
        NInputSettingsEntry __instance, MegaLabel ____mKbBindingLabel, MegaLabel ____keyboardOnlyModeBindingLabel, TextureRect ____controllerBindingIcon)
    {
        if (!__instance.IsVisibleInTree())
        {
            return;
        }
        PrintKey(____mKbBindingLabel);
        PrintKey(____keyboardOnlyModeBindingLabel);
        Fade(____controllerBindingIcon);
    }

    private static void PrintKey(MegaLabel key)
    {
        if (key.Text != "-")
        {
            key.Text = $"[{key.Text}]";
        }
        Fade(key);
    }

    private static void Fade(CanvasItem item)
    {
        if (item.Modulate.R > item.Modulate.G * 1.5f)
        {
            item.Modulate = OtherInput;
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NSettingsTab), nameof(NSettingsTab._Ready))]
    private static void BeforeTab(NSettingsTab __instance)
    {
        SetTabWidth(__instance, TabWidth);
        Rect2 pill = PillOfTab(TabWidth);
        TextureRect image = __instance.GetNode<TextureRect>("TabImage");
        PaperButton.Print(image, pill);
        TextureRect outline = __instance.GetNode<TextureRect>("Outline");
        PaperButton.PrintGlow(outline, pill, image);
        // Mods copy tabs. Godot copies the children by their order, which the glow has changed, so the copies of these two
        // have the looks of each other.
        (image.Visible, outline.Visible) = (true, false);
        image.Modulate = outline.Modulate = Colors.White;
        MegaLabel label = __instance.GetNode<MegaLabel>("Label");
        // Otherwise it never gets narrower than its text, and would not choose a smaller font.
        label.ClipText = true;
        label.MinFontSize = MinTabFontSize;
        PaperButton.PrintLabel(label, LabelOfTab(pill));
        // Vanilla halves the alpha of the tabs that are not selected, which is too pale for ink.
        label.SelfModulate = new Color(1f, 1f, 1f, 1.7f);
    }

    private static Rect2 PillOfTab(float width) => new(10f, 14f, width - 20f, 60f);

    private static Rect2 LabelOfTab(Rect2 pill) => pill.GrowIndividual(-16f, 0f, -16f, 0f);

    private static void SetTabWidth(NSettingsTab tab, float width)
    {
        tab.CustomMinimumSize = tab.CustomMinimumSize with { X = width };
        tab.PivotOffset = tab.CustomMinimumSize / 2f;
    }

    /// <summary>Makes the tabs narrower when there are too many for the window.</summary>
    private static void FitTabs(Control tabs)
    {
        int count = 0;
        float gap = tabs.GetThemeConstant("separation");
        float room = 2f * (HalfWidth - TabInset) + gap;
        foreach (Control part in tabs.GetChildren().OfType<Control>().Where(part => part.Visible))
        {
            room -= gap;
            if (part is NSettingsTab)
            {
                count++;
            }
            else
            {
                room -= part.GetCombinedMinimumSize().X;
            }
        }
        float width = Mathf.Min(TabWidth, Mathf.Floor(room / Mathf.Max(count, 1)));
        foreach (NSettingsTab tab in tabs.GetChildren().OfType<NSettingsTab>())
        {
            if (tab.CustomMinimumSize.X == width || !tab.IsNodeReady())
            {
                continue;
            }
            SetTabWidth(tab, width);
            Rect2 pill = PillOfTab(width);
            PaperButton.Resize(tab.GetNode<TextureRect>("TabImage"), pill);
            PaperButton.Resize(tab.GetNode<TextureRect>("Outline"), pill);
            Label label = tab.GetNode<Label>("Label");
            Rect2 place = LabelOfTab(pill);
            (label.Position, label.Size) = (place.Position, place.Size);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NSettingsTab), nameof(NSettingsTab.Select))]
    private static void AfterSelect(TextureRect ____image) => PaperButton.Choose(____image, true);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NSettingsTab), nameof(NSettingsTab.Deselect))]
    private static void AfterDeselect(TextureRect? ____image)
    {
        // JmcModLib deselects the copy of a tab before it is ready, which does nothing in vanilla.
        if (____image != null)
        {
            PaperButton.Choose(____image, false);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NSettingsButton), "ConnectSignals")]
    private static void BeforeButton(NSettingsButton __instance) => PrintButton(__instance);

    private static void PrintButton(Control button)
    {
        if (button.GetNodeOrNull<TextureRect>("Image") is not { } image)
        {
            return;
        }
        Rect2 pill = new Rect2(Vector2.Zero, button.CustomMinimumSize).GrowIndividual(-16f, -6f, -16f, -6f);
        PaperButton.Print(image, pill);
        if ((button.GetNodeOrNull<Label>("Label") ?? button.GetNodeOrNull<Label>("ResetLabel")) is { } label)
        {
            PaperButton.PrintLabel(label, pill.GrowIndividual(-18f, 0f, -18f, 0f));
        }
    }

    // Vanilla only scales these buttons.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NSettingsButton), "OnFocus")]
    private static void AfterButtonFocus(NSettingsButton __instance) => ShowButton(__instance, PaperButton.State.Lit);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NSettingsButton), "OnUnfocus")]
    private static void AfterButtonUnfocus(NSettingsButton __instance) => ShowButton(__instance, PaperButton.State.Resting);

    private static void ShowButton(Control button, PaperButton.State state)
    {
        if (button.GetNodeOrNull<TextureRect>("Image")?.Material is ShaderMaterial pill)
        {
            PaperButton.Show(pill, state);
        }
    }
}
