using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21051] The one arrangement of a quick toggle's Round style and of a power button: the glyph (in its round button, or bare),
/// the name, one fact, rows of facts. This file alone says what stands where at which size. The glyph is 16 and the steps are
/// the family's at every size; a larger card adds facts and never makes one larger, and what is left stays empty at the foot. Pure.
/// </summary>
public static class PressLayout
{
    /// <summary>The round button on a line and in a tile, in the middle of a small card, and in a low one.</summary>
    public const double Disc = 32, StackDisc = 28, LowDisc = 20;

    /// <summary>The tile's name, from its top edge: under the button's 32 and its inset, 8 between.</summary>
    private const double TileName = 40;

    /// <summary>The room under a line for its first row: the row and 4 over the foot.</summary>
    private const double RowRoom = FamilySpace.S1;

    public static PressPlan Of(PressCard card, double width, double height, PressMeasures m)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(m);
        var plan = CardForms.For(width, height, BlockReach.Tile) switch
        {
            CardForm.Strip => Low(card, width, height, m),
            CardForm.Line => OneLine(card, width, height, m) ?? Small(card, width, height, m) ?? Low(card, width, height, m),
            CardForm.Stack => Stack(card, width, height, m),
            CardForm.Block => Tile(card, width, height, m),
            _ => Wide(card, width, height, m) ?? Stack(card, width, height, m),
        };

