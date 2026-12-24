using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>Replaces the layered energy orb with a verb block on the table, ringed by one bead per point of energy.</summary>
[HarmonyPatch(typeof(NEnergyCounter))]
internal static class EnergyPatches
{
    private const float Radius = 88f;

    // The middle of the block, from the bottom left corner of the screen: above the draw pile.
    private static readonly Vector2 Corner = new(150f, 268f);
    private const int MaxOrbs = 16;
    private static readonly StringName Orbs = "orbs";
    private static readonly StringName LitOrbs = "lit_orbs";
    private static readonly ConditionalWeakTable<NEnergyCounter, StoneBlock> Blocks = new();
    private static NEnergyCounter? _counter;
    private static MegaLabel? _number;

    /// <summary>Runs every frame of a fight.</summary>
    public static void Update()
    {
        if (GodotObject.IsInstanceValid(_number) && _number!.IsInsideTree())
        {
            TableView.ShearInPlace(_number);
        }
    }

    /// <summary>Fits the block to its place, which moves with the table.</summary>
    public static void Lay()
    {
        if (!GodotObject.IsInstanceValid(_counter) || !_counter!.IsInsideTree()
            || !Blocks.TryGetValue(_counter, out StoneBlock? block))
        {
            return;
        }
        // The counter slides in from outside the screen, so its container tells where it belongs.
        Vector2 corner = TableView.ToStage(_counter, _counter.GetParent<Control>().GlobalPosition);
        Vector2 middle = corner + _counter.Size / 2f;
        block.Place(middle, Radius, corner);
        _number!.PivotOffset = _number.Size / 2f;
        _number.Scale = TableView.Lying(1f, middle.Y);
    }

    // Runs before the vanilla body, which ends with a RefreshLabel() that sets the ring.
    [HarmonyPrefix]
    [HarmonyPatch(nameof(NEnergyCounter._Ready))]
    private static void BeforeReady(NEnergyCounter __instance, Player ____player)
    {
        Control layers = __instance.GetNode<Control>("%Layers");
        layers.Visible = false;
        __instance.GetNode<Control>("%RotationLayers").Visible = false;

        Vector2 view = __instance.GetViewportRect().Size;
        Control container = __instance.GetParent<Control>();
        container.Position = new Vector2(Corner.X, view.Y - Corner.Y) - __instance.Size / 2f;

        StoneBlock block = new("CsUiEnergy", Skin.Flat(____player.Character.CardPool.DeckEntryCardColor));
        __instance.AddChild(block.Node);
        __instance.MoveChild(block.Node, layers.GetIndex());
        Blocks.Add(__instance, block);
    }

    [HarmonyPostfix]
    [HarmonyPatch("RefreshLabel")]
    private static void AfterRefreshLabel(NEnergyCounter __instance, Player ____player, MegaLabel ____label)
    {
        if (!Blocks.TryGetValue(__instance, out StoneBlock? block))
        {
            return;
        }
        (_counter, _number) = (__instance, ____label);
        Lay();

        PlayerCombatState state = ____player.PlayerCombatState!;
        // Energy can exceed the maximum, so the ring grows with it.
        block.Material.SetShaderParameter(Orbs, Mathf.Clamp(Mathf.Max(state.Energy, state.MaxEnergy), 1, MaxOrbs));
        block.Material.SetShaderParameter(LitOrbs, Mathf.Min(state.Energy, MaxOrbs));
    }
}

/// <summary>Moves what some characters have next to their energy off the energy block, to the space above it.</summary>
[HarmonyPatch]
internal static class CounterPatches
{
    private static readonly Vector2 Shift = new(-14f, -216f);

    private static readonly Vector2 FoolShift = new(-14f, -190f);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NStarCounter), nameof(NStarCounter._Ready))]
    private static void BeforeStars(NStarCounter __instance) => __instance.Position += Shift;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NFoolCombatUi), nameof(NFoolCombatUi._Ready))]
    private static void BeforeFool(NFoolCombatUi __instance) => __instance.Position += FoolShift;
}
