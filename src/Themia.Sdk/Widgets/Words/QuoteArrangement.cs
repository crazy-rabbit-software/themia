using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-21294] A quote still to come: its words and who says it when ("Tomorrow, Nelson Mandela"; by surname where the box is narrow, the day alone where not even that stands).</summary>
public sealed record QuoteNext(string Text, string Line, string Short, string When = "");

/// <summary>[S-21290] What the quote's face says: the quote in its language's marks, that opening mark, who said it (whole, and by surname), and the ones to come.</summary>
public sealed record QuoteWords(string Quote, string Mark, string Author, string Surname)
{
    public IReadOnlyList<QuoteNext> Next { get; init; } = [];

    /// <summary>When it turns next, where the ones to come are not shown ("Next one at midnight"); null for nothing.</summary>
    public string? Foot { get; init; }

    /// <summary>On no card: no inset to its edges.</summary>
    public bool Bare { get; init; }

    /// <summary>[S-21295] Where the quote, its author and the ones to come stand across the box.</summary>
    public ContentAlign Align { get; init; } = ContentAlign.Left;
}

/// <summary>
/// [S-21290]..[S-21294] The quote in a box: the largest step the box allows (<see cref="Cap"/>) on which the quote and its author
/// both stand whole, one step down until they do. Where 12 does not hold it the box says its opening words, as many whole lines as
/// stand over its author, and its opening mark alone only where not one line does. A name stands whole or not at all. From <see cref="Coming"/> high the quotes to come stand under it (beside it in a wide low box),
/// each whole too. Pure: the view measures and draws.
/// </summary>
public static class QuoteArrangement
{
    /// <summary>[S-21291] The quote's largest step per box: the first line whose bounds hold it.</summary>
    public static IReadOnlyList<(double Narrower, double Lower, double Size)> Caps { get; } = [(160, 120, 14), (240, 200, 20), (280, 280, 20), (500, 380, 28)];

    /// <summary>[S-21291] The largest step of all, from 500 by 380.</summary>
    public const double Largest = 40;

    /// <summary>[S-21294] The height from which the quotes to come stand under it, the most of them, and the width under which each names its author by surname.</summary>
    public const double Coming = 200, Most = 3, Surnames = 260;

    /// <summary>[S-21293] From here wide the quotes to come may stand beside it.</summary>
    public const double Beside = 700;

    public static double Cap(double width, double height)
    {
        foreach (var (narrower, lower, size) in Caps)
        {
            if (width < narrower || height < lower)
            {
                return size;
            }
        }

        return Largest;
    }

    public static WordPlan Arrange(QuoteWords words, double width, double height, WordMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(measure);
        if (words.Quote.Length == 0 || !(width > 0) || !(height > 0))
        {
            return WordPlan.Empty;
        }

        return new Room(words, WordRules.Cells(width), WordRules.Cells(height), measure).Plan();
    }

    private static TypeStep Step(double size) => WordRules.Step(size, size >= 14);

    private static TypeStep Name(double size) => WordRules.Step(size >= 28 ? 14 : 12, false);

    private static double Gap(double size) => size >= 28 ? FamilySpace.S2 : size >= 20 ? FamilySpace.S1 : 0;

    private sealed record Room(QuoteWords Words, double W, double H, WordMeasure Measure)
    {
        private const string Author = "author", Quote = "quote";

        private bool Said => Words.Author.Length > 0;

        /// <summary>The insets tried: the box's own, and the smaller one a small box gives the words where they need it.</summary>
        private IReadOnlyList<double> Sides => Words.Bare ? [0] : W is >= 100 and < 200 ? [FamilySpace.S3, FamilySpace.S2] : WordRules.Sides(W);

        private double Middle(double tall) => Math.Round((H - tall) / 2);

        /// <summary>
        /// [S-21292] Who said it, in the order tried: by the full name, by the surname. Where the box is too narrow for either whole
        /// the quote stands without a name (empty), as one nobody signed does.
        /// </summary>
        private IReadOnlyList<string> Names
            => !Said || Measure.Wide(Words.Surname, Name(12)) > W - (2 * Sides[^1]) ? [string.Empty]
                : Words.Surname == Words.Author ? [Words.Author] : [Words.Author, Words.Surname];

