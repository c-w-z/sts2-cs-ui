using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;

namespace CsUi;

/// <summary>Character aspects and their counters sit on narrow nameplates below the inventory.</summary>
[HarmonyPatch]
internal static class PlayerPlates
{
    private const float PortraitTile = 52f;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMultiplayerPlayerState), nameof(NMultiplayerPlayerState._Ready))]
    private static void Print(NMultiplayerPlayerState __instance)
    {
        Panel plate = new()
        {
            Size = new Vector2(322f, 62f),
            Position = new Vector2(4f, 2f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        plate.AddThemeStyleboxOverride("panel", Skin.Plate);
        __instance.AddChild(plate);
        __instance.MoveChild(plate, 0);

        PrintPortrait(__instance.GetNode<TextureRect>("%CharacterIcon"), __instance.Player.Character);
#if !GAME_111
        __instance.GetNode<TextureRect>("%CharacterOutline").SelfModulate = Colors.Transparent;
#endif

        HBoxContainer line = __instance.GetNode<HBoxContainer>("TopInfoContainer");
        line.Size = new Vector2(248f, 32f);
        Label name = __instance.GetNode<Label>("%NameplateLabel");
        Paper.PrintTitle(name, Skin.LightTitle);
        name.ClipText = true;
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        foreach (string kind in new[] { "EnergyCount", "StarCount", "CardCount" })
        {
            Control counter = line.GetNode<Control>($"{kind}Container");
            Control picture = counter.GetChild<Control>(0);
            picture.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
            picture.Position = new Vector2(0f, 5f);
            picture.Size = Vector2.One * 22f;
            Label count = counter.GetNode<Label>(kind);
            count.OffsetLeft = 22f;
            void FitCount() => counter.CustomMinimumSize = new Vector2(Mathf.Max(44f, count.GetMinimumSize().X + 22f), 28f);
            count.MinimumSizeChanged += FitCount;
            FitCount();
            count.AddThemeFontSizeOverride("font_size", 15);
            count.AddThemeColorOverride("font_color", Aspects.NumberColor);
            count.AddThemeColorOverride("font_outline_color", Skin.Ink);
            count.AddThemeConstantOverride("outline_size", 5);
        }
        foreach (TextureRect corner in __instance.GetNode<Control>("%SelectionReticle").FindChildren("*", "TextureRect"))
        {
            corner.Material = SmallCard.IconPrint(PaperWidgets.Hover, PictureKind.Icon);
        }
    }

    /// <summary>The portrait of a player in a list, which nearly fills its tile.</summary>
    public static void PrintPortrait(TextureRect portrait, CharacterModel character) => Aspects.PutOnTile(
        portrait, PortraitTile, Skin.Flat(character.CardPool.DeckEntryCardColor), Ground.Plain, PictureKind.Character, 48f / PortraitTile);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NHealthBar), "SetHpBarContainerSizeWithOffsetsImmediately")]
    private static void FitBar(NHealthBar __instance, ref Vector2 size)
    {
        if (__instance.GetParent() is NMultiplayerPlayerState)
        {
            size.X = 248f;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NMultiplayerPlayerState), "RefreshCombatValues")]
    private static void PrintEnergy(Label ____energyCount)
    {
        ____energyCount.AddThemeColorOverride("font_outline_color", Skin.Ink);
    }
}
