using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21051] The one arrangement of a quick toggle's Round style and of a power button: the glyph (in its round button, or bare),
/// the name, one fact, rows of facts. This file alone says what stands where at which size. The glyph is 16 and the steps are
/// the family's at every size; a larger card adds facts and never makes one larger, and what is left stays empty at the foot. Of the forms a
/// box can hold the one that says the most is taken (<see cref="PressPlan.Most"/>), a form's own box before the others; a fact stands only
/// with a name that says all of it. Pure.
/// </summary>
public static class PressLayout
{
    /// <summary>The round button on a line and in a tile, in the middle of a small card, and in a low one.</summary>
    public const double Disc = 32, StackDisc = 28, LowDisc = 20;

    /// <summary>The tile's name, from its inset: under the button's 32, 8 between; a name of two lines under a bare glyph 8 under the glyph itself.</summary>
    private const double TileName = 40, TileNameUnderGlyph = 32;

    /// <summary>Between a bare glyph and its name on a low card; 2 where the name has no room otherwise.</summary>
    private const double LowGap = 6;

    /// <summary>The room under a line for its first row: the row and 4 over the foot.</summary>
    private const double RowRoom = FamilySpace.S1;

    /// <summary>The width a tile ends at, and the height it begins at.</summary>
    internal static double TileEnd => CardForms.Of(BlockReach.Tile.Under);

    internal static double TileFrom => CardForms.Of(BlockReach.Tile.From);

    public static PressPlan Of(PressCard card, double width, double height, PressMeasures m)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(m);
        var form = CardForms.For(width, height, BlockReach.Tile);
        var plan = PressPlan.Most(form switch
        {
            CardForm.Strip => [Low(card, width, height, m)],
            CardForm.Line => [OneLine(card, width, height, m), Small(card, width, height, m), Low(card, width, height, m)],
            CardForm.Stack => [Stack(card, width, height, m)],
            CardForm.Block => [Tile(card, width, height, m), Stack(card, width, height, m)],
            _ => [Wide(card, width, height, m), IsTall(height) ? Tile(card, width, height, m) : null, Stack(card, width, height, m)],
        })!;

