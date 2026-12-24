using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Meetings;

/// <summary>
/// [S-21900] A way to say something, and the widest it gets while its figures run (<paramref name="Held"/>): what stands beside it is judged by
/// that, so no part of the card comes and goes with the minutes.
/// </summary>
public readonly record struct Held(string Text, string Widest)
{
    public Held(string text)
        : this(text, text)
    {
    }
}

/// <summary>[S-21900] What a Meeting's card has to say, in words already: what <see cref="MeetingCard"/> arranges.</summary>
/// <param name="When">How long until it ("In 18m"), or that it runs ("Now"): the card's figure.</param>
/// <param name="Name">Its subject.</param>
public sealed record MeetingSaid(Held When, string Name)
{
    /// <summary>How long until it in one small line, the longest way first ("in 18m", "18m", "18′"); the figure is what is read.</summary>
    public IReadOnlyList<FactValue> Short { get; init; } = [];

    /// <summary>The widest of each of <see cref="Short"/>.</summary>
    public IReadOnlyList<string> ShortHeld { get; init; } = [];

    /// <summary>When it starts, over <see cref="Short"/> in the small square ("11:00"; "Now" under way).</summary>
    public string Start { get; init; } = string.Empty;

    /// <summary>Its time, the longest way first ("11:00–11:45", "11:00").</summary>
    public IReadOnlyList<Held> Spans { get; init; } = [];

    /// <summary>Where it is, the longest way first ("Room 4.12 · Microsoft Teams", "Room 4.12"); empty: nowhere, or left out.</summary>
    public IReadOnlyList<string> Places { get; init; } = [];

    /// <summary>The name of <see cref="Places"/>' row.</summary>
    public string Where { get; init; } = string.Empty;

    /// <summary>Who with; null: nobody named, or left out.</summary>
    public FactRow? Who { get; init; }

    /// <summary>What comes after it, said while the meetings after it are not on the card.</summary>
    public FactRow? After { get; init; }

    /// <summary>What <see cref="After"/> says beside those meetings: the free time alone; null: nothing they do not say.</summary>
    public FactRow? Free { get; init; }

    /// <summary>What a card of two halves says of today under the track.</summary>
    public IReadOnlyList<FactRow> Days { get; init; } = [];

    /// <summary>Join's width and height; none without a link, and the texts take its room.</summary>
    public (double Width, double Height) Join { get; init; }

    /// <summary>The day track's height with its axis; 0: no track.</summary>
    public double Track { get; init; }

    /// <summary>How far one under way has run, 0..1; null while it has not begun.</summary>
    public double? Run { get; init; }

    /// <summary>The lines of the meetings after it: whether each is a meeting, or a later day's heading.</summary>
    public IReadOnlyList<bool> Then { get; init; } = [];

    /// <summary>Whether the last sync failed over what is shown.</summary>
    public bool Stale { get; init; }

    /// <summary>[S-21913] The first answer is still out: the word that says so; null: there is a meeting.</summary>
    public string? Waiting { get; init; }
}

/// <summary>[S-21900] A text and where it stands; an empty box is not drawn.</summary>
/// <param name="Lines">The most lines it may take; the last ends in an ellipsis.</param>
/// <param name="Middle">Centred in its box.</param>
public readonly record struct MeetingText(string Text, TypeStep Step, GraphBox Box, int Lines = 1, bool Middle = false)
{
    public bool Shown => Box.Width > 0;
}

/// <summary>[S-21900] The arrangement of a Meeting's card in one box: what is not in it has an empty box.</summary>
public sealed record MeetingPlan
{
    /// <summary>The card's figure, or in the small square its start.</summary>
    public MeetingText When { get; init; }

    /// <summary>[S-21901] The figure alone is how long is left, which only the accent tells from how long until.</summary>
    public bool Left { get; init; }

    /// <summary>One small line in the middle (alone, or under the start): which of <see cref="MeetingSaid.Short"/>; -1: none.</summary>
    public int Short { get; init; } = -1;

    public GraphBox ShortBox { get; init; }

    /// <summary>[S-21901] The meeting's glyph, in a card too small for any of its words.</summary>
    public GraphBox Icon { get; init; }

    /// <summary>Its time, with the place behind it where no other line says that.</summary>
    public MeetingText Span { get; init; }

    public MeetingText Name { get; init; }

    /// <summary>The place in a line of its own; with no meeting the quiet line.</summary>
    public MeetingText Place { get; init; }

    /// <summary>Who with, and what comes after, each in a line of a narrow card.</summary>
    public MeetingText Who { get; init; }

    public MeetingText After { get; init; }

    public GraphBox Join { get; init; }

    public GraphBox Run { get; init; }

