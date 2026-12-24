using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace CsUi;

/// <summary>Puts a table under the creatures, in place of the ground, and dims the background behind it.</summary>
[HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.SetUpBackground))]
internal static class TablePatch
{
    private const string NodeName = "CsUiTable";

    // Larger than the 1920x1080 stage so ultrawide windows and screen shake never show an edge.
    private static readonly Vector2 TableSize = new(3200f, 1600f);

    // The Kaiser Crab is part of its background. It leans over the far side of a shorter table.
    private const float CrabFarEdge = -70f;

    private static readonly ConditionalWeakTable<NCombatRoom, Control> Tables = new();

    public static Control? TableOf(NCombatRoom room) =>
        Tables.TryGetValue(room, out Control? table) && GodotObject.IsInstanceValid(table) ? table : null;

    /// <summary>Whether there is free table behind the creatures.</summary>
    public static bool HasFarSide(NCombatRoom room) => TableOf(room) != null && !room.Background.HasNode("%KaiserCrab");

    /// <summary>The table fills the screen at any camera scale. It only moves when the screen shakes.</summary>
    public static void Center(NCombatRoom room)
    {
        if (TableOf(room) is { } table)
        {
            table.Scale = Vector2.One / table.GetParent<CanvasItem>().GetGlobalTransform().Scale;
            table.GlobalPosition = (room.GetViewportRect().Size - TableSize) / 2f;
        }
    }

    private static void Postfix(NCombatRoom __instance)
    {
        if (TableOf(__instance) != null)
        {
            return;
        }
        ShaderMaterial material = new() { Shader = Skin.Table };
        material.SetShaderParameter("size", TableSize);
        material.SetShaderParameter("right_side", Backdrop.WideTable);
        ColorRect table = new()
        {
            Name = NodeName,
            Material = material,
            Size = TableSize,
        };
        if (__instance.Background.GetNodeOrNull("%KaiserCrab") is { } crab)
        {
            material.SetShaderParameter("far_edge", CrabFarEdge);
            crab.GetParent().AddChild(table);
            crab.GetParent().MoveChild(table, crab.GetIndex());
            // Rocks of the vanilla ground, which would lie on the table.
            __instance.Background.GetNode<Control>("Foreground").Visible = false;
        }
        else
        {
            __instance.GetNode("%BgContainer").AddChild(table);
        }
        Tables.AddOrUpdate(__instance, table);
        TablePan.Listen(table);
        TablePan.Listen(__instance.BackCombatVfxContainer);
        Center(__instance);
        foreach (NCreature creature in __instance.CreatureNodes)
        {
            CreatureBases.Add(__instance, creature);
        }
    }
}
