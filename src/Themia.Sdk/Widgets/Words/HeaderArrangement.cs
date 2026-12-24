using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-21300] What a header says: its title, the glyph before it (empty: none), the place it names and its caption (empty: none).</summary>
public sealed record HeaderWords(string Title, string Glyph = "", string Place = "", string Caption = "")
{
    /// <summary>On no card: no inset to its edges, no hairline.</summary>
    public bool Bare { get; init; }

    /// <summary>[S-21304] Where the title, with its glyph, and the lines under it stand across the box; the lists' bar begins at its start always.</summary>
    public ContentAlign Align { get; init; } = ContentAlign.Left;

    /// <summary>No title of the person's yet: the word for one, quiet.</summary>
    public bool Untitled { get; init; }
}

/// <summary>
/// [S-21300]..[S-21303] The header in a box. Three cells high it is the lists' title bar (<see cref="WordPlan.Bar"/>: the head base
/// draws it); lower and higher it is a heading on a step the height states (<see cref="Caps"/>), one step down until the title stands whole. Pure.
/// </summary>
public static class HeaderArrangement
{
    /// <summary>[S-21300] The title's largest step in a box under a height; from the last on it wraps to two lines.</summary>
    public static IReadOnlyList<(double Under, double Size)> Caps { get; } = [(BarFrom, 12), (HeadingFrom, 14), (Block, 20), (double.PositiveInfinity, 28)];

    /// <summary>
    /// [S-21300] The heights that take the bar's form and the heading's. A card drawn at a scale has its height divided by it: 28.6 is still
    /// the bar of three cells and 38.1 still the heading of four, so one step of the scale's slider turns neither into the other.
    /// </summary>
    public const double BarFrom = 24, HeadingFrom = 36;

    /// <summary>[S-21300] The lists' bar's height and the heading's when new, and where what goes with the title moves under it and the title may wrap.</summary>
    public const double Bar = 30, Heading = 40, Stacked = 60, Block = 100;

    /// <summary>[S-21302] The narrowest box that draws the glyph beside the title, however long that is.</summary>
    public const double Glyphed = 130;

    /// <summary>[S-21300] The narrowest lists' bar: it shrinks its type in a narrower box.</summary>
    public const double BarLeast = 100;

    public static WordPlan Arrange(HeaderWords words, double width, double height, WordMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(measure);
        if (words.Title.Length == 0 || !(width > 0) || !(height > 0))
        {
            return WordPlan.Empty;
        }

        var (w, h) = (WordRules.Cells(width), WordRules.Cells(height));
        return WordRules.Fitted(w, words.Bare, measure, In);

        WordPlan In(double x)
        {
            var room = new Room(words, w, h, Math.Floor(height + 0.01), x, measure);
            return w <= 40 || (w < Stacked && room.Splits) ? room.Least()
                : h < Stacked ? room.Line()
                : h < Block || w < Block ? room.Middled()
                : room.Topped();
        }
    }

    private sealed record Room(HeaderWords Words, double W, double H, double Foot, double X, WordMeasure Measure)
    {
        private double Inner => Math.Max(1, W - (2 * X));

        private WordTone Tone => Words.Untitled ? WordTone.Tertiary : WordTone.Primary;

        private double Lead => Words.Glyph.Length > 0 && W >= Glyphed ? FamilyShape.Icon + FamilySpace.GlyphGap : 0;

        /// <summary>
        /// [S-21302] The title's width: after its glyph, and under the glyph's first width no more than the title has there, so the glyph's
        /// coming takes no word and no step of it.
        /// </summary>
        private double Wide => Math.Max(1, Words.Glyph.Length == 0 || W >= Glyphed ? Inner - Lead
            : Math.Min(Inner, Glyphed - (Words.Bare ? 0 : 2 * WordRules.Sides(Glyphed)[^1]) - FamilyShape.Icon - FamilySpace.GlyphGap));

        /// <summary>A word of the title is wider than the box at the smallest step.</summary>
        public bool Splits => Measure(Words.Title, Strong(12), Wide).Broken;

        private double Middle(double tall) => Math.Round((H - tall) / 2);

        private static TypeStep Strong(double size) => WordRules.Step(size, true);

        private static TypeStep Quiet(double size) => WordRules.Step(size, false);

        /// <summary>The title in <paramref name="lines"/> lines of the room after its glyph, the two at the alignment as one.</summary>
        private WordPart Title(string text, TypeStep step, double y, double room, int lines = 1)
        {
            var wide = Words.Align == ContentAlign.Left ? room : Math.Min(room, lines == 1 ? Measure.Wide(text, step) : Math.Ceiling(Measure(text, step, room).Width));
            var shift = Words.Align switch { ContentAlign.Center => Math.Floor((room - wide) / 2), ContentAlign.Right => room - wide, _ => 0 };
            return new WordPart("title", text, step, Tone, X + Lead + shift, y, Math.Max(1, wide), lines * step.LineHeight) { Lines = lines, Align = Words.Align };
        }

