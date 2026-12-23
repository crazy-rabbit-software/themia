using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Calendar.Boards;

/// <summary>
/// [S-21890]..[S-21894] The week calendar in every box: each of its days as a track over the same hours, so the room left in the week is seen at a
/// glance; and, as its second style from 770 by 300, the week's hours. Pure.
/// </summary>
public static class WeekBoard
{
    /// <summary>[S-21893] The least body the hours are drawn in; under it the week is its tracks.</summary>
    public const double HoursWidth = 770, HoursHeight = 270;

    /// <summary>[S-21893] An hour of the week's hours is from this to this high.</summary>
    public const double LeastHour = 32, MostHour = 80;

    /// <summary>[S-21892] From how wide a day's names stand under its track in rows; narrower, from this height, a day has a line of its own over it.</summary>
    public const double NamedRows = 380, TallWeek = 324;

    /// <summary>[S-21890] The board of the week from <paramref name="first"/> in a body <paramref name="width"/> by <paramref name="height"/>, the title bar not counted.</summary>
    public static IReadOnlyList<BoardPart> Of(BoardFacts facts, DateOnly first, bool hours, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var sheet = new BoardSheet();
        DateOnly[] days = [.. Enumerable.Range(0, CalendarSizing.WeekDays).Select(first.AddDays)];
        if (hours && width >= BoardSheet.Of(HoursWidth) && height >= BoardSheet.Of(HoursHeight))
        {
            new WeekHours(sheet, facts, days, width, height).Draw();
        }
        else
        {
            new Tracks(sheet, facts, days, width, height).Draw();
        }

        return sheet.Parts;
    }

    /// <summary>[S-21891] The time the week still has booked, or of a week gone by or to come all it has.</summary>
    private static (TimeSpan Time, bool ToCome) Booked(BoardFacts facts, IReadOnlyList<DateOnly> days)
    {
        if (facts.Today > days[^1])
        {
            var (from, to) = CalendarRules.FetchWindow(days[0], days[^1], facts.Scope.Zone);
            return (BusyTime.Booked(facts.Events, from, to), false);
        }

        return (BusyTime.Left(facts.Events, days[0], days[^1], facts.Scope.Now, facts.Scope.Zone).Time, true);
    }

    /// <summary>[S-21891] "5h 15m to come"; of a week gone by "12h 30m booked"; "Nothing this week" where it has nothing.</summary>
    private static string Said(BoardFacts facts, IReadOnlyList<DateOnly> days, string? length = null)
    {
        var (time, coming) = Booked(facts, days);
        if (time > TimeSpan.Zero)
        {
            var said = length ?? ScheduleWords.Length(facts.Locale, time);
            return coming ? Strings.Format(facts.Locale, Str.Schedule_ToCome, ("time", said)) : CalendarStr.Calendar_Board_Booked.Format(facts.Locale, ("time", said));
        }

        var had = coming && facts.Events.Any(e => BusyTime.Counts(e) && days.Any(d => CalendarRules.OccursOn(e, d, facts.Scope.Zone)));
        return (had ? CalendarStr.Calendar_Board_WeekDone : CalendarStr.Calendar_Board_WeekEmpty).Text(facts.Locale);
    }

    /// <summary>
    /// [S-21891] What the title bar says beside the week: the time to come, and with <paramref name="overlap"/> (a bar from 460 wide) the first
    /// overlap still to come before it, "Overlap Thu 14:30", in the attention colour.
    /// </summary>
    public static IReadOnlyList<EventPiece> Figure(BoardFacts facts, DateOnly first, bool overlap)
    {
        ArgumentNullException.ThrowIfNull(facts);
        DateOnly[] days = [.. Enumerable.Range(0, CalendarSizing.WeekDays).Select(first.AddDays)];
        var figure = new EventPiece(Said(facts, days), ColourRole.TextSecondary);
        var clash = overlap
            ? BusyTime.Overlaps(facts.Events).Select(o => o.Later).FirstOrDefault(e => !facts.Over(e) && CalendarRules.StartDay(e, facts.Scope.Zone) is var on && on >= days[0] && on <= days[^1])
            : null;
        if (clash is null)
        {
            return [figure];
        }

        var words = CalendarStr.Calendar_Board_Overlap.Format(facts.Locale, ("day", LocaleFormat.WeekdayName(facts.Locale, CalendarRules.StartDay(clash, facts.Scope.Zone).DayOfWeek, NameWidth.Short)),
            ("time", ScheduleWords.Clock(facts.Locale, clash.Start, facts.Scope.Zone)));
        return [new EventPiece(words, ColourRole.Caution), new EventPiece(ScheduleWords.Dot, ColourRole.TextSecondary), figure];
    }

