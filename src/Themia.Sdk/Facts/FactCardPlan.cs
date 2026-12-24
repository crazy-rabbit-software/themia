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
        return For(card, measure, bare, gauge)(width, height);
    }

    /// <summary><paramref name="card"/> laid in any box: what one box asks of a larger one is asked once for all of them.</summary>
    internal static Func<double, double, FactPlan> For(FactCard card, FactMeasure measure, bool bare, bool gauge)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(measure);
        var layers = Layers(card is { Held: { } fullest, Off: null } ? FactHolds.With(card, fullest) : card, measure, bare, gauge);
        return (width, height) => width >= 1 && height >= 1 ? layers.At(Math.Floor(width), Math.Floor(height)).Lay() : new FactPlan([]);
    }

    /// <summary>A card's layers by box, and whether the large type stands there.</summary>
    private sealed record Boxes(Func<double, double, Layer> At, Func<double, double, bool> Large);

    private static Boxes Layers(FactCard card, FactMeasure measure, bool bare, bool gauge)
    {
        var told = new Dictionary<(double, double), IReadOnlySet<string>>();
        var turned = new Dictionary<double, (double At, bool Found)>();
        var typed = new Dictionary<(double, double), Typed>();
        var held = Held(card);

        // [S-21976] The kind's fullest card decides the form and the type of all its cards.
        var kin = card.Held is { } fullest ? Layers(fullest, measure, bare, gauge) : null;
        Func<double, double, bool> large = kin is not null ? kin.Large : Large;
        return new Boxes(At, large);

        Layer At(double w, double h) => new(card, w, h, measure, bare, gauge, Told, large, held, Type(w, h));

        Typed? Type(double w, double h)
        {
            if (kin is null)
            {
                return null;
            }

            if (!typed.TryGetValue((w, h), out var type))
            {
                var fullest = kin.At(w, h);
                fullest.Lay();
                typed[(w, h)] = type = fullest.Type;
            }

            return type;
        }

        // The large type never grows at the cost of anything said: the head stays until the tall card says all it says. Asked once a width, of
        // the two as they are drawn without a look at larger cards, and from there up it stays.
        bool Large(double w, double h)
        {
            var (at, found) = turned.GetValueOrDefault(w, (CardForms.Of(130), false));
            while (!found && at <= Math.Min(h, CardForms.Of(300)))
            {
                found = Says(at, FactForm.Tall).Has(Says(at, FactForm.Head));
                at += found ? 0 : 10;
            }

            turned[w] = (at, found);
            return found && h >= at && (w >= CardForms.Of(560) || Large(CardForms.Of(560), h));

            Layer Says(double at, FactForm form) => new Layer(card, w, at, measure, bare, gauge, null, (_, _) => true, held, null).Laid(form);
        }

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

    /// <summary>[S-21976] What the kind's fullest card takes in a box: its figure's size, and whether it stands there as the whole card, its rows beside it.</summary>
    private readonly record struct Typed(double Size, bool Whole, bool Beside);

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

    /// <summary>[S-21977] The steps a figure takes the spare room by on a card without a graph, the largest first; its unit two steps under it.</summary>
    private static readonly (TypeStep Number, TypeStep Unit)[] Large =
    [
        (FamilyType.Hero96, FamilyType.Big40), (FamilyType.Hero68, FamilyType.Big28), (FamilyType.Big40, FamilyType.Title), (FamilyType.Big28, FamilyType.Body),
    ];

    /// <summary>How a figure is written: its number's step, its unit's, and its line.</summary>
    private readonly record struct Written(TypeStep Number, TypeStep Unit)
    {
        public double Line => Math.Ceiling(Number.LineHeight);
    }

    private sealed class Layer(FactCard card, double w, double h, FactMeasure measure, bool bare, bool gauge, Func<double, double, IReadOnlySet<string>>? larger, Func<double, double, bool> large, Dictionary<string, List<string>> held, Typed? typed)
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

        /// <summary>The figure on the card.</summary>
        private FactFigure? _shown;

        /// <summary>What this card took: the measure for its kind's others.</summary>
        public Typed Type { get; private set; }

        /// <summary>No card of the kind has its figure larger than the fullest one.</summary>
        private double Most => typed?.Size ?? double.MaxValue;

        /// <summary>The card stands whole here, so it asks no larger one what it may say.</summary>
        private bool _whole;

        /// <summary>A longer wording may take a line of its own.</summary>
        private bool _free;

        /// <summary>The phrases of the context, each with its wordings.</summary>
        private readonly List<IReadOnlyList<string>> _phrases = [];

        /// <summary>How many pieces of the last context had no room.</summary>
        private int _left;

        /// <summary>
        /// [S-21974] The least larger boxes at which the card turns into another form. A box that contains another never says less than it, so a
        /// form says nothing the next one does not: that is asked of the next one, never written down twice.
        /// </summary>
        private IEnumerable<(double Width, double Height)> Next()
        {
            if (gauge && !IsGauge)
            {
                if (ArcFrom is { } from)
                {
                    yield return (Math.Max(w, from.Width), Math.Max(h, from.Height));
                }
            }

            var form = FactCardPlan.Form(w, h);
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
                w >= G(60) ? G(50) : 0,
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
            if (larger is null || _whole)
            {
                return true;
            }

            _larger ??= [.. Next().Select(box => larger(box.Width, box.Height))];
            return _larger.TrueForAll(told => ways.Any(way => told.Contains(way) || told.Any(t => FactFigure.Says(t, way))));
        }

        private bool IsGauge => gauge && ArcFrom is { } from && w >= from.Width && h >= from.Height;

        /// <summary>
        /// Where the arc begins: with a limit only where that stands under its figure, and only where a figure stands whole in it, with its unit,
        /// as the lines before it have it. A figure too wide for the large arc has none at any size.
        /// </summary>
        private (double Width, double Height)? ArcFrom
        {
            get
            {
                bool Holds(bool big) => Fit(card.Figures, ArcStep(big), ArcRoom(big)) is not null;
                return (card.Limit is null || _off) && Holds(false) ? (G(100), G(90)) : Holds(true) ? (G(150), G(126)) : null;
            }
        }

        private Written ArcStep(bool big) => big ? Title : Of(FamilyType.BodyStrong, FamilyType.Caption);

        private double ArcRoom(bool big) => big ? G(LargeArc - 28) : G(SmallArc - 20);

        // ---- the record, as its state has it --------------------------------------------------------------

        private FactPicture? Picture => _quiet || _off ? null
            : gauge && !IsGauge && card.Picture is FactRail rail ? rail with { Left = null, Right = null } // an arc has no room for the ends' words, so the lines before it have none
            : card.Picture;

        private FactPicture? Small => _quiet || _off ? null : card.SmallPicture;

        /// <summary>
        /// The height of the small picture on the narrow forms; 0 where the narrowest card of the form has no room for it: a picture that came
        /// with the width would take a line's place.
        /// </summary>
        private double SmallHigh => FactPictures.Small(Small, w < G(100) ? G(60) - (2 * FamilySpace.S1) : Small is FactProbes ? G(100) : G(100) - (2 * _s));

        private FactGraph? Graph => HasGraph ? card.Graph : null;

        /// <summary>Whether a card large enough has a graph; the lines under an arc never do, as the arc has none.</summary>
        private bool HasGraph => !_quiet && !_off && !gauge && (card.HasGraph || card.Held is { HasGraph: true });

        private bool HasCauses => !_off && (card.HasCauses || card.Held is { HasCauses: true });

        /// <summary>Whether its graph, read or awaited, is the fact's own.</summary>
        private bool Own => HasGraph && ((card.Graph ?? card.Held?.Graph) is { } graph ? !graph.Other : (card.Awaits | (card.Held?.Awaits ?? FactAwaits.None)).HasFlag(FactAwaits.Graph));

        private FactWords? Word => _off ? null : card.Level?.Said;

        private FactWords? Note => _off ? null : card.Note;

        private bool Stale => !_off && card.Stale is not null;

        /// <summary>The figures for a small card, the longest first, one with fewer digits after all that have them.</summary>
        private List<FactFigure> Shorts
        {
            get
            {
                var last = card.Figures[^1];
                List<FactFigure> all = [last, .. card.ShortFigures];
                // A number without its unit only where the kind gives no least figure: it never follows one that has more.
                if (card.Dot is null && last.Bare is { } number)
                {
                    all.Add(number);
                }

                if (card.Dot is { } dot)
                {
                    all.Add(dot);
                }

                // Every digit before a word without them: "1" before "Low".
                return [.. all.OrderBy(f => Digits(f) < Digits(last))];
            }
        }

        /// <summary>The figures; one that says its limit or the level's word only where the next larger card says that too.</summary>
        private IReadOnlyList<FactFigure> Figures
        {
            get
            {
                if (InWords && Fit(card.Figures, Strong, w - (2 * _s)) is { } longest)
                {
                    return [longest];
                }

                var last = card.Figures[^1];
                var limited = card.Limit is not { } limit || last.Limited || Kept(limit.Ways);
                var worded = Word is not { } word || word.Ways.Any(last.Says) || Kept(word.Ways);
                return limited && worded ? card.Figures
                    : [.. card.Figures.Where(f => f == last || ((limited || !f.Limited) && (worded || !Word!.Ways.Any(f.Says))))];
            }
        }

        private static int Digits(FactFigure? figure) => figure?.Text.Count(char.IsDigit) ?? 0;

        private FactFigure Least => card.Dot ?? Shorts.MinBy(f => Wide(f, Cap))!;

        private IReadOnlyList<string> Tags => card.Tags.Count > 0 ? card.Tags : card.Names;

        /// <summary>"of 931 GB", where <paramref name="figure"/> does not say it itself; past a level its word before it, or the colour would stand alone.</summary>
        private IEnumerable<FactWords> Limit(FactFigure? figure)
            => _off || card.Limit is not { } limit || figure is { Limited: true } ? [] : Warning is { } word && !_said.Overlaps(word.Ways) ? [word, limit] : [limit];

        /// <summary>The word of a level that has a colour.</summary>
        private FactWords? Warning => card.Level?.Colour is null ? null : Word;

        /// <summary>The unit, where the number stands without it ("GHz"); never what a time has after it.</summary>
        private IEnumerable<FactWords> Unit(FactFigure? figure)
            => !_off && figure is not null && figure == card.Figures[^1].Bare && figure.Text != card.Dot?.Text && !figure.Text.Contains(':', StringComparison.Ordinal)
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

        private Written Of(TypeStep number, TypeStep unit) => new(_quiet ? Regular(number) : number, Regular(card.Kind == FigureKind.Pair ? number : unit));

        private List<FactRun> Runs(FactFigure figure, Written step)
        {
            // An old reading is one text level quieter, its unit too; past a level its word keeps the colour.
            var role = _off || Stale ? ColourRole.TextSecondary : card.Level?.Colour ?? ColourRole.TextPrimary;
            var runs = new List<FactRun>();
            foreach (var part in figure.Parts)
            {
                if (part.Number.Length > 0)
                {
                    runs.Add(new FactRun(part.Number, _off ? Regular(step.Number) : step.Number, role));
                }

                if (part.Unit.Length > 0)
                {
                    runs.Add(new FactRun(part.Unit, step.Unit, Stale ? ColourRole.TextTertiary : ColourRole.TextSecondary));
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

        /// <summary>
        /// A figure in words that has shorter wordings ("Disconnected network drive", "Network"). A shorter one says less, so the longest a line
        /// holds stands, and only the whole one in a larger type: as the card grows neither the words nor the type go back.
        /// </summary>
        private bool InWords => card.Kind == FigureKind.Text && !_off && card.Figures.Count > 1 && !card.Figures.Any(f => f.Text.Any(char.IsDigit));

        /// <summary>Of the figures that read as <paramref name="figure"/> does the one that keeps the least room for its other values: a wider card never turns to one that keeps more.</summary>
        private FactFigure Slimmest(FactFigure figure, IEnumerable<FactFigure> figures, Written step) => figures.Where(f => f.Text == figure.Text).Append(figure).MinBy(f => Wide(f, step))!;

        private FactFigure? Fit(IEnumerable<FactFigure> figures, Written step, double room) => figures.FirstOrDefault(f => Wide(f, step) <= room);

        private static string? Fit(IEnumerable<string> texts, double room, Func<string, double> wide) => texts.FirstOrDefault(t => wide(t) <= room);

        /// <summary>
        /// The first of <paramref name="names"/> that stands whole, the mark of an old reading behind it where the kind can have one; null: none.
        /// </summary>
        private string? WholeName(IReadOnlyList<string> names, double room, TypeStep step)
            => (card.Ages ? Fit(names, room - FamilySpace.S1 - SmallGlyph, n => NameWide(n, step)) : null) ?? Fit(names, room, n => NameWide(n, step));

        /// <summary>The first name that stands whole; where none does, the shortest, cut with an ellipsis: only a name ever is.</summary>
        private string Named(IReadOnlyList<string> names, double room, TypeStep step)
            => WholeName(names, room, step) ?? Cut(names.MinBy(n => NameWide(n, step))!, room, t => measure(t, step));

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
            _shown = figure;
            List<string> said = [figure.Text, .. figure.Limited && card.Limit is { } limit ? limit.Ways : []];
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
            _left = 0;
            foreach (var piece in pieces)
            {
                if (!piece.Ways.Any(_said.Contains) && !all.Exists(p => p.Ways.Intersect(piece.Ways, StringComparer.CurrentCultureIgnoreCase).Any()))
                {
                    if (Kept(piece.Ways))
                    {
                        all.Add(piece);
                    }
                    else
                    {
                        _left++;
                    }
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
                    if (Laid(longer) is { } more && (_free || more.Count <= packed.Count) && more.Count(l => l.Count == 0) <= packed.Count(l => l.Count == 0))
                    {
                        (ways, packed) = (longer, more);
                        break;
                    }
                }
            }

            _left += all.Count - ways.Count;
            for (var i = 0; i < ways.Count; i++)
            {
                // "base 4.50" says the row "4.50 GHz" as "base 4.50 GHz" does: a row does not come for a shorter wording of the same.
                _said.UnionWith(all[i].Ways.Where(way => Numbers(way) == Numbers(ways[i])));
                Told.UnionWith(all[i].Ways);
                _phrases.Add(all[i].Ways);
            }

            return packed;

            static string Numbers(string way) => string.Concat(way.Where(char.IsDigit));

            // The lines as pieces, in the order of the texts; a line's room is its widest values', measured as one text.
            List<List<string>>? Laid(List<string> texts)
            {
                var laid = new List<List<int>>();
                for (var i = 0; i < texts.Count; i++)
                {
                    if (laid is [.., { Count: > 0 } line] && !all[i].Alone && !line.Exists(p => all[p].Alone) && Stands([.. line, i], laid.Count - 1))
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
                    // Each piece a whole DIP wide, as a coloured word is written: a word that takes a colour moves nothing.
                    return line.Select((piece, i) => Room(i == 0 && !all[piece].AsIs ? FactCard.Capital(texts[piece]) : texts[piece])).Sum() + ((line.Count - 1) * Wide(", ")) <= Free(at);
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

                Write(FactSpot.Context, x, y + G(16 * i), Spoken(lines[i]));
            }

            return lines.Count;
        }

        /// <summary>The pieces of a line as they are written.</summary>
        private List<FactRun> Spoken(IReadOnlyList<string> pieces)
        {
            var runs = new List<FactRun>();
            foreach (var piece in pieces)
            {
                if (runs.Count > 0)
                {
                    runs.Add(new FactRun(", ", FamilyType.Caption, ColourRole.TextSecondary));
                }

                runs.Add(Said(piece));
            }

            return Joined(runs);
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

        /// <summary>What stands between a name and what follows it on its line: a kind whose reading can get old keeps the mark's place there.</summary>
        private double AfterName => card.Ages ? SmallGlyph + (2 * FamilySpace.S1) : Apart;

        /// <summary>
        /// [S-21969] The mark of an old reading, put on the finished card, so nothing moves for it: behind the name on the first line; where the
        /// name fills that, beside the figure. Under 60 wide, and where neither line has room, the quieter figure alone says it.
        /// </summary>
        private void Marked()
        {
            if (!Stale || w < G(60))
            {
                return;
            }

            var first = _parts.Find(p => p.Spot == FactSpot.Name);
            var figure = _parts.Find(p => p.Spot == FactSpot.Figure);
            foreach (var part in new[] { first, figure }.OfType<FactPart>())
            {
                foreach (var size in new[] { FamilyShape.Icon, SmallGlyph })
                {
                    var middle = part.Box.Y + (part.Box.Height / 2);
                    var y = Math.Round(middle - (size / 2));
                    var after = Math.Ceiling(part.Box.X + part.Box.Width) + FamilySpace.S1;
                    var before = Math.Floor(part.Box.X) - FamilySpace.S1 - size;
                    foreach (var x in part == figure ? new[] { after, before } : [after])
                    {
                        if (x >= (bare ? 0 : FamilySpace.S1) && x + size <= w - (bare ? 0 : FamilySpace.S1) && y >= 0 && y + size <= h && !_parts.Exists(p => Meets(p.Box, x, y, size)))
                        {
                            _parts.Add(new FactGlyph(FactSpot.Note, new GraphBox(x, y, size, size), Glyphs.Warning, ColourRole.Caution));
                            return;
                        }
                    }
                }
            }

            // A line box is higher than its ink: two over and under it are free.
            static bool Meets(GraphBox box, double x, double y, double size)
                => x < box.X + box.Width + FamilySpace.S1 && x + size + FamilySpace.S1 > box.X && y + 2 < box.Y + box.Height && y + size - 2 > box.Y;
        }

        // ---- the forms ------------------------------------------------------------------------------------

        /// <summary>
        /// [S-21977] A card without a graph gives its spare room to its figure: name, figure, context, picture and rows under each other on the
        /// largest step on which all it could ever say stands, so no step costs a word and none falls as the card grows. From 560 wide the rows
        /// may stand beside it. Whether it stands so.
        /// </summary>
        private bool Whole()
        {
            if (typed is { Whole: false })
            {
                return false;
            }

            _whole = true;

            // A limit moves under the figure where that lets the figure stand larger. A shorter wording takes the least step alone: a longer one
            // that has room in a wider card then never stands smaller than it.
            var least = Of(Large[^1].Number, Large[^1].Unit);
            var first = Slimmest(Fit(card.Figures, least, w - (2 * _s)) ?? card.Figures[^1], card.Figures, least);
            var alone = first.Limited ? Fit(card.Figures.Where(f => !f.Limited && FactFigure.Alike(f, first)), least, w - (2 * _s)) : null;
            FactFigure[] ways = alone is not null ? [first, alone] : [first];
            var brief = first != card.Figures[0] && !card.Figures[0].Limited;
            if (!FactFigure.Alike(first, card.Figures[0]) || (InWords && first != card.Figures[0]))
            {
                // Another quantity, or a shorter word, gives way to the first one as soon as that fits: it does not grow before.
                return false;
            }

            foreach (var (number, unit) in brief ? Large[^1..] : Large)
            {
                foreach (var beside in w >= G(560) && (card.Rows.Count > 0 || HasCauses || typed is { Beside: true }) ? new[] { true, false } : [false])
                {
                    if (typed is { } kin && (number.FontSize != kin.Size || beside != kin.Beside))
                    {
                        continue;
                    }

                    var step = Of(number, unit);
                    foreach (var figure in ways)
                    {
                        // The longer wordings first, on a line more if need be: a shorter one may leave a part to a row.
                        foreach (var free in new[] { true, false })
                        {
                            _free = free;
                            if (Wide(figure, step) <= (beside ? Left : w) - (2 * _s) && Stands(figure, step, beside))
                            {
                                Type = new Typed(number.FontSize, Whole: true, beside);
                                return true;
                            }

                            _parts.Clear();
                            _said.Clear();
                            Told.Clear();
                        }
                    }
                }
            }

            (_whole, _free) = (false, false);
            return false;
        }

        private bool Stands(FactFigure figure, Written step, bool beside)
        {
            var room = (beside ? Left : w) - (2 * _s);
            var foot = h - 6;
            if (WholeName([.. card.Names, .. card.Tags], room, FamilyType.Body) is not { } name)
            {
                return false;
            }

            Name(_s, G(10), name, FamilyType.Body, quiet: false);
            var y = G(32);
            Figure(_s, y, figure, step);
            y += step.Line;
            IReadOnlyList<FactWords> said = w < G(260)
                ? [.. Limit(figure), .. card.Tile ?? [.. Lead, .. Context(Picture is not null)]]
                : [.. Limit(figure), .. Lead, .. Context(Picture is not null || !card.NoteInContext)];
            y += G(16 * Lines(Pack(said, room, 3), _s, y)) + FamilySpace.S1;
            if (_left > 0)
            {
                return false;
            }

            if (Picture is { } picture)
            {
                y = Slot(picture, _s, y, room);
                y = picture is FactTicks { Longer: { } longer } ? Slot(longer, _s, y, room) : y;
            }

            if (y > foot + FamilySpace.S1)
            {
                return false;
            }

            var rows = card.Rows.Where(Holds).ToList();
            var (x, wide) = beside ? (Second, w - Second - _s) : (_s, room);
            y = beside ? G(5) : y;
            if (beside && rows.Exists(r => !Stands(r, wide) && Stands(r, w - (2 * _s))))
            {
                // A row too wide for the half stands under the figure, on the whole width.
                return false;
            }

            if (y + (CardForms.Row * rows.Count) > foot)
            {
                return false;
            }

            Put(FactSpot.Rows, rows, x, y, wide, foot - y);
            y += CardForms.Row * rows.Count;
            return !HasCauses || Caused(card.Causes);

            bool Caused(FactCauses? causes)
            {
                // Causes that are not read yet have their place.
                var count = Math.Min(5, causes?.Rows.Count ?? 5);
                if (y + G(24) + (CardForms.Row * count) > foot)
                {
                    return false;
                }

                if (causes is not null)
                {
                    this.Caused(causes, x, y, wide, foot - y, 5);
                }

                y += G(24) + (CardForms.Row * count) + FamilySpace.S1;
                return true;
            }
        }

        /// <summary>This box laid in <paramref name="form"/>, whichever it has.</summary>
        public Layer Laid(FactForm form)
        {
            if (form == FactForm.Tall)
            {
                Tall();
            }
            else
            {
                Head();
            }

            return this;
        }

        /// <summary>Whether this card says everything <paramref name="other"/> does: a phrase in any of its wordings, in a graph's label too.</summary>
        public bool Has(Layer other)
            => other.Told.All(said => Told.Contains(said) || other._phrases.Exists(ways => ways.Contains(said) && ways.Any(way => Told.Any(t => FactFigure.Says(t, way)))));

        public FactPlan Lay()
        {
            Form();
            if (Type.Size == 0 && _parts.OfType<FactText>().FirstOrDefault(p => p.Spot == FactSpot.Figure) is { } figure)
            {
                Type = new Typed(figure.Runs[0].Step.FontSize, Whole: false, Beside: false);
            }

            Marked();
            return new FactPlan(_parts);
        }

        private void Form()
        {
            if (IsGauge)
            {
                Gauge();
                return;
            }

            if (h >= G(88) && w >= G(100) && !HasGraph && !_off && !gauge && Whole())
            {
                return;
            }

            switch (FactCardPlan.Form(w, h))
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
                    Laid(HasGraph && large(w, h) ? FactForm.Tall : FactForm.Head);
                    break;
            }
        }

        /// <summary>A line of Caption, whole.</summary>
        private static double Line => Math.Ceiling(FamilyType.Caption.LineHeight);

        /// <summary>The least a glyph that stands for a figure is.</summary>
        private const double SmallGlyph = 12;

        /// <summary>The figure in the middle, or the glyph of a word that fits no card this small.</summary>
        private void Alone(double y, bool least)
        {
            var fit = Fit(w >= G(60) ? Lined : Shorts, Cap, w - 4);
            if (fit is null && !_off && card.Glyph is { } glyph)
            {
                Sign(glyph);
                return;
            }

            var figure = least ? card.Dot ?? fit ?? Least : fit ?? Least;
            if (figure.Held.Append(figure).Any(f => measure(f.Text, FamilyType.Caption) > w))
            {
                // A degree sign that has no room at the widest value goes at every value.
                figure = Bare(figure) with { Held = [.. figure.Held.Select(Bare)] };
            }

            if (!_off && (card.Glyph ?? card.Sign) is { } sign && measure(figure.Text, FamilyType.Caption) > w)
            {
                // A number wider than the box is never cut: the kind's glyph stands for it.
                Sign(sign);
                return;
            }

            var runs = Runs(figure, Cap);
            Middle(FactSpot.Figure, y, Wide(figure, Cap) > w - 1 ? [.. runs.Select(r => r with { Step = Regular(r.Step) })] : runs);

            // It keeps 4 to every side where it can, and is never under 12.
            void Sign(string glyph)
            {
                var size = Math.Min(w, h) - (2 * FamilySpace.S1) >= FamilyShape.Icon ? FamilyShape.Icon : SmallGlyph;
                _parts.Add(new FactGlyph(FactSpot.Figure, new GraphBox(Math.Round((w - size) / 2), Math.Round(y + ((Line - size) / 2)), size, size), glyph, ColourRole.TextSecondary));
            }

            static FactFigure Bare(FactFigure f) => f.Text.EndsWith('°') ? FactFigure.Of(f.Text.TrimEnd('°')) : f;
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

        /// <summary>The figures of one line, the longest first.</summary>
        private List<FactFigure> Lined => [.. Figures, .. Shorts];

        /// <summary>
        /// The name joins the figure only where that stays as whole as a narrower card says it alone: from the first width at which a name
        /// stands beside the longest figure that stands alone there.
        /// </summary>
        private bool Joined()
        {
            // What a figure says besides, its limit or its word, does not make it wholer.
            var figures = Lined.Where(f => f == card.Figures[^1] || (!f.Limited && !(Word?.Ways.Any(f.Says) ?? false))).ToList();
            var tag = Tags.Min(t => NameWide(t, FamilyType.Caption));
            for (var i = 0; i < figures.Count; i++)
            {
                var need = tag + 3 + Wide(figures[i], Cap);
                var at = Math.Max(G(60), bare ? need : need + (2 * FamilySpace.S1) <= G(100) ? need + (2 * FamilySpace.S1) : need + (2 * _s));
                if (at <= w && !figures.Take(i).Any(longer => Wide(longer, Cap) + 4 <= at))
                {
                    return true;
                }
            }

            return false;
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

            // The longest figure that leaves a name its room: in Body, then in Caption, then close beside its tag.
            ((string Name, FactFigure Figure)? Pair, TypeStep Name, Written Figure, double Gap) Paired()
            {
                List<(IReadOnlyList<string> Names, TypeStep Name, Written Figure, double Gap)> sets = [(Tags, FamilyType.Caption, Cap, 3)];
                if (w >= G(100))
                {
                    IReadOnlyList<string> names = [.. card.Names, .. card.Tags];
                    sets.Insert(0, (names, FamilyType.Caption, Cap, AfterName));
                    if (h >= G(26))
                    {
                        sets.Insert(0, (names, FamilyType.Body, Strong, AfterName));
                    }
                }

                foreach (var figure in Lined.Select(f => Slimmest(f, Lined, Cap)).Distinct())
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

            if (found is not { } said || !Joined())
            {
                if (h >= 2 * Line)
                {
                    Tag();
                }
                else
                {
                    Alone(h / 2 - (Line / 2), least: false);
                }

                return;
            }

            // A kind whose own line leaves its level out has the word there only past the level.
            var word = w < G(260) || Word is not { } level || level.Ways.Any(said.Figure.Says)
                || (Warning is null && card.Line is { } own && !own.Any(p => p.Ways.Intersect(level.Ways).Any())) ? null : level;
            if (word is not null)
            {
                // The level's word goes before a longer name too, but nothing more does: a wider card's longer name would take its place.
                var free = w - (2 * side) - AfterName - Apart - Wide(said.Figure, step);
                said.Name = Fit([.. card.Names, .. card.Tags], free - word.Ways.Min(Room), WideName) ?? said.Name;
            }

            Name(side, y, said.Name, nameStep, gap < Apart);
            Figure(w - side, y, said.Figure, step, end: true);
            if (w < G(260))
            {
                return;
            }

            var close = _s + WideName(said.Name) + AfterName;
            var x = Math.Max(_s + G(112), close);
            var room = w - _s - Apart - Wide(said.Figure, step) - x;
            var top = (h / 2) - (Line / 2);
            // Beside its name where the column has no room for the word, and then alone: the wider card's column would not hold more.
            var alone = word is not null && said.Name != card.Names[0];
            if (word is not null && word.Ways.Min(Room) is var wide && wide > room && wide <= room + x - close)
            {
                (room, x, alone) = (room + x - close, close, true);
            }

            Lines(Pack(card.Off ?? [.. word is null ? Array.Empty<FactWords>() : [word], .. alone ? [] : Rest()], room), x, top);

            IEnumerable<FactWords> Rest() => [.. Limit(said.Figure), .. card.Line ?? [.. Lead, .. card.Context]];
        }

        private void SmallStack()
        {
            // 4 beside the text at 60 wide, 8 from 68: the room stays while the inset grows, so a wider card never has less.
            var room = bare ? w : Math.Max(w - (2 * FamilySpace.S2), G(60) - (2 * FamilySpace.S1));
            var side = Math.Floor((w - room) / 2);
            var y = h < G(60) ? Math.Round((h - G(40)) / 2) : G(6);

            // A tag or a figure a little wider than the text's room stands in the middle, as on a lower card, and the other one with it.
            var tag = Fit(Tags, w - 2, t => NameWide(t, FamilyType.Caption));
            double Both(double wide) => Math.Min(side, Math.Floor((w - Math.Max(tag is null ? 0 : Wide(tag), wide)) / 2));
            void Tagged(double x)
            {
                if (tag is not null)
                {
                    Name(x, y, tag, FamilyType.Caption, quiet: true);
                }
            }

            // The figure takes no more than the next form gives it, so it stands on no larger step here.
            var most = Math.Min(room, G(100) - (2 * _s));
            if (card.Address && !_off && y + G(33) + Line <= h && Broken(room, 2) is { } halves)
            {
                Tagged(Both(0));
                for (var i = 0; i < halves.Count; i++)
                {
                    Write(FactSpot.Figure, side, y + G(17 + (16 * i)), Runs(halves[i], Cap));
                }

                return;
            }

            var figures = Shorts;
            var last = card.Figures[^1];
            var more = new List<FactWords>();

            // Where a wider card has the figure in Title, the lines under it are counted from there: none leaves when it comes.
            var titled = Most >= TitleSmall.Number.FontSize && !_quiet && card.Kind == FigureKind.Number && Fit([last], TitleSmall, G(100) - (2 * _s)) is not null && Headed(G(260) - (2 * _s)) >= TitleSmall.Number.FontSize;
            var figure = titled ? Fit([last], TitleSmall, most) : null;
            var later = titled && figure is null ? G(10) : 0;
            double under;

            if (figure is not null)
            {
                Tagged(Both(0));
                Figure(Both(0), y + G(16), figure, TitleSmall);
                under = y + G(46);
            }
            else
            {
                // For a larger type a time never goes without what stands after it, a number without its unit only where that opens the line
                // under it, and neither an address in pieces nor a digit less than a wider card has in Caption.
                // Nor where a wider card has it whole in Caption, which would be smaller.
                var small = Fit([last], Strong, G(100) - (2 * _s)) is null && Fit([last], Cap, G(100) - 5) is not null;
                var apart = !small && !card.Figures[0].Text.Contains(':', StringComparison.Ordinal) && y + G(52) + later <= h - 2 && (SmallHigh <= 0 || h >= G(90));
                var whole = Digits(last);

                // The figure with its level's word is whole in Caption where no line under it has room for the word.
                var worded = Word is { } word && word.Ways.Any(last.Says) && ((SmallHigh > 0 && h < G(90)) || h - 2 - (y + G(36)) - later < G(16)) && Fit([last], Cap, w - 4) is not null;
                figure = card.Address || worded ? null : Fit(figures.Where(f => Digits(f) >= whole && (f != card.Dot || f == last) && (apart || f != last.Bare)), Strong, most);
                var step = Strong;
                if (figure is null)
                {
                    (figure, step) = (Fit(figures, Cap, w - 4) ?? Shortest(room, Cap), Cap);
                }

                more.AddRange(Unit(figure));
                var x = Both(Wide(figure, step));
                Tagged(x);
                Figure(x, y + G(step == Strong ? 16 : 18), figure, step);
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
            var free = high > 0 && low ? 0 : h - 2 - under - later - (high > 0 ? high + FamilySpace.S1 : 0);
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

        /// <summary>Name, figure and what stands beside it, from 70 high a line under both; where it ends.</summary>
        private double TwoLines()
        {
            var room = w - (2 * _s);

            // The step a narrower card has it on.
            Written[] steps = !_quiet && !_off && card.Kind == FigureKind.Number ? [Title, TitleSmall, Strong] : [Strong];
            var most = Math.Min(Most, Headed(G(260) - (2 * _s)));
            var step = steps.FirstOrDefault(s => s.Number.FontSize <= most && Fit(Figures, s, room) is not null, Strong);
            var large = step != Strong;
            var y = Math.Min(G(10), Math.Round((h / 2) - G(large ? 24 : 20)));
            var title = Named([.. card.Names, .. card.Tags], room, FamilyType.Body);

            // A shorter one as whole as the last may leave the context more room, and so may the number without the level's word ("310" for
            // "Hazardous 310"), which the context then says.
            var last = card.Figures[^1];
            var worded = Word?.Ways.Any(last.Says) ?? false;
            bool Same(FactFigure f) => Digits(last) > 0 && Digits(f) == Digits(last) && (f.Parts[0].Unit == last.Parts[0].Unit || (worded && last.Says(f.Text)));
            var whole = Figures.Concat(card.ShortFigures.Where(Same)).Where(f => Wide(f, step) <= room).ToList();

            // What leads is not swapped for another quantity ("55%" for "512 of 931 GB") to say a piece more.
            whole = [.. whole.Where(f => FactFigure.Alike(f, whole[0]))];

            // Past a level the word goes before the limit: a figure that has its limit keeps it, or the word would take its place. Only where a narrower
            // card says the word beside the figure alone, that stands until both have room.
            var three = h >= G(70);
            if (Warning is { } warns && whole.Exists(f => f.Limited))
            {
                var beside = Apart + warns.Ways.Min(Room);
                var (limited, alone) = (whole.Where(f => f.Limited).ToList(), whole.Where(f => !f.Limited).ToList());
                var with = limited.Min(f => Wide(f, step));
                whole = !three && alone.Count > 0 && alone.Min(f => Wide(f, step)) + beside < with && with + beside > room ? alone : limited;
            }

            List<FactFigure> figures = whole.Count > 0 ? whole : [Fit(card.ShortFigures, Strong, room) ?? Fit(Shorts, Strong, room) ?? Shortest(room, Strong)];
            var (side, foot) = large ? (G(29), G(49)) : (G(23), G(41));
            IReadOnlyList<FactWords> about = card.Off ?? (card.Tile is { } tile ? [.. tile.Take(2)] : [.. Lead, .. card.Context]);

            // What stands beside the figure or under it.
            var (held, told, phrases) = (new HashSet<string>(_said, _said.Comparer), new HashSet<string>(Told, Told.Comparer), _phrases.Count);
            Two? best = null;
            void Try(FactFigure figure, bool caption, bool under)
            {
                Again();
                Shown(figure);
                var beside = caption ? 0 : room - Wide(figure, step) - Apart;
                // Beside a shorter word stands nothing: the longer one a wider card has would take its place.
                IEnumerable<FactWords> said = !under && InWords && figure != card.Figures[0] ? [] : [.. Unit(figure), .. Limit(figure), .. about];

                List<List<string>> right = !caption && !under ? Pack(said, beside) : [];
                List<List<string>> below = under ? Pack(said, room) : [];

                // The level's word, in the figure or beside it, goes before another piece.
                var count = right.Concat(below).Sum(l => l.Count) + (Word is { } word && word.Ways.Any(figure.Says) ? 1 : 0)
                    + (Word is { } level && level.Ways.Any(way => figure.Says(way) || right.Concat(below).Any(l => l.Contains(way, StringComparer.CurrentCultureIgnoreCase))) ? 1 : 0);
                if (best is null || count > best.Count)
                {
                    best = new Two(figure, caption, under, right, below, count);
                }
            }

            // What is only weighed is not said.
            void Again()
            {
                _said.Clear();
                _said.UnionWith(held);
                Told.Clear();
                Told.UnionWith(told);
                _phrases.RemoveRange(phrases, _phrases.Count - phrases);
            }

            // Whole in Caption before a shorter one, as the lower card has it; beside a whole one only where that says less.
            var small = Fit(Lined, Cap, w - 4);
            // A short figure with every digit of the whole one stands larger than that would.
            var brief = whole.Count == 0 && Digits(last) > 0 && card.ShortFigures.Contains(figures[0]) && Digits(figures[0]) >= Digits(last) && Wide(figures[0], Strong) <= room;
            if (whole.Count > 0 || brief || small is null || (small == figures[0] && Wide(small, Strong) <= room))
            {
                foreach (var figure in figures)
                {
                    Try(figure, caption: false, under: false);
                    if (three)
                    {
                        Try(figure, caption: false, under: true);
                    }
                }
            }

            if (small is not null && (!figures.Contains(small) || Wide(small, Strong) > room) && ((whole.Count == 0 && !brief) || (worded && !figures.Exists(f => Word!.Ways.Any(f.Says)))))
            {
                Try(small, caption: true, under: false);
                if (three)
                {
                    Try(small, caption: true, under: true);
                }
            }

            // The three lines of a larger figure stand closer to the top where the card is only as high as they are.
            var shown = best!;
            Try(shown.Figure, shown.Caption, shown.Under);
            y = shown.Under ? Math.Min(y, h - foot - G(19)) : y;
            Name(_s, y, title, FamilyType.Body, quiet: false);
            if (shown.Caption)
            {
                Shown(shown.Figure);
                Middle(FactSpot.Figure, y + G(22), Runs(shown.Figure, Cap));
            }
            else
            {
                Figure(_s, y + G(20), shown.Figure, step);
            }

            var x = _s + Wide(shown.Figure, step) + Apart;
            Lines(shown.Right, x, y + side);
            Lines(shown.Below, _s, y + foot);
            return y + foot + G(16);
        }

        /// <summary>Two lines as they could stand: the figure, in Caption or not, what is beside it and under it, and how much that says.</summary>
        private sealed record Two(FactFigure Figure, bool Caption, bool Under, List<List<string>> Right, List<List<string>> Below, int Count);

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
                var (figure, step) = Largest(Figures, room, big: tall && w >= G(180) && HasGraph && large(G(260), h), Headed(G(260) - (2 * _s)));
                // Whole in Caption it may be a little wider than the text: then it stands in the middle, as on a narrower card.
                Figure(Math.Min(_s, Math.Floor((w - Wide(figure, step)) / 2)), y, figure, step);
                y += step.Line;
                var most = y + Under(figure, y, room, tall, out var stood);
                y += G(16 * stood);
                spare = (_left == 0 ? 0 : most - y) + (HasGraph && (tall || Own) ? Big.Line : tall ? Title.Line : step.Line) - step.Line;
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

            Foot(y, room, spare);
        }

        /// <summary>The small picture or the graph under the lines of a narrow card.</summary>
        private void Foot(double y, double room, double spare)
        {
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
            else if (Own && h - y - spare >= 24)
            {
                // Under the lines a wider card has, so it keeps its height and its label there.
                y += spare + FamilySpace.S1;
                Draw(Graph, 0, y, w, h - y);
            }
            else if (!Own && Picture is { } picture && h - y - spare >= FamilySpace.S1 + FactPictures.Slot + 6)
            {
                // Its picture in full where it has no small one, under the lines a wider card has.
                Slot(picture, _s, y + spare + FamilySpace.S1, room);
            }
        }

        /// <summary>How many lines have room under the figure: counted from under a Title, so a figure that turns larger with the width takes none away.</summary>
        private int Places(bool tall)
        {
            var small = SmallHigh;
            var foot = tall ? 0 : small > 0 ? Small is FactProbes ? small + FamilySpace.S1 : small + FamilySpace.Inset : Own ? G(36) : 6;
            return (int)Math.Clamp(Math.Floor((h - G(tall ? 70 : 60) - foot) / G(16)), 1, 3);
        }

        /// <summary>The lines under the figure, how many stand, and the height of as many as there are pieces for.</summary>
        private double Under(FactFigure figure, double y, double room, bool tall, out int lines)
        {
            var most = Places(tall);
            IReadOnlyList<FactWords> said = card.Off ?? [.. Unit(figure), .. Limit(figure), .. card.Tile ?? [.. Lead, .. Context(tall && Picture is not null)]];

            lines = Lines(Pack(said, room, most), _s, y);
            return G(16 * Math.Min(most, said.Count));
        }

        /// <summary>The step of the figure in a head of <paramref name="room"/>: what a narrower card's never goes over, so it does not fall as the card grows.</summary>
        private double Headed(double room, bool big = false) => Pair(room, big).Step.Number.FontSize;

        /// <summary>The figure on the largest step it stands whole on, none over <paramref name="most"/> but the large type.</summary>
        private (FactFigure Figure, Written Step) Largest(IReadOnlyList<FactFigure> figures, double room, bool big, double most)
        {
            foreach (var step in Steps(big).Where(s => s == Big || s.Number.FontSize <= most))
            {
                if (Fit(figures, step, room) is { } figure)
                {
                    return (figure, step);
                }
            }

            // A number with its unit small before one without it.
            var whole = figures.Append(card.Figures[^1]).Max(Digits);
            return Fit(figures.Where(f => Digits(f) == whole), Cap, w - 4) is { } same && Digits(Fit(card.ShortFigures, Strong, room)) < whole ? (same, Cap)
                : Fit(card.ShortFigures, Strong, room) is { } shorter ? (shorter, Strong)
                : Fit(figures.Concat(card.ShortFigures), Cap, room) is { } small ? (small, Cap)
                : Fit(Shorts, Strong, room) is { } bare ? (bare, Strong)
                : (Shortest(room, Cap), Cap);
        }

        private IEnumerable<Written> Steps(bool big) => AllSteps(big).Where(s => s.Number.FontSize <= Math.Max(Most, FamilyType.Body.FontSize));

        private IEnumerable<Written> AllSteps(bool big)
            => _off || (_quiet && h < G(88)) || (InWords && Figures[0] != card.Figures[0]) ? [Strong] : big && card.Kind != FigureKind.Text ? [Big, Title, Strong] : card.Kind == FigureKind.Number && !_quiet ? [Title, TitleSmall, Strong] : [Title, Strong];

        /// <summary>The largest step on which a figure leaves a whole name its room; the name null where none does.</summary>
        private (string? Name, FactFigure Figure, Written Step) Pair(double room, bool big, double most = double.MaxValue)
        {
            (string? Name, FactFigure Figure, Written Step)? Try(IEnumerable<Written> steps, IEnumerable<FactFigure> figures, IReadOnlyList<string> names)
            {
                foreach (var step in steps)
                {
                    foreach (var figure in figures)
                    {
                        if (Fit(names, room - Wide(figure, step) - AfterName, NameBody) is { } name)
                        {
                            // Of two that read the same the one that keeps less room for its other values leaves the name longer.
                            var least = Slimmest(figure, figures, step);
                            return (Fit(names, room - Wide(least, step) - AfterName, NameBody) ?? name, least, step);
                        }
                    }
                }

                return null;
            }

            if ((Try(Steps(big).Where(s => s.Number.FontSize <= most), Figures, card.Names) ?? Try([Strong], Figures.Concat(card.Address ? [] : Shorts), [.. card.Names, .. card.Tags])) is { } pair)
            {
                return pair;
            }

            var alone = Fit(Figures.Concat(Shorts), Strong, room) ?? Shortest(room, Strong);
            var rest = room - Wide(alone, Strong) - AfterName;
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

            // From 560 wide the head is the left column's: no wider one under that has a larger figure.
            var column = G(Column);
            var most = room > column ? Headed(column) : double.MaxValue;
            var (name, figure, step) = Pair(room, big: false, most);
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

            // A phrase the narrowest head has no room for would come with the width and take a row's place.
            var narrow = G(260) - (2 * _s);
            IEnumerable<FactWords> said = card.Off ?? [.. Limit(figure), .. lead, .. Context(pictured && card.NoteInContext).Where(p => w >= G(560) || card.Rows.Count == 0 || p.Ways.Min(Room) <= narrow)];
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

            var column = G(Column);
            var (name, figure, step) = Pair(room, big: true, room > column ? Headed(column, big: true) : double.MaxValue);
            if (name is not null)
            {
                Name(_s, G(10), name, FamilyType.Body, quiet: false);
            }

            Figure(right, TopOf(step), figure, step, end: true);
            var free = room - Wide(figure, step) - Apart;
            IReadOnlyList<FactWords> said = card.Off ?? [.. Limit(figure), .. Lead, .. Context(Picture is not null || !card.NoteInContext)];
            var lines = Lines(Pack(said, room, 2, free), _s, G(32));

            if (!_off)
            {
                Ladder(_s, G(36 + (16 * Math.Max(1, lines))), room, wide, G(16 * (_left == 0 && step == Steps(true).First() ? 0 : Math.Max(0, Math.Clamp(said.Count, 1, 2) - Math.Max(1, lines)))));
            }
        }

        // ---- the ladder -----------------------------------------------------------------------------------

        private ColourRole Role => card.Level?.Colour ?? ColourRole.Accent;

        private void Ladder(double x, double y, double room, bool wide, double spare = 0)
        {
            if (Picture is { } picture && h - y >= FactPictures.Slot)
            {
                y = Slot(picture, x, y, room);
                if (picture is FactTicks { Longer: { } longer } && h >= G(200) && h - y >= FactPictures.Slot)
                {
                    y = Slot(longer, x, y, room);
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
                y += spare;
                var rest = h - y;
                var gap = rest < G(60) ? FamilySpace.S1 : 0;
                if (rest >= 24)
                {
                    Draw(Graph, 0, y + gap, w, rest - gap);
                }

                return;
            }

            // In this order: the kind's own graph, three rows, the other graph, the causes, the rest of the rows. What comes later stands only
            // where all before it has its place, read yet or not, so nothing that stands is pushed out as the card grows.
            var foot = h - 6 - spare;
            var need = Own ? Reserved : 0;
            var other = HasGraph && !Own ? G(80) + FamilySpace.S1 : 0;
            var due = card.Rows.Count(New);
            var many = Math.Min(5, card.Causes?.Rows.Count ?? 5);
            var caused = HasCauses ? G(24) + (CardForms.Row * many) + FamilySpace.S1 : 0;
            var most = HasGraph ? 3 : int.MaxValue;
            if (HasGraph && h >= G(300) && foot - need - other - caused - y >= CardForms.Row * Math.Min(5, due))
            {
                most = 5;
            }

            due = Math.Min(most, due);
            var places = CardForms.Row * due;
            var all = due == 0 || foot - need - y >= places;
            var graph = Graph is { Other: true } && h >= G(200) && all && foot + 6 - y - places >= other;

            // The causes always under the rows: they are read later and come with a larger card, and what stood keeps its place.
            y += CardForms.Row * Put(FactSpot.Rows, [.. rows.Take(most)], x, y, room, foot - need - y);
            foot -= _missed + (CardForms.Row * (due - Math.Min(most, rows.Count)));
            if (causes is not null && all)
            {
                y += Caused(causes, x, y, room, foot - need - other - y, h >= G(300) ? 5 : 3);
                foot -= _missed;
            }

            if (Graph is { } drawn && (Own || graph))
            {
                Draw(drawn, 0, y + FamilySpace.S1, w, h - y - FamilySpace.S1);
            }
        }

        /// <summary>A picture in its slot; the top of what follows it.</summary>
        private double Slot(FactPicture picture, double x, double y, double room)
        {
            // An end that would say the figure or the lines under it a second time is left off; its place stays, so the other end stands as where the figure is another.
            HashSet<string> twice = picture is FactRail rail && _shown is { } figure
                ? [.. new[] { rail.Left, rail.Right }.OfType<FactWords>().Where(end => end.Ways.Any(way => FactFigure.Says(way, figure.Text) || _said.Contains(way))).SelectMany(end => end.Ways)]
                : [];
            var laid = FactPictures.Lay(picture, x, y, room, Role, measure, Room).Where(p => p is not FactText label || !twice.Contains(label.Text)).ToList();
            _parts.AddRange(laid);
            foreach (var label in laid.OfType<FactText>())
            {
                _said.Add(label.Text);
                Told.Add(label.Text);
            }

            return y + FactPictures.Slot + FamilySpace.S1;
        }

        /// <summary>The least height kept for a graph.</summary>
        private double Reserved => Math.Min(G(150), G(80) + Math.Max(0, Math.Floor((h - G(260)) / 2)));

        /// <summary>Where the right half begins.</summary>
        private double Second => Left + (bare ? FamilySpace.S6 : FamilySpace.Inset);

        /// <summary>
        /// The ladder in two halves: under the head the rows, beside it the rows that found no place there, then the causes; the right half ends
        /// at the card's inset. From 260 high the graph takes the whole width under both once everything stands over it. Until then a kind's own
        /// graph stands at the foot of the right half, the other one under the rows of the left, where the narrower card has it too.
        /// </summary>
        private void Halves(double x, double y, double room, List<FactLine> rows, FactCauses? causes, double spare)
        {
            var beside = w - Second - _s;
            var top = G(5);
            var foot = h - 6;
            var caused = HasCauses ? G(24) + (CardForms.Row * Math.Min(5, card.Causes?.Rows.Count ?? 5)) + FamilySpace.S1 : 0;
            var due = card.Rows.Count(New);

            // A row too wide for the left half stands in the right one where that is wider.
            var narrow = rows.Where(r => Stands(r, room)).ToList();
            List<FactLine> Rest(int taken) => [.. rows.Except(narrow.Take(taken))];
            if (HasGraph && h >= G(260))
            {
                var bottom = h - Reserved - FamilySpace.S1;
                var under = FactRows.Count(due - (rows.Count - narrow.Count), bottom - spare - y);
                if (top + (CardForms.Row * (due - under)) + caused <= bottom)
                {
                    y += CardForms.Row * Put(FactSpot.Rows, [.. narrow.Take(under)], x, y, room, bottom - spare - y);
                    Right(Rest(under), bottom);
                    if (Graph is { } wide)
                    {
                        var from = Math.Max(y, top) + FamilySpace.S1;
                        Draw(wide, 0, from, w, h - from);
                    }

                    return;
                }
            }

            // Without causes and a graph the rows share the halves.
            var places = Math.Max(0, FactRows.Count(narrow.Count, foot - spare - y));
            var first = HasGraph && !Own ? Math.Min(3, places) : HasCauses || HasGraph || rows.Count < 3 ? places : Math.Min((rows.Count + 1) / 2, places);
            y += CardForms.Row * Put(FactSpot.Rows, narrow[..first], x, y, room, foot - spare - y);
            if (Own)
            {
                Right(Rest(first), foot - G(80) - FamilySpace.S1);
                var edge = bare ? Second : Left;
                var from = top > G(5) ? top + FamilySpace.S1 : FamilySpace.S2;
                Draw(Graph, edge, from, w - edge, h - from);
                return;
            }

            y += _missed;
            Right(Rest(first), foot);

            // With nothing on the right the graph has that half, from the top as a kind's own.
            var free = !HasCauses && rows.Count == first && h >= G(200);
            if (Graph is { } alone && free)
            {
                var edge = bare ? Second : Left;
                Draw(alone, edge, FamilySpace.S2, w - edge, h - FamilySpace.S2);
            }
            else if (Graph is { } graph && h >= G(200) && first >= Math.Min(3, due) && h - spare - y - FamilySpace.S1 >= G(80))
            {
                Draw(graph, 0, y + FamilySpace.S1, bare ? room : Left, h - y - FamilySpace.S1);
            }
            else if (Graph is { } other && h >= G(200) && h - top - FamilySpace.S1 - (causes is null ? caused : 0) >= G(80))
            {
                // The left half is narrower than the whole card was: its context takes a line more.
                var edge = bare ? Second : Left;
                Draw(other, edge, top + FamilySpace.S1, w - edge, h - top - FamilySpace.S1);
            }

            void Right(List<FactLine> rest, double end)
            {
                var all = rest.Count == 0 || FactRows.Count(rest.Count, end - top) >= rest.Count;
                top += CardForms.Row * Put(FactSpot.Rows, rest, Second, top, beside, end - top);
                if (causes is not null && all)
                {
                    top += Caused(causes, Second, top, beside, end - top, 5);
                }
            }
        }

        // ---- rows -----------------------------------------------------------------------------------------

        /// <summary>Whether a row says what the card does not say yet.</summary>
        private bool Holds(FactLine line) => line.Range is not null || (New(line) && KeptRow(line));

        /// <summary>Whether the next larger cards have the row too, or say its value in a line: its name alone in another sentence ("down to 20 tomorrow") is not it.</summary>
        private bool KeptRow(FactLine line)
        {
            if (larger is null || _whole)
            {
                return true;
            }

            _larger ??= [.. Next().Select(box => larger(box.Width, box.Height))];
            return _larger.TrueForAll(told => told.Contains(Row(line)) || (!line.Keeps && line.Row.Values.Any(v => v.Text.Length > 0 && told.Any(t => FactFigure.Says(t, v.Text)))));
        }

        /// <summary>A row among what a card says.</summary>
        private static string Row(FactLine line) => "\u0001row " + line.Row.Name;

        private bool New(FactLine line) => line.Range is not null || line.Keeps || !line.Row.Values.Any(v => Repeats(v.Text));

        /// <summary>Whether a row stands whole in its shortest form.</summary>
        private bool Stands(FactLine line, double room)
            => line.Range is not null ? room >= G(100) || Stretches.All(r => Needs(r, r.Row.Names[^1], room) <= room)
            : Needs(line, line.Row.Names[^1], room) <= room || (line.Cuts && room - Needs(line, string.Empty, room) >= CutName);

        /// <summary>The rows of a week: they stand together, laid by the widest value among them; a week comes whole and does not move while it is read.</summary>
        private IEnumerable<FactLine> Stretches => card.Rows.Where(r => r.Range is not null);

        /// <summary>The least room a name is cut in: less leaves a stub.</summary>
        private static double CutName => G(70);

        /// <summary>What a row says: its names, and its values, which a larger card may say in a line.</summary>
        private static IEnumerable<string> Ways(FactLine line) => [.. line.Row.Names, .. line.Row.Values.Select(v => v.Text)];

        /// <summary>The room a row takes with <paramref name="name"/>: with the widest its value can be, but a name that may be cut is cut only where the row is full as it stands.</summary>
        private double Needs(FactLine line, string name, double room)
        {
            var values = line.Row.Values;
            var before = (line.Lead is not null ? FamilyShape.Icon + FamilySpace.GlyphGap : 0)
                + (line.Row.Share is not null && room + (2 * _s) >= FactRows.Room ? FactRows.Bar + Apart : 0);
            return NameBody(name) + before + (values.Count > 0 ? Apart + Math.Max(values.Min(v => WideBody(v.Text)), line.Range is null && !line.Cuts && line.Held is { } widest ? WideBody(widest) : 0) : 0);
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
            Told.UnionWith(shown.Select(Row));
            var way = 0;
            while (way < shown.Max(r => r.Row.Shorter.Count) && shown.Exists(r => Needs(r, Named(r, way), room) > room))
            {
                way++;
            }

            string Fitted(FactLine line)
                => Named(line, way) is var name && line.Range is null && line.Cuts && Needs(line, name, room) > room ? Cut(name, room - Needs(line, string.Empty, room), WideBody) : name;

            shown = [.. shown.Select(r => r with { Row = r.Row with { Name = Fitted(r), Shorter = [], Led = r.Lead is not null } })];
            // The stretches of one list have one scale and one set of columns, whichever of them a card has room for.
            List<FactLine> ranges = [.. Stretches.Select(r => r with { Row = r.Row with { Name = Named(r, way) } })];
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
                        Range(spot, shown[i], ranges, x, y + (i * CardForms.Row), room);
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
        private void Range(FactSpot spot, FactLine line, IReadOnlyList<FactLine> all, double x, double y, double room)
        {
            var range = line.Range!;
            var top = y + CardForms.Middle(CardForms.Row, Math.Ceiling(FamilyType.Body.LineHeight));
            var right = x + room;
            var name = all.Max(r => NameBody(r.Row.Name));
            void Text(double at, string text, TypeStep step, ColourRole role) => Write(spot, at, step == FamilyType.Caption ? y + CardForms.Middle(CardForms.Row, Line) : top, [new FactRun(text, step, role)]);

            Text(x, line.Row.Name, FamilyType.Body, ColourRole.TextSecondary);
            var from = x + name + Apart;
            var column = Math.Max(G(28), all.Max(r => measure(r.Range!.High, FamilyType.BodyStrong)));
            var lows = Math.Max(G(28), all.Max(r => WideBody(r.Range!.Low)));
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

            // The chance and the sky stand on every row that has one, or on none.
            var chances = all.Max(r => r.Range!.Chance is { } c ? Wide(c) : 0);
            if (chances > 0 && from + chances <= until)
            {
                if (range.Chance is { } chance)
                {
                    Text(until - Wide(chance), chance, FamilyType.Caption, ColourRole.TextSecondary);
                }

                until -= chances + Apart;
            }

            var words = Math.Max(from, x + G(84));
            if (range.Said is { } said && words + all.Max(r => r.Range!.Said is { } s ? Wide(s) : 0) <= until)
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

        private void Draw(FactGraph? graph, double x, double y, double width, double height)
        {
            if (graph is null)
            {
                // Not read yet: its place stays free.
                return;
            }

            // For the two forms that are weighed against each other: a graph is something said.
            Told.Add("\u0001graph");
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
                var said = Wide(history.Label) + (2 * side) <= width ? history.Label : history.Brief ?? history.Label;
                var label = Wide(said);
                if (label + (2 * side) <= width)
                {
                    Told.Add(said);
                    Write(FactSpot.Graph, x + side, y, [new FactRun(said, FamilyType.Caption, ColourRole.TextTertiary)]);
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

            var step = ArcStep(big);
            var inside = ArcRoom(big);
            var figure = Fit(Shorts, step, inside) ?? Least;
            var runs = Runs(figure, step);
            var line = runs.Max(r => Math.Ceiling(r.Step.LineHeight));
            Shown(figure);
            Write(FactSpot.Figure, left + Math.Round((size - Wide(runs)) / 2), top + radius - (big ? line : Math.Round(line * 0.65)), runs);
            if (big)
            {
                // The amounts the lines say, "419 GB of 931 GB", else the limit alone.
                IEnumerable<FactWords> said = card.Off ?? [.. (card.Limit is { } limit && !figure.Limited ? new[] { limit } : []).Select(l => new FactWords([.. card.Figures.Where(f => f.Limited).Select(f => f.Text), .. l.Ways]) { AsIs = true }), .. Word is { } word ? [word] : Array.Empty<FactWords>()];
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
            if (Fit([.. card.Names, .. names], beside, NameBody) is { } whole)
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
                Caused(causes, _s, under, w - (2 * _s), h - 6 - _missed - under, 5);
            }
        }
    }
}