        // [S-21065] A low card has no room for a word and a line under it.
        return card.Runs && (height >= CardForms.Row || plan.Name is null) ? plan with { Run = RunningLine.Box(width, height, m.Bare) } : plan;
    }

    /// <summary>[S-21044] Whether a card this large has a place for a fact at all: what a fact says is read only then.</summary>
    public static bool HasFacts(double width, double height) => CardForms.For(width, height, BlockReach.Tile) is not (CardForm.Strip or CardForm.Stack);

    /// <summary>[S-21052] Whether a card this large has room for a row: what a row says is read only then.</summary>
    public static bool HasRows(double width, double height)
        => CardForms.For(width, height, BlockReach.Tile) is CardForm.Head or CardForm.Halves && Fit(1, width, height) > 0;

    /// <summary>
    /// Too low for a line: the button at the left edge and the name in Caption, or, where that does not fit, the button alone
    /// in the middle. A power button at rest says its name in the middle where it fits, else shows its glyph.
    /// </summary>
    private static PressPlan Low(PressCard card, double width, double height, PressMeasures m)
    {
        var names = card.Names;
        var y = Math.Floor((height - PressMeasures.Caption) / 2);
        if (card.WordFirst && width >= 40 && m.First(PressStep.Caption, width - 6, names.Tile ?? names.Name, names.Small) is { } word)
        {
            return new PressPlan { Name = new PressText(word, PressStep.Caption, new GraphBox(0, y, width, PressMeasures.Caption), Centred: true) };
        }

        // In a card of a line's height the button keeps as much room at the side as over it.
        var side = Math.Floor((height - LowDisc) / 2);
        foreach (var inset in new[] { side, 0 })
        {
            // At the edge where the name does not fit otherwise, as in the lowest card.
            var x = inset + LowDisc + (card.Disc ? 3 : 1);
            var room = width - x - Math.Max(2, inset);
            if (width < CardForms.Head || m.First(PressStep.Caption, room, names.Name, names.Tile, names.Small) is not { } beside)
            {
                continue;
            }

            return new PressPlan
            {
                Mark = new GraphBox(inset, side, LowDisc, LowDisc),
                Name = new PressText(beside, PressStep.Caption, new GraphBox(x, y, room, PressMeasures.Caption)),
            };
        }

        // The round button stays round at every size, in the middle; [S-21065] armed, a bare glyph leaves the running line under it free.
        return new PressPlan
        {
            Mark = card.Disc
                ? new GraphBox(Math.Floor((width - LowDisc) / 2), side, LowDisc, LowDisc)
                : new GraphBox(0, 0, width, card.Runs && height < CardForms.Row ? height - 3 : height),
        };
    }

    /// <summary>Lower than a small card's form, the name too long for a line beside the button: under it where both have the room.</summary>
    private static PressPlan? Small(PressCard card, double width, double height, PressMeasures m)
        => width < CardForms.Narrow && !card.Runs && height >= LowDisc + FamilySpace.S1 + PressMeasures.Caption
            && Stack(card, width, height, m, low: true) is { Name: not null } plan ? plan : null;

    /// <summary>One Body line in the middle of the height; null where no name fits it whole.</summary>
    private static PressPlan? OneLine(PressCard card, double width, double height, PressMeasures m)
    {
        var mark = card.Disc ? LowDisc : FamilyShape.Icon;
        var x = m.Inset + mark + FamilySpace.S2;
        var room = width - x - m.Inset;
        var fact = card.Facts.Short;
        var wide = fact.Length > 0 ? m.Width(fact, PressStep.Caption) : 0;
        if (Named(card.Names, card.Names.Tile, wide, FamilySpace.S4, room, m) is not { } name)
        {
            return null;
        }

        var said = m.Width(name, PressStep.Body);

        return new PressPlan
        {
            Mark = new GraphBox(m.Inset, Math.Floor((height - mark) / 2), mark, mark),
            Name = new PressText(name, PressStep.Body, new GraphBox(x, Math.Floor((height - PressMeasures.Body) / 2), Math.Min(room, said), PressMeasures.Body)),
            Fact = wide > 0 && said + FamilySpace.S4 + wide <= room
                ? new PressText(fact, PressStep.Caption, new GraphBox(width - m.Inset - wide, Math.Floor((height - PressMeasures.Caption) / 2), wide, PressMeasures.Caption))
                : null,
        };
    }

    /// <summary>
    /// The name of a card of one line: the longest that fits <paramref name="room"/>. One so much longer than the next that it takes the
    /// place of the fact (<paramref name="fact"/> wide, <paramref name="gap"/> after the name) waits until both stand: the narrower card says the next one and the fact.
    /// </summary>
    internal static string? Named(PressNames names, string? tile, double fact, double gap, double room, PressMeasures m)
    {
        if (m.First(PressStep.Body, room, names.Name, tile, names.Small) is not { } name)
        {
            return null;
        }

        var said = m.Width(name, PressStep.Body);
        return fact > 0 && said + gap + fact > room ? m.First(PressStep.Body, said - gap - fact, tile, names.Small) ?? name : name;
    }

    /// <summary>A small card: the glyph over the name in the middle, the only centred form; the name on two lines where it fits no other way, or none.</summary>
    private static PressPlan Stack(PressCard card, double width, double height, PressMeasures m, bool low = false)
    {
        var mark = !card.Disc ? FamilyShape.Icon : low || width < StackDisc + FamilySpace.S3 ? LowDisc : StackDisc;
        var room = width - 6;
        var name = m.First(PressStep.Caption, room, card.Names.Name, card.Names.Tile, card.Names.Small);
        var lines = 1;
        if (name is null && mark + 2 + (2 * PressMeasures.Caption) <= height - 6 && Broken(card.Names.Name, room, m) is { } broken)
        {
            (name, lines) = (broken, 2);
        }

        var gap = name is null ? 0 : lines == 2 ? 2 : FamilySpace.S1;
        var words = name is null ? 0 : lines * PressMeasures.Caption;
        var y = Math.Max(0, Math.Floor((height - mark - gap - words) / 2));
        return new PressPlan
        {
            Mark = new GraphBox(Math.Floor((width - mark) / 2), y, mark, mark),
            Name = name is null ? null : new PressText(name, PressStep.Caption, new GraphBox(0, y + mark + gap, width, words), Centred: true, Lines: lines),
        };
    }

    /// <summary><paramref name="name"/> on two lines, broken at the space that leaves the wider one least; null where one of them is wider than the room.</summary>
    private static string? Broken(string name, double room, PressMeasures m)
    {
        string? best = null;
        var least = double.PositiveInfinity;
        for (var at = name.IndexOf(' ', StringComparison.Ordinal); at > 0; at = name.IndexOf(' ', at + 1))
        {
            var wide = Math.Max(m.Width(name[..at], PressStep.Caption), m.Width(name[(at + 1)..], PressStep.Caption));
            if (wide <= room && wide < least)
            {
                (best, least) = (name[..at] + "\n" + name[(at + 1)..], wide);
            }
        }

        return best;
    }

    /// <summary>A tile, everything on its left inset: the glyph, the name, the short fact under it. The name keeps its place without one.</summary>
    private static PressPlan Tile(PressCard card, double width, double height, PressMeasures m)
    {
        var (inset, room) = (m.Inset, width - (2 * m.Inset));
        var names = card.Names;
        var whole = names.Tile ?? names.Name;
        var name = m.First(PressStep.Caption, room, whole, names.Small);
        var fact = names.TileFact ?? card.Facts.Short;
        var y = inset + TileName;
        return new PressPlan
        {
            Mark = Head(card, inset, inset),
            Name = new PressText(name ?? whole, PressStep.Caption, new GraphBox(inset, y, room, PressMeasures.Caption), Whole: name is not null),
            Fact = Under(fact, inset, y + PressMeasures.Caption, room, height - FamilySpace.S1, m),
        };
    }

    /// <summary>The short fact on its own line, cut where it is too long; none where the line would pass <paramref name="foot"/>.</summary>
    private static PressText? Under(string fact, double x, double y, double room, double foot, PressMeasures m)
        => fact.Length == 0 || y + PressMeasures.Caption > foot ? null
            : new PressText(fact, PressStep.Caption, new GraphBox(x, y, room, PressMeasures.Caption), Whole: m.Width(fact, PressStep.Caption) <= room);

    /// <summary>The glyph at the head of a tile or a line: the button's 32, or a bare glyph centred on the height a button has.</summary>
    private static GraphBox Head(PressCard card, double x, double y)
        => card.Disc ? new GraphBox(x, y, Disc, Disc) : new GraphBox(x, y + ((Disc - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon);

    /// <summary>The 60 high line and its rows, under it or in the right half; null where no name fits it whole and the card is still narrow.</summary>
    private static PressPlan? Wide(PressCard card, double width, double height, PressMeasures m)
    {
        var half = width >= CardForms.Wide && card.Facts.Rows.Count > 0 ? CardForms.Halves(width, height, m.Bare).Left.Width : width;
        return Lined(card.Names, card.Names.Tile, card.Facts, half, width, m, card.Disc ? Disc : FamilyShape.Icon) is { } line
            ? Rows(new PressPlan { Mark = line.Frame.Mark, Name = line.Name, Fact = line.Fact }, card.Facts, width, height, m)
            : null;
    }

    /// <summary>
    /// The 60 high line's frame and texts in the <paramref name="half"/> of a card: the name, and under it the long fact where it fits, else
    /// the short one, else nothing. Null where no name fits it whole and the card is narrow enough to say it another way.
    /// </summary>
    internal static (TopLine Frame, PressText Name, PressText? Fact)? Lined(
        PressNames names, string? tile, CardFacts facts, double half, double width, PressMeasures m, double mark = 0, double end = 0, double endHeight = 0)
    {
        var room = TopLine.Room(half, m.Inset + (mark > 0 ? mark + FamilySpace.S2 : 0), end, m.Bare);
        var name = m.First(PressStep.Body, room, names.Name, tile, names.Small);
        if (name is null && width < CardForms.Of(BlockReach.Tile.Under))
        {
            return null;
        }

        // Under a tile's width the short one alone, as the tile says that one: a higher card would say less.
        var fact = m.First(PressStep.Caption, room, width < CardForms.Of(BlockReach.Tile.Under) ? null : facts.Long, facts.Short);
        var frame = TopLine.Of(half, mark, FamilySpace.S2, fact is not null, end, endHeight, m.Bare);
        return (
            frame,
            new PressText(name ?? names.Name, PressStep.Body, frame.Name, Whole: name is not null),
            fact is null ? null : new PressText(fact, PressStep.Caption, frame.Context));
    }

    private static int Fit(int rows, double width, double height)
        => FactRows.Count(rows, width >= CardForms.Wide ? height - (2 * CardForms.HalfTop) : height - CardForms.Head - RowRoom);

    /// <summary>[S-21052] The rows a card has room for, whole ones only: under the line, or beside it from 600 on. A row the long fact says already is left out where that one stands, or the line says the short one.</summary>
    internal static PressPlan Rows(PressPlan plan, CardFacts facts, double width, double height, PressMeasures m)
    {
        var said = plan.Fact is { } fact && fact.Text == facts.Long && facts.Long != facts.Short;
        IReadOnlyList<FactRow> rows = said ? [.. facts.Rows.Skip(facts.Said)] : facts.Rows;
        var fit = Fit(rows.Count, width, height);
        if (fit <= 0)
        {
            return plan;
        }

        var tall = fit * CardForms.Row;
        var right = CardForms.Halves(width, height, m.Bare).Right;
        return plan with
        {
            Fact = said && facts.RowsSay ? plan.Fact! with { Text = facts.Short } : plan.Fact,
            RowsShown = [.. rows.Take(fit)],
            Rows = width >= CardForms.Wide ? new GraphBox(right.X, CardForms.HalfTop, right.Width, tall) : new GraphBox(0, CardForms.Head, width, tall),
        };
    }
}
