using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-21294] A quote still to come: its words and who says it when ("Tomorrow, Nelson Mandela"; by surname where the box is narrow).</summary>
public sealed record QuoteNext(string Text, string Line, string Short);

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
/// both stand whole, one step down until they do. A quote is drawn whole or not at all: where 12 does not hold it the box says its
/// opening mark and who said it. From <see cref="Coming"/> high the quotes to come stand under it (beside it in a wide low box),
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

        private double Side => Words.Bare ? 0 : WordRules.Side(W, H);

        private double Middle(double tall) => Math.Round((H - tall) / 2);

        public WordPlan Plan()
            => W <= 40 || (H < 30 && W < 60) ? Mark()
                : H < 50 ? Line(full: true) ?? Low(full: true) ?? Line(full: false) ?? Low(full: false) ?? (Said ? MarkBeside() : Mark())
                : (H < 100 ? Low(full: true) ?? Low(full: false) : Tall()) ?? (Said ? MarkOver() : Mark());

        /// <summary>[S-21290] The least box: the opening mark.</summary>
        private WordPlan Mark()
        {
            var step = Step(20);
            return new WordPlan([MarkPart(step, 0, Middle(FamilySpace.S4), W) with { Align = ContentAlign.Center }]) { LeftOut = true };
        }

        /// <summary>A mark in a box as tall as its size's capitals: its ink stands in the box's middle, whichever language's it is.</summary>
        private WordPart MarkPart(TypeStep step, double x, double y, double wide)
            => new("mark", Words.Mark, step, WordTone.Primary, x, y, wide, FamilySpace.S4) { ByInk = true };

        private WordPlan MarkBeside()
        {
            var (step, name) = (Step(20), WordRules.Step(12, false));
            var mark = Measure.Wide(Words.Mark, step);
            var x = Side + mark + FamilySpace.S1;
            var room = Math.Max(1, W - Side - x);
            return new WordPlan(
            [
                MarkPart(step, Side, Middle(FamilySpace.S4), mark),
                new WordPart(Author, By(name, room), name, WordTone.Primary, x, Middle(name.LineHeight), room, name.LineHeight),
            ]) { LeftOut = true };
        }

        /// <summary>The mark over the author: in the middle of a box under 100 on either side, else at the top.</summary>
        private WordPlan MarkOver()
        {
            var (step, name) = (Step(28), WordRules.Step(12, false));
            var y = W < 100 || H < 100 ? Middle(FamilySpace.S4 + FamilySpace.S1 + name.LineHeight) : Top;
            var inner = Math.Max(1, W - (2 * Side));
            return new WordPlan(
            [
                MarkPart(step, Side, y, inner),
                new WordPart(Author, By(name, inner), name, WordTone.Secondary, Side, y + FamilySpace.S4 + FamilySpace.S1, inner, name.LineHeight),
            ]) { LeftOut = true };
        }

        /// <summary>[S-21292] One line: the quote, its author at the right end by the full name or by surname; null where they do not stand whole.</summary>
        private WordPlan? Line(bool full)
        {
            var name = WordRules.Step(12, false);
            var inner = W - (2 * Side);
            var by = full ? Words.Author : Words.Surname;
            var wide = Said ? Measure.Wide(by, name) : 0;
            var room = inner - (Said ? wide + FamilySpace.ColumnGap : 0);
            foreach (var size in H < 30 ? new double[] { 12 } : [14, 12])
            {
                var step = Step(size);
                if (Measure.Wide(Words.Quote, step) > room)
                {
                    continue;
                }

                List<WordPart> parts = [new(Quote, Words.Quote, step, WordTone.Primary, Side, Middle(step.LineHeight), room, step.LineHeight) { Align = Words.Align }];
                if (Said)
                {
                    parts.Add(new WordPart(Author, by, name, WordTone.Secondary, W - Side - wide, Middle(name.LineHeight), wide, name.LineHeight));
                }

                return new WordPlan(parts) { LeftOut = by != Words.Author };
            }

            return null;
        }

        /// <summary>A quote set in a box: its step and lines, its inset, and its author on a line of their own or at the end of its last line.</summary>
        private readonly record struct Set(double Size, double X, double Width, int Lines, string By, bool AtEnd)
        {
            public double Height(bool said) => (Lines * Step(Size).LineHeight) + (said && !AtEnd ? Gap(Size) + Name(Size).LineHeight : 0);
        }

        /// <summary>The author as wide as <paramref name="room"/> holds: whole, else by surname.</summary>
        private string By(TypeStep step, double room) => Measure.Wide(Words.Author, step) <= room ? Words.Author : Words.Surname;

        /// <summary>
        /// [S-21291] [S-21292] The quote at the largest of <paramref name="sizes"/> on which it and its author stand in
        /// <paramref name="tall"/>: the author on a line of their own, up to 14 also at the end of the last line. The full name on a smaller step before the surname on a larger.
        /// </summary>
        private Set? Fit(IEnumerable<double> sizes, IReadOnlyList<double> sides, double width, double tall, bool endFirst)
            => Fit(sizes, sides, width, tall, endFirst, Words.Author) ?? (Words.Surname == Words.Author ? null : Fit(sizes, sides, width, tall, endFirst, Words.Surname));

        private Set? Fit(IEnumerable<double> sizes, IReadOnlyList<double> sides, double width, double tall, bool endFirst, string by)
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

                    var own = new Set(size, x, room, box.Lines, by, false);
                    var ends = Said && Words.Align == ContentAlign.Left && size <= 14 && box.Lines * Step(size).LineHeight <= tall
                        && box.Last + FamilySpace.ColumnGap + Measure.Wide(by, Name(size)) <= room;
                    if (endFirst && ends)
                    {
                        return own with { AtEnd = true };
                    }

                    // The last name stands however narrow the box is: the quote is whole.
                    if (own.Height(Said) <= tall && (by == Words.Surname || Measure.Wide(by, Name(size)) <= room))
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

        /// <summary>The side insets tried: the box's own, and the smaller one a small box gives the words where they need it.</summary>
        private IReadOnlyList<double> Sides(bool tightFirst)
            => Words.Bare ? [0] : W < 100 ? [Side] : W < 200 ? (tightFirst ? [FamilySpace.S2] : [FamilySpace.S3, FamilySpace.S2]) : [FamilySpace.S3];

        /// <summary>[S-21292] A low box: the quote over the whole width in the middle, the author at the end of its last line where there is room.</summary>
        private WordPlan? Low(bool full)
            => Fit([14, 12], Sides(true), W, H - (2 * FamilySpace.S1), endFirst: true, full ? Words.Author : Words.Surname) is { } set
                ? new WordPlan(Draw(set, Middle(set.Height(Said)))) { LeftOut = Short(set) }
                : null;

        /// <summary>The author stands by surname: the tooltip has the name.</summary>
        private bool Short(Set set) => set.By != Words.Author;

        private List<WordPart> Draw(Set set, double y)
        {
            var step = Step(set.Size);
            var wide = set.Size >= 20 ? WordRules.Balanced(Words.Quote, step, set.Width, Measure) : set.Width;
            var x = set.X + (Words.Align switch { ContentAlign.Center => Math.Floor((set.Width - wide) / 2), ContentAlign.Right => set.Width - wide, _ => 0 });
            List<WordPart> parts = [new(Quote, Words.Quote, step, WordTone.Primary, x, y, wide, set.Lines * step.LineHeight) { Lines = set.Lines, Align = Words.Align }];
            if (!Said)
            {
                return parts;
            }

            var name = Name(set.Size);
            var under = y + parts[0].Height;
            if (set.AtEnd)
            {
                var own = Measure.Wide(set.By, name);
                parts.Add(new WordPart(Author, set.By, name, WordTone.Secondary, set.X + set.Width - own, under - step.LineHeight + WordRules.OnBaseline(set.Size, 12), own, name.LineHeight));
            }
            else
            {
                parts.Add(new WordPart(Author, set.By, name, WordTone.Secondary, set.X, under + Gap(set.Size), set.Width, name.LineHeight) { Align = Words.Align });
            }

            return parts;
        }

        /// <summary>A quote to come: its lines at 14 over the line that says when and whose, and the air round them; null where a word is wider than <paramref name="wide"/>.</summary>
        private double? Row(QuoteNext next, double wide)
            => Measure(next.Text, WordRules.Step(14, false), wide) is { Broken: false } box ? (box.Lines * WordRules.Line(14)) + WordRules.Line(12) + FamilySpace.S1 : null;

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

        /// <summary>[S-21291] [S-21294] From 100 high: the quote at the top, the ones to come under it, or beside it in a wide box where that says as much; null where the quote does not stand whole.</summary>
        private WordPlan? Tall()
        {
            var tall = Words.Bare ? H : H < 120 ? H - (2 * FamilySpace.S2) : H - (2 * FamilySpace.S3);
            if (Under(Cap(W, H), tall) is not var (under, rows))
            {
                return null;
            }

            if (W >= Beside && Wanted > 0)
            {
                // On no card the two columns still stand apart as on one.
                var half = Math.Floor(W / 2);
                var apart = Words.Bare ? FamilySpace.S3 : 0;
                var sizes = WordRules.Sizes.Where(s => s <= (H < Coming ? Cap(W, H) : 28));
                if (Fit(sizes, Sides(false), half - apart, tall, endFirst: false) is { } left)
                {
                    var beside = Whole(W - half - apart - (2 * left.X), H - (Words.Bare ? 0 : FamilySpace.S4));
                    if (left.Size >= Math.Max(20, under.Size) && beside >= rows && (left.Size > under.Size || beside > rows || H < 300))
                    {
                        var parts = Draw(left, Top);
                        Rows(parts, half + apart + left.X, W - left.X, Top - (Words.Bare ? 0 : 2), beside);
                        return new WordPlan(parts) { LeftOut = Short(left) };
                    }
                }
            }

            var drawn = Draw(under, Top);
            var plan = new WordPlan(drawn) { LeftOut = Short(under) };
            var foot = Top + under.Height(Said);
            if (rows > 0)
            {
                var line = foot + FamilySpace.S3;
                Rows(drawn, under.X, W - under.X, line + FamilyShape.Hairline + FamilySpace.S1, rows);
                return plan with { Rule = new WordRule(under.X, line, W - (2 * under.X)) };
            }

            if (Words.Foot is { Length: > 0 } next && H >= Coming && under.Height(Said) + FamilySpace.S2 + WordRules.Line(12) <= tall)
            {
                var step = WordRules.Step(12, false);
                drawn.Add(new WordPart("foot", next, step, WordTone.Tertiary, under.X, H - Top - step.LineHeight, W - (2 * under.X), step.LineHeight) { Align = Words.Align });
            }

            return plan;
        }

        /// <summary>
        /// The quote over the ones to come. It goes past 20 only where all of them still stand under it, and what a smaller step
        /// leaves is measured as if it stood on 20: so a larger card never trades a quote to come for larger words.
        /// </summary>
        private (Set Quote, int Rows)? Under(double cap, double tall)
        {
            var wanted = H >= Coming ? Wanted : 0;
            var inner = W - (2 * Sides(false)[0]);
            var foot = wanted == 0 && H >= Coming && Words.Foot is { Length: > 0 } ? FamilySpace.S2 + WordRules.Line(12) : 0;
            foreach (var size in WordRules.Sizes.Where(s => s <= cap && s > 20))
            {
                if (Fit([size], Sides(false), W, tall - foot, endFirst: false) is { } large
                    && (wanted == 0 || Whole(inner, tall + 2 - large.Height(Said) - Divider) == wanted))
                {
                    return (large, wanted);
                }
            }

            if (Fit(WordRules.Sizes.Where(s => s <= Math.Min(cap, 20)), Sides(false), W, tall, endFirst: false) is not { } set)
            {
                return null;
            }

            var most = wanted > 0 && Fit([20], [Sides(false)[0]], W, tall, endFirst: false) is { } at ? Whole(inner, tall + 2 - at.Height(Said) - Divider) : 0;
            return (set, most);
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
                var when = W >= Surnames && Measure.Wide(next.Line, line) <= wide ? next.Line : next.Short;
                if (when.Length > 0)
                {
                    parts.Add(new WordPart("when", when, line, WordTone.Tertiary, x, y + 2 + (lines * body.LineHeight), wide, line.LineHeight) { Align = Words.Align });
                }

                y += Row(next, wide) ?? 0;
            }
        }
    }
}
