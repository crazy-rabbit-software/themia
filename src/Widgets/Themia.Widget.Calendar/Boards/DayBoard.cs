using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Calendar.Boards;

/// <summary>
/// [S-22910] [S-22912] The day calendar, the same at every size: the thick bar with the day's events as its regions, nothing written on it, or the
/// timeline, whose events stand down the hours with their time, their name and Join. The title bar says the day and what is left of it. Pure.
/// </summary>
public static class DayBoard
{
    /// <summary>The hours the bar always covers; an event outside them widens it.</summary>
    public static DaySpan BarHours { get; } = new(8, 18);

    /// <summary>[S-22912] From this room on the timeline has its Join buttons and the times say the half of the day.</summary>
    private const double JoinsFrom = 176;

    /// <summary>[S-22912] A lower room starts at now: what is over is a higher one's.</summary>
    private const double WholeFrom = 170;

    private const double Mark = FamilySpace.S2;

    /// <summary>What the line of now takes over the events still to come.</summary>
    private const double NowRoom = 6;

    /// <summary>The board of <paramref name="day"/> in <paramref name="room"/>, the body inside its margins.</summary>
    public static IReadOnlyList<BoardPart> Of(BoardFacts facts, DateOnly day, DayStyle style, GraphBox room)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var sheet = new BoardSheet();
        var events = Counted(facts, day);
        if (style == DayStyle.Bar)
        {
            Bar(sheet, facts, day, events, room);
        }
        else
        {
            Timeline(sheet, facts, day, events, room);
        }

