using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Calendar.Boards;

/// <summary>
/// [S-21884]..[S-21887] The day calendar in every box: how much of the day is left and until when the user is free, the day as a track, and from
/// 260 by 300 as a field in which every event has its hour and its length and what is empty is free. Pure.
/// </summary>
public static class DayBoard
{
    /// <summary>[S-21886] An hour of the field is at most this high.</summary>
    public const double MostHour = 80;

    /// <summary>[S-21886] How high an hour is where the coming days stand under the field, and the body from which they do.</summary>
    public const double CalmHour = 44, TallDay = 540;

    /// <summary>[S-21886] A block of the field is at least this high, and says its place from the second on.</summary>
    public const double LeastBlock = 16, PlaceBlock = 38;

    /// <summary>[S-21887] The days after the day that a card shows, so that only as much is loaded: tomorrow, or the week where its list has the room.</summary>
    public static int DaysAhead(double width, double height)
        => width >= BoardSheet.Of(560) || (width < BoardSheet.Of(260) && height >= BoardSheet.Of(400)) || height >= BoardSheet.Of(TallDay) ? 6 : 1;

    /// <summary>[S-21884] The board of <paramref name="day"/> in a body <paramref name="width"/> by <paramref name="height"/>, the title bar not counted.</summary>
    public static IReadOnlyList<BoardPart> Of(BoardFacts facts, DateOnly day, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var sheet = new BoardSheet();
        new Drawing(sheet, facts, day, width, height).Draw();
        return sheet.Parts;
    }

    /// <summary>[S-21885] What the title bar says beside the day: "2h 45m to come"; of another day "3 events"; nothing where there is nothing.</summary>
    public static IReadOnlyList<EventPiece> Figure(BoardFacts facts, DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (day != facts.Today)
        {
            var count = Counted(facts, day).Count;
            var booked = BusyTime.Booked(facts.Events, day, facts.Scope.Zone);
            return count == 0 ? [] : [new EventPiece(ScheduleWords.Length(facts.Locale, booked), ColourRole.TextSecondary)];
        }

        var left = BusyTime.Left(facts.Events, day, day, facts.Scope.Now, facts.Scope.Zone);
        return left.Time > TimeSpan.Zero ? [new EventPiece(ScheduleWords.ToCome(facts.Locale, left.Time), ColourRole.TextSecondary)] : [];
    }

    private static List<CalendarEvent> Counted(BoardFacts facts, DateOnly day) => [.. BusyTime.Timed(facts.Events, day, facts.Scope.Zone).Where(BusyTime.Counts)];

    private sealed class Drawing(BoardSheet sheet, BoardFacts facts, DateOnly day, double width, double height)
    {
        private readonly List<CalendarEvent> _events = Counted(facts, day);
        private readonly DayTrack _track = DayTrack.Of(facts.Events, day, DaySpan.Of(facts.Events, [day], facts.Scope.Zone), facts.Scope.Now, facts.Scope.Zone, facts.Scope.Colour);
        private readonly bool _today = day == facts.Today;
        private int _left;

        private static double Of(double length) => BoardSheet.Of(length);

        private static double Side => BoardSheet.Side;

        private Locale Locale => facts.Locale;

        private string Clock(DateTimeOffset at) => ScheduleWords.Clock(Locale, at, facts.Scope.Zone);

        // ---- the words ([S-21885]) ---------------------------------------------------------------------------

        /// <summary>"4 left today", "Done for today", "Nothing today"; another day's "3 events". The shorter wordings after it.</summary>
        private string[] Headlines()
        {
            if (!_today)
            {
                return [_events.Count == 0 ? CalendarStr.WidgetsA_Calendar_NoEvents.Text(Locale) : ScheduleWords.Events(Locale, _events.Count, TimeSpan.Zero)];
            }

            return _left > 0 ? [CalendarStr.Calendar_Board_LeftToday.Format(Locale, ("count", _left)), ScheduleWords.Left(Locale, _left)]
                : _events.Count > 0 ? [CalendarStr.Calendar_Board_Done.Text(Locale), CalendarStr.Calendar_Board_DoneShort.Text(Locale)]
                : [CalendarStr.Calendar_Board_Nothing.Text(Locale), CalendarStr.Calendar_Board_Free.Text(Locale)];
        }

