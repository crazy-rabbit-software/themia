using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>
/// [S-20963] The same ladder for a kind of two directions: never their sum, each direction a headline with a graph of its own scale, both
/// always on the same step, in the same wording and with the same rows. Where one alone has room it is the busier, with its mark. The second's
/// graph and dot are the accent's other step ([S-20954]), whichever kind it is.
/// </summary>
public static partial class MeterLayout
{
    private sealed partial class Pen
    {
        /// <summary>Under it a flat card has no room for its name beside both rates at 14: the name stands over them.</summary>
        private static double NameBeside => G(150);

        private MeterDirection Busier => f.Directions[0].Now >= f.Directions[1].Now ? f.Directions[0] : f.Directions[1];

        private List<MeterRun> Rate(MeterDirection d, MeterStep step, bool brief = false) => Figure([brief ? d.Figure.Shortened : d.Figure], step, Ink);

        private double HeldRate(MeterDirection d, MeterStep step, bool brief = false) => Held([brief ? d.Figure.Shortened : d.Figure], step);

        private static MeterWord Least(MeterDirection d) => Bare(d.Figure);

        public void Pair()
        {
            var bar = room.Bar > 0;
            if (!bar && _w < G(60))
            {
                PairAlone();
            }
            else if (!bar && (_h < G(50) || (!room.Named && _h < CardForms.Head)))
            {
                PairLine();
            }
            else if (!bar && (_w < CardWidth || (_h < RowHeight && room.Named && (_w < NameBeside || !Beside(1))) || (_h < RowHeight && _w < NameBeside)))
            {
                PairNarrow();
            }
            else if (!bar && _h < RowHeight && (room.Named || _w < G(190)))
            {
                PairRow();
            }
            else
            {
                PairCard();
            }
        }

        /// <summary>
        /// Both rates over each other after their marks, in the fullest writing whose mark stands clear of its figure in either direction: whole,
        /// with the brief unit, without one (not where <paramref name="unit"/> wants one); null: not even that has room. The unit goes before the gap.
        /// </summary>
        private List<MeterRun>[]? Marked(double width, bool unit = false)
        {
            foreach (var word in new Func<MeterDirection, MeterWord>[] { d => d.Figure, d => d.Figure.Shortened, unit ? d => d.Figure : Least })
            {
                if (f.Directions.All(d => Wide(d.Mark, MeterStep.Caption) + FamilySpace.S1 + Held([word(d)], MeterStep.CaptionStrong) <= width))
                {
                    return [.. f.Directions.Select(d => Figure([word(d)], MeterStep.CaptionStrong, Ink))];
                }
            }

            return null;
        }

        private void MarkAndRate(string mark, List<MeterRun> rate, double x, double y, double width)
        {
            Text(mark, MeterStep.Caption, ColourRole.TextSecondary, x, y);
            TextAtEnd(rate, x + width, y, Small);
        }

        private void PairAlone()
        {
            if (_w >= 30 && _h >= (4 * Small) + (2 * Gap))
            {
                var units = f.Directions.All(d => HeldRate(d, MeterStep.CaptionStrong, brief: true) <= _w - 3);
                for (var i = 0; i < 2; i++)
                {
                    var d = f.Directions[i];
                    var y = Math.Floor((_h - (4 * Small) - Gap) / 2) + (i * ((2 * Small) + Gap));
                    InTheMiddle([new(d.Mark, MeterStep.Caption, ColourRole.TextSecondary)], y, Small);
                    InTheMiddle(units ? Rate(d, MeterStep.CaptionStrong, brief: true) : Figure([Least(d)], MeterStep.CaptionStrong, Ink), y + Small, Small);
                }

                return;
            }

            if (_w >= G(36) && _h >= G(36) && Marked(_w - (2 * LineSide), unit: true) is not null)
            {
                Stacked();
                return;
            }

            var busy = Busier;
            var brief = _w >= 30 && HeldRate(busy, MeterStep.CaptionStrong, brief: true) <= _w - 3;
            InTheMiddle(brief ? Rate(busy, MeterStep.CaptionStrong, brief: true) : Figure([Least(busy)], Fitting(Least(busy)), Ink), Math.Floor((_h - Small) / 2), Small);
        }