    /// <summary>A day's name and number as the tracks and the hours head it: today strong on the accent's pill, past days quiet.</summary>
    private static void DayName(BoardSheet sheet, BoardFacts facts, DateOnly day, double x, double number, double y)
    {
        var (past, today) = (day < facts.Today, day == facts.Today);
        var quiet = past ? ColourRole.TextTertiary : ColourRole.TextSecondary;
        var name = LocaleFormat.WeekdayName(facts.Locale, day.DayOfWeek, NameWidth.Short);
        sheet.Text(x, y, number - x, FamilyType.Caption, [new EventPiece(name, today ? ColourRole.TextPrimary : quiet, today)]);
        var text = LocaleFormat.Integer(facts.Locale, day.Day);
        var pill = BoardSheet.Of(22);
        if (today)
        {
            sheet.Add(new BoardFill(new GraphBox(number - BoardSheet.Of(4), y, pill, BoardSheet.Caption), BoardPaint.Role, ColourRole.Accent, Radius: BoardSheet.Caption / 2));
        }

        sheet.Text(number - BoardSheet.Of(4), y, pill, FamilyType.Caption, [new EventPiece(text, today ? ColourRole.TextOnAccent : past ? ColourRole.TextTertiary : ColourRole.TextPrimary, true)], BoardAlign.Centre);
    }

    // ---- the tracks ([S-21890], [S-21892]) ----------------------------------------------------------------------

    private sealed class Tracks(BoardSheet sheet, BoardFacts facts, DateOnly[] days, double width, double height)
    {
        private readonly DaySpan _span = DaySpan.Of(facts.Events, days, facts.Scope.Zone);

        private static double Of(double length) => BoardSheet.Of(length);

        private static double Side => BoardSheet.Side;

        private DayTrack Track(DateOnly day) => DayTrack.Of(facts.Events, day, _span, facts.Scope.Now, facts.Scope.Zone, facts.Scope.Colour);

        /// <summary>Whether a track says anything of now in a small picture: its mark would reach into the tracks beside it.</summary>
        private DayTrack Still(DateOnly day) => Track(day) with { Now = null };

        public void Draw()
        {
            if (height < Of(30) || (width < Of(100) && height < Of(48)) || width < Of(40))
            {
                Tiny();
            }
            else if (width < Of(100))
            {
                Small();
            }
            else if (height < Of(48))
            {
                Line();
            }
            else if (height < Of(90))
            {
                Low();
            }
            else if (width < Of(200) && height < Of(170))
            {
                Tile();
            }
            else if (width < Of(260) && height < Of(170) || height < Of(120))
            {
                Lettered();
            }
            else if (width < Of(260) || (width < Of(NamedRows) && height >= Of(TallWeek)))
            {
                Narrow();
            }
            else
            {
                Rows();
            }
        }

        /// <summary>The figure and the words after it: "5h 15m" and "to come".</summary>
        private (string Figure, string Words) Split(bool whole = true)
        {
            var (time, _) = Booked(facts, days);
            var said = Said(facts, days);
            if (time <= TimeSpan.Zero)
            {
                return (LocaleFormat.Integer(facts.Locale, 0), said);
            }

            var figure = ScheduleWords.Length(facts.Locale, time);
            var rest = said.Replace(figure, string.Empty, StringComparison.Ordinal).Trim();
            return (whole ? figure : BoardWords.Hours(facts.Locale, time), rest);
        }

        private void Tiny()
        {
            var (time, _) = Booked(facts, days);
            var hours = BoardWords.Hours(facts.Locale, time);
            if (time <= TimeSpan.Zero)
            {
                var none = LocaleFormat.Integer(facts.Locale, 0);
                BoardWords.Centre(sheet, width, height, facts, (Said(facts, days), string.Empty), (CalendarStr.Calendar_Board_Free.Text(facts.Locale), string.Empty), (none, none));
                return;
            }

            BoardWords.Centre(sheet, width, height, facts, (Said(facts, days, hours), hours), (hours, hours));
        }

