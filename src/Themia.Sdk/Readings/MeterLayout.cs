using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Cards;
using Themia.Sdk.Facts;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>
/// [S-22600] The one arrangement of every system meter (WR-176, WR-177): the card's size alone says on which type step a text stands, where it
/// stands and what surrounds it; a kind only says the words. So two kinds in two boxes of one size are the same card. The bar chart
/// is <see cref="MeterBars"/>'s, the gauge's band is placed here. Pure; the view draws what it returns.
/// </summary>
public static partial class MeterLayout
{
    /// <summary>[S-20959] A new card with a graph: two with their gap are as tall as a list of eight thin rows.</summary>
    public static readonly WidgetSizing Natural = WidgetSizing.Of(300, 130 - HeadLayout.NaturalBand);

    /// <summary>[S-24630] A new card with one bar: the bar slim under its title bar. Any height more is only a thicker bar.</summary>
    public static readonly WidgetSizing Slim = WidgetSizing.Of(300, 60 - HeadLayout.NaturalBand);

    /// <summary>[S-24631] A new card with a low picture (an arc, a row of days or moons, a cover beside its buttons) and words that need its width.</summary>
    public static readonly WidgetSizing Low = WidgetSizing.Of(300, 100 - HeadLayout.NaturalBand);

    /// <summary>[S-24630] [S-24631] A new card in <paramref name="style"/>, without its title bar.</summary>
    /// <param name="two">Whether it says two directions, whose words need a wider card than one figure's gauge.</param>
    public static WidgetSizing NaturalIn(MeterStyle style, bool two = false) => style switch
    {
        MeterStyle.Bar => Slim,
        MeterStyle.Gauge => two ? Low : WidgetSizing.Of(FactSizes.Gauge.Width, FactSizes.Gauge.Height - HeadLayout.NaturalBand),
        MeterStyle.Rise => WidgetSizing.Of(120, 130 - HeadLayout.NaturalBand),
        MeterStyle.Values => WidgetSizing.Of(200, 0),
        _ => Natural,
    };

    /// <summary>
    /// [S-22601] What the title bar asks before it stands on a card <paramref name="width"/> by <paramref name="height"/>: room for the name and the
    /// figure beside each other, and under it for the graph. It is where the values are said (WR-187), so it stands on smaller cards than a list's.
    /// </summary>
    /// <param name="facts">What it shows: a fact without a graph has no body to stand a bar over, so the card says its name itself ([S-22611]).</param>
    public static HeadItem Body(double width, double height, MeterFacts? facts = null)
        => new(width >= CardForms.Of(100) && height >= CardForms.Of(facts is { Worded: true, Bare: false } ? 80 : 60) && Graphed(facts) ? 0 : double.PositiveInfinity, 0, Own: true);

    /// <summary>Whether there is anything to draw besides words; nothing read (yet) counts as it: the card keeps its form.</summary>
    public static bool Graphed(MeterFacts? facts) => facts is null or { Bare: true } or { Plot: not null } or { Share: not null } or { Trend: not null } or { Picture: not null } or { Directions.Count: > 0 };

    public static MeterFace Fit(MeterFacts facts, MeterRoom room, MeterRuler ruler)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(ruler);
        var rows = MeterRows.Of(facts, room, ruler);
        if (room.Style == MeterStyle.Values && rows.Lines > 0)
        {
            var list = new Pen(facts, room, MeterSize.Of(room), ruler);
            list.Rows(rows);
            return new MeterFace(list.Parts);
        }

