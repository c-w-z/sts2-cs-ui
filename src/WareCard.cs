using System.Linq;
using Godot;
using MegaCrit.Sts2.addons.mega_text;

namespace CsUi;

/// <summary>Relics and potions that a room offers, as upright small cards.</summary>
internal static class WareCard
{
    public const string FontPath = "res://themes/kreon_bold_shared.tres";

    private const string NodeName = "CsUiWare";
    private const int LargestName = 22;
    private const int SmallestName = 11;

    // Scripts from here on break between any two letters.
    private const char FirstWideLetter = '\u2e80';

    public static Control Make(Control parent, Texture2D icon, string title, SmallCard.Pattern pattern)
    {
        Font font = ResourceLoader.Load<Font>(FontPath);
        Control card = SmallCard.MakeUpright(parent, icon, title, MainColor.Of(icon), pattern, font);
        card.Name = NodeName;

        // The label would rather break a long word than print it smaller.
        MegaLabel name = card.GetNode("CsUiCard").GetChild<MegaLabel>(0);
        Font printed = name.GetThemeFont("font");
        float widest = title.Split(' ')
            .Where(word => word.All(letter => letter < FirstWideLetter))
            .Select(word => printed.GetStringSize(word, HorizontalAlignment.Left, -1, LargestName).X)
            .DefaultIfEmpty(0f)
            .Max();
        if (widest > name.Size.X)
        {
            name.MaxFontSize = Mathf.Max(SmallestName, Mathf.FloorToInt(LargestName * name.Size.X / widest));
            name.SetTextAutoSize(title);
        }
        return card;
    }

    /// <summary>The card in a vanilla relic or potion, if it has one.</summary>
    public static Control? In(Node? ware) => ware?.GetNodeOrNull<Control>(NodeName);
}
