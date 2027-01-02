namespace Themia.Core.Geometry;

/// <summary>[S-25120] A card as its marks see the others: its box on the surface in DIPs, its place in the drawing order, whether it is drawn, and whether it is a desktop icon or holds them.</summary>
public readonly record struct MarkCard(DipRect Box, int Order, bool Shown, bool Icon = false, bool HoldsIcons = false);

/// <summary>
/// [S-25120] Which parts of a widget's edit marks lie under a widget in front of it. The marks of every card are drawn on one layer over all cards,
/// so neighbours that meet share one line ([S-31b]); what lies in front of a card is cut out of its marks here instead.
/// </summary>
public static class MarkCovers
{
    /// <summary>Two boxes that share less than this, DIPs, only meet.</summary>
    private const double Meets = 0.1;

    /// <summary>
    /// What covers the marks of <paramref name="cards"/>[<paramref name="index"/>], in that card's own coordinates: the box of every card drawn
    /// over it that overlaps it, with the room that card's own marks take outside its box at <paramref name="scale"/>. A later card of the list
    /// is over an earlier one of the same order. An icon never covers what holds icons: it stands in it.
    /// </summary>
    public static IReadOnlyList<DipRect> Of(int index, IReadOnlyList<MarkCard> cards, double scale)
    {
        ArgumentNullException.ThrowIfNull(cards);
        var card = cards[index];
        List<DipRect>? covers = null;
        var room = EditMarkers.Haloed(new DipRect(0, 0, 0, 0), scale).Width / 2;
        var reach = EditMarkers.Half(scale) + room;
        for (var i = 0; i < cards.Count; i++)
        {
            var other = cards[i];
            if (i == index || !other.Shown || other.Order < card.Order || (other.Order == card.Order && i < index)
                || (other.Icon && card.HoldsIcons) || !Overlap(other.Box, card.Box, Meets))
            {
                continue;
            }

            (covers ??= []).Add(DipRect.FromEdges(
                other.Box.X - reach - card.Box.X,
                other.Box.Y - reach - card.Box.Y,
                other.Box.Right + reach - card.Box.X,
                other.Box.Bottom + reach - card.Box.Y));
        }

        return covers ?? (IReadOnlyList<DipRect>)[];
    }

    /// <summary><paramref name="bar"/> without what <paramref name="covers"/> hide of it: itself where nothing does, nothing where all of it is hidden.</summary>
    public static IReadOnlyList<DipRect> Open(DipRect bar, IReadOnlyList<DipRect> covers)
    {
        ArgumentNullException.ThrowIfNull(covers);
        List<DipRect> open = [bar];
        foreach (var cover in covers)
        {
            open = [.. open.SelectMany(piece => Without(piece, cover))];
        }

        return open;
    }

    /// <summary>The parts of <paramref name="bar"/> under <paramref name="covers"/>, none twice.</summary>
    public static IReadOnlyList<DipRect> Covered(DipRect bar, IReadOnlyList<DipRect> covers)
    {
        ArgumentNullException.ThrowIfNull(covers);
        List<DipRect> open = [bar];
        var hidden = new List<DipRect>();
        foreach (var cover in covers)
        {
            hidden.AddRange(open.Where(piece => Overlap(piece, cover, 0)).Select(piece => DipRect.FromEdges(
                Math.Max(piece.X, cover.X), Math.Max(piece.Y, cover.Y), Math.Min(piece.Right, cover.Right), Math.Min(piece.Bottom, cover.Bottom))));
            open = [.. open.SelectMany(piece => Without(piece, cover))];
        }

        return hidden;
    }

    /// <summary>What is left of <paramref name="piece"/>: the strips above and below the cover, and between them the ones beside it.</summary>
    private static IEnumerable<DipRect> Without(DipRect piece, DipRect cover)
    {
        if (!Overlap(piece, cover, 0))
        {
            yield return piece;
            yield break;
        }

        var (top, bottom) = (Math.Max(piece.Y, cover.Y), Math.Min(piece.Bottom, cover.Bottom));
        if (top > piece.Y)
        {
            yield return DipRect.FromEdges(piece.X, piece.Y, piece.Right, top);
        }

        if (cover.X > piece.X)
        {
            yield return DipRect.FromEdges(piece.X, top, cover.X, bottom);
        }

        if (cover.Right < piece.Right)
        {
            yield return DipRect.FromEdges(cover.Right, top, piece.Right, bottom);
        }

        if (bottom < piece.Bottom)
        {
            yield return DipRect.FromEdges(piece.X, bottom, piece.Right, piece.Bottom);
        }
    }

    private static bool Overlap(DipRect a, DipRect b, double by)
        => a.X < b.Right - by && b.X < a.Right - by && a.Y < b.Bottom - by && b.Y < a.Bottom - by;
}
