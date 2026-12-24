using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-21282] What own text says and how: its typed lines, the first leading, and the person's settings.</summary>
/// <param name="Lines">The typed lines, the first not blank; a blank one between is a gap, never counted.</param>
/// <param name="More">The words that count the lines left out ("2 more").</param>
public sealed record TextWords(IReadOnlyList<string> Lines, Func<int, string> More)
{
    public bool Strong { get; init; } = true;

    /// <summary>The first line leads and the others stand quieter under it; else every line alike.</summary>
    public bool Headline { get; init; } = true;

    public ContentAlign Align { get; init; } = ContentAlign.Left;

    /// <summary>On no card: no inset to its edges.</summary>
    public bool Bare { get; init; }

    /// <summary>No words of the person's yet: the lead is drawn unavailable.</summary>
    public bool Unset { get; init; }
}

/// <summary>
/// [S-21282]..[S-21286] Own text in a box. The first typed line leads on the step the box allows (<see cref="HeightCaps"/>,
/// <see cref="WidthCaps"/>: the smaller of the two), one step down until it and the lines after it stand whole. The lines after
/// it stand a few steps lower (<see cref="Under"/>) and give way first. What does not fit is counted, never cut or squeezed.
/// Pure: the view hands in its measuring and draws the plan.
/// </summary>
public static class TextArrangement
{
    /// <summary>[S-21282] The largest step a box under a height allows the first line.</summary>
    public static IReadOnlyList<(double Under, double Size)> HeightCaps { get; } =
        [(30, 12), (60, 14), (100, 20), (160, 28), (300, 40), (500, 68), (double.PositiveInfinity, 96)];

    /// <summary>[S-21282] The largest step a box under a width allows the first line.</summary>
    public static IReadOnlyList<(double Under, double Size)> WidthCaps { get; } =
        [(60, 12), (120, 20), (240, 28), (400, 40), (700, 68), (double.PositiveInfinity, 96)];

    /// <summary>[S-21282] The step of the first line a box allows, before its words are asked.</summary>
    public static double Cap(double width, double height)
        => Math.Min(HeightCaps.First(c => height < c.Under).Size, WidthCaps.First(c => width < c.Under).Size);

    /// <summary>[S-21283] The step of the lines after a first line on <paramref name="lead"/>.</summary>
    public static double Under(double lead) => lead switch { >= 136 => 40, >= 68 => 28, >= 40 => 20, >= 20 => 14, _ => 12 };

    /// <summary>[S-21283] The gap between the first line and the ones after it.</summary>
    public static double Gap(double lead) => lead >= 68 ? FamilySpace.S2 : lead >= 28 ? FamilySpace.S1 : 0;

    /// <summary>[S-21284] The boxes that hold one line: the first line leads it and the typed lines after it stand beside it.</summary>
    public const double OneLine = 60;

    /// <summary>[S-21285] The narrowest box that says how many lines are left out, and the one where that stands at the end of the last line.</summary>
    public const double Counts = 60, CountsBeside = 120;

    /// <summary>[S-21283] The narrowest box that breaks a word wider than it (a link): a narrower one never draws a part of a word on a line of its own.</summary>
    public const double Breaks = 100;

    /// <summary>The most lines a first line up to 40 wraps to; a larger one stands on one.</summary>
    private const int MostLead = 3;

    public static WordPlan Arrange(TextWords words, double width, double height, WordMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(measure);
        if (words.Lines.Count == 0 || !(width > 0) || !(height > 0))
        {
            return WordPlan.Empty;
        }

        var (w, h) = (WordRules.Cells(width), WordRules.Cells(height));
        var plan = In(words);
        if (!words.Unset || !plan.LeftOut)
        {
            return plan;
        }

        // [S-16431] No words of the person's to count: where the name and the request do not both stand, the request, else the name.
        return (In(words with { Lines = [words.Lines[^1]] }) is { LeftOut: false } asks ? asks : In(words with { Lines = [words.Lines[0]] })) with { LeftOut = true };

        WordPlan In(TextWords said) => WordRules.Fitted(w, said.Bare, measure, x =>
        {
            var box = new Room(said, w, h, x, measure);
            return w <= 40 && h < OneLine ? box.Letter() : h < OneLine ? box.Line() : said.Headline ? box.Stack() : box.Alike();
        });
    }

    /// <summary>One box being filled.</summary>
    private sealed record Room(TextWords Words, double W, double H, double X, WordMeasure Measure)
    {
        private double Inner => Math.Max(1, W - (2 * X));

        private string First => Words.Lines[0];

        private IReadOnlyList<string> Rest { get; } = [.. Words.Lines.Skip(1)];

