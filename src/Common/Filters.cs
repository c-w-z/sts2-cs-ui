using System;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;

namespace CsUi;

/// <summary>
/// What a picture of the game shows. The settings have a switch for each kind, in this order. The pictures of cards have
/// a setting of their own: <see cref="CardStyles"/>.
/// </summary>
internal enum PictureKind
{
    /// <summary>Always printed: drawings of this mod, and pictures of the main menu that only fit in its colors.</summary>
    Own,

    /// <summary>Relics and potions.</summary>
    Ware,

    /// <summary>Powers and intents.</summary>
    Power,

    /// <summary>Portraits and faces.</summary>
    Character,

    /// <summary>The icons of places, also outside the map.</summary>
    Map,

    /// <summary>The large pictures of bosses on the map.</summary>
    Boss,

    /// <summary>All other icons.</summary>
    Icon,
}

/// <summary>
/// Which kinds of pictures are printed in the colors of this mod. The shaders read it from one global parameter, so a
/// change shows at once everywhere: filters.gdshaderinc.
/// </summary>
[HarmonyPatch]
internal static class Filters
{
    /// <summary>The kinds that have a switch.</summary>
    public static readonly PictureKind[] Kinds = Enum.GetValues<PictureKind>()[1..];

    // Only the map is printed by default: the brown of its bosses stands out too much on the blue paper.
    private static readonly SavedChoice[] Choices =
    [
        .. Kinds.Select(kind => new SavedChoice(
            $"filter_{kind.ToString().ToLowerInvariant()}.txt", kind is PictureKind.Map or PictureKind.Boss ? 1f : 0f, 0f, 1f)),
    ];

    private static event Action? Changed;

    // The game can only read what the player saved after it has loaded all mods.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(OneTimeInitialization), nameof(OneTimeInitialization.ExecuteEssential))]
    private static void Show()
    {
        // One bit for every kind.
        int mask = 1 << (int)PictureKind.Own;
        foreach (PictureKind kind in Kinds)
        {
            mask |= IsOn(kind) ? 1 << (int)kind : 0;
        }
        Skin.SetFilters(mask);
    }

    /// <summary>For what no shader of this mod draws. Such things also have to <see cref="Follow"/> the setting.</summary>
    public static bool IsOn(PictureKind kind) => ChoiceOf(kind).Value > 0f;

    private static SavedChoice ChoiceOf(PictureKind kind) => Choices[(int)kind - 1];

    /// <summary>0 is off, and 1 is on.</summary>
    public static int IndexOf(PictureKind kind) => ChoiceOf(kind).Index;

    public static void Set(PictureKind kind, int index)
    {
        if (index != IndexOf(kind))
        {
            ChoiceOf(kind).Set(index);
            Show();
            Changed?.Invoke();
        }
    }

    public static void Reset()
    {
        foreach (SavedChoice choice in Choices)
        {
            choice.Reset();
        }
        Show();
        Changed?.Invoke();
    }

    /// <summary>Calls this after every change of a filter, as long as the node is in the tree.</summary>
    public static void Follow(Node node, Action refresh)
    {
        Changed += refresh;
        node.TreeExiting += () => Changed -= refresh;
    }
}
