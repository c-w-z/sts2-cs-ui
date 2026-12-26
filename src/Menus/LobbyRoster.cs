using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace CsUi;

[HarmonyPatch]
internal static class LobbyRoster
{
    [HarmonyPrefix, HarmonyPatch(typeof(NMultiplayerLoadGameScreen), nameof(NMultiplayerLoadGameScreen._Ready))]
    private static void Load(NMultiplayerLoadGameScreen __instance)
    {
        BlitzSheet.CharacterInfo(__instance.GetNode<Control>("InfoPanel"));
        __instance.GetNode<Control>("NinePatchRect").Hide();
        Control roster = __instance.GetNode<Control>("RemotePlayerLoadContainer");
        ColorRect window = VerbWindow.Open(roster, 66);
        window.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, margin: -20);
        VerbWindow.EngraveChart(window, 310);
        Label heading = roster.GetNode<Label>("OthersLabel");
        VerbWindow.PrintTitle(heading);
        heading.Position -= new Vector2(0, 8);
        roster.GetNode<Control>("Container").OffsetTop = 56;
        Control ascension = __instance.GetNode<Control>("%AscensionPanel");
        ascension.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        ascension.Size = AscensionWindow.Size;
        ascension.Position = new Vector2(232, 766);
    }

    [HarmonyPrefix, HarmonyPatch(typeof(NInvitePlayersButton), nameof(NInvitePlayersButton._Ready))]
    private static void Invite(NInvitePlayersButton __instance)
    {
        TextureRect face = __instance.GetNode<TextureRect>("Background");
        __instance.GetParent<Control>().CustomMinimumSize = __instance.CustomMinimumSize;
        PaperButton.Print(face, new Rect2(Vector2.Zero, __instance.Size));
        RichTextLabel label = __instance.GetNode<RichTextLabel>("Label");
        SettingsWindow.PrintLight(label, Skin.Ink);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NRemoteLobbyPlayerContainer), nameof(NRemoteLobbyPlayerContainer._Ready))]
    private static void Solo(NRemoteLobbyPlayerContainer __instance)
    {
        VerbWindow.PrintTitle(__instance.GetNode<Label>("%SoloLabel"));
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NRemoteLobbyPlayer), nameof(NRemoteLobbyPlayer._Ready))]
    private static void Plate(NRemoteLobbyPlayer __instance)
    {
        __instance.CustomMinimumSize = new Vector2(240, 68);
        ColorRect paper = Paper.Make();
        __instance.AddChild(paper);
        __instance.MoveChild(paper, 0);
        paper.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, margin: 3);
        Control names = __instance.GetNode<Control>("NameplateContainer");
        names.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        names.OffsetLeft = 72;
        names.OffsetRight = -12;
        Label name = __instance.GetNode<Label>("%NameplateLabel");
        Label character = __instance.GetNode<Label>("%CharacterLabel");
        Paper.PrintTitle(name, Skin.Ink);
        Paper.PrintTitle(character, new Color("286669"));
        name.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        character.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        name.OffsetTop = 4;
        name.OffsetBottom = character.Text.Length == 0 ? -4 : -32;
        character.OffsetTop = 32;
        character.OffsetBottom = -4;
        foreach (Label line in (Label[])[name, character])
        {
            // Without the clipping a label grows to the width of its text.
            line.ClipText = true;
            line.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            line.VerticalAlignment = VerticalAlignment.Center;
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NRemoteLobbyPlayer), "RefreshVisuals")]
    private static void Portrait(TextureRect ____characterIcon, CharacterModel ____character) =>
        PlayerPlates.PrintPortrait(____characterIcon, ____character);
}