        /// <summary>Both rates over each other at the end, their marks before them, the name beside them where they keep their units.</summary>
        private void Stacked()
        {
            var side = LineSide;
            var width = _w - (2 * side);
            var whole = f.Directions.Max(d => Wide(d.Mark, MeterStep.Caption) + FamilySpace.S1 + HeldRate(d, MeterStep.CaptionStrong));
            var name = First(Names, width - whole - FamilySpace.S1, MeterStep.Caption) ?? string.Empty;
            var each = name.Length > 0 ? whole : width;
            Text(name, MeterStep.Caption, ColourRole.TextSecondary, side, Math.Floor((_h - Small) / 2));
            var rates = Marked(each);
            for (var i = 0; i < 2; i++)
            {
                MarkAndRate(rates is null ? string.Empty : f.Directions[i].Mark, rates?[i] ?? Figure([Least(f.Directions[i])], MeterStep.CaptionStrong, Ink), _w - side - each, Math.Floor(_h / 2) - Small + (i * Small), each);
            }
        }

        private void PairLine()
        {
            var side = LineSide;
            var width = _w - (2 * side);
            var words = false;
            string Mark(MeterDirection d) => words ? d.Name : d.Mark;
            double All(MeterStep figure, MeterStep mark, MeterStep title) => f.Directions.Sum(d => Wide(Mark(d), mark) + Gap + HeldRate(d, figure)) + Between + (Longest.Length > 0 ? Wide(Longest, title) + Side : 0);
            if (_h >= G(36) && All(MeterStep.CaptionStrong, MeterStep.Caption, MeterStep.Caption) > width)
            {
                Stacked();
                return;
            }


            // The larger step comes last, after both names and both rates in words: it never costs one.
            words = true;
            var thin = _h < Row || _w < NameBeside || All(MeterStep.BodyStrong, MeterStep.Body, MeterStep.BodyStrong) > width;
            var (step, word, line) = thin ? (MeterStep.CaptionStrong, MeterStep.Caption, Small) : (MeterStep.BodyStrong, MeterStep.Body, MeterSteps.Line(MeterStep.BodyStrong));
            var nameStep = thin ? MeterStep.Caption : MeterStep.BodyStrong;
            var gap = thin ? FamilySpace.S1 : Gap;
            words = All(step, word, nameStep) <= width;
            var brief = false;
            List<MeterRun> One(MeterDirection d) => [new(Mark(d), word, ColourRole.TextSecondary), .. Rate(d, step, brief)];
            double WideOf(MeterDirection d) => Wide(Mark(d), word) + gap + HeldRate(d, step, brief);
            double DrawnOf(MeterDirection d) => Wide(Mark(d), word) + gap + Wide(Rate(d, step, brief));
            var y = Math.Floor((_h - line) / 2);
            void Put(MeterDirection d, double x)
            {
                var runs = One(d);
                Text([runs[0]], x, y, line);
                TextAtEnd(runs[1..], x + DrawnOf(d), y, line);
            }

            var shown = f.Directions;
            var held = shown.Sum(WideOf) + Between;
            var name = held <= width ? First(Names, width - held - Side, nameStep) ?? string.Empty : string.Empty;

            // Both only with the name: a shorter line says the name and the busier.
            if (held > width || (name.Length == 0 && Shortest.Length > 0))
            {
                // The shortest name: a longer one would be given up for the other rate.
                shown = [Busier];
                brief = f.Directions.Max(WideOf) > width;
                held = f.Directions.Max(WideOf);
                name = Wide(Shortest, nameStep) + Head + held <= width ? Shortest : string.Empty;
                held = WideOf(Busier);
            }

            Text(name, nameStep, ColourRole.TextPrimary, side, y);
            if (name.Length == 0)
            {
                // Nothing beside them: in the middle as they are now.
                var middle = Math.Max(0, Math.Floor((_w - shown.Sum(DrawnOf) - ((shown.Count - 1) * Between)) / 2));
                foreach (var d in shown)
                {
                    Put(d, middle);
                    middle += DrawnOf(d) + Between;
                }

                return;
            }

            // Each at the end of the room it is held, so the last ends at the inset.
            var x = _w - side - held;
            foreach (var d in shown)
            {
                Put(d, x + WideOf(d) - DrawnOf(d));
                x += WideOf(d) + Between;
            }
        }

