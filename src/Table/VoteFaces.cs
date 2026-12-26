using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace CsUi;

/// <summary>
/// The faces of the players at what they voted for. Vanilla stretches them to the shape of their texture, and other mods
/// bring textures of any shape.
/// </summary>
[HarmonyPatch(typeof(NMultiplayerVoteContainer), nameof(NMultiplayerVoteContainer.RefreshPlayerVotes))]
internal static class VoteFaces
{
    private static void Postfix(NMultiplayerVoteContainer __instance)
    {
        foreach (TextureRect face in __instance.GetChildren().OfType<TextureRect>())
        {
            // As wide as the row is high.
            face.ExpandMode = TextureRect.ExpandModeEnum.FitWidth;
            face.StretchMode = face.GetNode<TextureRect>("Outline").StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        }
    }
}
