using System;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>
/// Moves the camera back, so that the fight takes place in the middle of the table. Vanilla spreads the creatures out to
/// fit the scale it is given.
/// </summary>
[HarmonyPatch(typeof(NCombatRoom))]
internal static class CameraPatches
{
    private const float Zoom = 0.82f;

    // The row of the creatures' feet: in the coordinates of the vanilla scene and in stage pixels.
    private const float VanillaFeet = 200f;
    private const float Feet = 112f;

    private static readonly Action<NCombatRoom> AdjustCreatures = AccessTools.MethodDelegate<Action<NCombatRoom>>(
        AccessTools.Method(typeof(NCombatRoom), "AdjustCreatureScaleForAspectRatio"));

    [HarmonyPrefix]
    [HarmonyPatch("PositionEnemies")]
    private static void BeforePositionEnemies(ref float scaling) => scaling *= Zoom;

    [HarmonyPrefix]
    [HarmonyPatch(nameof(NCombatRoom.PositionPlayersAndPets))]
    private static void BeforePositionPlayers(ref float scaling, bool fullyCenterPlayers)
    {
        // The Kaiser Crab is the one encounter with the players in the middle, and it keeps the vanilla camera.
        if (!fullyCenterPlayers)
        {
            scaling *= Zoom;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NCombatRoom._Ready))]
    private static void AfterReady(NCombatRoom __instance, ICombatRoomVisuals ____visuals)
    {
        if (____visuals.Encounter.FullyCenterPlayers)
        {
            return;
        }
        Control scene = __instance.SceneContainer;
        scene.Scale *= Zoom;
        scene.Position = scene.Position with { Y = Feet - VanillaFeet * scene.Scale.Y };
        AdjustCreatures(__instance);
        // Screen shake returns to the position it saw when it was given its target.
        NGame.Instance!.SetScreenShakeTarget(scene);
    }
}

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