        private void PairNarrow()
        {
            var side = NarrowSide;
            var width = _w - (2 * side);
            var y = Math.Min(room.Named ? Head + Small + 2 : Gap, _h - (2 * Small) - 1);
            if (room.Named)
            {
                var name = First(Names, width, MeterStep.Caption) ?? Shortest;
                Parts.Add(new MeterText(new(side, Math.Min(Head, y - Small), Math.Min(width, Wide(name, MeterStep.Caption)), Small), [new(name, MeterStep.Caption, ColourRole.TextSecondary)], Cut: true));
            }

            var each = _h >= G(130) ? Math.Floor((_h - y) / 2) : Small;
            var rates = Marked(width);
            for (var i = 0; i < 2; i++)
            {
                var d = f.Directions[i];
                var top = y + (i * each);
                MarkAndRate(rates is null ? string.Empty : d.Mark, rates?[i] ?? Figure([Least(d)], MeterStep.CaptionStrong, Ink), side, top, width);
                if (each > G(40))
                {
                    Graph(d.Plot, 0, top + Small + FamilySpace.S1, _w, each - Small - Gap, second: i > 0);
                }
            }
        }

        /// <summary>What a row of two needs beside the whole name: a column of both rates, or each in a cell of its own from 260 wide.</summary>
        private bool Beside(int cells) => Wide(Longest, MeterStep.BodyStrong) + Side + (cells * G(80)) + ((cells - 1) * Between) <= _w - (2 * _side);

        /// <summary>The narrowest a row's graph stands.</summary>
        private const double GraphLeast = 40;

        /// <summary>
        /// One graph of both directions in the middle of the height, each in its shade and up to its own peak: the first stands on the middle
        /// line, the second hangs from it. On one scale over each other the busier one hides the other, or lies under it.
        /// </summary>
        private void Shared(double x, double wide)
        {
            var (middle, each) = (Math.Floor(_h / 2), Math.Floor(Math.Min(40, _h - 16) / 2));
            Graph(f.Directions[0].Plot, x, middle - each, wide, each);
            Graph(f.Directions[1].Plot, x, middle, wide, each, second: true, hanging: true);
        }

        /// <summary>Whether a graph stands beside each rate in a half this wide.</summary>
        private bool OwnGraph(double half, MeterStep step) => f.Directions.All(d => HeldRate(d, step) + Gap + GraphLeast <= half);

        private void PairRow()
        {
            var width = _w - (2 * _side);
            var plotted = room.Named && f.Directions.All(d => d.Plot is not null);
            var named = Wide(Longest, MeterStep.BodyStrong);

            // The graph between the name and the rates: it never leaves again, so the rates change over to cells of their own only where it stays.
            double Free(double rates) => width - named - Gap - Side - rates;
            var narrow = _w < G(260) || !Beside(2) || (plotted && Free((2 * G(80)) + Between) < GraphLeast);
            var line = MeterSteps.Line(MeterStep.BodyStrong);

            // [S-20968] Under the name what carries it, where the graph keeps its least beside that; an old reading's row says since when, whole beside the rates.
            var rates = narrow ? room.Named ? Math.Min(width, G(80)) : width : (2 * G(80)) + Between;
            var graph = plotted && Free(rates) >= GraphLeast;
            var since = f.Stale is not null ? First(Since, width - Side - rates) : room.Named ? First(f.Contexts, Math.Max(named, width - rates - Side - (graph ? Gap + GraphLeast : 0))) : string.Empty;
            var y = Math.Floor((_h - line - (since.Length > 0 ? Small : 0)) / 2);
            Text(Longest, MeterStep.BodyStrong, ColourRole.TextPrimary, _side, y);
            Text(since, MeterStep.Caption, ColourRole.TextSecondary, _side, y + line);
            var from = _side + Math.Max(named, Wide(since, MeterStep.Caption)) + Gap;
            if (graph && _w - _side - rates - Side - from is >= GraphLeast and var free)
            {
                Shared(from, free);
            }

            for (var i = 0; i < 2; i++)
            {
                var d = f.Directions[i];
                if (narrow)
                {
                    var wide = room.Named ? Math.Min(width, G(80)) : width;
                    var one = f.Directions.All(o => Wide(o.Mark, MeterStep.Caption) + FamilySpace.S1 + HeldRate(o, MeterStep.BodyStrong) <= wide) ? MeterStep.BodyStrong : MeterStep.CaptionStrong;
                    var at = Math.Floor(_h / 2) - line + (i * line);
                    Text(d.Mark, MeterStep.Caption, ColourRole.TextSecondary, _w - _side - wide, at + 2);
                    TextAtEnd(Rate(d, one), _w - _side, at + Math.Floor((line - MeterSteps.Line(one)) / 2), MeterSteps.Line(one));
                    continue;
                }

                var end = _w - _side - ((1 - i) * (G(80) + Between));
                var step = f.Directions.All(o => HeldRate(o, MeterStep.Title) <= G(80)) ? MeterStep.Title : MeterStep.BodyStrong;
                var tall = MeterSteps.Line(MeterStep.Title);
                var top = Math.Floor((_h - tall - Small) / 2);
                TextAtEnd(Rate(d, step), end, top + tall - MeterSteps.Line(step), MeterSteps.Line(step));
                TextAtEnd(d.Name, MeterStep.Caption, ColourRole.TextSecondary, end, top + tall);
            }
        }

