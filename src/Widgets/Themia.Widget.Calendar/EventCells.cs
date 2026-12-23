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
public readonly record struct EventPlace(int Index, double X, double Y, double Width, double Height, EventCellForm Form, double TimeSize, int NameLines);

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
    /// [S-20826] The events of <paramref name="words"/> (each its time's and its name's width in ems) a room of
    /// <paramref name="width"/> by <paramref name="height"/> holds, from the first; none where not even the first's time can be read.
    /// </summary>
    public static IReadOnlyList<EventPlace> Plan(double width, double height, IReadOnlyList<(double Time, double Name)> words)
    {
        ArgumentNullException.ThrowIfNull(words);
        var inner = width - (2 * Pad(width));
        var fitting = words.TakeWhile(w => w.Time * ScaleFloor.Text <= inner + LayoutMath.Tolerance).ToList();
        return fitting.Count == 0 || height < CalendarForms.LineOf(ScaleFloor.Text) ? []
            : width >= CellWidth || height < StackFrom ? Lines(width, height, fitting)
            : inner - Bar >= LeastName ? Stacks(width, height, fitting)
            : Times(width, height, fitting);
    }

    /// <summary>Events on one line each, as many beside each other as leaves the lines even.</summary>
    private static List<EventPlace> Lines(double width, double height, List<(double Time, double Name)> words)
    {
        var down = Math.Max(1, (int)Math.Floor((height + LayoutMath.Tolerance) / LineRoom));
        var shown = Math.Min(words.Count, down * Math.Max(1, (int)Math.Floor(width / CellWidth)));
        var across = (int)Math.Ceiling(shown / (double)down);
        down = (int)Math.Ceiling(shown / (double)across);
        var (cellWidth, cellHeight) = (width / across, Math.Min(height / down, FamilyShape.Row1 + 2));
        var top = (height - (down * cellHeight)) / 2;
        var pad = Pad(width);
        var places = new List<EventPlace>(shown);
        for (var i = 0; i < shown; i++)
        {
            var room = cellWidth - (2 * pad);
            var size = Math.Clamp(Math.Min((cellHeight - FamilySpace.S1) / CalendarForms.LineOf(1), MostBeside), ScaleFloor.Text, MostBeside);

            // A time a little smaller where that is what its name's five letters take.
            var beside = Math.Min(size, (room - Bar - FamilySpace.S2 - LeastName) / words[i].Time);
            var named = beside + LayoutMath.Tolerance >= LeastBeside;
            places.Add(new EventPlace(i, i % across * cellWidth, (top > FamilySpace.Inset ? FamilySpace.S1 : top) + (i / across * cellHeight), cellWidth, cellHeight,
                named ? EventCellForm.Beside : EventCellForm.Time, named ? beside : Math.Min(size, room / words[i].Time), named ? 1 : 0));
        }

        return places;
    }

    /// <summary>Times over names, each name on the lines it takes: three at most the first's, two the others', one where no more stand.</summary>
    private static List<EventPlace> Stacks(double width, double height, List<(double Time, double Name)> words)
    {
        var inner = width - (2 * Pad(width)) - Bar;
        var line = CalendarForms.LineOf(NameSize);
        var places = new List<EventPlace>();
        var used = 0.0;
        for (var i = 0; i < words.Count; i++)
        {
            var size = Math.Max(ScaleFloor.Text, Math.Min(Math.Min(MostTime, inner / words[i].Time), (height - FamilySpace.S1 - line) / CalendarForms.LineOf(1)));
            var time = CalendarForms.LineOf(size);
            var room = height - used - (i > 0 ? FamilySpace.S1 : 0) - time;
            if (room + LayoutMath.Tolerance < line)
            {
                break;
            }

            // A word wraps whole, so a name takes more than its letters' width.
            var wanted = Math.Clamp((int)Math.Ceiling(words[i].Name * NameSize * 1.2 / inner), 1, i == 0 ? 3 : 2);
            var lines = Math.Min(wanted, (int)Math.Floor((room + LayoutMath.Tolerance) / line));
            used += (i > 0 ? FamilySpace.S1 : 0) + time + (lines * line);
            places.Add(new EventPlace(i, 0, used - time - (lines * line), width, time + (lines * line), EventCellForm.Stacked, size, lines));
        }

        return Spread(places, height - used);
    }

    /// <summary>Times under each other.</summary>
    private static List<EventPlace> Times(double width, double height, List<(double Time, double Name)> words)
    {
        var inner = width - (2 * Pad(width));
        var size = Math.Clamp(Math.Min(inner / words.Max(w => w.Time), (height - 2) / CalendarForms.LineOf(1)), ScaleFloor.Text, MostTime);
        var line = CalendarForms.LineOf(size);
        var shown = Math.Min(words.Count, Math.Max(1, (int)Math.Floor((height + LayoutMath.Tolerance) / line)));
        return Spread([.. Enumerable.Range(0, shown).Select(i => new EventPlace(i, 0, i * line, width, line, EventCellForm.Time, size, 0))], height - (shown * line));
    }

    /// <summary>What <paramref name="free"/> room the cells leave goes between them, a row's height at most, and evenly over and under them.</summary>
    private static List<EventPlace> Spread(List<EventPlace> places, double free)
    {
        var gap = places.Count == 0 ? 0 : Math.Clamp(free / (places.Count + 1), 0, FamilyShape.Row1);
        var top = (free - (gap * (places.Count - 1))) / 2;
        return [.. places.Select((p, i) => p with { Y = p.Y + top + (i * gap) })];
    }
}
