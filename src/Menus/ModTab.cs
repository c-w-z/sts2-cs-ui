using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;

namespace CsUi;

/// <summary>The tab of this mod in the settings. Every row is a paginator, which controllers can use as well.</summary>
[HarmonyPatch]
internal static class ModTab
{
    private static readonly StringName ResetName = "CsUiReset";
    private static readonly Vector2 PagesSize = new(324f, 64f);

    private static readonly AccessTools.FieldRef<NPaginator, List<string>> Options =
        AccessTools.FieldRefAccess<NPaginator, List<string>>("_options");
    private static readonly AccessTools.FieldRef<NPaginator, MegaLabel> Value =
        AccessTools.FieldRefAccess<NPaginator, MegaLabel>("_label");
    private static readonly Action<NSettingsTabManager, NSettingsTab> SwitchTo =
        AccessTools.MethodDelegate<Action<NSettingsTabManager, NSettingsTab>>(
            AccessTools.Method(typeof(NSettingsTabManager), "SwitchTabTo"));

    private static readonly ConditionalWeakTable<NPaginator, Row> Rows = new();

    /// <summary>A setting, with its options in the order of their indices.</summary>
    private sealed record Row(string Title, string[] Options, Func<int> Get, Action<int> Set)
    {
        public Row(string title, string[] options, SavedChoice choice) : this(title, options, () => choice.Index, choice.Set)
        {
        }
    }

