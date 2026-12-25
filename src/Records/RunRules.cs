using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens.RunHistoryScreen;
using MegaCrit.Sts2.Core.Runs;

namespace CsUi;

/// <summary>
/// The modifiers of a run as tiles, for pages that tell about it. Vanilla saves them with the run, but never shows them
/// after its end.
/// </summary>
[HarmonyPatch(typeof(NRunHistory), "LoadGameModeDetails")]
internal static class RunRules
{
    private const string RowName = "CsUiRules";
    private const int Gap = 8;
    private const float TipGap = 10f;

    /// <summary>A row for a container. It breaks into more rows when it is too narrow.</summary>
    public static HFlowContainer MakeRow(IEnumerable<ModifierModel> modifiers)
    {
        HFlowContainer row = new() { Name = RowName, MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("h_separation", Gap);
        row.AddThemeConstantOverride("v_separation", Gap);
        foreach (ModifierModel modifier in modifiers)
        {
            Control tile = ModifierRows.MakeTile(modifier);
            tile.MouseFilter = Control.MouseFilterEnum.Pass;
            tile.FocusMode = Control.FocusModeEnum.All;
            HoverTip tip = new(modifier.Title, modifier.Description);
            void Show() => NHoverTipSet.CreateAndShow(tile, tip)?.SetGlobalPosition(
                tile.GlobalPosition + new Vector2(0f, tile.Size.Y + TipGap));
            tile.MouseEntered += Show;
            tile.FocusEntered += Show;
            tile.MouseExited += () => NHoverTipSet.Remove(tile);
            tile.FocusExited += () => NHoverTipSet.Remove(tile);
            row.AddChild(tile);
        }
        return row;
    }

    /// <summary>In the run history they are between the last words and the way of the run.</summary>
    private static void Postfix(NRunHistory __instance, RunHistory history)
    {
        Control page = __instance.GetNode<Control>("ScreenContents/Content/Container");
        if (page.GetNodeOrNull(RowName) is { } old)
        {
            page.RemoveChild(old);
            old.QueueFree();
        }
        if (history.Modifiers.Count == 0)
        {
            return;
        }
        HFlowContainer row = MakeRow(history.Modifiers.Select(ModifierModel.FromSerializable));
        row.Alignment = FlowContainer.AlignmentMode.Center;
        page.AddChild(row);
        page.MoveChild(row, page.GetNode("CenterContainer").GetIndex());
    }
}
