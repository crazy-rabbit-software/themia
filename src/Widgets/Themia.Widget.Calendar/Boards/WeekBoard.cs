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
/// [S-22920]..[S-22922] The week across, a column a day: its events as blocks down the hours, the same with their names in a card with the room for
/// them, and the week strip's hours booked as bars. No ground behind a day, nothing written on a block. Pure.
/// </summary>
public static class WeekBoard
{
    /// <summary>[S-22921] The least room of the week with names; a smaller one is the week of blocks.</summary>
    private const double NamesWide = 540, NamesHigh = 200;

    /// <summary>The room a card's letters need under their columns.</summary>
    private const double LettersFrom = 36;

    private const double PastShade = 0.5, WholeShade = 0.55;

    /// <summary>[S-22920] The week from <paramref name="first"/> in <paramref name="room"/>, with its events' names where <paramref name="names"/> and the room has them.</summary>
    public static IReadOnlyList<BoardPart> Of(BoardFacts facts, DateOnly first, bool names, GraphBox room)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var sheet = new BoardSheet();
        if (names && room.Width >= CardForms.Of(NamesWide) && room.Height >= CardForms.Of(NamesHigh))
        {
            Names(sheet, facts, Days(first), room);
        }
        else
        {
            Blocks(sheet, facts, Days(first), room);
        }