        private static int Said(IEnumerable<string> lines) => lines.Count(l => l.Length > 0);

        private TypeStep Lead(double size) => WordRules.Step(size, Words.Strong);

        private static TypeStep Quiet(double size) => WordRules.Step(size, false);

        private WordTone LeadTone => Words.Unset ? WordTone.Disabled : WordTone.Primary;

        /// <summary>The inset over and under.</summary>
        private double Top => Words.Bare ? 0 : H < 100 ? 6 : H < 120 ? FamilySpace.S2 : FamilySpace.S3;

        private double Tall => H - (2 * Top);

        /// <summary>[S-21289] Where a block begins: at the top inset, the bare room under it; in the middle of a box under 100 on either side.</summary>
        private double From(double tall) => W < 100 || H < 100 ? Middle(tall) : Top;

        /// <summary>[S-21286] The least box: as many whole first words as fit, else the first letter, in the middle.</summary>
        public WordPlan Letter()
        {
            var step = Lead(12);
            var text = WordRules.FirstWords(First, step, Inner, Measure);
            return new WordPlan([new WordPart("lead", text, step, LeadTone, X, Middle(step.LineHeight), Inner, step.LineHeight) { Align = ContentAlign.Center }])
            {
                LeftOut = text != First || Rest.Count > 0,
            };
        }

        private double Middle(double tall) => Math.Round((H - tall) / 2);

        /// <summary>[S-21284] One line: the first line, then the typed lines after it as far as they stand whole, the others counted at the end.</summary>
        public WordPlan Line()
        {
            if (Measure.Wide(First, Lead(12)) <= Inner)
            {
                return OneOf();
            }

            // Too long for the line: it wraps where the height holds two; a word wider than the least box leaves its first letter.
            var broken = Measure(First, Lead(12), Inner).Broken;
            return broken && W < 60 ? Letter()
                : !broken && Fit(12) >= 2 ? Draw(12, 12, 0, Math.Min(Lines(12), Fit(12)), beside: false)
                : OneOf();
        }

        private WordPlan OneOf()
        {
            if (H < 30 || W < 60 || Measure.Wide(First, Lead(14)) > Inner)
            {
                return At(12);
            }

            // [S-21285] The larger step only where nothing goes for it: no line, and no count of the lines left out.
            var line = At(14);
            return Uncounted(line) || (!Words.Headline && More(At(12), line)) ? At(12) : line;

            // No room for the count beside the first line: under it, where the height holds both.
            WordPlan At(double size) => Line(size) is var line && Uncounted(line) && W >= Counts && Measure.Wide(First, Lead(size)) <= Inner && WordRules.Line(size) + WordRules.Line(12) <= Tall
                ? Draw(size, 12, 0, 1, beside: false)
                : line;
        }

        /// <summary>Typed lines are left out and nothing says so.</summary>
        private bool Uncounted(WordPlan plan) => plan.Of("count") is null && plan.All("rest").Count() < Said(Rest);

        private static bool More(WordPlan plan, WordPlan than) => plan.All("rest").Count() > than.All("rest").Count();

        private WordPlan Line(double size)
        {
            var step = Lead(size);
            var side = Words.Headline ? Quiet(12) : step;
            var rest = Rest.Where(l => l.Length > 0).ToList();
            var lead = Math.Min(Measure.Wide(First, step), Inner);
            const double gap = FamilySpace.ColumnGap;

            // A taller box stacks two of them and counts the rest, or stands all beside a larger first line: a third line here is
            // one that has its room there too; so is the first
            // of a box too low for the lead's 14.
            var larger = Words.Headline ? Math.Max(lead, Measure.Wide(First, Lead(20))) : lead;
            var next = H < 30 && Words.Headline ? Math.Max(lead, Measure.Wide(First, Lead(14))) : lead;
            var shown = 0;
            var used = 0.0;
            for (var k = 1; k <= rest.Count; k++)
            {
                var wide = Measure.Wide(rest[k - 1], side);
                if ((k == 1 ? next : larger) + used + gap + wide + CountRoom(rest.Count - k) > Inner)
                {
                    break;
                }

                used += gap + wide;
                shown = k;
            }

            var left = rest.Count - shown;
            var count = left > 0 && W >= Counts && lead + used + CountRoom(left) <= Inner ? Words.More(left) : null;
            var counted = count is null ? 0 : Measure.Wide(count, Quiet(12));
            var total = lead + used + (count is null ? 0 : gap + counted);
            var x = Words.Align switch { ContentAlign.Center => X + Math.Floor((Inner - total) / 2), ContentAlign.Right => X + Inner - total, _ => X };
            var parts = new List<WordPart>
            {
                new("lead", WordRules.OneLine(First, step, lead, Measure), step, LeadTone, x, Middle(step.LineHeight), lead, step.LineHeight),
            };
            x += lead;
            foreach (var line in rest.Take(shown))
            {
                var wide = Measure.Wide(line, side);
                parts.Add(new WordPart("rest", line, side, Words.Headline ? WordTone.Secondary : LeadTone, x + gap, Middle(side.LineHeight), wide, side.LineHeight));
                x += gap + wide;
            }

            if (count is not null)
            {
                parts.Add(Count(count, Words.Align == ContentAlign.Left ? X + Inner - counted : x + gap, Middle(Quiet(12).LineHeight), counted));
            }

            return new WordPlan(parts) { LeftOut = left > 0 || Measure.Wide(First, step) > Inner };
        }

