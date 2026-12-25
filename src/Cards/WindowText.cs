using System.Collections.Generic;
using System.Linq;
using System.Text;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;

namespace CsUi;

/// <summary>
/// The text in a creature's window, put together from the game's own text: a character's description, or the name of a
/// monster's next move and what its intents say.
/// </summary>
internal static class WindowText
{
    private const string MoveSuffix = "_MOVE";

    public static string For(Creature creature)
    {
        if (creature.Player is { } player)
        {
            return LocString.GetIfExists("characters", player.Character.Id.Entry + ".description")?.GetFormattedText() ?? "";
        }
        // Most pets do not act by themselves, but the summons of some mods do.
        return creature.Monster is { } monster && (creature.PetOwner == null || monster.NextMove.Intents.Count > 0)
            ? ForMove(monster, creature)
            : "";
    }

    private static string ForMove(MonsterModel monster, Creature creature)
    {
        IReadOnlyList<AbstractIntent> intents = monster.NextMove.Intents;
        StringBuilder text = new();
        // The name of a move would give away what a hidden or unknown intent does not tell.
        if (!intents.Any(intent => intent is HiddenIntent or UnknownIntent))
        {
            string move = monster.NextMove.Id;
            move = move.EndsWith(MoveSuffix) ? move[..^MoveSuffix.Length] : move;
            if (LocString.GetIfExists("monsters", $"{monster.Id.Entry}.moves.{move}.title") is { } title)
            {
                text.Append("[gold]").Append(title.GetFormattedText()).Append("[/gold]\n");
            }
        }
        IReadOnlyList<Creature> targets = creature.CombatState?.GetOpponentsOf(creature) ?? [];
        foreach (AbstractIntent intent in intents.Where(intent => intent.HasIntentTip))
        {
            text.Append(intent.GetHoverTip(targets, creature).Description).Append('\n');
        }
        return text.ToString().TrimEnd();
    }
}