        public WordPlan Plan()
        {
            if (W <= 40 || (H < 30 && W < 60))
            {
                return Mark();
            }

            foreach (var by in Names)
            {
                if (((H < 50 ? Line(by) : null) ?? (H < 100 ? Low(by) : Tall(by))) is { } whole)
                {
                    return whole;
                }
            }

            return Opening() ?? MarkAnd() ?? Mark();
        }

        /// <summary>[S-21290] The least box: the opening mark.</summary>
        private WordPlan Mark()
        {
            var step = Step(20);
            return new WordPlan([MarkPart(step, 0, Middle(FamilySpace.S4), W) with { Align = ContentAlign.Center }]) { LeftOut = true };
        }

        /// <summary>A mark in a box as tall as its size's capitals: its ink stands in the box's middle, whichever language's it is.</summary>
        private WordPart MarkPart(TypeStep step, double x, double y, double wide)
            => new("mark", Words.Mark, step, WordTone.Primary, x, y, wide, FamilySpace.S4) { ByInk = true };

        /// <summary>[S-21291] The mark with who said it, beside it in a low box and under it in a higher; null where no name stands whole.</summary>
        private WordPlan? MarkAnd()
        {
            var (step, name) = (Step(H < 50 ? 20 : 28), Name(12));
            var before = H < 50 ? Measure.Wide(Words.Mark, step) + FamilySpace.S1 : 0;
            foreach (var by in Names.Where(n => n.Length > 0))
            {
                foreach (var side in Sides)
                {
                    var room = W - (2 * side) - before;
                    if (Measure.Wide(by, name) > room)
                    {
                        continue;
                    }

                    // The mark over the author: in the middle of a box under 100 on either side, else at the top.
                    var y = W < 100 || H < 100 ? Middle(FamilySpace.S4 + FamilySpace.S1 + name.LineHeight) : Top;
                    return new WordPlan(H < 50 ?
                    [
                        MarkPart(step, side, Middle(FamilySpace.S4), before - FamilySpace.S1),
                        new WordPart(Author, by, name, WordTone.Primary, side + before, Middle(name.LineHeight), room, name.LineHeight),
                    ] :
                    [
                        MarkPart(step, side, y, room),
                        new WordPart(Author, by, name, WordTone.Secondary, side, y + FamilySpace.S4 + FamilySpace.S1, room, name.LineHeight),
                    ]) { LeftOut = true };
                }
            }

            return null;
        }

        /// <summary>
        /// [S-21291] A quote 12 does not hold: its opening words in as many whole lines as stand, who said it under them, in the lowest
        /// boxes after them. The surname is taken there for the fewest words alone, so the full name's coming costs none.
        /// </summary>
        private WordPlan? Opening()
        {
            var (step, name, x) = (Step(12), Name(12), Sides[^1]);
            var inner = W - (2 * x);
            var rows = (int)Math.Floor((H < 100 ? H - (H < 40 ? 0 : 2 * FamilySpace.S1) : Inside) / step.LineHeight);
            if (Names[0].Length > 0 && rows < 2)
            {
                foreach (var by in Names)
                {
                    var wide = Measure.Wide(by, name);
                    if (WordRules.Opening(Words.Quote, step, inner - wide - FamilySpace.ColumnGap, 1, Measure, by == Words.Author ? int.MaxValue : WordRules.Fewest) is { } line)
                    {
                        return InLine(line, step, x, by) with { LeftOut = true };
                    }
                }

                return null;
            }

            var said = Names.FirstOrDefault(n => Measure.Wide(n, name) <= inner) ?? string.Empty;
            if (WordRules.Opening(Words.Quote, step, inner, Said ? rows - 1 : rows, Measure) is not { } words)
            {
                return null;
            }

            var set = new Set(12, x, inner, Measure(words, step, inner).Lines, said, false, 0);
            return new WordPlan(Draw(set, H < 100 ? Middle(set.Height) : Top, words)) { LeftOut = true };
        }