        private double CountRoom(int left) => left > 0 ? FamilySpace.ColumnGap + Measure.Wide(Words.More(left), Quiet(12)) : 0;

        private static WordPart Count(string text, double x, double y, double wide) => new("count", text, Quiet(12), WordTone.Tertiary, x, y, wide, Quiet(12).LineHeight);

        /// <summary>[S-21282] [S-21283] The first line over the others.</summary>
        public WordPlan Stack()
        {
            if (Measure(First, Lead(12), Inner).Broken && W < 60)
            {
                return Letter();
            }

            // The words asked for are no poster: they grow with the box, the request for them stops at a title.
            var cap = Words.Unset ? Math.Min(20, Cap(W, H)) : Cap(W, H);
            var rest = Rest;
            foreach (var size in WordRules.Sizes.Where(s => s <= cap))
            {
                var box = Measure(First, Lead(size), Inner);
                if ((box.Broken && size > 12) || (size > 12 && box.Lines > (size >= 68 ? 1 : MostLead)))
                {
                    continue;
                }

                var lines = Lines(size);
                var tall = rest.Count == 0 ? lines * WordRules.Line(size) : Charged(size, lines);
                foreach (var under in WordRules.Sizes.Where(s => s <= Under(size) && s >= (size >= 40 ? 14 : 12)))
                {
                    if (rest.Any(l => Splits(l, Quiet(under))))
                    {
                        continue;
                    }

                    if (tall + (rest.Count > 0 ? Gap(size) + Sum(under, rest.Count) : 0) <= Tall)
                    {
                        return Draw(size, under, rest.Count, lines, beside: false);
                    }
                }
            }

            // Not every line stands whole: the lines after the first are counted, and it keeps the largest step that leaves the count its room.
            foreach (var (lead, most) in new[] { (20.0, 1), (14, 2) })
            {
                if (cap < lead || Measure(First, Lead(lead), Inner) is not { Broken: false } box || box.Lines > most)
                {
                    continue;
                }

                var stacked = Counted(lead, Charged(lead, Math.Min(Lines(lead), Fit(lead))));

                // A wide low box says more with all of them on one line.
                stacked = lead == 20 && Line(20) is var line && More(line, stacked) ? line : stacked;
                if (!Uncounted(stacked))
                {
                    return stacked;
                }
            }

            return Counted(12, Charged(12, Math.Min(Lines(12), Fit(12))));
        }

        /// <summary>
        /// A line that does not stand on <paramref name="step"/>: after the first a line wraps on the two reading steps alone, and under 100
        /// wide never inside a word (a link longer than a wide card does).
        /// </summary>
        private bool Splits(string line, TypeStep step)
            => Measure(line, step, Inner) is var box && ((step.FontSize > 14 && box.Lines > 1) || (box.Broken && (step.FontSize > 14 || W < Breaks || !Measure(line, Quiet(12), Inner).Broken)));

        private int Lines(double size) => Head(size).Lines;

        /// <summary>
        /// [S-21284] What stands of the first line, in how many lines, before the height is asked: all of it, but in a box under 100 wide with a
        /// word wider than its line the whole words before that one, else that word alone in one line, the engine's ellipsis at its end.
        /// </summary>
        private (string Text, int Lines) Head(double size)
        {
            var (step, box) = (Lead(size), Measure(First, Lead(size), Inner));
            if (!box.Broken || W >= Breaks)
            {
                return (First, box.Lines);
            }

            return WordRules.Opening(First, step, Inner, Math.Min(MostLead, Fit(size)), Measure) is { } words
                ? (words, Measure(words, step, Inner).Lines) : (WordRules.OneLine(First, step, Inner, Measure), 1);
        }

