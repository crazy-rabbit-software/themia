using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>
/// [S-20959]..[S-20963] The arrangement of every system meter, the one place that says which facts a card of a size says and where they stand:
/// a figure alone, a line, a narrow card, a row, then the card with its headline, graph and rows. A kind with two directions
/// has the same steps with both in them (<c>MeterLayout.Pair.cs</c>). Pure; the view draws what it returns.
/// </summary>
public static partial class MeterLayout
{
    /// <summary>[S-20959] A new card: two with their gap are as tall as a list of eight thin rows.</summary>
    public static readonly WidgetSizing Natural = WidgetSizing.Of(300, 130 - HeadLayout.NaturalBand);

    /// <summary>[S-20959] The least body the title bar stands over: under 100 wide or 90 high the name stands in the body.</summary>
    public static HeadItem Body => new(CardWidth, RowHeight - HeadLayout.NaturalBand, Own: true);

    /// <summary>From here on a card has its headline, over the lists' title bar.</summary>
    private static double CardWidth => CardForms.Narrow;

    private static double RowHeight => HeadLayout.NaturalBand + CardForms.Head;

    private const double Side = FamilySpace.Inset;

    /// <summary>A length that holds text, at the user's text size.</summary>
    private static double G(double length) => CardForms.Of(length);

    private const double Gap = FamilySpace.S2;

    /// <summary>Between two texts of one line.</summary>
    private const double Between = FamilySpace.S4;

    private static double Row => CardForms.Row;

    /// <summary>From the body's top to the headline.</summary>
    private const double Head = 6;

    private const double TrackLine = FamilyShape.Track;

    /// <summary>A graph's least height with its air, and with its legend.</summary>
    private const double GraphRoom = 28;

    /// <summary>The widest rows a card of two columns has.</summary>
    private static double Column => G(276);

    private static double TwoColumns => G(560);

    /// <summary>The least width of a legend, of rows, and of a graph beside the headline.</summary>
    private static double Legible => G(180);

    private static double Small => MeterSteps.Line(MeterStep.Caption);

    private static double Lead => MeterSteps.Line(MeterStep.Big);

    /// <summary>The headline's height: the figure and its context.</summary>
    private static double Headline => Lead + Small;

    /// <summary>A legend with the least gap under it.</summary>
    private static double Legend => Small + FamilySpace.S1;

    public static MeterFace Fit(MeterFacts facts, MeterRoom room, MeterRuler ruler)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(ruler);
        var pen = new Pen(facts, room, ruler);
        if (facts.Directions.Count > 1)
        {
            pen.Pair();
        }
        else if (room.Bar <= 0 && room.Width < G(60))
        {
            pen.Alone();
        }
        else if (room.Bar <= 0 && (room.Height < G(50) || (!room.Named && room.Width >= CardWidth && room.Height < CardForms.Head)))
        {
            pen.Line();
        }
        else if (room.Bar <= 0 && room.Width < CardWidth)
        {
            pen.Narrow();
        }
        else if (room.Bar <= 0 && room.Height < RowHeight && room.Named)
        {
            pen.InARowOrNarrow();
        }
        else
        {
            pen.Card();
        }