    // The panels before this node are ready, and the window has not yet printed their rows.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NSettingsTabManager), nameof(NSettingsTabManager._Ready))]
    private static void AfterTabs(NSettingsTabManager __instance, Dictionary<NSettingsTab, NSettingsPanel> ____tabs)
    {
        if (__instance.GetNodeOrNull("%ScrollContainer/Mask/Clipper") is not { } panels
            || panels.GetNodeOrNull("GraphicsSettings/VBoxContainer/ResetGraphics") is not Control like)
        {
            return;
        }
        (string name, Row[] rows) = Texts();

        NSettingsPanel panel = new()
        {
            Name = "CsUiSettings",
            Visible = false,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            OffsetLeft = -506f,
            OffsetRight = 506f,
            OffsetTop = 24f,
            GrowHorizontal = Control.GrowDirection.Both,
        };
        VBoxContainer content = new()
        {
            Name = "VBoxContainer",
            CustomMinimumSize = new Vector2(1012f, 0f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorRight = 1f,
        };
        content.AddThemeConstantOverride("separation", 8);
        panel.AddChild(content);
        foreach (Row row in rows)
        {
            NPaginator pages = MakePages();
            Rows.Add(pages, row);
            Options(pages).AddRange(row.Options);
            content.AddChild(MakeRow(like, row.Title, pages));
            content.AddChild(new ColorRect
            {
                CustomMinimumSize = new Vector2(0f, 2f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        }
        Control reset = (Control)like.GetNode("ResetGraphicsButton")
            .Duplicate((int)(Node.DuplicateFlags.Scripts | Node.DuplicateFlags.Groups));
        reset.Name = ResetName;
        content.AddChild(MakeRow(like, new LocString("settings_ui", "RESET_DEFAULT").GetFormattedText(), reset));
        panels.AddChild(panel);
        ShowAll(content);

        NSettingsTab tab = ResourceLoader.Load<PackedScene>("res://scenes/screens/settings_tab.tscn").Instantiate<NSettingsTab>();
        tab.Name = "CsUi";
        __instance.AddChild(tab);
        __instance.MoveChild(tab, __instance.GetNode("RightTabIcon").GetIndex());
        tab.SetLabel(name);
        tab.Connect(NClickableControl.SignalName.Released, Callable.From<NSettingsTab>(pressed => SwitchTo(__instance, pressed)));
        ____tabs.Add(tab, panel);
    }

    private static Control MakeRow(Control like, string title, Control value)
    {
        Control row = new MarginContainer { CustomMinimumSize = like.CustomMinimumSize };
        foreach (string side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
        {
            row.AddThemeConstantOverride(side, like.GetThemeConstant(side));
        }
        MegaRichTextLabel name = (MegaRichTextLabel)like.GetNode("Label").Duplicate();
        name.Text = title;
        row.AddChild(name);
        row.AddChild(value);
        return row;
    }

    // The scene has no script of its own, and every paginator of vanilla belongs to one setting.
    private static NPaginator MakePages()
    {
        Control scene = ResourceLoader.Load<PackedScene>("res://scenes/screens/paginator.tscn").Instantiate<Control>();
        NPaginator pages = new()
        {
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
        if (Rows.TryGetValue(__instance, out Row? row))
        {
            row.Set(____currentIndex);
            Show(__instance, row);
        }
    }

    /// <summary>The button is a vanilla one, because they cannot be made without a setting of vanilla.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NResetGraphicsButton), "ResetSettingsAfterConfirmation")]
    private static bool BeforeReset(NResetGraphicsButton __instance, ref Task __result)
    {
        if (__instance.Name != ResetName)
        {
            return true;
        }
        CardStyles.Set(default);
        foreach (SavedChoice choice in new[] { WindowStyle.Size, WindowStyle.Text, WindowStyle.Cover, WindowStyle.Lean })
        {
            choice.Reset();
        }
        ShowAll(__instance.GetParent().GetParent());
        __result = Task.CompletedTask;
        return false;
    }

    private static void ShowAll(Node content)
    {
        foreach (NPaginator pages in content.GetChildren().SelectMany(row => row.GetChildren()).OfType<NPaginator>())
        {
            if (Rows.TryGetValue(pages, out Row? row))
            {
                Show(pages, row);
            }
        }
    }

    private static void Show(NPaginator pages, Row row)
    {
        int index = row.Get();
        pages.SetIndex(index);
        Value(pages).SetTextAutoSize(row.Options[index]);
    }

    private static (string Tab, Row[] Rows) Texts()
    {
        string[] sizes = ["60%", "70%", "80%", "90%", "100%", "110%", "120%"];
        return LocManager.Instance.Language switch
        {
            "zhs" => ("密教 UI",
            [
                StyleRow("卡牌样式", "原画颜色", "单色插画", "原版卡面"),
                new Row("出牌窗口：大小", sizes, WindowStyle.Size),
                new Row("出牌窗口：文字说明", ["显示", "隐藏"], WindowStyle.Text),
                new Row("出牌窗口：遮住角色", ["不遮挡", "20%", "35%", "50%", "65%"], WindowStyle.Cover),
                new Row("出牌窗口：倾斜", ["正对玩家", "微倾", "较倾", "贴着桌面"], WindowStyle.Lean),
            ]),
            "zht" => ("密教 UI",
            [
                StyleRow("卡牌樣式", "原畫顏色", "單色插畫", "原版卡面"),
                new Row("出牌視窗：大小", sizes, WindowStyle.Size),
                new Row("出牌視窗：文字說明", ["顯示", "隱藏"], WindowStyle.Text),
                new Row("出牌視窗：遮住角色", ["不遮擋", "20%", "35%", "50%", "65%"], WindowStyle.Cover),
                new Row("出牌視窗：傾斜", ["正對玩家", "微傾", "較傾", "貼著桌面"], WindowStyle.Lean),
            ]),
            _ => ("Cultist UI",
            [
                StyleRow("Card Style", "Full Color", "Single Color", "Vanilla"),
                new Row("Card Window: Size", sizes, WindowStyle.Size),
                new Row("Card Window: Text", ["Shown", "Hidden"], WindowStyle.Text),
                new Row("Card Window: Covers Creature", ["Nothing", "20%", "35%", "50%", "65%"], WindowStyle.Cover),
                new Row("Card Window: Tilt", ["Upright", "Slight", "Strong", "On the Table"], WindowStyle.Lean),
            ]),
        };
    }

    // In the order of CardStyle.
    private static Row StyleRow(string title, params string[] options) =>
        new(title, options, () => (int)CardStyles.Current, index => CardStyles.Set((CardStyle)index));
}
