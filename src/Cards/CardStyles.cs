using System;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;

namespace CsUi;

/// <summary>
/// The first one is the default. The settings show them in this order. In all of them, ancient cards and cards whose whole
/// face another mod replaces are not paper.
/// </summary>
internal enum CardStyle
{
    /// <summary>Paper cards with the picture in its own colors.</summary>
    Picture,

    /// <summary>Paper cards whose picture is printed in one flat color.</summary>
    Print,

    /// <summary>The cards of the game as they are.</summary>
    Vanilla,
}

/// <summary>The style of cards that the player chose, kept in the storage that the game has for mods.</summary>
internal static class CardStyles
{
    private const string FileName = "card_style.txt";

    private static readonly Action<NCard> Reload =
        AccessTools.MethodDelegate<Action<NCard>>(AccessTools.Method(typeof(NCard), "Reload"));

    private static CardStyle? _current;

    public static CardStyle Current => _current ??= Load();

    public static void Set(CardStyle style)
    {
        if (style == Current)
        {
            return;
        }
        _current = style;
        ModStorage.For("CsUi").WriteText(FileName, style.ToString());
        // Cards that come from the pool later load the new style by themselves.
        foreach (NCard card in NGame.Instance!.GetChildrenRecursive<NCard>().ToList())
        {
            Reload(card);
        }
    }

    private static CardStyle Load() =>
        Enum.TryParse(ModStorage.For("CsUi").ReadText(FileName), out CardStyle style) && Enum.IsDefined(style) ? style : default;
}
