using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Calendar;

/// <summary>[S-24640] The month's two layouts.</summary>
public enum MonthLook
{
    /// <summary>[S-24642] A day is its number in the middle of its room, dots under it, a trip one soft shape behind its days.</summary>
    Numbers,

    /// <summary>[S-24645] A day is a cell of a fine grid, its number in the corner, its events by name or as marks.</summary>
    Wall,
}

/// <summary>What a month is drawn from: its events and birthdays, the moment, and how words are said and measured.</summary>
/// <param name="Month">A day of the month on view.</param>
/// <param name="Name">What an item is called on a day.</param>
/// <param name="Wide">How wide words are on a step.</param>
public sealed record MonthFacts(
    DateOnly Month,
    WeekStartDay Start,
    IReadOnlyList<CalendarEvent> Events,
    IReadOnlyList<Birthday> Birthdays,
    DateTimeOffset Now,
    TimeZoneInfo Zone,
    Func<DayItem, DateOnly, string> Name,
    Func<string, TypeStep, double> Wide)
{
    public DateOnly Today { get; } = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(Now, Zone).DateTime);

    public bool Own(DateOnly day) => (day.Year, day.Month) == (Month.Year, Month.Month);
}

/// <summary>[S-24645] An event by its name in its day's cell.</summary>
/// <param name="Over">Over, or a neighbour month's: said quietly.</param>
public readonly record struct MonthName(DayItem Item, string Text, GraphBox Box, int Lines, bool Over);

/// <summary>One day as laid.</summary>
/// <param name="Own">Whether it is the month's own, not a neighbour's.</param>
/// <param name="Cell">Its room: what a click chooses and the pointer lights.</param>
/// <param name="Number">Its number's line.</param>
/// <param name="Disc">Today's circle and, among the numbers, the chosen day's.</param>
/// <param name="Dots">What it holds as dots.</param>
/// <param name="Names">What it holds by name.</param>
/// <param name="Rest">How many more it has than stand by name, said in <paramref name="RestBox"/>.</param>
public sealed record MonthDay(DateOnly Date, bool Own, GraphBox Cell, GraphBox Number, GraphBox Disc, IReadOnlyList<MonthDot> Dots, IReadOnlyList<MonthName> Names, int Rest, GraphBox RestBox);

/// <summary>A dot of a day, and how many of its events it stands for.</summary>
public readonly record struct MonthDot(DayItem Item, int Stands, GraphBox Box);

/// <summary>[S-24643] [S-24647] How something of several days is drawn.</summary>
public enum MonthSpanLook
{
    /// <summary>A soft shape behind the days' numbers.</summary>
    Soft,

    /// <summary>The same as a line round them: the second on the same days.</summary>
    Outline,

    /// <summary>A bar with its name.</summary>
    Named,

    /// <summary>A slim bar.</summary>
    Slim,
}

/// <summary>What goes through several days of one week, <paramref name="Starts"/> and <paramref name="Ends"/> there or going on past its edge.</summary>
/// <param name="Words">The room of its name; none: empty.</param>
public sealed record MonthSpan(CalendarEvent Event, DateOnly First, DateOnly Last, MonthSpanLook Look, GraphBox Box, bool Starts, bool Ends, GraphBox Words);

