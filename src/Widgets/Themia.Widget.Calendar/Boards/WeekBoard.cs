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
/// [S-22920]..[S-22922] The week across, a column a day: its events down its hours with their start and name, the same as blocks where they have no
/// room, and the week strip's hours booked as bars. Hairlines between the days and at the hours ([S-22928]). No ground behind a day, nothing written on a block. Pure.
/// </summary>
public static class WeekBoard
{
    /// <summary>[S-22921] The least width of a day whose events have names, and their least height; a smaller week is the week of blocks.</summary>
    private const double NameWide = 56, NamesHigh = 150;

    /// <summary>The room a card's letters need under their columns.</summary>
    private const double LettersFrom = 36;

    private const double PastShade = 0.5;

    /// <summary>[S-24282] A whole-day bar without its name: as thick as the month's marks, a hairline of air under it.</summary>
    private const double Thin = MonthCard.Mark, ThinRow = Thin + 1;

    /// <summary>[S-22920] The <paramref name="days"/> of a week in <paramref name="room"/>, with its events' names where <paramref name="names"/> and the room has them.</summary>
    public static IReadOnlyList<BoardPart> Of(BoardFacts facts, IReadOnlyList<DateOnly> days, bool names, DayHours hours, GraphBox room)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(days);
        var sheet = new BoardSheet();
        if (names && Unit(days, room.Width) >= CardForms.Of(NameWide) && room.Height >= CardForms.Of(NamesHigh))
        {
            Names(sheet, facts, days, hours, room);
        }
        else
        {
            Blocks(sheet, facts, days, hours, room);
        }

