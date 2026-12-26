using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;

namespace CsUi;

/// <summary>The row in the general settings that chooses the style of cards.</summary>
[HarmonyPatch]
internal static class CardStyleRow
{
    private static readonly StringName RowName = "CsUiCardStyle";
    private static readonly StringName PagesName = "CsUiCardStylePages";
    private static readonly Vector2 PagesSize = new(324f, 64f);

    private static readonly AccessTools.FieldRef<NPaginator, List<string>> Options =
        AccessTools.FieldRefAccess<NPaginator, List<string>>("_options");
    private static readonly AccessTools.FieldRef<NPaginator, MegaLabel> Value =
        AccessTools.FieldRefAccess<NPaginator, MegaLabel>("_label");

    // Before the panel measures its rows and connects them for controllers.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NSettingsPanel), nameof(NSettingsPanel._Ready))]
    private static void BeforePanel(NSettingsPanel __instance)
    {
        if (__instance.GetNodeOrNull<Control>("VBoxContainer/LanguageLine") is not { } language)
        {
            return;
        }
        (string title, string[] options) = Texts();

        Control row = new MarginContainer { Name = RowName, CustomMinimumSize = language.CustomMinimumSize };
        foreach (string side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
        {
            row.AddThemeConstantOverride(side, language.GetThemeConstant(side));
        }
        MegaRichTextLabel name = (MegaRichTextLabel)language.GetNode("Label").Duplicate();
        name.Text = title;
        row.AddChild(name);
        NPaginator pages = MakePages();
        Options(pages).AddRange(options);
        row.AddChild(pages);

        Node divider = language.GetNode("../ScreenshakeDivider").Duplicate();
        language.AddSibling(divider);
        divider.AddSibling(row);
        Show(pages);
    }

    // The scene has no script of its own, and every paginator of vanilla belongs to one setting.
    private static NPaginator MakePages()
    {
        Control scene = ResourceLoader.Load<PackedScene>("res://scenes/screens/paginator.tscn").Instantiate<Control>();
        NPaginator pages = new()
        {
            Name = PagesName,
            CustomMinimumSize = PagesSize,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd,
            FocusMode = Control.FocusModeEnum.All,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        foreach (Node part in scene.GetChildren())
        {
            scene.RemoveChild(part);
            part.Owner = null;
            pages.AddChild(part);
        }
        // The paginator looks these up by their unique names.
        foreach (string label in new[] { "Label", "VfxLabel" })
        {
            Node node = pages.GetNode("LabelContainer/Mask/" + label);
            node.Owner = pages;
            node.UniqueNameInOwner = true;
        }
        scene.Free();
        return pages;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NPaginator), "IndexChangeHelper")]
    private static void AfterPage(NPaginator __instance, int ____currentIndex)
    {
        if (__instance.Name == PagesName)
        {
            CardStyles.Set((CardStyle)____currentIndex);
            Show(__instance);
        }
    }

    // The button that resets the settings calls this on the settings it knows. When the page is made, vanilla calls it
    // before the row is there.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NScreenshakePaginator), nameof(NScreenshakePaginator.SetFromSettings))]
    private static void AfterReset(NScreenshakePaginator __instance)
    {
        if (__instance.GetNodeOrNull<NPaginator>($"../../{RowName}/{PagesName}") is { } pages)
        {
            CardStyles.Set(default);
            Show(pages);
        }
    }

    private static void Show(NPaginator pages)
    {
        int index = (int)CardStyles.Current;
        pages.SetIndex(index);
        Value(pages).SetTextAutoSize(Options(pages)[index]);
    }

    // In the order of CardStyle.
    private static (string Title, string[] Options) Texts() => LocManager.Instance.Language switch
    {
        "zhs" => ("卡牌样式", ["原画颜色", "单色套印", "原版卡面"]),
        "zht" => ("卡牌樣式", ["原畫顏色", "單色套印", "原版卡面"]),
        _ => ("Card Style", ["Full Color", "Print", "Vanilla"]),
    };
}