        private DateTimeOffset? Free => _today ? BusyTime.FreeUntil(facts.Events, facts.Scope.Now, facts.Scope.Zone) : null;

        private DateTimeOffset? Done => _left > 0 ? BusyTime.DoneAt(facts.Events, day, facts.Scope.Zone) : null;

        /// <summary>The line under the headline, the longest wording first: "Free until 11:00, done at 16:30"; "Tomorrow from 09:00"; "09:00 to 15:00".</summary>
        private string[] Whys()
        {
            if (!_today)
            {
                return _events.Count == 0 ? [] : [CalendarStr.Calendar_Board_FromTo.Format(Locale, ("from", Clock(_events[0].Start)), ("to", Clock(_events.Max(e => e.End))))];
            }

            if (_left == 0)
            {
                return BusyTime.First(facts.Events, day.AddDays(1), facts.Scope.Zone) is { } next ? [CalendarStr.Calendar_Board_Tomorrow.Format(Locale, ("time", Clock(next.Start)))] : [];
            }

            return (Free, Done) switch
            {
                ({ } free, { } done) =>
                [
                    CalendarStr.Calendar_Board_FreeDone.Format(Locale, ("free", Clock(free)), ("done", Clock(done))),
                    CalendarStr.Calendar_Board_FreeUntil.Format(Locale, ("time", Clock(free))),
                    CalendarStr.Calendar_Board_FreeTo.Format(Locale, ("time", Clock(free))),
                ],
                (null, { } done) => [CalendarStr.Calendar_Board_DoneAt.Format(Locale, ("time", Clock(done)))],
                _ => [],
            };
        }

        // ---- the forms ([S-21884]) ----------------------------------------------------------------------------

        public void Draw()
        {
            _left = _today ? BusyTime.Left(facts.Events, day, day, facts.Scope.Now, facts.Scope.Zone).Count : 0;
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
            else if (width < Of(180))
            {
                Tile();
            }
            else if (height < Of(120))
            {
                Lead(Of(8), width);
                sheet.Track(Side, height - Of(34), width - (2 * Side), _track, axis: true);
            }
            else if (width >= Of(260) && height >= Of(270))
            {
                Whole();
            }
            else if (width >= Of(760))
            {
                Three();
            }
            else
            {
                Lead(Of(6), width);
                sheet.Track(Side, Of(60), width - (2 * Side), _track, axis: true);
                Rows(new GraphBox(0, Of(92), width, height - Of(92) - FamilySpace.S1), today: true, row: EventRowLayout.Compact,
                    next: height < Of(140) ? EventRowLayout.Compact : height < Of(200) ? EventRowLayout.Dense : EventRowLayout.Regular);
            }
        }

        /// <summary>One line: "4", "4 left", "4 left today".</summary>
        private void Tiny()
        {
            var figure = _today ? LocaleFormat.Integer(Locale, _left) : LocaleFormat.Integer(Locale, _events.Count);
            BoardWords.Centre(sheet, width, height, facts, [.. Headlines().Select(h => (h, figure)), (figure, figure)]);
        }

        /// <summary>From 40 by 48: the headline over the track.</summary>
        private void Small()
        {
            var room = width - FamilySpace.S2;
            var line = BoardSheet.LineOf(FamilyType.BodyStrong);
            var top = Math.Round((height - line - FamilySpace.S2 - Of(6)) / 2);
            var figure = LocaleFormat.Integer(Locale, _today ? _left : _events.Count);
            var said = BoardWords.Pick(Headlines(), FamilyType.BodyStrong, room, facts.Wide) ?? figure;
            sheet.Text(FamilySpace.S1, top, room, FamilyType.Body, BoardWords.Around(said, figure), BoardAlign.Centre);
            sheet.Track(Of(6), top + line + FamilySpace.S2, width - Of(12), _track, Of(6));
        }

        /// <summary>One line from 100 wide: the headline, at the right until when the user is free.</summary>
        private void Line()
        {
            var step = FamilyType.BodyStrong;
            var room = width - (2 * Side);
            var head = BoardWords.Pick(Headlines(), step, room, facts.Wide) ?? Headlines()[^1];
            sheet.Text(Side, (height - BoardSheet.LineOf(step)) / 2, room, step, head);
            Beside(head, (height - BoardSheet.Caption) / 2);
        }

