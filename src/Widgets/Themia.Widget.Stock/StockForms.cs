using Themia.Sdk;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-21120] The forms of the card, by the box alone.</summary>
public enum StockForm
{
    /// <summary>One figure in the middle.</summary>
    Figure,

    /// <summary>One line: the name, the change, the headline.</summary>
    Strip,

    /// <summary>Three short lines, in a tall card the graph at its foot.</summary>
    Narrow,

    /// <summary>Two lines, the headline at the end.</summary>
    Row,

    /// <summary>The name, the headline, the change and the graph: a card too small for a title bar.</summary>
    Compact,

    /// <summary>The headline under the title bar, the graph to the foot, and what the room adds.</summary>
    Panel,
}

/// <summary>[S-21120] The box a card's body has.</summary>
/// <param name="Width">Its width.</param>
/// <param name="Height">Its height, without the title bar's.</param>
/// <param name="Named">Whether the title bar says the name, or was hidden by the user: the panel then never repeats it.</param>
/// <param name="Bare">On no card: what is written reaches the edges.</param>
/// <param name="Hidden">Whether the user hid the title bar: the body then marks an old answer itself.</param>
public readonly record struct StockBox(double Width, double Height, bool Named, bool Bare = false, bool Hidden = false);

/// <summary>A piece of a line, in its type and its colour; <paramref name="Held"/>: the widest it can become ([S-21125]), null for its own words.</summary>
public readonly record struct StockWords(string Text, TypeStep Step, ColourRole Role, string? Held = null);

/// <summary>[S-21120] One line of the card: its pieces and the box they stand in, from the box's start.</summary>
public sealed record StockLine(GraphBox Box, IReadOnlyList<StockWords> Words)
{
    /// <summary>The line as read.</summary>
    public string Text => string.Concat(Words.Select(w => w.Text));
}

/// <summary>[S-21121] The graph: its box in the body, what the shared chart draws in it and, in the graph's own box, what is written and marked over it.</summary>
public sealed record StockTrend(GraphBox Box, ChartModel Model, ColourRole Role, IReadOnlyList<StockLine> Labels, IReadOnlyList<GraphBox> Dots, double? Base);

/// <summary>[S-21122] Facts in rows: the box the shared rows get, their own sides in it, and which.</summary>
public sealed record StockRows(GraphBox Box, IReadOnlyList<StockFact> Facts);

/// <summary>[S-21128] The plate under a change on no card: its box and the ground of the change's own colour.</summary>
public readonly record struct StockPlate(GraphBox Box, ColourRole Ground);

/// <summary>[S-21120] Everything a card of a size draws.</summary>
/// <param name="Form">Which form.</param>
/// <param name="Lines">What is written.</param>
/// <param name="Stale">Where the glyph of an old answer stands; null: the title bar has it, or the card has no room.</param>
/// <param name="Trend">The graph; null without one.</param>
/// <param name="Rows">The named facts.</param>
/// <param name="Plates">What lies under a coloured change on no card.</param>
public sealed record StockPlan(StockForm Form, IReadOnlyList<StockLine> Lines, GraphBox? Stale, StockTrend? Trend, IReadOnlyList<StockRows> Rows, IReadOnlyList<StockPlate> Plates);

/// <summary>
/// [S-21120]..[S-21124] The one arrangement of the card: a box and the facts in, every part with its place and its type out.
/// Nothing is scaled: a part has its type or steps down to the next, and what does not fit whole is left out. Every place is a
/// whole DIP. A larger box never says less. The lengths that hold text grow with the user's text size (<see cref="CardForms.Of"/>).
/// </summary>
public static class StockForms
{
    /// <summary>[S-21100] The body of a new card, under its title bar.</summary>
    public const double NaturalWidth = 300, NaturalHeight = 100;

    /// <summary>[S-21122] No fact takes the graph's last 96.</summary>
    private const double LeastGraph = 96;

    private static double Caption => Line(FamilyType.Caption);

    private static double Body => Line(FamilyType.Body);

    private static TypeStep CaptionStrong => FamilyType.Caption with { SemiBold = true };

    private static double Line(TypeStep step) => Math.Ceiling(step.LineHeight);

    private static double Of(double length) => CardForms.Of(length);

    /// <summary>
    /// [S-21120] The body's least size that wants a title bar over it: a little under a new card's, so one drawn at a widget scale of 1.05
    /// (its box is then that much smaller) keeps its bar.
    /// </summary>
    public static (double Width, double Height) Least => (Of(180), Of(93));

    /// <summary>[S-21120] The plan of <paramref name="facts"/> in <paramref name="box"/>; <paramref name="measure"/>: how wide a text is in a type.</summary>
    public static StockPlan Plan(StockFacts facts, StockBox box, Func<string, TypeStep, double> measure)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(measure);
        var sheet = new Sheet(facts, box, measure);
        var (w, h) = (box.Width, box.Height);
        if (w < Of(50) || (h < Of(30) && w < Of(60)))
        {
            return sheet.Figure();
        }

        // Three lines need their height: a little lower is one line still.
        var block = Caption + Body + Caption;
        if (h < Of(50) || (w < Of(100) && h < block))
        {
            return sheet.Strip();
        }

        if (box.Named && w >= Least.Width && h >= Least.Height)
        {
            return sheet.Panel();
        }

        if (w < Of(100))
        {
            return sheet.Narrow();
        }