/// <summary>
/// [S-24640]..[S-24648] A month laid in any room, for both layouts: its weeks fill the room, every day as wide and as high as the next, and
/// what a day holds is said as its cell has room for. The type and what a cell says are chosen as for six weeks, so paging changes neither. Pure.
/// </summary>
/// <param name="Weekdays">How much of the weekdays' names stands over the days.</param>
/// <param name="Step">The days' numbers, the same on every day.</param>
/// <param name="Tight">Whether the names stand in narrow cells: a slimmer stripe, a closer line.</param>
/// <param name="Lines">The hairlines, across and down.</param>
public sealed record MonthGrid(
    MonthLook Look,
    WeekdayLabel Weekdays,
    IReadOnlyList<(DayOfWeek Day, GraphBox Box)> Letters,
    TypeStep Step,
    bool Tight,
    IReadOnlyList<GraphBox> Lines,
    IReadOnlyList<MonthDay> Days,
    IReadOnlyList<MonthSpan> Spans)
{
    /// <summary>[S-24641] The least room of a month: seven numbers beside each other, the weekdays over six weeks of them. A smaller card says today.</summary>
    public const double LeastWidth = 120, LeastHeight = 120;

    /// <summary>[S-24646] The least cell that says its events by name.</summary>
    public const double NamedColumn = 56, NamedRow = 49;

    /// <summary>[S-24642] The most dots of a day among the numbers, and in a cell.</summary>
    public const int MostDots = 3, MostMarks = 4;

    /// <summary>The names' stripe and the gap after it.</summary>
    public (double Stripe, double Gap) Lead => LeadOf(Tight);

    private static (double Stripe, double Gap) LeadOf(bool tight) => tight ? (2, 3) : (3, 4);

    /// <summary>Six weeks: what the type and the marks are chosen by.</summary>
    private const int Most = 6;

    private const int Week = 7;

    /// <summary>The month of <paramref name="facts"/> in <paramref name="room"/>, its lines and circles on whole pixels at <paramref name="scale"/>.</summary>
    public static MonthGrid Of(MonthLook look, MonthFacts facts, GraphBox room, double scale = 1)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var weeks = MonthPlan.Shown(facts.Month, facts.Start);
        return look == MonthLook.Wall ? Wall(facts, room, weeks, scale) : Numbers(facts, room, weeks, scale);
    }

    /// <summary>Whether it lasts longer than a day: a trip or a holiday goes through its days as one, a night train is two days' event.</summary>
    public static bool IsTrip(CalendarEvent item, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(item);
        return !item.Declined && CalendarFit.IsMultiDay(item, zone) && (item.AllDay || item.End - item.Start >= TimeSpan.FromDays(1));
    }

    // ---- where the days stand ----------------------------------------------------------------------------

    /// <summary>The days' edges in a room.</summary>
    private readonly record struct Frame(double Start, double Column, double Top, double Row, double SixRow, double Scale)
    {
        public double At(double place) => Math.Round(place * Scale, MidpointRounding.AwayFromZero) / Scale;

        public double X(int column) => At(Start + (column * Column));

        public double Y(int row) => At(Top + (row * Row));

        public double Hair => CalendarSizing.WholeLine(FamilyShape.Hairline, Scale);
    }

    private static double SideOf(GraphBox room) => room.Width >= CardForms.Of(CalendarBar.LeastWidth) ? FamilySpace.Inset : FamilySpace.S1;

    private static Frame FrameOf(GraphBox room, int weeks, double start, double end, double foot, double scale)
    {
        var s = double.IsFinite(scale) && scale > 0 ? scale : 1;
        var top = Math.Round((room.Y + FamilyType.Caption.LineHeight + 3) * s, MidpointRounding.AwayFromZero) / s;
        var body = Math.Max(0, room.Y + room.Height - foot - top);
        return new Frame(room.X + start, Math.Max(0, end - start) / Week, top, body / Math.Max(1, weeks), body / Most, s);
    }

    /// <summary>[S-24641] The weekdays over their days, the fullest wording that has room in every column.</summary>
    private static (WeekdayLabel Label, IReadOnlyList<(DayOfWeek, GraphBox)> Letters) LettersOf(MonthFacts facts, GraphBox room, Frame frame, double pad)
    {
        var order = CalendarRules.WeekdayOrder(facts.Start);
        var fits = frame.Column - pad - 2;
        var label = new[] { WeekdayLabel.Short, WeekdayLabel.Initials }
            .Where(l => l != WeekdayLabel.Short || frame.Column >= CardForms.Of(NamedColumn))
            .FirstOrDefault(l => order.All(d => facts.Wide(l == WeekdayLabel.Short ? CalendarText.WeekdayShort(d) : CalendarText.WeekdayInitial(d), FamilyType.Caption) <= fits), WeekdayLabel.Narrow);
        return (label, [.. order.Select((d, c) => (d, new GraphBox(frame.X(c) + pad, room.Y, frame.X(c + 1) - frame.X(c) - pad, FamilyType.Caption.LineHeight)))]);
    }

    private static IReadOnlyList<LaneItem> Bars(MonthFacts facts, DateOnly week, Func<CalendarEvent, bool> which)
        => [.. CalendarFit.Bars(facts.Events.Where(which), [], week, Week, facts.Zone, singleTimed: false).OrderBy(b => b.Lane)];

    // ---- the numbers -------------------------------------------------------------------------------------

    private static MonthGrid Numbers(MonthFacts facts, GraphBox room, IReadOnlyList<DateOnly> weeks, double scale)
    {
        var side = SideOf(room);
        var frame = FrameOf(room, weeks.Count, side, room.Width - side, FamilySpace.S1, scale);
        var (six, column) = (frame.SixRow, frame.Column);

        // One size on every day, the larger where the cells would be mostly air round a small one.
        var step = six >= CardForms.Of(72) && column >= CardForms.Of(84) ? FamilyType.Title with { SemiBold = false }
            : six >= CardForms.Of(34) && column >= CardForms.Of(32) ? FamilyType.Body
            : FamilyType.Caption;
        var small = step.FontSize <= FamilyType.Caption.FontSize;
        var dot = step.FontSize > FamilyType.Body.FontSize ? CardForms.Of(5) : CardForms.Of(small ? 3 : 4);
        var gap = small ? 1.0 : 2;
        var dotted = six >= step.LineHeight + gap + dot + 1;
        var disc = Math.Floor(Math.Min(column, Math.Min(step.LineHeight + CardForms.Of(small ? 4 : 8), dotted ? six - gap - dot - 1 : six)));
        var block = disc + (dotted ? gap + dot : 0);

        var spans = new List<MonthSpan>();
        var days = new List<MonthDay>();
        for (var r = 0; r < weeks.Count; r++)
        {
            var y = frame.At(frame.Y(r) + ((frame.Row - block) / 2));
            double Disc(int c) => frame.At(((frame.X(c) + frame.X(c + 1)) / 2) - (disc / 2));
            var laid = new HashSet<CalendarEvent>(ReferenceEqualityComparer.Instance);
            foreach (var bar in Bars(facts, weeks[r], e => IsTrip(e, facts.Zone)).Where(b => b.Lane < 2))
            {
                // A neighbour month's days stay numbers: the shape ends with the month.
                var own = Enumerable.Range(bar.First, bar.Last - bar.First + 1).Where(c => facts.Own(weeks[r].AddDays(c))).ToList();
                if (own.Count == 0)
                {
                    continue;
                }

                var (a, b) = (own[0], own[^1]);
                var (starts, ends) = (!bar.ContinuesBefore && a == bar.First, !bar.ContinuesAfter && b == bar.Last);
                var (left, right) = (starts ? Disc(a) : frame.X(a), ends ? Disc(b) + disc : frame.X(b + 1));
                spans.Add(new MonthSpan(bar.Item.Event!, weeks[r].AddDays(a), weeks[r].AddDays(b), bar.Lane == 0 ? MonthSpanLook.Soft : MonthSpanLook.Outline,
                    new GraphBox(left, y, right - left, disc), starts, ends, default));
                laid.Add(bar.Item.Event!);
            }

            for (var c = 0; c < Week; c++)
            {
                var day = weeks[r].AddDays(c);
                var cell = new GraphBox(frame.X(c), frame.Y(r), frame.X(c + 1) - frame.X(c), frame.Y(r + 1) - frame.Y(r));
                var round = new GraphBox(Disc(c), y, disc, disc);
                var over = Math.Max(0, Math.Floor((column - disc) / 2));
                var number = new GraphBox(round.X - over, y + ((disc - step.LineHeight) / 2), disc + (2 * over), step.LineHeight);
                var own = facts.Own(day);
                days.Add(new MonthDay(day, own, cell, number, round, own && dotted ? DotsOf(day, laid, round) : [], [], 0, default));
            }
        }

        // [S-24642] A dot a calendar, in the calendars' own order, a birthday's after them.
        IReadOnlyList<MonthDot> DotsOf(DateOnly day, HashSet<CalendarEvent> laid, GraphBox round)
        {
            var items = CalendarRules.DayItems(facts.Events, facts.Birthdays, day, facts.Zone);
            var marks = items.Where(i => i.Event is { Declined: false } e && !laid.Contains(e))
                .GroupBy(i => i.Event!.SourceIndex).OrderBy(g => g.Key).Select(g => (Item: g.First(), Stands: g.Count()))
                .Concat(items.Where(i => i.IsBirthday).Take(1).Select(i => (Item: i, Stands: 1)))
                .Take(MostDots).ToList();
            var between = Math.Max(1, Math.Min(3, Math.Floor((column - (marks.Count * dot)) / Math.Max(1, marks.Count))));
            var from = round.X + (disc / 2) - (((marks.Count * dot) + ((marks.Count - 1) * between)) / 2);
            return [.. marks.Select((m, i) => new MonthDot(m.Item, m.Stands, new GraphBox(from + (i * (dot + between)), round.Y + disc + gap, dot, dot)))];
        }

        var ruled = six >= CardForms.Of(32);
        var (label, letters) = LettersOf(facts, room, frame, 0);
        return new MonthGrid(MonthLook.Numbers, label, letters, step, false,
            ruled ? [.. Enumerable.Range(0, weeks.Count).Select(r => new GraphBox(room.X + side, frame.Y(r), room.Width - (2 * side), frame.Hair))] : [], days, spans);
    }

    // ---- the wall calendar -------------------------------------------------------------------------------

    private static MonthGrid Wall(MonthFacts facts, GraphBox room, IReadOnlyList<DateOnly> weeks, double scale)
    {
        var side = SideOf(room);
        var small = room.Width < CardForms.Of(260);
        var pad = side < FamilySpace.Inset ? 2.0 : small ? 3 : room.Width < CardForms.Of(600) ? 5 : 6;
        var frame = FrameOf(room, weeks.Count, side - pad, room.Width - side, side < FamilySpace.Inset ? 2 : small ? 6 : 8, scale);
        var (six, column, hair, caption) = (frame.SixRow, frame.Column, frame.Hair, FamilyType.Caption);
        var named = column >= CardForms.Of(NamedColumn) && six >= CardForms.Of(NamedRow);
        var tight = named && column < CardForms.Of(76);
        var step = named && !tight ? FamilyType.Body : caption;
        var line = caption.LineHeight - (tight ? 1 : 0);
        var (stripe, after) = LeadOf(tight);

        // The number's line and what stands under it: names, or marks at the cell's foot.
        var over = Math.Min(small ? 2.0 : tight ? 3 : 4, Math.Floor(hair + (Math.Max(0, six - hair - step.LineHeight) / 2)));
        var under = over + step.LineHeight + (tight ? 1 : 0);
        var dot = small ? CardForms.Of(3) : CardForms.Of(5);
        var foot = small ? 3.0 : 7;
        var lanes = named ? 0 : Math.Clamp((int)Math.Floor((six - under - foot + 5) / (dot + 2)), 0, 3);

        var spans = new List<MonthSpan>();
        var days = new List<MonthDay>();
        for (var r = 0; r < weeks.Count; r++)
        {
            var (y, high) = (frame.Y(r), frame.Y(r + 1) - frame.Y(r));
            var held = Enumerable.Range(0, Week).Select(c => CalendarRules.DayItems(facts.Events, facts.Birthdays, weeks[r].AddDays(c), facts.Zone)).ToList();
            var laid = new HashSet<CalendarEvent>(ReferenceEqualityComparer.Instance);
            var taken = new int[Week];
            var fits = named ? Math.Max(0, (int)Math.Floor((high - under - 1 + (tight ? 2 : 0)) / line)) : lanes;
            var bars = Bars(facts, weeks[r], e => named ? !e.Declined && (e.AllDay || IsTrip(e, facts.Zone)) : IsTrip(e, facts.Zone));

            // Slim bars stand over the dots where a day under one has any, or a bar no lane, and the cell holds both.
            var spare = !named && lanes > 1 && bars.Any(b => b.Lane >= lanes || Enumerable.Range(b.First, b.Last - b.First + 1).Any(c => Marked(held[c], weeks[r].AddDays(c)).Any(i => !IsLaid(i, bars)))) ? 1 : 0;
            foreach (var bar in bars)
            {
                var covered = Enumerable.Range(bar.First, bar.Last - bar.First + 1).ToList();
                var at = covered.Max(c => taken[c]);
                if (at >= fits - spare)
                {
                    continue;
                }

                covered.ForEach(c => taken[c] = at + 1);
                laid.Add(bar.Item.Event!);
                var edge = named ? tight ? 2 : 3 : pad;
                var left = bar.ContinuesBefore ? frame.X(bar.First) + (bar.First == 0 && !named ? pad : hair) : frame.X(bar.First) + edge;
                var right = frame.X(bar.Last + 1) - (bar.ContinuesAfter ? 0 : named ? edge - hair : pad);
                var box = named
                    ? new GraphBox(left, frame.At(y + under + (at * line)), right - left, line - 1)
                    : new GraphBox(left, frame.At(y + high - foot - dot - ((at + spare) * (dot + 2))), right - left, dot);
                var words = named ? new GraphBox(frame.X(bar.First) + pad, box.Y - 0.5, Math.Max(0, right - frame.X(bar.First) - pad - 2), caption.LineHeight) : default;
                spans.Add(new MonthSpan(bar.Item.Event!, weeks[r].AddDays(bar.First), weeks[r].AddDays(bar.Last), named ? MonthSpanLook.Named : MonthSpanLook.Slim, box, !bar.ContinuesBefore, !bar.ContinuesAfter, words));
            }

            var daily = named ? MonthLines.Repeated(facts.Events, weeks[r], facts.Zone) : new HashSet<string>();
            for (var c = 0; c < Week; c++)
            {
                var day = weeks[r].AddDays(c);
                var own = facts.Own(day);
                var cell = new GraphBox(frame.X(c) + hair, y + hair, frame.X(c + 1) - frame.X(c) - hair, high - hair);
                var size = Math.Floor(Math.Min(Math.Min(column - 2, six - hair), step.LineHeight + (small ? 0 : 2)));
                var disc = new GraphBox(frame.At(frame.X(c) + Math.Max(1, pad - 2)), Math.Max(y + hair, frame.At(y + over - ((size - step.LineHeight) / 2))), size, size);
                var number = new GraphBox(frame.X(c) + pad, y + over, Math.Max(0, frame.X(c + 1) - frame.X(c) - pad), step.LineHeight);
                IReadOnlyList<MonthDot> dots = [];
                IReadOnlyList<MonthName> names = [];
                var rest = 0;
                if (named)
                {
                    (names, rest) = NamesOf(day, c, own, y + under + (taken[c] * line), fits - taken[c], held[c], daily);
                }
                else if (own && lanes > 0 && (taken[c] == 0 || spare > 0))
                {
                    var most = Math.Min(MostMarks, (int)Math.Floor((column - (2 * pad) + 2) / (dot + 2)));
                    dots = [.. Marked(held[c], day).Take(Math.Max(0, most)).Select((m, i) => new MonthDot(m, 1, new GraphBox(frame.X(c) + pad + (i * (dot + 2)), frame.At(y + high - foot - dot), dot, dot)))];
                }

                var beside = disc.X + size + 2;
                days.Add(new MonthDay(day, own, cell, number, disc, dots, names, rest, new GraphBox(beside, y + over + ((step.LineHeight - caption.LineHeight) / 2), Math.Max(0, frame.X(c + 1) - beside - (tight ? 3 : 6)), caption.LineHeight)));
            }

            IEnumerable<DayItem> Marked(IReadOnlyList<DayItem> items, DateOnly day) => !facts.Own(day) ? [] : items.Where(i => i.Event is not { Declined: true } && !(i.Event is { } e && laid.Contains(e)));

            bool IsLaid(DayItem item, IReadOnlyList<LaneItem> all) => item.Event is { } e && all.Any(b => ReferenceEquals(b.Item.Event, e));

            // [S-24646] What stands by name in the lines left, in the day's order: what was declined is the first to give way, then what is over today, then what a week repeats.
            (IReadOnlyList<MonthName> Names, int Unsaid) NamesOf(DateOnly day, int c, bool own, double top, int left, IReadOnlyList<DayItem> items, IReadOnlySet<string> repeated)
            {
                var hidden = bars.Count(b => c >= b.First && c <= b.Last && !laid.Contains(b.Item.Event!));
                var said = items.Where(i => i.Event is not { } e || (!laid.Contains(e) && !bars.Any(b => ReferenceEquals(b.Item.Event, e)))).ToList();
                bool Over(DayItem i) => i.Event is { } e && BusyTime.Over(e, facts.Now, facts.Zone);
                var wide = Math.Floor(column - pad - 3 - stripe - after);
                var texts = said.Select(i => facts.Name(i, day)).ToList();
                var kept = MonthLines.Kept(
                    [.. said.Select((i, n) => (Lines: tight ? 1 : Math.Min(2, CardWords.Lines(texts[n], wide, t => facts.Wide(t, caption))),
                        Gives: i.Event is { Declined: true } ? 3 : day == facts.Today && Over(i) ? 2 : i.Event is { } e && repeated.Contains(e.Subject) ? 1 : 0))], left);
                var names = new List<MonthName>();
                foreach (var (n, lines) in kept)
                {
                    names.Add(new MonthName(said[n], texts[n], new GraphBox(frame.X(c) + pad, frame.At(top), Math.Max(0, column - pad - 3), lines * line), lines, !own || day < facts.Today || Over(said[n])));
                    top += lines * line;
                }

                return (names, said.Count - names.Count + hidden);
            }
        }

        var (label, letters) = LettersOf(facts, room, frame, pad);
        return new MonthGrid(MonthLook.Wall, label, letters, step, tight, [.. RulesOf()], days, spans);

        // [S-24645] A line across over every week, and one down between two days, which stops where something goes through both.
        IEnumerable<GraphBox> RulesOf()
        {
            for (var r = 0; r < weeks.Count; r++)
            {
                yield return new GraphBox(room.X + side, frame.Y(r), room.Width - (2 * side), hair);
            }

            for (var c = 1; c < Week; c++)
            {
                var from = frame.Y(0) + hair;
                foreach (var span in spans.Where(s => Column(s.First) < c && Column(s.Last) >= c).OrderBy(s => s.Box.Y))
                {
                    if (span.Box.Y > from)
                    {
                        yield return new GraphBox(frame.X(c), from, hair, span.Box.Y - from);
                    }

                    from = span.Box.Y + span.Box.Height;
                }

                yield return new GraphBox(frame.X(c), from, hair, Math.Max(0, frame.Y(weeks.Count) - from));
            }

            int Column(DateOnly day) => (day.DayNumber - weeks[0].DayNumber) % Week;
        }
    }
}