        private void Small()
        {
            var (figure, rest) = Split();
            var line = BoardSheet.LineOf(FamilyType.BodyStrong);
            var top = Math.Round((height - line - BoardSheet.Caption) / 2);
            var room = width - FamilySpace.S1;
            var said = BoardWords.Pick([figure, Split(whole: false).Figure], FamilyType.BodyStrong, room, facts.Wide) ?? figure;
            sheet.Text(FamilySpace.S1 / 2, top, room, FamilyType.BodyStrong, said, align: BoardAlign.Centre);
            sheet.Text(FamilySpace.S1 / 2, top + line, room, FamilyType.Caption, rest, ColourRole.TextSecondary, BoardAlign.Centre);
        }

        private void Line()
        {
            var room = width - (2 * Side);
            var (figure, _) = Split();
            var said = Said(facts, days);
            var step = FamilyType.Body;
            var wide = facts.Wide(said, FamilyType.BodyStrong);
            if (wide > room)
            {
                (said, wide) = (figure, facts.Wide(figure, FamilyType.BodyStrong));
            }

            sheet.Text(Side, (height - BoardSheet.LineOf(step)) / 2, room, step, BoardWords.Around(said, figure));
            var x = Math.Max(Of(132), Side + wide + FamilySpace.S3);
            if (days.Contains(facts.Today) && width - Side - x >= Of(60))
            {
                sheet.Track(x, (height - DayTrack.Mark) / 2, width - Side - x, Track(facts.Today));
            }
        }

        /// <summary>48 to 89 high: the figure over its words at the left, beside them today by name over its track.</summary>
        private void Low()
        {
            var middle = Math.Round(height / 2);
            var narrow = width < Of(180);
            var (figure, rest) = Split();
            var longer = CalendarStr.Calendar_Board_ThisWeek.Format(facts.Locale, ("words", rest));
            double From(string said) => Side + Math.Max(facts.Wide(figure, FamilyType.BodyStrong), facts.Wide(said, FamilyType.Caption)) + (narrow ? FamilySpace.S2 : FamilySpace.S3);
            var words = !narrow && days.Contains(facts.Today) && Booked(facts, days).Time > TimeSpan.Zero && width - Side - From(longer) >= Of(80) ? longer : rest;
            var x = Math.Max(Of(narrow ? 66 : words == longer ? 124 : 80), From(words));
            var beside = days.Contains(facts.Today) && width - Side - x >= Of(40);
            var room = (beside ? x - FamilySpace.S1 : width - Side) - Side;
            sheet.Text(Side, middle - Of(20), room, FamilyType.BodyStrong, figure);
            sheet.Text(Side, middle + Of(2), room, FamilyType.Caption, words, ColourRole.TextSecondary);
            if (beside)
            {
                Now(x, middle - Of(18), width - Side - x, Of(24));
            }
        }

        /// <summary>From 100 by 90, too narrow for the days' letters: the figure over its words, under them today over its track.</summary>
        private void Tile()
        {
            var (figure, rest) = Split();
            sheet.Text(Side, Of(6), width - (2 * Side), FamilyType.BodyStrong, figure);
            sheet.Text(Side, Of(26), width - (2 * Side), FamilyType.Caption, rest, ColourRole.TextSecondary);
            if (days.Contains(facts.Today))
            {
                Now(Side, Of(48), width - (2 * Side), Of(20));
            }
        }

        /// <summary>"Today" and what is booked on it, its track <paramref name="under"/> below.</summary>
        private void Now(double x, double y, double wide, double under)
        {
            var name = Strings.Get(facts.Locale, Str.Common_Today);
            var hours = Hours(facts.Today);
            var needs = facts.Wide(hours, FamilyType.Caption);
            var both = facts.Wide(name, BoardWords.Strong) + FamilySpace.S2 + needs <= wide;
            sheet.Text(x, y, both ? wide - needs - FamilySpace.S2 : wide, FamilyType.Caption, [new EventPiece(name, ColourRole.TextPrimary, true)]);
            if (both)
            {
                sheet.Text(x + wide - needs, y, needs, FamilyType.Caption, hours, ColourRole.TextSecondary, BoardAlign.End);
            }

            sheet.Track(x, y + under, wide, Track(facts.Today));
        }