        private int Fit(double size) => Math.Max(1, (int)Math.Floor(Tall / WordRules.Line(size)));

        /// <summary>
        /// The height a first line up to 20 takes of its box: the same whichever of the small steps it stands on, so a wider card
        /// whose first line steps up says no line less for it.
        /// </summary>
        private double Charged(double size, int lines)
            => size > 20 ? lines * WordRules.Line(size)
                : size >= 20 ? lines * WordRules.Line(20)
                : Math.Max(WordRules.Line(20), Lines(Measure(First, Lead(14), Inner).Broken ? 12 : 14) * WordRules.Line(14));

        private double Sum(double size, int count) => Rest.Take(count).Sum(l => l.Length == 0 ? WordRules.Line(size) : Measure(l, Quiet(size), Inner).Lines * WordRules.Line(size));

        /// <summary>[S-21285] As many whole lines as stand under a first line of <paramref name="tall"/>, the others counted.</summary>
        private WordPlan Counted(double lead, double tall)
        {
            var room = Tall - tall - Gap(lead);
            var (size, shown, beside) = (12.0, 0, false);
            foreach (var under in WordRules.Sizes.Where(s => s <= Under(lead)).Reverse())
            {
                // The smallest says the most: a larger one stands where it says as much.
                if (Best(under) is var (count, end) && (under <= 12 || count >= shown))
                {
                    (size, shown, beside) = (under, count, end);
                }
            }

            return Draw(lead, size, shown, Math.Min(Lines(lead), Fit(lead)), beside);

            (int Count, bool Beside) Best(double under)
            {
                var whole = Rest.TakeWhile(l => !Splits(l, Quiet(under))).Count();
                for (var k = whole; k > 0; k--)
                {
                    var left = Said(Rest.Skip(k));
                    var sum = Sum(under, k);
                    if (left == 0 && sum <= room)
                    {
                        return (k, false);
                    }

                    if (left > 0 && Rest[k - 1].Length > 0 && W >= CountsBeside && sum <= room && Measure.Wide(Rest[k - 1], Quiet(under)) + CountRoom(left) <= Inner)
                    {
                        return (k, true);
                    }

                    if (left > 0 && sum + WordRules.Line(12) <= room)
                    {
                        return (k, false);
                    }
                }

                return (0, false);
            }
        }

        /// <summary>The block: the first line in <paramref name="lines"/> lines, the first <paramref name="shown"/> after it, the count beside the last or under it.</summary>
        private WordPlan Draw(double lead, double under, int shown, int lines, bool beside)
        {
            var (step, quiet) = (Lead(lead), Quiet(under));
            var left = Said(Rest.Skip(shown));
            var count = left > 0 && W >= Counts ? Words.More(left) : null;
            var counted = count is null ? 0 : Measure.Wide(count, Quiet(12));
            var gap = shown > 0 ? Gap(lead) : 0;
            var tall = (lines * step.LineHeight) + gap + Sum(under, shown);
            var said = Head(lead).Text;
            var cut = said == First ? WordRules.Cut(First, step, Inner, lines, Measure) : said;
            var own = count is not null && !beside && tall + WordRules.Line(12) <= Tall;
            var end = count is not null && !beside && !own && shown == 0 && cut == First
                && (lines == 1 || Words.Align == ContentAlign.Left) && Measure(First, step, Inner).Last + CountRoom(left) <= Inner;
            var y = From(tall + (own ? WordRules.Line(12) : 0));
            var parts = new List<WordPart>();
            var wide = end && lines == 1 ? Inner - CountRoom(left) : Inner;
            var leadPart = new WordPart("lead", cut, step, LeadTone, X, y, wide, lines * step.LineHeight) { Align = Words.Align, Lines = lines };
            y += leadPart.Height;
            if (end && lines > 1)
            {
                parts.Add(leadPart);
                parts.Add(Count(count!, X + Inner - counted, y - step.LineHeight + WordRules.OnBaseline(lead, 12), counted));
            }
            else if (end)
            {
                parts.AddRange(Beside(leadPart, count!, counted, lead));
            }
            else
            {
                parts.Add(leadPart);
            }

            y += gap;
            for (var i = 0; i < shown; i++)
            {
                if (Rest[i].Length == 0)
                {
                    y += quiet.LineHeight;
                    continue;
                }

                var set = Measure(Rest[i], quiet, Inner).Lines;
                var part = new WordPart("rest", Rest[i], quiet, WordTone.Secondary, X, y, Inner, set * quiet.LineHeight) { Align = Words.Align, Lines = set };
                y += part.Height;
                if (i == shown - 1 && beside && count is not null)
                {
                    parts.AddRange(Beside(part, count, counted, under));
                }
                else
                {
                    parts.Add(part);
                }
            }

            if (own)
            {
                parts.Add(Count(count!, X, y, Inner) with { Align = Words.Align });
            }

            return new WordPlan(parts) { LeftOut = left > 0 || cut != First || Measure(cut, step, Inner).Broken };
        }

