using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>
/// [S-20963] The same ladder for a kind of two directions: never their sum, each direction a headline with a graph of its own scale, both
/// always on the same step, in the same wording and with the same rows. Where one alone has room it is the busier, with its mark.
/// </summary>
public static partial class MeterLayout
{
    private sealed partial class Pen
    {
        /// <summary>Under it a flat card has no room for its name beside both rates at 14: the name stands over them.</summary>
        private static double NameBeside => G(150);

        private MeterDirection Busier => f.Directions[0].Now >= f.Directions[1].Now ? f.Directions[0] : f.Directions[1];

        private static List<MeterRun> Rate(MeterDirection d, MeterStep step, bool brief = false) => Figure([brief ? Brief(d.Figure) : d.Figure], step, ColourRole.TextPrimary);

        private double HeldRate(MeterDirection d, MeterStep step, bool brief = false) => Held([brief ? Brief(d.Figure) : d.Figure], step);

        private static MeterWord Least(MeterDirection d) => new(d.Figure.Least ?? d.Figure.Value);

        public void Pair()
        {
            var bar = room.Bar > 0;
            if (!bar && _w < G(60))
            {
                PairAlone();
            }
            else if (!bar && (_h < G(50) || (!room.Named && _w >= CardWidth && _h < CardForms.Head)))
            {
                PairLine();
            }
            else if (!bar && (_w < CardWidth || (_w < NameBeside && _h < RowHeight)))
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

        private void MarkAndRate(MeterDirection d, string mark, List<MeterRun> rate, double x, double y, double width)
        {
            Text(mark, MeterStep.Caption, ColourRole.TextSecondary, x, y);
            TextAtEnd(rate, x + width, y, Small);
        }

        private void PairAlone()
        {
            var least = f.Directions.Select(d => Figure([Least(d)], MeterStep.CaptionStrong, ColourRole.TextPrimary)).ToList();
            if (_w >= 30 && _h >= G(120))
            {
                var half = Math.Floor(_h / 2);
                for (var i = 0; i < 2; i++)
                {
                    var y = (i * half) + Head;
                    InTheMiddle([new(f.Directions[i].Mark, MeterStep.Caption, ColourRole.TextSecondary)], y, Small);
                    InTheMiddle(least[i], y + Small, Small);
                    Graph(f.Directions[i].Plot, 0, y + (2 * Small) + Head, _w, half - (2 * Small) - (2 * Head));
                }

                return;
            }

            if (_w >= G(36) && _h >= G(36))
            {
                var side = Math.Min(3, _side);
                for (var i = 0; i < 2; i++)
                {
                    MarkAndRate(f.Directions[i], f.Directions[i].Mark, least[i], side, Math.Floor(_h / 2) - Small + (i * Small), _w - (2 * side));
                }

                return;
            }

            var busy = Busier;
            var brief = _w >= 30 && HeldRate(busy, MeterStep.CaptionStrong, brief: true) <= _w - 3;
            InTheMiddle(brief ? Rate(busy, MeterStep.CaptionStrong, brief: true) : Figure([Least(busy)], MeterStep.CaptionStrong, ColourRole.TextPrimary), Math.Floor((_h - Small) / 2), Small);
        }

        private void PairLine()
        {
            var thin = _h < Row || _w < NameBeside;
            var (step, word, line) = thin ? (MeterStep.CaptionStrong, MeterStep.Caption, Small) : (MeterStep.BodyStrong, MeterStep.Body, MeterSteps.Line(MeterStep.BodyStrong));
            var nameStep = thin ? MeterStep.Caption : MeterStep.BodyStrong;
            var side = _w < CardWidth ? Math.Min(3, _side) : _side;
            var (width, gap) = (_w - (2 * side), thin ? FamilySpace.S1 : Gap);
            var brief = false;
            List<MeterRun> One(MeterDirection d) => [new(_w >= G(260) ? d.Name : d.Mark, word, ColourRole.TextSecondary), .. Rate(d, step, brief)];
            double WideOf(MeterDirection d) => Wide(_w >= G(260) ? d.Name : d.Mark, word) + gap + HeldRate(d, step, brief);
            var y = Math.Floor((_h - line) / 2);
            void Put(MeterDirection d, double x)
            {
                var runs = One(d);
                Text([runs[0]], x, y, line);
                Text(runs[1..], x + Wide(runs[0].Text, word) + gap, y, line);
            }

            var shown = f.Directions;
            var held = shown.Sum(WideOf) + Between;
            var name = held <= width ? First(Names, width - held - Side, nameStep) ?? string.Empty : string.Empty;
            if (held > width)
            {
                shown = [Busier];
                brief = WideOf(Busier) > width;
                held = WideOf(Busier);
                name = First(Names, width - held - Head, nameStep) ?? string.Empty;
            }

            Text(name, nameStep, ColourRole.TextPrimary, side, y);
            var x = name.Length > 0 ? _w - side - held : Math.Max(0, Math.Floor((_w - held) / 2));
            foreach (var d in shown)
            {
                Put(d, x);
                x += WideOf(d) + Between;
            }
        }

        private void PairNarrow()
        {
            var side = _w < CardWidth ? Math.Min(Gap, _side) : _side;
            var width = _w - (2 * side);
            var y = Math.Min(room.Named ? Head + Small + 2 : Gap, _h - (2 * Small) - 1);
            if (room.Named)
            {
                var name = First(Names, width, MeterStep.Caption) ?? Shortest;
                Parts.Add(new MeterText(new(side, Math.Min(Head, y - Small), Math.Min(width, Wide(name, MeterStep.Caption)), Small), [new(name, MeterStep.Caption, ColourRole.TextSecondary)], Cut: true));
            }

            var each = _h >= G(120) ? Math.Floor((_h - y) / 2) : Small;
            for (var i = 0; i < 2; i++)
            {
                var d = f.Directions[i];
                var top = y + (i * each);
                MarkAndRate(d, d.Mark, Rate(d, MeterStep.CaptionStrong, brief: true), side, top, width);
                if (each > G(40))
                {
                    Graph(d.Plot, 0, top + Small + FamilySpace.S1, _w, each - Small - Gap);
                }
            }
        }

        private void PairRow()
        {
            var narrow = _w < G(260);
            var width = _w - (2 * _side);
            var cell = narrow ? Math.Min(width, G(80)) : G(80);
            var taken = narrow ? cell + Side : (2 * cell) + Between + Side;
            var line = MeterSteps.Line(MeterStep.BodyStrong);
            if (room.Named)
            {
                var name = First(Names, width - taken, MeterStep.BodyStrong) ?? Shortest;
                var context = narrow ? string.Empty : First(f.SmallContexts, width - taken);
                var y = Math.Floor((_h - line - (context.Length > 0 ? Small : 0)) / 2);
                if (Wide(name, MeterStep.BodyStrong) <= width - taken)
                {
                    Text(name, MeterStep.BodyStrong, ColourRole.TextPrimary, _side, y);
                }

                Text(context, MeterStep.Caption, ColourRole.TextSecondary, _side, y + line);
            }

            for (var i = 0; i < 2; i++)
            {
                var d = f.Directions[i];
                if (narrow)
                {
                    var wide = room.Named ? cell : width;
                    var whole = Wide(d.Mark, MeterStep.Caption) + FamilySpace.S1 + HeldRate(d, MeterStep.BodyStrong) <= wide;
                    var at = Math.Floor(_h / 2) - line + (i * line);
                    Text(d.Mark, MeterStep.Caption, ColourRole.TextSecondary, _w - _side - wide, at + 2);
                    TextAtEnd(Rate(d, MeterStep.BodyStrong, brief: !whole), _w - _side, at, line);
                    continue;
                }

                var x = _w - _side - (2 * cell) - Between + (i * (cell + Between));
                var step = f.Directions.All(o => HeldRate(o, MeterStep.Title) <= cell) ? MeterStep.Title : MeterStep.BodyStrong;
                var tall = MeterSteps.Line(MeterStep.Title);
                var top = Math.Floor((_h - tall - Small) / 2);
                Text(Rate(d, step), x, top + tall - MeterSteps.Line(step), MeterSteps.Line(step));
                Text(d.Name, MeterStep.Caption, ColourRole.TextSecondary, x, top + tall);
            }
        }

        private void PairCard()
        {
            var half = Math.Floor(_h / 2);
            if (_card >= G(220) && (_w < G(260) || Facts(Math.Floor(_w / 2) - (2 * Side), _h) < Facts(_w - (2 * _side), half)))
            {
                Lane(0, _side, _side, _w, 0, half);
                Parts.Add(new MeterRule(new(_side, half, _w - (2 * _side), FamilyShape.Hairline)));
                Lane(1, _side, _side, _w, half, _h);
                return;
            }

            if (_w < G(190))
            {
                var width = _w - (2 * _side);
                var each = Math.Min(MeterSteps.Line(MeterStep.Title), Math.Floor(_h / 2));
                var y = Math.Floor(Math.Min(Gap, (_h - (2 * each)) / 2));
                var words = _w >= G(140);
                var step = f.Directions.All(d => HeldRate(d, MeterStep.Title) + Side + Wide(words ? d.Name : d.Mark, MeterStep.Caption) <= width) ? MeterStep.Title : MeterStep.BodyStrong;
                for (var i = 0; i < 2; i++)
                {
                    var d = f.Directions[i];
                    var top = y + (i * each);
                    var line = Math.Min(each, MeterSteps.Line(step));
                    Text(words ? d.Name : d.Mark, MeterStep.Caption, ColourRole.TextSecondary, _side, top + Math.Floor((each - Small) / 2) + 2);
                    TextAtEnd(Rate(d, step), _w - _side, top + Math.Floor((each - line) / 2), line);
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
            var step = f.Directions.All(o => HeldRate(o, MeterStep.Big) <= shared) ? MeterStep.Big : MeterStep.Title;
            var line = MeterSteps.Line(step);
            Text(Rate(d, step), x + left, top + Head + Math.Floor((Lead - line) / 2), line);

            var kept = Kept(shared);
            var (rows, others) = Under(shared, tall);

            var last = f.Directions.Min(o => o.Contexts.Count) - 1;
            var said = Enumerable.Range(0, last + 1).FirstOrDefault(i => f.Directions.All(o => Held(o.Contexts[i]) <= shared), last);
            var context = top + Head + Lead;
            if (said >= 0)
            {
                Text(d.Contexts[said].Text, MeterStep.Caption, ColourRole.TextSecondary, x + left, context);
            }

            if (said == 0 && rows < 2 && f.Directions.All(o => Held(o.Contexts[0]) + Between + Wide(FigureTemplate.Of(o.Moved), MeterStep.Caption) <= shared))
            {
                TextAtEnd(d.Moved, MeterStep.Caption, ColourRole.TextTertiary, x + wide - right, context);
            }

            var y = context + Small;
            if (rows > 0)
            {
                Lines(kept.Take(rows).Select(i => d.Rows[i]), x + left, y + Head, width);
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

            var legend = foot - y >= G(72);
            if (legend)
            {
                Legends(f.LegendStart, [d.PeakAt], x + left, y + Gap, width);
                y += Gap + Legend;
            }
            else
            {
                y += Head;
            }

            // The line between the two is the first of the second's DIPs.
            var seam = x > 0 ? FamilyShape.Hairline : 0;
            Graph(d.Plot, x + seam, y, wide - seam, foot - y, legend);
        }

        /// <summary>The rows whose name and widest value are whole in <paramref name="width"/> in both directions, by their place.</summary>
        private List<int> Kept(double width) => [.. Enumerable.Range(0, f.Directions.Min(d => d.Rows.Count))
            .Where(i => f.Directions.All(d => Wide(d.Rows[i].Short ?? d.Rows[i].Fact.Name, MeterStep.Body) + FamilySpace.ColumnGap + Wide(FigureTemplate.Of(d.Rows[i].Fact.Values[0].Text), MeterStep.Body) <= width))];

        /// <summary>How many facts a direction has room for under its headline and over its graph, and under all of them how many of the others.</summary>
        private (int Rows, int Others) Under(double width, double tall)
        {
            var kept = Kept(width).Count;
            var rows = tall >= G(160) ? Math.Clamp((int)Math.Floor((tall - G(132)) / Row), 0, kept) : 0;
            var left = tall - Head - Headline - (rows > 0 ? Head + (rows * Row) : 0);
            var others = rows == kept && width >= G(140) ? Math.Clamp((int)Math.Floor((left - G(144)) / Row), 0, f.Directions.Min(d => d.Others.Count)) : 0;
            return (rows, others);
        }

        private int Facts(double width, double tall)
        {
            var (rows, others) = Under(width, tall);
            return rows + others;
        }
    }
}