        // [S-21065] A low card has no room for a word and a line under it.
        return card.Runs && (height >= CardForms.Row || plan.Name is null) ? plan with { Run = RunningLine.Box(width, height, m.Bare) } : plan;
    }

    /// <summary>Whether a card is high enough for a tile's form, however wide it is.</summary>
    internal static bool IsTall(double height) => CardForms.For(CardForms.Narrow, height, BlockReach.Tile) == CardForm.Block;

    /// <summary>[S-21044] Whether a card this large has a place for a fact at all: what a fact says is read only then.</summary>
    public static bool HasFacts(double width, double height) => CardForms.For(width, height, BlockReach.Tile) != CardForm.Strip && width >= CardForms.Head;

    /// <summary>[S-21052] Whether a card this large has room for a row: what a row says is read only then.</summary>
    public static bool HasRows(double width, double height)
        => CardForms.For(width, height, BlockReach.Tile) is CardForm.Head or CardForm.Halves && Fit(1, width, height) > 0;

    /// <summary>
    /// Too low for a line: the button at the left edge and the name in Caption, or, where that does not fit, the button alone
    /// in the middle. A power button at rest says its name in the middle where it fits, else shows its glyph.
    /// </summary>
    private static PressPlan Low(PressCard card, double width, double height, PressMeasures m)
    {
        var y = Math.Floor((height - PressMeasures.Caption) / 2);

        // In a card of a line's height the button keeps as much room at the side as over it; at the edge where the name does not fit otherwise.
        var side = Math.Floor((height - LowDisc) / 2);
        PressPlan? Beside(PressName way, double inset, double glyphGap)
        {
            var (at, mark, gap, end) = card.Disc ? (inset, LowDisc, 3.0, 2.0) : (Math.Max(2, inset), FamilyShape.Icon, glyphGap, 1.0);
            var x = at + mark + gap;
            var room = width - x - Math.Max(end, inset);
            return width < CardForms.Head || way.Tail is not null || !m.Fits(way.Text, PressStep.Caption, room) ? null : new PressPlan
            {
                Rank = way.Rank,
                Mark = new GraphBox(at, side, mark, LowDisc),
                Name = new PressText(way.Text, PressStep.Caption, new GraphBox(x, y, room, PressMeasures.Caption)),
            };
        }

        PressPlan? Word(PressName way)
            => !card.WordFirst || width < 40 || way.Tail is not null || !m.Fits(way.Text, PressStep.Caption, width - 6) ? null
                : new PressPlan { Rank = way.Rank, Name = new PressText(way.Text, PressStep.Caption, new GraphBox(0, y, width, PressMeasures.Caption), Centred: true) };

        var beside = card.Names.BriefFirst.SelectMany(w => new[] { Beside(w, side, LowGap), Beside(w, 0, LowGap), Beside(w, side, 2), Beside(w, 0, 2) });
        var words = card.Names.BriefFirst.Select(Word);

        // The round button stays round at every size, in the middle; [S-21065] armed, a bare glyph leaves the running line under it free.
        return PressPlan.Most([
            .. height < CardForms.Row ? words.Concat(beside) : beside.Concat(words),
            new PressPlan
            {
                Mark = card.Disc
                    ? new GraphBox(Math.Floor((width - LowDisc) / 2), side, LowDisc, LowDisc)
                    : new GraphBox(0, 0, width, card.Runs && height < CardForms.Row ? height - 3 : height),
            },
        ])!;
    }

    /// <summary>Lower than a small card's form, the name too long for a line beside the button: under it where both have the room.</summary>
    private static PressPlan? Small(PressCard card, double width, double height, PressMeasures m)
        => !card.Runs && height >= LowDisc + FamilySpace.S1 + PressMeasures.Caption ? Stack(card, width, height, m, low: true) : null;

    /// <summary>One Body line in the middle of the height; null where no name fits it whole.</summary>
    private static PressPlan? OneLine(PressCard card, double width, double height, PressMeasures m)
    {
        var mark = card.Disc ? LowDisc : FamilyShape.Icon;
        var x = m.Inset + mark + FamilySpace.S2;
        return PressPlan.Most(card.Names.Ways.Select(way => InLine(way, card.Facts, x, width - x - m.Inset, FamilySpace.S4, height, m) is { } line
            ? line with { Mark = new GraphBox(m.Inset, Math.Floor((height - mark) / 2), mark, mark) }
            : null));
    }

    /// <summary>A name in Body from <paramref name="x"/> and, where the room holds both with <paramref name="gap"/> between, the fact at its end; null where the name does not fit it.</summary>
    internal static PressPlan? InLine(PressName way, CardFacts facts, double x, double room, double gap, double height, PressMeasures m)
    {
        ArgumentNullException.ThrowIfNull(way);
        ArgumentNullException.ThrowIfNull(facts);
        var said = m.Width(way.Text, PressStep.Body);
        if (way.Tail is not null || said > room)
        {
            return null;
        }

        var plan = new PressPlan
        {
            Rank = way.Rank,
            Name = new PressText(way.Text, PressStep.Body, new GraphBox(x, Math.Floor((height - PressMeasures.Body) / 2), said, PressMeasures.Body)),
        };
        if (way.Rank > 0 || m.Say(facts, facts.Brief, room - said - gap) is not { } fact)
        {
            return plan;
        }

        var wide = m.Width(fact.Text, PressStep.Caption);
        return plan with
        {
            Rung = fact.Rung,
            Fact = new PressText(fact.Text, PressStep.Caption, new GraphBox(x + room - wide, Math.Floor((height - PressMeasures.Caption) / 2), wide, PressMeasures.Caption)),
        };
    }

    /// <summary>A small card: the glyph over the name in the middle, the only centred form; the name on two lines where it fits no other way, or none; the brief fact under it.</summary>
    private static PressPlan Stack(PressCard card, double width, double height, PressMeasures m, bool low = false)
    {
        var mark = !card.Disc ? FamilyShape.Icon : low || width < StackDisc + FamilySpace.S3 ? LowDisc : StackDisc;
        return Centred(card, mark, FamilySpace.S1, width, height, m, Tile(card, Math.Max(width, CardForms.Narrow), Math.Max(height, TileFrom), m)) is var (plan, y)
            ? plan with { Mark = new GraphBox(Math.Floor((width - mark) / 2), y, mark, mark) }
            : new PressPlan { Mark = new GraphBox(Math.Floor((width - mark) / 2), Math.Max(0, Math.Floor((height - mark) / 2)), mark, mark) };
    }

    /// <summary>The words of a small card under a part <paramref name="tall"/> high, <paramref name="gap"/> between, all centred, and where that part's top is; null where no name fits.</summary>
    /// <param name="tile">The narrowest tile that contains the card: a name or a fact it has no room for is not said here either, so the wider card stays a tile.</param>
    internal static (PressPlan Words, double Top)? Centred(PressCard card, double tall, double gap, double width, double height, PressMeasures m, PressPlan? tile)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(m);
        var room = width - 6;

        // [S-21065] What more than one line of words leaves over and under it: armed, the running line stands there.
        var spare = card.Runs ? 20 : 6;
        IEnumerable<(PressPlan Plan, double Top)?> All()
        {
            foreach (var way in card.Names.Ways.Where(w => w.Rank >= (tile?.Rank ?? 0)))
            {
                foreach (var lines in new[] { 1, 2 })
                {
                    var text = lines == 1 ? m.Fits(way.Text, PressStep.Caption, room) ? way.Text : null : way.Tail is null ? m.Broken(way.Text, room) : null;
                    if (text is null)
                    {
                        continue;
                    }

                    foreach (var with in new[] { true, false })
                    {
                        var under = !with ? null : way.Tail is { } tail ? m.Fits(tail, PressStep.Caption, room) ? (tail, 1, -1) : null
                            : way.Rank == 0 && tile?.Rung is { } from ? m.Say(card.Facts, from, room) : ((string Text, int Lines, int Rung)?)null;
                        if (with ? under is null : way.Tail is not null)
                        {
                            continue;
                        }

                        var between = lines == 2 ? Math.Min(gap, 2) : gap;
                        var count = lines + (with ? 1 : 0);
                        var all = tall + between + (count * PressMeasures.Caption);
                        if (all > height - (count > 1 ? spare : 0))
                        {
                            continue;
                        }

                        var top = Math.Floor((height - all) / 2);
                        var y = top + tall + between;
                        yield return (new PressPlan
                        {
                            Rank = way.Rank,
                            Rung = under is { Rung: >= 0 } said ? said.Rung : null,
                            Name = new PressText(text, PressStep.Caption, new GraphBox(0, y, width, lines * PressMeasures.Caption), Centred: true, Lines: lines),
                            Fact = under is { } fact ? new PressText(fact.Text, PressStep.Caption, new GraphBox(0, y + (lines * PressMeasures.Caption), width, PressMeasures.Caption), Centred: true) : null,
                        }, top);
                    }
                }
            }
        }

        var found = All().ToList();
        var best = PressPlan.Most(found.Select(f => f?.Plan));
        return found.FirstOrDefault(f => ReferenceEquals(f?.Plan, best));
    }

    /// <summary>A tile, everything on its left inset: the glyph, the name, the brief fact under it, each on two lines where the height holds them. The name keeps its place without a fact.</summary>
    private static PressPlan? Tile(PressCard card, double width, double height, PressMeasures m)
    {
        var foot = height - (card.Runs ? FamilySpace.S3 : FamilySpace.S1);
        return Words(card, m.Inset, lines => m.Inset + (lines == 2 && !card.Disc ? TileNameUnderGlyph : TileName), width - (2 * m.Inset), foot, m) is { } words
            ? words with { Mark = Head(card, m.Inset, m.Inset) }
            : null;
    }

    /// <summary>A tile's words from <paramref name="top"/> (by how many lines the name takes) down to <paramref name="foot"/>; null where no name fits.</summary>
    internal static PressPlan? Words(PressCard card, double x, Func<int, double> top, double room, double foot, PressMeasures m)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(top);
        ArgumentNullException.ThrowIfNull(m);
        IEnumerable<PressPlan> All()
        {
            foreach (var way in card.Names.BriefFirst)
            {
                foreach (var lines in new[] { 1, 2 })
                {
                    var text = lines == 1 ? m.Fits(way.Text, PressStep.Caption, room) ? way.Text : null : way.Tail is null ? m.Broken(way.Text, room) : null;
                    var y = top(lines);
                    var under = y + (lines * PressMeasures.Caption);
                    if (text is null || under > foot)
                    {
                        continue;
                    }

                    var plan = new PressPlan { Rank = way.Rank, Name = new PressText(text, PressStep.Caption, new GraphBox(x, y, room, lines * PressMeasures.Caption), Lines: lines) };
                    var left = (int)Math.Floor((foot - under) / PressMeasures.Caption);
                    if (way.Tail is { } tail)
                    {
                        if (left > 0 && m.Fits(tail, PressStep.Caption, room))
                        {
                            yield return plan with { Fact = new PressText(tail, PressStep.Caption, new GraphBox(x, under, room, PressMeasures.Caption)) };
                        }
                    }
                    else if (way.Rank == 0 && left > 0 && m.Say(card.Facts, card.Facts.Brief, room, left) is { } fact)
                    {
                        yield return plan with { Rung = fact.Rung, Fact = new PressText(fact.Text, PressStep.Caption, new GraphBox(x, under, room, fact.Lines * PressMeasures.Caption), Lines: fact.Lines) };
                    }
                    else
                    {
                        yield return plan;
                    }
                }
            }
        }

        return PressPlan.Most(All());
    }

    /// <summary>The glyph at the head of a tile or a line: the button's 32, or a bare glyph centred on the height a button has.</summary>
    private static GraphBox Head(PressCard card, double x, double y)
        => card.Disc ? new GraphBox(x, y, Disc, Disc) : new GraphBox(x, y + ((Disc - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon);

    /// <summary>The 60 high line and its rows, under it or in the right half; null where no name fits it whole.</summary>
    private static PressPlan? Wide(PressCard card, double width, double height, PressMeasures m)
        => Lined(card, Half(card, width, height, m), width, m, card.Disc ? Disc : FamilyShape.Icon) is { } line ? Rows(line, card.Facts, width, height, m) : null;

    /// <summary>The width the 60 high line has: the card's, or its left half's where the rows stand beside it.</summary>
    internal static double Half(PressCard card, double width, double height, PressMeasures m)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(m);
        return width >= CardForms.Wide && card.Facts.Rows.Count > 0 ? CardForms.Halves(width, height, m.Bare).Left.Width : width;
    }

    /// <summary>
    /// The 60 high line in the <paramref name="half"/> of a card: the name, and under it the longest wording of the fact that has a place, or none.
    /// Null where no name fits it whole.
    /// </summary>
    internal static PressPlan? Lined(PressCard card, double half, double width, PressMeasures m, double mark = 0, double end = 0, double endHeight = 0)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(m);
        var room = TopLine.Room(half, m.Inset + (mark > 0 ? mark + FamilySpace.S2 : 0), end, m.Bare);
        PressPlan? Of(PressName way)
        {
            if (!m.Fits(way.Text, PressStep.Body, room) || (way.Tail is { } tail && !m.Fits(tail, PressStep.Caption, room)))
            {
                return null;
            }

            // Under a tile's width the brief wordings alone, as the tile says those: a higher card would say less.
            var fact = way.Rank == 0 && way.Tail is null ? m.Say(card.Facts, width < TileEnd ? card.Facts.Brief : 0, room) : null;
            var under = way.Tail ?? fact?.Text;
            var frame = TopLine.Of(half, mark, FamilySpace.S2, under is not null, end, endHeight, m.Bare);
            return new PressPlan
            {
                Rank = way.Rank,
                Rung = fact?.Rung,
                Mark = mark > 0 ? frame.Mark : null,
                Name = new PressText(way.Text, PressStep.Body, frame.Name),
                Fact = under is null ? null : new PressText(under, PressStep.Caption, frame.Context),
            };
        }

        return PressPlan.Most(card.Names.Ways.Select(Of));
    }

    private static int Fit(int rows, double width, double height)
        => FactRows.Count(rows, width >= CardForms.Wide ? height - (2 * CardForms.HalfTop) : height - CardForms.Head - RowRoom);

    /// <summary>[S-21052] The rows a card has room for, whole ones only: under the line, or beside it from 600 on. A row the longest wording says already is left out where that one stands, or the line says the brief one.</summary>
    internal static PressPlan Rows(PressPlan plan, CardFacts facts, double width, double height, PressMeasures m)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(m);
        var said = plan.Rung == 0 && facts.Brief > 0;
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
