using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Items;

/// <summary>
/// [S-21591] What leads the items of a list (one class for the whole list): it decides the lead's side in each item size and where
/// the text starts. <see cref="ItemLeads"/> holds the sizes.
/// </summary>
public enum ItemLeadKind
{
    /// <summary>Nothing leads: news, clipboard text, adapters. A glyph never stands here to fill room.</summary>
    None,

    /// <summary>An outline glyph of a type, a task's ring, a colour's swatch, the sky: 16 in every size, on line 1.</summary>
    Mark,

    /// <summary>A file's or a program's icon, a drive's picture, a thumbnail: 16 on line 1, 32 at Regular.</summary>
    Picture,

    /// <summary>A photo or an initials disc: 32, or absent in Compact, where initials cannot be read.</summary>
    Person,
}

/// <summary>[S-21591] The lead's sizes in a list's items. Pure.</summary>
public static class ItemLeads
{
    /// <summary>The lead's side in <paramref name="density"/>; 0 for none.</summary>
    public static double Side(ItemLeadKind kind, ItemDensity density) => kind switch
    {
        ItemLeadKind.Mark => FamilyShape.Icon,
        ItemLeadKind.Picture => density == ItemDensity.Regular ? FamilyShape.IconLarge : FamilyShape.Icon,
        ItemLeadKind.Person => density == ItemDensity.Compact ? 0 : FamilyShape.IconLarge,
        _ => 0,
    };

    /// <summary>
    /// The side in an item <paramref name="width"/> wide: whole from <see cref="ItemRows.Narrow"/>; under it the lead leaves so the
    /// name keeps the room, but one that <paramref name="keeps"/> stays at 16: a file's or a program's icon down to
    /// <see cref="ItemRows.Slim"/>, a mark (a task's ring: what is pressed to tick it) at every width, the words cut instead.
    /// </summary>
    public static double SideAt(ItemLeadKind kind, ItemDensity density, double width, bool keeps)
        => width >= ItemRows.Narrow ? Side(kind, density)
            : keeps && (kind == ItemLeadKind.Mark || (width >= ItemRows.Slim && kind != ItemLeadKind.None)) ? FamilyShape.Icon : 0;

    /// <summary>
    /// [S-21591] Whether a picture made at <paramref name="was"/> is made again for <paramref name="side"/>: what stands in for one is another drawing on
    /// each side of 16 (a glyph alone, a glyph or initials in a disc), so it cannot be scaled over it.
    /// </summary>
    public static bool MadeAgain(double was, double side) => was > FamilyShape.Icon != side > FamilyShape.Icon;

    /// <summary>Where the text starts, from the item's left edge, after a lead of <paramref name="side"/>: 12, 36 or 52.</summary>
    public static double TextStart(double side) => FamilySpace.Inset + (side > 0 ? side + FamilySpace.GlyphGap : 0);

    /// <summary>The class of an item that states none: a person's initials, a picture of its own or a drive's, else a glyph.</summary>
    public static ItemLeadKind Of(ItemLead? lead) => lead switch
    {
        null => ItemLeadKind.None,
        { Monogram: not null } => ItemLeadKind.Person,
        { Key: not null } or { Drive: not null } => ItemLeadKind.Picture,
        _ => ItemLeadKind.Mark,
    };

    /// <summary>
    /// [S-21591] What leads a whole list, one class for all its items, so every text starts at one place, also beside a lead that is missing: a
    /// person before a picture before a mark. Pictures lead only where at least one item has one (<see cref="Pictured"/>); a column of one
    /// placeholder glyph over and over is filler (owner, 2026-12-23: "icons should not just be used as fillers"), so the names start on the
    /// inset then. A ring, a swatch and initials say something by themselves and stay.
    /// </summary>
    public static ItemLeadKind OfList(IEnumerable<Item> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var most = ItemLeadKind.None;
        var pictured = false;
        foreach (var item in items)
        {
            var kind = item.Lines?.Lead ?? Of(item.Lead);
            most = kind > most ? kind : most;
            pictured |= Pictured(item.Lead);
        }

        return most == ItemLeadKind.Picture && !pictured ? ItemLeadKind.None : most;
    }

    /// <summary>Whether a lead has a picture of its own: a drive's, or one its widget draws. A kind that knows there is none (a program without an icon) gives no key.</summary>
    public static bool Pictured(ItemLead? lead) => lead is { Key: not null } or { Drive: not null };

    /// <summary>[S-21606] Whether a table of <paramref name="items"/> has a column of leads: 16 of it hold a glyph or a picture, never a person's initials.</summary>
    public static bool InTable(IEnumerable<Item> items) => OfList(items) is not (ItemLeadKind.None or ItemLeadKind.Person);
}