    /// <summary>The rows of facts, from edge to edge of their column: they keep their own sides.</summary>
    public GraphBox FactsBox { get; init; }

    public IReadOnlyList<FactRow> Facts { get; init; } = [];

    public GraphBox Track { get; init; }

    public GraphBox DaysBox { get; init; }

    public IReadOnlyList<FactRow> Days { get; init; } = [];

    /// <summary>The meetings after it, from edge to edge of their column, and how many of their lines stand there.</summary>
    public GraphBox Then { get; init; }

    public int ThenLines { get; init; }

    /// <summary>Whether their heading stands over them.</summary>
    public bool ThenHead { get; init; }

    public GraphBox Stale { get; init; }

    /// <summary>The meeting itself: what lights under the pointer and opens on a click; the rest of the card opens nothing.</summary>
    public GraphBox Item { get; init; }

    /// <summary>Every box that is drawn, <see cref="Item"/> (the ground under them) left out.</summary>
    public IEnumerable<GraphBox> Boxes
        => new[] { When.Box, ShortBox, Icon, Span.Box, Name.Box, Place.Box, Who.Box, After.Box, Join, Run, FactsBox, Track, DaysBox, Then, Stale }.Where(b => b.Width > 0);
}

/// <summary>
/// [S-21900] The Meeting's arrangement by its box: how long until it first, then its time, its name, its place, Join, who with, what comes after,
/// the day, the meetings that follow, always in that order. A card is one column (<see cref="Column"/>), from the width where the figure, the time
/// and Join stand on one line the wide one (<see cref="Wide"/>), low the two lines of a list's item (<see cref="Card.Two"/>), and in two halves where
/// each holds what one column did. Each part has the height it
/// comes at (<see cref="Needs"/>), and a narrower card never has one before a wider card of its height: so a larger card only ever says more. What
/// decides is the box and the widest a figure gets, never today's minutes nor the length of the name. Pure: the widths of texts are asked of <c>wide</c>.
/// </summary>
public static class MeetingCard
{
    /// <summary>What stands between the figure and its time or name on one line.</summary>
    private const double Apart = 10;

    /// <summary>The least of a name worth standing beside the figure.</summary>
    private const double NameLeast = 40;

    /// <summary>The room kept clear under the last part.</summary>
    private const double Clear = FamilySpace.S1;

    /// <summary>[S-21910] What the stale mark takes on the first line: behind the name where that leads it, else behind its last text.</summary>
    private const double Mark = FamilyShape.Icon + FamilySpace.S1;

    /// <summary>Caption at 600: the figure of a line under 30 high.</summary>
    public static TypeStep CaptionStrong => FamilyType.Caption with { SemiBold = true };

    private static double Body => CardForms.Of(FamilyType.BodyLine);

    private static double Caption => CardForms.Of(FamilyType.CaptionLine);

    private static double Title => CardForms.Of(FamilyType.TitleLine);

    /// <summary>The height of a meeting after it: the list's row of three lines, which says the same in every width.</summary>
    private static double Row => EventRowLayout.Regular;

    /// <summary>The height from which a card of two lines has Join.</summary>
    private static double Natural => CardForms.Of(60);

    /// <summary>The height from which two halves stand: the wide card's first parts at the left, one meeting under its heading at the right.</summary>
    private static double HalvesFrom => CardForms.Of(96);

    public static MeetingPlan For(double width, double height, MeetingSaid said, Func<string, TypeStep, double> wide, bool bare = false)
    {
        ArgumentNullException.ThrowIfNull(said);
        ArgumentNullException.ThrowIfNull(wide);
        var side = CardForms.Side(bare);
        if (said.Waiting is { } sentence)
        {
            return Quiet(width, height, sentence, wide, width < CardForms.Narrow ? Math.Min(side, FamilySpace.S1) : side);
        }

        var all = new GraphBox(0, 0, width, height);
        if (width < CardForms.Narrow)
        {
            return Small(width, height, said, wide) with { Item = all };
        }

        var card = new Card(said, wide, side);
        if (height < Body + Caption)
        {
            return card.Line(width, height) with { Item = all };
        }

        return width < card.WideFrom ? card.Column(width, height) : height < card.TwoTo ? card.Two(width, height) with { Item = all } : card.Wide(width, height);
    }

    /// <summary>[S-21913] The first answer is still out: its word, quietly, on as many lines as the card holds.</summary>
    private static MeetingPlan Quiet(double width, double height, string sentence, Func<string, TypeStep, double> wide, double side)
    {
        var room = width - (2 * side);
        var line = Math.Min(height, Caption);
        var lines = Folds(sentence, FamilyType.Caption, wide, room, 4);
        return lines > Math.Clamp((int)Math.Floor(height / line), 1, 3) || sentence.Split(' ').Any(word => wide(word, FamilyType.Caption) > room)
            ? Glyph(width, height)
            : new MeetingPlan { Place = new(sentence, FamilyType.Caption, new GraphBox(side, CardForms.Middle(height, lines * line), room, lines * line), lines, Middle: true) };
    }