        /// <summary>The line of reasons at the right of the headline, the longest wording that fits beside it.</summary>
        private void Beside(string head, double y)
        {
            var room = width - (2 * Side) - facts.Wide(head, FamilyType.BodyStrong) - FamilySpace.S3;
            if (BoardWords.Pick(Whys(), FamilyType.Caption, room, facts.Wide) is { } why)
            {
                var wide = facts.Wide(why, FamilyType.Caption);
                sheet.Text(width - Side - wide, y, wide, FamilyType.Caption, why, ColourRole.TextSecondary, BoardAlign.End);
            }
        }

        /// <summary>48 to 89 high: the headline and its reasons over the track.</summary>
        private void Low()
        {
            var middle = Math.Round(height / 2);
            var step = FamilyType.BodyStrong;
            var head = BoardWords.Pick(Headlines(), step, width - (2 * Side), facts.Wide) ?? Headlines()[^1];
            sheet.Text(Side, middle - Of(22), width - (2 * Side), step, head);
            Beside(head, middle - Of(20));
            sheet.Track(Side, middle + Of(8), width - (2 * Side), _track);
        }

        /// <summary>A column of 100 to 179: headline, reasons one under the other, the track, and from 200 high the events under it.</summary>
        private void Tile()
        {
            var room = width - (2 * Side);
            Title(Of(8), room);
            string[] free = _left == 0 ? Whys() : Free is null ? [] : Whys()[1..];
            var y = Of(36);
            if (BoardWords.Pick(free, FamilyType.Caption, room, facts.Wide) is { } first)
            {
                sheet.Text(Side, y, room, FamilyType.Caption, first, ColourRole.TextSecondary);
                y += BoardSheet.Caption;
            }

            else if (_left > 0 && Free is { } at)
            {
                // "Free until 11:00 AM" over the two lines, where the time of the end stands otherwise.
                sheet.Text(Side, y, room, FamilyType.Caption, CalendarStr.Calendar_Board_FreeUntil.Format(Locale, ("time", Clock(at).Replace(' ', '\u00a0'))), ColourRole.TextSecondary, lines: 2);
                y += 2 * BoardSheet.Caption;
            }

            if (y <= Of(36) + BoardSheet.Caption && Done is { } done && BoardWords.Pick([CalendarStr.Calendar_Board_DoneAt.Format(Locale, ("time", Clock(done)))], FamilyType.Caption, room, facts.Wide) is { } last)
            {
                sheet.Text(Side, y, room, FamilyType.Caption, last, ColourRole.TextSecondary);
            }

            sheet.Track(Side, Of(78), room, _track);
            if (height >= Of(200))
            {
                Rows(new GraphBox(0, Of(98), width, height - Of(98) - FamilySpace.S1), today: true, EventRowLayout.Compact, EventRowLayout.Regular);
            }
        }

        private void Title(double y, double room)
            => sheet.Text(Side, y, room, FamilyType.Title, BoardWords.Pick(Headlines(), FamilyType.Title, room, facts.Wide) ?? Headlines()[^1]);

        /// <summary>The headline and its line of reasons.</summary>
        private void Lead(double y, double across)
        {
            var room = across - (2 * Side);
            Title(y, room);
            if (BoardWords.Pick(Whys(), FamilyType.Caption, room, facts.Wide) is { } why)
            {
                sheet.Text(Side, y + Of(28), room, FamilyType.Caption, why, ColourRole.TextSecondary);
            }
        }

        /// <summary>From 760 wide and under 300 high: the day at the left, what comes in two columns beside it.</summary>
        private void Three()
        {
            var lead = Of(220);
            Lead(Of(6), lead);
            sheet.Track(Side, Of(66), lead - (2 * Side), _track, axis: true);
            Whole(new GraphBox(0, Of(108), lead, height - Of(108) - FamilySpace.S1));
            var column = Math.Floor((width - lead) / 2);
            var lines = Lines(today: true).Where(l => l.Kind != EventLineKind.AllDay || l.Day != day).ToList();
            double High(EventLine line) => BoardRows.HeightOf(line, column, EventRowLayout.Dense, EventRowLayout.Regular);
            var room = new GraphBox(lead, FamilySpace.S1, column, height - FamilySpace.S2);
            var next = BoardRows.Lay(sheet, facts, lines, 0, room, High, counts: false);
            BoardRows.Lay(sheet, facts, lines, next, room with { X = lead + column }, High);
        }

