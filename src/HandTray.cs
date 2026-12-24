using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace CsUi;

/// <summary>
/// Lays the hand in a stone tray at the near edge of the table: a straight row of cards that lean on it. The hovered
/// card stands up. Also runs the per-frame work of everything that moves cards on the table.
/// </summary>
[HarmonyPatch(typeof(NPlayerHand), nameof(NPlayerHand._Ready))]
internal static class HandTray
{
    // Matches card_tray.gdshader.
    private const float Margin = 40f;

    // Where the tray starts, up from the bottom of the screen.
    private const float Top = 246f;
    private const float Height = Top + Margin * 2f;
    private const float SidePadding = 134f;
    private const float MinHalfWidth = 330f;
    private const float WidthSpeed = 9f;

    // How far vanilla lowers the whole hand while it is disabled. The tray stays on the table.
    private const float DisabledDrop = 100f;

    private static readonly StringName SizeParameter = "size";
    private static readonly StringName ReachParameter = "reach";

    private static void Postfix(NPlayerHand __instance)
    {
        ShaderMaterial material = new() { Shader = Skin.CardTray };
        ColorRect tray = new() { Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };
        __instance.AddChild(tray);
        __instance.MoveChild(tray, 0);

        float halfWidth = MinHalfWidth;
        SceneTree tree = __instance.GetTree();
        void Update()
        {
            halfWidth = Mathf.Lerp(
                halfWidth,
                TargetHalfWidth(__instance.CardHolderContainer.GetChildCount()),
                Mathf.Min(1f, (float)tree.Root.GetProcessDeltaTime() * WidthSpeed));
            Vector2 view = __instance.GetViewportRect().Size;
            tray.Size = new Vector2((halfWidth + Margin) * 2.2f, Height);
            tray.Position = new Vector2(
                (view.X - tray.Size.X) / 2f,
                view.Y - Top - Margin - Mathf.Clamp(__instance.Position.Y, 0f, DisabledDrop));
            material.SetShaderParameter(SizeParameter, tray.Size);
            material.SetShaderParameter(ReachParameter, halfWidth);

            LeanHand(__instance, view.X / 2f);
            CardSlots.Update((float)tree.Root.GetProcessDeltaTime());
            CardTilt.EndFrame();
        }

        tree.ProcessFrame += Update;
        __instance.TreeExiting += () =>
        {
            tree.ProcessFrame -= Update;
            CardSlots.Clear();
        };
    }

    private static float TargetHalfWidth(int cards) => cards == 0
        ? MinHalfWidth
        : Mathf.Max(MinHalfWidth, HandPosHelper.GetPosition(cards, cards - 1).X + SidePadding * HandPosHelper.GetScale(cards).X / 0.8f);

    private static void LeanHand(NPlayerHand hand, float middle)
    {
        Control container = hand.CardHolderContainer;
        for (int i = 0; i < container.GetChildCount(); i++)
        {
            if (container.GetChild(i) is NHandCardHolder holder && holder != hand.FocusedHolder)
            {
                CardTilt.Lean(holder.CardNode, TableView.ShearAt(holder.GlobalPosition.X - middle));
            }
        }
    }
}

/// <summary>Straightens the vanilla fan into a row that fits the tray and keeps the card titles on the screen.</summary>
[HarmonyPatch(typeof(HandPosHelper))]
internal static class HandPatches
{
    private const float RowY = -52f;

    // Large hands move closer together, so that the tray stays between the energy block and the End Turn button.
    private const float MaxReach = 530f;

    [HarmonyPostfix]
    [HarmonyPatch(nameof(HandPosHelper.GetPosition))]
    private static void AfterGetPosition(int handSize, Vector2[][] ____cardPositionData, ref Vector2 __result)
    {
        float reach = ____cardPositionData[handSize - 1][handSize - 1].X;
        __result = new Vector2(__result.X * Mathf.Min(1f, MaxReach / Mathf.Max(reach, 1f)), RowY);
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(HandPosHelper.GetAngle))]
    private static void AfterGetAngle(ref float __result) => __result = 0f;
}
