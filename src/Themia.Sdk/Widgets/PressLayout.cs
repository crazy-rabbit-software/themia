using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21051] The one arrangement of a quick toggle's Round style and of a power button: the glyph (in its round button, or bare),
/// the name, one fact, rows of facts. This file alone says what stands where at which size. The glyph is 16 and the steps are
/// the family's at every size; a larger card adds facts and never makes one larger, and what is left stays empty at the foot. The width and the
/// height pick the form and its alignment, never the name ([S-21067]); inside it the words that say the most are taken (<see cref="PressPlan.Most"/>);
/// a fact stands only with a name that says all of it. Pure.
/// </summary>
public static class PressLayout
{
    /// <summary>The round button on a line and in a tile, in a small card, and in a low one.</summary>
    public const double Disc = 32, SmallDisc = 28, LowDisc = 20;

    /// <summary>The least between a small card's edge and anything on it.</summary>
    internal const double Edge = FamilySpace.S1;

    /// <summary>The tile's name, from its inset: under the button's 32, 8 between; under the glyph itself where a bare one has two lines of name, or no room for that.</summary>
    private const double TileName = 40, TileNameUnderGlyph = 32;

    /// <summary>Between a mark and its name on a low card under a tile's width; a bare glyph's is 2 where the name has no room otherwise.</summary>
    private const double LowGap = 6, LeastGap = 2;

    /// <summary>The room under a line for its first row: the row and 4 over the foot.</summary>
    private const double RowRoom = FamilySpace.S1;

    /// <summary>The glyph in <paramref name="mark"/>: the icon's size, smaller with a button under the low one or a bare glyph's box under its own.</summary>
    public static double Glyph(GraphBox mark, bool disc)
    {
        var whole = disc ? LowDisc : FamilyShape.Icon;
        return FamilyShape.Icon * Math.Min(whole, Math.Min(mark.Width, mark.Height)) / whole;
    }

    /// <summary>The width a tile ends at, and the height the whole tile begins at.</summary>
    internal static double TileEnd => CardForms.Of(BlockReach.Tile.Under);

    internal static double TileFrom => CardForms.Of(BlockReach.Tile.From);

    public static PressPlan Of(PressCard card, double width, double height, PressMeasures m)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(m);

        // Whether the name has room under the mark; armed, the running line is there too.
        var over = height >= (card.Runs ? CardForms.Head : LowDisc + FamilySpace.S1 + PressMeasures.Caption + (2 * Edge));
        var plan = !over ? Low(card, width, height, m)
            : width < TileEnd ? width < CardForms.Narrow ? Small(card, width, height, m) : Tile(card, width, height, m)
            : height < CardForms.Head ? PressPlan.Most([Low(card, width, height, m), Tile(card, width, height, m)])!
            : LineOrTile(card, LineRoom(Half(card, width, height, m), Disc, 0, m), () => Wide(card, width, height, m), () => Tile(card, width, height, m), m)!;