/// <summary>[S-21592] A piece of a text in one role; <paramref name="Strong"/>: at 600 whatever its line's step is.</summary>
public readonly record struct ItemRun(string Text, ColourRole Role = ColourRole.TextSecondary, bool Strong = false)
{
    /// <summary>[S-21613] A glyph of the icon font (a reading's arrow), not a word.</summary>
    public bool Icon { get; init; }
}

/// <summary>[S-21592] One fact of an item in its runs ("Low" in the warning's colour behind "Mouse · "): a plain text is one run, secondary.</summary>
public sealed record ItemFact(IReadOnlyList<ItemRun> Runs)
{
    public ItemFact(string text, ColourRole role = ColourRole.TextSecondary, bool strong = false)
        : this([new ItemRun(text ?? string.Empty, role, strong)])
    {
    }

    /// <summary>[S-21593] A figure, a number to call, a date: it stands whole or not at all.</summary>
    public bool Uncut { get; init; }

    /// <summary>
    /// [S-21593] The widest it can become ("↑ 999.9 MB/s"): a line is laid by it in place of today's words, so no part beside a running figure comes or
    /// goes with its digits; empty: the words themselves.
    /// </summary>
    public string Hold { get; init; } = string.Empty;

    /// <summary>Its words, without a glyph among them.</summary>
    public string Text => Runs.Count == 1 ? Runs[0].Text : string.Concat(Runs.SkipWhile(r => r.Icon || r.Text == " ").Where(r => !r.Icon).Select(r => r.Text));

    /// <summary>All it draws, its glyphs too: what its element holds.</summary>
    public string Drawn => Runs.Count == 1 ? Runs[0].Text : string.Concat(Runs.Select(r => r.Text));

    public bool IsEmpty => Runs.All(r => string.IsNullOrEmpty(r.Text));

    /// <summary>A text as a fact; null where there is nothing to say (an empty place, no dash).</summary>
    public static ItemFact? Of(string? text, ColourRole role = ColourRole.TextSecondary) => string.IsNullOrWhiteSpace(text) ? null : new ItemFact(text.Trim(), role);

    /// <summary>The texts that say something, joined by " · ", never one at an end; null where none does.</summary>
    public static ItemFact? Join(params string?[] texts)
        => Of(string.Join(" · ", (texts ?? []).Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t!.Trim())));

    public bool Equals(ItemFact? other) => other is not null && Uncut == other.Uncut && Hold == other.Hold && Runs.SequenceEqual(other.Runs);

    public override int GetHashCode() => Runs.Aggregate(0, (hash, run) => HashCode.Combine(hash, run));
}

/// <summary>
/// [S-21593] Line 2 or 3 of an item, Caption, with two ends: the longest wording of <see cref="Left"/> that fits whole beside
/// <see cref="Right"/>, which is never cut.
/// </summary>
/// <param name="Left">The left part's wordings, the fullest first; the last may be cut.</param>
/// <param name="Right">The right part; null for none.</param>
public sealed record ItemLine(IReadOnlyList<ItemFact> Left, ItemFact? Right = null)
{
    public ItemLine(ItemFact? left, ItemFact? right = null)
        : this(left is null ? [] : [left], right)
    {
    }

    /// <summary>A second text 8 behind the left one (a mail's first words behind its subject): cut, and only where at least 96 of it shows.</summary>
    public ItemFact? After { get; init; }

    /// <summary>The most lines the left part takes: 2 for a message on two lines.</summary>
    public int Rows { get; init; } = 1;

    /// <summary>
    /// [S-21592] The width from which the left part stands beside the right one, for every item of the list alike, whatever this one's words are: under it the
    /// right part stands alone, at the left; from it the right part keeps the right edge, also beside a left part this item does not have. 0: by the words.
    /// </summary>
    public double LeftFrom { get; init; }

    /// <summary>[S-21592] Whether it has nothing to say: then it is no line, and the item's others stand together in its middle.</summary>
    public bool IsEmpty => Left.Count == 0 && Right is null;
}

/// <summary>
/// [S-21601] A sentence item in a card of <see cref="ItemRows.WideFrom"/> (760) and more (mail, notifications, news): its name over <see cref="Under"/> in a column of
/// its own, the text 16 after it with <see cref="Words"/> under it, the end at the right; the item's height stays.
/// </summary>
/// <param name="Text">The text's first line (the subject, the headline).</param>
/// <param name="Under">The fact under the name; null for none.</param>
/// <param name="Words">The words under the text; null for none.</param>
public sealed record ItemWide(ItemFact Text, ItemFact? Under = null, ItemFact? Words = null);

/// <summary>
/// [S-21592] What an item says on its lines in a List, in the item size its list draws (the scheme of 2026-12-23: every line has two
/// ends, a larger item size buys lines, never size). A kind fills it for the size it draws; an item without one is mapped the
/// plainest way (<see cref="Of"/>). Pure data: <see cref="ItemRows"/> lays it.
/// </summary>
public sealed record ItemLines
{
    /// <summary>What leads it (every item of a list alike).</summary>
    public ItemLeadKind Lead { get; init; }

