using Themia.App.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Facts;

/// <summary>[S-21962] The form a one-fact card takes, tested in this order.</summary>
public enum FactForm
{
    /// <summary>The figure alone, in the middle.</summary>
    Dot,

    /// <summary>A tag over the figure, both in the middle.</summary>
    Tag,

    /// <summary>One line: the name left, the figure right, from 260 wide the context between.</summary>
    Line,

    /// <summary>60 to 99 wide: tag, figure and what it means, all left.</summary>
    Small,

    /// <summary>100 to 259 wide and low: the name over the figure, the context beside it.</summary>
    Two,

    /// <summary>100 to 259 wide and higher: name, figure, context, then the ladder.</summary>
    Stack,

    /// <summary>The head of 60: name left, figure right, under them the context and the one reason.</summary>
    Head,

    /// <summary>The head from 130 high: the larger figure, up to two lines of context.</summary>
    Tall,
}

/// <summary>
/// [S-21960] The one plan every one-fact card is laid by: which form its box takes, what of the record stands there and in which wording,
/// and where. Every text is whole or absent; nothing is cut, scaled or said twice. Lengths that hold text grow with the user's text size,
/// so larger text makes a card read as a smaller one. Whole DIPs. Pure.
/// </summary>
public static class FactCardPlan
{
    /// <summary>The left column's width on a card from 560 wide, between its insets.</summary>
    private const double Column = 276;

    /// <summary>What a card shows at most of rows in its right half.</summary>
    private const double Widest = 400;

    /// <summary>The gauge's arc: large, and small.</summary>
    private const double LargeArc = 136, SmallArc = 86;

    /// <summary>The form of a card <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static FactForm Form(double width, double height)
    {
        static double G(double length) => CardForms.Of(length);
        return width < G(30) || (width < G(60) && height < G(40)) ? FactForm.Dot
            : width < G(60) ? FactForm.Tag
            : height < G(50) ? FactForm.Line
            : width < G(100) ? FactForm.Small
            : width < G(260) ? height < G(88) ? FactForm.Two : FactForm.Stack
            : height < G(130) ? FactForm.Head
            : FactForm.Tall;
    }

    /// <summary>[S-21960] The natural size of <paramref name="kind"/>'s cards.</summary>
    public static (double Width, double Height) Natural(FactClass kind) => (300, kind == FactClass.Live ? 60 : 30);

    /// <summary>[S-21970] The natural size of a gauge.</summary>
    public static (double Width, double Height) NaturalGauge => (160, 130);

    /// <summary><paramref name="card"/> laid in its box.</summary>
    /// <param name="card">What the kind gives.</param>
    /// <param name="width">The card's width.</param>
    /// <param name="height">Its height.</param>
    /// <param name="measure">How wide a text is.</param>
    /// <param name="bare">On a transparent card: no inset at the sides.</param>
    /// <param name="gauge">The style Gauge, for a kind whose picture is a rail.</param>
    public static FactPlan Of(FactCard card, double width, double height, FactMeasure measure, bool bare = false, bool gauge = false)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(measure);
        if (!(width >= 1) || !(height >= 1))
        {
            return new FactPlan([]);
        }

