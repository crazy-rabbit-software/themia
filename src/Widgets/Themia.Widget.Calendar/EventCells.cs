using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.Widget.Calendar;

/// <summary>[S-20826] One event as its cell says it: its day's item, when it is and its name.</summary>
public sealed record EventWords(DateOnly Day, DayItem Item, string Time, string Name);

/// <summary>[S-20826] How an event stands in its cell.</summary>
public enum EventCellForm
{
    /// <summary>The time over the name, the name on as many lines as it takes and the cell has.</summary>
    Stacked,

    /// <summary>The time and the name on one line.</summary>
    Beside,

    /// <summary>The time alone: the cell holds less than five letters of a name.</summary>
    Time,
}

/// <summary>[S-20826] One event's cell in its room: where it stands, its form, its time's size and its name's lines.</summary>
public readonly record struct EventPlace(int Index, double X, double Y, double Width, double Height, EventCellForm Form, double TimeSize, int NameLines)
{
    /// <summary>The lines its time takes: two where the day's name stands over the hour in a narrow card.</summary>
    public int TimeLines { get; init; } = 1;
}

/// <summary>[S-20826] An event's words in ems: its whole time ("Thu 11:00"), the longest word of it, its name.</summary>
public readonly record struct EventEms(double Time, double Word, double Name)
{
    public static EventEms Of(EventWords words)
    {
        ArgumentNullException.ThrowIfNull(words);
        return new EventEms(HeroFit.Ems(words.Time), words.Time.Split(' ').Max(HeroFit.Ems), HeroFit.Ems(words.Name));
    }
}

/// <summary>
/// [S-20826] [S-20829] A day's or an agenda's next events in a room too small for rows: beside each other in a strip, under each
/// other in a column, each its time first and then as much of its name as says something. Whole events only. Pure.
/// </summary>
public static class EventCells
{
    /// <summary>[S-20826] The narrowest an event's cell on one line is, its time and about ten letters of its name.</summary>
    public const double CellWidth = 140;

    /// <summary>[S-20826] The narrowest a name is drawn in, about five letters: under it the time stands alone.</summary>
    public const double LeastName = 40;

    /// <summary>The height of a cell on one line, and the lowest room a time stands over its name in.</summary>
    public const double LineRoom = 24, StackFrom = 36;

    /// <summary>[S-20839] The room an event keeps where its time stands over its name, or alone in a narrower card: as many stand in either, so none leaves as a name comes.</summary>
    public const double StackRoom = 36;

    /// <summary>The tallest an event's one line is, and the most room between two events under each other.</summary>
    public const double MostLine = 40, MostGap = 48;

    /// <summary>A time over its name before it grows into the room left.</summary>
    private const double StackTime = 12;

    /// <summary>The largest an event's time is over its name, and beside it.</summary>
    public const double MostTime = 16, MostBeside = 14;

    /// <summary>The smallest a time is beside its name.</summary>
    public const double LeastBeside = 10.5;

    /// <summary>The bar of an event's calendar at its cell's start and the gap after it.</summary>
    public const double Bar = FamilyShape.Stroke + FamilySpace.S1;

    /// <summary>What the bar keeps over and under it.</summary>
    public const double BarInset = FamilySpace.S1 / 2;

    /// <summary>The name's size, a Caption's.</summary>
    public static double NameSize => FamilyType.Caption.FontSize;

    /// <summary>The room at either side of a cell: 2 in the narrowest card, the card's inset in a wide one.</summary>
    public static double Pad(double width) => Math.Clamp(0.08 * width, 2, FamilySpace.Inset);

    /// <summary>
    /// [S-20826] The events of <paramref name="days"/> (in order) not over at <paramref name="now"/>, each day's timed ones and
    /// then what lasts it whole; where all are over, all of them.
    /// </summary>
    public static IReadOnlyList<EventWords> Coming(Locale locale, IEnumerable<(DateOnly Day, IReadOnlyList<DayItem> Items)> days, DateOnly today, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(days);
        var all = days.SelectMany(d => d.Items.OrderBy(i => i.Event is { AllDay: false } ? 0 : 1).Select(i => (d.Day, Item: i))).ToList();
        var coming = all.Where(d => !Over(d.Item, now)).ToList();
        return [.. (coming.Any(d => d.Item.Event is not null) ? coming : all).Select(d => Of(locale, d.Day, d.Item, today))];
    }

    /// <summary>Whether a timed event is over at <paramref name="now"/>; what lasts a whole day never is.</summary>
    public static bool Over(DayItem item, DateTimeOffset now)
    {
        return item.Event is { AllDay: false } e && e.End <= now && e.Start < now;
    }

