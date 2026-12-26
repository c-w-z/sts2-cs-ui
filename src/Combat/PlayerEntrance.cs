using System;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace CsUi;

/// <summary>
/// At the start of a fight, the player's character slides on its base from where <see cref="PlayerToken"/> stood to its
/// place, together with its pets. They are only drawn somewhere else: vanilla places pets and effects next to where the
/// character already is.
/// </summary>
[HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.SetUpBackground))]
internal static class PlayerEntrance
{
    // Most of the vanilla fade is over by then.
    private const float Delay = 0.35f;
    private const float Duration = 0.6f;

    private static NCombatRoom? _room;
    private static Vector2 _offset;

    /// <summary>How far a creature is drawn from its place, in stage pixels.</summary>
    public static Vector2 OffsetOf(NCreature creature) =>
        _offset != Vector2.Zero && IsMoving(creature) ? _offset : Vector2.Zero;

    private static bool IsMoving(NCreature creature) =>
        LocalContext.IsMe(creature.Entity) || (creature.Entity.PetOwner is { } owner && LocalContext.IsMe(owner));

    [HarmonyPostfix]
    // After TablePatch.
    [HarmonyPriority(Priority.Last)]
    private static void AfterTable(NCombatRoom __instance)
    {
        // Some events are already a fight, where the player stands in place.
        if (__instance.Mode != CombatRoomMode.ActiveCombat || !TablePatch.HasFarSide(__instance)
            || (NRun.Instance?.EventRoom != null && !EventPage.IsBehind)
            || RunManager.Instance.DebugOnlyGetState() is not { Players.Count: 1 }
            || __instance.CreatureNodes.FirstOrDefault(node => LocalContext.IsMe(node.Entity)) is not { } player)
        {
            return;
        }
        Vector2 feet = player.GetGlobalTransform() * new Vector2(player.Hitbox.Position.X + player.Hitbox.Size.X / 2f, 0f);
        Vector2 start = PlayerToken.AtWidth(player.GetViewportRect().Size.X) + new Vector2(0f, CreatureBases.FeetForward) - TableView.ToStage(player, feet);
        _room = __instance;
        Move(start);
        Action draw = Draw;
        bool isOver = false;
        RenderingServer.FramePreDraw += draw;
        __instance.TreeExiting += Stop;

        Tween tween = __instance.CreateTween();
        tween.TweenInterval(Delay);
        tween.TweenMethod(Callable.From<Vector2>(Move), start, Vector2.Zero, Duration)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        tween.TweenCallback(Callable.From(Stop));

        void Stop()
        {
            if (isOver)
            {
                return;
            }
            isOver = true;
            if (_room == __instance)
            {
                Move(Vector2.Zero);
                Draw();
                _room = null;
            }
            RenderingServer.FramePreDraw -= draw;
        }
    }

    private static void Move(Vector2 offset)
    {
        _offset = offset;
        CreatureBases.MarkDirty();
    }

    private static void Draw()
    {
        foreach (NCreature creature in _room!.CreatureNodes)
        {
            if (creature.IsInsideTree() && IsMoving(creature))
            {
                Vector2 scale = creature.GetParent<CanvasItem>().GetGlobalTransform().Scale;
                RenderingServer.CanvasItemSetTransform(
                    creature.GetCanvasItem(), creature.GetTransform().Translated(_offset / scale));
            }
        }
    }
}