        /// <summary>A dot in the graph's shade, and the gap to the label it stands before.</summary>
        private const double Dot = 6, DotRoom = Dot + FamilySpace.S1;

        private void Dotted(double x, double y, int direction) => Parts.Add(new MeterDot(new(Math.Round(x), Math.Round(y + Math.Floor((Small - Dot) / 2)), Dot, Dot), direction > 0));

        /// <summary>
        /// Whether a column beside the other has room for all a direction can say: its name and its peak, the legend, every row. The seam between
        /// the two forms of a tall card is this one width, so neither says what the other cannot.
        /// </summary>
        private bool Full => _full ??= Math.Floor(_w / 2) - (2 * Side) >= f.Directions.Max(d => new[]
        {
            d.Contexts.Where(c => !c.Span).Select(c => Held(c) + DotRoom).DefaultIfEmpty().Max(),
            Wide(f.LegendStart, MeterStep.Caption) + Between + Held(d.PeakAt),
            d.Rows.Select(Needs).DefaultIfEmpty().Max(),
        }.Max());

        private bool? _full;

        /// <summary>A row's least width: its shortest name and its widest value.</summary>
        private double Needs(MeterRow row) => Wide(row.Fact.Names[^1], MeterStep.Body) + FamilySpace.ColumnGap + Wide(row.HeldValue, MeterStep.Body);