        private WordGlyph? Glyph(WordPart title, double tall)
            => Lead > 0 && WordRules.Glyph(FamilyShape.Icon, W, H) is var size ? new WordGlyph(Words.Glyph, size, title.X - Lead, Math.Round(title.Y + ((tall - size) / 2))) : null;

        /// <summary>[S-21303] The least box: the title whole, else its glyph, else its first letter.</summary>
        public WordPlan Least()
        {
            var step = Strong(12);
            var whole = Measure.Wide(Words.Title, step) <= W - (2 * FamilySpace.LeastInset);
            if (!whole && Words.Glyph.Length > 0)
            {
                var glyph = WordRules.Glyph(FamilyShape.Icon, W, H);
                return new WordPlan([]) { Glyph = new WordGlyph(Words.Glyph, glyph, Math.Round((W - glyph) / 2), Middle(glyph)), LeftOut = true };
            }

            var text = whole ? Words.Title : WordRules.FirstWords(Words.Title, step, 0, Measure);
            return new WordPlan([new WordPart("title", text, step, Tone, 0, Middle(step.LineHeight), W, step.LineHeight) { Align = ContentAlign.Center }])
            {
                LeftOut = !whole || Words.Place.Length > 0 || Words.Caption.Length > 0,
            };
        }

        /// <summary>[S-21300] [S-21301] One line: the title, and one fact at the right end where it stands whole.</summary>
        public WordPlan Line()
        {
            var side = Quiet(12);
            var fact = Words.Place.Length > 0 ? Words.Place : Words.Caption;
            var wide = fact.Length > 0 ? Measure.Wide(fact, side) : 0;
            bool Ends(double size) => fact.Length > 0 && wide <= Wide - Measure.Wide(Words.Title, Strong(size)) - FamilySpace.ColumnGap;

            // The large step only with the title and its fact whole beside each other; the small one leaves the fact out where the next would.
            var cap = Caps.First(c => H < c.Under).Size;
            var size = cap >= 20 && (Measure.Wide(Words.Title, Strong(20)) > Wide || (fact.Length > 0 && !Ends(20))) ? 14 : cap;

            // Too long for one line: the small step, from the heading's height in two lines, so a low box never says more than a higher one.
            var narrow = Measure.Wide(Words.Title, Strong(size)) > Wide;
            size = narrow ? 12 : size;
            var step = Strong(size);
            var (text, lines) = H >= HeadingFrom ? Wrapped(step, 0) : (WordRules.OneLine(Words.Title, step, Wide, Measure), 1);
            var ends = Ends(Math.Max(14, size));
            var y = Middle(lines * step.LineHeight);
            var room = Wide - (ends ? wide + FamilySpace.ColumnGap : 0);
            List<WordPart> parts = [Title(text, step, y, Math.Max(1, room), lines)];
            if (ends)
            {
                parts.Add(new WordPart("fact", fact, side, WordTone.Secondary, W - X - wide, y + WordRules.OnBaseline(size, 12), wide, side.LineHeight));
            }

            return new WordPlan(parts)
            {
                Glyph = Glyph(parts[0], step.LineHeight),
                // The lists' bar draws no smaller type and stands at its own height: a title it would cut, a narrow box, and a scaled card
                // whose three cells are a little more or less than the bar, keep its place and hairline here.
                Bar = InBar && Math.Abs(H - HeaderArrangement.Bar) < 1 && !narrow && W >= BarLeast,
                Rule = InBar && !Words.Bare ? new WordRule(X, Foot - FamilyShape.Hairline, W - (2 * X)) : null,
                LeftOut = text != Words.Title || (lines == 1 && narrow && Measure.Wide(text, step) > Wide) || (fact.Length > 0 && !ends) || (Words.Place.Length > 0 && Words.Caption.Length > 0),
            };
        }

        private bool InBar => H >= BarFrom && H < HeadingFrom;