        /// <summary>The day's entries of whole days, one line each, as many as <paramref name="room"/> holds; returns the height they took.</summary>
        private double Whole(GraphBox room)
        {
            var line = EventRowLayout.QuietLine;
            var y = room.Y;
            foreach (var row in Entries().Take((int)Math.Max(0, Math.Floor(room.Height / line))))
            {
                sheet.Add(new BoardRow(new GraphBox(room.X, y, room.Width, line), row, Joins: false));
                y += line;
            }

            return y - room.Y;
        }

        private List<EventRow> Entries()
            => [.. EventRows.Lines(facts.Events, facts.Birthdays, day, day, facts.Scope, new EventListing(Headings: false)).Where(l => l.Kind == EventLineKind.AllDay).Select(l => l.Row!)];

        /// <summary>The coming events' lines: the day's own and the days after it, or those after it alone.</summary>
        private IReadOnlyList<EventLine> Lines(bool today)
            => EventRows.Lines(facts.Events, facts.Birthdays, today ? day : day.AddDays(1), day.AddDays(DaysAhead(width, height)), facts.Scope, new EventListing(Headings: true))
                .SkipWhile(l => l.Kind == EventLineKind.Heading && l.Day == day)
                .ToList();

        private void Rows(GraphBox room, bool today, double row, double next)
            => BoardRows.Lay(sheet, facts, Lines(today), 0, room, l => BoardRows.HeightOf(l, room.Width, row, next));

        /// <summary>From 260 by 300: the headline over the day's field, from 560 wide what comes beside it.</summary>
        private void Whole()
        {
            var beside = width >= Of(560) ? Math.Max(Of(292), Math.Floor(width * 0.42)) : 0;
            var across = width - beside;
            Lead(Of(6), across);
            var top = Of(56);

            // Two entries of whole days at most: the field is what the card is for.
            var entries = Math.Min(2, Entries().Count) * EventRowLayout.QuietLine;
            if (Field.Of(facts, day, _events, height - top - entries - Of(14)) is { } field)
            {
                _ = Whole(new GraphBox(0, top, across, entries));
                top += entries + Of(4);

                // With nothing beside it a tall card has the coming days under its hours.
                var under = top + (field.Hours * Of(CalmHour)) + FamilySpace.S2;
                var follows = beside == 0 && height >= Of(TallDay) && height - under >= Of(110) && Lines(today: false).Count > 0;
                field.Draw(sheet, new GraphBox(Side, top, across - (2 * Side), (follows ? under - FamilySpace.S2 : height - Of(10)) - top));
                if (follows)
                {
                    Rows(new GraphBox(0, under, across, height - under - FamilySpace.S1), today: false, EventRowLayout.Dense, EventRowLayout.Regular);
                }
            }
            else
            {
                Rows(new GraphBox(0, top, across, height - top - FamilySpace.S1), today: true, EventRowLayout.Dense, EventRowLayout.Regular);
            }

            if (beside > 0)
            {
                var lines = Lines(today: true).Where(l => l.Day != day || l.Row is { Next: true }).ToList();
                if (_events.Count == 0)
                {
                    lines = [];
                }

                BoardRows.Lay(sheet, facts, lines, 0, new GraphBox(across, FamilySpace.S1, beside, height - FamilySpace.S2), l => BoardRows.HeightOf(l, beside, EventRowLayout.Dense, EventRowLayout.Regular), counts: false);
            }
        }
    }

    /// <summary>[S-21886] The day as a field.</summary>
    private sealed class Field(BoardFacts facts, DateOnly day, List<CalendarEvent> events, int first, int end)
    {
        /// <summary>The field of the day's events in <paramref name="room"/>; null where there is none, or more of them than it has lines for.</summary>
        public static Field? Of(BoardFacts facts, DateOnly day, List<CalendarEvent> all, double room)
        {
            var (first, end) = BoardHours.Of(all, [day], facts.Scope.Zone);
            var events = all.Where(e => DaySpan.Hour(e.End > e.Start ? e.End : e.Start, day, facts.Scope.Zone) >= first).ToList();
            var high = Math.Min(BoardSheet.Of(MostHour) * (end - first), room);
            return events.Count > 0 && events.Count * BoardSheet.Of(LeastBlock) <= high ? new Field(facts, day, events, first, end) : null;
        }

