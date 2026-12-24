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
    public const double HoursWidth = 770, HoursHeight = 320;

    /// <summary>[S-21893] An hour of the week's hours is from this to this high.</summary>
    public const double LeastHour = 32, MostHour = 80;

    /// <summary>[S-21892] From how wide a day's names stand under its track in rows; narrower, from this height, a day has a line of its own over it.</summary>
    public const double NamedRows = 380, TallWeek = 406;

    /// <summary>[S-21891] From this width the figure stands on one line with its words whole; narrower in one unit, "5h to come".</summary>
    private const double OneLine = 140;

    /// <summary>What a line at the top right keeps free for the mark of a failed sync.</summary>
    internal const double MarkRoom = 24;

    /// <summary>[S-21889] Whether a box holds one line in its middle and nothing else.</summary>
    public static bool Small(double width, double height) => width < BoardSheet.Of(40) || (width < BoardSheet.Of(OneLine) && height < BoardSheet.Of(48));

    /// <summary>[S-21890] The board of the week from <paramref name="first"/> in a body <paramref name="width"/> by <paramref name="height"/>, the title bar not counted.</summary>
    /// <param name="figured">The title bar says the time to come; else the board does, in every box.</param>
    public static IReadOnlyList<BoardPart> Of(BoardFacts facts, DateOnly first, bool hours, double width, double height, bool figured = false)
    {
        ArgumentNullException.ThrowIfNull(facts);
        facts = facts with { First = first };
        var sheet = new BoardSheet();
        DateOnly[] days = [.. Enumerable.Range(0, CalendarSizing.WeekDays).Select(first.AddDays)];
        if (hours && width >= BoardSheet.Of(HoursWidth) && height >= BoardSheet.Of(HoursHeight))
        {
            new WeekHours(sheet, facts, days, width, height).Draw();
        }
        else
        {
            new Tracks(sheet, facts, days, width, height, figured).Draw();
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

    /// <summary>A day's name and number as the tracks and the hours head it: today strong and, with <paramref name="pill"/>, on the accent's pill; past days quiet.</summary>
    private static void DayName(BoardSheet sheet, BoardFacts facts, DateOnly day, double x, double number, double y, bool pill = true)
    {
        var (past, today) = (day < facts.Today, day == facts.Today);
        var quiet = past ? ColourRole.TextTertiary : ColourRole.TextSecondary;
        var name = LocaleFormat.WeekdayName(facts.Locale, day.DayOfWeek, NameWidth.Short);
        sheet.Text(x, y, number - x, FamilyType.Caption, [new EventPiece(name, today ? ColourRole.TextPrimary : quiet, today)]);
        var text = LocaleFormat.Integer(facts.Locale, day.Day);
        var wide = BoardSheet.Of(22);
        if (today && pill)
        {
            sheet.Add(new BoardFill(new GraphBox(number - BoardSheet.Of(4), y, wide, BoardSheet.Caption), BoardPaint.Role, ColourRole.Accent, Radius: BoardSheet.Caption / 2));
        }

        sheet.Text(number - BoardSheet.Of(4), y, wide, FamilyType.Caption, [new EventPiece(text, today ? pill ? ColourRole.TextOnAccent : ColourRole.TextPrimary : past ? ColourRole.TextTertiary : ColourRole.TextPrimary, true)], BoardAlign.Centre);
    }

    // ---- the tracks ([S-21890], [S-21892]) ----------------------------------------------------------------------

    private sealed class Tracks(BoardSheet sheet, BoardFacts facts, DateOnly[] days, double width, double height, bool figured)
    {
        private readonly DaySpan _span = DaySpan.Of(facts.Events, days, facts.Scope.Zone);

        private static double Of(double length) => BoardSheet.Of(length);

        private static double Side => BoardSheet.Side;

        private bool Now => days.Contains(facts.Today);

        private DayTrack Track(DateOnly day) => DayTrack.Of(facts.Events, day, _span, facts.Scope.Now, facts.Scope.Zone, facts.Scope.Colour);

        public void Draw()
        {
            if (Small(width, height))
            {
                Tiny();
            }
            else if (width < Of(100))
            {
                Column();
            }
            else if (height < Of(48))
            {
                Line();
            }
            else if (height < Of(90))
            {
                Low();
            }
            else if (width < Of(200) && height < Of(180) + (width < Of(260) && Headed().Said is null ? BoardSheet.Caption : 0))
            {
                Tile();
            }
            else if (height < Of(width < Of(260) ? 180 : figured ? 0 : 140))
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

        // ---- the figure ([S-21891]) ---

        /// <summary>"5h 15m to come", its shorter wording "5h to come", and the figure in each.</summary>
        private (string Said, string Figure)[] Sayings()
        {
            var (time, _) = Booked(facts, days);
            if (time <= TimeSpan.Zero)
            {
                return [(Said(facts, days), string.Empty), (CalendarStr.Calendar_Board_FreeDay.Text(facts.Locale), string.Empty)];
            }

            var (whole, hours) = (ScheduleWords.Length(facts.Locale, time), BoardWords.Hours(facts.Locale, time));
            return [(Said(facts, days), whole), (Said(facts, days, hours), hours)];
        }

        /// <summary>The words round the figure: "to come".</summary>
        private string Words()
        {
            var (said, figure) = Sayings()[0];
            return figure.Length == 0 ? string.Empty : said.Replace(figure, string.Empty, StringComparison.Ordinal).Trim();
        }

        /// <summary>The figure over its words in a column <paramref name="room"/> wide and 40 high; an empty week's sentence on one line or two.</summary>
        private void Figure(double y, double room, string words)
        {
            var (said, figure) = Sayings()[0];
            if (figure.Length > 0)
            {
                sheet.Text(Side, y, room, FamilyType.BodyStrong, figure);
                sheet.Text(Side, y + Of(20), room, FamilyType.Caption, words, ColourRole.TextSecondary);
            }
            else if (facts.Wide(said, FamilyType.Body) + 1 <= room)
            {
                sheet.Text(Side, y + Of(10), room, FamilyType.Body, said);
            }
            else
            {
                sheet.Text(Side, y + Of(2), room, FamilyType.Caption, said, lines: 2);
            }
        }

        /// <summary>How wide the column of <see cref="Figure"/> is.</summary>
        private double FigureWidth(string words)
        {
            var (said, figure) = Sayings()[0];
            return figure.Length > 0 ? Math.Max(facts.Wide(figure, FamilyType.BodyStrong), facts.Wide(words, FamilyType.Caption)) + 1
                : BoardWords.OnTwoLines(said, FamilyType.Caption, facts.Wide);
        }

        private double HeadRoom => width - (2 * Side) - (facts.Marked ? Of(MarkRoom) : 0);

        /// <summary>The headline's wording that stands whole on one line, or none: then it is two lines.</summary>
        private (string? Said, string Figure) Headed()
            => (width < Of(OneLine) ? Sayings()[1..] : Sayings()).FirstOrDefault(s => facts.Wide(s.Said, BoardWords.Strong) + 1 <= HeadRoom);

        /// <summary>The figure on a line of its own where no title bar says it; returns where the days start.</summary>
        private double Headline()
        {
            var top = Of(6);
            if (figured)
            {
                return top;
            }

            var room = HeadRoom;
            var (said, figure) = Headed();
            if (said is null)
            {
                // The figure over its words, as in the smaller cards.
                sheet.Text(Side, top, room, FamilyType.Caption, [new EventPiece(Sayings()[1].Figure, ColourRole.TextPrimary, Strong: true)]);
                sheet.Text(Side, top + BoardSheet.Caption, width - (2 * Side), FamilyType.Caption, Words(), ColourRole.TextSecondary);
                return top + (2 * BoardSheet.Caption) + 2;
            }

            sheet.Text(Side, top, room, FamilyType.Caption, BoardWords.Around(said, figure));
            return top + BoardSheet.Caption + 2;
        }

        // ---- the small forms ([S-21889]) ---

        private void Tiny()
        {
            var (said, figure) = Sayings()[1];
            if (figure.Length == 0)
            {
                var none = LocaleFormat.Integer(facts.Locale, 0);
                BoardWords.Centre(sheet, width, height, facts, (Sayings()[0].Said, string.Empty), (said, string.Empty), (none, none));
                return;
            }

            // A card too narrow for "12h" on the least step says "12": a figure is never cut, and keeps its unit as long as it can.
            var bare = facts.Wide(figure, BoardWords.Least) <= width ? figure : new string([.. figure.TakeWhile(char.IsDigit)]);
            BoardWords.Centre(sheet, width, height, facts, (said, figure), (figure, figure), (bare, bare));
        }

        private void Column()
        {
            var room = width - FamilySpace.S1;
            var (said, figure) = Sayings()[0];
            if (figure.Length == 0)
            {
                var two = BoardWords.OnTwoLines(said, FamilyType.Caption, facts.Wide) <= room;
                var high = (two ? 2 : 1) * BoardSheet.Caption;
                sheet.Text(FamilySpace.S1 / 2, (height - high) / 2, room, FamilyType.Caption, two ? said : Sayings()[1].Said, ColourRole.TextSecondary, BoardAlign.Centre, lines: two ? 2 : 1);
                return;
            }

            // "to come" stands whole or not at all.
            var words = BoardWords.Pick([Words()], FamilyType.Caption, room, facts.Wide) ?? string.Empty;
            var line = BoardSheet.LineOf(FamilyType.BodyStrong);
            var top = Math.Round((height - line - (words.Length > 0 ? BoardSheet.Caption : 0)) / 2);
            if (BoardWords.Pick([figure, Sayings()[1].Figure], FamilyType.BodyStrong, room, facts.Wide) is { } fits)
            {
                sheet.Text(FamilySpace.S1 / 2, top, room, FamilyType.BodyStrong, fits, align: BoardAlign.Centre);
            }
            else
            {
                Tiny();
                return;
            }

            sheet.Text(FamilySpace.S1 / 2, top + line, room, FamilyType.Caption, words, ColourRole.TextSecondary, BoardAlign.Centre);
        }

        /// <summary>One line from 140 wide: the figure, from 212 today's track after it.</summary>
        private void Line()
        {
            var step = BoardSheet.Lone(height);
            var x = Of(OneLine);
            var beside = Now && width - Side - x >= Of(60);
            var room = (beside ? x : width) - Side - FamilySpace.S2;
            var (said, figure) = Sayings().FirstOrDefault(s => facts.Wide(s.Said, FamilyType.BodyStrong) <= room);
            if (said is null)
            {
                (said, figure) = (Sayings()[1].Figure, Sayings()[1].Figure);
            }

            sheet.Text(Side, (height - BoardSheet.LineOf(step)) / 2, room, step, BoardWords.Around(said, figure));
            if (beside)
            {
                sheet.Track(x, (height - DayTrack.Mark) / 2, width - Side - x, Track(facts.Today));
            }
        }

        /// <summary>48 to 89 high: the figure over its words at the left, beside them today by name over its track.</summary>
        private void Low()
        {
            var middle = Math.Round(height / 2);
            var narrow = width < Of(180);
            var words = Words();
            var longer = CalendarStr.Calendar_Board_ThisWeek.Format(facts.Locale, ("words", words));
            if (words.Length > 0 && !narrow && Now && width - (2 * Side) - FigureWidth(longer) - FamilySpace.S3 >= Of(80))
            {
                words = longer;
            }

            var x = Math.Max(Of(narrow ? 66 : 80), Side + FigureWidth(words) + (narrow ? FamilySpace.S2 : FamilySpace.S3));
            var beside = Now && width - Side - x >= Of(40);
            Figure(middle - Of(20), (beside ? x - FamilySpace.S1 : width - Side) - Side, words);
            if (beside)
            {
                Today(x, middle - Of(18), width - Side - x, Of(24));
            }
        }

        /// <summary>From 100 by 90, too narrow for the days' letters: the figure over its words, under them today over its track.</summary>
        private void Tile()
        {
            // Beside the mark of a failed sync where it has the room, else under it.
            var words = Words();
            var marked = facts.Marked && height >= Of(100);
            var clear = width - (2 * Side) - (marked ? Of(MarkRoom) : 0);
            var down = marked && FigureWidth(words) > clear ? Of(16) : 0;
            Figure(Of(6) + down, down > 0 ? width - (2 * Side) : clear, words);
            if (Now)
            {
                Today(Side, Of(48) + down, width - (2 * Side), Of(20));
            }
        }

        /// <summary>"Today" and what is booked on it, its track <paramref name="under"/> below.</summary>
        private void Today(double x, double y, double wide, double under)
        {
            var name = Strings.Get(facts.Locale, Str.Common_Today);
            var hours = BoardWords.Pick([Hours(facts.Today), Short(facts.Today)], FamilyType.Caption, wide - facts.Wide(name, BoardWords.Strong) - FamilySpace.S2, facts.Wide) ?? string.Empty;
            var needs = hours.Length > 0 ? facts.Wide(hours, FamilyType.Caption) + 1 : 0;
            sheet.Text(x, y, wide - (needs > 0 ? needs + FamilySpace.S2 : 0), FamilyType.Caption, [new EventPiece(name, ColourRole.TextPrimary, true)]);
            sheet.Text(x + wide - needs, y, needs, FamilyType.Caption, hours, ColourRole.TextSecondary, BoardAlign.End);
            sheet.Track(x, y + under, wide, Track(facts.Today));
        }

        /// <summary>From 200 by 90: the figure and today's hours at the left, the seven tracks beside them, a letter before each.</summary>
        private void Lettered()
        {
            var words = Words();
            var name = Strings.Get(facts.Locale, Str.Common_Today);
            var hours = Hours(facts.Today);
            var column = Math.Max(Of(60), FigureWidth(words));
            if (Now)
            {
                column = Math.Max(column, Math.Max(facts.Wide(name, BoardWords.Strong), facts.Wide(hours, FamilyType.Caption)) + 1);
            }

            Figure(Of(8), column, words);
            if (Now)
            {
                sheet.Text(Side, Of(48), column, FamilyType.Caption, [new EventPiece(name, ColourRole.TextPrimary, true)]);
                sheet.Text(Side, Of(48) + BoardSheet.Caption, column, FamilyType.Caption, hours, ColourRole.TextSecondary);
            }

            // Every day has its letter: the order tells the two that read alike apart.
            var letters = Of(18);
            var pitch = Of(12);
            var x = Side + column + FamilySpace.S3 + letters;
            var wide = width - Side - x - (facts.Marked ? Of(MarkRoom) : 0);
            var top = Math.Round((height - (6 * pitch) - 6) / 2);
            for (var i = 0; i < days.Length; i++)
            {
                var today = days[i] == facts.Today;
                sheet.Track(x, top + (i * pitch), wide, Track(days[i]), 6);
                sheet.Text(x - letters, top + (i * pitch) + 3 - (BoardSheet.Caption / 2), letters - 4, FamilyType.Caption,
                    [new EventPiece(LocaleFormat.WeekdayName(facts.Locale, days[i].DayOfWeek, NameWidth.Narrow), today ? ColourRole.TextPrimary : ColourRole.TextTertiary, today)]);
            }
        }

        // ---- the week's days ([S-21892]) ---

        /// <summary>A day's hours at the right of its name: "3h 15m", "all day", "free".</summary>
        private string Hours(DateOnly day)
        {
            var booked = BusyTime.Booked(facts.Events, day, facts.Scope.Zone);
            return booked > TimeSpan.Zero ? ScheduleWords.Length(facts.Locale, booked)
                : facts.Events.Any(e => e.AllDay && !e.Declined && CalendarRules.OccursOn(e, day, facts.Scope.Zone)) ? Strings.Get(facts.Locale, Str.Schedule_AllDay)
                : CalendarStr.Calendar_Board_Free.Text(facts.Locale);
        }

        /// <summary>The same in one unit: "3h".</summary>
        private string Short(DateOnly day)
            => BusyTime.Booked(facts.Events, day, facts.Scope.Zone) is { Ticks: > 0 } booked ? BoardWords.Hours(facts.Locale, booked) : Hours(day);

        /// <summary>[S-21892] The days whose events stand as rows under the week, whole days only, and how high those rows are.</summary>
        private readonly record struct Listing(List<EventLine> Lines, HashSet<DateOnly> Days, double Height, double Row)
        {
            public static Listing None => new([], [], 0, 0);
        }

        /// <summary>
        /// [S-21892] As many of the days to come as stand whole as rows under the week, whose days are then <paramref name="heightOf"/> (named or not) high.
        /// The next event is among them, or there are none.
        /// </summary>
        private Listing Listed(Func<HashSet<DateOnly>, double> heightOf)
        {
            if (facts.Today > days[^1])
            {
                return Listing.None;
            }

            var from = facts.Today < days[0] ? days[0] : facts.Today;
            var all = facts.Lines(from, days[^1], new EventListing(TodayHeading: true));
            if (!all.Any(l => l.Day == facts.Today && l.Kind == EventLineKind.Event))
            {
                // Nothing timed is to come today: it is not listed and keeps its names under its track.
                all = [.. all.Where(l => l.Day != facts.Today)];
            }

            var on = all.Select(l => l.Day).Distinct().ToList();
            for (var count = on.Count; count > 0; count--)
            {
                var kept = on.Take(count).ToHashSet();
                var lines = all.Where(l => kept.Contains(l.Day)).ToList();
                if (facts.Next is { } next && !lines.Any(l => l.Row is { Next: true }) && CalendarRules.StartDay(next, facts.Scope.Zone) <= days[^1])
                {
                    break;
                }

                foreach (var row in count == on.Count ? new[] { EventRowLayout.Dense, EventRowLayout.Compact } : [EventRowLayout.Compact])
                {
                    var high = lines.Sum(l => High(l, row));
                    if (heightOf(kept) + FamilySpace.S2 + high + FamilySpace.S1 <= height)
                    {
                        return new Listing(lines, kept, high, row);
                    }
                }
            }

            return Listing.None;
        }

        /// <summary>Beside days that are listed today keeps the second line of its names, unless it is listed itself.</summary>
        private double Second(HashSet<DateOnly> listed) => Now && !listed.Contains(facts.Today) ? BoardSheet.Caption : 0;

        private double High(EventLine line, double row) => BoardRows.HeightOf(line, width, row, EventRowLayout.Regular);

        private void List(Listing list, double top)
            => BoardRows.Lay(sheet, facts, list.Lines, 0, new GraphBox(0, top, width, list.Height), l => High(l, list.Row), counts: false);

        /// <summary>The next event as the last line.</summary>
        private void Next(double y)
        {
            if (facts.Next is { } next)
            {
                sheet.Add(new BoardRow(new GraphBox(0, y, width, EventRowLayout.Compact), EventRows.Of(next, facts.Scope, next), Joins: false, Folds: true));
            }
        }

        /// <summary>From 100 to 259 wide, and to 379 in a tall card: a day's name and hours on one line, its track under it, and where there is room its events' names.</summary>
        private void Narrow()
        {
            var line = BoardSheet.Caption;
            var top = Headline();
            var broad = width >= Of(260);
            var axis = broad ? line + 2 : 0;
            var last = broad && facts.Next is not null ? Of(34) : 0;
            var least = Of(28);
            var named = Of(44);
            var list = width >= Of(180) && height >= Of(TallWeek) ? Listed(kept => top + axis + days.Sum(d => kept.Contains(d) ? least : named) + Second(kept)) : Listing.None;
            var free = height - top - axis - FamilySpace.S1;
            var second = list.Days.Count > 0 ? Second(list.Days) : 0;
            var names = width >= Of(180) && height >= Of(TallWeek);
            var pitch = named;
            if (list.Days.Count == 0)
            {
                free -= last;
                second = Now && names && free >= (7 * named) + line ? line : 0;
                pitch = Math.Min(Of(60), Math.Floor((free - second) / days.Length));
                if (!names)
                {
                    pitch = Math.Min(pitch, Of(36));
                }
            }

            var told = days.All(d => facts.Wide(Hours(d), FamilyType.Caption) + 1 <= width - (2 * Side) - Of(52));
            var y = top;
            foreach (var day in days)
            {
                var today = day == facts.Today;
                var high = list.Days.Contains(day) ? least : pitch;
                sheet.Add(new BoardDay(new GraphBox(0, y, width, high), day));
                // Tight, the mark of now would run into the pill and the numbers: today is strong alone there, and the mark keeps to its track.
                DayName(sheet, facts, day, Side, Side + Of(34), y, pill: high >= least);

                // Beside the day's number, on every day in the same unit; a word too long for the smallest cards is not cut.
                var hours = BoardWords.Pick([told ? Hours(day) : Short(day)], FamilyType.Caption, width - (2 * Side) - Of(52), facts.Wide) ?? string.Empty;
                var wide = facts.Wide(hours, FamilyType.Caption) + 1;
                sheet.Text(width - Side - wide, y, wide, FamilyType.Caption, hours, day < facts.Today ? ColourRole.TextTertiary : ColourRole.TextSecondary, BoardAlign.End);

                // Nearer to its own day's name than to the next one's.
                sheet.Track(Side, y + line + (high < least ? -1 : DayTrack.NowOver), width - (2 * Side), Track(day), Of(6), over: high < least ? 1 : DayTrack.NowOver);
                if (names && high >= named)
                {
                    WeekNames.Lay(sheet, facts, day, new GraphBox(Side, y + line + Of(11), width - (2 * Side), (today && second > 0 ? 2 : 1) * line));
                }

                y += high + (today ? second : 0);
            }

            if (axis > 0)
            {
                Axis(Side, y + 1, width - (2 * Side));
                y += axis;
            }

            if (list.Days.Count > 0)
            {
                List(list, y + FamilySpace.S2);
            }
            else if (last > 0)
            {
                Next(y + 2);
            }
        }

        /// <summary>
        /// From 260 by 140: a row a day, its name, its track and its hours; the events' names under the track, in a low wide card beside it; the hours of
        /// the tracks under the last, and what comes next.
        /// </summary>
        private void Rows()
        {
            var line = BoardSheet.Caption;
            var top = Headline();
            var axis = height >= top + (7 * line) + line + 2 + FamilySpace.S1 ? line + 2 : 0;
            var last = facts.Next is not null && height >= top + axis + Of(38) + (7 * Of(18)) ? Of(38) : 0;
            var room = height - top - axis - (last > 0 ? last : FamilySpace.S1);
            var named = Of(34);
            var beside = width >= Of(700) && room < 7 * named;
            var names = beside || (width >= Of(NamedRows) && room >= 7 * named);
            var plain = Of(24);
            var list = names && !beside ? Listed(kept => top + axis + days.Sum(d => kept.Contains(d) ? plain : Of(36)) + Second(kept)) : Listing.None;
            var second = list.Days.Count > 0 ? Second(list.Days) : 0;
            var pitch = Math.Min(Of(names && !beside ? 46 : last > 0 ? 24 : 22), Math.Floor(room / days.Length));
            if (list.Days.Count > 0)
            {
                pitch = Of(36);
            }
            else if (names && !beside && Now && room >= (7 * Of(36)) + line)
            {
                second = line;
                pitch = Math.Min(Of(46), Math.Floor((room - second) / days.Length));
            }

            // The hours' column holds the widest that this language says.
            var x = Of(76);
            var hours = Math.Max(Of(54), days.Select(Hours).Append(ScheduleWords.Length(facts.Locale, new TimeSpan(11, 45, 0))).Max(h => facts.Wide(h, BoardWords.Strong)) + 1);
            var end = beside ? x + Of(300) + Side + hours : width - Side;
            var wide = end - hours - Side - x;
            var y = top;
            foreach (var day in days)
            {
                var today = day == facts.Today;
                var high = list.Days.Contains(day) ? plain : pitch;
                var under = names && !beside && !list.Days.Contains(day);
                sheet.Add(new BoardDay(new GraphBox(0, y, width, high), day));
                var at = under ? y : y + Math.Floor((high - line) / 2);
                DayName(sheet, facts, day, Side, Side + Of(34), at);
                sheet.Track(x, at + ((line - DayTrack.Mark) / 2), wide, Track(day));
                sheet.Text(end - hours, at, hours, FamilyType.Caption, [new EventPiece(Hours(day), today ? ColourRole.TextPrimary : day < facts.Today ? ColourRole.TextTertiary : ColourRole.TextSecondary, today)], BoardAlign.End);
                if (beside)
                {
                    WeekNames.Lay(sheet, facts, day, new GraphBox(end + Of(20), at, width - Side - end - Of(20), line));
                }
                else if (under)
                {
                    WeekNames.Lay(sheet, facts, day, new GraphBox(Side, at + line, width - (2 * Side), (today && second > 0 ? 2 : 1) * line));
                }

                y += high + (today ? second : 0);
            }

            if (axis > 0)
            {
                Axis(x, y + 1, wide);
                y += axis;
            }

            if (list.Days.Count > 0)
            {
                List(list, y + FamilySpace.S2);
            }
            else if (last > 0)
            {
                Next(y + 1);
            }
        }

        private void Axis(double x, double y, double wide)
        {
            var label = Math.Max(facts.Wide(LocaleFormat.Hour(facts.Locale, 22), FamilyType.Caption), facts.Wide(LocaleFormat.Hour(facts.Locale, 10), FamilyType.Caption));
            foreach (var hour in DayTrack.Hours(_span, wide, label + FamilySpace.S2, facts.Locale))
            {
                var text = facts.Wide(hour.Text, FamilyType.Caption) + 1;
                var at = hour.At <= 0 ? 0 : hour.At >= 1 ? wide - text : (hour.At * wide) - (text / 2);
                sheet.Text(x + at, y, text, FamilyType.Caption, hour.Text, ColourRole.TextTertiary);
            }
        }
    }

    // ---- the hours ([S-21893]) ------------------------------------------------------------------------------------

    /// <summary>The board's height from which the hours have their next event on three lines.</summary>
    private const double TallHours = 440;

    private sealed class WeekHours(BoardSheet sheet, BoardFacts facts, DateOnly[] days, double width, double height)
    {
        private static double Of(double length) => BoardSheet.Of(length);

        private static double Side => BoardSheet.Side;

        public void Draw()
        {
            var zone = facts.Scope.Zone;
            var busy = facts.Events.Where(BusyTime.Counts).ToList();
            var whole = days.Select(Whole).ToList();
            var head = Of(8) + (2 * BoardSheet.Caption);
            var top = head + (whole.Any(w => w is not null) ? Of(20) : 0) + Of(6);

            // The next event is the last line, as under the tracks: a block says neither how long until nor where.
            // A tall card gives it its three lines and Join, as its row in the list under the tracks has them.
            var tall = height >= Of(TallHours);
            var last = tall ? EventRowLayout.Regular : EventRowLayout.Compact;
            var foot = height - (facts.Next is null ? Of(10) : last + Of(6));
            if (facts.Next is { } comes)
            {
                sheet.Add(new BoardRow(new GraphBox(0, height - last - Of(2), width, last), EventRows.Of(comes, facts.Scope, comes), Joins: tall, Folds: true));
            }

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
                Day(days[i], whole[i], box, head, busy, first, hour);
                x += column;
            }
        }

        /// <summary>The day's first entry of whole days, or its birthday.</summary>
        private EventRow? Whole(DateOnly day)
            => EventRows.Lines(facts.Events.Where(e => !e.Declined), facts.Birthdays, day, day, facts.Scope, new EventListing(Headings: false)).FirstOrDefault(l => l.Kind == EventLineKind.AllDay)?.Row;

        private void Day(DateOnly day, EventRow? whole, GraphBox box, double head, List<CalendarEvent> busy, int first, double hour)
        {
            var zone = facts.Scope.Zone;
            var foot = box.Y + box.Height;
            sheet.Add(new BoardFill(box, BoardPaint.Role, ColourRole.Subtle, Opacity: 0.5, Radius: FamilyShape.Radius));
            sheet.Add(new BoardDay(new GraphBox(box.X, 0, box.Width, box.Y), day));
            var name = facts.Wide(LocaleFormat.WeekdayName(facts.Locale, day.DayOfWeek, NameWidth.Short), BoardWords.Strong);
            DayName(sheet, facts, day, box.X, box.X + name + Of(9), Of(8));
            var booked = BusyTime.Booked(facts.Events, day, zone);
            if (booked > TimeSpan.Zero)
            {
                sheet.Text(box.X, Of(8) + BoardSheet.Caption, box.Width, FamilyType.Caption, ScheduleWords.Length(facts.Locale, booked), day < facts.Today ? ColourRole.TextTertiary : ColourRole.TextSecondary);
            }

            if (whole is not null)
            {
                var room = box.Width - Of(8);
                var said = whole.Event is { } item ? EventRows.NameOf(facts.Locale, item) : whole.Name;

                // A day with nothing booked has the line over it free: a long name starts there.
                var folds = booked <= TimeSpan.Zero && facts.Wide(said, FamilyType.Caption) > room;
                var over = folds ? BoardSheet.Caption : 0;
                sheet.Add(new BoardFill(new GraphBox(box.X, head + Of(3) - over, 2, Of(14) + over), whole.Birthday is null ? BoardPaint.Calendar : BoardPaint.Role, ColourRole.TextTertiary, whole.Colour, whole.Over ? DayTrack.OverShade : 1, 1));
                sheet.Text(box.X + Of(6), head + Of(2) - over, room, FamilyType.Caption, [new EventPiece(said, whole.Over ? ColourRole.TextTertiary : ColourRole.TextPrimary)], lines: folds ? 2 : 1, opens: whole.Event);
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
                sheet.NowLine(box.X, now, box.Width, facts.Wide);
            }
        }
    }
}

/// <summary>
/// [S-21892] A day's events by name on a line or two under its track: whole names, what does not fit counted ("+2"). No name has its time, which the
/// track tells: some with it and some without would be read as two kinds of events, and all with it would be fewer in a wider card. Pure.
/// </summary>
public static class WeekNames
{
    private sealed record Name(string Text, CalendarEvent? Event, bool Over, bool Daily);

    private static double Gap => FamilySpace.S3;

    /// <summary>A name cut to fewer letters says nothing.</summary>
    private const int LeastName = 8;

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
            // Not one whole name fits: the first, cut; where only a stub of it would stand, how many there are.
            var more = More(facts, all, kept.Take(1));
            var tail = more.Length > 0 ? facts.Wide(more, FamilyType.Caption) + 1 + FamilySpace.S1 : 0;
            var cut = EventRowLayout.Cut(kept[0].Text, FamilyType.Caption, room.Width - tail, facts.Wide);
            if (cut.Length <= LeastName && cut != kept[0].Text)
            {
                sheet.Text(room.X, room.Y, room.Width, FamilyType.Caption, "+" + LocaleFormat.Integer(facts.Locale, all.Count), ColourRole.TextTertiary);
                return;
            }

            Write(sheet, kept[0] with { Text = cut }, new GraphBox(room.X, room.Y, room.Width - tail, 0), day < facts.Today);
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
        sheet.Text(room.X + end + FamilySpace.S2, room.Y + (row * BoardSheet.Caption), facts.Wide(rest, FamilyType.Caption) + 1, FamilyType.Caption, rest, ColourRole.TextTertiary);
    }

    /// <summary>How many of the day's names are not said; what is over today is not missed.</summary>
    private static string More(BoardFacts facts, List<Name> all, IEnumerable<Name> kept)
        => all.Except(kept).Count(n => !n.Over || n.Event is not { } e || CalendarRules.StartDay(e, facts.Scope.Zone) != facts.Today) is > 0 and var count ? "+" + LocaleFormat.Integer(facts.Locale, count) : string.Empty;

    private static List<(Name Name, double X, int Line, double Width)>? Place(BoardFacts facts, List<Name> names, List<Name> all, double width, int lines)
    {
        var placed = new List<(Name, double, int, double)>();
        var (x, line) = (0.0, 0);
        foreach (var name in names)
        {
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
        return more.Length > 0 && x - Gap + FamilySpace.S2 + facts.Wide(more, FamilyType.Caption) + 1 > width ? null : placed;
    }

    private static double Wide(BoardFacts facts, Name name) => facts.Wide(name.Text, FamilyType.Caption) + 1;

    private static void Write(BoardSheet sheet, Name name, GraphBox at, bool past)
        => sheet.Text(at.X, at.Y, at.Width, FamilyType.Caption,
            [new EventPiece(name.Text, past || name.Over ? ColourRole.TextTertiary : name.Event is null ? ColourRole.TextSecondary : ColourRole.TextPrimary)], opens: name.Event);

    /// <summary>The day's names: today those not over first; then its entries of whole days and birthdays.</summary>
    private static List<Name> Names(BoardFacts facts, DateOnly day)
    {
        var zone = facts.Scope.Zone;
        var timed = BusyTime.Timed(facts.Events, day, zone).Where(BusyTime.Counts).Select(e => new Name(
            EventRows.NameOf(facts.Locale, e),
            e,
            facts.Over(e),
            Daily(facts, e))).ToList();
        var whole = facts.Events.Where(e => e.AllDay && !e.Declined && CalendarRules.OccursOn(e, day, zone)).OrderBy(e => e.Start).ThenBy(e => e.Subject, StringComparer.Ordinal)
            .Select(e => new Name(EventRows.NameOf(facts.Locale, e), e, facts.Over(e), Daily: false));
        var born = facts.Birthdays.Where(b => BirthdayRules.OccursOn(b, day))
            .Select(b => new Name(ScheduleWords.Birthday(facts.Locale, b, day), null, day < facts.Today, Daily: false));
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