    private static EventWords Of(Locale locale, DateOnly day, DayItem item, DateOnly today)
    {
        var time = item.Event is { AllDay: false } e ? Formatting.Clock24(e.Start) : Str.Calendar_AllDay.Text();
        var name = item.Event is { } named ? string.IsNullOrWhiteSpace(named.Subject) ? Str.Calendar_NoTitle.Text() : named.Subject : BirthdayRules.Label(item.Birthday!, day);
        return new EventWords(day, item, day == today ? time : $"{LocaleFormat.WeekdayName(locale, day.DayOfWeek, NameWidth.Short)} {time}", name);
    }

    /// <summary>
    /// [S-20839] The rows of a day's list <paramref name="held"/> of them stand in: every one in its order, or without what is over at
    /// <paramref name="now"/> where the next event would else not be among them (<paramref name="always"/>: where not all stand).
    /// </summary>
    public static IReadOnlyList<DayItem> Rows(IReadOnlyList<DayItem> items, int held, bool always, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(items);
        var next = items.ToList().FindIndex(i => i.Event is { AllDay: false } && !Over(i, now));
        return next >= 0 && items.Count > held && (always || next >= held) ? [.. items.Where(i => !Over(i, now))] : items;
    }

    /// <summary>
    /// [S-20839] An agenda's first page in columns <paramref name="height"/> tall, <paramref name="columns"/> of them, its rows and its
    /// days' headings <paramref name="row"/> each, as the kit's list lays it.
    /// </summary>
    public static IReadOnlyList<(DateOnly Day, DayItem Item)> Page(IReadOnlyList<(DateOnly Day, DayItem Item)> items, double height, double heading, double row, int columns)
    {
        ArgumentNullException.ThrowIfNull(items);
        var keys = items.Select(i => i.Day.ToString("O", System.Globalization.CultureInfo.InvariantCulture)).ToList();
        var at = 0;
        for (var c = 0; c < Math.Max(1, columns) && at < items.Count; c++)
        {
            at += KitPages.Fit(keys, at, height, heading, row, firstHeading: true);
        }

        return [.. items.Take(at)];
    }

    /// <summary>[S-20839] The columns a list of events stands in: a row 280 wide says its name and its time next to it; three at most.</summary>
    public static int Columns(double width) => Math.Clamp((int)Math.Floor((width + LayoutMath.Tolerance) / ColumnWidth), 1, 3);

    /// <summary>A list's column where several stand beside each other.</summary>
    public const double ColumnWidth = 280;

    /// <summary>
    /// [S-20826] The events of <paramref name="words"/> a room of <paramref name="width"/> by <paramref name="height"/> holds, from the
    /// first; none where not even the first's time can be read. A wider or a taller room never holds fewer.
    /// </summary>
    public static IReadOnlyList<EventPlace> Plan(double width, double height, IReadOnlyList<EventEms> words)
    {
        ArgumentNullException.ThrowIfNull(words);
        var inner = width - (2 * Pad(width));
        var fitting = words.TakeWhile(w => w.Word * ScaleFloor.Text <= inner + LayoutMath.Tolerance).ToList();
        if (fitting.Count == 0 || height < CalendarForms.LineOf(ScaleFloor.Text))
        {
            return [];
        }

        var stacked = Math.Min(fitting.Count, Math.Max(1, (int)Math.Floor((height + FamilySpace.S1 + LayoutMath.Tolerance) / StackRoom)));
        var lined = LinesIn(width, height, fitting);
        return height < StackFrom ? Lines(width, height, fitting, lined)
            : width >= CellWidth && (lined.Shown > stacked || (lined.Shown == stacked && height < stacked * LooseStack)) ? Lines(width, height, fitting, lined)
            : Stacks(width, height, [.. fitting.Take(stacked)], named: inner - Bar >= LeastName);
    }

    /// <summary>The room an event keeps for its time over its name where one line would hold them too: under it the edges are too near.</summary>
    private const double LooseStack = 44;

    /// <summary>The most of a name that keeps the next event off its line.</summary>
    private const double KeptName = 200;

    /// <summary>
    /// How many events stand on one line each: as many beside each other as leaves the lines even; on a single line another one only
    /// where the names before it stay whole.
    /// </summary>
    private static (int Across, int Down, int Shown) LinesIn(double width, double height, List<EventEms> words)
    {
        var count = words.Count;
        var down = Math.Max(1, (int)Math.Floor((height + LayoutMath.Tolerance) / LineRoom));
        if (down == 1)
        {
            // At the time's largest, or a taller strip would hold fewer.
            var used = 0.0;
            var held = words.TakeWhile(w => (used += (2 * FamilySpace.Inset) + Bar + FamilySpace.S2 + (w.Time * MostBeside) + Math.Min(KeptName, w.Name * NameSize)) <= width).Count();
            held = Math.Clamp(held, 1, Math.Max(1, (int)Math.Floor(width / CellWidth)));
            return (held, 1, held);
        }

        var shown = Math.Min(count, down * Math.Max(1, (int)Math.Floor(width / CellWidth)));
        var across = (int)Math.Ceiling(shown / (double)down);
        return (across, (int)Math.Ceiling(shown / (double)across), shown);
    }