        /// <summary>How many hours it covers.</summary>
        public int Hours => end - first;

        public void Draw(BoardSheet sheet, GraphBox room)
        {
            var hour = Math.Min(BoardSheet.Of(MostHour), room.Height / (end - first));
            var gutter = facts.Times + FamilySpace.S1;
            var panel = new GraphBox(room.X + gutter, room.Y, room.Width - gutter, Math.Floor(hour * (end - first)));
            sheet.Add(new BoardFill(panel, BoardPaint.Role, ColourRole.Subtle, Opacity: 0.5, Radius: FamilyShape.Radius));
            double At(DateTimeOffset moment) => room.Y + (Math.Max(0, DaySpan.Hour(moment, day, facts.Scope.Zone) - first) * hour);

            var foot = panel.Y + panel.Height;
            var least = BoardSheet.Of(LeastBlock);
            var blocks = BoardHours.Place([.. events.Select(e => (At(e.Start), At(e.End > e.Start ? e.End : e.Start)))], least, foot);

            // The time is at the left already: a range stands only where every name stands whole beside it.
            var names = panel.Width - BoardSheet.Of(12) - (2 * FamilySpace.S2);
            var ranged = room.Width >= BoardSheet.Of(340) && events.All(e =>
                facts.Wide(EventRows.NameOf(facts.Locale, e), FamilyType.BodyStrong) + facts.Wide(ScheduleWords.Range(facts.Locale, e, facts.Scope.Zone), FamilyType.Caption) <= names);
            foreach (var gap in BusyTime.Gaps(events, day, facts.Scope.Now, facts.Scope.Zone))
            {
                // Between the blocks as drawn: a short one is drawn higher than its time.
                var from = events.Select((e, i) => e.End <= gap.Start ? blocks[i].Top + blocks[i].Height : panel.Y).Max();
                var to = At(gap.End);
                if (to - from >= BoardSheet.Of(18))
                {
                    sheet.Text(panel.X + BoardSheet.Of(12), from + ((to - from - BoardSheet.Caption) / 2), panel.Width - BoardSheet.Of(20), FamilyType.Caption, ScheduleWords.Free(facts.Locale, gap.Length), ColourRole.TextTertiary);
                }
            }

            for (var i = 0; i < events.Count; i++)
            {
                var block = blocks[i];
                Block(sheet, events[i], block, new GraphBox(room.X, 0, gutter - FamilySpace.S1, 0), panel, ranged, i > 0 && events.Take(i).Any(e => e.End > events[i].Start), i + 1 < events.Count ? blocks[i + 1].Top - blocks[i].Top : block.Height);
            }

            if (day == facts.Today && DaySpan.Hour(facts.Scope.Now, day, facts.Scope.Zone) is var now && now >= first && now <= end)
            {
                sheet.Add(new BoardFill(new GraphBox(panel.X - FamilySpace.S1, Math.Round(At(facts.Scope.Now)) - 1, panel.Width + FamilySpace.S1, 2), BoardPaint.Role, ColourRole.TextPrimary, Radius: 1));
            }
        }

