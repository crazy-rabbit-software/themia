namespace Themia.Sdk.Facts;

/// <summary>
/// [S-22246] The room a card's live values need, taken from the card itself: a family builds its record once more from its widest reads, and
/// every figure and phrase of the present one is held at theirs ([S-21976]). Pure.
/// </summary>
public static class FactHolds
{
    /// <summary><paramref name="card"/> held at each of <paramref name="widest"/>: the same fact from other values. A list that has other parts there holds nothing.</summary>
    public static FactCard With(FactCard card, params IReadOnlyList<FactCard> widest)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(widest);
        return card with
        {
            Figures = Each(card.Figures, widest, c => c.Figures, Hold),
            Note = card.Note is { } note ? Hold(note, [.. widest.Select(c => c.Note).OfType<FactWords>()]) : null,
            Context = Each(card.Context, widest, c => c.Context, Hold),
        };
    }

    private static IReadOnlyList<T> Each<T>(IReadOnlyList<T> items, IReadOnlyList<FactCard> widest, Func<FactCard, IReadOnlyList<T>> of, Func<T, IReadOnlyList<T>, T> hold)
    {
        IReadOnlyList<IReadOnlyList<T>> alike = [.. widest.Select(of).Where(other => other.Count == items.Count)];
        return [.. items.Select((item, i) => hold(item, [.. alike.Select(other => other[i])]))];
    }

    private static FactFigure Hold(FactFigure figure, IReadOnlyList<FactFigure> widest) => figure with { Held = [.. figure.Held, .. widest.SelectMany(w => w.Held.Prepend(w))] };

    private static FactWords Hold(FactWords words, IReadOnlyList<FactWords> widest)
        => new(words.Ways) { AsIs = words.AsIs, Held = [.. words.Held, .. widest.Where(w => w.Ways.Count == words.Ways.Count)] };
}