        private void Lettered()
        {
            var (figure, rest) = Split();
            var letters = Of(16);

            // The tracks have the width the words leave.
            var said = Math.Max(facts.Wide(figure, FamilyType.BodyStrong), facts.Wide(rest, FamilyType.Caption));
            var wide = Math.Floor(width - (2 * Side) - Math.Max(Of(60), said) - FamilySpace.S3);
            var x = width - Side - wide + letters;
            sheet.Text(Side, Of(8), width - wide - (2 * Side) - FamilySpace.S2, FamilyType.BodyStrong, figure);
            sheet.Text(Side, Of(28), width - wide - (2 * Side) - FamilySpace.S2, FamilyType.Caption, rest, ColourRole.TextSecondary);
            var top = Math.Round((height - (6 * 12) - 6) / 2);
            foreach (var (day, i) in days.Select((day, i) => (day, i)))
            {
                sheet.Track(x, top + (i * 12), width - Side - x, Track(day), 6);
            }

            for (var i = 0; i < days.Length; i++)
            {
                if (days[i].DayOfWeek is DayOfWeek.Monday or DayOfWeek.Wednesday or DayOfWeek.Friday)
                {
                    var today = days[i] == facts.Today;
                    sheet.Text(x - letters, top + (i * 12) + 3 - (BoardSheet.Caption / 2), letters - 2, FamilyType.Caption,
                        [new EventPiece(LocaleFormat.WeekdayName(facts.Locale, days[i].DayOfWeek, NameWidth.Narrow), today ? ColourRole.TextPrimary : ColourRole.TextTertiary, today)]);
                }
            }
        }

        /// <summary>A day's hours at the right of its name: "3h 15m", "all day", "free".</summary>
        private string Hours(DateOnly day)
        {
            var booked = BusyTime.Booked(facts.Events, day, facts.Scope.Zone);
            return booked > TimeSpan.Zero ? ScheduleWords.Length(facts.Locale, booked)
                : facts.Events.Any(e => e.AllDay && !e.Declined && CalendarRules.OccursOn(e, day, facts.Scope.Zone)) ? Strings.Get(facts.Locale, Str.Schedule_AllDay)
                : CalendarStr.Calendar_Board_Free.Text(facts.Locale);
        }

        /// <summary>From 100 to 259 wide: a day's name and hours on one line, its track under it, and where there is room its events' names.</summary>
        private void Narrow()
        {
            var second = height >= Of(350) ? BoardSheet.Caption : 0;
            var top = Of(6);
            var pitch = Math.Min(Of(60), Math.Floor((height - top - FamilySpace.S2 - second) / days.Length));
            var line = BoardSheet.Caption;
            var told = days.All(d => facts.Wide(Hours(d), FamilyType.Caption) <= width - (2 * Side) - Of(52));
            var y = top;
            foreach (var day in days)
            {
                var today = day == facts.Today;
                sheet.Add(new BoardDay(new GraphBox(0, y, width, pitch), day));
                DayName(sheet, facts, day, Side, Side + Of(34), y);
                var hours = Hours(day);
                var wide = facts.Wide(hours, FamilyType.Caption);

                // Beside the day's number, or on none of the days.
                if (told)
                {
                    sheet.Text(width - Side - wide, y, wide, FamilyType.Caption, hours, day < facts.Today ? ColourRole.TextTertiary : ColourRole.TextSecondary, BoardAlign.End);
                }

                if (pitch >= line + Of(6))
                {
                    sheet.Track(Side, y + line + 3, width - (2 * Side), pitch >= Of(28) ? Track(day) : Still(day), Of(6));
                }

                if (pitch >= Of(44))
                {
                    WeekNames.Lay(sheet, facts, day, new GraphBox(Side, y + line + Of(11), width - (2 * Side), (today && second > 0 ? 2 : 1) * line));
                }

                y += pitch + (today ? second : 0);
            }

            Coming(y + FamilySpace.S2);
        }

        /// <summary>What comes, as rows, where 110 are left under the week.</summary>
        private void Coming(double top)
        {
            if (height - top + FamilySpace.S2 < Of(110))
            {
                return;
            }

            var from = facts.Today < days[0] || facts.Today > days[^1] ? days[0] : facts.Today;
            var lines = EventRows.Lines(facts.Events, facts.Birthdays, from, days[^1], facts.Scope, new EventListing(TodayHeading: true));
            var today = lines.Where(l => l.IsItem && l.Day == facts.Today).Sum(_ => EventRowLayout.Dense);
            var row = today <= height - top - Of(34) - FamilySpace.S2 ? EventRowLayout.Dense : EventRowLayout.Compact;
            BoardRows.Lay(sheet, facts, lines, 0, new GraphBox(0, top, width, height - top - FamilySpace.S1), l => BoardRows.HeightOf(l, width, row, EventRowLayout.Regular));
        }