        private void Block(BoardSheet sheet, CalendarEvent item, BoardHours.Block block, GraphBox times, GraphBox panel, bool ranged, bool overlaps, double toNext)
        {
            var (next, over) = (facts.IsNext(item), facts.Over(item));
            var caption = BoardSheet.Caption;

            // Its words stand over the block that begins in it.
            var clear = Math.Min(block.Height, toNext);
            var quiet = over ? ColourRole.TextTertiary : ColourRole.TextSecondary;
            var at = clear < caption + FamilySpace.S1 ? (clear - caption) / 2 : 2;
            var start = ScheduleWords.Clock(facts.Locale, item.Start, facts.Scope.Zone);

            sheet.Text(times.X, block.Top + at, times.Width, FamilyType.Caption, [new EventPiece(start, next ? ColourRole.TextPrimary : quiet, next)]);
            var step = overlaps ? BoardSheet.Of(12) : 0;
            var box = new GraphBox(panel.X + step, block.Top, panel.Width - step, block.Height);
            sheet.Add(new BoardFill(box, BoardPaint.Role, ColourRole.Subtle, Opens: item));
            sheet.Add(new BoardFill(new GraphBox(box.X, box.Y, BoardSheet.Of(4), Math.Max(FamilySpace.S1, Math.Min(block.Height, block.True))), BoardPaint.Calendar, Colour: facts.Scope.Colour(item), Opacity: over ? DayTrack.OverShade : 1, Radius: 1));

            var range = ranged ? ScheduleWords.Range(facts.Locale, item, facts.Scope.Zone) : string.Empty;
            var wide = facts.Wide(range, FamilyType.Caption);
            var x = box.X + BoardSheet.Of(12);
            var room = box.X + box.Width - x - FamilySpace.S2 - (wide > 0 ? wide + FamilySpace.S2 : 0);
            var body = BoardSheet.LineOf(FamilyType.Body);
            var place = EventRows.PlacesOf(item.Location);
            var two = clear >= BoardSheet.Of(PlaceBlock) && place.Count > 0;
            var y = two ? block.Top + 1 : block.Top + ((clear - body) / 2);
            sheet.Text(x, y, room, next ? FamilyType.BodyStrong : FamilyType.Body, [new EventPiece(EventRows.NameOf(facts.Locale, item), over ? ColourRole.TextTertiary : ColourRole.TextPrimary, next)], opens: item);
            if (wide > 0)
            {
                sheet.Text(box.X + box.Width - FamilySpace.S2 - wide, y + 2, wide, FamilyType.Caption, range, quiet, BoardAlign.End);
            }

            if (two)
            {
                sheet.Text(x, y + body, box.X + box.Width - x - FamilySpace.S2, FamilyType.Caption, BoardWords.Pick(place, FamilyType.Caption, box.X + box.Width - x - FamilySpace.S2, facts.Wide) ?? place[^1], quiet);
            }
        }
    }
}

/// <summary>[S-21886] [S-21893] Hours of a field: which it covers, and where its events' blocks stand. Pure.</summary>
public static class BoardHours
{
    /// <summary>A block's top and height as drawn, and the height its time has.</summary>
    public readonly record struct Block(double Top, double Height, double True);

    /// <summary>
    /// The full hours from the first start to the last end of <paramref name="events"/> on <paramref name="days"/>. An event that began the day
    /// before does not pull the field to midnight: what is left of it is cut at the first hour, unless the day has nothing else.
    /// </summary>
    public static (int First, int End) Of(IEnumerable<CalendarEvent> events, IReadOnlyList<DateOnly> days, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(days);
        var (first, end, carried) = (24, 0, 0);
        var all = events.ToList();
        foreach (var day in days)
        {
            foreach (var item in all.Where(e => CalendarRules.OccursOn(e, day, zone)))
            {
                var to = (int)Math.Ceiling(DaySpan.Hour(item.End > item.Start ? item.End : item.Start, day, zone));
                if (CalendarRules.StartDay(item, zone) < day)
                {
                    carried = Math.Max(carried, to);
                    continue;
                }

                first = Math.Min(first, (int)Math.Floor(DaySpan.Hour(item.Start, day, zone)));
                end = Math.Max(end, to);
            }
        }

        first = first == 24 ? 0 : Math.Min(first, 23);
        end = Math.Max(end, carried);
        return (first, Math.Clamp(end, first + 1, 24));
    }

    /// <summary>
    /// The blocks of events from top to foot of each, <paramref name="least"/> high at least and one whole line under the one before: two that
    /// start together are both read. None passes <paramref name="foot"/>.
    /// </summary>
    public static IReadOnlyList<Block> Place(IReadOnlyList<(double From, double To)> events, double least, double foot)
    {
        ArgumentNullException.ThrowIfNull(events);
        var tops = new double[events.Count];
        var held = double.NegativeInfinity;
        for (var i = 0; i < events.Count; i++)
        {
            tops[i] = held = Math.Max(Math.Round(events[i].From), held + least);
        }

        // Pushed past the foot: up again from the last, each still a line over the next.
        var most = foot - least;
        for (var i = events.Count - 1; i >= 0; i--)
        {
            tops[i] = Math.Min(tops[i], most);
            most = tops[i] - least;
        }

        return [.. events.Select((e, i) =>
        {
            var time = Math.Max(0, Math.Round(e.To) - Math.Round(e.From) - 1);
            return new Block(tops[i], Math.Min(foot - tops[i], Math.Max(least, time)), time);
        })];
    }
}