        return sheet.Parts;
    }

    /// <summary>[S-22913] What the title bar says beside the day: "4 left", "Done", "Free"; of another day how many events it has.</summary>
    public static string Phrase(BoardFacts facts, DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var count = Counted(facts, day).Count;
        if (count == 0)
        {
            return CalendarStr.Calendar_Board_FreeDay.Text(facts.Locale);
        }

        if (day != facts.Today)
        {
            return ScheduleWords.Events(facts.Locale, count, TimeSpan.Zero);
        }

        var left = BusyTime.Left(facts.Events, day, day, facts.Scope.Now, facts.Scope.Zone).Count;
        return left > 0 ? ScheduleWords.Left(facts.Locale, left) : CalendarStr.Calendar_Board_DoneShort.Text(facts.Locale);
    }

    private static List<CalendarEvent> Counted(BoardFacts facts, DateOnly day) => [.. BusyTime.Timed(facts.Events, day, facts.Scope.Zone).Where(BusyTime.Counts)];

    private static double From(BoardFacts facts, CalendarEvent e, DateOnly day) => DaySpan.Hour(e.Start, day, facts.Scope.Zone);

    private static double To(BoardFacts facts, CalendarEvent e, DateOnly day) => DaySpan.Hour(e.End > e.Start ? e.End : e.Start, day, facts.Scope.Zone);

    // ---- the bar -----------------------------------------------------------------------------------------

    private static void Bar(BoardSheet sheet, BoardFacts facts, DateOnly day, List<CalendarEvent> events, GraphBox room)
    {
        var span = DaySpan.Of(facts.Events, [day], facts.Scope.Zone, BarHours);
        List<(double From, double To)> along = [.. events.Select(e => (span.At(From(facts, e, day)), span.At(To(facts, e, day))))];
        var lanes = BoardLanes.Of(along);
        sheet.Add(new BoardBar(room, Math.Min(FamilySpace.S3, Math.Floor(room.Height / 3)),
        [
            .. events.Select((e, i) => new BarRegion(along[i].From, along[i].To, lanes[i].Lane, lanes[i].Lanes, facts.Scope.Colour(e), facts.Over(e) ? DayTrack.OverShade : 1, e)),
        ]));
        var now = span.At(DaySpan.Hour(facts.Scope.Now, day, facts.Scope.Zone));
        if (day == facts.Today && now is >= 0 and <= 1)
        {
            var wide = Math.Min(3, room.Width);
            sheet.Add(new BoardFill(new GraphBox(Math.Clamp(room.X + (now * room.Width) - (wide / 2), room.X, room.X + room.Width - wide), room.Y, wide, room.Height), BoardPaint.Role, ColourRole.TextPrimary, Radius: 1));
        }
    }

    // ---- the timeline ------------------------------------------------------------------------------------

    private static void Timeline(BoardSheet sheet, BoardFacts facts, DateOnly day, List<CalendarEvent> events, GraphBox room)
    {
        var line = BoardSheet.LineOf(FamilyType.Body);
        var today = day == facts.Today;
        var joins = room.Width >= CardForms.Of(JoinsFrom) && room.Height >= CardForms.Of(EventRowLayout.JoinHeight);
        var pitch = joins ? CardForms.Of(EventRowLayout.JoinHeight) + 2 : line;
        string Clock(DateTimeOffset at) => joins ? ScheduleWords.Clock(facts.Locale, at, facts.Scope.Zone) : ScheduleWords.Brief(facts.Locale, at, facts.Scope.Zone);

        // One column of times for every day, by the widest a time gets.
        var times = Math.Ceiling(new[] { 10, 20 }.Max(h => facts.Wide(Clock(new DateTimeOffset(day.ToDateTime(new TimeOnly(h, 0)), facts.Scope.Zone.GetUtcOffset(day.ToDateTime(new TimeOnly(h, 0))))), FamilyType.Caption))) + FamilySpace.S2;
        if (room.Width - times - (3 * Mark) < CardForms.Of(40))
        {
            times = 0;
        }

        var name = room.X + times + (2 * Mark);

        // What lasts the whole day first, where every event of the day has its line under it.
        var top = room.Y;
        var rows = EventRows.Lines(facts.Events, facts.Birthdays, day, day, facts.Scope, new EventListing(Headings: false)).Where(l => l.Kind == EventLineKind.AllDay).Select(l => l.Row!).Where(r => !r.Declined);
        foreach (var row in rows.Take(Math.Max(events.Count == 0 ? 1 : 0, room.Height >= CardForms.Of(WholeFrom) ? (int)((room.Height - (events.Count * pitch)) / (line + 2)) : 0)))
        {
            Row(top, line, top, line, row, row.Over, row.Birthday is null ? facts.Scope.Colour(row.Event!) : null, Strings.Get(facts.Locale, Str.Schedule_AllDay), null);
            top += line + 2;
        }

        var high = room.Y + room.Height - top;
        var whole = events.Count * pitch <= high && room.Height >= CardForms.Of(WholeFrom);
        var shown = whole || !today ? events : [.. events.Where(e => !facts.Over(e))];
        if (shown.Count == 0)
        {
            if (top <= room.Y)
            {
                var said = events.Count > 0 ? CalendarStr.Calendar_Board_Done.Text(facts.Locale) : today ? CalendarStr.Calendar_Board_Nothing.Text(facts.Locale) : CalendarStr.WidgetsA_Calendar_NoEvents.Text(facts.Locale);
                var step = facts.Wide(said, FamilyType.Caption) <= room.Width ? FamilyType.Caption : BoardWords.Least;
                sheet.Text(room.X, room.Y + ((room.Height - BoardSheet.LineOf(step)) / 2), room.Width, step, said, ColourRole.TextSecondary, BoardAlign.Centre);
            }

            return;
        }

        if (today && !whole && high >= pitch + NowRoom)
        {
            // The line of now stands over what is still to come, clear of its Join.
            (top, high) = (top + NowRoom, high - NowRoom);
        }

        shown = [.. shown.Take(Math.Max(1, (int)(high / pitch)))];
        var now = DaySpan.Hour(facts.Scope.Now, day, facts.Scope.Zone);
        var first = shown.Min(e => From(facts, e, day));
        first = !today ? first : whole ? Math.Min(first, now) : now;
        var last = Math.Max(shown.Max(e => To(facts, e, day)), first + 0.5);
        var hour = high / (last - first);
        double At(double h) => (Math.Max(first, h) - first) * hour;
        var blocks = BoardHours.Place([.. shown.Select(e => (At(From(facts, e, day)), At(To(facts, e, day))))], Math.Min(pitch, high), high);
        for (var i = 0; i < shown.Count; i++)
        {
            var e = shown[i];
            var next = i + 1 < shown.Count ? blocks[i + 1].Top : high;
            var bar = Math.Min(Math.Max(Mark, blocks[i].True), next - blocks[i].Top - 2);
            var tall = Math.Max(line, bar);
            Row(top + blocks[i].Top + ((tall - line) / 2), line, top + blocks[i].Top + ((tall - bar) / 2), bar, EventRows.Of(e, facts.Scope, facts.Next), facts.Over(e), facts.Scope.Colour(e), Clock(e.Start), e);
        }

        if (today && now <= last)
        {
            // Between what has begun and what is still to come, whatever room their names took.
            var over = shown.Select((e, i) => (e, i)).Where(p => p.e.Start <= facts.Scope.Now).Select(p => blocks[p.i].Top + line + (joins ? 2 : 0)).DefaultIfEmpty(0).Max();
            var ahead = shown.Select((e, i) => (e, i)).Where(p => p.e.Start > facts.Scope.Now).Select(p => blocks[p.i].Top - (joins ? 3 : 1)).DefaultIfEmpty(high - 1).Min();
            var above = !whole && over <= 0 && top >= room.Y + NowRoom;

            // Between two rows it ends before their Join.
            var keeps = !above && joins && shown.Any(e => !string.IsNullOrEmpty(e.JoinUrl)) ? CardForms.Of(EventRowLayout.JoinWidth) + FamilySpace.S2 : 0;
            sheet.NowLine(room.X, above ? top - NowRoom + 1 : top + Math.Max(1, Math.Min(Math.Max(At(now), over), Math.Max(ahead, 1))), room.Width - keeps, facts.Wide);
        }

        void Row(double y, double height, double barY, double barHeight, EventRow row, bool over, string? colour, string time, CalendarEvent? opens)
        {
            var item = opens ?? row.Event;
            var button = joins && row.Joins ? CardForms.Of(EventRowLayout.JoinWidth) : 0;
            if (item is not null)
            {
                sheet.Add(new BoardFill(new GraphBox(room.X, Math.Min(y, barY), room.Width, Math.Max(height, barHeight)), BoardPaint.Role, Opens: item));
            }

            sheet.Add(row.Birthday is not null
                ? new BoardFill(new GraphBox(room.X + times, barY, Mark, barHeight), BoardPaint.Role, ColourRole.TextTertiary, Radius: 3)
                : new BoardFill(new GraphBox(room.X + times, barY, Mark, barHeight), BoardPaint.Calendar, Colour: colour, Opacity: over ? DayTrack.OverShade : 1, Radius: Math.Min(3, barHeight / 2)));
            var (quiet, strong) = over ? (ColourRole.TextTertiary, ColourRole.TextTertiary) : (ColourRole.TextSecondary, ColourRole.TextPrimary);
            if (times > 0 && facts.Wide(time, FamilyType.Caption) <= times)
            {
                sheet.Text(room.X, y + ((height - BoardSheet.Caption) / 2), times, FamilyType.Caption, [new EventPiece(time, quiet)], opens: item);
            }

            sheet.Text(name, y, room.X + room.Width - name - (button > 0 ? button + FamilySpace.S2 : 0), FamilyType.Body, [new EventPiece(row.Name, strong)], opens: item);
            if (button > 0)
            {
                var tall = CardForms.Of(EventRowLayout.JoinHeight);
                sheet.Add(new BoardJoin(new GraphBox(room.X + room.Width - button, y + ((height - tall) / 2), button, tall), row));
            }
        }
    }
}