        /// <summary>From 260 by 120: a row a day, its name, its track and its hours; the events' names under the track or beside it, the hours of the tracks under the last.</summary>
        private void Rows()
        {
            var beside = width >= Of(700) && height < Of(270);
            var named = !beside && width >= Of(NamedRows) && height >= Of(260);
            var axis = height >= Of(140) ? BoardSheet.Caption + 2 : 0;
            var last = !beside && height >= Of(named ? 330 : 190) && facts.Next is not null;
            var foot = last ? Of(38) : Of(named ? 6 : 8);
            var top = Of(6);
            var pitch = Math.Min(Of(named ? 46 : last ? 24 : 22), Math.Floor((height - top - axis - foot) / days.Length));
            var x = Of(76);
            var hours = Of(66);
            var wide = beside ? Of(300) : width - hours - x;
            for (var i = 0; i < days.Length; i++)
            {
                var day = days[i];
                var y = top + (i * pitch);
                sheet.Add(new BoardDay(new GraphBox(0, y, width, pitch), day));
                var line = named ? y : y + Math.Floor((pitch - BoardSheet.Caption) / 2);
                DayName(sheet, facts, day, Side, Side + Of(34), line);
                sheet.Track(x, line + ((BoardSheet.Caption - DayTrack.Mark) / 2), wide, pitch >= Of(18) ? Track(day) : Track(day) with { Now = null });
                var today = day == facts.Today;
                var end = x + wide + hours - Side;
                sheet.Text(end - Of(54), line, Of(54), FamilyType.Caption, [new EventPiece(Hours(day), today ? ColourRole.TextPrimary : day < facts.Today ? ColourRole.TextTertiary : ColourRole.TextSecondary, today)], BoardAlign.End);
                if (beside)
                {
                    WeekNames.Lay(sheet, facts, day, new GraphBox(end + Of(20), line, width - Side - end - Of(20), BoardSheet.Caption));
                }
                else if (named)
                {
                    var under = Math.Floor((pitch - Of(17)) / BoardSheet.Caption);
                    WeekNames.Lay(sheet, facts, day, new GraphBox(x, line + Of(14), width - Side - x, Math.Max(1, under) * BoardSheet.Caption));
                }
            }

            var under7 = top + (days.Length * pitch);
            if (axis > 0)
            {
                Axis(x, under7 + 1, wide);
            }

            var rest = under7 + axis;
            if (named && height - rest >= Of(110))
            {
                Coming(rest + FamilySpace.S2);
            }
            else if (last && facts.Next is { } next)
            {
                sheet.Add(new BoardRow(new GraphBox(0, rest + 1, width, EventRowLayout.Compact), EventRows.Of(next, facts.Scope, next), Joins: false));
            }
        }

        private void Axis(double x, double y, double wide)
        {
            var label = Math.Max(facts.Wide(LocaleFormat.Hour(facts.Locale, 22), FamilyType.Caption), facts.Wide(LocaleFormat.Hour(facts.Locale, 10), FamilyType.Caption));
            foreach (var hour in DayTrack.Hours(_span, wide, label + FamilySpace.S2, facts.Locale))
            {
                var text = facts.Wide(hour.Text, FamilyType.Caption);
                var at = hour.At <= 0 ? 0 : hour.At >= 1 ? wide - text : (hour.At * wide) - (text / 2);
                sheet.Text(x + at, y, text, FamilyType.Caption, hour.Text, ColourRole.TextTertiary);
            }
        }
    }

    // ---- the hours ([S-21893]) ------------------------------------------------------------------------------------

    private sealed class WeekHours(BoardSheet sheet, BoardFacts facts, DateOnly[] days, double width, double height)
    {
        private static double Of(double length) => BoardSheet.Of(length);

        private static double Side => BoardSheet.Side;

