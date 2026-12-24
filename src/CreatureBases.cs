using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace CsUi;

/// <summary>Stands creatures on stone bases, like pieces on the table. The ring of a base lights up when it is targeted.</summary>
[HarmonyPatch]
internal static class CreatureBases
{
    private const float MinRadius = 80f;
    private const float MaxRadius = 340f;
    private const float Overhang = 18f;

    // Match creature_base.gdshader.
    private const float Margin = 30f;
    private const float Depth = 0.357f;
    private const float MaxThickness = 24f;

    private static readonly StringName SizeParameter = "size";
    private static readonly NodePath LitProperty = "material:shader_parameter/lit";
    private static readonly Color EnemyAccent = new("d8574f");

    private static readonly ConditionalWeakTable<NCreature, ColorRect> Bases = new();

    /// <summary>Only for rooms with a table. Pets stand next to their owner without a base, except for Osty.</summary>
    public static void Add(NCombatRoom room, NCreature creature)
    {
        Creature entity = creature.Entity;
        if (Bases.TryGetValue(creature, out _) || !TablePatch.HasTable(room)
            || entity.Monster is { IsInteractable: false }
            || (entity.PetOwner != null && entity.Monster is not Osty))
        {
            return;
        }

        ShaderMaterial material = new() { Shader = Skin.CreatureBase };
        material.SetShaderParameter("accent", entity.Player == null
            ? EnemyAccent
            : Skin.Flat(entity.Player.Character.CardPool.DeckEntryCardColor));
        material.SetShaderParameter("lit", 0f);
        ColorRect slab = new() { Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };

        // Bases lie below every creature, so that none covers the feet of its neighbor.
        Node2D anchor = new();
        anchor.AddChild(slab);
        room.BackCombatVfxContainer.AddChild(anchor);
        room.BackCombatVfxContainer.MoveChild(anchor, 0);
        RemoteTransform2D follow = new() { UpdateRotation = false };
        creature.AddChild(follow);
        follow.RemotePath = follow.GetPathTo(anchor);
        creature.TreeExiting += () =>
        {
            if (GodotObject.IsInstanceValid(anchor))
            {
                anchor.QueueFree();
            }
        };

        Bases.Add(creature, slab);
        Fit(creature, slab);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.AddCreature))]
    private static void AfterAddCreature(NCombatRoom __instance, Creature creature)
    {
        if (__instance.GetCreatureNode(creature) is { } node)
        {
            Add(__instance, node);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCreature), "UpdateBounds", typeof(Node))]
    private static void AfterUpdateBounds(NCreature __instance)
    {
        if (TryGet(__instance, out ColorRect slab))
        {
            Fit(__instance, slab);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.ShowSingleSelectReticle))]
    private static void AfterShowReticle(NCreature __instance) => Light(__instance, 1f);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.HideSingleSelectReticle))]
    private static void AfterHideReticle(NCreature __instance, bool ____isInMultiselect)
    {
        if (!____isInMultiselect)
        {
            Light(__instance, 0f);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.StartDeathAnim))]
    private static void AfterStartDeathAnim(NCreature __instance, bool shouldRemove)
    {
        if (shouldRemove && TryGet(__instance, out ColorRect slab))
        {
            slab.CreateTween().TweenProperty(slab, "modulate:a", 0f, 0.6);
        }
    }

    private static bool TryGet(NCreature creature, out ColorRect slab) =>
        Bases.TryGetValue(creature, out slab!) && GodotObject.IsInstanceValid(slab) && slab.IsInsideTree();

    private static void Light(NCreature creature, float lit)
    {
        if (TryGet(creature, out ColorRect slab))
        {
            slab.CreateTween().TweenProperty(slab, LitProperty, lit, 0.15);
        }
    }

    private static void Fit(NCreature creature, ColorRect slab)
    {
        Control body = creature.Hitbox;
        float radius = Mathf.Clamp(body.Size.X * 0.5f + Overhang, MinRadius, MaxRadius);
        slab.Size = new Vector2((radius + Margin) * 2f, (radius * Depth + Margin) * 2f + MaxThickness);
        slab.Position = new Vector2(body.Position.X + body.Size.X * 0.5f - slab.Size.X * 0.5f, -radius * Depth - Margin);
        ((ShaderMaterial)slab.Material).SetShaderParameter(SizeParameter, slab.Size);
    }
}