        /// <summary>[S-21292] One line: the quote, its author after its words; null where they do not stand whole.</summary>
        private WordPlan? Line(string by)
        {
            var wide = by.Length > 0 ? Measure.Wide(by, Name(12)) + FamilySpace.ColumnGap : 0;
            foreach (var size in H < 30 ? new double[] { 12 } : [14, 12])
            {
                foreach (var side in Sides)
                {
                    if (Measure.Wide(Words.Quote, Step(size)) + wide <= W - (2 * side))
                    {
                        return InLine(Words.Quote, Step(size), side, by);
                    }
                }
            }

            return null;
        }

        private WordPlan InLine(string words, TypeStep step, double side, string by)
        {
            var name = Name(12);
            var wide = by.Length > 0 ? Measure.Wide(by, name) : 0;
            var inner = W - (2 * side);
            if (by.Length == 0)
            {
                return new WordPlan([new(Quote, words, step, WordTone.Primary, side, Middle(step.LineHeight), inner, step.LineHeight) { Align = Words.Align }]) { LeftOut = by != Words.Author };
            }

            // The two stand at the alignment as one: the name on the side it has under the quote in every larger box, never pinned to the other.
            var said = Math.Min(Measure.Wide(words, step), inner - wide - FamilySpace.ColumnGap);
            var bare = inner - said - FamilySpace.ColumnGap - wide;
            var x = side + (Words.Align switch { ContentAlign.Center => Math.Floor(bare / 2), ContentAlign.Right => bare, _ => 0 });
            List<WordPart> parts =
            [
                new(Quote, words, step, WordTone.Primary, x, Middle(step.LineHeight), said, step.LineHeight),
                new(Author, by, name, WordTone.Secondary, x + said + FamilySpace.ColumnGap, Middle(name.LineHeight), wide, name.LineHeight),
            ];

            return new WordPlan(parts) { LeftOut = by != Words.Author };
        }

        /// <summary>A quote set in a box: its step and lines, its inset, and its author on a line of their own or at the end of its last line.</summary>
        private readonly record struct Set(double Size, double X, double Width, int Lines, string By, bool AtEnd, double Last)
        {
            public double Height => (Lines * Step(Size).LineHeight) + (By.Length > 0 && !AtEnd ? Gap(Size) + Name(Size).LineHeight : 0);
        }

        /// <summary>
        /// [S-21291] [S-21292] The quote at the largest of <paramref name="sizes"/> on which it and <paramref name="by"/> stand whole in
        /// <paramref name="tall"/>: the name on a line of its own, up to 14 else after the last line's words.
        /// </summary>
        private Set? Fit(IEnumerable<double> sizes, IReadOnlyList<double> sides, double width, double tall, string by)
        {
            foreach (var size in sizes)
            {
                foreach (var x in sides)
                {
                    var room = width - (2 * x);
                    var box = Measure(Words.Quote, Step(size), room);
                    if (box.Broken)
                    {
                        continue;
                    }

                    var own = new Set(size, x, room, box.Lines, by, false, Math.Ceiling(box.Last));
                    var name = by.Length > 0 ? Measure.Wide(by, Name(size)) : 0;
                    var ends = name > 0 && Words.Align == ContentAlign.Left && size <= 14 && box.Lines * Step(size).LineHeight <= tall
                        && Math.Ceiling(box.Last) + FamilySpace.ColumnGap + name <= room;

                    // A name wider than the box still takes its line: where it stands, a cell wider, the quote says no word less for it.
                    var missing = Said && by.Length == 0 ? Gap(size) + Name(size).LineHeight : 0;
                    if (own.Height + missing <= tall && name <= room)
                    {
                        return own;
                    }

                    if (ends)
                    {
                        return own with { AtEnd = true };
                    }
                }
            }

            return null;
        }

        /// <summary>[S-21292] A low box: the quote over the whole width in the middle, the author under it, or after its last line's words where only they have room.</summary>
        private WordPlan? Low(string by)
            => Fit([14, 12], Sides, W, H - (2 * FamilySpace.S1), by) is { } set
                ? new WordPlan(Draw(set, Middle(set.Height), Words.Quote)) { LeftOut = Short(set) }
                : null;

        /// <summary>The author stands by surname, or not at all: the tooltip has the name.</summary>
        private bool Short(Set set) => set.By != Words.Author;

