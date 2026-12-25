namespace Themia.Core.Shell;

/// <summary>
/// [S-2361] What a settings page's own drawing state is, apart from its rows: the card opened in it, the pickers unfolded
/// inside that card, what is typed that outlives a drawing (a refused text, a calendar turned), why a text was refused, and
/// [S-2351] the section asked in place (<see cref="Asked"/>). Every map is by the row's key.
/// </summary>
public sealed record PageMarks(
    string? Open,
    IReadOnlySet<string> Unfolded,
    IReadOnlyDictionary<string, string> Typed,
    IReadOnlyDictionary<string, string> Refused,
    PageAsked? Asked = null);

/// <summary>
/// [S-2351] [S-2361] The one section asked in place on a page (<see cref="Settings.AskInPlace"/>): the key of what asked it (a
/// row's, or a tool's at a card's head) and what it holds that the card is drawn with: a question asked after a step of its
/// own, what is typed in its field. Its card is drawn anew when it opens, closes or holds something else; no other card is.
/// </summary>
public sealed record PageAsked(string Key, string? Typed);

/// <summary>
/// [S-2361] A page drawn again over the same rows (a card opened or closed, a picker unfolded, a tab, a sub-page and back,
/// a refused text) keeps every card that would be drawn the same: a card is drawn from its rows and from the
/// page's marks of its own rows only (<see cref="PageMarks"/>), so a card is kept while those marks are what it was drawn
/// with (<see cref="Of"/>, compared by value); any other is drawn anew. Over new rows (the state changed) nothing is kept.
/// Pure.
/// </summary>
public static class KeptCards
{
    /// <summary>The mark of the section asked in place.</summary>
    internal const int AskedMark = 4;

    /// <summary>
    /// The marks a card holding the rows keyed <paramref name="keys"/> (its rows at every depth, and their tools) is drawn with:
    /// <paramref name="inside"/> another card (a sub-page's card is not), and each mark of <paramref name="page"/> that
    /// names one of its rows.
    /// </summary>
    public static CardMarks Of(IEnumerable<string> keys, bool inside, PageMarks page)
    {
        ArgumentNullException.ThrowIfNull(keys);
        ArgumentNullException.ThrowIfNull(page);

        var marks = new List<(int Mark, string Key, string Value)>();
        foreach (var key in keys.Distinct(StringComparer.Ordinal))
        {
            if (string.Equals(page.Open, key, StringComparison.Ordinal))
            {
                marks.Add((0, key, string.Empty));
            }

            if (page.Unfolded.Contains(key))
            {
                marks.Add((1, key, string.Empty));
            }

            if (page.Typed.TryGetValue(key, out var typed))
            {
                marks.Add((2, key, typed));
            }

            if (page.Refused.TryGetValue(key, out var refused))
            {
                marks.Add((3, key, refused));
            }

            // [S-2351] The section asked in place stands in the card of what asked it: opened, closed, a text
            // in it draws that card anew.
            if (page.Asked is { } asked && string.Equals(asked.Key, key, StringComparison.Ordinal))
            {
                marks.Add((AskedMark, key, asked.Typed ?? string.Empty));
            }
        }

        marks.Sort((a, b) => a.Mark != b.Mark ? a.Mark.CompareTo(b.Mark) : string.CompareOrdinal(a.Key, b.Key));
        return new CardMarks(inside, marks);
    }
}

/// <summary>[S-2361] The marks one card was drawn with (<see cref="KeptCards.Of"/>): equal marks over the same rows draw the same card.</summary>
public sealed class CardMarks : IEquatable<CardMarks>
{
    private readonly IReadOnlyList<(int Mark, string Key, string Value)> _marks;

    internal CardMarks(bool inside, IReadOnlyList<(int Mark, string Key, string Value)> marks)
    {
        Inside = inside;
        _marks = marks;
    }

    /// <summary>Drawn inside another card.</summary>
    public bool Inside { get; }

    /// <summary>How many of the page's marks name the card's rows.</summary>
    public int Count => _marks.Count;

    /// <summary>
    /// [S-23820] Whether the card is open where it was (it, the pickers unfolded in it, the section asked in it), whatever is
    /// typed, refused or held: a box typed in keeps its card only then. A card the user opened, closed or folded is drawn.
    /// </summary>
    public bool StandsAs(CardMarks other)
    {
        ArgumentNullException.ThrowIfNull(other);
        static IEnumerable<(int, string)> Standing(CardMarks card) => card._marks.Where(m => m.Mark is 0 or 1 or KeptCards.AskedMark).Select(m => (m.Mark, m.Key));
        return Inside == other.Inside && Standing(this).SequenceEqual(Standing(other));
    }

    public bool Equals(CardMarks? other)
        => other is not null && Inside == other.Inside && _marks.SequenceEqual(other._marks);

    public override bool Equals(object? obj) => Equals(obj as CardMarks);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Inside);
        foreach (var mark in _marks)
        {
            hash.Add(mark.Mark);
            hash.Add(mark.Key, StringComparer.Ordinal);
            hash.Add(mark.Value, StringComparer.Ordinal);
        }

        return hash.ToHashCode();
    }
}
