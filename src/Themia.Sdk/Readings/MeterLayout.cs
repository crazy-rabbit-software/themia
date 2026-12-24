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
        var own = ruler;
        ruler = Paired(facts, ruler);
        var pen = new Pen(facts, room, ruler, own);
        if (facts.Bare)
        {
            if (pen.Reason())
            {
                return new MeterFace(pen.Parts, 0);
            }

            // Not one wording is whole here: the figure's "--" alone, so no card is blank.
            facts = facts with { Contexts = [], SmallContexts = [], Directions = [] };
            pen = new Pen(facts, room, ruler, own);
        }

        if (facts.Directions.Count > 1)
        {
            pen.Pair();
        }
        else if (room.Bar <= 0 && room.Width < G(60))
        {
            pen.Alone();
        }
        else if (room.Bar <= 0 && (room.Height < G(50) || (!room.Named && room.Height < CardForms.Head)))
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

    /// <summary>
    /// [S-20959] Two kinds made to stand side by side (<see cref="MeterFacts.Twin"/>) take one form in one box: each name and each held wording is
    /// as wide as the wider of the two kinds'.
    /// </summary>
    private static MeterRuler Paired(MeterFacts facts, MeterRuler ruler)
    {
        if (facts.Twin is not { } twin)
        {
            return ruler;
        }

        static IEnumerable<IReadOnlyList<string>> Texts(MeterFacts f) =>
        [
            [f.Title, .. f.ShortTitles],
            [.. f.Contexts.Select(c => c.Held)],
            [.. f.Asides.Select(c => c.Held)],
            .. f.Rows.Select(r => r.Fact.Names),
        ];
        var others = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (mine, theirs) in Texts(facts).Zip(Texts(twin)).SelectMany(t => t.First.Zip(t.Second)))
        {
            others[mine] = theirs;
        }

        return (text, step) => others.TryGetValue(text, out var other) ? Math.Max(ruler(text, step), ruler(other, step)) : ruler(text, step);
    }

    /// <summary>
    /// [S-20960] Rolled up, longest first, the title bar says the first that is whole beside the title: the figure, a lead that is another fact
    /// before it ("3h 41m left  78%"); both directions with their names, with their marks, then the first alone: never nothing while one fits.
    /// </summary>
    /// <returns>The wordings, and how many of the last ones are cut short ("3.4 M").</returns>
    public static (IReadOnlyList<IReadOnlyList<MeterRun>> Words, int Brief) Overview(MeterFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        static MeterRun Quiet(string text) => new(text, MeterStep.Caption, ColourRole.TextSecondary);
        var dim = facts.Stale is null ? ColourRole.TextSecondary : ColourRole.TextTertiary;
        MeterRun[] Said(MeterWord figure, ColourRole role) => [new(figure.Value, MeterStep.CaptionStrong, role), new(figure.Unit, MeterStep.Caption, dim)];
        if (facts is { Bare: false, Directions: [var one, var other, ..] })
        {
            var small = one with { Figure = one.Figure.Shortened };
            MeterRun[] Way(string name, MeterDirection d) => [.. name.Length > 0 ? new[] { Quiet(name + " ") } : [], .. Said(d.Figure, facts.Stale is null ? ColourRole.TextPrimary : ColourRole.TextTertiary)];
            IReadOnlyList<MeterRun>[] ways =
            [
                [.. Way(one.Name, one), Quiet("   "), .. Way(other.Name, other)],
                [.. Way(one.Mark, one), Quiet("   "), .. Way(other.Mark, other)],
                Way(one.Name, one),
                Way(one.Mark, one),
                Way(one.Mark, small),
                Way(string.Empty, small),
            ];
            return (ways, 2);
        }

        var figure = Said(facts.Figure, facts.Role);
        if (facts is { Bare: false, FigureAtEnd: true, Lead: { } lead })
        {
            MeterRun[] both = [new(string.Concat(lead.Select(w => w.Value + w.Unit)) + "   ", MeterStep.Caption, dim), .. figure, .. facts.ShareName.Length > 0 ? new[] { Quiet(" " + facts.ShareName) } : []];
            return ([both, figure], 0);
        }

        return facts.Figure.Brief is null ? ([figure], 0) : ([figure, Said(facts.Figure.Shortened, facts.Role)], 1);
    }

    /// <summary>
    /// [S-20960] The name a rolled-up title bar says in <paramref name="room"/>: the longest that is whole beside the shortest whole wording of the
    /// <see cref="Overview"/>, which is held at its widest, so the name never follows the value. Where the figure stands beside none, the longest
    /// that is whole alone.
    /// </summary>
    /// <param name="gap">What the bar keeps between the two and after the figure.</param>
    public static string RolledTitle(IReadOnlyList<string> titles, MeterFacts facts, double room, double gap, MeterRuler ruler)
    {
        ArgumentNullException.ThrowIfNull(titles);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(ruler);

        // A kind whose title bar cuts its one name says the body's shorter one before it says no figure.
        titles = titles.Count == 1 ? [titles[0], .. facts.ShortTitles] : titles;
        ruler = Paired(facts, ruler);
        var (words, brief) = Overview(Widest(facts));
        double Figure(int fromEnd) => gap + words[^fromEnd].Sum(r => ruler(r.Text, r.Step));

        // Beside the figure cut short only the shortest name: a wider bar never says a shorter one than that.
        return MeterNames.Fit(titles, room - Figure(brief + 1), t => ruler(t, MeterStep.BodyStrong))
            ?? (ruler(titles[^1], MeterStep.BodyStrong) + Figure(1) <= room ? titles[^1] : null)
            ?? titles.FirstOrDefault(t => ruler(t, MeterStep.BodyStrong) <= room)
            ?? titles[^1];
    }

    /// <summary>[S-20960] The facts with every figure at its widest: what the rolled-up bar chooses its wording by, so it never follows the value.</summary>
    public static MeterFacts Widest(MeterFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        static MeterWord Held(MeterWord word) => word with { Value = word.Held ?? FigureTemplate.Of(word.Value), Unit = word.HeldUnit ?? word.Unit };
        return facts with { Figure = Held(facts.Figure), Lead = facts.Lead?.Select(Held).ToList(), Directions = [.. facts.Directions.Select(d => d with { Figure = Held(d.Figure) })] };
    }

    /// <summary>One card being laid: the facts, the body, and the parts so far.</summary>
    /// <param name="ruler">What a text is given: as wide as its twin's.</param>
    /// <param name="own">What it takes itself, where it is drawn.</param>
    private sealed partial class Pen(MeterFacts f, MeterRoom room, MeterRuler ruler, MeterRuler own)
    {
        private readonly double _w = Math.Floor(room.Width);
        private readonly double _h = Math.Floor(Math.Max(0, room.Height - room.Bar));

        /// <summary>The card's height, which the steps are counted by.</summary>
        private readonly double _card = Math.Floor(room.Height);

        /// <summary>What is written stands this far in from the card's sides.</summary>
        private readonly double _side = room.Edgeless ? 0 : Side;

        public List<MeterPart> Parts { get; } = [];

        public int Programs { get; private set; }

        /// <summary>What a figure that does not warn is written in: an old reading dimmed.</summary>
        private ColourRole Ink => f.Stale is null ? ColourRole.TextPrimary : ColourRole.TextTertiary;

        private MeterPlot? Plot => f.Bare ? null : f.Plot;

        private double? Share => f.Bare ? null : f.Share;

        /// <summary>The name's wordings, longest first; none where nothing may name the card.</summary>
        private IReadOnlyList<string> Names => room.Named ? [f.Title, .. f.ShortTitles] : [];

        private string Longest => Names.Count > 0 ? Names[0] : string.Empty;

        private string Shortest => Names.Count > 0 ? Names[^1] : string.Empty;

        /// <summary>The name for so much room; null: not even the shortest is whole.</summary>
        private string? Name(double width, MeterStep step) => MeterNames.Fit(Names, width, t => Wide(t, step));

        // ---- a text --------------------------------------------------------------------------------

        private double Wide(string text, MeterStep step) => text.Length == 0 ? 0 : Math.Ceiling(ruler(text, step));

        private double Wide(IReadOnlyList<MeterRun> runs) => runs.Sum(r => Wide(r.Text, r.Step));

        /// <summary>What the stretches take themselves, whatever the twin's would.</summary>
        private double Drawn(IReadOnlyList<MeterRun> runs) => runs.Sum(r => r.Text.Length == 0 ? 0 : Math.Ceiling(own(r.Text, r.Step)));

        private string? First(IEnumerable<string> wordings, double width, MeterStep step) => wordings.FirstOrDefault(t => Wide(t, step) <= width);

        /// <summary>The longest wording that is whole at its widest; empty: none is.</summary>
        private string First(IReadOnlyList<MeterWording> wordings, double width, MeterStep step = MeterStep.Caption)
            => wordings.Where((_, i) => Held(wordings, i, step) <= width).Select(t => t.Text).FirstOrDefault() ?? string.Empty;

        private double Held(IReadOnlyList<MeterWording> wordings, int index, MeterStep step = MeterStep.Caption) => Held(wordings[index], step);

        /// <summary>The room a wording takes: held at its widest value, so a changing value never swaps the sentence nor moves what stands beside it.</summary>
        private double Held(MeterWording text, MeterStep step = MeterStep.Caption) => Math.Max(Wide(text.Held, step), Wide(text.Text, step));

        private void Text(IReadOnlyList<MeterRun> runs, double x, double y, double line, bool atEnd = false)
        {
            var wide = Drawn(runs);
            if (wide > 0)
            {
                Parts.Add(new MeterText(new(Math.Round(x), Math.Round(y), wide, line), runs, AtEnd: atEnd));
            }
        }

        private void Text(string text, MeterStep step, ColourRole role, double x, double y) => Text([new(text, step, role)], x, y, MeterSteps.Line(step));

        private void TextAtEnd(IReadOnlyList<MeterRun> runs, double end, double y, double line) => Text(runs, end - Drawn(runs), y, line, atEnd: true);

        private void TextAtEnd(string text, MeterStep step, ColourRole role, double end, double y) => TextAtEnd([new(text, step, role)], end, y, MeterSteps.Line(step));

        /// <summary>[S-20956] The wordings without the span, where something else on the card says it.</summary>
        private static IReadOnlyList<MeterWording> Spanless(IReadOnlyList<MeterWording> wordings) => wordings.Any(w => w.Span) ? [.. wordings.Where(w => !w.Span)] : wordings;

        /// <summary>[S-20956] Whether a wording may stand where no legend says the span: not one that is over it without saying so, but a peak where its graph stands.</summary>
        private static bool Timed(MeterWording wording, bool graph) => !wording.Timeless || (graph && wording.OfGraph);

        private static IReadOnlyList<MeterWording> Timed(IReadOnlyList<MeterWording> wordings, bool graph = false) => wordings.All(w => Timed(w, graph)) ? wordings : [.. wordings.Where(w => Timed(w, graph))];

        private void InTheMiddle(IReadOnlyList<MeterRun> runs, double y, double line) => Text(runs, Math.Max(0, Math.Floor((_w - Drawn(runs)) / 2)), y, line);

        /// <summary>A figure with its unit on the step's own smaller one.</summary>
        private static List<MeterRun> Figure(IEnumerable<MeterWord> words, MeterStep step, ColourRole role, MeterStep? unit = null)
        {
            var small = unit ?? (step <= MeterStep.CaptionStrong ? MeterStep.Caption : MeterStep.Body);
            var runs = new List<MeterRun>();
            foreach (var word in words)
            {
                runs.Add(new(word.Value, step, role));
                if (word.Unit.Length > 0)
                {
                    // [S-20968] An old figure's unit is as dim as the figure.
                    runs.Add(new(word.Unit, small, role == ColourRole.TextTertiary ? role : ColourRole.TextSecondary));
                }
            }

            return runs;
        }

        /// <summary>
        /// The context, or what is said in its place now (<see cref="MeterFacts.Instead"/>) in the room of the wording that stands there: the
        /// card is laid the same whether there is something to say of it or not.
        /// </summary>
        private string Now(string text)
            => text.Length == 0 || f.Instead.Count == 0 ? text
                : First(f.Instead, new[] { f.SmallContexts, f.Contexts, f.BesideContexts ?? [], f.LegendContexts ?? [] }.Concat(f.Rows.Select(r => r.Line ?? [])).SelectMany(c => c).Where(c => c.Text == text).Select(c => Held(c)).DefaultIfEmpty(Wide(text, MeterStep.Caption)).Max()) is { Length: > 0 } instead ? instead : text;

        /// <summary>The room a figure is held: at its widest value and unit, whatever it is now.</summary>
        private double Held(IEnumerable<MeterWord> words, MeterStep step, MeterStep? unit = null)
            => Wide(Figure(words.Select(w => w with { Value = w.Held ?? FigureTemplate.Of(w.Value), Unit = w.HeldUnit ?? w.Unit }), step, ColourRole.TextPrimary, unit));

        // ---- [S-20960] a share beside what is free says whose it is ------------------------------------------

        /// <summary>What the share is ("used"), where the small words beside it say what is free; empty: no other amount stands there.</summary>
        private string Whose => f.Stale is null && !f.Bare && f.SmallContexts.Count > 0 ? f.ShareName : string.Empty;

        /// <summary>The room of the share's name after it on its line.</summary>
        private double Naming(string name) => name.Length > 0 ? Wide(" " + name, MeterStep.Caption) : 0;

        /// <summary>A figure, and after it on its line what it is.</summary>
        private static List<MeterRun> Named(List<MeterRun> figure, string name) => name.Length > 0 ? [.. figure, new(" " + name, MeterStep.Caption, ColourRole.TextSecondary)] : figure;

        /// <summary>The step of a figure alone: a smaller one where its widest value would run over the card's edge.</summary>
        private MeterStep Fitting(MeterWord word) => Held([word], MeterStep.CaptionStrong) <= _w - 3 ? MeterStep.CaptionStrong : MeterStep.Least;

        /// <summary>The figure as it is written where not even its brief unit has room.</summary>
        private static MeterWord Bare(MeterWord word) => new(word.Least ?? word.Value, Held: word.Held);

        private void Track(double share, ColourRole role, double x, double y, double width)
            => Parts.Add(new MeterTrack(new(Math.Round(x), Math.Round(y), Math.Floor(width), TrackLine), Math.Clamp(share, 0, 1), role is ColourRole.Caution or ColourRole.Critical ? role : ColourRole.Accent));

        private void Graph(MeterPlot? plot, double x, double y, double width, double height, bool marked = false, bool second = false, bool hanging = false)
        {
            if (plot is not null && width >= 1 && height > 2 * MeterPlots.Air)
            {
                Parts.Add(new MeterGraph(new(Math.Round(x), Math.Round(y), Math.Floor(width), Math.Floor(height)), plot, marked, second, hanging));
            }
        }

        // ---- [S-20953] the rows ----------------------------------------------------------------------

        private void Lines(IEnumerable<MeterRow> rows, double x, double y, double width, bool own = false)
        {
            MeterRow[] shown = [.. Named([.. rows], width)];
            if (shown.Length > 0)
            {
                Parts.Add(new MeterLines(new(x, y, width, shown.Length * Row), shown));
                Programs += own ? shown.Length : 0;
            }
        }

        /// <summary>
        /// The rows with their names. Room is kept for a bar only where the rows draw one (<see cref="FactRows.Room"/>), and none is drawn in any
        /// of them where it would cost one its longer name: a wider card keeps the name.
        /// </summary>
        private IEnumerable<MeterRow> Named(IReadOnlyList<MeterRow> rows, double width)
        {
            var alone = rows.Select(r => Named(r, width)).ToList();
            var barred = rows.Select(r => Named(r, width, r.Fact.Share is null ? 0 : FactRows.Bar)).ToList();
            return width >= FactRows.Room && alone.Zip(barred).All(p => p.First.Fact.Name == p.Second.Fact.Name) ? barred : alone.Select(r => r with { Fact = r.Fact with { Share = null } });
        }

        /// <summary>The row in the longest name that is whole beside its widest value, so the name never follows the value either.</summary>
        private MeterRow Named(MeterRow row, double width, double bar = 0)
        {
            var room = width - FamilySpace.ColumnGap - Wide(row.HeldValue, MeterStep.Body) - (row.Fact.Led ? FamilyShape.Icon + FamilySpace.GlyphGap : 0) - (bar > 0 ? bar + FamilySpace.ColumnGap : 0);
            return row.Fact.Shorter.Count == 0 ? row : row with { Fact = row.Fact with { Name = First(row.Fact.Names, room, MeterStep.Body) ?? row.Fact.Names[^1], Shorter = [] } };
        }

        // ---- [S-20959] a box that holds another never says less ------------------------------------------

        /// <summary>A line's sides: from 100 wide on they grow to the inset, so a wider line never has less room.</summary>
        private double LineSide => Math.Min(_side, _w < CardWidth ? 3 : 3 + Math.Floor((_w - CardWidth) / 2));

        /// <summary>The room of a name over its figure, the same whichever form puts it there.</summary>
        private double NameRoom => _w < G(60) ? Math.Min(_w - 4, G(60) - (2 * Math.Min(Gap, _side))) : _w - (2 * NarrowSide);

        /// <summary>[S-20959] The insets of the forms that hold a name too long for the usual ones: they grow slower than the card, so a wider one always has more room for it.</summary>
        private double KeptLineSide => Math.Min(_side, _w < CardWidth ? 3 : 3 + Math.Floor((_w - CardWidth) / 4));

        private double KeptSide => Math.Min(_side, _w < G(90) ? FamilySpace.S1
            : _w < CardWidth ? Math.Min(Gap, FamilySpace.S1 + Math.Floor((_w - G(90)) / 2)) : Gap + Math.Floor((_w - CardWidth) / 4));

        /// <summary>A narrow card's sides: under 90 wide 4, or a rate of three digits and its unit have no room.</summary>
        private double NarrowSide => _w < CardWidth ? Math.Min(_w < G(90) ? FamilySpace.S1 : Gap, _side) : _side;

        /// <summary>What stands in each half of a card whose graph or track is beside its headline.</summary>
        private double Half => Math.Floor(_w / 2) - _side - FamilySpace.S1;

        private bool MayStandBeside => Plot is not null || (f.TrackInCard && !f.Bare);

        /// <summary>[S-20968] Since when an old reading stands, whole and then the time alone; none for a live one.</summary>
        private List<MeterWording> Since => f.Stale is not { } old ? [] : f.StaleShort.Length > 0 ? [old, f.StaleShort] : [old];

        /// <summary>The words of a line, a row and a narrow card: the kind's own for them, else the context, no longer than the next card up has room for.</summary>
        private List<MeterWording> SmallWords()
        {
            if (f.Stale is not null)
            {
                return Since;
            }

            if (f.SmallContexts.Count > 0)
            {
                return [.. Timed(f.SmallContexts)];
            }

            return _w < CardWidth ? [.. Timed(f.Contexts)] : Capped(Timed([.. f.LegendContexts ?? [], .. f.Contexts]));
        }

        private List<MeterWording> Capped(IReadOnlyList<MeterWording> contexts)
            => MayStandBeside && contexts.Count > 0 ? [.. contexts.Where((_, i) => Held(contexts, i) <= Math.Max(Half, Held(contexts, contexts.Count - 1)))] : [.. contexts];

        // ---- [S-20967] nothing read: why, once, in the figure's place -------------------------------------

        /// <summary>The reason in its longest whole wording where the figure would stand; false where none is whole.</summary>
        public bool Reason()
        {
            var side = NarrowSide;
            var width = _w - (2 * side);
            var card = room.Bar > 0 || _h >= (room.Named ? RowHeight : CardForms.Head);
            var named = Names.Count > 0 && (_w < CardWidth || !card);

            // One line, but the name over the reason where the two have no room beside each other and the height is there.
            var line = !card && _h < G(50) && (_h < G(40) || !named || f.Contexts.Count == 0 || Wide(Longest, MeterStep.Caption) + Side + Held(f.Contexts, f.Contexts.Count - 1) <= width);
            var taken = 0.0;
            var name = Longest;
            var nameStep = _w < CardWidth || _h < Row ? MeterStep.Caption : MeterStep.BodyStrong;
            if (line && named && f.Contexts.Count > 0)
            {
                // The reason is held: the name is what is said smaller, then shorter.
                var most = width - Side - Held(f.Contexts, f.Contexts.Count - 1);
                (name, nameStep) = Beside(most, nameStep) ?? (Longest, MeterStep.Caption);
                taken = Wide(name, nameStep) + Side;
            }

            var why = _w < G(60) ? string.Empty : First(f.Contexts, width - taken);
            if (why.Length == 0)
            {
                return false;
            }

            // The wording first, then the larger step where it stays whole.
            var step = card && _w >= CardWidth && Held(f.Contexts.First(c => c.Text == why), MeterStep.Body) <= width ? MeterStep.Body : MeterStep.Caption;
            if (line)
            {
                Text(named ? name : string.Empty, nameStep, ColourRole.TextPrimary, side, Math.Floor((_h - MeterSteps.Line(nameStep)) / 2));
                TextAtEnd(why, step, ColourRole.TextSecondary, _w - side, Math.Floor((_h - Small) / 2));
                return true;
            }

            (name, nameStep) = Beside(width, nameStep) ?? (Shortest, nameStep);
            var tall = named ? MeterSteps.Line(nameStep) : 0;
            var y = card ? named ? Head : Top : Math.Floor((_h - tall - Small) / 2);
            if (named)
            {
                Text(name, nameStep, _w < CardWidth ? ColourRole.TextSecondary : ColourRole.TextPrimary, side, y);
            }

            Text(why, step, ColourRole.TextSecondary, side, y + tall);
            return true;
        }

        /// <summary>The name in so much room: whole, said smaller, cut, then shorter.</summary>
        private (string Name, MeterStep Step)? Beside(double most, MeterStep step)
        {
            (string, MeterStep)? Whole(IEnumerable<string> names)
                => names.SelectMany(n => new[] { (n, step), (n, MeterStep.Caption) }).Cast<(string, MeterStep)?>().FirstOrDefault(n => Wide(n!.Value.Item1, n.Value.Item2) <= most);

            return Whole(Names.Take(1))
                ?? (MeterNames.Cut(Names, most, t => Wide(t, MeterStep.Caption)) is { } cut ? (cut, MeterStep.Caption) : Whole(Names.Skip(1)));
        }

        // ---- [S-20959] under 60 wide: the figure, its name over it where that is whole, and nothing else -------------

        public void Alone()
        {
            var room = _w - 3;
            var figure = (_w >= 30 ? new[] { f.Figure, f.Figure.Shortened }.FirstOrDefault(t => Held([t], MeterStep.CaptionStrong) <= room) : null) ?? Bare(f.Figure);
            var name = _w >= 30 && _h >= G(40) && !(f.NameGives && _h < G(60)) ? Name(NameRoom, MeterStep.Caption) : null;
            var tall = name is null ? Small : 2 * Small;
            var y = Math.Floor((_h - tall) / 2);
            if (name is not null)
            {
                InTheMiddle([new(name, MeterStep.Caption, ColourRole.TextSecondary)], y, Small);
            }

            InTheMiddle(Figure([figure], Fitting(figure), f.Role), y + tall - Small, Small);
        }

        // ---- [S-20959] under 50 high: one line ---------------------------------------------------------

        /// <summary>
        /// The name, the figure, then a word where all three have room at 14, whatever the line's height. A name takes neither the figure's unit
        /// nor gives way to a word, so a wider line only adds.
        /// </summary>
        public void Line()
        {
            var side = LineSide;
            var (room, gap) = (_w - (2 * side), _w < Legible ? FamilySpace.S1 : Side);
            if (Keeps && HeldLine())
            {
                return;
            }

            if (_h >= G(40) && Shortest.Length > 0 && Wide(First(Names, NameRoom, MeterStep.Caption) ?? Shortest, MeterStep.Caption) + gap + Held([f.Figure], MeterStep.CaptionStrong) > room)
            {
                Alone();
                return;
            }

            var own = Wide(Longest, MeterStep.BodyStrong) + (Longest.Length > 0 ? gap : 0) + Held([f.Figure], MeterStep.BodyStrong);
            var thin = _h < Row || own > room;
            var (step, line) = thin ? (MeterStep.CaptionStrong, Small) : (MeterStep.BodyStrong, MeterSteps.Line(MeterStep.BodyStrong));
            var nameStep = thin ? MeterStep.Caption : MeterStep.BodyStrong;
            var words = RowHolds ? SmallWords() : [];
            var naming = Naming(Whose);

            // The graph, or the bar of a level without one, comes where it costs no word.
            var slot = Math.Floor(0.3 * _w);
            var beside = slot + FamilySpace.S6 + Math.Max(0, G(84) - Held([f.Figure], MeterStep.BodyStrong) - naming);
            if (_w < G(400) || (Plot is null && Share is null) || own + naming + Side + (words.Count > 0 ? Held(words, 0) + Side : 0) + beside > room)
            {
                (slot, beside) = (0, 0);
            }

            // The amount comes where the share beside it has its name.
            var left = room - own - naming - Side - beside;
            var context = left > 40 ? First(words, left) : string.Empty;
            if (context.Length == 0 && own <= room && words.Count > 0 && Held(words, words.Count - 1) <= left + Wide(Longest, MeterStep.BodyStrong) - Wide(Longest, MeterStep.Caption))
            {
                // A long name does not push the amount out: it is said smaller.
                (context, nameStep) = (words[^1].Text, MeterStep.Caption);
            }

            var whose = context.Length > 0 ? Whose : string.Empty;
            var name = Names.FirstOrDefault(n => Wide(n, nameStep) + gap + Held([f.Figure], step) <= room);

            // The unit is said shorter before the name goes.
            var said = f.Figure;
            if (name is null && Names.FirstOrDefault(n => Wide(n, nameStep) + gap + Held([f.Figure.Shortened], step) <= room) is { } brief)
            {
                (name, said) = (brief, f.Figure.Shortened);
            }

            name ??= string.Empty;
            var y = Math.Floor((_h - line) / 2);
            if (name.Length == 0 && context.Length == 0)
            {
                var figure = Held([f.Figure], step) <= room ? f.Figure : f.Figure.Shortened;
                InTheMiddle(Figure([Held([figure], step) <= _w - 3 ? figure : Bare(f.Figure)], step, f.Role), y, line);
                return;
            }

            Text(name, nameStep, ColourRole.TextPrimary, side, y + (thin || nameStep != MeterStep.Caption ? 0 : 2));
            Text(Now(context), MeterStep.Caption, ColourRole.TextSecondary, side + (name.Length > 0 ? Wide(name, nameStep) + gap : 0), y + (thin ? 0 : 2));
            TextAtEnd(Named(Figure([said], step, f.Role), whose), _w - side, y, line);
            var from = _w - side - Math.Max(G(84), Held([f.Figure], step) + naming + Side) - slot;
            if (slot > 0 && (f.TrackInRow || Plot is null) && Share is { } share)
            {
                Track(share, f.Role, from, Math.Floor(_h / 2) - 2, slot);
            }
            else if (slot > 0)
            {
                Graph(Plot, from, 3, slot, _h - 6);
            }
        }

        // ---- [S-20959] a second figure in the small words outlasts every name -----------------------------

        /// <summary>The small words hold a figure of their own (a time left, the room free): the names give way to it.</summary>
        private bool Keeps => f is { SmallKeeps: true, Bare: false, State: null } && f.SmallContexts.Count > 0;

        /// <summary>
        /// The line of both figures: the whole name with them, from 40 high the words under the two; else the name cut, then shorter, then none
        /// where the kind says so. False: the words have no room, and the line is the name and the figure.
        /// </summary>
        private bool HeldLine()
        {
            // The gaps grow slower than the line, as its inset does.
            var side = KeptLineSide;
            var room = _w - (2 * side);
            var gap = Math.Clamp(FamilySpace.S1 + Math.Floor((_w - Legible) / 8), FamilySpace.S1, Side);
            var words = SmallWords();
            double Figure(MeterStep step, double between) => between + Held([f.Figure], step == MeterStep.Caption ? MeterStep.CaptionStrong : step);
            double Named(string name, MeterStep step, double between) => name.Length > 0 ? Wide(name, step) + between : 0;
            MeterStep[] steps = _h < Row ? [MeterStep.Caption] : [MeterStep.BodyStrong, MeterStep.Caption];
            double[] gaps = [gap, FamilySpace.S1];

            // Whole, at 14 where that costs no bar.
            var whole = steps.SelectMany(s => gaps.Select(g => (Step: s, Gap: g))).Where(t => Named(Longest, t.Step, t.Gap) + Held(words, 0) + Figure(t.Step, t.Gap) <= room).ToList();
            if (whole.Count > 0 && _h < G(50))
            {
                var barred = whole.FindIndex(t => Bar(Longest, t.Step, t.Gap, words[0]) is not null);
                var (step, between) = whole[Math.Max(barred, 0)];
                Put(Longest, step, between, words[0]);
                return true;
            }

            if (_h >= G(40) && Longest.Length > 0)
            {
                var over = Name(room - Figure(MeterStep.Caption, gap), MeterStep.Caption);
                var under = First(words, room);
                if (under.Length == 0 || (over is null && !f.NameGives))
                {
                    return false;
                }

                // Where the lower card has the share at 14 in its one line, it keeps that here.
                var strong = over is not null && whole.Any(t => t.Step == MeterStep.BodyStrong) ? MeterStep.BodyStrong : MeterStep.CaptionStrong;
                var top = Math.Floor((_h - MeterSteps.Line(strong) - Small) / 2) + MeterSteps.Line(strong) - Small;
                var share = MeterLayout.Pen.Figure([f.Figure], strong, f.Role);
                if (over is null)
                {
                    Text(share, side, top, Small);
                }
                else
                {
                    Text(over, MeterStep.Caption, ColourRole.TextPrimary, side, top);
                    TextAtEnd(share, _w - side, top + Small - MeterSteps.Line(strong), MeterSteps.Line(strong));
                }

                Text(Now(under), MeterStep.Caption, ColourRole.TextSecondary, side, top + Small);
                if (Barred && Share is { } used)
                {
                    var from = side + Held(words, 0) + Side;
                    Track(used, f.Role, from, top + Small + (Small / 2) - 2, _w - side - from);
                }

                return true;
            }

            if (MeterNames.Cut(Names, room - Held(words, 0) - Figure(MeterStep.Caption, gap) - gap, t => Wide(t, MeterStep.Caption)) is { } cut)
            {
                Put(cut, MeterStep.Caption, gap, words[0]);
                return true;
            }

            // Words with a figure before a longer name, and that before words without one ("free").
            var figures = words.Count(w => w.Text.Any(char.IsDigit));
            IReadOnlyList<string> names = f.NameGives || Names.Count == 0 ? [.. Names, string.Empty] : Names;
            foreach (var (from, to) in new[] { (0, figures), (figures, words.Count) })
            {
                foreach (var name in names)
                {
                    for (var i = from; i < to; i++)
                    {
                        if (Named(name, MeterStep.Caption, FamilySpace.S1) + Held(words, i) + Figure(MeterStep.Caption, FamilySpace.S1) <= room)
                        {
                            Put(name, MeterStep.Caption, FamilySpace.S1, words[i]);
                            return true;
                        }
                    }
                }
            }

            if (f.NameGives)
            {
                // A wider line has the time here, not the name: a narrower one does not say what that one lacks.
                Alone();
                return true;
            }

            return false;

            (double X, double Width)? Bar(string name, MeterStep step, double between, MeterWording word)
            {
                var (slot, end) = (Math.Floor(0.3 * _w), End(name, step, between, word).Width);
                return _w >= G(400) && Share is not null && Named(name, step, between) + Held(word) + FamilySpace.S6 + slot + end <= room ? (_w - side - end - slot, slot) : null;
            }

            // The share's name comes after both figures, the bar where it costs no word.
            (bool Named, double Width) End(string name, MeterStep step, double between, MeterWording word)
            {
                var naming = Named(name, step, between) + Held(word) + Figure(step, between) + Naming(Whose) + Side <= room ? Naming(Whose) : 0;
                return (naming > 0, Math.Max(G(84), Figure(step, 0) + naming + Side));
            }

            void Put(string name, MeterStep step, double between, MeterWording word)
            {
                var strong = step == MeterStep.Caption ? MeterStep.CaptionStrong : step;
                var line = MeterSteps.Line(strong);
                var y = Math.Floor((_h - line) / 2);
                Text(name, step, ColourRole.TextPrimary, side, y);
                Text(Now(word.Text), MeterStep.Caption, ColourRole.TextSecondary, side + Named(name, step, between), y + (step == MeterStep.Caption ? 0 : 2));
                TextAtEnd(MeterLayout.Pen.Named(MeterLayout.Pen.Figure([f.Figure], strong, f.Role), End(name, step, between, word).Named ? Whose : string.Empty), _w - side, y, line);
                if (Bar(name, step, between, word) is { } bar && Share is { } share)
                {
                    Track(share, f.Role, bar.X, Math.Floor(_h / 2) - 2, bar.Width);
                }
            }
        }

        // ---- [S-20959] 60 to 99 wide -------------------------------------------------------------------

        public void Narrow()
        {
            if (Keeps && _h < G(60) && HeldLine())
            {
                return;
            }

            // The second figure whole comes before the card's full inset.
            var side = Keeps ? Math.Min(Wide(Longest, MeterStep.Caption) <= _w - (2 * NarrowSide) ? NarrowSide : KeptSide, Math.Max(KeptLineSide, Math.Floor((_w - Held(SmallWords(), 0)) / 2))) : NarrowSide;
            var width = _w - (2 * side);

            // From 90 high the next wider card has its name in the title bar, at 14: no more letters here than there.
            var titled = Keeps && _w < CardWidth && _h >= G(90) ? width - (CardWidth - (2 * _side)) : double.NegativeInfinity;
            var name = Names.Count == 0 ? string.Empty : MeterNames.Fit(Names, width, t => Math.Max(Wide(t, MeterStep.Caption), Wide(t, MeterStep.BodyStrong) + titled)) ?? Shortest;
            var state = f.State is { } word && Wide(word, MeterStep.Caption) <= width ? word : null;
            var tall = _h >= G(110);
            var top = name.Length > 0 ? Head + Small : Side;

            // [S-20959] Two figures: the second under the larger one, and in a card too low for that both at 14 and 12.
            var kept = Keeps ? First(SmallWords(), width) : string.Empty;
            var low = kept.Length > 0 && _h < top + MeterSteps.Line(MeterStep.Title) + Small + 2;
            var one = state is null && !low && Held([f.Figure], MeterStep.Title, MeterStep.Caption) <= width;
            var own = state is null && tall ? First(SmallWords(), width) : string.Empty;
            if (state is null && !tall && _w >= CardWidth && _h >= top + MeterSteps.Line(MeterStep.Title) + Small + 2 && SmallWords() is [.., var last] && Held(last) <= Math.Min(width, Wide(Longest, MeterStep.BodyStrong)))
            {
                // A name too long for the row does not push out what the row says under it, where that has the room at its widest.
                own = last.Text;
            }

            // The amount comes where the share over it has its name.
            var named = Held([f.Figure], MeterStep.Title, MeterStep.Caption) + Naming(Whose) <= width;
            own = kept.Length > 0 ? low ? string.Empty : kept : Whose.Length > 0 && (!one || Held([f.Figure], MeterStep.Title, MeterStep.Caption) + Naming(Whose) > width) ? string.Empty : own;
            var whole = one || Held([f.Figure], MeterStep.BodyStrong, MeterStep.Caption) <= width;
            var under = state ?? (!whole ? f.Figure.Unit.Trim() : low ? kept : string.Empty);
            var two = under.Length > 0 && _h >= top + (2 * Small) + 4;
            if (!whole && !two && Held([f.Figure], MeterStep.CaptionStrong) <= _w - 3)
            {
                // Its unit whole over a larger figure without it.
                Alone();
                return;
            }

            // Three lines in a low card stand in its middle, or the last one reaches its foot.
            var over = two && low && name.Length > 0 ? Math.Floor((_h - (2 * Small) - MeterSteps.Line(MeterStep.BodyStrong)) / 2) : two ? 4 : Head;
            var y = two && low && name.Length > 0 ? over + Small - 2 : top - (two ? 2 : 0);
            if (name.Length > 0)
            {
                Parts.Add(new MeterText(new(side, over, Math.Min(width, Wide(name, MeterStep.Caption)), Small), [new(name, MeterStep.Caption, ColourRole.TextSecondary)], Cut: true));
            }

            var foot = y;
            if (one)
            {
                Text(Named(Figure([f.Figure], MeterStep.Title, f.Role, MeterStep.Caption), own.Length > 0 && named ? Whose : string.Empty), side, y, MeterSteps.Line(MeterStep.Title));
                foot += MeterSteps.Line(MeterStep.Title);
            }
            else
            {
                var figure = whole ? f.Figure : f.Figure.Shortened;
                Text(two && !low ? [new(f.Figure.Value, MeterStep.BodyStrong, f.Role)] : Figure([figure], MeterStep.BodyStrong, f.Role, MeterStep.Caption), side, y + 2, MeterSteps.Line(MeterStep.BodyStrong));
                foot += Small + Gap;
            }

            if (two)
            {
                Text(low ? Now(under) : under, MeterStep.Caption, ColourRole.TextSecondary, side, y + 2 + MeterSteps.Line(MeterStep.BodyStrong));
                foot += Side + 2;
            }

            if (own.Length > 0)
            {
                Text(Now(own), MeterStep.Caption, ColourRole.TextSecondary, side, foot - (one ? 0 : 2));
                foot += Small;
            }

            if (Keeps && Barred && _h < G(90) && Share is { } level)
            {
                var from = side + Math.Max(Held(SmallWords(), 0), Held([f.Figure], MeterStep.Title, MeterStep.Caption) + Naming(Whose)) + Side;
                Track(level, f.Role, from, Math.Floor((y + foot) / 2) - 2, _w - side - from);
            }

            // The track has its place where the graph of a kind that has one stands: a card with the title bar has none lower than that.
            if (_h >= G(120) && Plot is null && Share is { } share)
            {
                Track(share, f.Role, side, Math.Min(foot + Gap, _h - Gap), width);
            }

            if (_h >= G(120))
            {
                Graph(Plot, 0, foot + Gap, _w, _h - foot - Gap);
            }
        }

        // ---- [S-20959] 50 to 89 high: a row --------------------------------------------------------------

        /// <summary>A row where the whole name stands beside the figure, else the name over it: a wider card never shortens the name.</summary>
        public void InARowOrNarrow()
        {
            if (RowHolds)
            {
                InARow();
                return;
            }

            if (_h < G(70) && !Keeps && f.State is null && InBrackets is { } parts && Beside(MeterStep.Title, Math.Max(Wide(parts.Name, MeterStep.BodyStrong), Wide(parts.Thing, MeterStep.Caption))))
            {
                var line = MeterSteps.Line(MeterStep.BodyStrong);
                var y = Math.Floor((_h - line - Small) / 2);
                Text(parts.Name, MeterStep.BodyStrong, ColourRole.TextPrimary, _side, y);
                Text(parts.Thing, MeterStep.Caption, ColourRole.TextSecondary, _side, y + line);
                TextAtEnd(Figure([f.Figure], MeterStep.Title, f.Role), _w - _side, Math.Floor((_h - MeterSteps.Line(MeterStep.Title)) / 2), MeterSteps.Line(MeterStep.Title));
            }
            else
            {
                Narrow();
            }
        }

        /// <summary>"Ping" and "1.1.1.1" of "Ping (1.1.1.1)"; null: the name has no brackets at its end.</summary>
        private (string Name, string Thing)? InBrackets
            => Longest.EndsWith(')') && Longest.LastIndexOf(" (", StringComparison.Ordinal) is > 0 and var at ? (Longest[..at], Longest[(at + 2)..^1]) : null;

        private bool RowHolds => Beside(MeterStep.Title, Math.Max(Wide(Longest, MeterStep.BodyStrong), Keeps ? Held(SmallWords(), 0) : 0)) && !BarGoes;

        /// <summary>Whether the row would lose the bar the form with the name over the figure has from 280 wide: a name that came whole into a narrower row stays in it.</summary>
        private bool BarGoes
        {
            get
            {
                var (width, name) = (_w - (2 * _side), Wide(Longest, MeterStep.BodyStrong));
                return Keeps && Barred && name > width - G(104) - Gap - 40 && name > G(280) - (2 * _side) - Held([f.Figure], MeterStep.Title) - Side;
            }
        }

        /// <summary>Wide enough for a bar beside the figures under the name.</summary>
        private bool Barred => _w >= G(280) && _h >= G(50) && Share is not null;

        /// <summary>Whether so much stands whole before the figure in that step, in a row.</summary>
        private bool Beside(MeterStep figure, double wide) => wide + Side + Held([f.Figure], figure) <= _w - (2 * _side);

        private void InARow()
        {
            var middle = _w >= G(280) && !f.Bare;
            var width = _w - (2 * _side);
            var contexts = SmallWords();

            // The larger figure comes last: after the whole name and a word under it, and where what it is has room under it.
            var step = (Whose.Length == 0 || _h >= G(66)) && Beside(MeterStep.Big, Math.Max(Wide(Longest, MeterStep.BodyStrong), contexts.Count > 0 ? Held(contexts, Keeps ? 0 : contexts.Count - 1) : 0)) ? MeterStep.Big : MeterStep.Title;
            contexts = Keeps || step == MeterStep.Big || contexts.Count == 0 ? contexts : [contexts[^1]];
            var room = width - Held([f.Figure], step) - Side;
            if (middle)
            {
                // The context keeps its words, the graph takes what is left from 40 on.
                var most = width - G(104) - Side;
                room = Math.Floor(Math.Max(Math.Max(G(108), (_w * 0.4) - 24), contexts.Select((_, i) => Held(contexts, i)).FirstOrDefault(c => c <= most)));
            }

            // The whole name has room in every row (RowHolds): the bar and the graph take what it leaves, and what the longest words do not need.
            var words = Wide(Longest, MeterStep.BodyStrong);
            room = Math.Max(middle ? Math.Min(room, Math.Max(G(108), contexts.Count > 0 ? Held(contexts, 0) : 0)) : room, words);
            var name = Longest;
            var context = First(contexts, Whose.Length > 0 && !Keeps ? Math.Min(room, width - Between - Wide(Whose, MeterStep.Caption)) : room);
            var whose = context.Length > 0 && (!Keeps || Held(contexts.First(c => c.Text == context)) + Between + Wide(Whose, MeterStep.Caption) <= width) ? Whose : string.Empty;
            var (line, high) = (MeterSteps.Line(MeterStep.BodyStrong), MeterSteps.Line(step));
            var y = Math.Floor((_h - line - (context.Length > 0 ? Small : 0)) / 2);
            y = whose.Length > 0 ? Math.Max(y, high - line) : y;
            Text(name, MeterStep.BodyStrong, ColourRole.TextPrimary, _side, y);
            Text(Now(context), MeterStep.Caption, ColourRole.TextSecondary, _side, y + line);
            TextAtEnd(Figure([f.Figure], step, f.Role), _w - _side, whose.Length > 0 ? y + line - high : Math.Floor((_h - high) / 2), high);
            TextAtEnd(whose, MeterStep.Caption, ColourRole.TextSecondary, _w - _side, y + line);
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

            // [S-20960] The share's name stands after it, else under it; without its name the share does not stand.
            var name = share ? f.ShareName : string.Empty;
            IReadOnlyList<MeterWording> under = [name];
            var after = name.Length > 0 && Held(lead, step) + end + Naming(name) <= width;
            if (name.Length > 0 && !after && Held(lead, step) + end <= width && Said(contexts, under, width).Aside.Length > 0)
            {
                asides = under;
            }
            else if (!after && (name.Length > 0 || Held(lead, step) + end > width) && f.ShortLead is { } brief)
            {
                (lead, contexts) = (brief, f.ShortLeadContexts);
                share &= Held(lead, step) + end <= width && (name.Length == 0 || (contexts.Count > 0 && Said([contexts[^1]], under, width).Aside.Length > 0));

                // The share at the end is not said again under it: each of the two figures has its name, and nothing else is said.
                contexts = share && contexts.Count > 0 ? [contexts[^1]] : contexts;
                asides = share && name.Length > 0 ? under : [];
            }
            else
            {
                share &= after || name.Length == 0;
            }

            if (Held(lead, step) > width)
            {
                step = MeterStep.Title;
            }

            var line = MeterSteps.Line(step);
            Text(Figure(lead, step, f.Role), _side, y + Math.Floor((Lead - line) / 2), line);
            if (share)
            {
                TextAtEnd(Named(Figure([f.Figure], MeterStep.Title, Ink), after ? name : string.Empty), _side + width, y + Head, MeterSteps.Line(MeterStep.Title));
            }

            Contexts(contexts, asides, _side, y + Lead, width);
        }

        private void Contexts(IReadOnlyList<MeterWording> contexts, IReadOnlyList<MeterWording> asides, double x, double y, double width)
        {
            var (context, aside) = Said(contexts, asides, width);
            Text(Now(context), MeterStep.Caption, ColourRole.TextSecondary, x, y);
            TextAtEnd(aside, MeterStep.Caption, ColourRole.TextTertiary, x + width, y);
        }

        /// <summary>
        /// The context and what stands at its end, each in the longest wording that is whole. A shorter context makes room for the end only
        /// where the two together came before the longer one alone, so a wider card never gives either up. An amount or a peak over the span
        /// (<see cref="MeterWords.During"/>) keeps its words when the end comes: it says its span in short until both are whole with the long one,
        /// and beside nothing shorter than that does the end stand.
        /// </summary>
        private (string Context, string Aside) Said(IReadOnlyList<MeterWording> contexts, IReadOnlyList<MeterWording> asides, double width)
        {
            var alone = contexts.TakeWhile((_, i) => Held(contexts, i) > width).Count();
            if (asides.Count > 0 && contexts is [{ Span: true }, { Span: true }, ..])
            {
                var ends = Spanless(asides);
                for (var i = alone; i < 2; i++)
                {
                    if (First(ends, width - Held(contexts, i) - Between) is { Length: > 0 } beside)
                    {
                        return (contexts[i].Text, beside);
                    }
                }

                alone = Math.Max(alone, 1);
                return (alone < contexts.Count ? contexts[alone].Text : string.Empty, string.Empty);
            }

            for (var i = alone; i < contexts.Count && !contexts[i].LastResort; i++)
            {
                var room = width - Held(contexts, i) - Between;
                var ends = contexts[i].Span ? Spanless(asides) : asides;
                if (First(ends, room) is { Length: > 0 } aside && (i == alone || Held(contexts, i) + Between + Held(ends, ends.Count - 1) <= Held(contexts, alone)))
                {
                    return (contexts[i].Text, aside);
                }
            }

            return (alone < contexts.Count ? contexts[alone].Text : string.Empty, string.Empty);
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

            Graph(Plot, x, y, width, _h - y, legend && f.LegendEnds.Count > 0);
        }

        private void Legends(string start, IReadOnlyList<MeterWording> ends, double x, double y, double width)
        {
            Text(start, MeterStep.Caption, ColourRole.TextTertiary, x, y);
            TextAtEnd(First(ends, width - Wide(start, MeterStep.Caption) - Between), MeterStep.Caption, ColourRole.TextTertiary, x + width, y);
        }

        private void Titled(double x, double y, double width) => Text(First(f.ProgramsTitles, width), MeterStep.Caption, ColourRole.TextSecondary, x, y);

        public void Card()
        {
            var (y, width) = (Top, _w - (2 * _side));
            var foot = y + Headline;
            var room = _h - foot;
            if (f.Bare)
            {
                Words(width, [], [], share: false, y);
                return;
            }

            // Over how many rows, null: over nothing but the graph. A part of the line leaves it only for a row that stands.
            void Say(double wide, int? rows)
            {
                var contexts = rows is { } standing ? f.Over(standing) : f.Contexts;
                var asides = rows is null || f.AsideStays || f.Plot is null ? f.Asides : [];

                // The legend over the graph alone says the span.
                var legend = rows is not null && f.Plot is not null;
                var graph = Plot is not null && room >= GraphRoom;
                Words(wide, legend ? Spanless(contexts) : Timed(contexts, graph), legend ? Spanless(asides) : Timed(asides, graph), share: true, y);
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
            var half = Half;
            var besides = Timed(f.BesideContexts ?? f.Contexts);
            if (room < GraphRoom && _w >= G(190) && MayStandBeside && Held(f.Lead ?? [f.Figure], MeterStep.Big) <= half
                && (besides.Count == 0 || Held(besides, f.BesideContexts is null ? besides.Count - 1 : 0) <= half)
                && (!f.TrackInCard || Held([f.Figure], MeterStep.Title) + Naming(f.ShareName) <= half - Side))
            {
                var middle = Math.Floor(_w / 2);
                Words(half, besides, [], share: false, y);
                if (f.TrackInCard)
                {
                    TextAtEnd(Named(Figure([f.Figure], MeterStep.Title, Ink), f.ShareName), _w - _side, y + Head, MeterSteps.Line(MeterStep.Title));
                    Track(Share ?? 0, f.Role, middle + Side, y + Lead + 6, _w - _side - middle - Side);
                }
                else
                {
                    Graph(Plot, middle, y + 4, _w - middle, _h - y - 4);
                }

                return;
            }

            if (room < GraphRoom && MayStandBeside)
            {
                // What the graph beside it will have no room for is not said here either.
                Words(width, f.BesideContexts is null ? Capped(Timed(f.Contexts)) : Timed(f.Contexts), [], share: true, y);
                if (f.TrackInCard && room >= 24)
                {
                    Track(Share ?? 0, f.Role, _side, foot + Side, width);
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

                // The two programs of the card before this one stay; then the first facts, then more programs.
                var programs = Math.Min(lines - Math.Min(f.RowsFirst, Math.Max(0, lines - 2)), Math.Min(5, f.Programs.Count));
                var rows = Math.Min(f.Rows.Count, lines - programs);
                Say(width, rows);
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

            var own = f.Programs.Count > 0;
            IReadOnlyList<MeterRow> early = own ? f.Programs : f.TwoRowsEarly ? f.Rows : [];
            if (room >= G(92) && _w >= Legible && early.Count > 0 && Plot is not null)
            {
                // The graph gives height, never its legend: the rows come under what the headline says already.
                early = [.. early.Take(room >= G(112) ? 2 : 1)];
                Say(width, own ? 0 : early.Count);
                Lines(early, _side, foot + 4, width, own);
                ToTheFoot(0, foot + Gap + (early.Count * Row), _w, legend: true);
                return;
            }

            if (room >= G(72) && _w >= Legible && Plot is not null)
            {
                Say(width, 0);
                ToTheFoot(0, foot + Gap, _w, legend: true);
                return;
            }

            Say(width, null);
            if (room >= GraphRoom)
            {
                ToTheFoot(0, foot + Head, _w, legend: false);
            }
        }

        /// <summary>[S-20960] A drive: its track under the headline, then the other drives; with no history the rest stays empty.</summary>
        private void Tracked(Action<double, int?> say, double foot, double room, double width)
        {
            say(width, null);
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
        private void Wide(Action<double, int?> say, double y, double foot)
        {
            var (from, to) = (_side + Column + Side, _w - _side);
            var lines = Math.Max(0, (int)Math.Floor((_h - foot - 10) / Row));
            if (f.TrackInCard)
            {
                say(Column, null);
                Track(Share ?? 0, f.Role, _side, foot + 14, Column);
                var others = Math.Clamp((int)Math.Floor((_h - y - Small - 14) / Row), 0, f.Programs.Count);
                if (others > 0)
                {
                    Titled(from + Side, y + 8, to - from - Side);
                    Lines(f.Programs.Take(others), from + Side, y + Small + 10, to - from - Side, own: true);
                }

                return;
            }

            var facts = f.Rows.Take(f.Programs.Count > 0 ? Math.Min(lines, f.RowsFirst + Math.Max(0, lines - f.RowsFirst - 5)) : lines).ToList();
            var programs = f.Programs.Take(lines - facts.Count).ToList();
            say(Column, facts.Count);
            Lines(facts, _side, foot + Head, Column);
            Lines(programs, _side, foot + Head + (facts.Count * Row), Column, own: true);
            ToTheFoot(from, y + Gap, _w - from, legend: true);
        }

        /// <summary>[S-20962] 560 wide and tall: two columns, under them the graph across the card.</summary>
        private void Large(Action<double, int?> say, double y, double foot)
        {
            var second = Math.Floor(_w / 2) + Side;
            var width = Math.Floor(_w / 2) - _side - Side;
            var right = _w - _side - second;
            double end;
            if (f.Programs.Count > 0)
            {
                say(width, f.Rows.Count);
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
                say(_w - (2 * _side), f.Rows.Count);
                var half = (f.Rows.Count + 1) / 2;
                Lines(f.Rows.Take(half), _side, foot + Head, width);
                Lines(f.Rows.Skip(half), second, foot + Head, right);
                end = foot + Head + (half * Row);
            }

            ToTheFoot(0, end + Side, _w, legend: true);
        }
    }
}