        private List<WordPart> Draw(Set set, double y, string words)
        {
            var step = Step(set.Size);
            var wide = set.Size >= 20 ? WordRules.Balanced(words, step, set.Width, Measure) : set.Width;
            var x = set.X + (Words.Align switch { ContentAlign.Center => Math.Floor((set.Width - wide) / 2), ContentAlign.Right => set.Width - wide, _ => 0 });
            List<WordPart> parts = [new(Quote, words, step, WordTone.Primary, x, y, wide, set.Lines * step.LineHeight) { Lines = set.Lines, Align = Words.Align }];
            if (set.By.Length == 0)
            {
                return parts;
            }

            var name = Name(set.Size);
            var under = y + parts[0].Height;
            if (set.AtEnd)
            {
                var own = Measure.Wide(set.By, name);
                parts.Add(new WordPart(Author, set.By, name, WordTone.Secondary, set.X + set.Last + FamilySpace.ColumnGap, under - step.LineHeight + WordRules.OnBaseline(set.Size, 12), own, name.LineHeight));
            }
            else
            {
                parts.Add(new WordPart(Author, set.By, name, WordTone.Secondary, set.X, under + Gap(set.Size), set.Width, name.LineHeight) { Align = Words.Align });
            }

            return parts;
        }

        /// <summary>A quote to come: its lines at 14 over what says when and whose, and the air round them; null where a word is wider than <paramref name="wide"/>.</summary>
        private double? Row(QuoteNext next, double wide)
            => Measure(next.Text, WordRules.Step(14, false), wide) is { Broken: false } box && When(next, wide) is var (_, lines)
                ? (box.Lines * WordRules.Line(14)) + (lines * WordRules.Line(12)) + FamilySpace.S1 : null;

        /// <summary>[S-21294] When and whose, whole: by the full name in a wide box, by the surname on one line or more, else the day alone; null where not even that stands.</summary>
        private (string Text, int Lines)? When(QuoteNext next, double wide)
        {
            var step = WordRules.Step(12, false);
            return W >= Surnames && Measure.Wide(next.Line, step) <= wide ? (next.Line, 1)
                : Measure(next.Short, step, wide) is { Broken: false } box ? (next.Short, box.Lines)
                : Measure.Wide(next.When, step) <= wide ? (next.When, 1) : null;
        }

        /// <summary>[S-21294] How many of the quotes to come stand whole in <paramref name="tall"/>, in their order.</summary>
        private int Whole(double wide, double tall)
        {
            var (count, used) = (0, 0.0);
            while (count < Wanted && Row(Words.Next[count], wide) is { } row && used + row <= tall)
            {
                used += row;
                count++;
            }

            return count;
        }

        /// <summary>The quotes to come a box is asked to hold.</summary>
        private int Wanted => (int)Math.Min(Most, Words.Next.Count);

        /// <summary>From the author's foot to the first of the quotes to come: the gap, the hairline and its own.</summary>
        private const double Divider = FamilySpace.S3 + FamilyShape.Hairline + FamilySpace.S1;

        /// <summary>The inset over what stands at the top of a box from 100 high.</summary>
        private double Top => Words.Bare ? 0 : W < 160 && H < 120 ? FamilySpace.S2 : FamilySpace.S3;

        /// <summary>The height inside the insets of a box from 100 high.</summary>
        private double Inside => Words.Bare ? H : H < 120 ? H - (2 * FamilySpace.S2) : H - (2 * FamilySpace.S3);