        /// <summary>[S-21285] The count on a line's baseline: at the right end, or following a centred line at a column's gap.</summary>
        private IEnumerable<WordPart> Beside(WordPart line, string count, double counted, double size)
        {
            var y = line.Y + WordRules.OnBaseline(size, 12);
            if (Words.Align == ContentAlign.Left)
            {
                return [line with { Width = Inner - counted - FamilySpace.ColumnGap }, Count(count, X + Inner - counted, y, counted)];
            }

            var own = Measure.Wide(line.Text, line.Step);
            var total = own + FamilySpace.ColumnGap + counted;
            var x = Words.Align == ContentAlign.Center ? X + Math.Floor((Inner - total) / 2) : X + Inner - total;
            return [line with { X = x, Width = own, Align = ContentAlign.Left }, Count(count, x + own + FamilySpace.ColumnGap, y, counted)];
        }

        /// <summary>[S-21287] No headline: every line alike, one under another, or all on one line where a wide low box says more of them so, or as many larger.</summary>
        public WordPlan Alike()
        {
            if (Measure(First, Lead(12), Inner).Broken && W < 60)
            {
                return Letter();
            }

            var (under, beside) = (Alikes(), OneOf());
            return More(beside, under) || (!More(under, beside) && beside.All("rest").Any() && beside.Of("lead")!.Step.FontSize > under.Of("lead")!.Step.FontSize) ? beside : under;
        }

        /// <summary>Every line on one step under another: 14 (20 in a large box), 12 where 14 does not hold them all, then counted.</summary>
        private WordPlan Alikes()
        {

            var all = Words.Lines;
            double[] sizes = W >= 400 && H >= 200 ? [20, 14, 12] : [14, 12];
            var whole = W < Breaks ? Math.Max(1, all.TakeWhile(l => !Measure(l, Lead(12), Inner).Broken).Count()) : all.Count;
            var size = whole == all.Count ? sizes.FirstOrDefault(s => Heights(s, all.Count) <= Tall && !all.Any(l => Measure(l, Lead(s), Inner).Broken && (W < Breaks || !Measure(l, Lead(12), Inner).Broken))) : 0;
            var shown = whole;
            if (size == 0)
            {
                size = sizes[^1];
                while (shown > 1 && Heights(size, shown) + WordRules.Line(12) > Tall)
                {
                    shown--;
                }

                // As many of them on the larger step, where that holds them too.
                size = sizes.First(s => s == size || (Heights(s, shown) + WordRules.Line(12) <= Tall && !all.Take(shown).Any(l => Measure(l, Lead(s), Inner).Broken)));
            }

            var step = Lead(size);
            var left = Said(all.Skip(shown));
            var most = Math.Max(1, (int)Math.Floor((Tall - (left > 0 ? WordRules.Line(12) : 0)) / step.LineHeight));
            var count = left > 0 && W >= Counts ? Words.More(left) : null;
            var set = all.Take(shown).Select((l, i) => Math.Min(most, Set(l, i, size))).ToList();
            var y = From((set.Sum() * step.LineHeight) + (count is null ? 0 : WordRules.Line(12)));
            var parts = new List<WordPart>();
            var cut = false;
            for (var i = 0; i < shown; i++)
            {
                var tall = set[i] * step.LineHeight;
                if (all[i].Length > 0)
                {
                    var text = i == 0 && Head(size).Text is var said && said != First ? said : WordRules.Cut(all[i], step, Inner, set[i], Measure);
                    cut |= text != all[i] || Measure(text, step, Inner).Broken;
                    parts.Add(new WordPart(i == 0 ? "lead" : "rest", text, step, LeadTone, X, y, Inner, tall) { Align = Words.Align, Lines = set[i] });
                }

                y += tall;
            }

            if (count is not null)
            {
                parts.Add(Count(count, X, y, Inner) with { Align = Words.Align });
            }

            return new WordPlan(parts) { LeftOut = left > 0 || cut };

            int Set(string line, int at, double s) => line.Length == 0 ? 1 : at == 0 ? Lines(s) : Measure(line, Lead(s), Inner).Lines;

            double Heights(double s, int lines) => all.Take(lines).Select((l, i) => Set(l, i, s)).Sum() * WordRules.Line(s);
        }
    }
}