        return new Layer(card, Math.Floor(width), Math.Floor(height), measure, bare).Lay(gauge);
    }

    /// <summary>How a figure is written: its number's step, its unit's, and its line.</summary>
    private readonly record struct Written(TypeStep Number, TypeStep Unit)
    {
        public double Line => Math.Ceiling(Number.LineHeight);
    }

    private sealed class Layer(FactCard card, double w, double h, FactMeasure measure, bool bare)
    {
        private readonly List<FactPart> _parts = [];
        private readonly HashSet<string> _said = new(StringComparer.CurrentCultureIgnoreCase);
        private readonly bool _quiet = card.Class == FactClass.Constant;
        private readonly bool _off = card.Off is not null;
        private readonly double _s = CardForms.Side(bare);

        private static readonly double Apart = FamilySpace.ColumnGap;

        // ---- the record, as its state has it --------------------------------------------------------------

        private FactPicture? Picture => _quiet || _off ? null : card.Picture;

        private FactPicture? Small => _quiet || _off ? null : card.SmallPicture;

        private FactGraph? Graph => _quiet || _off ? null : card.Graph;

        private bool Own => Graph is { Other: false };

        private string? Word => _off ? null : card.Level?.Word;

        private FactWords? Note => _off ? null : card.Note;

        private bool Stale => !_off && card.Stale is not null;

        /// <summary>The figures for a small card, the longest first.</summary>
        private List<FactFigure> Shorts
        {
            get
            {
                var last = card.Figures[^1];
                List<FactFigure> all = [last, .. card.ShortFigures];
                if (last.Bare is { } number)
                {
                    all.Add(number);
                }

                if (card.Dot is { } dot)
                {
                    all.Add(dot);
                }

                return all;
            }
        }

        private FactFigure Least => card.Dot ?? Shorts.MinBy(f => Wide(f, Cap))!;

        private IReadOnlyList<string> Tags => card.Tags.Count > 0 ? card.Tags : card.Names;

        /// <summary>"of 931 GB", where <paramref name="figure"/> does not say it itself.</summary>
        private IEnumerable<FactWords> Limit(FactFigure? figure) => !_off && card.Limit is { } limit && figure is not { Limited: true } ? [limit] : [];

        /// <summary>The note and the word that open a context.</summary>
        private IEnumerable<FactWords> Lead
        {
            get
            {
                if (_off || !card.NoteInContext)
                {
                    yield break;
                }

                if (Note is { } note)
                {
                    yield return note;
                }

                if (Word is { } word && (Note is null || !Note.Ways.Contains(word, StringComparer.CurrentCultureIgnoreCase)))
                {
                    yield return word;
                }
            }
        }

        private IReadOnlyList<FactWords> Context(bool tall = false) => card.Off ?? (tall ? card.ContextTall ?? card.Context : card.Context);

        // ---- steps ------------------------------------------------------------------------------------------

        private static double G(double length) => CardForms.Of(length);

        private static TypeStep Strongest(TypeStep step) => step with { SemiBold = true };

        private static TypeStep Regular(TypeStep step) => step with { SemiBold = false };

        private Written Cap => Of(Strongest(FamilyType.Caption), FamilyType.Caption);

        private Written Strong => Of(FamilyType.BodyStrong, FamilyType.Body);

        private Written Title => Of(FamilyType.Title, FamilyType.Body);

        private Written TitleSmall => Of(FamilyType.Title, FamilyType.Caption);

        private Written Big => Of(FamilyType.Big28, FamilyType.Body);

        private Written Of(TypeStep number, TypeStep unit) => new(_quiet ? Regular(number) : number, card.Kind == FigureKind.Pair ? Regular(number) : unit);

        private List<FactRun> Runs(FactFigure figure, Written step)
        {
            var role = _off ? ColourRole.TextSecondary : card.Level?.Colour ?? ColourRole.TextPrimary;
            var runs = new List<FactRun>();
            foreach (var part in figure.Parts)
            {
                if (part.Number.Length > 0)
                {
                    runs.Add(new FactRun(part.Number, _off ? Regular(step.Number) : step.Number, role));
                }

                if (part.Unit.Length > 0)
                {
                    runs.Add(new FactRun(part.Unit, step.Unit, ColourRole.TextSecondary));
                }
            }

            return runs;
        }

        // ---- measuring and writing ------------------------------------------------------------------------

        private double Wide(FactFigure figure, Written step) => Wide(Runs(figure, step));

        private double Wide(IReadOnlyList<FactRun> runs) => runs.Sum(r => measure(r.Text, r.Step));

        private double Wide(string text) => measure(text, FamilyType.Caption);

        private double WideBody(string text) => measure(text, FamilyType.Body);

        private FactFigure? Fit(IEnumerable<FactFigure> figures, Written step, double room) => figures.FirstOrDefault(f => Wide(f, step) <= room);

        private static string? Fit(IEnumerable<string> texts, double room, Func<string, double> wide) => texts.FirstOrDefault(t => wide(t) <= room);

        /// <summary>The first of <paramref name="names"/> that stands whole; where none does, the shortest, cut with an ellipsis: only a name ever is.</summary>
        private static string Named(IReadOnlyList<string> names, double room, Func<string, double> wide)
        {
            if (Fit(names, room, wide) is { } whole)
            {
                return whole;
            }

            return Cut(names.MinBy(wide)!, room, wide);
        }

        private static string Cut(string text, double room, Func<string, double> wide)
        {
            var kept = text.Length;
            while (kept > 1 && wide(text[..kept].TrimEnd() + "…") > room)
            {
                kept--;
            }

            return text[..kept].TrimEnd() + "…";
        }

        /// <summary>The figure where none stands whole: the shortest, and a figure that is a name (a drive's, a maker's) cut like one. A number never is.</summary>
        private FactFigure Shortest(double room, Written step)
            => card.Kind == FigureKind.Text && !_off && Wide(Least, step) > room ? FactFigure.Of(Cut(Least.Text, room, t => measure(t, step.Number))) : Least;

        private void Write(FactSpot spot, double x, double y, IReadOnlyList<FactRun> runs, double? width = null)
        {
            var high = runs.Max(r => Math.Ceiling(r.Step.LineHeight));
            _parts.Add(new FactText(spot, new GraphBox(Math.Round(x), Math.Round(y), width ?? Wide(runs), high), runs));
        }

        private void Name(double x, double y, string name, TypeStep step, bool quiet)
            => Write(FactSpot.Name, x, y, [new FactRun(name, step, quiet || _quiet ? ColourRole.TextSecondary : ColourRole.TextPrimary)]);

        private void Middle(FactSpot spot, double y, IReadOnlyList<FactRun> runs)
        {
            // A box too small for even the shortest at the user's text size cuts it evenly.
            var wide = Math.Min(w, Wide(runs));
            Write(spot, Math.Floor((w - wide) / 2), y, runs, wide);
        }

        private void Figure(double x, double y, FactFigure figure, Written step, bool end = false)
        {
            _said.Add(figure.Text);
            var runs = Runs(figure, step);
            Write(FactSpot.Figure, end ? x - Wide(runs) : x, y, runs);
        }

        private void Glyph(FactSpot spot, double x, double y, string glyph, ColourRole role)
            => _parts.Add(new FactGlyph(spot, new GraphBox(Math.Round(x), Math.Round(y), FamilyShape.Icon, FamilyShape.Icon), glyph, role));

        /// <summary>[S-21964] The pieces that stand whole on at most <paramref name="lines"/> lines, each in its longest wording that does.</summary>
        private List<List<string>> Pack(IEnumerable<FactWords> pieces, double room, int lines = 1)
        {
            var packed = new List<List<string>>();
            foreach (var piece in pieces)
            {
                if (piece.Ways.Any(_said.Contains))
                {
                    continue;
                }

                foreach (var way in piece.Ways)
                {
                    if (packed.Count > 0 && Wide(string.Join(", ", packed[^1]) + ", " + way) <= room)
                    {
                        packed[^1].Add(way);
                    }
                    else if (packed.Count < lines && Wide(First(piece, way)) <= room)
                    {
                        packed.Add([First(piece, way)]);
                    }
                    else
                    {
                        continue;
                    }

                    _said.Add(way);
                    break;
                }
            }

            return packed;

            static string First(FactWords piece, string way) => piece.AsIs ? way : FactCard.Capital(way);
        }

        /// <summary>The lines, 16 apart; the level's word in its colour. How many there are.</summary>
        private int Lines(List<List<string>> lines, double x, double y)
        {
            for (var i = 0; i < lines.Count; i++)
            {
                var runs = new List<FactRun>();
                foreach (var piece in lines[i])
                {
                    if (runs.Count > 0)
                    {
                        runs.Add(new FactRun(", ", FamilyType.Caption, ColourRole.TextSecondary));
                    }

                    runs.Add(Said(piece));
                }

                Write(FactSpot.Context, x, y + G(16 * i), Joined(runs));
            }

            return lines.Count;
        }

        private FactRun Said(string piece)
            => new(piece, FamilyType.Caption, Word is { } word && string.Equals(word, piece, StringComparison.CurrentCultureIgnoreCase) && card.Level?.Colour is { } role ? role : ColourRole.TextSecondary);

        /// <summary>Neighbours in one colour are one run, so a line is as wide as it was measured.</summary>
        private static List<FactRun> Joined(List<FactRun> runs)
        {
            var joined = new List<FactRun>();
            foreach (var run in runs)
            {
                if (joined.Count > 0 && joined[^1] is var last && last.Role == run.Role && last.Step == run.Step)
                {
                    joined[^1] = last with { Text = last.Text + run.Text };
                }
                else
                {
                    joined.Add(run);
                }
            }

            return joined;
        }

        /// <summary>[S-21969] "From 8:12 AM" and its mark; nothing where it has no room.</summary>
        private double Old(double x, double y, double room, bool end = false)
        {
            var words = Wide(card.From!);
            var wide = words + FamilySpace.S1 + FamilyShape.Icon;
            if (wide > room)
            {
                return 0;
            }

            var left = end ? x - wide : x;
            Write(FactSpot.Note, left, y, [new FactRun(card.From!, FamilyType.Caption, ColourRole.TextSecondary)]);
            Glyph(FactSpot.Note, left + words + FamilySpace.S1, y + CardForms.Middle(Math.Ceiling(FamilyType.Caption.LineHeight), FamilyShape.Icon), Glyphs.Warning, ColourRole.Caution);
            return wide;
        }

        // ---- the forms ------------------------------------------------------------------------------------

        public FactPlan Lay(bool gauge)
        {
            if (gauge && w >= G(100) && h >= G(90))
            {
                Gauge();
                return new FactPlan(_parts);
            }

            switch (Form(w, h))
            {
                case FactForm.Dot:
                    Alone(h / 2 - (Line / 2), w < G(30));
                    break;
                case FactForm.Tag:
                    Tag();
                    break;
                case FactForm.Line:
                    OneLine();
                    break;
                case FactForm.Small:
                    SmallStack();
                    break;
                case FactForm.Two:
                    TwoLines();
                    break;
                case FactForm.Stack:
                    Stack();
                    break;
                case FactForm.Head:
                    Head();
                    break;
                default:
                    Tall();
                    break;
            }

            return new FactPlan(_parts);
        }

        /// <summary>A line of Caption, whole.</summary>
        private static double Line => Math.Ceiling(FamilyType.Caption.LineHeight);

        /// <summary>The figure in the middle, or the glyph of a word that fits no card this small.</summary>
        private void Alone(double y, bool least)
        {
            var fit = Fit(Shorts, Cap, w - 4);
            if (fit is null && !_off && card.Glyph is { } glyph)
            {
                Glyph(FactSpot.Figure, CardForms.Middle(w, FamilyShape.Icon), y + CardForms.Middle(Line, FamilyShape.Icon), glyph, ColourRole.TextSecondary);
                return;
            }

            var figure = least ? card.Dot ?? fit ?? Least : fit ?? Least;
            var runs = Runs(figure, Cap);
            Middle(FactSpot.Figure, y, Wide(runs) > w - 1 ? [.. runs.Select(r => r with { Step = Regular(r.Step) })] : runs);
        }

        private void Tag()
        {
            if (Fit(Tags, w - 2, Wide) is not { } tag)
            {
                Alone(h / 2 - (Line / 2), least: false);
                return;
            }

            Middle(FactSpot.Name, h / 2 - Line, [new FactRun(tag, FamilyType.Caption, ColourRole.TextSecondary)]);
            Alone(h / 2, least: false);
        }

        private void OneLine()
        {
            var narrow = w < G(100);
            var small = narrow || h < G(26);
            var side = bare ? 0 : narrow ? FamilySpace.S1 : _s;
            var step = small ? Cap : Strong;
            var nameStep = small ? FamilyType.Caption : FamilyType.Body;
            var line = Math.Ceiling(nameStep.LineHeight);
            var y = (h / 2) - (line / 2);
            double WideName(string name) => measure(name, nameStep);

            IReadOnlyList<string> names = narrow ? Tags : [.. card.Names, .. card.Tags];
            var gap = narrow ? 3 : Apart;
            var found = (
                from figure in card.Figures.Concat(Shorts)
                from name in names
                where WideName(name) + gap + Wide(figure, step) + (2 * side) <= w
                select ((string Name, FactFigure Figure)?)(name, figure)).FirstOrDefault();
            var cutAddress = card.Address && !_off && found is { } pair && pair.Figure != card.Figures[0] && Wide(card.Figures[0], Cap) <= w - 6;
            if (found is not { } said || cutAddress)
            {
                if (cutAddress)
                {
                    Middle(FactSpot.Figure, h / 2 - (Line / 2), Runs(card.Figures[0], Cap));
                }
                else
                {
                    Alone(h / 2 - (Line / 2), least: false);
                }

                return;
            }

            Name(side, y, said.Name, nameStep, narrow);
            Figure(w - side, y, said.Figure, step, end: true);
            if (w < G(260))
            {
                return;
            }

            var x = Math.Max(_s + G(112), _s + WideName(said.Name) + Apart);
            var room = w - _s - Apart - Wide(said.Figure, step) - x;
            var top = (h / 2) - (Line / 2);
            if (Stale)
            {
                Old(x, top, room);
                return;
            }

            Lines(Pack(card.Off ?? [.. Limit(said.Figure), .. card.Line ?? [.. Lead, .. card.Context]], room), x, top);
        }

        private void SmallStack()
        {
            var side = bare ? 0 : FamilySpace.S2;
            var room = w - (2 * side);
            var y = h < G(60) ? Math.Round((h - G(40)) / 2) : G(6);
            Name(side, y, Named(Tags, room, Wide), FamilyType.Caption, quiet: true);
            if (card.Address && !_off && y + G(33) + Line <= h && Broken(room, 2) is { } halves)
            {
                for (var i = 0; i < halves.Count; i++)
                {
                    Write(FactSpot.Figure, side, y + G(17 + (16 * i)), Runs(halves[i], Cap));
                }

                return;
            }

            var figures = Shorts;
            var last = card.Figures[^1];
            var more = new List<FactWords>();
            FactFigure? figure = null;
            double under;
            if (!_quiet && card.Kind == FigureKind.Number)
            {
                figure = Fit(card.Limit is null ? [last] : [last, .. card.ShortFigures.Where(f => f.Text.EndsWith('%'))], TitleSmall, room);
            }

            if (figure is not null)
            {
                Figure(side, y + G(16), figure, TitleSmall);
                under = y + G(46);
            }
            else
            {
                figure = Fit(figures.Where(f => f != card.Dot || f == last), Strong, room) ?? (Wide(Least, Strong) <= room ? Least : null);
                var step = Strong;
                if (figure is null)
                {
                    (figure, step) = (Fit(figures, Cap, room) ?? Shortest(room, Cap), Cap);
                }

                if (figure == last.Bare && last.Parts[0] is { } only && !only.Number.Contains(':', StringComparison.Ordinal))
                {
                    more.Add(new FactWords(only.Unit.Trim()) { AsIs = true });
                }

                Figure(side, y + G(step == Strong ? 16 : 18), figure, step);
                under = y + G(36);
            }

            if (_off)
            {
                more.AddRange(card.Off!);
            }
            else
            {
                more.AddRange(Limit(figure));
                more.AddRange(card.Stack ?? card.Tile ?? [.. Lead, .. card.Context]);
            }

            var high = FactPictures.Small(Small, room);
            var low = h < G(90);
            var free = high > 0 && low ? 0 : h - 2 - under - (high > 0 ? high + FamilySpace.S1 : 0);
            var lines = Lines(Pack(more, room, (int)Math.Clamp(Math.Floor(free / G(16)), 0, 5)), side, under);
            if (high > 0)
            {
                var top = low ? under + (under - y > G(40) ? -1 : 2) : h - FamilySpace.S2 - high;
                if (top + high <= h - 2 && top >= under - 1 + (lines * G(16)))
                {
                    _parts.AddRange(FactPictures.LaySmall(Small!, side, top, room, Role));
                }
            }
        }

        /// <summary>An address on two or three lines, broken after a separator; null: a line is too long.</summary>
        private List<FactFigure>? Broken(double room, int most)
        {
            var text = card.Figures[0].Text;
            var mark = text.Contains(':', StringComparison.Ordinal) ? ':' : '.';
            var pieces = text.Split(mark);
            var lines = new List<string>();
            for (var i = 0; i < pieces.Length; i++)
            {
                var piece = pieces[i] + (i < pieces.Length - 1 ? mark : string.Empty);

                // Four numbers stand two and two; a longer address fills its lines.
                var halfway = mark == '.' && pieces.Length == 4 && i == 2;
                if (lines.Count > 0 && !halfway && Wide(FactFigure.Of(lines[^1] + piece), Cap) <= room)
                {
                    lines[^1] += piece;
                }
                else
                {
                    lines.Add(piece);
                }
            }

            return lines.Count <= most && lines.All(l => Wide(FactFigure.Of(l), Cap) <= room) ? [.. lines.Select(l => FactFigure.Of(l))] : null;
        }

        private void TwoLines()
        {
            var room = w - (2 * _s);
            var y = Math.Round((h / 2) - G(20));
            Name(_s, y, Named([.. card.Names, .. card.Tags], room, WideBody), FamilyType.Body, quiet: false);
            var figure = Fit(card.Figures.Concat(Shorts), Strong, room) ?? Shortest(room, Strong);
            Figure(_s, y + G(20), figure, Strong);
            var x = _s + Wide(figure, Strong) + Apart;
            Lines(Pack(card.Off ?? [.. Limit(figure), .. card.Tile?.Take(2) ?? [.. Lead, .. card.Context]], w - _s - x), x, y + G(23));
        }

        private void Stack()
        {
            var room = w - (2 * _s);
            var tall = h >= G(160);
            Name(_s, G(10), Named([.. card.Names, .. card.Tags], room, WideBody), FamilyType.Body, quiet: false);
            var y = G(32);
            if (card.Address && !_off && Fit(card.Figures, Strong, room) is null && Broken(room, 3) is { } lines)
            {
                foreach (var line in lines)
                {
                    _said.Add(card.Figures[0].Text);
                    Write(FactSpot.Figure, _s, y, Runs(line, Cap));
                    y += G(16);
                }
            }
            else
            {
                var (figure, step) = Largest(card.Figures, room, big: tall && w >= G(180));
                Figure(_s, y, figure, step);
                y += step.Line;
                if (Stale)
                {
                    y += Old(_s, y, room) > 0 ? G(16) : 0;
                }
                else
                {
                    y = Under(figure, y, room, tall);
                }
            }

            if (_off)
            {
                return;
            }

            if (tall)
            {
                Ladder(_s, y + FamilySpace.S1, room, wide: false);
                return;
            }

            var high = FactPictures.Small(Small, room);
            if (high > 0)
            {
                var probes = Small is FactProbes;
                var top = probes ? h - 2 - high : h - _s - high;
                if (bare && !probes)
                {
                    top = h - FamilySpace.Inset - high;
                }

                if (top >= y)
                {
                    _parts.AddRange(FactPictures.LaySmall(Small!, probes ? 0 : _s, top, probes ? w : room, Role));
                }
            }
            else if (Own && h - y >= 22)
            {
                Draw(Graph!, 0, h - 20, w, 20);
            }
        }

        private double Under(FactFigure figure, double y, double room, bool tall)
        {
            var small = FactPictures.Small(Small, room);
            var graph = !tall && small == 0 && Own && h - y >= G(40);
            var foot = tall ? 0 : small > 0 ? Small is FactProbes ? small + FamilySpace.S1 : small + FamilySpace.Inset : graph ? 24 : 6;
            var most = (int)Math.Clamp(Math.Floor((h - y - foot) / G(16)), 0, 3);
            IEnumerable<FactWords> said = card.Off ?? [.. Limit(figure), .. card.Tile ?? [.. Lead, .. Context(tall && Picture is not null)]];
            return y + G(16 * Lines(Pack(said, room, most), _s, y));
        }

        /// <summary>The figure on the largest step it stands whole on.</summary>
        private (FactFigure Figure, Written Step) Largest(IReadOnlyList<FactFigure> figures, double room, bool big)
        {
            foreach (var step in Steps(big))
            {
                if (Fit(figures, step, room) is { } figure)
                {
                    return (figure, step);
                }
            }

            return Fit(Shorts, Strong, room) is { } shorter ? (shorter, Strong) : (Fit(figures.Concat(Shorts), Cap, room) ?? Shortest(room, Cap), Cap);
        }

        private IEnumerable<Written> Steps(bool big)
            => _quiet ? [Strong] : big && !_off && card.Kind != FigureKind.Text ? [Big, Title, Strong] : [Title, Strong];

        /// <summary>The largest step on which a figure leaves a whole name its room; the name null where none does.</summary>
        private (string? Name, FactFigure Figure, Written Step) Pair(double room, bool big)
        {
            (string? Name, FactFigure Figure, Written Step)? Try(IEnumerable<Written> steps, IEnumerable<FactFigure> figures, IReadOnlyList<string> names)
            {
                foreach (var step in steps)
                {
                    foreach (var figure in figures)
                    {
                        if (Fit(names, room - Wide(figure, step) - Apart, WideBody) is { } name)
                        {
                            return (name, figure, step);
                        }
                    }
                }

                return null;
            }

            if ((Try(Steps(big), card.Figures, card.Names) ?? Try([Strong], card.Figures.Concat(card.Address ? [] : Shorts), [.. card.Names, .. card.Tags])) is { } pair)
            {
                return pair;
            }

            var alone = Fit(card.Figures.Concat(Shorts), Strong, room) ?? Shortest(room, Strong);
            var rest = room - Wide(alone, Strong) - Apart;
            return (!card.Address && rest >= G(40) ? Named([.. card.Names, .. card.Tags], rest, WideBody) : null, alone, Strong);
        }

        private double TopOf(Written step) => G(step == Big ? 6 : step == Title ? 5 : 10);

        /// <summary>The width of the head: all of a card under 560 wide, its left column from there.</summary>
        private double Left => w >= G(560) ? G(Column) + (2 * _s) : w;

        /// <summary>A long address: the name alone on the first line, the address whole on the second; whether it stands so.</summary>
        private bool LongAddress(double top, double room)
        {
            if (!card.Address || _off || Pair(room, big: false).Name is not null || Wide(card.Figures[0], Cap) > room)
            {
                return false;
            }

            Name(_s, top + G(10), Named([.. card.Names, .. card.Tags], room, WideBody), FamilyType.Body, quiet: false);
            Figure(_s, top + G(32), card.Figures[0], Cap);
            return true;
        }

        private void Head()
        {
            var right = Left - _s;
            var room = right - _s;
            var top = h < G(88) ? Math.Round((h - G(60)) / 2) : 0;
            if (LongAddress(top, room))
            {
                if (h >= G(88))
                {
                    Ladder(_s, G(52), room, w >= G(560));
                }

                return;
            }

            var (name, figure, step) = Pair(room, big: false);
            if (name is not null)
            {
                Name(_s, top + G(10), name, FamilyType.Body, quiet: false);
            }

            Figure(right, top + TopOf(step), figure, step, end: true);
            var body = h >= G(88);
            var pictured = body && Picture is not null && G(52) + FactPictures.Slot <= h;
            var end = 0.0;
            var line = top + G(32);
            var lead = new List<FactWords>();
            if (Stale)
            {
                end = Old(right, line, room, end: true);
            }
            else
            {
                // The large form of the small picture stands under the head: it leaves.
                var large = pictured || (body && Small is FactProbes && Own);
                var high = large ? 0 : FactPictures.Small(Small, FactPictures.Beside);
                if (high > 0)
                {
                    end = FactPictures.Beside;
                    _parts.AddRange(FactPictures.LaySmall(Small!, right - end, top + G(high > Line - 4 ? 32 : high > 4 ? 34 : 38), end, Role));
                    lead.AddRange(Lead);
                }
                else if (Note is { } note)
                {
                    var words = FactCard.Capital(note.Ways[^1]);
                    end = Wide(words);
                    Write(FactSpot.Note, right - end, line, [Said(words)]);
                    foreach (var way in note.Ways)
                    {
                        _said.Add(way);
                    }

                    lead.AddRange(Lead);
                }
                else if (Word is { } word && Small is null)
                {
                    end = Wide(word);
                    Write(FactSpot.Note, right - end, line, [Said(word)]);
                    _said.Add(word);
                }
                else
                {
                    lead.AddRange(Lead);
                }
            }

            IEnumerable<FactWords> said = card.Off ?? [.. Limit(figure), .. lead, .. Context(pictured && card.NoteInContext)];
            Lines(Pack(said, room - (end > 0 ? end + Apart : 0)), _s, line);
            if (body && !_off)
            {
                Ladder(_s, G(52), room, w >= G(560));
            }
        }

        private void Tall()
        {
            var right = Left - _s;
            var room = right - _s;
            var wide = w >= G(560);
            if (LongAddress(0, room))
            {
                Ladder(_s, G(52), room, wide);
                return;
            }

            var (name, figure, step) = Pair(room, big: true);
            if (name is not null)
            {
                Name(_s, G(10), name, FamilyType.Body, quiet: false);
            }

            Figure(right, TopOf(step), figure, step, end: true);
            var lines = 0;
            var free = room - Wide(figure, step) - Apart;
            if (Stale)
            {
                Old(_s, G(32), free);
            }
            else
            {
                IEnumerable<FactWords> said = card.Off ?? [.. Limit(figure), .. Lead, .. Context(Picture is not null || !card.NoteInContext)];
                lines = Lines(Pack(said, free, 2), _s, G(32));
            }

            if (!_off)
            {
                Ladder(_s, G(36 + (16 * Math.Max(1, lines))), room, wide);
            }
        }

        // ---- the ladder -----------------------------------------------------------------------------------

        private ColourRole Role => card.Level?.Colour ?? ColourRole.Accent;

        private void Ladder(double x, double y, double room, bool wide)
        {
            if (Picture is { } picture && h - y >= FactPictures.Slot)
            {
                Slot(picture);
                if (picture is FactTicks { Longer: { } longer } && h >= G(200) && h - y >= FactPictures.Slot)
                {
                    Slot(longer);
                }
            }

            var rows = card.Rows.Where(r => Holds(r, room)).ToList();
            var causes = card.Causes is { Rows.Count: > 0 } held ? held : null;
            if (wide)
            {
                Halves(x, y, room, rows, causes);
                return;
            }

            if (Own && h < G(200))
            {
                var rest = h - y;
                var gap = rest < G(60) ? FamilySpace.S1 : 0;
                if (rest >= 24)
                {
                    Draw(Graph!, 0, y + gap, w, rest - gap);
                }

                return;
            }

            var foot = h - 6;
            var need = Own ? Kept : 0;
            var most = Graph is null ? int.MaxValue : h >= G(300) ? 5 : 3;
            if (causes is { First: true })
            {
                Causes();
                Rows();
            }
            else
            {
                Rows();
                Causes();
            }

            if (Graph is { } graph)
            {
                var high = Math.Min(Highest, h - y - 4);
                if (high >= G(Own ? 60 : 80) && (Own || h >= G(200)))
                {
                    Draw(graph, 0, h - high, w, high);
                }
            }

            void Slot(FactPicture drawn)
            {
                var laid = FactPictures.Lay(drawn, x, y, room, Role, measure);
                _parts.AddRange(laid);
                foreach (var label in laid.OfType<FactText>())
                {
                    _said.Add(label.Text);
                }

                y += FactPictures.Slot + FamilySpace.S1;
            }

            void Rows() => y += CardForms.Row * Put(FactSpot.Rows, [.. rows.Take(most)], x, y, room, foot - need - y);

            void Causes()
            {
                if (causes is not null)
                {
                    y += Caused(causes, x, y, room, foot - need - y, h >= G(300) ? 5 : 3);
                }
            }
        }

        /// <summary>The graph's height where it has all it wants.</summary>
        private double Highest => Math.Round(Math.Max(G(170), w * 0.36));

        /// <summary>The least height kept for a graph.</summary>
        private double Kept => G(h < G(260) ? 80 : h < G(380) ? 110 : 150);

        private void Halves(double x, double y, double room, List<FactLine> rows, FactCauses? causes)
        {
            var edge = Left;
            var second = edge + (bare ? FamilySpace.S6 : FamilySpace.Inset);
            var beside = Math.Min(w - second - _s, G(Widest));
            var foot = h - 6;
            var top = G(5);
            bool Beside(FactLine row) => Holds(row, beside);
            if (h < G(260))
            {
                var put = Put(FactSpot.Rows, rows, x, y, room, foot - y);
                rows.RemoveRange(0, put);
                if (Own)
                {
                    Draw(Graph!, bare ? second : edge, FamilySpace.S2, w - (bare ? second : edge), h - FamilySpace.S2);
                }
                else if (causes is not null && Caused(causes, second, top, beside, foot - top, 5) > 0)
                {
                    return;
                }
                else if (rows.Where(Beside).ToList() is { Count: > 0 } rest && foot - top >= CardForms.Row)
                {
                    Put(FactSpot.Rows, rest, second, top, beside, foot - top);
                }
                else if (Graph is { } other && h >= G(200))
                {
                    Draw(other, bare ? second : edge, FamilySpace.S2, w - (bare ? second : edge), h - FamilySpace.S2);
                }

                return;
            }

            var high = Graph is null ? 0 : Math.Max(Kept, Math.Min(Highest, h - y - G(98)));
            var bottom = Graph is null ? foot : h - high - FamilySpace.S1;
            if (causes is not null)
            {
                Put(FactSpot.Rows, rows, x, y, room, bottom - y);
                Caused(causes, second, top, beside, bottom - top, 5);
            }
            else
            {
                var first = rows.Count < 3 ? rows.Count : Math.Min((rows.Count + 1) / 2, FactRows.Count(rows.Count, bottom - y));
                Put(FactSpot.Rows, rows[..first], x, y, room, bottom - y);
                Put(FactSpot.Rows, [.. rows[first..].Where(Beside).Take(5)], second, top, beside, bottom - top);
            }

            if (Graph is { } graph)
            {
                Draw(graph, 0, h - high, w, high);
            }
        }

        // ---- rows -----------------------------------------------------------------------------------------

        /// <summary>Whether a row stands whole in its shortest form, and says what the card does not say yet.</summary>
        private bool Holds(FactLine line, double room)
        {
            if (line.Range is not null)
            {
                return room >= G(100);
            }

            return Needs(line, line.Row.Names[^1], room) <= room && (line.Keeps || !line.Row.Values.Any(v => Repeats(v.Text)));
        }

        private double Needs(FactLine line, string name, double room)
        {
            var values = line.Row.Values;
            var before = (line.Lead is not null ? FamilyShape.Icon + FamilySpace.GlyphGap : 0)
                + (line.Row.Share is not null && room + (2 * _s) >= FactRows.Room ? FactRows.Bar + Apart : 0);
            return WideBody(name) + before + (values.Count > 0 ? Apart + values.Min(v => WideBody(v.Text)) : 0);
        }

        private static string Named(FactLine line, int way) => line.Row.Names[Math.Min(way, line.Row.Names.Count - 1)];

        private bool Repeats(string value)
            => value.Length > 0 && _said.Any(s => s.Equals(value, StringComparison.CurrentCultureIgnoreCase)
                || s.EndsWith(' ' + value, StringComparison.CurrentCultureIgnoreCase)
                || s.StartsWith(value + ' ', StringComparison.CurrentCultureIgnoreCase));

        /// <summary>As many rows as stand whole; how many do.</summary>
        private int Put(FactSpot spot, IReadOnlyList<FactLine> rows, double x, double y, double room, double height)
        {
            var count = FactRows.Count(rows.Count, height);
            if (count <= 0)
            {
                return 0;
            }

            // Rows of one list are named alike: where one needs a shorter name, all that have one take it.
            var shown = rows.Take(count).ToList();
            var way = 0;
            while (way < shown.Max(r => r.Row.Shorter.Count) && shown.Exists(r => Needs(r, Named(r, way), room) > room))
            {
                way++;
            }

            shown = [.. shown.Select(r => r with { Row = r.Row with { Name = Named(r, way), Shorter = [], Led = r.Lead is not null } })];
            var from = 0;
            while (from < count)
            {
                var ranged = shown[from].Range is not null;
                var to = from + 1;
                while (to < count && shown[to].Range is not null == ranged)
                {
                    to++;
                }

                if (ranged)
                {
                    for (var i = from; i < to; i++)
                    {
                        Range(spot, shown[i], x, y + (i * CardForms.Row), room);
                    }
                }
                else
                {
                    _parts.Add(new FactRowsPart(spot, new GraphBox(x - _s, y + (from * CardForms.Row), room + (2 * _s), (to - from) * CardForms.Row), shown[from..to]));
                }

                from = to;
            }

            return count;
        }

        /// <summary>[S-21966] A day's row on the week's stretch: its name, the day in words, low, bar, high; with no room for the bar the two figures.</summary>
        private void Range(FactSpot spot, FactLine line, double x, double y, double room)
        {
            var range = line.Range!;
            var top = y + CardForms.Middle(CardForms.Row, Math.Ceiling(FamilyType.Body.LineHeight));
            var right = x + room;
            var name = WideBody(line.Row.Name);
            void Text(double at, string text, TypeStep step, ColourRole role) => Write(spot, at, step == FamilyType.Caption ? y + CardForms.Middle(CardForms.Row, Line) : top, [new FactRun(text, step, role)]);

            Text(x, line.Row.Name, FamilyType.Body, ColourRole.TextSecondary);
            var from = x + name + Apart;
            var column = Math.Max(G(28), measure(range.High, FamilyType.BodyStrong));
            var lows = Math.Max(G(28), WideBody(range.Low));
            var bar = Math.Min(G(120), Math.Floor(right - column - lows - (2 * FamilySpace.S2) - from));
            if (bar < 48)
            {
                var both = range.Low + " " + range.High;
                if (WideBody(both) <= right - from)
                {
                    Text(right - WideBody(both), both, FamilyType.Body, ColourRole.TextPrimary);
                }

                return;
            }

            Text(right - measure(range.High, FamilyType.BodyStrong), range.High, FamilyType.BodyStrong, ColourRole.TextPrimary);
            var rail = right - column - FamilySpace.S2 - bar;
            var line4 = y + CardForms.Middle(CardForms.Row, FamilyShape.Track);
            _parts.Add(new FactShape(spot, new GraphBox(Math.Round(rail), line4, bar, FamilyShape.Track), ColourRole.Track, FamilyShape.Track / 2));
            var (start, end) = (Math.Round(Math.Clamp(range.From, 0, 1) * bar), Math.Round(Math.Clamp(range.To, 0, 1) * bar));
            var long4 = Math.Max(FamilyShape.Track, end - start);
            _parts.Add(new FactShape(spot, new GraphBox(Math.Round(rail) + Math.Min(start, bar - long4), line4, long4, FamilyShape.Track), ColourRole.TextTertiary, FamilyShape.Track / 2));
            var low = rail - FamilySpace.S2 - WideBody(range.Low);
            Text(low, range.Low, FamilyType.Body, ColourRole.TextSecondary);
            var until = rail - FamilySpace.S2 - lows - Apart;
            if (room + (2 * _s) < G(360))
            {
                return;
            }

            if (range.Chance is { } chance && from + Wide(chance) <= until)
            {
                Text(until - Wide(chance), chance, FamilyType.Caption, ColourRole.TextSecondary);
                until -= Wide(chance) + Apart;
            }

            var words = Math.Max(from, x + G(84));
            if (range.Said is { } said && words + Wide(said) <= until)
            {
                Text(words, said, FamilyType.Caption, ColourRole.TextSecondary);
            }
        }

        /// <summary>The causes under their title; the height they take, 0 where fewer than two (or than there are) stand.</summary>
        private double Caused(FactCauses causes, double x, double y, double room, double height, int most)
        {
            var title = G(24);
            var rows = causes.Rows.Where(r => Needs(r, r.Row.Names[^1], room) <= room).Take(most).ToList();
            var count = FactRows.Count(rows.Count, height - title);
            if (count < Math.Min(2, causes.Rows.Count) || Wide(causes.Title) > room)
            {
                return 0;
            }

            Write(FactSpot.Causes, x, y + G(6), [new FactRun(causes.Title, FamilyType.Caption, ColourRole.TextSecondary)]);
            Put(FactSpot.Causes, rows, x, y + title, room, height - title);
            return title + (count * CardForms.Row) + FamilySpace.S1;
        }

        // ---- the graph ------------------------------------------------------------------------------------

        private void Draw(FactGraph graph, double x, double y, double width, double height)
        {
            if (w >= G(560) && graph.Longer is { } longer)
            {
                graph = longer;
            }

            var low = height < G(60);
            if (graph is FactCourse course)
            {
                _parts.Add(new FactCurve(FactSpot.Graph, new GraphBox(x, y, width, height), course, low, bare && x > 0 ? 0 : _s));
                return;
            }

            if (graph is not FactHistory history)
            {
                return;
            }

            var peaked = false;
            if (!low)
            {
                var side = bare ? 0 : FamilySpace.Inset;
                var label = Wide(history.Label);
                if (label + (2 * side) <= width)
                {
                    Write(FactSpot.Graph, x + side, y, [new FactRun(history.Label, FamilyType.Caption, ColourRole.TextTertiary)]);
                }

                if (history.Peak?.Ways.FirstOrDefault(p => label + (2 * side) + Apart + Wide(p) <= width) is { } peak)
                {
                    peaked = history.Marked;
                    Write(FactSpot.Graph, x + width - side - Wide(peak), y, [new FactRun(peak, FamilyType.Caption, ColourRole.TextTertiary)]);
                }

                y += G(20);
                height -= G(20);
            }

            _parts.Add(new FactPlot(FactSpot.Graph, new GraphBox(x, y, width, height), history.Plot, peaked));
            if (history.Mark is { } mark && history.Plot.Top is > 0 and var top)
            {
                var at = Readings.MeterPlots.Air + ((height - (2 * Readings.MeterPlots.Air)) * (1 - Math.Clamp(mark / top, 0, 1)));
                _parts.Add(new FactDash(FactSpot.Graph, new GraphBox(x, y + Math.Min(Math.Round(at), height - 1), width, FamilyShape.Hairline)));
            }
        }

        // ---- the gauge ------------------------------------------------------------------------------------

        /// <summary>[S-21970] The arc, its figure in it, the limit or the word and the short name under it; wide, the name and the partner facts beside it.</summary>
        private void Gauge()
        {
            var big = w >= G(150) && h >= G(126);
            var size = big ? G(LargeArc) : G(SmallArc);
            var side = w >= G(290) && big;
            var radius = size / 2;
            var left = side ? _s : Math.Round((w - size) / 2);

            // The small block is the arc down to its name; the large one hangs from the top on a card that says more under it.
            var block = big ? radius + G(20) + Line : G(66) + Line;
            var top = big && (side || h < G(140)) ? G(12) : Math.Round((h - block) / 2);
            if (big && !side)
            {
                top = Math.Max(G(12), Math.Min(top, h - block));
            }

            var share = Picture is FactRail rail && double.IsFinite(rail.To) ? rail.To : (double?)null;
            var arc = Math.Round((0.75 * (size - FamilyShape.Track)) + FamilyShape.Track);
            _parts.Add(new FactArc(FactSpot.Picture, new GraphBox(left, top, size, arc), share, Role, big && share is not null ? card.Marks : []));

            var step = big ? Title : Of(FamilyType.BodyStrong, FamilyType.Caption);
            var inside = size - (2 * G(big ? 14 : 10));
            var figure = Fit(Shorts, step, inside) ?? Least;
            var runs = Runs(figure, step);
            var line = runs.Max(r => Math.Ceiling(r.Step.LineHeight));
            _said.Add(figure.Text);
            Write(FactSpot.Figure, left + Math.Round((size - Wide(runs)) / 2), top + radius - (big ? line : Math.Round(line * 0.65)), runs);
            if (big)
            {
                IEnumerable<FactWords> said = card.Off ?? [.. Limit(figure), .. Word is { } word ? [(FactWords)word] : Array.Empty<FactWords>()];
                if (Pack(said.Take(1), inside) is [[var under]])
                {
                    Write(FactSpot.Context, left + Math.Round((size - Wide(under)) / 2), top + radius, [Said(under)]);
                }
            }

            IReadOnlyList<string> names = card.GaugeNames.Count > 0 ? [.. card.GaugeNames, .. card.Tags] : [.. card.Names, .. card.Tags];
            if (!side)
            {
                var room = big ? size - G(24) : w - (2 * FamilySpace.S1);
                if (Fit(names, room, Wide) is { } name)
                {
                    Write(FactSpot.Name, Math.Round((w - Wide(name)) / 2), top + (big ? radius + G(20) : G(66)), [new FactRun(name, FamilyType.Caption, ColourRole.TextPrimary)]);
                }

                return;
            }

            var x = left + size + FamilySpace.S6;
            var beside = w - _s - x;
            if (Fit([.. card.Names, .. card.Tags], beside, WideBody) is { } whole)
            {
                Name(x, G(10), whole, FamilyType.Body, quiet: false);
            }

            if (_off)
            {
                return;
            }

            var rows = Put(FactSpot.Rows, [.. card.Rows.Where(r => Holds(r, beside))], x, G(34), beside, Math.Min(h, G(200)) - G(38));
            if (card.Causes is { Rows.Count: > 0 } causes && h >= G(200))
            {
                var under = Math.Max(top + arc, G(34) + (rows * CardForms.Row)) + FamilySpace.S1;
                Caused(causes, _s, under, Math.Min(w - (2 * _s), G(Widest)), h - 6 - under, 5);
            }
        }
    }
}