        return sheet.Parts;
    }

    /// <summary>[S-22922] The week strip: how long each day is booked, by calendar, the busiest day as high as the room.</summary>
    public static IReadOnlyList<BoardPart> Strip(BoardFacts facts, DateOnly first, GraphBox room)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var sheet = new BoardSheet();
        var days = Days(first);
        var booked = days.Select(d => BusyTime.BookedBySource(facts.Events, d, facts.Scope.Zone)).ToList();
        var most = Math.Max(1, booked.Max(d => d.Sum(s => s.Time.TotalHours)));
        var columns = Columns(sheet, facts, days, room);
        if (Nothing(sheet, facts, days, columns))
        {
            return sheet.Parts;
        }

        for (var i = 0; i < days.Length; i++)
        {
            var column = columns[i];
            var past = days[i] < facts.Today;
            var foot = column.Y + column.Height;
            if (Whole(facts, days[i]).FirstOrDefault() is { } whole)
            {
                var mark = Math.Min(3, column.Height);
                sheet.Add(new BoardFill(new GraphBox(column.X, foot - mark, column.Width, mark), BoardPaint.Calendar, Colour: facts.Scope.Colour(whole), Opacity: past ? PastShade : 1, Radius: 1));
                foot -= mark + 1;
            }

            var unit = Math.Max(0, foot - column.Y) / most;
            foreach (var (source, time) in booked[i])
            {
                var tall = Math.Max(2, time.TotalHours * unit);
                var colour = facts.Events.FirstOrDefault(e => e.SourceIndex == source) is { } e ? facts.Scope.Colour(e) : null;
                sheet.Add(new BoardFill(new GraphBox(column.X, foot - tall, column.Width, Math.Max(1, tall - (foot < column.Y + column.Height ? 1 : 0))), BoardPaint.Calendar, Colour: colour, Opacity: past ? PastShade : 1, Radius: 2));
                foot -= tall;
            }
        }

        return sheet.Parts;
    }

    /// <summary>[S-22923] What the title bar says beside the week: how long is still to come of it, of another week how long it is booked; "Free" with nothing.</summary>
    public static string Phrase(BoardFacts facts, DateOnly first)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var last = first.AddDays(6);
        if (facts.Today < first || facts.Today > last)
        {
            return Booked(facts, first);
        }

        var left = BusyTime.Left(facts.Events, facts.Today, last, facts.Scope.Now, facts.Scope.Zone).Time;
        return left > TimeSpan.Zero ? ScheduleWords.Length(facts.Locale, left)
            : (facts.Events.Any(e => BusyTime.Counts(e) && days(e)) ? CalendarStr.Calendar_Board_DoneShort : CalendarStr.Calendar_Board_FreeDay).Text(facts.Locale);

        bool days(CalendarEvent e) => Days(first).Any(d => CalendarRules.OccursOn(e, d, facts.Scope.Zone));
    }

    /// <summary>[S-22923] How long the week is booked: the strip's.</summary>
    public static string Booked(BoardFacts facts, DateOnly first)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var (from, to) = CalendarRules.FetchWindow(first, first.AddDays(6), facts.Scope.Zone);
        var booked = BusyTime.Booked(facts.Events, from, to);
        return booked > TimeSpan.Zero ? ScheduleWords.Length(facts.Locale, booked) : CalendarStr.Calendar_Board_FreeDay.Text(facts.Locale);
    }

    private static DateOnly[] Days(DateOnly first) => [.. Enumerable.Range(0, 7).Select(first.AddDays)];

    private static IEnumerable<CalendarEvent> Whole(BoardFacts facts, DateOnly day)
        => facts.Events.Where(e => e.AllDay && !e.Declined && CalendarRules.OccursOn(e, day, facts.Scope.Zone));

    private static List<CalendarEvent> Counted(BoardFacts facts, DateOnly day) => [.. BusyTime.Timed(facts.Events, day, facts.Scope.Zone).Where(BusyTime.Counts)];

    /// <summary>The hours the days share: a working day at the least, widened to every event.</summary>
    private static (double First, double End) Hours(BoardFacts facts, DateOnly[] days)
    {
        var counted = facts.Events.Where(BusyTime.Counts).ToList();
        if (!days.Any(d => counted.Any(e => CalendarRules.OccursOn(e, d, facts.Scope.Zone))))
        {
            return (DayBoard.BarHours.First, DayBoard.BarHours.End);
        }

        var (first, end) = BoardHours.Of(counted, days, facts.Scope.Zone);
        return (Math.Min(first, 9), Math.Max(end, 17));
    }

    /// <summary>The days' columns over their letters, each day's room a click chooses; returns where their graphs stand.</summary>
    private static GraphBox[] Columns(BoardSheet sheet, BoardFacts facts, DateOnly[] days, GraphBox room)
    {
        var gap = room.Width >= CardForms.Of(176) ? 6 : room.Width >= CardForms.Of(70) ? 4 : room.Width >= 28 ? 1 : 0;
        var wide = (room.Width - (6 * gap)) / 7;
        var letters = room.Height >= CardForms.Of(LettersFrom) && wide >= CardForms.Of(8);
        var high = room.Height - (letters ? BoardSheet.Caption + 2 : 0);
        var columns = new GraphBox[7];
        for (var i = 0; i < 7; i++)
        {
            // Every edge on a whole DIP, so no column is wider by more than one.
            var left = Math.Round(room.X + (i * (wide + gap)));
            columns[i] = new GraphBox(left, room.Y, Math.Max(1, Math.Round(room.X + (i * (wide + gap)) + wide) - left), high);
            sheet.Add(new BoardDay(new GraphBox(left, room.Y, columns[i].Width + gap, room.Height), days[i]));
            if (letters)
            {
                var today = days[i] == facts.Today;
                var letter = LocaleFormat.WeekdayName(facts.Locale, days[i].DayOfWeek, NameWidth.Narrow);
                sheet.Text(left - (gap / 2), room.Y + room.Height - BoardSheet.Caption, columns[i].Width + gap, FamilyType.Caption, [new EventPiece(letter, today ? ColourRole.TextPrimary : ColourRole.TextSecondary, today)], BoardAlign.Centre);
            }
        }

        return columns;
    }

    /// <summary>[S-22924] A week with nothing in it is a quiet dash a day, in every size: a card is never blank. False with an event.</summary>
    private static bool Nothing(BoardSheet sheet, BoardFacts facts, DateOnly[] days, GraphBox[] columns)
    {
        if (days.Any(d => Counted(facts, d).Count > 0 || Whole(facts, d).Any()))
        {
            return false;
        }

        foreach (var column in columns)
        {
            sheet.Add(new BoardFill(new GraphBox(column.X, column.Y + Math.Max(0, Math.Floor((column.Height - 2) / 2)), column.Width, Math.Min(2, column.Height)), BoardPaint.Role, ColourRole.TextTertiary, Radius: 1));
        }

        return true;
    }

    private static void Blocks(BoardSheet sheet, BoardFacts facts, DateOnly[] days, GraphBox room)
    {
        var (first, end) = Hours(facts, days);
        var columns = Columns(sheet, facts, days, room);
        if (Nothing(sheet, facts, days, columns))
        {
            return;
        }

        for (var i = 0; i < 7; i++)
        {
            var (day, column) = (days[i], columns[i]);
            double At(double hour) => Math.Clamp((hour - first) / (end - first), 0, 1) * column.Height;
            foreach (var whole in Whole(facts, day).Take(1))
            {
                sheet.Add(new BoardFill(column, BoardPaint.Calendar, Colour: facts.Scope.Colour(whole), Opacity: day < facts.Today ? PastShade * WholeShade : WholeShade, Radius: Math.Min(3, column.Width / 3), Opens: whole));
            }

            var events = Counted(facts, day);
            List<(double From, double To)> spans = [.. events.Select(e => (At(DaySpan.Hour(e.Start, day, facts.Scope.Zone)), At(DaySpan.Hour(e.End > e.Start ? e.End : e.Start, day, facts.Scope.Zone))))];
            var lanes = BoardLanes.Of(spans);
            for (var j = 0; j < events.Count; j++)
            {
                var (from, to) = spans[j];
                var tall = Math.Max(3, to - from - 1);
                var lane = column.Width / lanes[j].Lanes;
                sheet.Add(new BoardFill(
                    new GraphBox(column.X + (lanes[j].Lane * lane), column.Y + Math.Min(from, column.Height - tall), Math.Max(1, lane - (lanes[j].Lanes > 1 ? 1 : 0)), tall),
                    BoardPaint.Calendar, Colour: facts.Scope.Colour(events[j]), Opacity: facts.Over(events[j]) ? PastShade : 1, Radius: Math.Min(3, tall / 2), Opens: events[j]));
            }

            var now = DaySpan.Hour(facts.Scope.Now, day, facts.Scope.Zone);
            if (day == facts.Today && now >= first && now <= end)
            {
                sheet.Add(new BoardFill(new GraphBox(column.X - 2, column.Y + Math.Min(At(now), column.Height - 1) - 1, column.Width + 4, 2), BoardPaint.Role, ColourRole.TextPrimary, Radius: 1));
            }
        }
    }

    // ---- with names --------------------------------------------------------------------------------------

    private static void Names(BoardSheet sheet, BoardFacts facts, DateOnly[] days, GraphBox room)
    {
        const double gap = 10, bar = 6, text = 12;
        var caption = BoardSheet.Caption;
        var (first, end) = Hours(facts, days);
        string Clock(int hour) => LocaleFormat.Time(facts.Locale, new TimeOnly(hour % 24, 0)).Replace(":00", string.Empty, StringComparison.Ordinal);
        string Hour(int hour) => Clock(hour) is var said && said.Any(c => !char.IsDigit(c)) ? said : LocaleFormat.Time(facts.Locale, new TimeOnly(hour % 24, 0));
        var gutter = Math.Ceiling(new[] { 10, 12, 20 }.Max(h => facts.Wide(Hour(h), FamilyType.Caption))) + FamilySpace.S2;
        var head = BoardSheet.LineOf(FamilyType.Body) + 6;

        // What lasts whole days fills its day's column, and where that day has events too it is a line over them, in every day's room.
        var lines = days.Max(d => Counted(facts, d).Count > 0 ? Math.Min(2, Whole(facts, d).Count()) : 0);
        var top = room.Y + head + (lines * (caption + 2));
        var high = room.Y + room.Height - top;
        double At(double hour) => Math.Clamp((hour - first) / (end - first), 0, 1) * high;
        for (var hour = (int)Math.Ceiling(first / 3) * 3; hour < end; hour += 3)
        {
            if (At(hour) + caption <= high + 2)
            {
                sheet.Text(room.X, top + At(hour) - 2, gutter, FamilyType.Caption, Hour(hour), ColourRole.TextTertiary);
            }
        }

        // Today's column is wider: its names are the ones read.
        var has = days.Contains(facts.Today);
        var unit = (room.Width - gutter - (6 * gap)) / (has ? 7.5 : 7);
        var x = room.X + gutter;
        foreach (var day in days)
        {
            var today = day == facts.Today;
            var wide = Math.Floor(today ? unit * 1.5 : unit);
            sheet.Add(new BoardDay(new GraphBox(x, room.Y, wide, room.Height), day));
            var name = $"{LocaleFormat.WeekdayName(facts.Locale, day.DayOfWeek, NameWidth.Short)} {LocaleFormat.Integer(facts.Locale, day.Day)}";
            sheet.Text(x, room.Y, wide, FamilyType.Body, [new EventPiece(name, day < facts.Today ? ColourRole.TextTertiary : ColourRole.TextPrimary, today)]);
            var events = Counted(facts, day);
            var whole = Whole(facts, day).ToList();
            if (events.Count == 0)
            {
                foreach (var e in whole.Take(1))
                {
                    Event(e, room.Y + head, room.Y + room.Height - (room.Y + head), day < facts.Today, 3);
                }
            }
            else
            {
                for (var i = 0; i < Math.Min(2, whole.Count); i++)
                {
                    Event(whole[i], room.Y + head + (i * (caption + 2)), caption, day < facts.Today, 1);
                }
            }

            var blocks = BoardHours.Place([.. events.Select(e => (At(DaySpan.Hour(e.Start, day, facts.Scope.Zone)), At(DaySpan.Hour(e.End > e.Start ? e.End : e.Start, day, facts.Scope.Zone))))], caption + 1, high);
            for (var i = 0; i < events.Count; i++)
            {
                var next = i + 1 < events.Count ? blocks[i + 1].Top : high;
                if (blocks[i].Top < 0)
                {
                    continue; // more than the column holds a line of
                }

                var free = next - blocks[i].Top;
                Event(events[i], top + blocks[i].Top, Math.Min(Math.Max(bar, blocks[i].True), free - 1), facts.Over(events[i]), Math.Clamp((int)(free / caption), 1, 2));
            }

            var now = DaySpan.Hour(facts.Scope.Now, day, facts.Scope.Zone);
            if (today && now >= first && now <= end)
            {
                sheet.NowLine(x, top + At(now), wide, facts.Wide);
            }

            x += wide + gap;

            void Event(CalendarEvent e, double y, double tall, bool past, int most)
            {
                var room = wide - text;
                var said = string.IsNullOrWhiteSpace(e.Subject) ? Strings.Get(facts.Locale, Str.Calendar_NoTitle) : e.Subject.Trim();
                var folds = Math.Min(most, CardWords.Lines(said, room, t => facts.Wide(t, FamilyType.Caption)));

                // A bar shorter than its line stands in the line's middle.
                var words = folds * caption;
                sheet.Add(new BoardFill(new GraphBox(x, y, wide, Math.Max(tall, words)), BoardPaint.Role, Opens: e));
                sheet.Add(new BoardFill(new GraphBox(x, tall < caption ? y + ((caption - tall) / 2) : y, bar, tall), BoardPaint.Calendar, Colour: facts.Scope.Colour(e), Opacity: past ? PastShade : 1, Radius: Math.Min(3, tall / 2)));
                sheet.Text(x + text, y - (tall < caption ? 0 : 1), room, FamilyType.Caption, [new EventPiece(said, past ? ColourRole.TextTertiary : ColourRole.TextPrimary)], lines: folds, opens: e);
            }
        }
    }
}
