using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace CsUi;

/// <summary>
/// Stands creatures on verb blocks. The health bar is set into the front of the block, and the block lights up instead
/// of the vanilla corner brackets when the creature is targeted.
/// </summary>
[HarmonyPatch]
internal static class CreatureBases
{
    private const float MinHalfWidth = 92f;
    private const float MaxHalfWidth = 330f;
    private const float Overhang = 12f;
    private const float Height = 34f;

    // Space between the health bar and the ends of the front.
    private const float BarInset = 12f;

    // What the vanilla health bar adds to the width it is given.
    private const float VanillaBarOverhang = 24f;

    // The resting height of the state display below the creature's feet.
    private const float DisplayY = 7f;

    private static readonly NodePath LitProperty = "material:shader_parameter/lit";
    private static readonly Color EnemyColor = new("d5cba8");

    private static readonly ConditionalWeakTable<NCreature, Base> Bases = new();

    /// <summary>The width that the vanilla state display is laid out for lies along the front of the block.</summary>
    private sealed record Base(StoneBlock Block, Control Front);

    /// <summary>Only for rooms with a table. Pets stand next to their owner without a base, except for Osty.</summary>
    public static void Add(NCombatRoom room, NCreature creature)
    {
        Creature entity = creature.Entity;
        if (Bases.TryGetValue(creature, out _) || TablePatch.TableOf(room) is not { } table
            || entity.Monster is { IsInteractable: false }
            || (entity.PetOwner != null && entity.Monster is not Osty))
        {
            return;
        }

        StoneBlock block = new("CsUiBase", Height, ColorOf(creature));
        block.Material.SetShaderParameter("occupied", 1f);
        block.Material.SetShaderParameter("lit", 0f);
        table.AddChild(block.Node);
        Control front = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        creature.AddChild(front);
        Bases.Add(creature, new Base(block, front));

        creature.GetNode<Control>("%SelectionReticle").Visible = false;
        creature.ItemRectChanged += () => Refresh(creature);
        creature.TreeExiting += () =>
        {
            if (GodotObject.IsInstanceValid(block.Node))
            {
                block.Node.QueueFree();
            }
        };
        Refresh(creature);
    }

    /// <summary>The color of a creature's verb: the pool color for players and their pets, bone for enemies.</summary>
    public static Color ColorOf(NCreature creature)
    {
        Creature entity = creature.Entity;
        return (entity.Player ?? entity.PetOwner) is { } player
            ? Skin.Flat(player.Character.CardPool.DeckEntryCardColor)
            : EnemyColor;
    }

    private static void Refresh(NCreature creature)
    {
        if (TryGet(creature, out _))
        {
            creature.GetNode<NCreatureStateDisplay>("%HealthBar").SetCreatureBounds(creature.Hitbox);
        }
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
    [HarmonyPatch(typeof(NCombatRoom), "AdjustCreatureScaleForAspectRatio")]
    private static void AfterAdjustCreatureScale(NCombatRoom __instance)
    {
        foreach (NCreature creature in __instance.CreatureNodes)
        {
            Refresh(creature);
        }
    }

    // Runs whenever the size of a creature changes.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(NCreatureStateDisplay), nameof(NCreatureStateDisplay.SetCreatureBounds))]
    private static void BeforeSetCreatureBounds(NCreatureStateDisplay __instance, ref Control bounds)
    {
        if (__instance.GetParent() is not NCreature creature || !TryGet(creature, out Base slab))
        {
            return;
        }
        Rect2 front = Fit(creature, slab.Block);
        slab.Front.Position = front.Position + new Vector2(BarInset + VanillaBarOverhang / 2f, 0f);
        slab.Front.Size = new Vector2(front.Size.X - BarInset * 2f - VanillaBarOverhang, front.Size.Y);
        bounds = slab.Front;

        SetRow(__instance, "%HealthBar", front.GetCenter().Y - HealthBarPatches.BarHeight / 2f);
        SetRow(__instance, "%PowerContainer", front.End.Y + 5f);
        SetRow(__instance, "%NameplateContainer", front.End.Y + 9f);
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
        if (shouldRemove && TryGet(__instance, out Base slab))
        {
            slab.Block.Node.CreateTween().TweenProperty(slab.Block.Node, "modulate:a", 0f, 0.6);
        }
    }

    private static bool TryGet(NCreature creature, out Base slab) =>
        Bases.TryGetValue(creature, out slab!) && GodotObject.IsInstanceValid(slab.Block.Node)
            && slab.Block.Node.IsInsideTree() && creature.IsInsideTree();

    private static void Light(NCreature creature, float lit)
    {
        if (TryGet(creature, out Base slab))
        {
            slab.Block.Node.CreateTween().TweenProperty(slab.Block.Node, LitProperty, lit, 0.15);
        }
    }

    private static void SetRow(NCreatureStateDisplay display, NodePath path, float y)
    {
        Control part = display.GetNode<Control>(path);
        part.Position = part.Position with { Y = y - DisplayY };
    }

    /// <summary>Puts the block under the creature's feet and returns its front in the creature's coordinates.</summary>
    private static Rect2 Fit(NCreature creature, StoneBlock block)
    {
        Control table = block.Node.GetParent<Control>();
        Vector2 middle = table.Size / 2f;
        Transform2D toTable = table.GetGlobalTransform().AffineInverse() * creature.GetGlobalTransform();
        Control body = creature.Hitbox;
        Vector2 feet = toTable * new Vector2(body.Position.X + body.Size.X / 2f, 0f) - middle;
        float halfWidth = Mathf.Clamp(body.Size.X / 2f + Overhang, MinHalfWidth, MaxHalfWidth) * toTable.Scale.X;
        Rect2 front = block.Place(feet, halfWidth, -middle);
        front.Position += middle;
        return toTable.AffineInverse() * front;
    }
}
