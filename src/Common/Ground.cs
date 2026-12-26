namespace CsUi;

/// <summary>
/// What is under the drawing on a tile or a small card. Drawings of ink lie on ink, and pale pictures on tones of their
/// own color. The tile of something that is also a small card has the ground of that card. Matches ground_print in
/// table_view.gdshaderinc.
/// </summary>
internal enum Ground
{
    /// <summary>Only the color: characters, numbers and settings.</summary>
    Plain,

    /// <summary>An ink circle: principles, powers that help, and rules.</summary>
    Circle,

    /// <summary>A few strokes from the corners: verbs, and the tiles of their windows.</summary>
    Rays,

    /// <summary>Many strokes: attacks and powers that harm.</summary>
    ManyRays,

    /// <summary>
    /// Rings with two small circles, and four marks at the lower right, on a ground whose right half is darker: the main energy.
    /// </summary>
    Reason,

    /// <summary>Slanted bands like reflections on glass: potions.</summary>
    Bands,

    /// <summary>Broad rays from the middle: rewards that are neither things nor gold.</summary>
    Sunburst,

    /// <summary>Wooden boards, which are not darker on one side: things, so relics and gold.</summary>
    Planks,

    /// <summary>Nothing but broad rings, on a ground whose right half is darker: health.</summary>
    Pulse,

    /// <summary>The same as <see cref="Reason"/>, but turned upside down: every energy next to the main one.</summary>
    Passion,

    /// <summary><see cref="Reason"/> in dashes, when nothing is left.</summary>
    ReasonSpent,

    /// <summary><see cref="Passion"/> in dashes, when nothing is left.</summary>
    PassionSpent,

    /// <summary>The back of a card, whatever the color: what is still locked.</summary>
    Sealed,
}
