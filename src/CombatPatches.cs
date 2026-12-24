using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>Puts a table under the creatures, in place of the ground, and dims the background behind it.</summary>
[HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.SetUpBackground))]
internal static class TablePatch
{
    private const string NodeName = "CsUiTable";

    // Larger than the 1920x1080 stage so ultrawide windows and screen shake never show an edge.
    private static readonly Vector2 TableSize = new(3200f, 1600f);

    // Makes room for the discs and the powers between the creatures and the hand.
    private static readonly Vector2 Raise = new(0f, -52f);

    public static Control? TableOf(NCombatRoom room) =>
        room.GetNode("%BgContainer").GetNodeOrNull<Control>(NodeName);

    private static void Postfix(NCombatRoom __instance)
    {
        Control container = __instance.GetNode<Control>("%BgContainer");
        // The Kaiser Crab boss is part of its background, so a table would cover it.
        if (container.HasNode(NodeName) || __instance.Background.HasNode("%KaiserCrab"))
        {
            return;
        }
        ShaderMaterial material = new() { Shader = Skin.Table };
        material.SetShaderParameter("size", TableSize);
        container.AddChild(new ColorRect
        {
            Name = NodeName,
            Material = material,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = -TableSize / 2f,
            Size = TableSize,
        });
        __instance.SceneContainer.Position += Raise;
        // Screen shake returns to the position it saw when it was given its target.
        NGame.Instance!.SetScreenShakeTarget(__instance.SceneContainer);
        foreach (NCreature creature in __instance.CreatureNodes)
        {
            CreatureBases.Add(__instance, creature);
        }
    }
}

/// <summary>Replaces the layered energy orb with a verb block on the table, ringed by one bead per point of energy.</summary>
[HarmonyPatch(typeof(NEnergyCounter))]
internal static class EnergyPatches
{
    private const float Radius = 112f;
    private const int MaxOrbs = 16;
    private static readonly StringName Orbs = "orbs";
    private static readonly StringName LitOrbs = "lit_orbs";
    private static readonly ConditionalWeakTable<NEnergyCounter, StoneBlock> Blocks = new();
    private static MegaLabel? _number;

    /// <summary>Runs every frame of a fight.</summary>
    public static void Update()
    {
        if (GodotObject.IsInstanceValid(_number) && _number!.IsInsideTree())
        {
            TableView.ShearInPlace(_number);
        }
    }

    // Runs before the vanilla body, which ends with a RefreshLabel() that sets the ring.
    [HarmonyPrefix]
    [HarmonyPatch(nameof(NEnergyCounter._Ready))]
    private static void BeforeReady(NEnergyCounter __instance, Player ____player)
    {
        Control layers = __instance.GetNode<Control>("%Layers");
        layers.Visible = false;
        __instance.GetNode<Control>("%RotationLayers").Visible = false;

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
        // The counter slides in from outside the screen, so its container tells where it belongs.
        Vector2 corner = TableView.ToStage(__instance, __instance.GetParent<Control>().GlobalPosition);
        Vector2 middle = corner + __instance.Size / 2f;
        block.Place(middle, Radius, corner);
        _number = ____label;
        _number.PivotOffset = _number.Size / 2f;
        _number.Scale = TableView.Lying(1f, middle.Y);

        PlayerCombatState state = ____player.PlayerCombatState!;
        // Energy can exceed the maximum, so the ring grows with it.
        block.Material.SetShaderParameter(Orbs, Mathf.Clamp(Mathf.Max(state.Energy, state.MaxEnergy), 1, MaxOrbs));
        block.Material.SetShaderParameter(LitOrbs, Mathf.Min(state.Energy, MaxOrbs));
    }
}

/// <summary>Moves the star counter off the energy block, to the space above it.</summary>
[HarmonyPatch(typeof(NStarCounter), nameof(NStarCounter._Ready))]
internal static class StarCounterPatch
{
    private static readonly Vector2 Shift = new(0f, -156f);

    private static void Prefix(NStarCounter __instance) => __instance.Position += Shift;
}

/// <summary>Redraws the End Turn button. The vanilla tweens keep driving hover ("v"), glow and disabled states.</summary>
[HarmonyPatch(typeof(NEndTurnButton), nameof(NEndTurnButton._Ready))]
internal static class EndTurnPatch
{
    private static readonly Color GlowColor = new(0.72f, 0.96f, 0.98f, 0f);

    private static void Postfix(
        TextureRect ____image,
        ref ShaderMaterial ____hsv,
        ref Texture2D ____normalTexture,
        Label ____label,
        Control ____glow,
        Control ____glowVfx)
    {
        ____hsv = new ShaderMaterial { Shader = Skin.EndTurn };
        ____normalTexture = Skin.BlankSlab;
        ____image.Material = ____hsv;
        ____image.Texture = Skin.BlankSlab;

        ____label.Material = Skin.InkText;
        ____label.AddThemeConstantOverride("outline_size", 0);
        ____label.AddThemeConstantOverride("shadow_outline_size", 0);
        ____label.AddThemeColorOverride("font_shadow_color", Colors.Transparent);

        ShaderMaterial glow = new() { Shader = Skin.PillGlow };
        foreach (Control node in new[] { ____glow, ____glowVfx })
        {
            TextureRect rect = (TextureRect)node;
            rect.Texture = Skin.BlankSlab;
            rect.Material = glow;
            rect.Modulate = GlowColor;
        }
    }
}