        public void Draw()
        {
            var zone = facts.Scope.Zone;
            var busy = facts.Events.Where(BusyTime.Counts).ToList();
            var whole = days.Select(Whole).ToList();
            var top = Of(whole.Any(w => w is not null) ? 50 : 32);
            var foot = height - Of(10);
            var (first, end) = BoardHours.Of(busy, days, zone);
            if (end - first < 4)
            {
                end = Math.Min(24, first + 4);
                first = end - 4;
            }

            var hour = Math.Min(Of(MostHour), Math.Max(Of(LeastHour), (foot - top) / (end - first)));
            foot = Math.Min(foot, top + Math.Floor(hour * (end - first)));
            var label = Math.Max(facts.Wide(LocaleFormat.Hour(facts.Locale, 22), FamilyType.Caption), facts.Wide(LocaleFormat.Hour(facts.Locale, 10), FamilyType.Caption));
            var gutter = label + FamilySpace.S2;
            var clashes = BusyTime.Overlaps(busy).Select(o => CalendarRules.StartDay(o.Later, zone)).ToHashSet();
            double Weight(DateOnly day) => day == facts.Today || clashes.Contains(day) ? 1.4 : day < facts.Today ? 0.75 : 1;
            var share = (width - (2 * Side) - gutter) / days.Sum(Weight);

            for (var h = first; h <= end && h < 24; h++)
            {
                var y = top + ((h - first) * hour);
                if (y + BoardSheet.Caption <= foot)
                {
                    sheet.Text(Side, y - (h == first ? 2 : BoardSheet.Caption / 2), label, FamilyType.Caption, LocaleFormat.Hour(facts.Locale, h), ColourRole.TextTertiary);
                }
            }

            var x = Side + gutter;
            for (var i = 0; i < days.Length; i++)
            {
                var column = Weight(days[i]) * share;
                var box = new GraphBox(Math.Round(x), top, Math.Round(x + column) - Math.Round(x) - (i < days.Length - 1 ? FamilySpace.S1 : 0), foot - top);
                Day(days[i], whole[i], box, busy, first, hour);
                x += column;
            }
        }

        /// <summary>The day's first entry of whole days, or its birthday.</summary>
        private EventRow? Whole(DateOnly day)
            => EventRows.Lines(facts.Events.Where(e => !e.Declined), facts.Birthdays, day, day, facts.Scope, new EventListing(Headings: false)).FirstOrDefault(l => l.Kind == EventLineKind.AllDay)?.Row;