        /// <summary>[S-21291] [S-21294] From 100 high: the quote at the top, the ones to come under it, or beside it in a wide box where that says as much; null where the quote does not stand whole.</summary>
        private WordPlan? Tall(string by)
        {
            var tall = Inside;
            if (Over(Cap(W, H), tall, by) is not var (under, rows))
            {
                return null;
            }

            if (W >= Beside && Wanted > 0)
            {
                // On no card the two columns still stand apart as on one.
                var half = Math.Floor(W / 2);
                var apart = Words.Bare ? FamilySpace.S3 : 0;
                var sizes = WordRules.Sizes.Where(s => s <= (H < Coming ? Cap(W, H) : 28));
                if (Fit(sizes, Sides, half - apart, tall, by) is { } left)
                {
                    var beside = Whole(W - half - apart - (2 * left.X), H - (Words.Bare ? 0 : FamilySpace.S4));
                    if (left.Size >= Math.Max(20, under.Size) && beside >= rows && (left.Size > under.Size || beside > rows || H < 300))
                    {
                        var parts = Draw(left, Top, Words.Quote);
                        Rows(parts, half + apart + left.X, W - left.X, Top - (Words.Bare ? 0 : 2), beside);
                        return new WordPlan(parts) { LeftOut = Short(left) };
                    }
                }
            }

            var drawn = Draw(under, Top, Words.Quote);
            var plan = new WordPlan(drawn) { LeftOut = Short(under) };
            var foot = Top + under.Height;
            if (rows > 0)
            {
                var line = foot + FamilySpace.S3;
                Rows(drawn, under.X, W - under.X, line + FamilyShape.Hairline + FamilySpace.S1, rows);
                return plan with { Rule = new WordRule(under.X, line, W - (2 * under.X)) };
            }

            if (Turns(tall))
            {
                var step = WordRules.Step(12, false);
                drawn.Add(new WordPart("foot", Words.Foot!, step, WordTone.Tertiary, under.X, foot + FamilySpace.S2, W - (2 * under.X), step.LineHeight) { Align = Words.Align });
            }

            return plan;
        }

        /// <summary>The quote and its name as they stand on 20, whichever step they take: what follows them is measured under this.</summary>
        private Set? Charged(double tall) => Names.Select(by => Fit([20], [Sides[0]], W, tall, by)).FirstOrDefault(s => s is not null);

        /// <summary>[S-21294] Whether the box says when it turns: whole on one line under the quote, were that on 20.</summary>
        private bool Turns(double tall)
            => Words.Foot is { Length: > 0 } foot && Wanted == 0 && H >= Coming && Measure.Wide(foot, WordRules.Step(12, false)) <= W - (2 * Sides[0])
                && Charged(tall) is { } at && at.Height + FootRoom <= tall;

        private static double FootRoom => FamilySpace.S2 + WordRules.Line(12);

        /// <summary>
        /// The quote over the ones to come. It goes past 20 only where all of them still stand under it, and what a smaller step
        /// leaves is measured as if it stood on 20: so a larger card never trades a quote to come for larger words.
        /// </summary>
        private (Set Quote, int Rows)? Over(double cap, double tall, string by)
        {
            var wanted = H >= Coming ? Wanted : 0;
            var inner = W - (2 * Sides[0]);
            var foot = Turns(tall) ? FootRoom : 0;
            foreach (var size in WordRules.Sizes.Where(s => s <= cap && s > 20))
            {
                if (Fit([size], Sides, W, tall - foot, by) is { } large
                    && (wanted == 0 || Whole(inner, tall + 2 - large.Height - Divider) == wanted))
                {
                    return (large, wanted);
                }
            }

            if (Fit(WordRules.Sizes.Where(s => s <= Math.Min(cap, 20)), Sides, W, tall, by) is not { } set)
            {
                return null;
            }

            return (set, wanted > 0 && Charged(tall) is { } at ? Whole(inner, tall + 2 - at.Height - Divider) : 0);
        }

        /// <summary>[S-21294] The quotes to come: each its words, whole, over when and whose.</summary>
        private void Rows(List<WordPart> parts, double x, double right, double y, int count)
        {
            var (body, line) = (WordRules.Step(14, false), WordRules.Step(12, false));
            var wide = right - x;
            foreach (var next in Words.Next.Take(count))
            {
                var lines = Measure(next.Text, body, wide).Lines;
                parts.Add(new WordPart("next", next.Text, body, WordTone.Secondary, x, y + 2, wide, lines * body.LineHeight) { Lines = lines, Align = Words.Align });
                if (When(next, wide) is var (when, rows) && when.Length > 0)
                {
                    parts.Add(new WordPart("when", when, line, WordTone.Tertiary, x, y + 2 + (lines * body.LineHeight), wide, rows * line.LineHeight) { Lines = rows, Align = Words.Align });
                }

                y += Row(next, wide) ?? 0;
            }
        }
    }
}