    /// <summary>Its lead stays at 16 under 240 wide: a file's and a program's icon down to 160, a task's ring at every width (<see cref="ItemLeads.SideAt"/>).</summary>
    public bool KeepsLead { get; init; }

    /// <summary>
    /// Compact: one fact 8 behind the name, from <see cref="AlsoFrom"/> and where the list's widest end leaves two times 96. The name stands whole first; the fact
    /// takes what it leaves and ends in an ellipsis, and is not drawn under 40. One that is never cut (<see cref="ItemFact.Uncut"/>) stands by the width alone, where the name keeps 96, and the name is cut before it.
    /// </summary>
    public ItemFact? Also { get; init; }

    /// <summary>The least width <see cref="Also"/> stands in.</summary>
    public double AlsoFrom { get; init; }

    /// <summary>
    /// [S-21612] A context before the end on line 1, with its own "·" (<see cref="Context"/>: "Contoso Chat ·" before "3m"): whole or not at all, from where
    /// <see cref="ItemRows.NameWhole"/> stands beside the list's widest, in every kind and item size. The end is never cut for it.
    /// </summary>
    public ItemFact? Before { get; init; }

    /// <summary>[S-21612] A context as it stands before an end; null where there is nothing to say.</summary>
    public static ItemFact? Context(string? text) => string.IsNullOrWhiteSpace(text) ? null : new ItemFact(text.Trim() + " ·");

    /// <summary>Compact: the item's bar stands on the line, this wide, 12 before the end; 0 for none.</summary>
    public double LineBar { get; init; }

    /// <summary>Line 2 (Dense, Regular); null for none.</summary>
    public ItemLine? Second { get; init; }

    /// <summary>Line 3 (Regular), under the bar where the item has one; null for none.</summary>
    public ItemLine? Third { get; init; }

    /// <summary>Regular: the name is a sentence and takes a second line where it needs one, in line 2's place.</summary>
    public bool Sentence { get; init; }

    /// <summary>The end stands at the right of the last line, for every item of the list (the sentence kinds and a folder's Regular).</summary>
    public bool EndLast { get; init; }

    /// <summary>[S-22721] The end stays at the right of line 1 in a narrow item too, from 160 wide where the name keeps its room; under that it leaves.</summary>
    public bool EndFirst { get; init; }

    /// <summary>
    /// Its lines say the item's end themselves (a phone number under the name in a narrow card, at the left as every fact there): it is not
    /// drawn at the right as well.
    /// </summary>
    public bool SaysEnd { get; init; }

    /// <summary>What it says under 240 wide where that is another choice of facts; null: the same lines without their right parts.</summary>
    public ItemLines? Slim { get; init; }

    /// <summary>What it says in a card of 600 and more in a list of one column; null: the same as narrower.</summary>
    public ItemWide? Wide { get; init; }

    /// <summary>
    /// [S-21592] An item that states no lines, mapped the plainest way in <paramref name="density"/>: its subtitle the fact behind the name
    /// (Compact), its subtitle and note on line 2 (Dense) or on lines 2 and 3 (Regular; on line 3 under a bar).
    /// </summary>
    public static ItemLines Of(Item item, ItemDensity density, IReadOnlyCollection<ItemPart> hidden)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(hidden);
        var subtitle = hidden.Contains(ItemPart.Subtitle) ? null : ItemFact.Of(item.Subtitle, item.SubtitleRole);
        var note = hidden.Contains(ItemPart.Note) ? null : ItemFact.Of(item.Note);
        ItemFact[] both = subtitle is not null && note is not null
            ? [new ItemFact([.. subtitle.Runs, new ItemRun(" · "), .. note.Runs]), subtitle]
            : [.. new[] { subtitle ?? note }.OfType<ItemFact>()];
        var lead = hidden.Contains(ItemPart.Lead) ? ItemLeadKind.None : ItemLeads.Of(item.Lead);
        var bar = item.Bar is not null && !hidden.Contains(ItemPart.Bar);
        return density switch
        {
            ItemDensity.Compact => new ItemLines { Lead = lead, Also = subtitle ?? note },
            ItemDensity.Dense => new ItemLines { Lead = lead, Second = Line(both) },
            _ when bar => new ItemLines { Lead = lead, Third = Line(both) },
            _ => new ItemLines { Lead = lead, Second = Line([.. new[] { subtitle ?? note }.OfType<ItemFact>()]), Third = subtitle is null ? null : Line([.. new[] { note }.OfType<ItemFact>()]) },
        };

        static ItemLine? Line(ItemFact[] left) => left.Length == 0 ? null : new ItemLine(left);
    }
}
