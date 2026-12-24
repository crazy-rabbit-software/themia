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

        var told = new Dictionary<(double, double), IReadOnlySet<string>>();
        var held = Held(card);
        return At(Math.Floor(width), Math.Floor(height)).Lay();

        Layer At(double w, double h) => new(card, w, h, measure, bare, gauge, Told, held);

        // What the card of a larger box says, once a box.
        IReadOnlySet<string> Told(double w, double h)
        {
            if (!told.TryGetValue((w, h), out var said))
            {
                var larger = At(w, h);
                larger.Lay();
                told[(w, h)] = said = larger.Told;
            }

            return said;
        }
    }

    /// <summary>
    /// [S-21976] The wordings whose value may grow, each with the ones that keep its room. A phrase that has fewer wordings than its held one
    /// has the shorter ones: "Good" stands wherever "Risky" does, though that word has a longer form.
    /// </summary>
    private static Dictionary<string, List<string>> Held(FactCard card)
    {
        var held = new Dictionary<string, List<string>>(StringComparer.CurrentCultureIgnoreCase);
        FactWords?[] once = [card.Limit, card.Note, card.Level?.Said, (card.Graph as FactHistory)?.Peak, (card.Graph?.Longer as FactHistory)?.Peak, .. Ends(card.Picture)];
        foreach (var words in once.OfType<FactWords>().Concat(card.Off ?? []).Concat(card.Context).Concat(card.ContextTall ?? []).Concat(card.Line ?? []).Concat(card.Tile ?? []).Concat(card.Stack ?? []))
        {
            foreach (var wide in words.Held.Where(h => h.Ways.Count > 0))
            {
                for (var i = 0; i < words.Ways.Count; i++)
                {
                    if (!held.TryGetValue(words.Ways[i], out var texts))
                    {
                        held[words.Ways[i]] = texts = [];
                    }

                    texts.Add(wide.Ways[Math.Clamp(wide.Ways.Count - words.Ways.Count + i, 0, wide.Ways.Count - 1)]);
                }
            }
        }

        Names(card.Names, card.HeldNames);
        foreach (var line in card.Rows)
        {
            Names(line.Row.Names, line.HeldNames);
        }

        return held;

        static IEnumerable<FactWords?> Ends(FactPicture? picture) => picture switch
        {
            FactRail rail => [rail.Left, rail.Right],
            FactTicks ticks => [ticks.Left, ticks.Right, .. Ends(ticks.Longer)],
            _ => [],
        };

        void Names(IReadOnlyList<string> names, IReadOnlyList<string> widest)
        {
            foreach (var (name, wide) in names.Zip(widest))
            {
                held[name] = [.. held.GetValueOrDefault(name) ?? [], wide];
            }
        }
    }

    /// <summary>How a figure is written: its number's step, its unit's, and its line.</summary>
    private readonly record struct Written(TypeStep Number, TypeStep Unit)
    {
        public double Line => Math.Ceiling(Number.LineHeight);
    }

    private sealed class Layer(FactCard card, double w, double h, FactMeasure measure, bool bare, bool gauge, Func<double, double, IReadOnlySet<string>> larger, Dictionary<string, List<string>> held)
    {
        private readonly List<FactPart> _parts = [];
        private readonly HashSet<string> _said = new(StringComparer.CurrentCultureIgnoreCase);
        private readonly bool _quiet = card.Class == FactClass.Constant;
        private readonly bool _off = card.Off is not null;
        private readonly double _s = CardForms.Side(bare);

        private static readonly double Apart = FamilySpace.ColumnGap;

        /// <summary>[S-21974] Every wording of what this card says: what a smaller one may say.</summary>
        public HashSet<string> Told { get; } = new(StringComparer.CurrentCultureIgnoreCase);

        private List<IReadOnlySet<string>>? _larger;

        /// <summary>
        /// [S-21974] The least larger boxes at which the card turns into another form. A box that contains another never says less than it, so a
        /// form says nothing the next one does not: that is asked of the next one, never written down twice.
        /// </summary>
        private IEnumerable<(double Width, double Height)> Next()
        {
            if (gauge && !IsGauge)
            {
                yield return (Math.Max(w, G(100)), Math.Max(h, G(90)));
                yield break;
            }

            var form = Form(w, h);
            if (IsGauge || form is FactForm.Dot or FactForm.Tag)
            {
                yield break;
            }

            if (w < G(560))
            {
                yield return (w < G(100) ? G(100) : w < G(260) ? G(260) : G(560), h);
            }

            double[] turns =
            [
                w >= G(260) ? G(26) : 0,
                w >= G(100) ? G(50) : 0,
                w is var at && at >= G(100) && at < G(260) ? G(88) : 0,
                w >= G(100) && w < G(260) && card.ContextTall is not null ? G(160) : 0,
                w >= G(560) && card.Causes is { Rows.Count: var many } ? G(29) + (CardForms.Row * Math.Min(2, many)) + 6 : 0,
                w >= G(260) ? G(130) : 0,
                Picture is FactTicks { Longer: not null } ? G(200) : 0,
                w >= G(560) ? G(260) : 0,
            ];
            foreach (var turn in turns)
            {
                if (h < turn)
                {
                    yield return (w, turn);
                    yield break;
                }
            }
        }

        /// <summary>Whether the next larger cards say it too, in any of its wordings.</summary>
        private bool Kept(IEnumerable<string> ways)
        {
            _larger ??= [.. Next().Select(box => larger(box.Width, box.Height))];
            return _larger.TrueForAll(told => ways.Any(way => told.Contains(way) || told.Any(t => FactFigure.Says(t, way))));
        }

        private bool IsGauge => gauge && w >= G(100) && h >= G(90);

        // ---- the record, as its state has it --------------------------------------------------------------

        private FactPicture? Picture => _quiet || _off ? null : card.Picture;

        private FactPicture? Small => _quiet || _off ? null : card.SmallPicture;

        /// <summary>
        /// The height of the small picture on the narrow forms; 0 where the narrowest card of the form has no room for it: a picture that came
        /// with the width would take a line's place.
        /// </summary>
        private double SmallHigh => FactPictures.Small(Small, w < G(100) ? G(60) - (2 * FamilySpace.S1) : Small is FactProbes ? G(100) : G(100) - (2 * _s));

        private FactGraph? Graph => _quiet || _off ? null : card.Graph;

        private bool Own => Graph is { Other: false };

        private FactWords? Word => _off ? null : card.Level?.Said;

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

        /// <summary>The unit, where the number stands without it ("GHz"); never what a time has after it.</summary>
        private IEnumerable<FactWords> Unit(FactFigure? figure)
            => !_off && figure is not null && figure == card.Figures[^1].Bare && !figure.Text.Contains(':', StringComparison.Ordinal)
                ? [new FactWords(card.Figures[^1].Parts[0].Unit.Trim()) { AsIs = true }]
                : [];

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

                if (Word is { } word && (Note is null || !Note.Ways.Intersect(word.Ways, StringComparer.CurrentCultureIgnoreCase).Any()))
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

        /// <summary>The room a figure is given: its widest value's.</summary>
        private double Wide(FactFigure figure, Written step) => figure.Held.Select(h => Wide(Runs(h, step))).Append(Wide(Runs(figure, step))).Max();

        /// <summary>The room a wording is given: its widest value's.</summary>
        private double Room(string way) => Wide(WidestOf(way));

        /// <summary>The widest a wording can be, written as it is: with a capital where it opens a line.</summary>
        private string WidestOf(string way)
            => held.TryGetValue(way, out var wider) ? wider.Select(t => way.Length > 0 && char.IsUpper(way[0]) ? FactCard.Capital(t) : t).Append(way).MaxBy(Wide)! : way;

        private double Wide(IReadOnlyList<FactRun> runs) => runs.Sum(r => measure(r.Text, r.Step));

        private double Wide(string text) => measure(text, FamilyType.Caption);

        private double WideBody(string text) => measure(text, FamilyType.Body);

        /// <summary>The room a name is given: its widest day's.</summary>
        private double NameWide(string name, TypeStep step) => held.TryGetValue(name, out var wider) ? wider.Append(name).Max(n => measure(n, step)) : measure(name, step);

        private double NameBody(string name) => NameWide(name, FamilyType.Body);

        private FactFigure? Fit(IEnumerable<FactFigure> figures, Written step, double room) => figures.FirstOrDefault(f => Wide(f, step) <= room);

        private static string? Fit(IEnumerable<string> texts, double room, Func<string, double> wide) => texts.FirstOrDefault(t => wide(t) <= room);

        /// <summary>The first of <paramref name="names"/> that stands whole; where none does, the shortest, cut with an ellipsis: only a name ever is.</summary>
        private string Named(IReadOnlyList<string> names, double room, TypeStep step)
            => Fit(names, room, n => NameWide(n, step)) ?? Cut(names.MinBy(n => NameWide(n, step))!, room, t => measure(t, step));

        private static string Cut(string text, double room, Func<string, double> wide)
        {
            if (wide(text) <= room)
            {
                return text;
            }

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
            Shown(figure);
            var runs = Runs(figure, step);
            Write(FactSpot.Figure, end ? x - Wide(runs) : x, y, runs);
        }

        /// <summary>The figure is on the card: what it holds (the level's word, its unit) is said with it.</summary>
        private void Shown(FactFigure figure)
        {
            List<string> said = [figure.Text];
            if (Word is { } word && word.Ways.Any(figure.Says))
            {
                said.AddRange(word.Ways);
            }

            _said.UnionWith(said);
            Told.UnionWith(said);
            Told.UnionWith(figure.Parts.Select(p => p.Unit.Trim()).Where(u => u.Length > 0));
        }

        private void Glyph(FactSpot spot, double x, double y, string glyph, ColourRole role)
            => _parts.Add(new FactGlyph(spot, new GraphBox(Math.Round(x), Math.Round(y), FamilyShape.Icon, FamilyShape.Icon), glyph, role));

        /// <summary>
        /// [S-21964] The pieces, in their order, as many as stand whole on at most <paramref name="lines"/> lines, each in its longest wording that
        /// lets the others stand. The first that has no room ends them, so more room only ever adds one. <paramref name="first"/> is the first
        /// line's room where a figure stands beside it.
        /// </summary>
        private List<List<string>> Pack(IEnumerable<FactWords> pieces, double room, int lines = 1, double? first = null)
        {
            var all = new List<FactWords>();
            foreach (var piece in pieces)
            {
                if (!piece.Ways.Any(_said.Contains) && !all.Exists(p => p.Ways.Intersect(piece.Ways, StringComparer.CurrentCultureIgnoreCase).Any()) && Kept(piece.Ways))
                {
                    all.Add(piece);
                }
            }

            var ways = new List<string>();
            var packed = new List<List<string>>();
            foreach (var piece in all)
            {
                var least = piece.Ways.MinBy(Room)!;
                if (Laid([.. ways, least]) is not { } more)
                {
                    break;
                }

                ways.Add(least);
                packed = more;
            }

            for (var i = 0; i < ways.Count; i++)
            {
                foreach (var way in all[i].Ways)
                {
                    List<string> longer = [.. ways];
                    longer[i] = way;
                    if (Laid(longer) is { } more && more.Count(l => l.Count == 0) <= packed.Count(l => l.Count == 0))
                    {
                        (ways, packed) = (longer, more);
                        break;
                    }
                }
            }

            for (var i = 0; i < ways.Count; i++)
            {
                _said.Add(ways[i]);
                Told.UnionWith(all[i].Ways);
            }

            return packed;

            // The lines as pieces, in the order of the texts; a line's room is its widest values', measured as one text.
            List<List<string>>? Laid(List<string> texts)
            {
                var laid = new List<List<int>>();
                for (var i = 0; i < texts.Count; i++)
                {
                    if (laid is [.., { Count: > 0 } line] && Stands([.. line, i], laid.Count - 1))
                    {
                        line.Add(i);
                        continue;
                    }

                    if (laid.Count == 0 && first is not null && lines > 1 && !Stands([i], 0))
                    {
                        laid.Add([]);
                    }

                    if (laid.Count >= lines || !Stands([i], laid.Count))
                    {
                        return null;
                    }

                    laid.Add([i]);
                }

                return [.. laid.Select(line => line.Select((piece, at) => at == 0 && !all[piece].AsIs ? FactCard.Capital(texts[piece]) : texts[piece]).ToList())];

                bool Stands(List<int> line, int at)
                {
                    return Wide(string.Join(", ", line.Select((piece, i) => WidestOf(i == 0 && !all[piece].AsIs ? FactCard.Capital(texts[piece]) : texts[piece])))) <= Free(at);
                }
            }

            double Free(int line) => line == 0 && first is { } beside ? beside : room;
        }

        /// <summary>The lines, 16 apart; the level's word in its colour. How many there are.</summary>
        private int Lines(List<List<string>> lines, double x, double y)
        {
            for (var i = 0; i < lines.Count; i++)
            {
                if (lines[i].Count == 0)
                {
                    continue;
                }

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
            => new(piece, FamilyType.Caption, Word is { } word && word.Ways.Contains(piece, StringComparer.CurrentCultureIgnoreCase) && card.Level?.Colour is { } role ? role : ColourRole.TextSecondary);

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

        public FactPlan Lay()
        {
            if (IsGauge)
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
            Middle(FactSpot.Figure, y, Wide(figure, Cap) > w - 1 ? [.. runs.Select(r => r with { Step = Regular(r.Step) })] : runs);
        }

        private void Tag()
        {
            if (Fit(Tags, w - 2, t => NameWide(t, FamilyType.Caption)) is not { } tag)
            {
                Alone(h / 2 - (Line / 2), least: false);
                return;
            }

            Middle(FactSpot.Name, h / 2 - Line, [new FactRun(tag, FamilyType.Caption, ColourRole.TextSecondary)]);
            Alone(h / 2, least: false);
        }

        private void OneLine()
        {
            // Under 100 wide 4 beside the text; from there the inset grows to the card's while the room stays, so a wider line never has less.
            var least = G(100) - (2 * FamilySpace.S1);
            var side = bare ? 0 : w < G(100) ? FamilySpace.S1 : Math.Floor((w - Math.Max(w - (2 * _s), least)) / 2);
            var (found, nameStep, step, gap) = Paired();
            var line = Math.Ceiling(nameStep.LineHeight);
            var y = (h / 2) - (line / 2);
            double WideName(string name) => NameWide(name, nameStep);

            // The longest figure that leaves a name its room: in Body, then in Caption, then close beside its tag; only then a shorter one.
            ((string Name, FactFigure Figure)? Pair, TypeStep Name, Written Figure, double Gap) Paired()
            {
                List<(IReadOnlyList<string> Names, TypeStep Name, Written Figure, double Gap)> sets = [(Tags, FamilyType.Caption, Cap, 3)];
                if (w >= G(100))
                {
                    IReadOnlyList<string> names = [.. card.Names, .. card.Tags];
                    sets.Insert(0, (names, FamilyType.Caption, Cap, Apart));
                    if (h >= G(26))
                    {
                        sets.Insert(0, (names, FamilyType.Body, Strong, Apart));
                    }
                }

                foreach (var figure in card.Figures.Concat(Shorts))
                {
                    foreach (var set in sets)
                    {
                        // The large type is the whole figure's: a shorter one in it would turn smaller where the whole one fits.
                        if (set.Figure == Strong && figure != card.Figures[0])
                        {
                            continue;
                        }

                        if (Fit(set.Names, w - (2 * side) - set.Gap - Wide(figure, set.Figure), t => NameWide(t, set.Name)) is { } name)
                        {
                            return ((name, figure), set.Name, set.Figure, set.Gap);
                        }
                    }
                }

                return (null, sets[0].Name, sets[0].Figure, sets[0].Gap);
            }

            var cutAddress = card.Address && !_off && found is { } pair && pair.Figure != card.Figures[0] && Wide(card.Figures[0], Cap) <= w - 6;
            if (found is not { } said || cutAddress)
            {
                if (cutAddress)
                {
                    Middle(FactSpot.Figure, h / 2 - (Line / 2), Runs(card.Figures[0], Cap));
                }
                else if (h >= 2 * Line)
                {
                    Tag();
                }
                else
                {
                    Alone(h / 2 - (Line / 2), least: false);
                }

                return;
            }

            Name(side, y, said.Name, nameStep, gap < Apart);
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
            // 4 beside the text at 60 wide, 8 from 68: the room stays while the inset grows, so a wider card never has less.
            var room = bare ? w : Math.Max(w - (2 * FamilySpace.S2), G(60) - (2 * FamilySpace.S1));
            var side = Math.Floor((w - room) / 2);
            var y = h < G(60) ? Math.Round((h - G(40)) / 2) : G(6);
            Name(side, y, Named(Tags, room, FamilyType.Caption), FamilyType.Caption, quiet: true);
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

                more.AddRange(Unit(figure));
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

            var high = SmallHigh;
            var low = h < G(90);
            var free = high > 0 && low ? 0 : h - 2 - under - (high > 0 ? high + FamilySpace.S1 : 0);
            var lines = Lines(Pack(more, room, (int)Math.Clamp(Math.Floor(free / G(16)), 0, 5)), side, under);
            if (high > 0)
            {
                var top = low ? under + (under - y > G(40) ? -1 : 2) : under + G(16 * lines) + FamilySpace.S1;
                if (top + high <= h - 2 && top >= under - 1 + (lines * G(16)))
                {
                    _parts.AddRange(FactPictures.LaySmall(Small!, side, top, room, high, Role));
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
            var y = Math.Min(G(10), Math.Round((h / 2) - G(20)));
            Name(_s, y, Named([.. card.Names, .. card.Tags], room, FamilyType.Body), FamilyType.Body, quiet: false);
            var whole = card.Figures.Where(f => Wide(f, Strong) <= room).ToList();
            List<FactFigure> figures = whole.Count > 0 ? whole : [Fit(card.ShortFigures, Strong, room) ?? Fit(Shorts, Strong, room) ?? Shortest(room, Strong)];
            var held = new HashSet<string>(_said, _said.Comparer);
            (FactFigure Figure, bool Under, List<List<string>> Lines)? best = null;
            foreach (var figure in figures)
            {
                foreach (var under in h >= y + G(60) ? new[] { false, true } : [false])
                {
                    _said.Clear();
                    _said.UnionWith(held);
                    Shown(figure);
                    var laid = Pack(card.Off ?? [.. Unit(figure), .. Limit(figure), .. card.Tile?.Take(2) ?? [.. Lead, .. card.Context]], under ? room : room - Wide(figure, Strong) - Apart);
                    if (best is null || laid.Sum(l => l.Count) > best.Value.Lines.Sum(l => l.Count))
                    {
                        best = (figure, under, laid);
                    }
                }
            }

            var (shown, below, lines) = best!.Value;
            Figure(_s, y + G(20), shown, Strong);
            Lines(lines, below ? _s : _s + Wide(shown, Strong) + Apart, y + G(below ? 41 : 23));
        }

        private void Stack()
        {
            var room = w - (2 * _s);
            var tall = h >= G(160);
            Name(_s, G(10), Named([.. card.Names, .. card.Tags], room, FamilyType.Body), FamilyType.Body, quiet: false);
            var y = G(32);

            // What a wider card may need above its rows: the rows leave it free, so a larger figure or one more line takes none away.
            var spare = 0.0;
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
                    var most = y + Under(figure, y, room, tall, out var stood);
                    y += G(16 * stood);
                    spare = most - y;
                }

                spare += tall ? Big.Line - step.Line : 0;
                if (Stale)
                {
                    spare += G(16) - (y - G(32) - step.Line);
                }
            }

            if (_off)
            {
                return;
            }

            if (tall)
            {
                Ladder(_s, y + FamilySpace.S1, room, wide: false, spare);
                return;
            }

            var high = SmallHigh;
            if (high > 0)
            {
                var probes = Small is FactProbes;
                var top = Math.Min(y + FamilySpace.S2, h - high - (probes ? 2 : FamilySpace.Inset));
                if (top >= y)
                {
                    _parts.AddRange(FactPictures.LaySmall(Small!, probes ? 0 : _s, top, probes ? w : room, high, Role));
                }
            }
            else if (Own && h - y >= 22)
            {
                Draw(Graph!, 0, y + 2, w, h - y - 2);
            }
        }

        /// <summary>The lines under the figure, how many stand, and the height of as many as there are pieces for.</summary>
        private double Under(FactFigure figure, double y, double room, bool tall, out int lines)
        {
            var small = SmallHigh;
            var foot = tall ? 0 : small > 0 ? Small is FactProbes ? small + FamilySpace.S1 : small + FamilySpace.Inset : Own ? 24 : 6;

            // Counted from under a Title, so a figure that turns larger with the width takes no line away.
            var most = (int)Math.Clamp(Math.Floor((h - G(tall ? 70 : 60) - foot) / G(16)), 1, 3);
            IReadOnlyList<FactWords> said = card.Off ?? [.. Unit(figure), .. Limit(figure), .. card.Tile ?? [.. Lead, .. Context(tall && Picture is not null)]];
            lines = Lines(Pack(said, room, most), _s, y);
            return G(16 * Math.Min(most, said.Count));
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

            // A number with its unit small before one without it.
            return Fit(card.ShortFigures, Strong, room) is { } shorter ? (shorter, Strong)
                : Fit(figures.Concat(card.ShortFigures), Cap, room) is { } small ? (small, Cap)
                : Fit(Shorts, Strong, room) is { } bare ? (bare, Strong)
                : (Shortest(room, Cap), Cap);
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
                        if (Fit(names, room - Wide(figure, step) - Apart, NameBody) is { } name)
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
            return (!card.Address && rest >= G(40) ? Named([.. card.Names, .. card.Tags], rest, FamilyType.Body) : null, alone, Strong);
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

            Name(_s, top + G(10), Named([.. card.Names, .. card.Tags], room, FamilyType.Body), FamilyType.Body, quiet: false);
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
                    _parts.AddRange(FactPictures.LaySmall(Small!, right - end, top + G(high > Line - 4 ? 32 : high > 4 ? 34 : 38), end, high, Role));
                    lead.AddRange(Lead);
                }
                else if (Note is { } note)
                {
                    var words = FactCard.Capital(note.Ways[^1]);
                    end = Room(words);
                    Write(FactSpot.Note, right - Wide(words), line, [Said(words)]);
                    foreach (var way in note.Ways)
                    {
                        _said.Add(way);
                        Told.Add(way);
                    }

                    lead.AddRange(Lead);
                }
                else if (Word is { } word && Small is null && !word.Ways.Any(_said.Contains))
                {
                    var brief = word.Ways.FirstOrDefault(v => Room(v) <= room / 2) ?? word.Ways[^1];
                    end = Room(brief);
                    Write(FactSpot.Note, right - Wide(brief), line, [Said(brief)]);
                    _said.UnionWith(word.Ways);
                    Told.UnionWith(word.Ways);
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
            var (lines, pieces) = (0, 1);
            var free = room - Wide(figure, step) - Apart;
            if (Stale)
            {
                Old(_s, G(32), free);
            }
            else
            {
                IReadOnlyList<FactWords> said = card.Off ?? [.. Limit(figure), .. Lead, .. Context(Picture is not null || !card.NoteInContext)];
                lines = Lines(Pack(said, room, 2, free), _s, G(32));
                pieces = said.Count;
            }

            if (!_off)
            {
                Ladder(_s, G(36 + (16 * Math.Max(1, lines))), room, wide, G(16 * Math.Max(0, Math.Clamp(pieces, 1, 2) - Math.Max(1, lines))));
            }
        }

        // ---- the ladder -----------------------------------------------------------------------------------

        private ColourRole Role => card.Level?.Colour ?? ColourRole.Accent;

        private void Ladder(double x, double y, double room, bool wide, double spare = 0)
        {
            if (Picture is { } picture && h - y >= FactPictures.Slot)
            {
                Slot(picture);
                if (picture is FactTicks { Longer: { } longer } && h >= G(200) && h - y >= FactPictures.Slot)
                {
                    Slot(longer);
                }
            }

            var rows = card.Rows.Where(Holds).ToList();
            var causes = card.Causes is { Rows.Count: > 0 } held && Kept([held.Title]) ? held : null;
            if (wide)
            {
                Halves(x, y, room, rows, causes, spare);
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

            var foot = h - 6 - spare;
            var need = Own ? Reserved : 0;

            // Over a graph three rows, five from 300 high where the causes have their place too.
            var most = Graph is null ? int.MaxValue : 3;
            if (most == 3 && h >= G(300) && foot - need - y - (causes is null ? 0 : G(24) + (CardForms.Row * causes.Rows.Count) + FamilySpace.S1) >= 5 * CardForms.Row)
            {
                most = 5;
            }

            if (causes is { First: true })
            {
                // Drawn first, placed after: the rows' room is theirs, so one more cause takes none away.
                var places = CardForms.Row * Math.Max(0, FactRows.Count(Math.Min(most, rows.Count), foot - need - y)) + FamilySpace.S1;
                foot -= places;
                Causes();
                foot += places;
                Rows();
            }
            else
            {
                Rows();
                Causes();
            }

            if (Graph is { } graph)
            {
                var high = h - y - FamilySpace.S1;
                if (high >= G(Own ? 60 : 80) && (Own || h >= G(200)))
                {
                    Draw(graph, 0, h - high, w, high);
                }
            }

            void Slot(FactPicture drawn)
            {
                var laid = FactPictures.Lay(drawn, x, y, room, Role, measure, Room);
                _parts.AddRange(laid);
                foreach (var label in laid.OfType<FactText>())
                {
                    _said.Add(label.Text);
                    Told.Add(label.Text);
                }

                y += FactPictures.Slot + FamilySpace.S1;
            }

            void Rows()
            {
                y += CardForms.Row * Put(FactSpot.Rows, [.. rows.Take(most)], x, y, room, foot - need - y);
                foot -= _missed;
            }

            void Causes()
            {
                if (causes is not null)
                {
                    y += Caused(causes, x, y, room, foot - need - y, h >= G(300) ? 5 : 3);
                    foot -= _missed;
                }
            }
        }

        /// <summary>The least height kept for a graph.</summary>
        private double Reserved => Math.Min(G(150), G(80) + Math.Max(0, Math.Floor((h - G(260)) / 2)));

        private void Halves(double x, double y, double room, List<FactLine> rows, FactCauses? causes, double spare)
        {
            var edge = Left;
            var second = edge + (bare ? FamilySpace.S6 : FamilySpace.Inset);
            var beside = Math.Min(w - second - _s, G(Widest));
            var foot = h - 6;
            var top = G(5);
            if (h < G(260))
            {
                Put(FactSpot.Rows, rows, x, y, room, foot - spare - y);
                rows.RemoveRange(0, Math.Max(0, FactRows.Count(rows.Count, foot - spare - y)));
                if (Own)
                {
                    Draw(Graph!, bare ? second : edge, FamilySpace.S2, w - (bare ? second : edge), h - FamilySpace.S2);
                }
                else if (causes is not null && Caused(causes, second, top, beside, foot - top, 5) > 0)
                {
                    return;
                }
                else if (rows.Count > 0 && foot - top >= CardForms.Row)
                {
                    Put(FactSpot.Rows, rows, second, top, beside, foot - top);
                }
                else if (Graph is { } other && h >= G(200))
                {
                    Draw(other, bare ? second : edge, FamilySpace.S2, w - (bare ? second : edge), h - FamilySpace.S2);
                }

                return;
            }

            var high = Graph is null ? 0 : Math.Max(Reserved, Math.Min(G(170), h - spare - y - G(98)));
            var bottom = Graph is null ? foot : h - high - FamilySpace.S1;
            if (causes is not null)
            {
                y += CardForms.Row * Put(FactSpot.Rows, rows, x, y, room, bottom - spare - y);
                top += Caused(causes, second, top, beside, bottom - top, 5);
            }
            else
            {
                var first = rows.Count < 3 ? rows.Count : Math.Min((rows.Count + 1) / 2, Math.Max(0, FactRows.Count(rows.Count, bottom - spare - y)));
                y += CardForms.Row * Put(FactSpot.Rows, rows[..first], x, y, room, bottom - spare - y);
                top += CardForms.Row * Put(FactSpot.Rows, [.. rows[first..].Take(5)], second, top, beside, bottom - top);
            }

            if (Graph is { } graph)
            {
                // It follows the taller column and takes the rest.
                var from = Math.Min(h - high, Math.Max(y, top) + FamilySpace.S1);
                Draw(graph, 0, from, w, h - from);
            }
        }

        // ---- rows -----------------------------------------------------------------------------------------

        /// <summary>Whether a row says what the card does not say yet.</summary>
        private bool Holds(FactLine line) => line.Range is not null || ((line.Keeps || !line.Row.Values.Any(v => Repeats(v.Text))) && Kept(Ways(line)));

        /// <summary>Whether a row stands whole in its shortest form.</summary>
        private bool Stands(FactLine line, double room) => line.Range is not null ? room >= G(100) : Needs(line, line.Row.Names[^1], room) <= room;

        /// <summary>What a row says: its names, and its values, which a larger card may say in a line.</summary>
        private static IEnumerable<string> Ways(FactLine line) => [.. line.Row.Names, .. line.Row.Values.Select(v => v.Text)];

        private double Needs(FactLine line, string name, double room)
        {
            var values = line.Row.Values;
            var before = (line.Lead is not null ? FamilyShape.Icon + FamilySpace.GlyphGap : 0)
                + (line.Row.Share is not null && room + (2 * _s) >= FactRows.Room ? FactRows.Bar + Apart : 0);
            return NameBody(name) + before + (values.Count > 0 ? Apart + Math.Max(values.Min(v => WideBody(v.Text)), line.Held is { } widest ? WideBody(widest) : 0) : 0);
        }

        private static string Named(FactLine line, int way) => line.Row.Names[Math.Min(way, line.Row.Names.Count - 1)];

        private bool Repeats(string value)
            => value.Length > 0 && _said.Any(s => (' ' + s + ' ').Contains(' ' + value + ' ', StringComparison.CurrentCultureIgnoreCase));

        /// <summary>[S-21974] The places the last rows left free for the ones too wide for this card: in a wider one they stand there and push nothing out.</summary>
        private double _missed;

        /// <summary>The rows there is height for, without those too wide; how many stand.</summary>
        private int Put(FactSpot spot, IReadOnlyList<FactLine> rows, double x, double y, double room, double height)
        {
            var places = Math.Max(0, FactRows.Count(rows.Count, height));
            var shown = rows.Take(places).Where(r => Stands(r, room)).ToList();
            var count = shown.Count;
            _missed = CardForms.Row * (places - count);
            if (count == 0)
            {
                return 0;
            }

            // Rows of one list are named alike: where one needs a shorter name, all that have one take it.
            Told.UnionWith(shown.SelectMany(Ways));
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
            var name = NameBody(line.Row.Name);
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
            var rows = causes.Rows.Take(most).ToList();
            var count = rows.Take(Math.Max(0, FactRows.Count(rows.Count, height - title))).Count(r => Stands(r, room));
            _missed = 0;
            if (count < Math.Min(2, causes.Rows.Count) || Wide(causes.Title) > room)
            {
                return 0;
            }

            Told.Add(causes.Title);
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

                if (history.Peak?.Ways.FirstOrDefault(p => label + (2 * side) + Apart + Room(p) <= width) is { } peak)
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
            Shown(figure);
            Write(FactSpot.Figure, left + Math.Round((size - Wide(runs)) / 2), top + radius - (big ? line : Math.Round(line * 0.65)), runs);
            if (big)
            {
                IEnumerable<FactWords> said = card.Off ?? [.. Limit(figure), .. Word is { } word ? [word] : Array.Empty<FactWords>()];
                if (Pack(said.Take(1), inside) is [[var under]])
                {
                    Write(FactSpot.Context, left + Math.Round((size - Wide(under)) / 2), top + radius, [Said(under)]);
                }
            }

            IReadOnlyList<string> names = card.GaugeNames.Count > 0 ? [.. card.GaugeNames, .. card.Tags] : [.. card.Names, .. card.Tags];
            if (!side)
            {
                var room = big ? size - G(24) : w - (2 * FamilySpace.S1);
                if (Fit(names, room, n => NameWide(n, FamilyType.Caption)) is { } name)
                {
                    Write(FactSpot.Name, Math.Round((w - Wide(name)) / 2), top + (big ? radius + G(20) : G(66)), [new FactRun(name, FamilyType.Caption, ColourRole.TextPrimary)]);
                }

                return;
            }

            var x = left + size + FamilySpace.S6;
            var beside = w - _s - x;
            if (Fit([.. card.Names, .. card.Tags], beside, NameBody) is { } whole)
            {
                Name(x, G(10), whole, FamilyType.Body, quiet: false);
            }

            if (_off)
            {
                return;
            }

            var rows = Put(FactSpot.Rows, [.. card.Rows.Where(Holds)], x, G(34), beside, Math.Min(h, G(200)) - G(38));
            if (card.Causes is { Rows.Count: > 0 } causes && h >= G(200))
            {
                var under = Math.Max(top + arc, G(34) + (rows * CardForms.Row)) + FamilySpace.S1;
                Caused(causes, _s, under, Math.Min(w - (2 * _s), G(Widest)), h - 6 - _missed - under, 5);
            }
        }
    }
}
