namespace Themia.Sdk.Facts;

/// <summary>
/// [S-22246] The room a card's live values need, taken from the card itself: a family builds its record once more from its widest reads, and
/// every figure, phrase and row of the present one is held at theirs ([S-21976]). Pure.
/// </summary>
public static class FactHolds
{
    /// <summary><paramref name="card"/> held at each of <paramref name="widest"/>: the same fact from other values. A list that has other parts there holds nothing.</summary>
    public static FactCard With(FactCard card, params IReadOnlyList<FactCard> widest)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(widest);

        // Two figures of the card that are one stay one.
        var figures = new Dictionary<FactFigure, FactFigure>();
        return card with
        {
            Figures = Each(card.Figures, widest, c => c.Figures, Figure)!,
            ShortFigures = Each(card.ShortFigures, widest, c => c.ShortFigures, Figure)!,
            Dot = card.Dot is { } dot ? Figure(dot, [.. widest.Select(c => c.Dot).OfType<FactFigure>()]) : null,
            Note = One(card.Note, widest, c => c.Note),
            Context = Each(card.Context, widest, c => c.Context, Hold)!,
            ContextTall = Each(card.ContextTall, widest, c => c.ContextTall, Hold),
            Picture = card.Picture is FactRail rail
                ? rail with { Left = One(rail.Left, widest, c => (c.Picture as FactRail)?.Left), Right = One(rail.Right, widest, c => (c.Picture as FactRail)?.Right) }
                : card.Picture,
            Rows = Each(card.Rows, widest, c => c.Rows, Hold)!,
        };

        FactFigure Figure(FactFigure figure, IReadOnlyList<FactFigure> widest)
        {
            if (!figures.TryGetValue(figure, out var held))
            {
                figures[figure] = held = figure with { Held = [.. figure.Held, .. widest.SelectMany(w => w.Held.Prepend(w))] };
            }

            return held;
        }
    }

    private static FactWords? One(FactWords? words, IReadOnlyList<FactCard> widest, Func<FactCard, FactWords?> of)
        => words is null ? null : Hold(words, [.. widest.Select(of).OfType<FactWords>()]);

    private static IReadOnlyList<T>? Each<T>(IReadOnlyList<T>? items, IReadOnlyList<FactCard> widest, Func<FactCard, IReadOnlyList<T>?> of, Func<T, IReadOnlyList<T>, T> hold)
    {
        if (items is null)
        {
            return null;
        }

        IReadOnlyList<IReadOnlyList<T>> alike = [.. widest.Select(of).OfType<IReadOnlyList<T>>().Where(other => other.Count == items.Count)];
        return [.. items.Select((item, i) => hold(item, [.. alike.Select(other => other[i])]))];
    }

    private static FactWords Hold(FactWords words, IReadOnlyList<FactWords> widest)
        => new(words.Ways) { AsIs = words.AsIs, Alone = words.Alone, Held = [.. words.Held, .. widest.Where(w => w.Ways.Count == words.Ways.Count)] };

    private static FactLine Hold(FactLine line, IReadOnlyList<FactLine> widest)
        => line with { Held = widest.Where(w => w.Row.Name == line.Row.Name).Select(w => w.Held ?? w.Row.Values[0].Text).Append(line.Held).OfType<string>().MaxBy(t => t.Length) };
}