        private void Day(DateOnly day, EventRow? whole, GraphBox box, List<CalendarEvent> busy, int first, double hour)
        {
            var zone = facts.Scope.Zone;
            var foot = box.Y + box.Height;
            sheet.Add(new BoardFill(box, BoardPaint.Role, ColourRole.Subtle, Opacity: 0.5, Radius: FamilyShape.Radius));
            sheet.Add(new BoardDay(new GraphBox(box.X, 0, box.Width, box.Y), day));
            var name = facts.Wide(LocaleFormat.WeekdayName(facts.Locale, day.DayOfWeek, NameWidth.Short), BoardWords.Strong);
            DayName(sheet, facts, day, box.X, box.X + name + Of(9), Of(8));
            if (whole is not null)
            {
                var room = box.Width - Of(8);
                var said = whole.Event is { } item ? EventRows.NameOf(facts.Locale, item) : whole.Name;
                sheet.Add(new BoardFill(new GraphBox(box.X, Of(28), 2, Of(14)), whole.Birthday is null ? BoardPaint.Calendar : BoardPaint.Role, ColourRole.TextTertiary, whole.Colour, whole.Over ? DayTrack.OverShade : 1, 1));
                sheet.Text(box.X + Of(6), Of(27), room, FamilyType.Caption, [new EventPiece(said, whole.Over ? ColourRole.TextTertiary : ColourRole.TextPrimary)], opens: whole.Event);
            }

            double At(DateTimeOffset moment) => box.Y + (Math.Max(0, DaySpan.Hour(moment, day, zone) - first) * hour);
            var all = BusyTime.Timed(busy, day, zone).Where(e => DaySpan.Hour(e.End > e.Start ? e.End : e.Start, day, zone) >= first).ToList();
            var line = BoardSheet.Caption + 1;

            // What starts under the last whole line is counted there instead.
            var shown = all.Where(e => At(e.Start) + line <= foot).ToList();
            while (shown.Count > 0 && (shown.Count * line > box.Height || (shown.Count < all.Count && At(shown[^1].Start) + line > foot - BoardSheet.Caption - FamilySpace.S1)))
            {
                shown.RemoveAt(shown.Count - 1);
            }

            var hidden = all.Count - shown.Count;
            var room2 = foot - (hidden > 0 ? BoardSheet.Caption + FamilySpace.S1 : 0);
            var blocks = BoardHours.Place([.. shown.Select(e => (At(e.Start), Math.Min(foot, At(e.End > e.Start ? e.End : e.Start))))], line, room2);
            for (var i = 0; i < shown.Count; i++)
            {
                var item = shown[i];
                var step = shown.Take(i).Any(e => e.End > item.Start) ? Of(12) : 0;
                var (next, over) = (facts.IsNext(item), facts.Over(item));
                var words = EventRows.NameOf(facts.Locale, item);
                var type = next ? BoardWords.Strong : FamilyType.Caption;
                var room = box.Width - step - Of(9);
                var free = (i + 1 < shown.Count ? blocks[i + 1].Top : room2) - blocks[i].Top;
                var lines = Math.Clamp((int)Math.Floor((free + 1) / BoardSheet.Caption), 1, 3);
                lines = Math.Min(lines, (int)Math.Max(1, Math.Ceiling(facts.Wide(words, type) * 1.15 / Math.Max(1, room))));
                if (facts.Wide(words, type) <= room)
                {
                    lines = 1;
                }

                var high = Math.Min(foot - blocks[i].Top, Math.Max(blocks[i].Height, (lines * BoardSheet.Caption) + 1));
                sheet.Add(new BoardFill(new GraphBox(box.X + step, blocks[i].Top, box.Width - step, high), BoardPaint.Role, ColourRole.Subtle, Opens: item));
                sheet.Add(new BoardFill(new GraphBox(box.X + step, blocks[i].Top, 2, Math.Max(FamilySpace.S1, Math.Min(high, blocks[i].True))), BoardPaint.Calendar, Colour: facts.Scope.Colour(item), Opacity: over ? DayTrack.OverShade : 1, Radius: 1));
                sheet.Text(box.X + step + Of(7), blocks[i].Top, room, type, [new EventPiece(words, over ? ColourRole.TextTertiary : ColourRole.TextPrimary, next)], lines: lines, opens: item);
            }

            if (hidden > 0)
            {
                sheet.Text(box.X + Of(7), foot - BoardSheet.Caption - 2, box.Width - Of(9), FamilyType.Caption, CalendarStr.Calendar_Board_Later.Format(facts.Locale, ("count", hidden)), ColourRole.TextTertiary);
            }

            if (day == facts.Today && DaySpan.Hour(facts.Scope.Now, day, zone) >= first && At(facts.Scope.Now) is var now && now <= foot)
            {
                sheet.Add(new BoardFill(new GraphBox(box.X, Math.Round(now) - 1, box.Width, 2), BoardPaint.Role, ColourRole.TextPrimary, Radius: 1));
            }
        }
    }
}

/// <summary>[S-21892] A day's events by name on a line or two under its track: whole names, what does not fit counted ("+2"). Pure.</summary>
public static class WeekNames
{
    private sealed record Name(string Start, string Text, CalendarEvent? Event, bool Over, bool Daily);

    private static double Gap => FamilySpace.S3;

    public static void Lay(BoardSheet sheet, BoardFacts facts, DateOnly day, GraphBox room)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(facts);
        var all = Names(facts, day);
        var lines = Math.Max(1, (int)Math.Floor(room.Height / BoardSheet.Caption));
        var kept = all.ToList();
        var placed = Place(facts, kept, all, room.Width, lines);
        while (placed is null && kept.Count > 1)
        {
            // What the day has every day says least: it leaves first, then the last.
            var at = kept.FindIndex(n => n.Daily);
            kept.RemoveAt(at >= 0 ? at : kept.Count - 1);
            placed = Place(facts, kept, all, room.Width, lines);
        }

        if (kept.Count == 0)
        {
            return;
        }

        if (placed is null)
        {
            // Not one whole name fits: the first, without its time, cut.
            var more = More(facts, all, kept.Take(1));
            var tail = more.Length > 0 ? facts.Wide(more, FamilyType.Caption) + FamilySpace.S1 : 0;
            Write(sheet, kept[0] with { Start = string.Empty }, new GraphBox(room.X, room.Y, room.Width - tail, 0), day < facts.Today);
            sheet.Text(room.X + room.Width - tail + FamilySpace.S1, room.Y, tail - FamilySpace.S1, FamilyType.Caption, more, ColourRole.TextTertiary);
            return;
        }

        var (end, row) = (0.0, 0);
        foreach (var (name, x, line, wide) in placed)
        {
            Write(sheet, name, new GraphBox(room.X + x, room.Y + (line * BoardSheet.Caption), wide, 0), day < facts.Today);
            (end, row) = (x + wide, line);
        }