    private static MeetingPlan Glyph(double width, double height)
    {
        var icon = Math.Min(FamilyShape.Icon, Math.Min(width, height));
        return new MeetingPlan { Icon = new GraphBox(CardForms.Middle(width, icon), CardForms.Middle(height, icon), icon, icon) };
    }

    /// <summary>[S-21901] Under 100 wide: how long until it in the middle, its start over that where both stand whole; not even that: the meeting's glyph, never a word cut.</summary>
    private static MeetingPlan Small(double width, double height, MeetingSaid said, Func<string, TypeStep, double> wide)
    {
        // In the least box the words stand inside the card's line and no more: "18′" is whole there.
        var inset = width < CardForms.Of(30) ? FamilyShape.Hairline : Math.Min(FamilySpace.S1, FamilySpace.CentredInsetAt(width));
        var room = width - (2 * inset);
        int Way(double most) => Enumerable.Range(0, said.Short.Count).FirstOrDefault(i => wide(said.ShortHeld[i], CaptionStrong) <= most, -1);

        // The stale mark takes its room from the words, a shorter way before none; it is missing only where the shortest leaves it none.
        var beside = said.Stale ? Way(room - Mark) : -1;
        var mark = beside >= 0 ? Mark : 0;
        var at = beside >= 0 ? beside : Way(room);
        if (at < 0)
        {
            return Glyph(width, height);
        }

        // A line with the mark behind its words, both in the middle.
        (GraphBox Words, GraphBox Stale) Marked(string text, TypeStep step, double top, double line)
        {
            var words = Math.Min(room - mark, Math.Ceiling(wide(text, step)));
            var left = CardForms.Middle(width, words + mark);
            return (new GraphBox(left, top, words, line), new GraphBox(left + words + FamilySpace.S1, top + CardForms.Middle(line, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon));
        }

        if (height >= Body + Caption + (2 * FamilySpace.LeastInset) && wide(said.Start, FamilyType.BodyStrong) + mark <= room)
        {
            var top = CardForms.Middle(height, Body + Caption);
            var (start, behind) = mark > 0 ? Marked(said.Start, FamilyType.BodyStrong, top, Body) : (new GraphBox(inset, top, room, Body), default);
            return new MeetingPlan
            {
                Stale = behind,
                When = new(said.Start, FamilyType.BodyStrong, start, Middle: true),
                Short = at,
                ShortBox = new GraphBox(inset, top + Body, room, Caption),
            };
        }

        var line = Math.Min(Caption, height);
        var middle = CardForms.Middle(height, line);
        var (box, stale) = mark > 0 ? Marked(said.Short[at].Text, CaptionStrong, middle, line) : (new GraphBox(inset, middle, room, line), default);
        return new MeetingPlan { Short = at, ShortBox = box, Stale = stale };
    }

    /// <summary>[S-21906] The heights a form has its parts from, and where the meetings after it begin in it.</summary>
    private readonly record struct Needs(double Place, double Second, double Join, double Who, double After, double Track, double Then)
    {
        /// <summary>The later of both for each part.</summary>
        public Needs Beside(Needs other) => new(
            Math.Max(Place, other.Place),
            Math.Max(Second, other.Second),
            Math.Max(Join, other.Join),
            Math.Max(Who, other.Who),
            Math.Max(After, other.After),
            Math.Max(Track, other.Track),
            Math.Max(Then, other.Then));
    }

    /// <summary>What is said and how wide it is, and the forms of a card from 100 wide that follow from it.</summary>
    private sealed class Card
    {
        private readonly MeetingSaid _said;
        private readonly Func<string, TypeStep, double> _wide;
        private readonly double _side;

        /// <summary>Join and what stands before it; the stale mark's room at least.</summary>
        private readonly double _join;

        /// <summary>What the stale mark takes on this card; 0: none.</summary>
        private readonly double _mark;

        /// <summary>The widest its longest time gets.</summary>
        private readonly double _span;

        private readonly double _run;

        /// <summary>What a name takes on the stronger step to count as kept.</summary>
        private readonly double _held;

        /// <summary>The least width of the left half: the wide card with its whole figure, which one column had by then.</summary>
        private readonly double _half;

        /// <summary>The least width of the right half: a row with all its parts, the place in a column of its own, as one column had by then.</summary>
        private readonly double _rows;

        public Card(MeetingSaid said, Func<string, TypeStep, double> wide, double side)
        {
            (_said, _wide, _side) = (said, wide, side);
            _join = said.Join.Width > 0 ? said.Join.Width + FamilySpace.S2 : 0;
            _mark = said.Stale ? Mark : 0;
            _span = said.Spans.Count == 0 ? 0 : Math.Ceiling(wide(said.Spans[0].Widest, FamilyType.Caption));
            _run = said.Run is null ? 0 : CardForms.Of(8);

            // The wide card where its whole figure stands beside the time, and no later than the natural width where a shorter one does.
            var needs = Figures.Select(f => Math.Ceiling(wide(f.Way.Widest, f.Step)) + Apart + _span + Math.Max(_join, Mark) + (2 * side)).ToList();

            // And a held name stands beside Join, and in the card of two lines beside one of its figures.
            _held = Math.Ceiling(wide(EventRowLayout.HeldName, FamilyType.BodyStrong));
            var named = _held + Math.Max(_join, FamilySpace.ColumnGap + Whens.Take(2).Min(w => Width(w.Widest, FamilyType.BodyStrong))) + (2 * side);
            WideFrom = Math.Max(Math.Max(CardForms.Of(260), Math.Min(named, CardForms.Of(300))), Math.Min(needs[0], Math.Max(CardForms.Of(300), needs.Min())));
            _half = Math.Max(WideFrom, needs[0]);
            // One more than the row asks for: rounded to the display's pixels a box may be drawn narrower than it is planned.
            _rows = EventRowLayout.Arrivals(EventRowLayout.TimeColumn(Strings.Current, wide), wide).Place + 1;
        }

        /// <summary>The width from which the card is the wide one.</summary>
        public double WideFrom { get; }

        /// <summary>The height from which the wide card says the place under the name, and so all that one of two lines does; under it that one stands.</summary>
        public double TwoTo => CardForms.Of(6) + Title + Body + Caption + _run;

        /// <summary>The width from which the card has two halves: the right one holds a row with all its parts.</summary>
        private double SplitFrom => _half + _rows + (_side <= 0 ? 2 * FamilySpace.Inset : 0);

        /// <summary>The ways to say the figure, the one wanted most first; the whole of it small before a shorter one large.</summary>
        private IReadOnlyList<Held> Whens
            => [_said.When, .. _said.Short.Skip(1).Select((v, i) => new Held(v.Text, _said.ShortHeld[i + 1]))];

        private IEnumerable<(Held Way, TypeStep Step)> Figures
            => Whens.Select(w => (w, FamilyType.BodyStrong)).Prepend((_said.When, FamilyType.Title));

        private double Width(string text, TypeStep step) => Math.Ceiling(_wide(text, step));

        /// <summary>The wide card's room for the name beside Join at its narrowest: what a narrower card's name never passes.</summary>
        private double NameRoom => WideFrom - (2 * _side) - _join;

        /// <summary>The place, the longest way first; a way the left half would have no room for is not said in one column either.</summary>
        private IReadOnlyList<string> Places(double room)
        {
            var most = _said.Then.Count > 0 ? Math.Min(room, _half - (2 * _side)) : room;
            var fits = _said.Places.Where(p => _wide(p, FamilyType.Caption) <= most).ToList();
            return fits.Count > 0 ? fits : [.. _said.Places.TakeLast(1)];
        }

        /// <summary>
        /// [S-21901] Under 36 high one line: how long until it, its start, its end where that fits, then the name before them, all judged on the type of a
        /// card 30 high, so that one never says less than one of 20.
        /// </summary>
        public MeetingPlan Line(double width, double height)
        {
            // The stale mark stands behind the last text: the words have the line without it.
            var room = width - (2 * _side) - _mark;
            var tall = height >= CardForms.Row;
            var (strong, plain, line) = tall ? (FamilyType.BodyStrong, FamilyType.Body, Body) : (CaptionStrong, FamilyType.Caption, Math.Min(Caption, height));
            var low = Math.Min(Caption, height);
            double top = CardForms.Middle(height, line), lower = CardForms.Middle(height, low);

            // The time before the longer way to say how long until it; alone under way, how long is left.
            var (span, when) = _said.Spans.SelectMany(s => Whens.Select(w => (Span: s, When: w)))
                .FirstOrDefault(p => Width(p.When.Widest, FamilyType.BodyStrong) + Apart + Width(p.Span.Widest, FamilyType.Caption) <= room);
            if (when.Text is null)
            {
                var alone = _said.Run is null ? Whens : [.. _said.Short.Select((v, i) => new Held(v.Text, _said.ShortHeld[i]))];
                when = alone.FirstOrDefault(w => Width(w.Widest, FamilyType.BodyStrong) <= room, alone[^1]);
            }

            var figure = Width(when.Widest, FamilyType.BodyStrong);
            var plan = new MeetingPlan();
            var said = Math.Min(room, Width(when.Text, strong));
            var icon = Math.Min(FamilyShape.Icon, height);
            GraphBox After(double end) => _said.Stale ? new(_side + end + FamilySpace.S1, CardForms.Middle(height, icon), icon, icon) : default;
            if (span.Text is null)
            {
                return plan with { When = new(when.Text, strong, new GraphBox(_side, top, _said.Stale ? said : room, line)), Left = _said.Run is not null, Stale = After(said) };
            }

            var end = Width(span.Text, FamilyType.Caption);
            var name = room - figure - Apart - FamilySpace.ColumnGap - _span;
            var named = span == _said.Spans[0] && when == Whens[0] && name >= NameLeast;
            plan = plan with { When = new(when.Text, strong, new GraphBox(_side, top, said, line)) };
            if (!named)
            {
                return plan with { Span = new(span.Text, FamilyType.Caption, new GraphBox(_side + said + Apart, lower, end, low)), Stale = After(said + Apart + end) };
            }

            name = width >= WideFrom ? name : Math.Min(name, NameRoom);
            name = tall ? name : Math.Floor(name * FamilyType.CaptionSize / FamilyType.BodySize);
            return plan with
            {
                Name = new(_said.Name, plain, new GraphBox(_side + said + Apart, top, name, line)),
                Span = new(span.Text, FamilyType.Caption, new GraphBox(_side + room - end, lower, end, low)),
                Stale = After(room),
            };
        }

        /// <summary>
        /// [S-21907] Two lines, as a list's item has them: the name with how long until it at the end, under it the time and the place (whole or not
        /// at all), from 60 high Join at that line's end. The figure is the longest way that leaves the name its held measure.
        /// </summary>
        public MeetingPlan Two(double width, double height)
        {
            var room = width - (2 * _side);
            var way = Whens.Take(2).FirstOrDefault(w => Width(w.Widest, FamilyType.BodyStrong) + FamilySpace.ColumnGap + _held <= room, Whens[1]);
            var figure = Width(way.Text, FamilyType.BodyStrong);
            var joins = height >= Natural && _said.Join.Width > 0;
            var second = joins ? _said.Join.Height : Caption;
            var bar = height >= Natural ? _run : 0;
            var top = CardForms.Middle(height - bar, Body + second);
            var under = top + Body + CardForms.Middle(second, Caption);

            // The room for the place is the same with and without Join.
            var spare = room - _join - _span - Width(ScheduleWords.Dot, FamilyType.Caption);
            var place = Places(room).FirstOrDefault(p => Width(p, FamilyType.Caption) <= spare);
            var said = (_said.Spans.Count > 0 ? _said.Spans[0].Text : string.Empty) + (place is null ? string.Empty : ScheduleWords.Dot + place);
            var ends = _side + Math.Min(Width(said, FamilyType.Caption), room - (joins ? _join : 0));

            // The stale mark follows the name, which gives it its room; a DIP to spare, so that rounding cuts no name that stands whole.
            var name = room - Width(way.Widest, FamilyType.BodyStrong) - FamilySpace.ColumnGap;
            name = _said.Stale ? Math.Min(name - Mark, Width(_said.Name, FamilyType.Body) + 1) : name;
            return new MeetingPlan
            {
                Name = new(_said.Name, FamilyType.Body, new GraphBox(_side, top, name, Body)),
                When = new(way.Text, FamilyType.BodyStrong, new GraphBox(width - _side - figure, top, figure, Body)),
                Span = new(said, FamilyType.Caption, new GraphBox(_side, under, ends - _side, Caption)),
                Stale = _said.Stale ? new GraphBox(_side + name + FamilySpace.S1, top + CardForms.Middle(Body, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon) : default,
                Join = joins ? new GraphBox(width - _side - _said.Join.Width, top + Body, _said.Join.Width, _said.Join.Height) : default,
                Run = bar > 0 ? new GraphBox(_side, height - CardForms.Of(7), room, FamilyShape.Track) : default,
            };
        }

        /// <summary>Whether the time stands behind a Body figure in <paramref name="room"/>, and the stale mark behind that.</summary>
        private bool Beside(double room) => Width(_said.When.Widest, FamilyType.BodyStrong) + Apart + _span + Mark <= room;

        /// <summary>Whether the figure stands as a Title in a column: where it is one in the wide card too, and whole with the mark behind it.</summary>
        private bool Titled(double room) => Figure(WideFrom).Step == FamilyType.Title && Width(_said.When.Widest, FamilyType.Title) + Mark <= room;

        /// <summary>Whether what comes after stands whole in the narrowest wide card's row: a column says no longer way.</summary>
        private bool InRow(string text)
            => Width(_said.After!.Name, FamilyType.Caption) + FamilySpace.ColumnGap + Width(text, FamilyType.Body) <= WideFrom - (2 * _side);

        private double PlaceLine => _said.Places.Count > 0 ? Caption : 0;

        private double JoinLine => _said.Join.Width > 0 ? _said.Join.Height + FamilySpace.S1 : 0;

        private double TrackPart => _said.Track > 0 ? Apart + _said.Track : 0;

        /// <summary>The height from which a column's figure is a Title: with every part up to Join under it.</summary>
        private double TitleFrom => CardForms.Of(8) + Title + Caption + (2 * Body) + PlaceLine + JoinLine + Clear;

        /// <summary>[S-21906] The heights of a column's parts, its own alone.</summary>
        private Needs ColumnNeeds(bool beside, bool track)
        {
            var place = Body + (beside ? 0 : Caption) + Body + PlaceLine;
            var who = TitleFrom + (_said.Who is null ? 0 : Caption);
            var after = who + (_said.After is null ? 0 : Caption);
            var day = after + (track ? TrackPart : 0);
            return new Needs(place, place + Body, place + Body + JoinLine, who, after, day, day);
        }

        /// <summary>[S-21906] The heights of the wide card's parts: the place in a line, then in the first of the rows.</summary>
        private Needs WideNeeds()
        {
            var name = CardForms.Of(6) + Title + Body + _run;
            var rows = name + Body + (_said.Places.Count > 0 ? CardForms.Row : 0);
            var who = rows + (_said.Who is null ? 0 : CardForms.Row);
            var after = who + (_said.After is null ? 0 : CardForms.Row);
            var day = after + TrackPart;
            return new Needs(name + PlaceLine, name + Body + PlaceLine, Natural, who + Clear, after + Clear, day + Clear, day);
        }

        /// <summary>How many of the lines after it stand in <paramref name="left"/>, under their heading or, in less, one meeting without it.</summary>
        private int Follow(double left)
            => left < CardForms.Row + Row ? left >= Row && _said.Then.Count > 0 && _said.Then[0] ? 1 : 0 : MeetingWords.Whole(_said.Then, left - CardForms.Row, Row);

        private static bool Headed(double left) => left >= CardForms.Row + Row;

        /// <summary>
        /// [S-21902] [S-21903] One column: the figure and its time, the name, the place, who with, what comes after, Join, the day (from 180 wide) and
        /// the meetings after it.
        /// </summary>
        public MeetingPlan Column(double width, double height)
        {
            var room = width - (2 * _side);
            var beside = Beside(room);
            var daily = width >= EventRowLayout.TimesFrom;
            var needs = ColumnNeeds(beside, daily).Beside(WideNeeds());
            var titled = height >= TitleFrom && Titled(room);
            var step = titled ? FamilyType.Title : FamilyType.BodyStrong;
            var when = titled ? _said.When : Whens.FirstOrDefault(w => Width(w.Widest, step) + _mark <= room, Whens[^1]);
            var plan = new MeetingPlan();

            var y = 0.0;
            var tall = titled ? Title : Body;
            var figure = Math.Min(room - _mark, Width(when.Text, step));
            var ends = _side + figure;
            plan = plan with { When = new(when.Text, step, new GraphBox(_side, 0, figure, tall)) };
            if (beside && !titled)
            {
                var time = Width(_said.Spans[0].Text, FamilyType.Caption);
                plan = plan with { Span = new(_said.Spans[0].Text, FamilyType.Caption, new GraphBox(ends + Apart, CardForms.Of(3), time, Caption)) };
                ends += Apart + time;
                y = Body;
            }
            else if (_said.Spans.Count > 0)
            {
                var span = _said.Spans.FirstOrDefault(s => Width(s.Widest, FamilyType.Caption) <= room, _said.Spans[^1]);
                plan = plan with { Span = new(span.Text, FamilyType.Caption, new GraphBox(_side, tall, room, Caption)) };
                y = tall + Caption;
            }

            // Behind the last text of the first line.
            if (_said.Stale)
            {
                plan = plan with { Stale = new GraphBox(ends + FamilySpace.S1, CardForms.Middle(tall, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon) };
            }

            if (height >= y + Body)
            {
                var second = height >= needs.Second;
                var named = Math.Min(room, NameRoom);
                var lines = second ? Folds(_said.Name, FamilyType.Body, _wide, named, 2) : 1;
                plan = plan with { Name = new(_said.Name, FamilyType.Body, new GraphBox(_side, y, named, lines * Body), lines) };
                y += lines * Body;
            }

            MeetingText Text(string text)
            {
                var line = new MeetingText(text, FamilyType.Caption, new GraphBox(_side, y, room, Caption));
                y += Caption;
                return line;
            }

            if (_said.Places.Count > 0 && height >= needs.Place)
            {
                plan = plan with { Place = Text(Places(room)[0]) };
            }

            if (_said.Who is { } who && height >= needs.Who)
            {
                plan = plan with { Who = Text(who.Values[0].Text) };
            }

            // The meetings after it, never more of them than a wider card of this height has room for.
            var follows = Math.Min(Follow(height - needs.Then), Follow(height - ColumnNeeds(beside, track: true).Then));
            if (height >= needs.After && (follows > 0 ? _said.Free : _said.After)?.Values.FirstOrDefault(v => _wide(v.Text, FamilyType.Caption) <= room && InRow(v.Text)) is { } after)
            {
                plan = plan with { After = Text(after.Text) };
            }

            if (_said.Join.Width > 0 && height >= needs.Join)
            {
                plan = plan with { Join = new GraphBox(_side, y + FamilySpace.S1, _said.Join.Width, _said.Join.Height) };
                y += JoinLine;
            }

            // The block stands 8 under the top, in a card with less room in its middle.
            var down = Math.Clamp(CardForms.Middle(height, y), 0, CardForms.Of(8));
            plan = plan with
            {
                When = Down(plan.When, down),
                Span = Down(plan.Span, down),
                Name = Down(plan.Name, down),
                Place = Down(plan.Place, down),
                Who = Down(plan.Who, down),
                After = Down(plan.After, down),
                Join = Down(plan.Join, down),
                Stale = Down(plan.Stale, down),
            };
            y += down;
            var foot = y;
            if (daily && _said.Track > 0 && height >= needs.Track)
            {
                plan = plan with { Track = new GraphBox(_side, y + Apart, room, _said.Track) };
                y += TrackPart;
            }

            var from = height - Math.Max(needs.Then, ColumnNeeds(beside, track: true).Then);
            return plan with
            {
                Item = new GraphBox(0, 0, width, follows > 0 || plan.Track.Width > 0 ? Math.Min(height, foot + Clear) : height),
                Then = follows > 0 ? new GraphBox(0, y + Clear, width, height - y - Clear) : default,
                ThenLines = follows,
                ThenHead = follows > 0 && Headed(from),
            };
        }

        /// <summary>The figure of the wide card in <paramref name="width"/>: the first way whose widest leaves the time, the stale mark and Join their room.</summary>
        private (Held Way, TypeStep Step) Figure(double width)
        {
            var room = width - (2 * _side) - (_said.Stale ? _join + Mark : Math.Max(_join, Mark)) - Apart - _span;
            foreach (var figure in Figures)
            {
                if (Width(figure.Way.Widest, figure.Step) <= room)
                {
                    return figure;
                }
            }

            return (Whens[^1], FamilyType.BodyStrong);
        }

        /// <summary>
        /// [S-21904] The wide card: the figure and its time on one line over the name, Join beside them; then the place, the rows of facts, the day and
        /// the meetings after it, those in a right half of their own where both halves hold what one column did.
        /// </summary>
        public MeetingPlan Wide(double width, double height)
        {
            var halved = _said.Then.Count > 0 && width >= SplitFrom && height >= HalvesFrom;

            // On a transparent card the halves keep no sides that would hold them apart.
            var gap = halved && _side <= 0 ? 2 * FamilySpace.Inset : 0;
            var column = !halved ? width : Math.Floor(Math.Clamp(width - gap - _rows, _half, Math.Max(_half, CardForms.Of(340))));
            var room = column - (2 * _side);
            var needs = WideNeeds();
            var y = CardForms.Of(6);
            var (joinWide, joinHigh) = _said.Join;
            var (way, step) = Figure(column);
            var tall = step == FamilyType.Title;
            var figure = Width(way.Text, step);

            // Caption's base line on the figure's: the line boxes of Title and Caption differ by 12, their descents by 3.
            var line = y + (tall ? CardForms.Of(9) : CardForms.Of(7));
            var second = height >= needs.Second;
            var named = room - _join;
            var lines = second ? Folds(_said.Name, FamilyType.Body, _wide, named, 2) : 1;
            var plan = new MeetingPlan
            {
                When = new(way.Text, step, new GraphBox(_side, y + (tall ? 0 : CardForms.Of(4)), figure, tall ? Title : Body)),
                Name = new(_said.Name, FamilyType.Body, new GraphBox(_side, y + Title, named, lines * Body), lines),
                Join = joinWide > 0 ? new GraphBox(column - _side - joinWide, y + CardForms.Middle(Title + Body, joinHigh), joinWide, joinHigh) : default,
            };

            var top = y + Title + (lines * Body);
            if (_said.Run is not null)
            {
                plan = plan with { Run = new GraphBox(_side, top + FamilySpace.S1, room, FamilyShape.Track) };
                top += _run;
            }

            // The place: a row of its own, behind the time where all of it stands there, else a line of its own.
            var places = Places(room);
            var rows = new List<FactRow>(3);
            string? behind = null;
            if (places.Count > 0)
            {
                var spare = room - Width(way.Widest, step) - Apart - _span - _join - Mark - Width(ScheduleWords.Dot, FamilyType.Caption);
                if (height >= needs.Second + CardForms.Row - Caption + Clear && Width(_said.Where, FamilyType.Caption) + FamilySpace.ColumnGap + Width(places[0], FamilyType.Body) <= room)
                {
                    rows.Add(new FactRow(_said.Where, FactValue.Plain(places[0])));
                }
                else if (Width(places[0], FamilyType.Caption) <= spare)
                {
                    behind = places[0];
                }
                else
                {
                    plan = plan with { Place = new(places[0], FamilyType.Caption, new GraphBox(_side, top, room, Caption)) };
                }
            }

            var ends = _side + figure;
            if (_said.Spans.Count > 0)
            {
                var at = ends + Apart;
                var span = _said.Spans[0].Text + (behind is null ? string.Empty : ScheduleWords.Dot + behind);
                plan = plan with { Span = new(span, FamilyType.Caption, new GraphBox(at, line, Math.Min(Width(span, FamilyType.Caption), column - _side - at), Caption)) };
                ends = at + plan.Span.Box.Width;
            }

            // Behind the last text of the first line, before Join.
            if (_said.Stale)
            {
                plan = plan with { Stale = new GraphBox(ends + FamilySpace.S1, line + CardForms.Middle(Caption, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon) };
            }

            var begun = plan.Place.Shown ? top + Caption : top;
            if (_said.Who is { } who && height >= needs.Who)
            {
                rows.Add(who);
            }

            var follows = halved ? MeetingWords.Whole(_said.Then, height - CardForms.Of(2) - CardForms.Row, Row) : Follow(height - needs.Then);
            if (height >= needs.After && (follows > 0 ? _said.Free : _said.After) is { } after)
            {
                rows.Add(after);
            }

            plan = plan with { Facts = rows, FactsBox = new GraphBox(0, begun, rows.Count > 0 ? column : 0, rows.Count * CardForms.Row) };
            y = begun + (rows.Count * CardForms.Row);
            var foot = y;
            if (_said.Track > 0 && height >= needs.Track)
            {
                plan = plan with { Track = new GraphBox(_side, y + Apart, room, _said.Track) };
                y += TrackPart;
            }

            var own = new GraphBox(0, 0, column, plan.Track.Width > 0 || (follows > 0 && !halved) ? foot : height);
            if (!halved)
            {
                return plan with
                {
                    Item = own,
                    Then = follows > 0 ? new GraphBox(0, y, width, height - y) : default,
                    ThenLines = follows,
                    ThenHead = follows > 0 && Headed(height - needs.Then),
                };
            }

            var days = plan.Track.Width > 0 ? FactRows.Count(_said.Days.Count, height - y - (2 * Clear)) : 0;
            return plan with
            {
                Item = own,
                Days = [.. _said.Days.Take(days)],
                DaysBox = new GraphBox(0, y + Clear, days > 0 ? column : 0, days * CardForms.Row),
                Then = new GraphBox(column + gap, CardForms.Of(2), width - column - gap, height - CardForms.Of(2)),
                ThenLines = follows,
                ThenHead = true,
            };
        }
    }

    private static MeetingText Down(MeetingText text, double by) => text.Shown ? text with { Box = Down(text.Box, by) } : text;

    private static GraphBox Down(GraphBox box, double by) => box.Width > 0 ? box with { Y = box.Y + by } : box;

    /// <summary>How many lines <paramref name="text"/> folds into, <paramref name="most"/> at most: what follows it stands under its last.</summary>
    private static int Folds(string text, TypeStep step, Func<string, TypeStep, double> wide, double room, int most)
    {
        var (lines, line) = (1, string.Empty);
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var longer = line.Length == 0 ? word : $"{line} {word}";
            if (wide(longer, step) <= room)
            {
                line = longer;
                continue;
            }

            // A word wider than the line is broken over as many as it needs.
            lines += (line.Length == 0 ? 0 : 1) + (int)Math.Floor(wide(word, step) / Math.Max(1, room));
            line = word;
            if (lines >= most)
            {
                return most;
            }
        }

        return lines;
    }
}