        // A name too long for the row beside its figure stands over it instead: three lines have the height.
        return h >= Of(100) ? sheet.Compact() : sheet.Row() ?? (h < block ? sheet.Strip() : sheet.Narrow());
    }

    /// <summary>What a graph shows beside its line.</summary>
    private readonly record struct Look(bool Marks = false, bool Times = false, bool Base = false, int Ticks = 0, bool Wash = false);

    /// <summary>One plan being made: the parts put down so far.</summary>
    private sealed class Sheet(StockFacts facts, StockBox box, Func<string, TypeStep, double> measure)
    {
        private const ColourRole Second = ColourRole.TextSecondary;

        private readonly List<StockLine> _lines = [];
        private readonly List<StockRows> _rows = [];
        private readonly List<StockPlate> _plates = [];
        private GraphBox? _stale;
        private StockTrend? _trend;

        private double W => box.Width;

        private double H => box.Height;

        private bool IsStale => facts.Stale.Length > 0;

        /// <summary>The change's colour in a card with no room for the glyph of an old answer.</summary>
        private ColourRole Dim(ColourRole role) => IsStale ? ColourRole.TextTertiary : role;

        /// <summary>[S-21107] The glyph of an old answer after the words of a small card.</summary>
        private const double MarkRoom = FamilySpace.S1 + FamilyShape.Icon;

        /// <summary>Whether a small card has the width for the glyph beside <paramref name="words"/>: one test for every such form, so no larger card loses it.</summary>
        private bool Marks(IReadOnlyList<StockWords> words) => IsStale && RoomOf(words) + MarkRoom <= W - (2 * Side(FamilySpace.S1));

        /// <summary>The glyph from <paramref name="x"/> in a line.</summary>
        private void Mark(double x, double y, double line) => _stale = new GraphBox(x, y + CardForms.Middle(line, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon);

        private double Side(double inset = FamilySpace.Inset) => box.Bare ? 0 : inset;

        private double Middle(double height) => CardForms.Middle(H, height);

        private StockPlan Done(StockForm form) => new(form, _lines, _stale, _trend, _rows, _plates);

        // ---- words ------------------------------------------------------------------------------------

        private double Wide(string text, TypeStep step) => text.Length == 0 ? 0 : Math.Ceiling(measure(text, step));

        private double Wide(IReadOnlyList<StockWords>? words) => words?.Sum(w => Wide(w.Text, w.Step)) ?? 0;

        /// <summary>[S-21125] The room words are given: as wide as they can become, so a part never comes or goes with a digit or a weekday.</summary>
        private double Room(IReadOnlyList<StockWords>? words) => words?.Sum(w => Math.Max(Wide(w.Text, w.Step), Wide(w.Held ?? string.Empty, w.Step))) ?? 0;

        private static double Tall(IReadOnlyList<StockWords>? words) => words is { Count: > 0 } ? words.Max(w => Line(w.Step)) : 0;

        private static StockWords[] Say(string text, TypeStep step, ColourRole role = ColourRole.TextPrimary, string? held = null) => text.Length == 0 ? [] : [new(text, step, role, held)];

        /// <summary>The first of <paramref name="forms"/> that fits <paramref name="room"/>; null when none does.</summary>
        private StockWords[]? First(double room, IEnumerable<StockWords[]> forms) => forms.FirstOrDefault(f => f.Length > 0 && Room(f) <= room);

        /// <summary>A name: its whole width, or what there is of it, its end cut (a coin's long name).</summary>
        private double Name(string text, TypeStep step, ColourRole role, double x, double y, double room)
        {
            var width = Math.Min(Wide(text, step), Math.Max(0, Math.Floor(room)));
            if (width > 0)
            {
                _lines.Add(new StockLine(new GraphBox(x, y, width, Line(step)), Say(text, step, role)));
            }

            return width;
        }

        /// <summary>
        /// [S-21123] The largest type (its own, the caption's, the least legible one) in which the subject stands whole in <paramref name="room"/>; one too long for
        /// that is cut in the largest that keeps enough of it to tell it apart. The line stays as high, so its baseline stays.
        /// </summary>
        private TypeStep Fit(string text, TypeStep step, double room)
        {
            TypeStep[] sizes = [.. new[] { step.FontSize, FamilyType.Caption.FontSize, ScaleFloor.Text }.Where(s => s <= step.FontSize).Distinct().Select(s => step with { FontSize = s })];
            var at = Array.FindIndex(sizes, s => Wide(text, s) <= room);
            at = at >= 0 ? at : Array.FindIndex(sizes, s => Wide(Enough(text), s) <= room);
            return at >= 0 ? sizes[at] : sizes[^1];
        }

        /// <summary>The least of a name that tells it apart, as it reads cut: five letters.</summary>
        private static string Enough(string text) => text.Length > 6 ? $"{text[..5]}\u2026" : text;

        private bool Tells(string text, TypeStep step, double room) => Wide(Enough(text), Fit(text, step, room)) <= room;

        /// <summary>The subject, by <see cref="Fit"/>.</summary>
        private double Subject(string text, TypeStep step, ColourRole role, double x, double y, double room) => Name(text, Fit(text, step, room), role, x, y, room);

        private void Put(IReadOnlyList<StockWords>? words, double x, double y)
        {
            if (words is { Count: > 0 })
            {
                _lines.Add(new StockLine(new GraphBox(x, y, Wide(words), Tall(words)), words));
            }
        }

        /// <summary>At the card's end.</summary>
        private void End(IReadOnlyList<StockWords>? words, double side, double y) => Put(words, W - side - Wide(words), y);

        /// <summary>
        /// [S-21128] What a change keeps free on its two sides on no card, for its plate; whatever its colour is now, so nothing moves when it turns.
        /// </summary>
        private double Pad => box.Bare && facts.Change is { Percent.Length: > 0, Instead.Length: 0 } ? FamilySpace.S1 : 0;

        /// <summary>The room of a change with its plate.</summary>
        private double RoomOf(IReadOnlyList<StockWords>? change) => change is { Count: > 0 } ? Room(change) + (2 * Pad) : 0;

        /// <summary>A change with <paramref name="x"/> its plate's start: [S-21128] its colour never stands on a bare wallpaper.</summary>
        private void PutChange(IReadOnlyList<StockWords>? change, double x, double y)
        {
            Plate(change, new GraphBox(x, y, Wide(change) + (2 * Pad), Tall(change)));
            Put(change, x + Pad, y);
        }

        private void EndChange(IReadOnlyList<StockWords>? change, double side, double y) => PutChange(change, W - side - Wide(change) - (2 * Pad), y);

        private void Plate(IReadOnlyList<StockWords>? words, GraphBox at)
        {
            if (box.Bare && words is { Count: > 0 } && words[0].Role is ColourRole.Gain or ColourRole.Critical)
            {
                _plates.Add(new StockPlate(at, words[0].Role == ColourRole.Gain ? ColourRole.GainGround : ColourRole.CriticalGround));
            }
        }

        /// <summary>How far under a line's top its letters stand: two types on one line share it.</summary>
        private static double Baseline(TypeStep step) => Math.Round(step.LineHeight * LineInk.FaceBaseline);

        /// <summary>The headline in a type, its currency after it.</summary>
        private StockWords[] Headline(TypeStep step, TypeStep? unit)
            => unit is { } small && facts.Unit.Length > 0
                ? [new(facts.Figure, step, facts.FigureRole, facts.FigureHeld), new(" " + facts.Unit, small, Second)]
                : [new(facts.Figure, step, facts.FigureRole, facts.FigureHeld)];

        private StockWords[] Rounded(TypeStep step, TypeStep? unit = null)
            => unit is { } small && facts.Unit.Length > 0
                ? [new(facts.Short, step, facts.FigureRole, facts.ShortHeld), new(" " + facts.Unit, small, Second)]
                : [new(facts.Short, step, facts.FigureRole, facts.ShortHeld)];

        /// <summary>The headline from <paramref name="step"/> down: with its currency, the smallest without, then rounded: a wider card never writes it smaller or drops the currency.</summary>
        private IEnumerable<StockWords[]> Figures(TypeStep step)
        {
            foreach (var s in new[] { step, FamilyType.Title }.Distinct())
            {
                yield return Headline(s, FamilyType.Body);
            }

            yield return Headline(FamilyType.Title, null);
            yield return Headline(FamilyType.BodyStrong, null);
            yield return Rounded(FamilyType.BodyStrong);
            yield return Rounded(CaptionStrong);
        }

        /// <summary>
        /// [S-21123] The change in a type, longest first: the money, the percentage and the span; the span short; no money; no span.
        /// </summary>
        private IEnumerable<StockWords[]> Changes(TypeStep step)
        {
            var c = facts.Change;
            if (c.Instead.Length > 0 || c.Percent.Length == 0)
            {
                yield return Say(c.Instead, step, Second);
                yield return Say(c.InsteadBrief, step, Second);
                yield break;
            }

            var held = c.Held ?? c;
            (string Text, string Held) percent = (c.Percent, held.Percent);
            foreach (var words in c.Money.Length > 0 ? new[] { ($"{c.Money} · {c.Percent}", $"{held.Money} · {held.Percent}"), percent } : [percent])
            {
                foreach (var span in new[] { (Text: c.Span, Held: held.Span), (Text: c.Brief, Held: held.Brief) }.Where(s => s.Text.Length > 0))
                {
                    yield return [new(words.Item1, step, c.Role, words.Item2), new(" " + span.Text, step, Second, " " + span.Held)];
                }
            }

            yield return Say(c.Percent, step, c.Role, held.Percent);
        }

        /// <summary>Whether a form of the change keeps the money where there is some.</summary>
        private bool Whole(StockWords[] form) => facts.Change.Money.Length == 0 || form.Any(w => w.Text.Contains(facts.Change.Money, StringComparison.Ordinal));

        // ---- what a line or a row says -----------------------------------------------------------------

        /// <summary>How much of the headline a line says.</summary>
        private enum Amount
        {
            None,
            Rounded,
            RoundedWithUnit,
            Exact,
            WithUnit,
        }

        /// <summary>[S-21120] What a line or a row says beside the name: the headline, the change (its words and its span) and the glyph of an old answer.</summary>
        private readonly record struct Level(Amount Figure, string Change, string Span, bool Mark, string? Held = null, string? HeldSpan = null);

        /// <summary>
        /// [S-21120] What a line and a row can say, least first, each everything the one before it says and one thing more: so a wider or a
        /// higher card, which holds as much or more, never says less. The glyph of an old answer stands in every one.
        /// </summary>
        private readonly IReadOnlyList<Level> _levels = Ladder(facts);

        private static List<Level> Ladder(StockFacts facts)
        {
            var c = facts.Change;
            var held = c.Held ?? c;
            var change = new List<(string Words, string Span, string? Held, string? HeldSpan)>();
            if (c.Instead.Length > 0 || c.Percent.Length == 0)
            {
                change.AddRange(new[] { c.InsteadBrief, c.Instead }.Where(t => t.Length > 0).Distinct().Select(t => (t, string.Empty, (string?)null, (string?)null)));
            }
            else
            {
                (string Text, string Held)[] spans = [.. new[] { (Text: c.Brief, Held: held.Brief), (Text: c.Span, Held: held.Span) }.Where(t => t.Text.Length > 0)];
                change.Add((c.Percent, string.Empty, held.Percent, null));
                change.AddRange(spans.Select(t => (c.Percent, t.Text, (string?)held.Percent, (string?)t.Held)));
                if (c.Money.Length > 0)
                {
                    change.AddRange((spans.Length > 0 ? spans : [(string.Empty, string.Empty)]).Select(t => ($"{c.Money} · {c.Percent}", t.Text, (string?)$"{held.Money} · {held.Percent}", (string?)t.Held)));
                }
            }

            var tight = facts.Tight != facts.Short ? facts.Tight : string.Empty;
            var mark = facts.Stale.Length > 0;
            var levels = new List<Level>();

            // [S-21127] A rate names both its currencies from the first figure on.
            if (facts.Pair)
            {
                levels.Add(new(Amount.RoundedWithUnit, string.Empty, string.Empty, mark));
                levels.Add(new(Amount.WithUnit, string.Empty, string.Empty, mark));
                levels.AddRange(change.Select(t => new Level(Amount.WithUnit, t.Words, t.Span, mark, t.Held, t.HeldSpan)));
                return levels;
            }

            if (tight.Length > 0)
            {
                levels.Add(new(Amount.None, tight, string.Empty, mark, facts.TightHeld));
            }

            levels.Add(new(Amount.Rounded, tight, string.Empty, mark, facts.TightHeld));
            levels.Add(new(Amount.Exact, tight, string.Empty, mark, facts.TightHeld));
            levels.AddRange(change.Select(t => new Level(Amount.Exact, t.Words, t.Span, mark, t.Held, t.HeldSpan)));
            if (facts.Unit.Length > 0)
            {
                levels.Add(levels[^1] with { Figure = Amount.WithUnit });
            }

            return levels;
        }

        /// <summary>The highest level that <paramref name="fits"/>; -1 when none does.</summary>
        private int Highest(Func<Level, bool> fits)
        {
            for (var i = _levels.Count - 1; i >= 0; i--)
            {
                if (fits(_levels[i]))
                {
                    return i;
                }
            }

            return -1;
        }

        private StockWords[] FigureOf(Level level, TypeStep step) => level.Figure switch
        {
            Amount.None => [],
            Amount.Rounded => Rounded(step with { SemiBold = true }),
            Amount.RoundedWithUnit => Rounded(step with { SemiBold = true }, step with { SemiBold = false }),
            Amount.Exact => Headline(step with { SemiBold = true }, null),
            _ => Headline(step with { SemiBold = true }, step with { SemiBold = false }),
        };

        /// <summary>The change of a level; an old one is dimmed where its glyph has no room.</summary>
        private StockWords[] ChangeOf(Level level, TypeStep step)
        {
            var role = facts.Change.Percent.Length > 0 && facts.Change.Instead.Length == 0 ? facts.Change.Role : Second;
            StockWords[] words = Say(level.Change, step, level.Mark ? role : Dim(role), level.Held);
            return level.Span.Length > 0 ? [.. words, new(" " + level.Span, step, Second, " " + level.HeldSpan)] : words;
        }

        private static double MarkOf(Level level) => level.Mark ? FamilySpace.S2 + FamilyShape.Icon : 0;

        /// <summary>The room a name needs beside other words: its own, or enough of a long one to know it by; a currency's code is never cut.</summary>
        private double NameNeeds(string text, TypeStep step) => facts.Pair ? Wide(text, step) : Known(text, step);

        /// <summary>A name the user or the source gave: its own room, or enough of it to know it by.</summary>
        private double Known(string text, TypeStep step) => Math.Min(Wide(text, step), Of(72));

        // ---- the small cards --------------------------------------------------------------------------

        /// <summary>One figure in the middle: the change, in the least card one decimal and no sign, its colour the direction.</summary>
        public StockPlan Figure()
        {
            var marked = Say(facts.Tight, CaptionStrong, facts.TightRole, facts.TightHeld);
            if (Marks(marked))
            {
                var start = Math.Floor((W - Wide(marked) - (2 * Pad) - MarkRoom) / 2);
                PutChange(marked, start, Middle(Caption));
                Mark(start + Wide(marked) + (2 * Pad) + FamilySpace.S1, Middle(Caption), Caption);
                return Done(StockForm.Figure);
            }

            var role = Dim(facts.TightRole);
            var room = W - (box.Bare ? 0 : FamilySpace.S1);
            var (tight, tiny) = (Say(facts.Tight, CaptionStrong, role, facts.TightHeld), Say(facts.Tiny, CaptionStrong, role, facts.TinyHeld));
            var words = First(room, W < Of(36) ? [tiny, tight] : [tight, tiny]) ?? Smallest(tiny.Length > 0 ? tiny : tight, room);
            var (x, y) = (Math.Floor((W - Wide(words)) / 2), Middle(Tall(words)));
            var left = Math.Max(0, x - FamilySpace.S1);
            Plate(words, new GraphBox(left, y, Math.Min(W - left, Wide(words) + (2 * FamilySpace.S1)), Tall(words)));
            Put(words, x, y);
            return Done(StockForm.Figure);
        }

        /// <summary>A figure longer than the least card is wide: as large as it stands whole, never under the least legible type.</summary>
        private StockWords[] Smallest(StockWords[] words, double room)
        {
            var word = words[0];
            var size = Math.Max(ScaleFloor.Text, Math.Floor(word.Step.FontSize * room / Math.Max(1, Room(words))));
            return [word with { Step = word.Step with { FontSize = size } }];
        }

        /// <summary>
        /// One line on the card's middle: the name, the change, the headline at the end, by the ladder of what it says. In the caption's type
        /// under 180 wide, from there in the body's as soon as that says as much; a line too low for the body's type says what the higher one does.
        /// </summary>
        public StockPlan Strip()
        {
            var inset = Side(W < Of(100) ? FamilySpace.S1 : FamilySpace.Inset);
            double Inner(double width) => width - (2 * inset);
            double Needs(Level level, TypeStep step)
                => level.Figure == Amount.None
                    ? NameNeeds(facts.Title, step) + FamilySpace.S1 + RoomOf(Say(level.Change, step with { SemiBold = true }, held: level.Held))
                    : NameNeeds(facts.Title, step) + MarkOf(level)
                        + (level.Change.Length > 0 ? Gap(step) + RoomOf(ChangeOf(level, step)) : 0)
                        + FamilySpace.S3 + Room(FigureOf(level, step));
            int At(TypeStep step, double room) => Highest(l => Needs(l, step) <= room);

            // The insets grow at 100 wide: a card under it says no more than that one.
            var step = FamilyType.Caption;
            var index = At(step, W < Of(100) ? Math.Min(Inner(W), Of(100) - (2 * Side())) : Inner(Math.Min(W, Of(170))));
            if (W >= Of(180) && At(FamilyType.Body, Inner(W)) is var large && large >= index)
            {
                index = large;
                step = H >= Of(30) ? FamilyType.Body : FamilyType.Caption;
            }

            if (index < 0 && facts.Pair)
            {
                return Both(inset);
            }

            if (index < 0 || _levels[index].Figure == Amount.None)
            {
                var tight = Say(facts.Tight, CaptionStrong, facts.TightRole, facts.TightHeld);
                var marks = Marks(tight);
                tight = marks ? tight : Say(facts.Tight, CaptionStrong, Dim(facts.TightRole), facts.TightHeld);
                tight = RoomOf(tight) <= Inner(W) ? tight : Smallest(tight, Inner(W) - (2 * Pad));
                var free = (marks && W < Of(100) ? Math.Min(Inner(W), Of(100) - (2 * Side())) : Inner(W)) - FamilySpace.S1 - (marks ? MarkRoom : 0);
                var rest = free - RoomOf(tight);
                var whole = Wide(facts.Title, Fit(facts.Title, FamilyType.Caption, rest)) <= rest;
                if (!whole && H >= 2 * Caption && Tells(facts.Title, FamilyType.Caption, Inner(W)))
                {
                    Subject(facts.Title, FamilyType.Caption, Second, inset, Middle(2 * Caption), Inner(W));
                    PutChange(tight, inset, Middle(2 * Caption) + Caption);
                    if (marks)
                    {
                        Mark(inset + Wide(tight) + (2 * Pad) + FamilySpace.S1, Middle(2 * Caption) + Caption, Caption);
                    }

                    return Done(StockForm.Strip);
                }

                // The change goes down in type too before the name is left out.
                if (!Tells(facts.Title, FamilyType.Caption, rest))
                {
                    tight = [tight[0] with { Step = tight[0].Step with { FontSize = ScaleFloor.Text } }];
                    rest = free - RoomOf(tight);
                }

                // An old answer's glyph goes before the name: with no room for the glyph there is none for a name either.
                if (!Tells(facts.Title, FamilyType.Caption, rest) || (IsStale && !marks))
                {
                    return Figure();
                }

                EndChange(tight, inset, Middle(Caption));
                var said = Subject(facts.Title, FamilyType.Caption, ColourRole.TextPrimary, inset, Middle(Caption), rest);
                if (marks)
                {
                    Mark(inset + said + FamilySpace.S1, Middle(Caption), Caption);
                }

                return Done(StockForm.Strip);
            }

            var level = _levels[index];
            var (figure, change) = (FigureOf(level, step), ChangeOf(level, step));
            End(figure, inset, Middle(Tall(figure)));
            var beside = change.Length > 0 ? Gap(step) + RoomOf(change) : 0;
            var name = Subject(facts.Title, step, ColourRole.TextPrimary, inset, Middle(Line(step)), Inner(W) - Room(figure) - FamilySpace.S3 - beside - MarkOf(level));
            var left = inset + name;
            if (level.Mark)
            {
                _stale = new GraphBox(left + FamilySpace.S2, Middle(FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon);
                left += MarkOf(level);
            }

            PutChange(change, left + Gap(step), Middle(Line(step)));
            return Done(StockForm.Strip);
        }

        /// <summary>
        /// [S-21127] A rate in a line too short for the caption's type: both currencies on one line in a smaller type, else on two lines where the card
        /// has the height, else the figure alone, as in the least card. Never one currency without the other, and never a cut code.
        /// </summary>
        private StockPlan Both(double inset)
        {
            // The insets grow at 100 wide: a card under it says no more than that one.
            var room = Math.Min(W - (2 * inset), W < Of(100) ? Of(100) - (2 * Side()) : double.PositiveInfinity);
            var mark = IsStale ? MarkRoom : 0;
            foreach (var size in new[] { FamilyType.Caption.FontSize, ScaleFloor.Text })
            {
                var step = FamilyType.Caption with { FontSize = size };
                var figure = Rounded(step with { SemiBold = true }, step);
                var name = Wide(facts.Title, step);
                if (name + mark + FamilySpace.S2 + Room(figure) <= room)
                {
                    Name(facts.Title, step, ColourRole.TextPrimary, inset, Middle(Caption), name);
                    End(figure, inset, Middle(Caption));
                    if (IsStale)
                    {
                        Mark(inset + name + FamilySpace.S1, Middle(Caption), Caption);
                    }

                    return Done(StockForm.Strip);
                }

                if (H >= 2 * Caption && Math.Max(name + mark, Room(figure)) <= W - (2 * inset))
                {
                    Name(facts.Title, step, Second, inset, Middle(2 * Caption), name);
                    Put(figure, inset, Middle(2 * Caption) + Caption);
                    if (IsStale)
                    {
                        Mark(inset + name + FamilySpace.S1, Middle(2 * Caption), Caption);
                    }

                    return Done(StockForm.Strip);
                }
            }

            return Figure();
        }

        /// <summary>Between the name and the change on one line.</summary>
        private static double Gap(TypeStep step) => step.FontSize < FamilyType.Body.FontSize ? FamilySpace.S2 : FamilySpace.S3;

        /// <summary>Three lines at a small inset: the middle of a low card, the top of a tall one with the graph at its foot.</summary>
        public StockPlan Narrow()
        {
            // A little under 100: a card 100 high keeps its graph at a widget scale of 1.05.
            var tall = H >= Of(95);
            var side = Side(W < Of(100) ? FamilySpace.S2 : FamilySpace.Inset);
            StockWords[] last = facts.Third.Length > 0 ? Say(facts.Third, FamilyType.Caption, facts.ThirdRole, facts.Third == facts.Tight ? facts.TightHeld : null) : Rounded(CaptionStrong);
            var marks = Marks(last);
            if (marks && RoomOf(last) + MarkRoom > W - (2 * side))
            {
                side = Side(FamilySpace.S1); // the glyph before the wider inset
            }

            var room = W - (2 * side);
            StockWords[][] worths = [Headline(FamilyType.BodyStrong, null), Rounded(FamilyType.BodyStrong), Rounded(CaptionStrong)];
            var worth = First(room, worths) ?? Smallest(worths[^1], room);
            StockWords[]? third = Say(facts.Third, FamilyType.Caption, marks || facts.Third == facts.Unit ? facts.ThirdRole : Dim(facts.ThirdRole), facts.Third == facts.Tight ? facts.TightHeld : null);
            var pad = facts.Third == facts.Tight ? Pad : 0;
            third = third.Length > 0 ? First(room - (2 * pad), [third]) ?? Smallest(third, room - (2 * pad)) : null;
            var block = Caption + Body + Tall(third);
            var y = tall ? FamilySpace.Inset : Middle(block);
            Subject(facts.Title, FamilyType.Caption, Second, side, y, room);
            Put(worth, side, y + Caption);
            if (pad > 0)
            {
                PutChange(third, side, y + Caption + Body);
            }
            else
            {
                Put(third, side, y + Caption + Body);
            }

            if (marks)
            {
                Mark(side + Wide(third ?? worth) + (2 * pad) + FamilySpace.S1, third is null ? y + Caption : y + Caption + Body, third is null ? Body : Caption);
            }

            if (tall)
            {
                Foot(FamilySpace.Inset + Caption + Body + Caption + FamilySpace.S3, 60);
            }

            return Done(StockForm.Narrow);
        }

        /// <summary>The graph alone at the card's foot, edge to edge, no higher than <paramref name="most"/>.</summary>
        private void Foot(double top, double most)
        {
            var height = Math.Floor(Math.Min(H - top, Of(most)));
            if (height >= FamilySpace.S4)
            {
                _trend = Trend(new GraphBox(0, H - height, W, height), new Look(Wash: true));
            }
        }

        /// <summary>
        /// Two lines about the middle, the headline at the end and the change under it; null where the name, the whole headline and the change have no
        /// room so: three lines do. Once all of the change stands what is held joins under the name, then the graph between, then the company where the graph
        /// keeps all its width beside it.
        /// </summary>
        public StockPlan? Row()
        {
            var side = Side();
            var room = W - (2 * side);
            var index = Highest(l => l.Figure >= Amount.Exact
                && NameNeeds(facts.Title, FamilyType.Body) + MarkOf(l) + FamilySpace.S3 + Room(FigureOf(l, FamilyType.Body)) <= room
                && RoomOf(ChangeOf(l, FamilyType.Caption)) <= room);
            if (index < 0)
            {
                return null;
            }

            var level = _levels[index];
            var (figure, change) = (FigureOf(level, FamilyType.Body), ChangeOf(level, FamilyType.Caption));
            var top = Middle(Body + Caption);
            var whole = index == _levels.Count - 1;
            var end = Math.Max(Room(figure), RoomOf(change));
            var most = room - MarkOf(level) - FamilySpace.S3 - Room(figure);
            var title = Math.Min(Wide(facts.Title, Fit(facts.Title, FamilyType.Body, most)), most);

            // The graph's room between what stands at both ends, with words this wide under the name.
            double Free(double words) => room - end - FamilySpace.S3 - FamilySpace.S3 - Math.Max(title + MarkOf(level), words);
            double Between(double words) => Math.Floor(Math.Min(Of(120), Free(words)));
            StockWords[] left = [];
            if (whole && facts.Detail.Length > 0)
            {
                left = Room(Detail) + FamilySpace.S3 + RoomOf(change) <= room ? Detail : [];
            }
            else if (whole && (facts.History.Draws ? Free(Wide(facts.Name, FamilyType.Caption)) >= Of(120) : Wide(facts.Name, FamilyType.Caption) + FamilySpace.S6 + end <= room))
            {
                left = Say(facts.Name, FamilyType.Caption, Second);
            }

            // Alone, the name stands on the middle, or beside the headline where the change is too long to stand next to it.
            var y = left.Length > 0 || title + MarkOf(level) + FamilySpace.S3 + end > room ? top : Middle(Body);
            Subject(facts.Title, FamilyType.Body, ColourRole.TextPrimary, side, y, most);
            _stale = level.Mark ? new GraphBox(side + title + FamilySpace.S2, y + CardForms.Middle(Body, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon) : null;
            Put(left, side, top + Body);
            End(figure, side, change.Length == 0 ? Middle(Tall(figure)) : top + Body - Tall(figure));
            EndChange(change, side, top + Body);
            var between = Between(Room(left));
            if (whole && (facts.Detail.Length == 0 || left.Length > 0) && facts.History.Draws && between >= FamilyShape.IconLarge)
            {
                _trend = Trend(new GraphBox(W - side - end - FamilySpace.S3 - between, Middle(FamilyShape.Row1), between, FamilyShape.Row1), new Look());
            }

            return Done(StockForm.Row);
        }

        /// <summary>One more fact beside the headline or the change: how many at which price, a rate the other way round.</summary>
        private StockWords[] Detail => Say(facts.Detail, FamilyType.Caption, Second, held: facts.DetailHeld);

        /// <summary>The name small over the headline, the change, the graph at the foot.</summary>
        public StockPlan Compact()
        {
            var side = Side();
            var room = W - (2 * side);
            var wide = W >= Least.Width;
            var y = FamilySpace.Inset;
            var first = room;
            if (IsStale)
            {
                _stale = new GraphBox(W - side - FamilyShape.Icon, y + CardForms.Middle(Caption, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon);
                first -= FamilyShape.Icon + FamilySpace.S2;
            }

            // [S-21127] A pair with no room for both names over the headline has its other currency after it.
            var heading = facts.Pair && Wide(facts.Heading, FamilyType.Caption) > first ? facts.Title : facts.Heading;

            // The price beside a worth stands after the whole name; without shares the company stands there, cut before it is left out.
            var beside = wide ? first - FamilySpace.S3 - Wide(heading, FamilyType.Caption) : 0;
            var taken = 0.0;
            if (facts.Detail.Length > 0 && wide && Room(Detail) <= beside)
            {
                taken = Room(Detail) + FamilySpace.S3;
                Put(Detail, side + first - Wide(Detail), y);
            }
            else if (facts.Detail.Length == 0 && facts.Name.Length > 0 && beside >= Known(facts.Name, FamilyType.Caption))
            {
                var company = Math.Min(Wide(facts.Name, FamilyType.Caption), beside);
                taken = company + FamilySpace.S3;
                Name(facts.Name, FamilyType.Caption, Second, side + first - company, y, company);
            }

            Subject(heading, FamilyType.Caption, Second, side, y, first - taken);
            y += Caption;
            StockWords[][] figures = [.. Figures(FamilyType.Title)];
            var figure = heading == facts.Heading ? First(room, figures) ?? Rounded(CaptionStrong)
                : First(room, [.. figures.Where(f => f.Length > 1), Headline(FamilyType.BodyStrong, FamilyType.Caption), Rounded(CaptionStrong, FamilyType.Caption)]) ?? Smallest(Rounded(CaptionStrong), room);
            Put(figure, side, y + CardForms.Middle(Line(FamilyType.Title), Tall(figure)));
            y += Line(FamilyType.Title);
            PutChange(First(room - (2 * Pad), Changes(FamilyType.Caption)), side, y);
            Foot(y + Caption, 120);
            return Done(StockForm.Compact);
        }

        // ---- the panel ---------------------------------------------------------------------------------

        /// <summary>
        /// [S-21120] The headline with one more fact at its end (what is held at which price, else [S-21129] the company), the change, then the
        /// graph to the card's foot; from 190 high its highest and
        /// lowest, from 280 what the change counts from and the times; [S-21122] the facts where the room is: under the headline of
        /// a tall card, at the end of a wide one, under the headline beside the graph in a wide and low one.
        /// </summary>
        public StockPlan Panel()
        {
            // As high as the card with its bar: hidden, the body only moves up by it.
            var card = H + CardForms.Row;
            var side = Side();
            var wide = W >= Of(560);
            var big = card >= Of(280);
            var column = Of(240);
            IReadOnlyList<StockFact> all = [.. facts.Others, .. facts.Facts];

            // In a wide card the graph stands where it is larger: beside the words' column, or under the headline and the rows from edge to edge.
            var listed = Math.Min(Math.Min(5, all.Count), (int)Math.Floor((H - FamilySpace.S1 - FamilySpace.S2 - LeastGraph) / CardForms.Row));
            var under = FamilySpace.S1 + Math.Max(listed * CardForms.Row, Line(FamilyType.Big28) + Body + FamilySpace.S1 + Caption) + FamilySpace.S2;
            var beside = wide && (card < Of(260) || W * (H - under) < (W - side - column - FamilySpace.S6) * (H - FamilySpace.S1));
            var text = beside ? column : wide && all.Count > 0 ? W - (2 * side) - column - FamilySpace.S6 : W - (2 * side);

            // The fact stands whole at the headline's end, else on a line of its own under the change. In a card under 240 high, too low for that line
            // under the large headline, a long company is cut at the headline's end; only where there is no room for that either (and for what is
            // held, whose figures are never cut) the headline is smaller over the line.
            StockWords[] more = facts.Detail.Length > 0 ? Detail : Say(facts.Name, FamilyType.Caption, Second);

            // With the bar hidden the glyph of an old answer ends the headline's line.
            var hidden = box.Hidden && IsStale;
            var first = text - (hidden ? FamilyShape.Icon + FamilySpace.S2 : 0);
            StockWords[] Large(TypeStep step) => First(first, Figures(step)) ?? Rounded(CaptionStrong);

            // Rows at the card's end leave no end of the headline's own: the fact beside theirs would read as one of them.
            bool Beside(StockWords[] headline) => more.Length > 0 && (!wide || beside || all.Count == 0) && Room(headline) + FamilySpace.S3 + Room(more) <= first;
            var (type, figure) = (FamilyType.Big28, Large(FamilyType.Big28));
            var aside = Beside(figure);
            var low = !wide && card < Of(240) && more.Length > 0 && !aside;
            var rest = Math.Floor(first - Room(figure) - FamilySpace.S3);
            var cut = low && facts.Detail.Length == 0 && rest >= Known(facts.Name, FamilyType.Caption);
            if (low && !cut)
            {
                (type, figure) = (FamilyType.Title, Large(FamilyType.Title));
            }

            var y = FamilySpace.S1;
            var headline = y + Line(type) - Tall(figure);
            Put(figure, side, headline);
            var level = headline + Baseline(figure.MaxBy(f => f.Step.FontSize).Step) - Baseline(FamilyType.Caption);
            if (aside)
            {
                Put(more, side + first - Wide(more), level);
            }
            else if (cut)
            {
                Name(facts.Name, FamilyType.Caption, Second, side + first - rest, level, rest);
            }

            if (hidden)
            {
                Mark(side + first + FamilySpace.S2, level, Caption);
            }

            y += Line(type);

            // The change goes to the smaller type before it leaves its money out.
            StockWords[][] changes = [.. Changes(FamilyType.Body), .. Changes(FamilyType.Caption)];
            var change = First(text - (2 * Pad), changes.Where(Whole)) ?? First(text - (2 * Pad), changes);
            PutChange(change, side, y + CardForms.Middle(Body, Tall(change)));
            y += Body;
            if (!aside && !cut && more.Length > 0 && (facts.Detail.Length == 0 || Room(more) <= text))
            {
                y += wide ? FamilySpace.S1 : 0;
                Name(more[0].Text, FamilyType.Caption, Second, side, y, text);
                y += Caption;
            }

            if (!facts.History.Draws)
            {
                return Done(StockForm.Panel);
            }

            var look = new Look(Wash: true, Marks: card >= Of(190), Times: W >= Of(340), Base: big || wide, Ticks: !big && !wide ? 0 : W >= Of(500) ? 5 : 3);
            if (beside)
            {
                // The graph's column starts 24 after the words' column, on every such card alike.
                var x = side + column + FamilySpace.S6;
                y += FamilySpace.S1;
                Ruled(
                    all,
                    (int)Math.Floor((H - y - FamilySpace.S1) / CardForms.Row),
                    1,
                    (_, _) => new GraphBox(side, y, column, 0),
                    _ => new GraphBox(x, FamilySpace.S1, W - x, H - FamilySpace.S1),
                    look with { Marks = true, Base = true, Ticks = 5, Wash = false });
                return Done(StockForm.Panel);
            }

            GraphBox From(double top) => new(0, top, W, Math.Max(0, H - top));
            if (wide)
            {
                Ruled(
                    all,
                    Math.Min(5, (int)Math.Floor((H - FamilySpace.S1 - FamilySpace.S2 - LeastGraph) / CardForms.Row)),
                    1,
                    (_, _) => new GraphBox(W - side - column, FamilySpace.S1, column, 0),
                    rows => From(Math.Max(y, FamilySpace.S1 + (rows * CardForms.Row)) + FamilySpace.S2),
                    look);
                return Done(StockForm.Panel);
            }

            // A tall card: a rate's other currencies from 280 high, two beside each other from 340 wide once every fact stands in half the width; the rest from 340 high.
            var half = Math.Floor((W - (2 * side) - FamilySpace.S6) / 2);
            IReadOnlyList<StockFact> every = facts.History.BaseFact is { } counted ? [.. all, counted] : all;
            var columns = facts.Others.Count > 0 && W >= Of(340) && every.All(f => Needs(f) <= half) ? 2 : 1;
            var width = columns == 2 ? half : W - (2 * side);
            Ruled(
                card >= Of(340) ? all : big ? facts.Others : [],
                (int)Math.Floor((H - y - FamilySpace.S1 - FamilySpace.S2 - LeastGraph) / CardForms.Row) * columns,
                columns,
                (c, _) => new GraphBox(side + (c * (width + FamilySpace.S6)), y + FamilySpace.S1, width, 0),
                rows => From(rows > 0 ? y + FamilySpace.S1 + (((rows + columns - 1) / columns) * CardForms.Row) + FamilySpace.S2 : y + FamilySpace.S1),
                look);
            return Done(StockForm.Panel);
        }

        /// <summary>
        /// [S-21122] The facts and the graph together: as many of <paramref name="listed"/> as have room, in <paramref name="columns"/>
        /// filled one after the other, their words where <paramref name="place"/> says; what the change counts from comes first
        /// among them where the graph has no free place for its words, never in another's place.
        /// </summary>
        private void Ruled(IReadOnlyList<StockFact> listed, int most, int columns, Func<int, int, GraphBox> place, Func<int, GraphBox> graph, Look look)
        {
            // A row is said whole or not at all: its shortest name beside its shortest value.
            var room = place(0, 1).Width;
            bool Stands(StockFact f) => Needs(f) <= room;
            listed = [.. listed.Where(Stands)];
            IReadOnlyList<StockFact> rows = [.. listed.Take(Math.Max(0, most))];
            _trend = Trend(graph(rows.Count), look);
            if (look.Base && rows.Count > 0 && rows.Count < most && facts.History.BaseFact is { } from && Stands(from) && _trend?.Labels.Any(l => l.Text.StartsWith(from.Name, StringComparison.Ordinal)) == false)
            {
                rows = [from, .. rows];
                _trend = Trend(graph(rows.Count), look);
            }

            var deep = (rows.Count + columns - 1) / columns;
            for (var c = 0; c * deep < rows.Count; c++)
            {
                IReadOnlyList<StockFact> part = [.. rows.Skip(c * deep).Take(deep)];
                var words = place(c, part.Count);
                _rows.Add(new StockRows(new GraphBox(words.X - Side(), words.Y, words.Width + (2 * Side()), part.Count * CardForms.Row), part));
            }
        }

        /// <summary>The least room a fact has whole: its shortest name and its shortest value at its widest ([S-21125]).</summary>
        private double Needs(StockFact fact)
            => Wide(fact.Brief.Length > 0 ? fact.Brief : fact.Name, FamilyType.Body) + FamilySpace.S3
                + Math.Max(Wide(fact.BriefValue.Length > 0 ? fact.BriefValue : fact.Value, FamilyType.Body), Wide(fact.Held, FamilyType.Body));

        // ---- the graph ---------------------------------------------------------------------------------

        /// <summary>[S-21121] The graph in <paramref name="at"/>, its words measured and placed where the shared chart draws their values.</summary>
        private StockTrend? Trend(GraphBox at, Look look)
        {
            var history = facts.History;
            if (!history.Draws || at.Width < 1 || at.Height < 1)
            {
                return null;
            }

            var (w, h, side) = (at.Width, at.Height, Side());
            var values = history.Values;
            var candles = history.Periods is { Count: > 0 };
            var ticks = look.Ticks >= 5 ? history.Many : look.Ticks > 0 ? history.Few : [];
            var line = Caption + FamilySpace.S1;
            var foot = ticks.Count > 0 ? line : 0;
            var under = foot + (look.Marks ? line : 0);
            var model = new ChartModel
            {
                Type = candles ? ChartType.Candles : look.Wash ? ChartType.Area : ChartType.Line,
                Series = [.. values.Select((v, i) => new ChartSample(i * w / (values.Count - 1), v))],
                Ohlc = history.Periods,
                Rise = ColourRole.Gain,
                Low = Math.Min(values.Min(), history.Low?.Value ?? double.PositiveInfinity),
                High = Math.Max(values.Max(), history.High?.Value ?? double.NegativeInfinity),
                Over = look.Marks ? line : FamilySpace.S1,

                // The chart's own foot is its inset and the least gap, then what stands under the line.
                Under = Math.Max(0, under - FamilySpace.Inset - FamilySpace.S1),
            };
            var frame = ChartPlot.Frame(model, w, h);
            double Y(double value) => frame.LineTop + ChartRules.Y(model.Fraction(value), frame.Band);
            double X(double index) => index * w / (values.Count - 1);

            var (labels, dots) = (new List<StockLine>(), new List<GraphBox>());
            void Label(string text, double x, double y, ColourRole role) => labels.Add(new StockLine(new GraphBox(x, y, Wide(text, FamilyType.Caption), Caption), Say(text, FamilyType.Caption, role)));
            double Centred(double middle, double width) => Math.Round(Math.Clamp(middle - (width / 2), side, Math.Max(side, w - side - width)));

            if (look.Marks)
            {
                foreach (var (mark, high) in new[] { (history.High, true), (history.Low, false) })
                {
                    if (mark is null)
                    {
                        continue;
                    }

                    var (x, y) = (candles ? CandleAt(model, w, mark.Value, high) : X(mark.Index), Y(mark.Value));
                    var text = look.Times && Wide(mark.Timed, FamilyType.Caption) <= w - (2 * side) ? mark.Timed : mark.Text;
                    if (Wide(text, FamilyType.Caption) is var wide && wide <= w - (2 * side))
                    {
                        Label(text, Centred(x, wide), Math.Round(high ? y - line : y + FamilySpace.S1), Second);
                    }

                    if (!candles)
                    {
                        const double Dot = FamilyShape.Track + FamilyShape.Stroke;
                        dots.Add(new GraphBox(Math.Clamp(x - (Dot / 2), 0, w - Dot), y - (Dot / 2), Dot, Dot));
                    }
                }
            }

            double? from = look.Base && history.Base is { } b ? Y(b) : null;
            if (from is { } level && history.BaseFact is { } fact)
            {
                Based($"{fact.Name} {fact.Value}", level);
            }

            var last = double.NegativeInfinity;
            foreach (var tick in ticks)
            {
                var wide = Wide(tick.Text, FamilyType.Caption);
                var x = Centred(X(tick.At), wide);
                if (x >= last + FamilySpace.S3)
                {
                    Label(tick.Text, x, h - line, ColourRole.TextTertiary);
                    last = x + wide;
                }
            }

            return new StockTrend(at, model, facts.Trend, labels, dots, from);

            // [S-21124] The dashed line's words on the first free place: at the end over it, at the end under it, at the start over
            // it, at the start under it; free is where no other words and no part of the line or the candles are.
            void Based(string text, double at)
            {
                var wide = Wide(text, FamilyType.Caption);
                foreach (var (x, top) in new[] { (w - side - wide, at - Caption - 3), (w - side - wide, at + 3), (side, at - Caption - 3), (side, at + 3) })
                {
                    var y = Math.Round(top);
                    if (x >= side && y > 0 && y + Caption <= h - foot
                        && !labels.Any(l => x < l.Box.X + l.Box.Width + FamilySpace.S1 && x + wide > l.Box.X - FamilySpace.S1 && y < l.Box.Y + Caption && y + Caption > l.Box.Y)
                        && !Crossed(x - 6, x + wide + 6, y - 2, y + Caption + 2))
                    {
                        Label(text, x, y, Second);
                        return;
                    }
                }
            }

            bool Crossed(double left, double right, double top, double bottom)
            {
                if (candles)
                {
                    var (cell, drawn) = ChartPlot.Periods(model, w);
                    return drawn.Any(c => c.X + (cell / 2) > left && c.X - (cell / 2) < right && Y(c.Candle.High) < bottom && Y(c.Candle.Low) > top);
                }

                for (var i = 1; i < values.Count; i++)
                {
                    var (x0, x1, y0, y1) = (X(i - 1), X(i), Y(values[i - 1]), Y(values[i]));
                    if (x1 <= left || x0 >= right)
                    {
                        continue;
                    }

                    // The part of the segment between the two sides.
                    var a = y0 + ((y1 - y0) * (Math.Max(left, x0) - x0) / (x1 - x0));
                    var z = y0 + ((y1 - y0) * (Math.Min(right, x1) - x0) / (x1 - x0));
                    if (Math.Min(a, z) < bottom && Math.Max(a, z) > top)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>Where the candle that holds the highest or the lowest is drawn.</summary>
        private static double CandleAt(ChartModel model, double width, double value, bool high)
        {
            var (_, drawn) = ChartPlot.Periods(model, width);
            foreach (var (x, candle) in drawn)
            {
                if ((high ? candle.High : candle.Low) == value)
                {
                    return x;
                }
            }

            return width / 2;
        }
    }
}