        private void PairCard()
        {
            var half = Math.Floor(_h / 2);
            if (!Full && _card >= G(300))
            {
                Lane(0, _side, _side, _w, 0, half);
                Parts.Add(new MeterRule(new(_side, half, _w - (2 * _side), FamilyShape.Hairline)));
                Lane(1, _side, _side, _w, half, _h);
                return;
            }

            // A card too low for graphs under the rates keeps the graph of the row it grew from: one of both beside a column of the rates, and from
            // where a half has room for it one beside each rate.
            var low = room.Bar > 0 && _w >= G(190) && f.Directions.All(d => d.Plot is not null) && _h - Head - Headline < GraphRoom;
            if (_w < G(190) || (low && !OwnGraph(Math.Floor(_w / 2) - (2 * Side), MeterStep.Title)))
            {
                var width = _w - (2 * _side);
                var words = _w >= G(140);
                if (low)
                {
                    // The names give way to the graph, both or neither.
                    double Left(bool named) => width - Side - (f.Directions.Max(d => Wide(named ? d.Name : d.Mark, MeterStep.Caption)) + Side + f.Directions.Max(d => HeldRate(d, MeterStep.Title)));
                    words = Left(true) >= GraphLeast;
                    var free = Left(words);
                    if (free >= GraphLeast)
                    {
                        Shared(_side, free);
                    }

                    width -= free + Side;
                }

                var start = _w - _side - width;
                var each = Math.Min(MeterSteps.Line(MeterStep.Title), Math.Floor(_h / 2));
                var y = Math.Floor(Math.Min(Gap, (_h - (2 * each)) / 2));
                var band = _h >= G(100) ? Math.Floor(_h / 2) : each;
                var step = f.Directions.All(d => HeldRate(d, MeterStep.Title) + Side + Wide(words ? d.Name : d.Mark, MeterStep.Caption) <= width) ? MeterStep.Title
                    : f.Directions.All(d => HeldRate(d, MeterStep.BodyStrong) + FamilySpace.S1 + Wide(words ? d.Name : d.Mark, MeterStep.Caption) <= width) ? MeterStep.BodyStrong : MeterStep.CaptionStrong;
                var dots = band > each && f.Directions.All(d => HeldRate(d, step) + FamilySpace.S1 + Wide(words ? d.Name : d.Mark, MeterStep.Caption) + DotRoom <= width);
                for (var i = 0; i < 2; i++)
                {
                    var d = f.Directions[i];
                    var top = (band > each ? FamilySpace.S1 : y) + (i * band);
                    var line = Math.Min(each, MeterSteps.Line(step));
                    var label = top + Math.Floor((each - Small) / 2) + 2;
                    if (dots)
                    {
                        Dotted(start, label, i);
                    }

                    Text(words ? d.Name : d.Mark, MeterStep.Caption, ColourRole.TextSecondary, start + (dots ? DotRoom : 0), label);
                    TextAtEnd(Rate(d, step), _w - _side, top + Math.Floor((each - line) / 2), line);
                    if (band > each)
                    {
                        Graph(d.Plot, 0, top + each, _w, band - each - FamilySpace.S1, second: i > 0);
                    }
                }

                return;
            }

            var middle = Math.Floor(_w / 2);
            var up = _h < G(66) ? -Math.Min(4, Head - 2) : 0;
            Lane(0, _side, Side, middle, up, _h);
            Parts.Add(new MeterRule(new(middle, 0, FamilyShape.Hairline, _h)));
            Lane(1, Side, _side, _w - middle, up, _h, middle);
        }

        /// <summary>One direction in a column or a band of its own, from <paramref name="top"/> to <paramref name="foot"/>.</summary>
        private void Lane(int index, double left, double right, double wide, double top, double foot, double x = 0)
        {
            var d = f.Directions[index];
            var width = wide - left - right;

            // Both directions are asked with the narrower one's room, so they say the same.
            var shared = Math.Min(width, Math.Floor(_w / 2) >= wide ? wide - (2 * Side) : width);
            var tall = foot - top;
            var aside = room.Bar > 0 && wide < _w && d.Plot is not null && tall - Head - Headline < GraphRoom && OwnGraph(shared, MeterStep.Title);
            var step = f.Directions.All(o => HeldRate(o, MeterStep.Big) <= shared) && (!aside || OwnGraph(shared, MeterStep.Big)) ? MeterStep.Big : MeterStep.Title;
            var line = MeterSteps.Line(step);
            Text(Rate(d, step), x + left, top + Head + Math.Floor((Lead - line) / 2), line);

            if (aside)
            {
                var from = f.Directions.Max(o => HeldRate(o, step)) + Gap;
                Graph(d.Plot, x + left + from, top + Head + 2, width - from, Lead - 4, second: index > 0);
            }

            var beside = wide < _w;
            var (rows, others) = Under(shared, tall, beside);
            var legend = Legended(shared, tall, rows, others);
            var peak = f.Directions.All(o => Wide(f.LegendStart, MeterStep.Caption) + Between + Held(o.PeakAt) <= shared);
            var said = Told(shared, legend, aside || (d.Plot is not null && tall - Head - Headline >= GraphRoom));
            var context = top + Head + Lead;
            if (said >= 0)
            {
                if (d.Plot is not null)
                {
                    Dotted(x + left, context, index);
                }

                Text(d.Contexts[said].Text, MeterStep.Caption, ColourRole.TextSecondary, x + left + (d.Plot is null ? 0 : DotRoom), context);
            }

            var y = context + Small;
            if (rows > 0)
            {
                // One name for one fact: where either direction needs the shorter one, both say it.
                MeterRow Alike(int i) => f.Directions.All(o => Named(o.Rows[i], shared).Fact.Name == o.Rows[i].Fact.Name)
                    ? d.Rows[i] : d.Rows[i] with { Fact = d.Rows[i].Fact with { Name = d.Rows[i].Fact.Names[^1], Shorter = [] } };
                Lines(Enumerable.Range(0, rows).Select(Alike), x + left, y + Head, width);
                y += Head + (rows * Row);
            }

            if (others > 0)
            {
                Text(f.OthersTitle, MeterStep.Caption, ColourRole.TextSecondary, x + left, y + Gap);
                Lines(d.Others.Take(others), x + left, y + Gap + Small, width, own: true);
                y += Gap + Small + (others * Row);
            }

            if (d.Plot is null || foot - y < GraphRoom)
            {
                return;
            }

            if (legend)
            {
                Legends(f.LegendStart, peak ? [d.PeakAt] : [], x + left, y + Gap, width);
                y += Gap + Legend;
            }
            else
            {
                y += Head;
            }

            // The line between the two is the first of the second's DIPs.
            var seam = x > 0 ? FamilyShape.Hairline : 0;
            Graph(d.Plot, x + seam, y, wide - seam, foot - y, legend && peak && d.PeakAt.Text.Length > 0, second: index > 0);
        }