        var rest = More(facts, all, kept);
        sheet.Text(room.X + end + FamilySpace.S2, room.Y + (row * BoardSheet.Caption), facts.Wide(rest, FamilyType.Caption), FamilyType.Caption, rest, ColourRole.TextTertiary);
    }

    /// <summary>How many of the day's names are not said; what is over today is not missed.</summary>
    private static string More(BoardFacts facts, List<Name> all, IEnumerable<Name> kept)
        => all.Except(kept).Count(n => !n.Over || n.Event is not { } e || CalendarRules.StartDay(e, facts.Scope.Zone) != facts.Today) is > 0 and var count ? "+" + LocaleFormat.Integer(facts.Locale, count) : string.Empty;

    private static List<(Name Name, double X, int Line, double Width)>? Place(BoardFacts facts, List<Name> names, List<Name> all, double width, int lines)
    {
        var placed = new List<(Name, double, int, double)>();
        var (x, line) = (0.0, 0);
        foreach (var full in names)
        {
            var name = Wide(facts, full) <= width ? full : full with { Start = string.Empty };
            var wide = Wide(facts, name);
            if (wide > width)
            {
                return null;
            }

            if (x > 0 && x + wide > width)
            {
                (x, line) = (0, line + 1);
            }

            if (line >= lines)
            {
                return null;
            }

            placed.Add((name, x, line, wide));
            x += wide + Gap;
        }

        var more = More(facts, all, names);
        return more.Length > 0 && x - Gap + FamilySpace.S2 + facts.Wide(more, FamilyType.Caption) > width ? null : placed;
    }

    private static double Wide(BoardFacts facts, Name name)
        => name.Start.Length > 0 ? facts.Wide(name.Start + " " + name.Text, FamilyType.Caption) + 1 : facts.Wide(name.Text, FamilyType.Caption) + 1;

    private static void Write(BoardSheet sheet, Name name, GraphBox at, bool past)
    {
        var quiet = past || name.Over;
        List<EventPiece> pieces = [];
        if (name.Start.Length > 0)
        {
            pieces.Add(new EventPiece(name.Start + " ", quiet ? ColourRole.TextTertiary : ColourRole.TextSecondary));
        }

        pieces.Add(new EventPiece(name.Text, quiet ? ColourRole.TextTertiary : name.Event is null ? ColourRole.TextSecondary : ColourRole.TextPrimary));
        sheet.Text(at.X, at.Y, at.Width, FamilyType.Caption, pieces, opens: name.Event);
    }

    /// <summary>The day's names: today those not over first; then its entries of whole days and birthdays.</summary>
    private static List<Name> Names(BoardFacts facts, DateOnly day)
    {
        var zone = facts.Scope.Zone;
        var timed = BusyTime.Timed(facts.Events, day, zone).Where(BusyTime.Counts).Select(e => new Name(
            ScheduleWords.Clock(facts.Locale, e.Start, zone),
            EventRows.NameOf(facts.Locale, e),
            e,
            facts.Over(e),
            Daily(facts, e))).ToList();
        var whole = facts.Events.Where(e => e.AllDay && !e.Declined && CalendarRules.OccursOn(e, day, zone)).OrderBy(e => e.Start).ThenBy(e => e.Subject, StringComparer.Ordinal)
            .Select(e => new Name(string.Empty, EventRows.NameOf(facts.Locale, e), e, facts.Over(e), Daily: false));
        var born = facts.Birthdays.Where(b => BirthdayRules.OccursOn(b, day))
            .Select(b => new Name(string.Empty, ScheduleWords.Birthday(facts.Locale, b, day), null, day < facts.Today, Daily: false));
        return [.. timed.Where(n => day != facts.Today || !n.Over), .. timed.Where(n => day == facts.Today && n.Over), .. whole, .. born];
    }

    /// <summary>Whether an event stands at the same time under the same name on three or more days loaded.</summary>
    private static bool Daily(BoardFacts facts, CalendarEvent item)
    {
        var zone = facts.Scope.Zone;
        var at = TimeZoneInfo.ConvertTime(item.Start, zone).TimeOfDay;
        return facts.Events.Count(e => !e.AllDay && string.Equals(e.Subject, item.Subject, StringComparison.Ordinal) && TimeZoneInfo.ConvertTime(e.Start, zone).TimeOfDay == at) >= 3;
    }
}