        /// <summary>[S-21301] A middling or narrow box: the title and one line under it, in the middle.</summary>
        public WordPlan Middled()
        {
            var size = Array.Find([20.0, 14, 12], s => Measure.Wide(Words.Title, Strong(s)) <= Wide);
            size = size == 0 ? 12 : size;
            var (step, side) = (Strong(size), Quiet(12));
            var both = Words.Place.Length > 0 && Words.Caption.Length > 0 ? $"{Words.Place} · {Words.Caption}" : Words.Place + Words.Caption;
            var under = new[] { both, Words.Place.Length > 0 ? Words.Place : Words.Caption }.FirstOrDefault(s => s.Length > 0 && Measure.Wide(s, side) <= Inner);
            if (under is not null && (Measure(Words.Title, step, Wide).Broken || Wrapped(step, side.LineHeight).Text != Words.Title))
            {
                // The title's own words first.
                under = null;
            }

            var (text, lines) = Wrapped(step, under is null ? 0 : side.LineHeight);
            var tall = lines * step.LineHeight;
            var y = Middle(tall + (under is null ? 0 : side.LineHeight));
            List<WordPart> parts = [Title(text, step, y, Wide, lines)];
            if (under is not null)
            {
                parts.Add(new WordPart("fact", under, side, WordTone.Secondary, X, y + tall, Inner, side.LineHeight) { Align = Words.Align });
            }

            return new WordPlan(parts)
            {
                Glyph = Glyph(parts[0], step.LineHeight),
                LeftOut = (under ?? string.Empty) != both || text != Words.Title || (lines == 1 && Measure.Wide(text, step) > Wide),
            };
        }

        /// <summary>[S-21300] The title in the lines it takes over a line <paramref name="under"/> it, cut after a word where the height holds fewer.</summary>
        private (string Text, int Lines) Wrapped(TypeStep step, double under)
        {
            var most = Math.Max(1, (int)Math.Floor((H - (2 * (H < Stacked ? FamilySpace.S1 : H < Block ? FamilySpace.S2 : FamilySpace.S3)) - under) / step.LineHeight));
            var box = Measure(Words.Title, step, Wide);
            return box.Broken ? (WordRules.OneLine(Words.Title, step, Wide, Measure), 1) : (WordRules.Cut(Words.Title, step, Wide, most, Measure), Math.Min(most, box.Lines));
        }

        /// <summary>[S-21300] A large box: the title at the top, in up to two lines, its place and its caption each on a line under it.</summary>
        public WordPlan Topped()
        {
            var top = Words.Bare ? 0 : FamilySpace.Inset;
            var tall = H - (2 * top);
            var wide = Wide;
            var facts = new[] { Words.Place, Words.Caption }.Where(f => f.Length > 0).ToList();
            static double Side(double size) => size >= 28 ? 14 : 12;
            int Rows(string fact, double size) => Measure(fact, Quiet(Side(size)), Inner) is { Broken: false } box ? box.Lines : 1;

            // The largest step on which the title, in up to two lines, and every fact, in the lines it takes, stand whole; else the smallest.
            var cap = Math.Min(Caps[^1].Size, W < 200 ? 20 : 28);
            var size = WordRules.Sizes.Where(s => s <= cap).FirstOrDefault(s =>
                Measure(Words.Title, Strong(s), wide) is { Broken: false, Lines: <= 2 } box && (box.Lines * WordRules.Line(s)) + (facts.Sum(f => Rows(f, s)) * WordRules.Line(Side(s))) <= tall);
            size = size == 0 ? 12 : size;
            var (step, side) = (Strong(size), Quiet(Side(size)));
            var title = Measure(Words.Title, step, wide);
            var most = Math.Max(1, (int)Math.Floor(tall / step.LineHeight));
            var lines = title.Broken ? 1 : Math.Min(title.Lines, most);
            var text = title.Broken ? WordRules.OneLine(Words.Title, step, wide, Measure) : WordRules.Cut(Words.Title, step, wide, lines, Measure);
            List<WordPart> parts = [Title(text, step, top, wide, lines)];
            var y = top + (lines * step.LineHeight);
            var left = (int)Math.Floor(Math.Max(0, tall - (lines * step.LineHeight)) / side.LineHeight);
            var (shown, whole) = (0, true);
            foreach (var fact in facts)
            {
                // The title's words first, then a line for each, the first as many as it takes.
                var rows = Math.Min(Rows(fact, size), Math.Max(1, left - (facts.Count - shown - 1)));
                if (left < 1)
                {
                    break;
                }

                var said = rows > 1 ? WordRules.Cut(fact, side, Inner, rows, Measure) : WordRules.OneLine(fact, side, Inner, Measure);
                whole &= said == fact && Measure(said, side, Inner) is { Broken: false };
                parts.Add(new WordPart("fact", said, side, shown == 0 ? WordTone.Secondary : WordTone.Tertiary, X, y, Inner, rows * side.LineHeight) { Lines = rows, Align = Words.Align });
                y += rows * side.LineHeight;
                left -= rows;
                shown++;
            }

            return new WordPlan(parts)
            {
                Glyph = Glyph(parts[0], step.LineHeight),
                LeftOut = text != Words.Title || title.Broken || shown < facts.Count || !whole,
            };
        }
    }
}