        // [S-21065] A low card has no room for a word and a line under it.
        return card.Runs && (height >= CardForms.Row || plan.Name is null) ? plan with { Run = RunningLine.Box(width, height, m.Bare) } : plan;
    }

    /// <summary>[S-21044] Whether a card this large has a place for a fact at all: what a fact says is read only then.</summary>
    public static bool HasFacts(double width, double height) => CardForms.For(width, height, BlockReach.Tile) != CardForm.Strip && width >= CardForms.Head;

    /// <summary>[S-21052] Whether a card this large has room for a row: what a row says is read only then.</summary>
    public static bool HasRows(double width, double height)
        => CardForms.For(width, height, BlockReach.Tile) is CardForm.Head or CardForm.Halves && Fit(1, width >= CardForms.Wide, height) > 0;

    /// <summary>
    /// [S-21067] A mark and the name on one line: a card too low to have them one over the other, from a tile's width on under 60. From 100 wide at the left inset, under it one object in the middle
    /// (a round button's as wide as the longest toggle's label makes it), and a button that no size of label fits beside alone in the middle.
    /// </summary>
    private static PressPlan Low(PressCard card, double width, double height, PressMeasures m)
    {
        var (left, line) = (width >= CardForms.Narrow, width >= TileEnd);
        var mark = card.Disc ? Math.Floor(Math.Min(LowDisc, Math.Min(width, height))) : Math.Min(FamilyShape.Icon, Math.Floor(height));
        var y = Math.Floor((height - PressMeasures.Caption) / 2);
        var end = line ? m.Inset : Edge;
        GraphBox Mark(double x) => new(x, Math.Floor((height - mark) / 2), mark, mark);

        if (card.Disc)
        {
            return Button();
        }

        PressPlan? Beside(PressName way, double gap, PressStep step)
        {
            var from = left ? m.Inset : Edge;
            var (x, said) = (from + mark + gap, m.Width(way.Text, step));
            var room = width - x - end;
            if (way.Tail is not null || said > room)
            {
                return null;
            }

            var move = left ? 0 : Math.Floor((room - said) / 2);
            return new PressPlan
            {
                Rank = way.Rank,
                Mark = Mark(from + move),
                Name = new PressText(way.Text, step, new GraphBox(x + move, y, move > 0 ? Math.Ceiling(said) : room, PressMeasures.Caption)),
            };
        }

        // [S-21068] A round button: the box and every toggle's label say whether there is one, how large, and where the two stand.
        PressPlan Button()
        {
            var gap = line ? FamilySpace.S2 : left ? LowGap : FamilySpace.S1;
            var room = width - (left ? m.Inset : Edge) - mark - gap - end;
            if (StepIn(card, room, 1, m) is not { } step)
            {
                return new PressPlan { Mark = Mark(Math.Floor((width - mark) / 2)) };
            }

            if (line && height >= CardForms.Row && WholeIn(card, PressStep.Body, room, m)
                && PressPlan.Most(card.Names.Ways.Select(w => InLine(w, card.Facts, m.Inset + mark + gap, room, FamilySpace.S4, height, m))) is { } body)
            {
                return body with { Mark = Mark(m.Inset) };
            }

            var way = Label(card.Names, room, step, m);
            var held = Math.Ceiling(card.Peers.Max(p => m.Width(Label(p, room, step, m).Text, step)));
            var from = left ? m.Inset : Math.Floor((width - mark - gap - held) / 2);
            return new PressPlan
            {
                Rank = way.Rank,
                Mark = Mark(from),
                Name = new PressText(way.Text, step, new GraphBox(from + mark + gap, y, left ? room : held, PressMeasures.Caption)),
            };
        }

        PressPlan? Word(PressName way)
        {
            var (x, room) = left ? (m.Inset, width - m.Inset - end) : (0, width - (2 * Edge));
            return !card.WordFirst || width < 40 || way.Tail is not null || !m.Fits(way.Text, PressStep.Caption, room) ? null
                : new PressPlan { Rank = way.Rank, Name = new PressText(way.Text, PressStep.Caption, new GraphBox(x, y, left ? room : width, PressMeasures.Caption), Centred: !left) };
        }

        var ways = card.Names.BriefFirst.ToList();
        double[] gaps = [line ? FamilySpace.S2 : LowGap, LeastGap];
        var beside = ways.SelectMany(w => gaps.Select(g => Beside(w, g, PressStep.Caption)));
        var words = ways.Select(Word);
        var body = line && height >= CardForms.Row
            ? card.Names.Ways.Select(w => InLine(w, card.Facts, m.Inset + mark + FamilySpace.S2, width - (2 * m.Inset) - mark - FamilySpace.S2, FamilySpace.S4, height, m) is { } said ? said with { Mark = Mark(m.Inset) } : null)
            : [];
        return PressPlan.Most([.. body, .. !left && height < CardForms.Row ? words.Concat(beside) : beside.Concat(words)])
            ?? (width < CardForms.Head ? null : ways.Select(w => Beside(w, LeastGap, PressStep.Least)).FirstOrDefault(p => p is not null))
            ?? new PressPlan
            {
                // [S-21065] Armed, a bare glyph leaves the running line under it free.
                Mark = left ? Mark(m.Inset)
                    : new GraphBox(0, 0, width, card.Runs && height < CardForms.Row ? height - 3 : height),
            };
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

    /// <summary>[S-21067] Under 100 wide: one object in the middle, the mark over the words.</summary>
    private static PressPlan Small(PressCard card, double width, double height, PressMeasures m)
    {
        var mark = Mark(card, width, height);
        var (words, top) = Over(card, mark, FamilySpace.S1, width, height, m);
        return words with { Mark = new GraphBox(Math.Floor((width - mark) / 2), top, mark, mark) };
    }

    /// <summary>A small card's mark, by the box alone.</summary>
    private static double Mark(PressCard card, double width, double height)
        => !card.Disc ? FamilyShape.Icon
            : width >= SmallDisc + (2 * Edge) && height >= SmallDisc + FamilySpace.S1 + PressMeasures.Caption + (2 * Edge) ? SmallDisc
            : Math.Floor(Math.Min(LowDisc, Math.Min(width, height)));

    /// <summary>
    /// [S-21067] The words under a part <paramref name="tall"/> high, <paramref name="gap"/> between, and where that part's top is: under 100 wide in
    /// the middle, from there on at the left inset. A round button's or a switch's place follows from the box alone (<paramref name="steady"/>), whatever the name;
    /// a bare glyph and its words are centred on the height as one. Without a name that fits, the plan is empty.
    /// </summary>
    internal static (PressPlan Words, double Top) Over(PressCard card, double tall, double gap, double width, double height, PressMeasures m, bool steady = false)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(m);
        steady |= card.Disc;
        var left = width >= CardForms.Narrow;

        // No more than the narrowest tile holds, so a wider card never says less.
        var (x, room) = left ? (m.Inset, width - (2 * m.Inset)) : (0, Math.Min(width - (2 * Edge), CardForms.Narrow - (2 * m.Inset)));

        // [S-21065] What the words leave over and under them: armed, the running line stands there.
        var fits = (int)Math.Floor((height - (card.Runs ? 20 : 2 * Edge) - tall - gap) / PressMeasures.Caption);
        var kept = Math.Min(2, fits);
        var none = Math.Max(0, Math.Floor((height - tall) / 2));
        if (kept <= 0 || width < 2 * LowDisc)
        {
            return (new PressPlan(), none);
        }

        var stands = Math.Floor((height - tall - gap - (kept * PressMeasures.Caption)) / 2);

        // A third line from the height on at which a tile holds it.
        var most = !steady ? fits
            : height < FamilySpace.Inset + TileName + (3 * PressMeasures.Caption) + Edge ? kept
            : (int)Math.Floor((height - Edge - stands - tall - gap) / PressMeasures.Caption);
        if (Said(card, room, most, 1, m) is not { } said)
        {
            return (new PressPlan(), none);
        }

        var between = said.Name.Lines == 2 && !steady ? Math.Min(gap, LeastGap) : gap;
        var top = steady ? stands : Math.Floor((height - tall - between - (said.Lines * PressMeasures.Caption)) / 2);
        return (Write(said, x, left ? room : width, top + tall + between, !left), top);
    }

    /// <summary>What a stack of words says: a name on one line or two, and what stands under it.</summary>
    private readonly record struct PressWords(PressName Way, (string Text, PressStep Step, int Lines) Name, (string Text, int Lines, int? Rung)? Under)
    {
        public int Lines => Name.Lines + (Under?.Lines ?? 0);
    }

    /// <summary>
    /// The words that say the most in <paramref name="room"/> on up to <paramref name="lines"/> lines, a fact on up to <paramref name="factLines"/> of them:
    /// each way to say the name in Caption, whole or on two lines; in a box where a label stands in the least form ([S-21068]) the same words in it, and what does not fit in Caption at all on one line. Null: a box without a label.
    /// </summary>
    private static PressWords? Said(PressCard card, double room, int lines, int factLines, PressMeasures m)
    {
        if (StepIn(card, room, lines, m) is not { } step)
        {
            return null;
        }

        IEnumerable<PressWords> All()
        {
            foreach (var way in card.Names.BriefFirst)
            {
                foreach (var tall in new[] { 1, 2 })
                {
                    var text = tall == 1 ? m.Fits(way.Text, PressStep.Caption, room) ? way.Text : null : way.Tail is null ? m.Broken(way.Text, room) : null;
                    var left = lines - tall;
                    if (text is null || left < 0)
                    {
                        continue;
                    }

                    var said = new PressWords(way, (text, PressStep.Caption, tall), null);
                    if (way.Tail is { } tail)
                    {
                        if (left > 0 && m.Fits(tail, PressStep.Caption, room))
                        {
                            yield return said with { Under = (tail, 1, null) };
                        }
                    }
                    else
                    {
                        yield return way.Rank == 0 && left > 0 && m.Say(card.Facts, card.Facts.Brief, room, Math.Min(left, factLines)) is { } fact ? said with { Under = fact } : said;
                    }
                }
            }
        }

        PressWords? best = null;
        foreach (var said in All())
        {
            if (best is not { } known || Says(said).CompareTo(Says(known)) > 0)
            {
                best = said;
            }
        }

        if (step == PressStep.Caption)
        {
            return best;
        }

        if (best is { } whole)
        {
            return whole with { Name = whole.Name with { Step = step } };
        }

        var label = Label(card.Names, room, step, m);
        return new PressWords(label, (label.Text, step, 1), null);
    }

    /// <summary>
    /// [S-21068] The step a label is written in where it has <paramref name="room"/> and up to <paramref name="lines"/> lines: the held sample is every
    /// label the kind can have (<see cref="PressCard.Peers"/>), so all of them are in Caption, or all in the least form, or there is none.
    /// </summary>
    internal static PressStep? StepIn(PressCard card, double room, int lines, PressMeasures m)
    {
        var held = m.Held(card.Peers);
        return lines <= 0 ? null
            : room >= (lines > 1 ? held.TwoLines : held.Line) ? PressStep.Caption
            : room >= held.Least ? PressStep.Least
            : null;
    }

    /// <summary>[S-21068] Whether every label the kind can have stands whole on one line of <paramref name="step"/> in <paramref name="room"/>.</summary>
    internal static bool WholeIn(PressCard card, PressStep step, double room, PressMeasures m)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(m);
        return room >= (step == PressStep.Body ? m.Held(card.Peers).Body : m.Held(card.Peers).Whole);
    }

    /// <summary>What a label says on one line: the first way that fits in Caption, in the least form too (so a larger box says no less), else the first that fits <paramref name="step"/>.</summary>
    private static PressName Label(PressNames names, double room, PressStep step, PressMeasures m)
    {
        var ways = names.BriefFirst.Where(w => w.Tail is null).ToList();
        return ways.FirstOrDefault(w => m.Fits(w.Text, PressStep.Caption, room)) ?? ways.First(w => m.Fits(w.Text, step, room));
    }

    private static (int Name, bool Fact, int Wording) Says(PressWords said) => (-said.Way.Rank, said.Under is not null, -(said.Under?.Rung ?? 0));

    private static PressPlan Write(PressWords said, double x, double room, double y, bool centred)
    {
        var name = new GraphBox(x, y, room, said.Name.Lines * PressMeasures.Caption);
        return new PressPlan
        {
            Rank = said.Way.Rank,
            Rung = said.Under?.Rung,
            Name = new PressText(said.Name.Text, said.Name.Step, name, centred, said.Name.Lines),
            Fact = said.Under is { } under ? new PressText(under.Text, said.Name.Step, new GraphBox(x, name.Y + name.Height, room, under.Lines * PressMeasures.Caption), centred, under.Lines) : null,
        };
    }

    /// <summary>A tile, everything on its left inset: the glyph, the name, the brief fact under it, each on two lines where the height holds them. Lower than the whole tile the small card's lines, at the inset.</summary>
    private static PressPlan Tile(PressCard card, double width, double height, PressMeasures m)
    {
        // A bare glyph's tile begins where it holds a name on two lines and a fact.
        if (height < (card.Disc ? TileFrom : CardForms.Narrow))
        {
            var mark = Mark(card, width, height);
            var (words, top) = Over(card, mark, FamilySpace.S1, width, height, m);
            return words with { Mark = new GraphBox(words.Name is null ? Math.Floor((width - mark) / 2) : m.Inset, top, mark, mark) };
        }

        var foot = height - (card.Runs ? FamilySpace.S3 : FamilySpace.S1);
        var room = foot - m.Inset - TileName;
        var close = !card.Disc && room < 2 * PressMeasures.Caption;
        var said = Under(card, m.Inset, lines => m.Inset + ((lines == 2 || close) && !card.Disc ? TileNameUnderGlyph : TileName), width - (2 * m.Inset), foot, m);
        return said is not null ? said with { Mark = Head(card, m.Inset, m.Inset) }
            : new PressPlan { Mark = Head(card, Math.Floor((width - Disc) / 2), Math.Floor((height - Disc) / 2)) };
    }

    /// <summary>A tile's words from <paramref name="top"/> (by how many lines the name takes) down to <paramref name="foot"/>; null where no name fits.</summary>
    internal static PressPlan? Under(PressCard card, double x, Func<int, double> top, double room, double foot, PressMeasures m)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(top);
        ArgumentNullException.ThrowIfNull(m);
        PressPlan? From(int tall)
            => Said(card, room, (int)Math.Floor((foot - top(tall)) / PressMeasures.Caption), 2, m) is { } said && (said.Name.Lines == tall || top(1) == top(2)) ? Write(said, x, room, top(said.Name.Lines), false) : null;
        return PressPlan.Most([From(1), From(2)]);
    }

    /// <summary>The glyph at the head of a tile or a line: the button's 32, or a bare glyph centred on the height a button has.</summary>
    private static GraphBox Head(PressCard card, double x, double y)
        => card.Disc ? new GraphBox(x, y, Disc, Disc) : new GraphBox(x, y + ((Disc - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon);

    /// <summary>
    /// [S-21068] The 60 high line or the tile: whichever says more, and for a kind with several labels the line from the box on that holds every one of
    /// them whole beside its button, so all of them change over at one width.
    /// </summary>
    internal static PressPlan? LineOrTile(PressCard card, double room, Func<PressPlan?> line, Func<PressPlan?> tile, PressMeasures m)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(tile);
        return card.Peers.Count == 1 ? PressPlan.Most([line(), tile()])
            : WholeIn(card, PressStep.Caption, room, m) ? line() ?? tile()
            : tile();
    }

    /// <summary>What a 60 high line leaves its words, beside a mark and what stands at its end.</summary>
    internal static double LineRoom(double half, double mark, double end, PressMeasures m)
    {
        ArgumentNullException.ThrowIfNull(m);
        return TopLine.Room(half, m.Inset + (mark > 0 ? mark + FamilySpace.S2 : 0), end, m.Bare);
    }

    /// <summary>The 60 high line and its rows, under it or in the right half; null where no name fits it whole.</summary>
    private static PressPlan? Wide(PressCard card, double width, double height, PressMeasures m)
        => Lined(card, Half(card, width, height, m), m, card.Disc ? Disc : FamilyShape.Icon) is { } line ? Rows(line, card.Facts, width, height, m) : null;

    /// <summary>The width the 60 high line has: the card's, or its left half's where the rows stand beside it.</summary>
    internal static double Half(PressCard card, double width, double height, PressMeasures m)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(m);
        return card.Facts.Rows.Count > 0 && InHalves(card.Facts, width, m) ? CardForms.Halves(width, height, m.Bare).Left.Width : width;
    }

    /// <summary>
    /// The 60 high line in the <paramref name="half"/> of a card: the name, and under it the longest wording of the fact that has a place, or none.
    /// A name too long for Body stands in Caption, on two lines where it needs them. Null where none fits whole.
    /// </summary>
    internal static PressPlan? Lined(PressCard card, double half, PressMeasures m, double mark = 0, double end = 0, double endHeight = 0)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(m);
        var room = LineRoom(half, mark, end, m);

        // One step for every label the kind can have; a card that is its only one says as much as it can in either.
        PressStep? one = card.Peers.Count == 1 ? null : WholeIn(card, PressStep.Body, room, m) ? PressStep.Body : StepIn(card, room, 2, m);
        if (card.Peers.Count > 1 && one is null)
        {
            return null;
        }

        var least = one == PressStep.Least;
        IEnumerable<PressPlan> Of(PressName way)
        {
            if (way.Tail is { } tail && !m.Fits(tail, PressStep.Caption, room))
            {
                yield break;
            }

            foreach (var (text, step, lines) in new[] { (way.Text, PressStep.Body, 1), (way.Text, PressStep.Caption, 1), (way.Tail is null ? m.Broken(way.Text, room) : null, PressStep.Caption, 2) })
            {
                if (text is null || (lines == 1 && !m.Fits(text, step, room)) || (one is not null && (step == PressStep.Body) != (one == PressStep.Body)))
                {
                    continue;
                }

                // [S-21065] Armed, a third line would lie on the running line at the foot.
                var fact = way.Rank == 0 && way.Tail is null && !(card.Runs && lines == 2) ? m.Say(card.Facts, 0, room) : null;
                var under = way.Tail ?? fact?.Text;
                var frame = TopLine.Of(half, mark, FamilySpace.S2, under is not null, end, endHeight, m.Bare);
                var tall = lines * (step == PressStep.Body ? PressMeasures.Body : PressMeasures.Caption);
                var top = CardForms.Middle(CardForms.Head, tall + (under is null ? 0 : PressMeasures.Caption));
                yield return new PressPlan
                {
                    Rank = way.Rank,
                    Rung = fact?.Rung,
                    Mark = mark > 0 ? frame.Mark : null,
                    Name = new PressText(text, least ? PressStep.Least : step, frame.Name with { Y = top, Height = tall }, Lines: lines),
                    Fact = under is null ? null : new PressText(under, least ? PressStep.Least : PressStep.Caption, frame.Name with { Y = top + tall, Height = PressMeasures.Caption }),
                };
            }
        }

        if (PressPlan.Most(card.Names.Ways.SelectMany(Of)) is { } plan)
        {
            return plan;
        }

        if (!least)
        {
            return null;
        }

        var label = Label(card.Names, room, PressStep.Least, m);
        var alone = TopLine.Of(half, mark, FamilySpace.S2, false, end, endHeight, m.Bare);
        return new PressPlan
        {
            Rank = label.Rank,
            Mark = mark > 0 ? alone.Mark : null,
            Name = new PressText(label.Text, PressStep.Least, alone.Name with { Y = CardForms.Middle(CardForms.Head, PressMeasures.Caption), Height = PressMeasures.Caption }),
        };
    }

    /// <summary>[S-21069] Whether the rows stand in the right half: from 600 wide on, where every row says there what it would in the whole width.</summary>
    private static bool InHalves(CardFacts facts, double width, PressMeasures m)
    {
        if (width < CardForms.Wide)
        {
            return false;
        }

        var half = CardForms.Halves(width, 0, m.Bare).Right.Width;
        return facts.Rows.All(r => Stands(r, half, m) == Stands(r, width, m));
    }

    private static int Fit(int rows, bool halves, double height)
        => FactRows.Count(rows, halves ? height - (2 * CardForms.HalfTop) : height - CardForms.Head - RowRoom);

    /// <summary>[S-21052] The rows a card has room for, whole ones only: under the line, or beside it from 600 on. A row the longest wording says already is left out where that one stands, or the line says the brief one.</summary>
    internal static PressPlan Rows(PressPlan plan, CardFacts facts, double width, double height, PressMeasures m)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(m);
        var said = plan.Rung == 0 && facts.Brief > 0;
        IReadOnlyList<FactRow> rows = said ? [.. facts.Rows.Skip(facts.Said)] : facts.Rows;
        var halves = InHalves(facts, width, m);
        var fit = Fit(rows.Count, halves, height);
        if (fit <= 0)
        {
            return plan;
        }

        var tall = fit * CardForms.Row;
        var right = CardForms.Halves(width, height, m.Bare).Right;
        return plan with
        {
            Fact = said && facts.RowsSay ? plan.Fact! with { Text = facts.Short } : plan.Fact,
            RowsShown = [.. rows.Take(fit).Select(r => Settled(r, halves ? right.Width : width, m))],
            Rows = halves ? new GraphBox(right.X, CardForms.HalfTop, right.Width, tall) : new GraphBox(0, CardForms.Head, width, tall),
        };
    }

    /// <summary>
    /// [S-21069] A row with shorter ways to say its label, on the one that stands: the value is said shorter before the label is, so a wider card
    /// never says a shorter one of either.
    /// </summary>
    private static FactRow Settled(FactRow row, double width, PressMeasures m)
        => row.Shorter.Count == 0 || row.Values.Count == 0 ? row
            : Stands(row, width, m) is var (name, value) ? row with { Name = row.Names[name], Values = [row.Values[value]], Shorter = [] } : row;

    /// <summary>Which of a row's labels and values stand in <paramref name="width"/>, 0 the whole one.</summary>
    private static (int Name, int Value) Stands(FactRow row, double width, PressMeasures m)
    {
        double Wide(string text) => m.Width(text, PressStep.Body);
        if (row.Shorter.Count == 0 || row.Values.Count == 0)
        {
            var drawn = FactRows.Of(row, width, [.. row.Names.Select(Wide)], [.. row.Values.Select(v => Wide(v.Text))], bare: m.Bare);
            return (drawn.Named, drawn.Said);
        }

        bool Fits(int name, int value) => FactRows.Of(row, width, Wide(row.Names[name]), [Wide(row.Values[value].Text)], bare: m.Bare).Name.Width >= Wide(row.Names[name]);
        var (names, last) = (row.Names.Count, row.Values.Count - 1);
        return Enumerable.Range(0, last + 1).Select(v => (Name: 0, Value: v)).Concat(Enumerable.Range(1, names - 1).Select(n => (Name: n, Value: last)))
            .Cast<(int Name, int Value)?>().FirstOrDefault(w => Fits(w!.Value.Name, w.Value.Value)) ?? (names - 1, last);
    }
}