        /// <summary>How many of a direction's facts, from the first on, are whole in <paramref name="width"/> in both: one is added, never one for another.</summary>
        private int Kept(double width) => Enumerable.Range(0, f.Directions.Min(d => d.Rows.Count)).TakeWhile(i => f.Directions.All(d => Needs(d.Rows[i]) <= width)).Count();

        /// <summary>
        /// How many facts a direction has room for under its headline and over its graph, and under all of them how many of the others.
        /// The first, an amount, stands only where the legend says of what span it is. A column too narrow for all of them has none: the card
        /// changes over to one under the other at a height where neither half has room for one yet, and a larger card never says less.
        /// </summary>
        private (int Rows, int Others) Under(double width, double tall, bool beside)
        {
            if (!Full && beside)
            {
                return (0, 0);
            }

            var kept = Kept(width);
            var rows = Math.Min(Math.Max(0, (int)Math.Floor((tall - G(116)) / Row)), kept);
            if (f.Directions.Any(d => d.Plot is not null) && !Legended(width, tall, rows, 0))
            {
                rows = 0;
            }

            var left = tall - Head - Headline - (rows > 0 ? Head + (rows * Row) : 0);
            var others = rows == kept && width >= G(140) ? Math.Clamp((int)Math.Floor((left - G(104)) / Row), 0, f.Directions.Min(d => d.Others.Count)) : 0;
            return (rows, others);
        }

        /// <summary>Whether the graph under so many facts has its legend: whole, in both directions or in neither; when the peak was joins it where both have room for that too.</summary>
        private bool Legended(double width, double tall, int rows, int others)
            => f.Directions.All(d => d.Plot is not null && Wide(f.LegendStart, MeterStep.Caption) <= width)
                && tall - Head - Headline - (rows > 0 ? Head + (rows * Row) : 0) - (others > 0 ? Gap + Small + (others * Row) : 0) >= (rows > 0 ? G(52) : G(72));

        /// <summary>The longest wording of the context: under it a legend says the span, so the context does not.</summary>
        private int FirstTold(bool legend)
        {
            var last = f.Directions.Min(o => o.Contexts.Count) - 1;
            return legend ? Enumerable.Range(0, last + 1).FirstOrDefault(i => f.Directions.All(o => !o.Contexts[i].Span), last) : Math.Min(0, last);
        }

        /// <summary>Which wording of the context both directions have room for; -1: a direction has none.</summary>
        private int Told(double width, bool legend, bool graph)
        {
            var last = f.Directions.Min(o => o.Contexts.Count) - 1;
            return last < 0 ? last : Enumerable.Range(FirstTold(legend), last + 1 - FirstTold(legend)).FirstOrDefault(i => f.Directions.All(o => (legend || Timed(o.Contexts[i], graph)) && Held(o.Contexts[i]) + DotRoom <= width), last);
        }
    }
}