        room = rows.Under(room);
        var pen = new Pen(facts, room, MeterSize.Of(room, MeterSize.Alone(facts, room), Graphed(facts)), ruler);
        pen.Draw();
        pen.Rows(rows);
        return new MeterFace(pen.Parts);
    }

    /// <summary>
    /// [S-20960] [S-24904] The title bar's wordings, open or rolled up, longest first; it says the first that is whole beside the title. Values alone, each
    /// with what it means for the pointer ([S-24905]) and a comma between two ([S-24906]); where not all have room their units are cut short, then the
    /// last leaves: never nothing while one fits.
    /// </summary>
    /// <returns>The wordings, and how many of the last ones are cut short ("3.4 M").</returns>
    public static (IReadOnlyList<IReadOnlyList<MeterRun>> Words, int Brief) Overview(MeterFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        static MeterRun Quiet(string text) => new(text, MeterStep.Caption, ColourRole.TextSecondary);
        var dim = facts.Stale is null ? ColourRole.TextSecondary : ColourRole.TextTertiary;
        var plain = facts.Stale is null ? ColourRole.TextPrimary : ColourRole.TextTertiary;
        var comma = new MeterRun(Str.Shell_Transfer_ListSeparator.Text(), MeterStep.Caption, dim) { Parts = true };
        var meaning = facts.Own is [var only] ? only.Names[0] : facts.Meaning;
        static MeterRun[] Told(string tip, string arrow, MeterWord figure, ColourRole role, ColourRole unit)
            => [.. arrow.Length > 0 ? new[] { Quiet(arrow + " ") with { Tip = tip } } : [], new(figure.Value, MeterStep.BodyStrong, role) { Tip = tip }, new(figure.Unit, MeterStep.Caption, unit) { Tip = tip }];
        MeterRun[] Said(MeterWord figure, ColourRole role) => Told(meaning, string.Empty, figure, role, dim);

        if (!facts.Bare && (facts.Answers is not [null] || facts.Directions.Count > 1))
        {
            // Each value whole and cut short; null: nothing shorter says it.
            (MeterRun[] Whole, MeterRun[]? Brief) Way(string tip, string arrow, MeterWord figure, MeterWord? small, ColourRole role)
                => (Told(tip, arrow, figure, role, dim), small is null ? null : Told(tip, arrow, small, role, dim));
            (MeterRun[] Whole, MeterRun[]? Brief) One(MeterRow? row) => row is null
                ? Way(meaning, string.Empty, facts.Figure, facts.Figure.Brief is null ? null : facts.Figure.Shortened, facts.Role)
                : row.Own is { } own ? Way(row.Names[0], row.Arrow, own, own.Brief is null ? null : own.Shortened, plain)
                : Way(row.Names[0], row.Arrow, MeterWord.Of(row.Figures[0].Text), row.Figures.Count > 1 ? MeterWord.Of(row.Figures[^1].Text) : null, plain);
            var values = facts.Answers is not [null] ? facts.Answers.Select(One).ToList()
                : [.. facts.Directions.Select((d, i) => Way(i < facts.Own.Count ? facts.Own[i].Names[0] : d.Name, d.Arrow, d.Figure, d.Figure.Brief is null ? null : d.Figure.Shortened, plain))];
            if (values.Count == 0)
            {
                return ([[]], 0);
            }

            IReadOnlyList<MeterRun> Joined(int count, bool small)
                => [.. values.Take(count).SelectMany((v, i) => (i > 0 ? new[] { comma } : []).Concat(small ? v.Brief ?? v.Whole : v.Whole))];
            List<IReadOnlyList<MeterRun>> told = [];
            for (var count = values.Count; count > 0; count--)
            {
                told.Add(Joined(count, small: false));
                if (values.Take(count).Any(static v => v.Brief is not null))
                {
                    told.Add(Joined(count, small: true));
                }
            }

            // The least is the figure without its arrow.
            var (first, brief) = values[0];
            if (brief is not null && brief.Length > 2)
            {
                told.Add(brief[1..]);
            }

            return (told, brief is null ? 0 : brief.Length > 2 ? 2 : 1);
        }

        var figure = Said(facts.Figure, facts.Role);
        if (facts is { Bare: false, Change: { } change })
        {
            // [S-23960] The change after the name, the figure with its unit at the bar's end.
            MeterRun[] moved = [new(change.Text, MeterStep.Caption, facts.Stale is null ? change.Role : ColourRole.TextTertiary, AfterName: true), Quiet("   ")];
            MeterRun[] least = Said(facts.Figure with { Value = facts.Figure.Least ?? facts.Figure.Value, Held = facts.Figure.LeastHeld ?? facts.Figure.Held }, facts.Role);
            IReadOnlyList<MeterRun>[] told =
            [
                .. facts.Detail is { } detail ? new MeterRun[][] { [.. moved, new(detail.Value, MeterStep.Caption, dim), comma, .. figure] } : [],
                [.. moved, .. figure],
                [.. moved, .. least],
                figure,
                least,
            ];
            return (told, 2);
        }

        // [S-22724] A second quiet fact before the figure, whole or not at all.
        if (facts is { Bare: false } and ({ Detail: not null } or { Picture: not null, Worded: false }))
        {
            var least = facts.Figure.Least is { } small ? facts.Figure with { Value = small, Held = facts.Figure.LeastHeld ?? FigureTemplate.Of(small), Unit = string.Empty, HeldUnit = null } : null;
            return ([.. facts.Detail is { } aside ? new MeterRun[][] { [new(aside.Value, MeterStep.Caption, dim), comma, .. figure] } : [], figure, .. least is null ? new MeterRun[][] { } : [Said(least, facts.Role)]], least is null ? 0 : 1);
        }

        return facts.Figure.Brief is null ? ([figure], 0)
            : ([figure, Said(facts.Figure.Shortened, facts.Role)], 1);
    }

    /// <summary>
    /// [S-23960] A wording in its two places: what stands after the name (null: nothing), and what stands at the bar's end. The blank between them
    /// is counted in the wording's room and drawn in neither: the bar's own gaps stand there.
    /// </summary>
    public static (MeterRun? AfterName, IReadOnlyList<MeterRun> AtEnd) Placed(IReadOnlyList<MeterRun> words)
    {
        ArgumentNullException.ThrowIfNull(words);
        return words is [{ AfterName: true } first, var gap, ..] && string.IsNullOrWhiteSpace(gap.Text) ? (first, [.. words.Skip(2)]) : (null, words);
    }

    /// <summary>[S-24904] The values of a wording, each on its own, with the comma behind it.</summary>
    public static IReadOnlyList<MeterValue> Values(IReadOnlyList<MeterRun> words)
    {
        ArgumentNullException.ThrowIfNull(words);
        List<MeterValue> values = [];
        List<MeterRun> runs = [];
        foreach (var word in words)
        {
            if (!word.Parts)
            {
                runs.Add(word);
                continue;
            }

            values.Add(new([.. runs], word));
            runs.Clear();
        }

        return runs.Count > 0 ? [.. values, new([.. runs], null)] : values;
    }

    /// <summary>The blank after <paramref name="comma"/>, which a text that ends in it does not count.</summary>
    public static double Gap(MeterRun comma, MeterRuler ruler)
    {
        ArgumentNullException.ThrowIfNull(ruler);
        return Math.Max(0, ruler($"0{comma.Text}0", comma.Step) - ruler($"0{comma.Text.TrimEnd()}0", comma.Step));
    }

    /// <summary>What a wording takes on the title bar.</summary>
    public static double Wide(IReadOnlyList<MeterRun> words, MeterRuler ruler)
    {
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(ruler);
        return words.Sum(r => r.Parts ? ruler(r.Text.TrimEnd(), r.Step) + Gap(r, ruler) : ruler(r.Text, r.Step));
    }

    /// <summary>
    /// [S-20960] The name a rolled-up title bar says in <paramref name="room"/>: the longest that is whole beside the shortest whole wording of the
    /// <see cref="Overview"/>, which is held at its widest, so the name never follows the value. Where the figure stands beside none, the longest
    /// that is whole alone.
    /// </summary>
    /// <param name="gap">What the bar keeps between the two and after the figure.</param>
    /// <param name="stays">The figure stands whatever the name leaves it (a title bar over its graph): then the shortest name, never a long one cut.</param>
    public static string RolledTitle(IReadOnlyList<string> titles, MeterFacts facts, double room, double gap, MeterRuler ruler, bool stays = false)
    {
        ArgumentNullException.ThrowIfNull(titles);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(ruler);

        // A kind whose title bar cuts its one name says the body's shorter one before it says no figure.
        titles = titles.Count == 1 ? [titles[0], .. facts.ShortTitles] : titles;
        var (words, brief) = Overview(Widest(facts));
        double Figure(int fromEnd) => gap + Wide(words[^fromEnd], ruler);

        // Beside the figure cut short only the shortest name: a wider bar never says a shorter one than that.
        return MeterNames.Fit(titles, room - Figure(brief + 1), t => ruler(t, MeterStep.BodyStrong))
            ?? (ruler(titles[^1], MeterStep.BodyStrong) + Figure(1) <= room ? titles[^1] : null)
            ?? (stays ? titles[^1] : null)
            ?? titles.FirstOrDefault(t => ruler(t, MeterStep.BodyStrong) <= room)
            ?? titles[^1];
    }

    /// <summary>[S-20960] The facts with every figure at its widest: what the rolled-up bar chooses its wording by, so it never follows the value.</summary>
    public static MeterFacts Widest(MeterFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return facts with
        {
            Figure = Held(facts.Figure),
            Detail = facts.Detail is { } detail ? Held(detail) : null,
            Change = facts.Change is { } change ? change with { Text = change.Held } : null,
            Directions = [.. facts.Directions.Select(d => d with { Figure = Held(d.Figure) })],
            Answers = [.. facts.Answers.Select(static r => r is null ? null : r with { Own = r.Own is { } own ? Held(own) : null, Figures = [.. r.Figures.Select(static f => f with { Text = f.Held })] })],
        };
    }

    /// <summary>A figure at its widest.</summary>
    private static MeterWord Held(MeterWord word) => word with { Value = word.Held ?? FigureTemplate.Of(word.Value), Least = word.LeastHeld ?? word.Least, Unit = word.HeldUnit ?? word.Unit };

    /// <summary>[S-22602] One card being laid: its facts on the places its size gives.</summary>
    private sealed partial class Pen(MeterFacts f, MeterRoom room, MeterSize s, MeterRuler ruler)
    {
        private readonly double _w = Math.Floor(room.Width);
        private readonly double _h = Math.Floor(Math.Max(0, room.Height - room.Bar));

        public List<MeterPart> Parts { get; } = [];

        private double Inner => Math.Max(0, _w - (2 * s.Side));

        private bool Dim => f.Stale is not null;

        private ColourRole Quiet => Dim ? ColourRole.TextTertiary : ColourRole.TextSecondary;

        /// <summary>The two directions; none for a kind of one figure, nor where nothing is read.</summary>
        private IReadOnlyList<MeterDirection> Ways => f.Bare ? [] : f.Directions;

        /// <summary>The one direction shown where both have no room: the busier.</summary>
        private MeterDirection Busier => Ways[1].Now > Ways[0].Now ? Ways[1] : Ways[0];

        private bool Solo => !f.Bare && MeterSize.Alone(f, room);

        public void Draw()
        {
            Place();

            // [S-22709] WR-10: a card too small for the reason says that there is no reading, never nothing.
            if (f.Bare && Parts.Count == 0 && room.Bar <= 0)
            {
                var step = Wide(MessageLayout.Unsaid, MeterStep.Caption) <= _w && MeterSteps.Line(MeterStep.Caption) <= _h ? MeterStep.Caption : MeterStep.Least;
                Text(MessageLayout.Unsaid, step, Quiet, Math.Max(0, Math.Floor((_w - Wide(MessageLayout.Unsaid, step)) / 2)), Math.Max(0, Math.Floor((_h - MeterSteps.Line(step)) / 2)));
            }
        }

        private void Place()
        {
            // [S-22608] A graph never has a text on it or beside it: the title bar says the figures, else nothing does. Without a reading the reason stands there.
            if (Solo)
            {
                Styled();
                return;
            }

            if (room.Bar > 0)
            {
                Context(s.Side, s.Top, Inner);
                return;
            }

            switch (s.Form)
            {
                case MeterForm.Alone:
                    Alone();
                    break;
                case MeterForm.Line:
                    Line();
                    break;
                case MeterForm.Row:
                    InARow();
                    break;
                default:
                    Card();
                    break;
            }
        }

        // ---- the texts -------------------------------------------------------------------------------

        private double Wide(string text, MeterStep step) => text.Length == 0 ? 0 : Math.Ceiling(ruler(text, step));

        private double Wide(IReadOnlyList<MeterRun> runs) => runs.Sum(r => Wide(r.Text, r.Step));

        private double Held(MeterWording text) => Math.Max(Wide(text.Held, MeterStep.Caption), Wide(text.Text, MeterStep.Caption));

        private void Text(IReadOnlyList<MeterRun> runs, double x, double y, double line, bool atEnd = false, double most = double.PositiveInfinity)
        {
            var wide = Wide(runs);
            if (runs.Count > 0 && wide > 0)
            {
                Parts.Add(new MeterText(new(x, y, Math.Min(wide, most), line), runs, Cut: wide > most, AtEnd: atEnd));
            }
        }

        private void Text(string text, MeterStep step, ColourRole role, double x, double y, double most = double.PositiveInfinity)
            => Text([new(text, step, role)], x, y, MeterSteps.Line(step), most: most);

        /// <summary>The name where no title bar says it, on the title's own step ([S-22601]).</summary>
        private void Name(double x, double y, double width)
        {
            if (!room.Named || s.Name <= 0)
            {
                return;
            }

            string[] names = [f.Title, .. f.ShortTitles];
            var name = MeterNames.Fit(names, width, t => Wide(t, s.NameStep)) ?? names[^1];
            Text(name, s.NameStep, ColourRole.TextPrimary, x, y, width);
        }

        /// <summary>
        /// A figure in <paramref name="width"/>: its unit whole, in short, or none, by the widest it can become; after it, quiet, what it is a
        /// share of, where that has room.
        /// </summary>
        private List<MeterRun> Figure(MeterWord word, double width, string before = "", string after = "", ColourRole? role = null)
        {
            var lead = before.Length > 0 ? before + " " : string.Empty;
            double Taken(MeterWord w) => Wide(lead, s.Unit) + (MeterLayout.Held(w) is var held ? Wide(held.Value, s.Figure) + Wide(held.Unit, s.Unit) : 0);
            var said = Taken(word) <= width ? word : Taken(word.Shortened) <= width ? word.Shortened : word with { Unit = string.Empty, HeldUnit = string.Empty };
            var step = s.Figure;

            // [S-23965] A price is rounded before its currency goes.
            if (f.Lasts && Taken(word) > width && word.Least is { } rounded && word with { Value = rounded, Held = word.LeastHeld } is var brief && Taken(brief) <= width)
            {
                said = brief;
            }

            // [S-22950] An answer in words ("Stops in 45m") says its least one ("45m") before it goes small.
            if (said.Unit.Length == 0 && said.Least is { } least && (word.Unit.Length > 0 || (f is { Picture: not null, Worded: false } && Taken(word) > width)))
            {
                said = said with { Value = least, Held = said.LeastHeld ?? said.Held };
            }

            // An address or a word is never cut: it goes down a step where it is wider than the card.
            foreach (var smaller in new[] { MeterStep.BodyStrong, MeterStep.CaptionStrong, MeterStep.Caption, MeterStep.Least })
            {
                if (said.Unit.Length == 0 && Wide(lead, s.Unit) + Wide(said.Value, step) > width && Wide(said.Value, smaller) < Wide(said.Value, step))
                {
                    step = smaller;
                }
            }

            List<MeterRun> runs = [new(said.Value, step, role ?? (Dim ? ColourRole.TextTertiary : f.Role))];
            if (said.Unit.Length > 0)
            {
                runs.Add(new(said.Unit, s.Unit, Quiet));
            }

            if (after.Length > 0 && Taken(said) + Wide(" " + after, MeterStep.Caption) <= width)
            {
                runs.Add(new(" " + after, MeterStep.Caption, Quiet));
            }

            return lead.Length > 0 ? [new(lead, s.Unit, Quiet), .. runs] : runs;
        }

        private List<MeterRun> Figure(MeterDirection way, double width, bool marked) => Figure(way.Figure, width, marked ? way.Mark : string.Empty, role: Dim ? ColourRole.TextTertiary : ColourRole.TextPrimary);

        private double FigureLine => MeterSteps.Line(s.Figure);

        private static double Small => MeterSteps.Line(MeterStep.Caption);

        /// <summary>What the figure means; of an old reading without a title bar, since when.</summary>
        private IReadOnlyList<MeterWording> Contexts => f.Stale is { } old && room.Bar <= 0 ? [old, .. f.StaleShort.Length > 0 ? new MeterWording[] { f.StaleShort } : []] : f.Contexts;

        /// <summary>The first wording that is whole in <paramref name="width"/> at its widest.</summary>
        private MeterWording? First(IEnumerable<MeterWording> wordings, double width)
        {
            foreach (var wording in wordings)
            {
                if (wording.Text.Length > 0 && Held(wording) <= width)
                {
                    return wording;
                }
            }

            return null;
        }

        /// <summary>[S-22603] The one line under the figure: what it means. The card is laid by its context, whatever is said in its place meanwhile.</summary>
        private void Context(double x, double y, double width)
        {
            var context = First(Contexts, width);
            var text = f.Instead.Count > 0 && !Dim && First(f.Instead, context is { } c ? Held(c) : width) is { } still ? still.Text : context?.Text ?? string.Empty;
            if (text.Length > 0)
            {
                Text(text, MeterStep.Caption, Quiet, x, y);
            }
        }

        // ---- the small forms -------------------------------------------------------------------------

        /// <summary>Under 60 wide: the figure, its name over it where there is the height.</summary>
        private void Alone()
        {
            var name = room.Named && s.Name > 0 ? s.Name : 0;
            var most = _w - 2;
            var line = FigureLine;
            void Middle(List<MeterRun> runs, double y) => Text(runs, Math.Max(0, Math.Floor((_w - Wide(runs)) / 2)), y, line);
            var top = Math.Max(0, Math.Floor((_h - name - line) / 2));
            if (name > 0)
            {
                string[] names = [f.Title, .. f.ShortTitles];
                var said = MeterNames.Fit(names, most, t => Wide(t, s.NameStep)) ?? names[^1];
                Text(said, s.NameStep, ColourRole.TextPrimary, Math.Max(1, Math.Floor((_w - Wide(said, s.NameStep)) / 2)), top, most);
            }

            Middle(Ways.Count > 1 ? Figure(Busier, most, marked: true) : Figure(f.Figure, most), top + name);
        }

        /// <summary>A low card: the name at the start, the figure at the end; of two directions each in the room of its widest ([S-22613]).</summary>
        private void Line()
        {
            var y = Math.Max(0, Math.Floor((_h - FigureLine) / 2));
            var held = Wide(Ends(Inner, held: true));
            var runs = Ends(Inner);
            var named = room.Named ? Inner - held - FamilySpace.S3 : 0;
            var alone = !room.Named || named < HeadForms.LeastTitle;
            if (Ways.Count > 1 && Both(Inner))
            {
                var half = Half(Inner);
                var x = alone ? s.Side : _w - s.Side - held;
                foreach (var way in Ways)
                {
                    var most = Figure(way with { Figure = MeterLayout.Held(way.Figure) }, half, marked: true);
                    var now = Figure(way, half, marked: true);
                    Text([now[0]], x, y, FigureLine);
                    Text([.. now.Skip(1)], x + Wide([.. most.Take(2)]) - Wide([.. now.Take(2)]) + Wide([now[0]]), y, FigureLine);
                    x += Wide(most) + FamilySpace.S4;
                }
            }
            else
            {
                Text(runs, alone ? s.Side : _w - s.Side - Wide(runs), y, FigureLine, atEnd: !alone);
            }

            if (!alone)
            {
                var top = Math.Max(0, Math.Floor((_h - MeterSteps.Line(s.NameStep)) / 2));

                // [S-22630] The change after a name that is whole, as in the title bar, on its baseline.
                if (f.Change is { } change && s.Name > 0 && Wide(f.Title, s.NameStep) + Wide(Gap + change.Held, MeterStep.Caption) <= named)
                {
                    Text([new(f.Title, s.NameStep, ColourRole.TextPrimary), new(Gap + change.Text, MeterStep.Caption, Dim ? ColourRole.TextTertiary : change.Role)], s.Side, top, MeterSteps.Line(s.NameStep));
                }
                else
                {
                    Name(s.Side, top, named);
                }
            }
        }

        private const string Gap = "  ";

        /// <summary>Low and wide: the name over its line at the start, the figure at the end.</summary>
        private void InARow()
        {
            var runs = Ends(Inner);
            var end = Wide(runs);
            Text(runs, _w - s.Side - end, Math.Floor((_h - FigureLine) / 2), FigureLine, atEnd: true);
            var width = Inner - Wide(Ends(Inner, held: true)) - FamilySpace.S4;
            var top = Math.Floor((_h - s.Name - Small) / 2);
            if (width >= HeadForms.LeastTitle)
            {
                Name(s.Side, top, width);
                Context(s.Side, top + s.Name, width);
            }
        }

        /// <summary>The figure at a line's end; of two directions both with their marks where they are whole, else the busier. <paramref name="held"/>: at their widest, which the name's room is reckoned by.</summary>
        private List<MeterRun> Ends(double width, bool held = false)
        {
            MeterWord Said(MeterWord word) => held ? MeterLayout.Held(word) : word;
            MeterDirection Way(MeterDirection way) => way with { Figure = Said(way.Figure) };
            if (Ways.Count < 2)
            {
                return Figure(Said(f.Figure), width);
            }

            return Both(width)
                ? [.. Figure(Way(Ways[0]), Half(width), marked: true), new("    ", s.Unit, Quiet), .. Figure(Way(Ways[1]), Half(width), marked: true)]
                : Figure(Way(Busier), width, marked: true);
        }

        private static double Half(double width) => Math.Floor((width - FamilySpace.S4) / 2);

        /// <summary>Whether both directions have room in <paramref name="width"/> at their widest.</summary>
        private bool Both(double width)
            => Ways.All(way => Wide(way.Mark + " ", s.Unit) + (MeterLayout.Held(way.Figure) is var most ? Wide(most.Value, s.Figure) + Wide(most.Unit, s.Unit) : 0) <= Half(width));

        // ---- the card --------------------------------------------------------------------------------

        /// <summary>[S-22602] The name where no bar says it, the figure and its line, the same at every size (WR-180): a larger card has a larger graph.</summary>
        private void Card()
        {
            Name(s.Side, s.Top, Inner);
            var y = s.Top + s.Name;
            Text(Ways.Count > 1 ? Figure(Busier, Inner, marked: true) : Figure(f.Figure, Inner, after: f.ShareName), s.Side, y, FigureLine);
            if (s.Line)
            {
                Context(s.Side, y + FigureLine, Inner);
            }
        }
    }
}