    /// <summary>Events on one line each.</summary>
    private static List<EventPlace> Lines(double width, double height, List<EventEms> words, (int Across, int Down, int Shown) lines)
    {
        var (across, down, shown) = lines;
        var cellHeight = Math.Min(height / down, MostLine);
        var top = (height - (down * cellHeight)) / 2;
        var pad = Pad(width);
        var size = Math.Clamp(Math.Min((cellHeight - FamilySpace.S1) / CalendarForms.LineOf(1), MostBeside), ScaleFloor.Text, MostBeside);

        // [S-20932] A column takes what its longest name needs, so none is cut while another has room to spare.
        var wants = Enumerable.Range(0, across)
            .Select(c => words.Take(shown).Where((_, i) => i % across == c).Max(w => (2 * pad) + Bar + FamilySpace.S2 + 2 + (((w.Time * size) + (w.Name * NameSize)) * Spare)))
            .ToList();
        var columns = ColumnShares.Of(wants, width);
        var places = new List<EventPlace>(shown);
        for (var i = 0; i < shown; i++)
        {
            var c = i % across;
            var room = columns[c] - (2 * pad);

            // A time a little smaller where that is what its name's five letters take.
            var beside = Math.Min(size, (room - Bar - FamilySpace.S2 - LeastName) / words[i].Time);
            var named = beside + LayoutMath.Tolerance >= LeastBeside;
            places.Add(new EventPlace(i, columns.Take(c).Sum(), top + (i / across * cellHeight), columns[c], cellHeight,
                named ? EventCellForm.Beside : EventCellForm.Time, named ? beside : Math.Min(size, room / words[i].Time), named ? 1 : 0));
        }

        return places;
    }

    /// <summary>A text is drawn a hair wider than its letters' estimate.</summary>
    private const double Spare = 1.04;

    /// <summary>
    /// Times over names, or times alone, on two lines where one does not hold a day's name beside it: each at its least, then the
    /// names' second and third lines, the first event's before the others', then the times as large as the room left lets them.
    /// </summary>
    private static List<EventPlace> Stacks(double width, double height, List<EventEms> words, bool named)
    {
        var inner = width - (2 * Pad(width)) - (named ? Bar : 0);
        var line = CalendarForms.LineOf(NameSize);
        var count = words.Count;
        var names = words.Select(w => named && w.Time * ScaleFloor.Text <= inner ? 1 : 0).ToArray();
        var left = height - (count > 1 ? (count - 1) * FamilySpace.S1 : 0) - (count * CalendarForms.LineOf(StackTime)) - names.Sum(n => Math.Max(1, n) * line);

        // A line more is not worth the card's edge.
        left -= 2 * FamilySpace.S1;
        for (var most = 2; most <= 3; most++)
        {
            for (var i = 0; i < count; i++)
            {
                // A word wraps whole, so a name takes more than its letters' width.
                if (names[i] == most - 1 && (most == 2 || i == 0) && words[i].Name * NameSize * (most == 2 ? 1 : 1.2) > (most - 1) * inner && left + LayoutMath.Tolerance >= line)
                {
                    names[i]++;
                    left -= line;
                }
            }
        }

        left += FamilySpace.S1;
        var step = Math.Clamp(StackTime + (Math.Max(0, left) / count / CalendarForms.LineOf(1)), StackTime, MostTime);
        var places = new List<EventPlace>(count);
        var used = 0.0;
        for (var i = 0; i < count; i++)
        {
            var whole = inner / words[i].Time;
            var lines = names[i] == 0 && whole < StackTime && words[i].Word < words[i].Time ? 2 : 1;
            var size = names[i] > 0 ? Math.Min(step, whole)
                : Math.Min(Math.Min(MostTime, (height - 2) / lines / CalendarForms.LineOf(1)), lines == 2 ? Math.Min(StackTime, inner / words[i].Word) : whole);
            size = Math.Max(ScaleFloor.Text, size);
            var tall = (lines * CalendarForms.LineOf(size)) + (names[i] * line);
            places.Add(new EventPlace(i, 0, used + (i * FamilySpace.S1), width, tall, names[i] > 0 ? EventCellForm.Stacked : EventCellForm.Time, size, names[i]) { TimeLines = lines });
            used += tall;
        }

        // What room is left goes between them, and evenly over and under them.
        var free = height - used - ((count - 1) * FamilySpace.S1);
        var gap = Math.Clamp(free / (count + 1), 0, MostGap);
        var top = (free - (gap * (count - 1))) / 2;
        return [.. places.Select((p, i) => p with { Y = p.Y + top + (i * gap) })];
    }
}
