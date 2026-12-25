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
/// [S-21300]..[S-21303] The header in a box: up to 50 high the text of every title bar, larger only in a higher box, in its middle. Three cells
/// high it is the lists' title bar itself (<see cref="WordPlan.Bar"/>: the head base draws it). One step down until the title stands whole. Pure.
/// </summary>
public static class HeaderArrangement
{
    /// <summary>[S-21300] The title's largest step in a box under a height.</summary>
    public static IReadOnlyList<(double Under, double Size)> Caps { get; } =
        [(BarFrom, 12), (Bar + BarFrom, 14), (Tall, 28), (120, 40), (160, 68), (double.PositiveInfinity, 96)];

    /// <summary>
    /// [S-21300] The heights that take the bar's form and the heading's. A card drawn at a scale has its height divided by it: 28.6 is still
    /// the bar of three cells and 38.1 still the heading of four, so one step of the scale's slider turns neither into the other.
    /// </summary>
    public const double BarFrom = 24, HeadingFrom = 36;

    /// <summary>[S-21300] The lists' bar's height and the heading's when new.</summary>
    public const double Bar = 30, Heading = 40;

    /// <summary>The width under which a word wider than the box makes it the least form, and the height from which the title is a large one.</summary>
    private const double Narrow = 60, Tall = 78;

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
            return w <= 40 || (w < Narrow && room.Splits) ? room.Least() : room.Stood();
        }
    }

    private sealed record Room(HeaderWords Words, double W, double H, double Foot, double X, WordMeasure Measure)
    {
        private double Inner => Math.Max(1, W - (2 * X));

        private WordTone Tone => Words.Untitled ? WordTone.Tertiary : WordTone.Primary;

        /// <summary>[S-21302] The glyph beside a title of <paramref name="size"/>: the large one from 28.</summary>
        private static double Icon(double size) => size >= 28 ? FamilyShape.IconLarge : FamilyShape.Icon;

        private double Lead(double size) => Words.Glyph.Length > 0 && W >= Glyphed ? Icon(size) + FamilySpace.GlyphGap : 0;

        /// <summary>
        /// [S-21302] The title's width: after its glyph, and under the glyph's first width no more than the title has there, so the glyph's
        /// coming takes no word and no step of it.
        /// </summary>
        private double Wide(double size) => Math.Max(1, Words.Glyph.Length == 0 || W >= Glyphed ? Inner - Lead(size)
            : Math.Min(Inner, Glyphed - (Words.Bare ? 0 : 2 * WordRules.Sides(Glyphed)[^1]) - FamilyShape.Icon - FamilySpace.GlyphGap));

        /// <summary>A word of the title is wider than the box at the smallest step.</summary>
        public bool Splits => Measure(Words.Title, Strong(12), Wide(12)).Broken;

        private double Middle(double tall) => Math.Round((H - tall) / 2);

        private static TypeStep Strong(double size) => WordRules.Step(size, true);

        private static TypeStep Quiet(double size) => WordRules.Step(size, false);

        /// <summary>The title in <paramref name="lines"/> lines of the room after its glyph, the two at the alignment as one.</summary>
        private WordPart Title(string text, TypeStep step, double y, double room, int lines = 1)
        {
            var wide = Words.Align == ContentAlign.Left ? room : Math.Min(room, lines == 1 ? Measure.Wide(text, step) : Math.Ceiling(Measure(text, step, room).Width));
            var shift = Words.Align switch { ContentAlign.Center => Math.Floor((room - wide) / 2), ContentAlign.Right => room - wide, _ => 0 };
            var from = X + Lead(step.FontSize);
            return new WordPart("title", text, step, Tone, from + shift, y, Math.Max(1, wide), lines * step.LineHeight)
            {
                Lines = lines,
                Align = Words.Align,
                Free = (Lead(step.FontSize) > 0 ? from + shift : from, from + room),
            };
        }

        /// <summary>The glyph before the title, in the middle of its first line.</summary>
        private WordGlyph? Glyph(WordPart title)
            => Lead(title.Step.FontSize) is > 0 and var lead && WordRules.Glyph(Icon(title.Step.FontSize), W, H) is var size
                ? new WordGlyph(Words.Glyph, size, title.X - lead, Math.Max(0, Math.Round(title.Y + ((title.Step.LineHeight - size) / 2)))) : null;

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

        /// <summary>What the title and one fact under it may take of the height.</summary>
        private double Tallest => H - (2 * (Words.Bare ? 0 : H < BarFrom ? FamilySpace.LeastInset : H < Tall ? FamilySpace.S1 : FamilySpace.S2));

        /// <summary>
        /// [S-21300] [S-21301] The title on the largest step the height states on which it stands whole, in one line, or in two (from 100 high three) where that
        /// keeps it larger; what goes with it at the end of its line, else under it, else in the tooltip alone.
        /// </summary>
        public WordPlan Stood()
        {
            var cap = Caps.First(c => H < c.Under).Size;
            var sizes = WordRules.Sizes.Where(s => s <= cap).ToList();
            var side = Quiet(12);
            string[] facts = (Words.Place.Length > 0, Words.Caption.Length > 0) switch
            {
                (true, true) => [$"{Words.Place} · {Words.Caption}", Words.Place],
                (true, false) => [Words.Place],
                (false, true) => [Words.Caption],
                _ => [],
            };
            var most = H >= 100 ? 3 : H >= HeadingFrom ? 2 : 1;
            var stand = sizes.Where(s => Lines(s) is { } n && n <= most && n * WordRules.Line(s) <= (n == 1 ? Math.Max(Tallest, H - (2 * FamilySpace.LeastInset)) : Tallest)).ToList();
            var whole = stand.Count > 0;

            // A larger title never costs what goes with it: the largest step beside which most of that stands.
            var size = whole ? stand.MinBy(s => Goes(s, Lines(s)!.Value) is var (end, under) && Array.IndexOf(facts, end ?? under) is >= 0 and var at ? at : facts.Length) : 12;
            var (step, wide) = (Strong(size), Wide(size));
            var lines = whole ? Lines(size)!.Value : Math.Clamp((int)Math.Floor(Tallest / step.LineHeight), 1, Math.Max(1, Measure(Words.Title, step, wide).Lines));
            var text = whole ? Words.Title
                : Measure(Words.Title, step, wide).Broken ? WordRules.OneLine(Words.Title, step, wide, Measure)
                : lines > 1 ? WordRules.Cut(Words.Title, step, wide, lines, Measure) : WordRules.OneLine(Words.Title, step, wide, Measure);
            lines = whole ? lines : Math.Min(lines, Measure(text, step, wide) is { Broken: false } said ? said.Lines : 1);

            var (end, under) = whole ? Goes(size, lines) : (null, null);
            var high = (lines * step.LineHeight) + (under is null ? 0 : side.LineHeight);
            var y = Math.Max(0, Middle(high));
            var ended = end is null ? 0 : Measure.Wide(end, side);
            List<WordPart> parts = [Title(text, step, y, Math.Max(1, wide - (end is null ? 0 : ended + FamilySpace.ColumnGap)), lines)];
            if ((end ?? under) is { } fact)
            {
                parts.Add(end is not null
                    ? new WordPart("fact", fact, side, WordTone.Secondary, W - X - ended, y + WordRules.OnBaseline(size, 12), ended, side.LineHeight)
                    : new WordPart("fact", fact, side, WordTone.Secondary, X + Lead(size), y + (lines * step.LineHeight), wide, side.LineHeight) { Align = Words.Align });
            }

            var inBar = H >= BarFrom && H < HeadingFrom;
            return new WordPlan(parts)
            {
                Glyph = Glyph(parts[0]),
                // The lists' bar draws no smaller type and stands at its own height: a title it would cut, a narrow box, and a scaled card
                // whose three cells are a little more or less than the bar, keep its place and hairline here.
                Bar = inBar && Math.Abs(H - HeaderArrangement.Bar) < 1 && size >= 14 && W >= BarLeast,
                Rule = inBar && !Words.Bare ? new WordRule(X, Foot - FamilyShape.Hairline, W - (2 * X)) : null,
                LeftOut = !whole || (facts.Length > 0 && (end ?? under) != facts[0]),
            };

            // What stands at the end of a title of one line, else under it.
            (string? End, string? Under) Goes(double at, int rows)
            {
                var spare = Wide(at) - Measure.Wide(Words.Title, Strong(at)) - FamilySpace.ColumnGap;
                var ends = rows == 1 && H >= BarFrom ? Array.Find(facts, f => Measure.Wide(f, side) <= spare) : null;
                var below = (rows * WordRules.Line(at)) + side.LineHeight <= Tallest ? Array.Find(facts, f => Measure.Wide(f, side) <= Wide(at)) : null;
                return below is not null && (ends is null || Array.IndexOf(facts, below) < Array.IndexOf(facts, ends)) ? (null, below) : (ends, null);
            }
        }

        /// <summary>The lines the title takes at <paramref name="size"/>; null where a word of it is wider than its room.</summary>
        private int? Lines(double size) => Measure(Words.Title, Strong(size), Wide(size)) is { Broken: false } box ? box.Lines : null;
    }
}