        return sheet.Parts;
    }

    private const double DayGap = 10;

    /// <summary>[S-22921] How wide a day with names is in <paramref name="width"/>: every day the same, in whole DIPs.</summary>
    private static double Unit(IReadOnlyList<DateOnly> days, double width) => Math.Floor((width - ((days.Count - 1) * DayGap)) / days.Count);

    /// <summary>[S-22926] The days of the seven from <paramref name="first"/> that are shown (<see cref="AlarmDays"/>' mask).</summary>
    public static IReadOnlyList<DateOnly> Shown(DateOnly first, int mask) => [.. Days(first).Where(d => AlarmDays.Has(mask, d.DayOfWeek))];

    /// <summary>[S-22926] The facts with the events of <paramref name="days"/> alone.</summary>
    public static BoardFacts Of(BoardFacts facts, IReadOnlyList<DateOnly> days)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(days);
        return facts with { Events = [.. facts.Events.Where(e => days.Any(d => CalendarRules.OccursOn(e, d, facts.Scope.Zone)))] };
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

    /// <summary>[S-22925] The day's events in <paramref name="hours"/>: one outside them stands at their edge, but what is left of the night before is not said again.</summary>
    private static List<CalendarEvent> Counted(BoardFacts facts, DateOnly day, DayHours hours)
        => [.. Counted(facts, day).Where(e => CalendarRules.StartDay(e, facts.Scope.Zone) == day || DaySpan.Hour(e.End, day, facts.Scope.Zone) > hours.From)];

    private static List<CalendarEvent> Counted(BoardFacts facts, DateOnly day) => [.. BusyTime.Timed(facts.Events, day, facts.Scope.Zone).Where(BusyTime.Counts)];

    /// <summary>The days' columns over their letters, each day's room a click chooses; returns where their graphs stand.</summary>
    private static GraphBox[] Columns(BoardSheet sheet, BoardFacts facts, IReadOnlyList<DateOnly> days, GraphBox room)
    {
        var gap = room.Width >= CardForms.Of(176) ? 6 : room.Width >= CardForms.Of(70) ? 4 : room.Width >= 28 ? 1 : 0;
        var wide = (room.Width - ((days.Count - 1) * gap)) / days.Count;
        var letters = room.Height >= CardForms.Of(LettersFrom) && wide >= CardForms.Of(8);
        var high = room.Height - (letters ? BoardSheet.Caption + 2 : 0);
        var columns = new GraphBox[days.Count];
        for (var i = 0; i < days.Count; i++)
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
    private static bool Nothing(BoardSheet sheet, BoardFacts facts, IReadOnlyList<DateOnly> days, GraphBox[] columns)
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

    private static void Blocks(BoardSheet sheet, BoardFacts facts, IReadOnlyList<DateOnly> days, DayHours hours, GraphBox room)
    {
        var columns = Columns(sheet, facts, days, room);
        if (Nothing(sheet, facts, days, columns))
        {
            return;
        }

        // [S-24282] What lasts whole days is a thin line over the hours, on through all its days; the hours have the rest.
        var whole = WholeDays.Of(facts.Events, days, facts.Scope.Zone);
        if (whole.Rows > 0)
        {
            double Top(int row) => room.Y + (row * ThinRow);
            foreach (var bar in whole.Bars)
            {
                var from = columns[bar.First].X;
                sheet.Add(new BoardFill(new GraphBox(from, Top(bar.Row), columns[bar.Last].X + columns[bar.Last].Width - from, Thin), BoardPaint.Calendar, Colour: facts.Scope.Colour(bar.Event), Opacity: facts.Over(bar.Event) ? PastShade : 1, Radius: 1, Opens: bar.Event));
            }

            foreach (var more in whole.More)
            {
                sheet.Add(new BoardMore(new GraphBox(columns[more.Day].X, Top(WholeDays.Most - 1), columns[more.Day].Width, Thin), days[more.Day], more.Events, Said: false));
            }

            var band = (whole.Rows * ThinRow) + 1;
            columns = [.. columns.Select(c => c with { Y = c.Y + band, Height = Math.Max(1, c.Height - band) })];
        }

        // [S-22928] Behind the blocks, where they are wide and high enough to be read by the hour.
        if (room.Width >= CardForms.Of(176) && columns[0].Height >= 5 * BoardSheet.Caption)
        {
            var half = columns.Length > 1 ? (columns[1].X - columns[0].X - columns[0].Width) / 2 : 0;
            Grid(sheet, hours, columns[0] with { X = room.X, Width = room.Width }, [.. columns.Select(c => (c.X - half, c.X + c.Width + half))], [.. days.Select(_ => Array.Empty<(double, double)>())], scaled: false);
        }

        for (var i = 0; i < days.Count; i++)
        {
            var (day, column) = (days[i], columns[i]);
            double At(double hour) => hours.At(hour) * column.Height;
            var events = Counted(facts, day, hours);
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
            if (day == facts.Today && hours.Holds(now))
            {
                sheet.Add(new BoardFill(new GraphBox(column.X - 2, column.Y + Math.Min(At(now), column.Height - 1) - 1, column.Width + 4, 2), BoardPaint.Role, ColourRole.TextPrimary, Radius: 1));
            }
        }
    }

    // ---- with names --------------------------------------------------------------------------------------

    private static void Names(BoardSheet sheet, BoardFacts facts, IReadOnlyList<DateOnly> days, DayHours hours, GraphBox room)
    {
        const double gap = DayGap, bar = 6, text = 12;
        var caption = BoardSheet.Caption;
        var head = BoardSheet.LineOf(FamilyType.Body) + 6;

        // [S-24282] What lasts whole days stands in low rows of its own under the days' heads, in every day's room; without any the hours begin there.
        var counted = days.ToDictionary(d => d, d => Counted(facts, d, hours));
        var whole = WholeDays.Of(facts.Events, days, facts.Scope.Zone);
        var top = room.Y + head + (whole.Rows > 0 ? (whole.Rows * caption) + FamilySpace.S1 : 0);
        var high = room.Y + room.Height - top;
        double At(double hour) => hours.At(hour) * high;

        // The hours at the left where the days beside them still hold their names.
        var gutter = ScaleWide(facts, hours);
        if (Unit(days, room.Width - gutter) >= CardForms.Of(NameWide))
        {
            Scale(sheet, facts, hours, new GraphBox(room.X, top, gutter, high));
        }
        else
        {
            gutter = 0;
        }

        var unit = Unit(days, room.Width - gutter);

        // One wording of the times in the whole week: without AM and PM where one of them would not fit a day.
        var fullTimes = counted.Values.SelectMany(d => d).All(e => facts.Wide(ScheduleWords.Clock(facts.Locale, e.Start, facts.Scope.Zone), FamilyType.Caption) + 1 <= unit - text);
        var x = room.X + gutter;
        var columns = new List<(double X, double Wide)>();
        var taken = new List<List<(double From, double To)>>();
        foreach (var day in days)
        {
            var today = day == facts.Today;
            var wide = unit;
            columns.Add((x, wide));
            taken.Add([]);
            sheet.Add(new BoardDay(new GraphBox(x, room.Y, wide, room.Height), day));
            var name = $"{LocaleFormat.WeekdayName(facts.Locale, day.DayOfWeek, NameWidth.Short)} {LocaleFormat.Integer(facts.Locale, day.Day)}";
            sheet.Text(x, room.Y, wide, FamilyType.Body, [new EventPiece(name, day < facts.Today ? ColourRole.TextTertiary : ColourRole.TextPrimary, today)]);
            var events = counted[day];
            // Its start over its name; a day with too many for that says both on one line.
            var over = events.Count * ((2 * caption) + 1) <= high;
            var blocks = BoardHours.Place([.. events.Select(e => (At(DaySpan.Hour(e.Start, day, facts.Scope.Zone)), At(DaySpan.Hour(e.End > e.Start ? e.End : e.Start, day, facts.Scope.Zone))))], ((over ? 2 : 1) * caption) + 1, high);
            for (var i = 0; i < events.Count; i++)
            {
                var next = i + 1 < events.Count ? blocks[i + 1].Top : high;
                if (blocks[i].Top < 0)
                {
                    continue; // more than the column holds a line of
                }

                // What began the day before has no start on this one.
                var began = CalendarRules.StartDay(events[i], facts.Scope.Zone) == day;
                var free = next - blocks[i].Top;
                Event(events[i], top + blocks[i].Top, Math.Min(Math.Max(bar, blocks[i].True), free - 1), facts.Over(events[i]),
                    over ? Math.Clamp((int)(free / caption) - (began ? 1 : 0), 1, 2) : 1, began ? events[i].Start : null, over);
            }

            var now = DaySpan.Hour(facts.Scope.Now, day, facts.Scope.Zone);
            if (today && hours.Holds(now))
            {
                sheet.NowLine(x, top + At(now), wide, facts.Wide);
            }

            x += wide + gap;

            void Event(CalendarEvent e, double y, double tall, bool past, int most, DateTimeOffset? starts, bool own)
            {
                var room = wide - text;
                var said = Named(facts, e);
                var (first, second) = (past ? ColourRole.TextTertiary : ColourRole.TextPrimary, past ? ColourRole.TextTertiary : ColourRole.TextSecondary);
                var brief = starts is { } s ? ScheduleWords.Brief(facts.Locale, s, facts.Scope.Zone) : string.Empty;
                var time = !own || starts is not { } at ? string.Empty : fullTimes ? ScheduleWords.Clock(facts.Locale, at, facts.Scope.Zone) : brief;
                var above = time.Length > 0 ? 1 : 0;
                var folds = Math.Min(most, CardWords.Lines(said, room, t => facts.Wide(t, FamilyType.Caption)));

                // A bar shorter than its line stands in the line's middle.
                var words = (above + folds) * caption;
                taken[^1].Add((y, y + Math.Max(tall, words)));
                sheet.Add(new BoardFill(new GraphBox(x, y, wide, Math.Max(tall, words)), BoardPaint.Role, Opens: e));
                sheet.Add(new BoardFill(new GraphBox(x, tall < caption ? y + ((caption - tall) / 2) : y, bar, tall), BoardPaint.Calendar, Colour: facts.Scope.Colour(e), Opacity: past ? PastShade : 1, Radius: Math.Min(3, tall / 2), Of: e));
                var line = y - (tall < caption ? 0 : 1);
                if (above > 0)
                {
                    sheet.Text(x + text, line, room, FamilyType.Caption, [new EventPiece(time, second)], opens: e);
                }

                EventPiece[] name = above == 0 && brief.Length > 0 ? [new(brief + " ", second), new(said, first)] : [new(said, first)];
                sheet.Text(x + text, line + (above * caption), room, FamilyType.Caption, name, lines: folds, opens: e);
            }
        }

        Grid(sheet, hours, room with { Y = top, Height = high }, [.. columns.Select(c => (c.X - (gap / 2), c.X + c.Wide + (gap / 2)))], taken, gutter > 0);

        // Over the days' rooms: a bar goes on through all of its days.
        foreach (var item in whole.Bars)
        {
            var (e, past) = (item.Event, facts.Over(item.Event));
            var from = columns[item.First].X;
            var y = room.Y + head + (item.Row * caption);
            var length = columns[item.Last].X + columns[item.Last].Wide - from;
            sheet.Add(new BoardFill(new GraphBox(from, y, length, caption - 1), BoardPaint.Role, ColourRole.Subtle, Opens: e));
            sheet.Add(new BoardFill(new GraphBox(from, y, FamilyShape.Stroke, caption - 1), BoardPaint.Calendar, Colour: facts.Scope.Colour(e), Opacity: past ? PastShade : 1, Of: e));
            sheet.Text(from + bar, y, length - bar - 2, FamilyType.Caption, [new EventPiece(Named(facts, e), past ? ColourRole.TextTertiary : ColourRole.TextPrimary)], opens: e);
        }

        foreach (var more in whole.More)
        {
            sheet.Add(new BoardMore(new GraphBox(columns[more.Day].X, room.Y + head + ((WholeDays.Most - 1) * caption), columns[more.Day].Wide, caption), days[more.Day], more.Events, Said: true));
        }
    }

    private static string Named(BoardFacts facts, CalendarEvent e) => string.IsNullOrWhiteSpace(e.Subject) ? Strings.Get(facts.Locale, Str.Calendar_NoTitle) : e.Subject.Trim();

    /// <summary>[S-22925] [S-24012] The full hours at the left, from the first one on; the day's end at the foot where their step meets it.</summary>
    private static void Scale(BoardSheet sheet, BoardFacts facts, DayHours hours, GraphBox room)
    {
        var (caption, high) = (BoardSheet.Caption, room.Height);
        var step = Step(hours, high);
        for (var hour = (int)Math.Ceiling(hours.From); hour <= hours.To; hour += step)
        {
            sheet.Text(room.X, room.Y + Math.Min(hours.At(hour) * high, high - caption), room.Width, FamilyType.Caption, ScheduleWords.Hour(facts.Locale, hour), ColourRole.TextTertiary);
        }
    }

    /// <summary>[S-22925] How many hours stand between two said (and two lines), <paramref name="high"/> for them all.</summary>
    private static int Step(DayHours hours, double high)
        => new[] { 1, 2, 3, 4, 6, 12 }.FirstOrDefault(s => high * s / (hours.To - hours.From) >= 2.5 * BoardSheet.Caption, 24);

    /// <summary>
    /// [S-22928] The grid behind the week, in <paramref name="room"/>: a hairline between two <paramref name="days"/> (before the first too where the
    /// hours stand there, <paramref name="scaled"/>) and one at each hour the scale says, never through what is <paramref name="taken"/> of a day.
    /// </summary>
    private static void Grid(BoardSheet sheet, DayHours hours, GraphBox room, IReadOnlyList<(double From, double To)> days, IReadOnlyList<IReadOnlyList<(double From, double To)>> taken, bool scaled)
    {
        var (left, right) = (room.X, room.X + room.Width);
        for (var i = scaled ? 0 : 1; i < days.Count; i++)
        {
            Line(new GraphBox(Math.Round(days[i].From), room.Y, FamilyShape.Hairline, room.Height));
        }

        var step = Step(hours, room.Height);
        for (var hour = (int)Math.Ceiling(hours.From); hour < hours.To; hour += step)
        {
            var y = Math.Round(room.Y + (hours.At(hour) * room.Height));
            double? from = scaled ? left : null;
            for (var i = 0; i < days.Count; i++)
            {
                if (taken[i].Any(t => y > t.From + 1 && y < t.To - 1))
                {
                    End(days[i].From);
                }
                else
                {
                    from ??= Math.Max(left, days[i].From);
                }
            }

            End(right);

            void End(double to)
            {
                if (from is { } start && to > start)
                {
                    Line(new GraphBox(start, y, to - start, FamilyShape.Hairline));
                }

                from = null;
            }
        }

        void Line(GraphBox box) => sheet.Add(new BoardFill(box, BoardPaint.Role, ColourRole.Track));
    }

    private static double ScaleWide(BoardFacts facts, DayHours hours)
        => Math.Ceiling(Enumerable.Range((int)Math.Ceiling(hours.From), (int)hours.To - (int)Math.Ceiling(hours.From) + 1).Max(h => facts.Wide(ScheduleWords.Hour(facts.Locale, h), FamilyType.Caption))) + FamilySpace.S2;
}
