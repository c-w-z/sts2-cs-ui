using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Encounters;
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

    // The Kaiser Crab is part of its background. It leans over the far side of a shorter table. The whole fight is further
    // up than in vanilla, where a bar covers the top, so that there is free table in front of it.
    private const float CrabLift = 140f;
    private const float CrabFarEdge = -210f;

    private static readonly ConditionalWeakTable<NCombatRoom, Control> Tables = new();

    public static Control? TableOf(NCombatRoom room) =>
        Tables.TryGetValue(room, out Control? table) && GodotObject.IsInstanceValid(table) ? table : null;

    /// <summary>Whether there is free table behind the creatures.</summary>
    public static bool HasFarSide(NCombatRoom room) => TableOf(room) != null && CrabIn(room) == null;

    /// <summary>The Kaiser Crab, which lies across the far side of the table with a claw on each side of the player.</summary>
    public static Node2D? CrabIn(NCombatRoom room) => room.Background.GetNodeOrNull<Node2D>("%KaiserCrab");

    /// <summary>The table of the crab gets as long as the others while it slides to the cards on its right half.</summary>
    public static void Slide(NCombatRoom room)
    {
        if (CrabIn(room) != null && TableOf(room) is { Material: ShaderMaterial material })
        {
            material.SetShaderParameter(
                "far_edge", Mathf.Lerp(CrabFarEdge, TableView.FarEdge, TableView.Pan / TablePan.Station));
        }
    }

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
        Backdrop.Widen(material);
        ColorRect table = new()
        {
            Name = NodeName,
            Material = material,
            Size = TableSize,
        };
        if (CrabIn(__instance) is { } crab)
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

    [HarmonyPatch(typeof(KaiserCrabBoss), nameof(KaiserCrabBoss.GetCameraOffset))]
    private static class CrabCamera
    {
        private static void Postfix(ref Vector2 __result) => __result.Y -= CrabLift;
    }
}