        return new MeterFace(pen.Parts, pen.Programs);
    }

    /// <summary>[S-20960] Rolled up: the figure in the title bar, a lead that is another fact before it ("3 h 41 min left  78%"); both directions with their names.</summary>
    public static IReadOnlyList<MeterRun> Overview(MeterFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        static MeterRun Quiet(string text) => new(text, MeterStep.Caption, ColourRole.TextSecondary);
        var runs = new List<MeterRun>();
        if (facts is { Bare: false, Directions.Count: > 0 })
        {
            foreach (var d in facts.Directions)
            {
                runs.AddRange([Quiet((runs.Count > 0 ? "   " : string.Empty) + d.Name + " "), new(d.Figure.Value, MeterStep.CaptionStrong, ColourRole.TextPrimary), Quiet(d.Figure.Unit)]);
            }

            return runs;
        }

        if (facts is { Bare: false, FigureAtEnd: true, Lead: { } lead })
        {
            runs.Add(Quiet(string.Concat(lead.Select(w => w.Value + w.Unit)) + "   "));
        }

        runs.AddRange([new(facts.Figure.Value, MeterStep.CaptionStrong, facts.Role), Quiet(facts.Figure.Unit)]);
        return runs;
    }

    /// <summary>One card being laid: the facts, the body, and the parts so far.</summary>
    private sealed partial class Pen(MeterFacts f, MeterRoom room, MeterRuler ruler)
    {
        private readonly double _w = Math.Floor(room.Width);
        private readonly double _h = Math.Floor(Math.Max(0, room.Height - room.Bar));

        /// <summary>The card's height, which the steps are counted by.</summary>
        private readonly double _card = Math.Floor(room.Height);

        /// <summary>What is written stands this far in from the card's sides.</summary>
        private readonly double _side = room.Edgeless ? 0 : Side;

        public List<MeterPart> Parts { get; } = [];

        public int Programs { get; private set; }

        private MeterPlot? Plot => f.Bare ? null : f.Plot;

        private double? Share => f.Bare ? null : f.Share;

        /// <summary>The name's wordings, longest first; none where nothing may name the card.</summary>
        private IReadOnlyList<string> Names => room.Named ? [f.Title, .. f.ShortTitles] : [];

        private string Shortest => Names.Count > 0 ? Names[^1] : string.Empty;

        // ---- a text --------------------------------------------------------------------------------

        private double Wide(string text, MeterStep step) => text.Length == 0 ? 0 : Math.Ceiling(ruler(text, step));

        private double Wide(IReadOnlyList<MeterRun> runs) => runs.Sum(r => Wide(r.Text, r.Step));

        private string? First(IEnumerable<string> wordings, double width, MeterStep step) => wordings.FirstOrDefault(t => Wide(t, step) <= width);

        /// <summary>The longest wording that is whole at its widest; empty: none is.</summary>
        private string First(IEnumerable<MeterWording> wordings, double width, MeterStep step = MeterStep.Caption)
            => wordings.Where(t => Held(t, step) <= width).Select(t => t.Text).FirstOrDefault() ?? string.Empty;

        private double Held(MeterWording text, MeterStep step = MeterStep.Caption) => Math.Max(Wide(text.Held, step), Wide(text.Text, step));

        private void Text(IReadOnlyList<MeterRun> runs, double x, double y, double line)
        {
            var wide = Wide(runs);
            if (wide > 0)
            {
                Parts.Add(new MeterText(new(Math.Round(x), Math.Round(y), wide, line), runs));
            }
        }

        private void Text(string text, MeterStep step, ColourRole role, double x, double y) => Text([new(text, step, role)], x, y, MeterSteps.Line(step));

        private void TextAtEnd(IReadOnlyList<MeterRun> runs, double end, double y, double line) => Text(runs, end - Wide(runs), y, line);

        private void TextAtEnd(string text, MeterStep step, ColourRole role, double end, double y) => Text(text, step, role, end - Wide(text, step), y);

        private void InTheMiddle(IReadOnlyList<MeterRun> runs, double y, double line) => Text(runs, Math.Max(0, Math.Floor((_w - Wide(runs)) / 2)), y, line);

        /// <summary>A figure with its unit on the step's own smaller one.</summary>
        private static List<MeterRun> Figure(IEnumerable<MeterWord> words, MeterStep step, ColourRole role, MeterStep? unit = null)
        {
            var small = unit ?? (step is MeterStep.Caption or MeterStep.CaptionStrong ? MeterStep.Caption : MeterStep.Body);
            var runs = new List<MeterRun>();
            foreach (var word in words)
            {
                runs.Add(new(word.Value, step, role));
                if (word.Unit.Length > 0)
                {
                    runs.Add(new(word.Unit, small, ColourRole.TextSecondary));
                }
            }

            return runs;
        }

        /// <summary>The room a figure is held: its digits at their widest.</summary>
        private double Held(IEnumerable<MeterWord> words, MeterStep step, MeterStep? unit = null)
            => Wide(Figure(words.Select(w => w with { Value = w.Held ?? FigureTemplate.Of(w.Value) }), step, ColourRole.TextPrimary, unit));

        private static MeterWord Brief(MeterWord word) => word.Brief is { } unit ? word with { Unit = unit } : word;

        private void Track(double share, ColourRole role, double x, double y, double width)
            => Parts.Add(new MeterTrack(new(Math.Round(x), Math.Round(y), Math.Floor(width), TrackLine), Math.Clamp(share, 0, 1), role is ColourRole.Caution or ColourRole.Critical ? role : ColourRole.Accent));

        private void Graph(MeterPlot? plot, double x, double y, double width, double height, bool marked = false)
        {
            if (plot is not null && width >= 1 && height > 2 * MeterPlots.Air)
            {
                Parts.Add(new MeterGraph(new(Math.Round(x), Math.Round(y), Math.Floor(width), Math.Floor(height)), plot, marked));
            }
        }

        // ---- [S-20953] the rows ----------------------------------------------------------------------

        /// <summary>A name in the longest wording that is whole beside its value.</summary>
        private MeterRow Named(MeterRow row, double width)
        {
            var left = width - (row.Fact.Led ? FamilyShape.Icon + FamilySpace.GlyphGap : 0) - FamilySpace.ColumnGap - row.Fact.Values.Select(v => Wide(v.Text, MeterStep.Body)).DefaultIfEmpty(0).Last();
            return row.Short is { } brief && Wide(row.Fact.Name, MeterStep.Body) > left ? row with { Fact = row.Fact with { Name = brief } } : row;
        }

        private void Lines(IEnumerable<MeterRow> rows, double x, double y, double width, bool own = false)
        {
            MeterRow[] shown = [.. rows.Select(r => Named(r, width))];
            if (shown.Length > 0)
            {
                Parts.Add(new MeterLines(new(x, y, width, shown.Length * Row), shown));
                Programs += own ? shown.Length : 0;
            }
        }

        // ---- [S-20959] under 60 wide: the figure -------------------------------------------------------

        public void Alone()
        {
            var room = _w - 3;
            var figure = _w >= 30 ? new[] { f.Figure, Brief(f.Figure) }.FirstOrDefault(t => Held([t], MeterStep.CaptionStrong) <= room) : null;
            figure ??= new MeterWord(f.Figure.Least ?? f.Figure.Value);
            var name = _w >= 30 && _h >= G(40) ? First(Names, _w - 4, MeterStep.Caption) : null;
            var tall = name is null ? Small : 2 * Small;
            var graph = _h >= 120 && Plot is not null;
            var y = graph ? Head : Math.Floor((_h - tall) / 2);
            if (name is not null)
            {
                InTheMiddle([new(name, MeterStep.Caption, ColourRole.TextSecondary)], y, Small);
            }

            InTheMiddle(Figure([figure], MeterStep.CaptionStrong, f.Role), y + tall - Small, Small);
            if (graph)
            {
                Graph(Plot, 0, y + tall + Gap, _w, _h - y - tall - Gap);
            }
        }

        // ---- [S-20959] under 50 high: one line ---------------------------------------------------------

        public void Line()
        {
            var thin = _h < Row;
            var (step, line) = thin ? (MeterStep.CaptionStrong, Small) : (MeterStep.BodyStrong, MeterSteps.Line(MeterStep.BodyStrong));
            var nameStep = thin ? MeterStep.Caption : MeterStep.BodyStrong;
            var side = _w < CardWidth ? Math.Min(3, _side) : _side;
            var (room, gap) = (_w - (2 * side), _w < Legible ? FamilySpace.S1 : Side);
            var brief = Brief(f.Figure);
            var (name, figure) = Names.Select(n => (Name: n, Figure: f.Figure)).Append((Name: Shortest, Figure: brief))
                .Where(t => t.Name.Length > 0 && Wide(t.Name, nameStep) + gap + Held([t.Figure], step) <= room)
                .Append((Name: string.Empty, Figure: f.Figure))
                .First();
            var y = Math.Floor((_h - line) / 2);
            var value = Figure([figure], step, f.Role);
            var held = Held([figure], step);
            var slot = _w >= G(400) && Plot is not null ? Math.Floor(0.3 * _w) : 0;
            var from = name.Length > 0 ? Wide(name, nameStep) + gap : 0;
            var left = room - from - held - Side - (slot > 0 ? slot + FamilySpace.S6 : 0);
            var context = left > 40 ? First([.. f.LegendContexts ?? [], .. f.SmallContexts, .. f.Contexts], left) : string.Empty;
            if (name.Length == 0 && context.Length == 0)
            {
                InTheMiddle(value, y, line);
                return;
            }

            Text(name, nameStep, ColourRole.TextPrimary, side, y);
            Text(context, MeterStep.Caption, ColourRole.TextSecondary, side + from, y + (thin ? 0 : 2));
            TextAtEnd(value, _w - side, y, line);
            if (slot > 0)
            {
                Graph(Plot, _w - side - G(84) - slot, 3, slot, _h - 6);
            }
        }

        // ---- [S-20959] 60 to 99 wide -------------------------------------------------------------------

        public void Narrow()
        {
            var side = _w < CardWidth ? Math.Min(Gap, _side) : _side;
            var width = _w - (2 * side);
            var name = Names.Count == 0 ? string.Empty : First(Names, width, MeterStep.Caption) ?? Shortest;
            var one = Held([f.Figure], MeterStep.Title, MeterStep.Caption) <= width;
            var tall = _h >= G(110);
            var top = name.Length > 0 ? Head + Small : Side;
            var own = f.Bare ? _h >= top + MeterSteps.Line(MeterStep.Title) + Small ? First(f.Contexts, width) : string.Empty : tall ? First([.. f.SmallContexts, .. f.Contexts], width) : string.Empty;
            var two = !one && own.Length == 0 && f.Figure.Unit.Length > 0 && _h >= top + (2 * Small) + 4;
            var y = top - (two ? 2 : 0);
            if (name.Length > 0)
            {
                Parts.Add(new MeterText(new(side, two ? 4 : Head, Math.Min(width, Wide(name, MeterStep.Caption)), Small), [new(name, MeterStep.Caption, ColourRole.TextSecondary)], Cut: true));
            }

            var foot = y;
            if (one)
            {
                Text(Figure([f.Figure], MeterStep.Title, f.Role, MeterStep.Caption), side, y, MeterSteps.Line(MeterStep.Title));
                foot += MeterSteps.Line(MeterStep.Title);
            }
            else
            {
                var figure = two || Held([f.Figure], MeterStep.BodyStrong, MeterStep.Caption) > width ? Brief(f.Figure) : f.Figure;
                Text(two ? [new(f.Figure.Value, MeterStep.BodyStrong, f.Role)] : Figure([figure], MeterStep.BodyStrong, f.Role, MeterStep.Caption), side, y + 2, MeterSteps.Line(MeterStep.BodyStrong));
                foot += Small + Gap;
            }

            if (two)
            {
                Text(f.Figure.Unit.Trim(), MeterStep.Caption, ColourRole.TextSecondary, side, y + 2 + MeterSteps.Line(MeterStep.BodyStrong));
                foot += Side + 2;
            }

            if (own.Length > 0)
            {
                Text(own, MeterStep.Caption, ColourRole.TextSecondary, side, foot - (one ? 0 : 2));
                foot += Small;
            }
            else if (Share is { } share && _h - foot >= Gap)
            {
                Track(share, f.Role, side, Math.Min(foot + 1, _h - Gap), width);
            }

            if (tall)
            {
                Graph(Plot, 0, foot + Gap, _w, _h - foot - Gap);
            }
        }

        // ---- [S-20959] 50 to 89 high: a row --------------------------------------------------------------

        /// <summary>A row while the name stands beside the figure, else the name over it.</summary>
        public void InARowOrNarrow()
        {
            if (Wide(Shortest, MeterStep.BodyStrong) + Side + Held([f.Figure], MeterStep.Title) <= _w - (2 * _side))
            {
                InARow();
            }
            else
            {
                Narrow();
            }
        }

        private void InARow()
        {
            var middle = _w >= G(280) && !f.Bare;
            var width = _w - (2 * _side);
            var big = Wide(Shortest, MeterStep.BodyStrong) + Side + Held([f.Figure], MeterStep.Big) <= width;
            var step = big ? MeterStep.Big : MeterStep.Title;
            var room = middle ? Math.Floor(Math.Max(G(108), (_w * 0.4) - 24)) : width - Held([f.Figure], step) - Side;
            var name = First(Names, room, MeterStep.BodyStrong) ?? Shortest;
            var context = First([.. f.SmallContexts, .. f.Contexts], room);
            var line = MeterSteps.Line(MeterStep.BodyStrong);
            var y = Math.Floor((_h - line - (context.Length > 0 ? Small : 0)) / 2);
            Text(name, MeterStep.BodyStrong, ColourRole.TextPrimary, _side, y);
            Text(context, MeterStep.Caption, ColourRole.TextSecondary, _side, y + line);
            TextAtEnd(Figure([f.Figure], step, f.Role), _w - _side, Math.Floor((_h - MeterSteps.Line(step)) / 2), MeterSteps.Line(step));
            var (from, to) = (_side + room + Gap, _w - _side - G(104));
            if (!middle || to - from < 40)
            {
                return;
            }

            if (Plot is { } plot && !f.TrackInRow)
            {
                Graph(plot, from, Math.Floor(_h / 2) - 16, to - from, 32);
            }
            else if (Share is { } share)
            {
                Track(share, f.Role, from, Math.Floor(_h / 2) - 2, to - from);
            }
        }

        // ---- [S-20960] the card --------------------------------------------------------------------------

        private double Top => _h < G(66) ? Math.Max(2, Math.Floor((_h - Headline) / 2)) : Head;

        /// <summary>The headline: the lead, the share at its end, the context and what stands at its end, each in the longest wording that is whole.</summary>
        private void Words(double width, IReadOnlyList<MeterWording> contexts, IReadOnlyList<MeterWording> asides, bool share, double y)
        {
            var lead = f.Lead ?? [f.Figure];
            var step = MeterStep.Big;
            share &= f.FigureAtEnd && !f.Bare;
            var end = share ? Held([f.Figure], MeterStep.Title) + Side : 0;
            if (Held(lead, step) + end > width && f.ShortLead is { } brief)
            {
                (lead, contexts) = (brief, f.ShortLeadContexts);
                share &= Held(lead, step) + end <= width;
            }

            if (Held(lead, step) > width)
            {
                step = MeterStep.Title;
            }

            var line = MeterSteps.Line(step);
            Text(Figure(lead, step, f.Role), _side, y + Math.Floor((Lead - line) / 2), line);
            if (share)
            {
                TextAtEnd(Figure([f.Figure], MeterStep.Title, ColourRole.TextPrimary), _side + width, y + Head, MeterSteps.Line(MeterStep.Title));
            }

            Contexts(contexts, asides, _side, y + Lead, width);
        }

        private void Contexts(IReadOnlyList<MeterWording> contexts, IReadOnlyList<MeterWording> asides, double x, double y, double width)
        {
            foreach (var context in contexts)
            {
                foreach (var aside in asides)
                {
                    if (Held(context) + Between + Held(aside) <= width)
                    {
                        Text(context.Text, MeterStep.Caption, ColourRole.TextSecondary, x, y);
                        TextAtEnd(aside.Text, MeterStep.Caption, ColourRole.TextTertiary, x + width, y);
                        return;
                    }
                }

                if (Held(context) <= width)
                {
                    Text(context.Text, MeterStep.Caption, ColourRole.TextSecondary, x, y);
                    return;
                }
            }
        }

        /// <summary>The graph to the foot, over it its legend where <paramref name="legend"/> says so.</summary>
        private void ToTheFoot(double x, double y, double width, bool legend)
        {
            if (Plot is null)
            {
                return;
            }

            if (legend)
            {
                Legends(f.LegendStart, f.LegendEnds, x + _side, y, width - (2 * _side));
                y += Legend;
            }

            Graph(Plot, x, y, width, _h - y, legend);
        }

        private void Legends(string start, IReadOnlyList<MeterWording> ends, double x, double y, double width)
        {
            Text(start, MeterStep.Caption, ColourRole.TextTertiary, x, y);
            TextAtEnd(First(ends, width - Wide(start, MeterStep.Caption) - Between), MeterStep.Caption, ColourRole.TextTertiary, x + width, y);
        }

        private void Titled(double x, double y, double width) => Text(First(f.ProgramsTitles, width), MeterStep.Caption, ColourRole.TextSecondary, x, y);

        private enum Below
        {
            Nothing,
            Legend,
            Programs,
            Rows,
        }

        public void Card()
        {
            var (y, width) = (Top, _w - (2 * _side));
            var foot = y + Headline;
            var room = _h - foot;
            if (f.Bare)
            {
                Words(width, f.Contexts, [], share: false, y);
                return;
            }

            void Say(double wide, Below below)
            {
                var contexts = below switch
                {
                    Below.Rows or Below.Programs when f.RowsContexts is { } own => own,
                    Below.Nothing => f.Contexts,
                    _ => f.LegendContexts ?? f.Contexts,
                };
                Words(wide, contexts, below == Below.Nothing || f.AsideStays ? f.Asides : [], share: true, y);
            }

            if (_w >= TwoColumns && _h >= G(300))
            {
                Large(Say, y, foot);
                return;
            }

            if (_w >= TwoColumns && _h >= CardForms.Head && (!f.TrackInCard || room >= 24))
            {
                Wide(Say, y, foot);
                return;
            }

            // [S-20961] No room under the headline: the graph, or the track, stands beside it.
            var half = Math.Floor(_w / 2) - _side - Side;
            if (room < GraphRoom && _w >= G(190) && (Plot is not null || f.TrackInCard) && Held(f.Lead ?? [f.Figure], MeterStep.Big) <= half)
            {
                var middle = Math.Floor(_w / 2);
                Words(half, f.BesideContexts ?? f.Contexts, [], share: false, y);
                if (f.TrackInCard)
                {
                    TextAtEnd(Figure([f.Figure], MeterStep.Title, ColourRole.TextPrimary), _w - _side, y + Head, MeterSteps.Line(MeterStep.Title));
                    Track(Share ?? 0, f.Role, middle + Side, y + Lead + 6, half);
                }
                else
                {
                    Graph(Plot, middle, y + 4, _w - middle, _h - y - 4);
                }

                return;
            }

            if (f.TrackInCard)
            {
                Tracked(Say, foot, room, width);
                return;
            }

            if (room >= G(200) && _w >= Legible)
            {
                var lines = Math.Max(0, (int)Math.Floor((room - G(98) - (f.Programs.Count > 0 ? Legend : 0)) / Row));
                var programs = Math.Clamp(lines - f.RowsFirst, 0, Math.Min(5, f.Programs.Count));
                var rows = Math.Min(f.Rows.Count, lines - programs);
                Say(width, rows + programs == 0 ? Below.Legend : rows > f.RowsFirst || programs == 0 ? Below.Rows : Below.Programs);
                y = foot + Head;
                Lines(f.Rows.Take(rows), _side, y, width);
                y += rows * Row;
                if (programs > 0)
                {
                    Titled(_side, y + 4, width);
                    Lines(f.Programs.Take(programs), _side, y + Legend, width, own: true);
                    y += Legend + (programs * Row);
                }

                ToTheFoot(0, y + Gap, _w, legend: true);
                return;
            }

            if (room >= G(100) && _w >= Legible && (f.Programs.Count > 0 || (f.TwoRowsEarly && f.Rows.Count > 0)))
            {
                // A graph without a legend: the peak stays in the headline.
                var own = f.Programs.Count > 0;
                Words(width, own ? f.LegendContexts ?? f.Contexts : f.RowsContexts ?? f.Contexts, f.Asides, share: true, y);
                Lines((own ? f.Programs : f.Rows).Take(2), _side, foot + 4, width, own);
                ToTheFoot(0, foot + 4 + (2 * Row) + Gap, _w, legend: false);
                return;
            }

            if (room >= G(72) && _w >= Legible && Plot is not null)
            {
                Say(width, Below.Legend);
                ToTheFoot(0, foot + Gap, _w, legend: true);
                return;
            }

            Say(width, Below.Nothing);
            if (room >= GraphRoom)
            {
                ToTheFoot(0, foot + Head, _w, legend: false);
            }
        }

        /// <summary>[S-20960] A drive: its track under the headline, then the other drives; with no history the rest stays empty.</summary>
        private void Tracked(Action<double, Below> say, double foot, double room, double width)
        {
            say(width, Below.Nothing);
            if (room >= 24)
            {
                Track(Share ?? 0, f.Role, _side, foot + Side, width);
            }

            var others = Math.Min(f.Programs.Count, (int)Math.Floor((room - 30 - Small) / Row));
            if (others > 0)
            {
                Titled(_side, foot + 28, width);
                Lines(f.Programs.Take(others), _side, foot + 30 + Small, width, own: true);
            }
        }

        /// <summary>[S-20962] 560 wide and flat: the headline and its rows in a column, the graph (or the other drives) beside it.</summary>
        private void Wide(Action<double, Below> say, double y, double foot)
        {
            var (from, to) = (_side + Column + Side, _w - _side);
            var lines = Math.Max(0, (int)Math.Floor((_h - foot - 10) / Row));
            if (f.TrackInCard)
            {
                say(Column, Below.Nothing);
                Track(Share ?? 0, f.Role, _side, foot + 14, Column);
                var others = Math.Clamp((int)Math.Floor((_h - y - Small - 14) / Row), 0, f.Programs.Count);
                if (others > 0)
                {
                    Titled(from + Side, y + 8, to - from - Side);
                    Lines(f.Programs.Take(others), from + Side, y + Small + 10, to - from - Side, own: true);
                }

                return;
            }

            var facts = f.Rows.Take(f.Programs.Count > 0 ? Math.Min(lines, f.RowsFirst) : lines).ToList();
            var programs = f.Programs.Take(lines - facts.Count).ToList();
            say(Column, facts.Count > f.RowsFirst || (facts.Count > 0 && programs.Count == 0) ? Below.Rows : programs.Count > 0 ? Below.Programs : Below.Legend);
            Lines(facts, _side, foot + Head, Column);
            Lines(programs, _side, foot + Head + (facts.Count * Row), Column, own: true);
            ToTheFoot(from, y + Gap, _w - from, legend: true);
        }

        /// <summary>[S-20962] 560 wide and tall: two columns, under them the graph across the card.</summary>
        private void Large(Action<double, Below> say, double y, double foot)
        {
            var second = Math.Floor(_w / 2) + Side;
            var width = Math.Floor(_w / 2) - _side - Side;
            var right = _w - _side - second;
            double end;
            if (f.Programs.Count > 0)
            {
                say(width, Below.Rows);
                if (f.TrackInCard)
                {
                    Track(Share ?? 0, f.Role, _side, foot + 14, width);
                }

                Lines(f.Rows, _side, foot + Head, width);
                var programs = Math.Min(f.Programs.Count, _card >= G(600) ? 8 : 5);
                Titled(second, y + 8, right);
                Lines(f.Programs.Take(programs), second, y + Small + 10, right, own: true);
                end = Math.Max(foot + Head + (f.Rows.Count * Row), y + Small + 10 + (programs * Row));
            }
            else
            {
                say(_w - (2 * _side), Below.Rows);
                var half = (f.Rows.Count + 1) / 2;
                Lines(f.Rows.Take(half), _side, foot + Head, width);
                Lines(f.Rows.Skip(half), second, foot + Head, right);
                end = foot + Head + (half * Row);
            }

            ToTheFoot(0, end + Side, _w, legend: true);
        }
    }
}
