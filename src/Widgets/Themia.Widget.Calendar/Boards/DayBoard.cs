using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Calendar.Boards;

/// <summary>
/// [S-21884]..[S-21887] The day calendar in every box: how much of the day is left and until when the user is free, the day as a track with what
/// comes under it, and from 300 by 300 as a field in which every event has its hour and its length and what is empty is free. A box says
/// everything a smaller one inside it says. Pure.
/// </summary>
public static class DayBoard
{
    /// <summary>[S-21886] An hour of the field is at most this high.</summary>
    public const double MostHour = 80;

    /// <summary>[S-21886] The field stands from this body on: narrower a name would be cut in its block that a folded row says whole.</summary>
    public const double FieldWide = 300, FieldHigh = 270;

    /// <summary>[S-21886] How high the field is at least while days that come wait under it: they take the room first, then the field grows.</summary>
    public const double LeastField = 200;

    /// <summary>[S-21886] From this width what comes stands beside the field: the field keeps the width of a new card.</summary>
    public const double BesideFrom = 640;

    /// <summary>[S-21886] A block of the field is at least this high, and says its place from the second on.</summary>
    public const double LeastBlock = 16, PlaceBlock = 38;

    /// <summary>What rows keep free before a later day starts under the day's own, so that the field, whose parts are higher, holds as many days.</summary>
    private const double DayRoom = 30;

    /// <summary>[S-21885] From this width why the day is free stands on one line, narrower on two.</summary>
    private const double OneLine = 260;

    /// <summary>[S-21887] The days after the day that a card shows, so that only as much is loaded: tomorrow, or the week where its list has the room.</summary>
    public static int DaysAhead(double width, double height) => width >= BoardSheet.Of(BesideFrom) || height >= BoardSheet.Of(300) ? 6 : 1;

    /// <summary>[S-21884] The board of <paramref name="day"/> in a body <paramref name="width"/> by <paramref name="height"/>, the title bar not counted.</summary>
    /// <param name="most">In a card still too low for its title bar: how high the rows may reach, so that the bar costs none of them when it comes.</param>
    public static IReadOnlyList<BoardPart> Of(BoardFacts facts, DateOnly day, double width, double height, double most = double.PositiveInfinity)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var sheet = new BoardSheet();
        new Drawing(sheet, facts with { First = day }, day, width, height, Math.Min(height, most)).Draw();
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

    private sealed class Drawing(BoardSheet sheet, BoardFacts facts, DateOnly day, double width, double height, double reach)
    {
        private readonly List<CalendarEvent> _events = Counted(facts, day);
        private readonly DayTrack _track = DayTrack.Of(facts.Events, day, DaySpan.Of(facts.Events, [day], facts.Scope.Zone), facts.Scope.Now, facts.Scope.Zone, facts.Scope.Colour);
        private readonly bool _today = day == facts.Today;

        /// <summary>The day's entries of whole days and birthdays.</summary>
        private readonly List<EventRow> _whole =
            [.. EventRows.Lines(facts.Events, facts.Birthdays, day, day, facts.Scope, new EventListing(Headings: false)).Where(l => l.Kind == EventLineKind.AllDay).Select(l => l.Row!)];

        private int _left;

        private static double Of(double length) => BoardSheet.Of(length);

        private static double Side => BoardSheet.Side;

        private Locale Locale => facts.Locale;

        private string Clock(DateTimeOffset at) => ScheduleWords.Clock(Locale, at, facts.Scope.Zone);

        // ---- the words ([S-21885]) ---------------------------------------------------------------------------

        /// <summary>How many events the day has: those with a time, and where it has none its entries of whole days ("No events" never stands over one).</summary>
        private int Count => _events.Count > 0 ? _events.Count : _whole.Count(r => r.Event is { Declined: false });

        /// <summary>"4 left today", "Done for today", "Nothing today"; another day's "3 events". The shorter wordings after it.</summary>
        private string[] Headlines()
        {
            if (_today && _left > 0)
            {
                return [CalendarStr.Calendar_Board_LeftToday.Format(Locale, ("count", _left)), ScheduleWords.Left(Locale, _left)];
            }

            if (_today && _events.Count > 0)
            {
                return [CalendarStr.Calendar_Board_Done.Text(Locale), CalendarStr.Calendar_Board_DoneShort.Text(Locale)];
            }

            return Count > 0 ? [ScheduleWords.Events(Locale, Count, TimeSpan.Zero)]
                : _today ? [CalendarStr.Calendar_Board_Nothing.Text(Locale), CalendarStr.Calendar_Board_FreeDay.Text(Locale)]
                : [CalendarStr.WidgetsA_Calendar_NoEvents.Text(Locale)];
        }

        /// <summary>The headline's number, all of it that a card of 20 holds.</summary>
        private string Number => LocaleFormat.Integer(Locale, _today && _events.Count > 0 ? _left : Count);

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
                ({ } free, { } done) => [CalendarStr.Calendar_Board_FreeDone.Format(Locale, ("free", Clock(free)), ("done", Clock(done))), .. FreeWords(free)],
                (null, { } done) => [DoneWords(done)],
                _ => [],
            };
        }

        private string[] FreeWords(DateTimeOffset free)
            => [CalendarStr.Calendar_Board_FreeUntil.Format(Locale, ("time", Clock(free))), CalendarStr.Calendar_Board_FreeTo.Format(Locale, ("time", Clock(free)))];

        private string DoneWords(DateTimeOffset done) => CalendarStr.Calendar_Board_DoneAt.Format(Locale, ("time", Clock(done)));

        // ---- the forms ([S-21884]) ----------------------------------------------------------------------------

        public void Draw()
        {
            _left = _today ? BusyTime.Left(facts.Events, day, day, facts.Scope.Now, facts.Scope.Zone).Count : 0;
            if (width < Of(40) || (width < Of(100) && height < Of(48)))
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
            else if (width < Of(FieldWide) || height < Of(FieldHigh) || !Fielded())
            {
                if (width >= Of(760) && height >= Of(120) && Lines(today: true).Count > 0)
                {
                    Beside();
                }
                else
                {
                    Stack();
                }
            }
        }

        /// <summary>One line: "4", "4 left", "4 left today".</summary>
        private void Tiny() => BoardWords.Centre(sheet, width, height, facts, [.. Headlines().Select(h => (h, Number)), (Number, Number)]);

        /// <summary>From 40 by 48: the headline over the track.</summary>
        private void Small()
        {
            var step = FamilyType.BodyStrong;
            var side = FamilySpace.S1 / 2;
            var said = BoardWords.Pick(Headlines(), step, width - FamilySpace.S2, facts.Wide);
            if (said is null)
            {
                // What the line of a lower card says, as small as there.
                step = BoardWords.Strong;
                side = 0;
                said = Headlines().FirstOrDefault(h => facts.Wide(h, step) <= width) ?? Number;
            }

            var line = BoardSheet.LineOf(step);
            var top = Math.Round((height - line - FamilySpace.S2 - Of(6)) / 2);
            sheet.Text(side, top, width - (2 * side), step with { SemiBold = false }, BoardWords.Around(said, Number), BoardAlign.Centre);
            sheet.Track(Of(6), top + line + FamilySpace.S2, width - Of(12), _track, Of(6));
        }

        /// <summary>One line from 100 wide: the headline, at the right until when the user is free.</summary>
        private void Line()
        {
            // The words are those of the higher line, whose letters are larger: a higher card never says less.
            var step = BoardSheet.Lone(height) with { SemiBold = true };
            var room = width - (2 * Side);
            var head = BoardWords.Pick(Headlines(), FamilyType.BodyStrong, room, facts.Wide) ?? Headlines()[^1];
            sheet.Text(Side, (height - BoardSheet.LineOf(step)) / 2, room, step, head);
            AtEnd(head, (height - BoardSheet.Caption) / 2);
        }

        /// <summary>The line of reasons at the right of the headline, the longest wording that fits beside it.</summary>
        private void AtEnd(string head, double y)
        {
            var room = width - (2 * Side) - facts.Wide(head, FamilyType.BodyStrong) - FamilySpace.S3;
            if (BoardWords.Pick(Whys(), FamilyType.Caption, room, facts.Wide) is { } why)
            {
                var wide = facts.Wide(why, FamilyType.Caption) + 1;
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
            AtEnd(head, middle - Of(20));
            sheet.Track(Side, middle + Of(8), width - (2 * Side), _track);
        }

        /// <summary>A column of 100 to 179: the headline, the reasons one under the other, the track, and the events under it from where one fits.</summary>
        private void Tile()
        {
            var room = width - (2 * Side);
            var y = Of(36);
            if (BoardWords.Pick(Count == 0 ? Headlines()[..1] : Headlines(), FamilyType.Title, room, facts.Wide) is null)
            {
                // "Nothing today" on two lines: its words stay whole.
                var top = facts.Marked && height >= Of(100) ? Of(22) : Of(6); // under the mark of a failed sync
                sheet.Text(Side, top, room, FamilyType.Title, Headlines()[0], lines: 2);
                y = top + (2 * BoardSheet.LineOf(FamilyType.Title));
            }
            else
            {
                Title(Of(8), room);
            }

            foreach (var (said, lines) in Reasons(room))
            {
                // A wording that would push the track out of the card is not said.
                if (y + (lines * BoardSheet.Caption) + Of(6) + DayTrack.Mark + DayTrack.NowOver <= height)
                {
                    sheet.Text(Side, y, room, FamilyType.Caption, said, ColourRole.TextSecondary, lines: lines);
                    y += lines * BoardSheet.Caption;
                }
            }

            var track = Math.Max(Of(78), y + Of(6));
            sheet.Track(Side, track, room, _track);

            // The second event waits until a card with a title bar, a little wider, holds it too.
            var under = height - track - Of(20);
            Rows(new GraphBox(0, track + Of(18), width, Math.Max(Math.Min(under, Of(70)), under - Of(20))));
        }

        private void Title(double y, double room)
        {
            var clear = room - (facts.Marked ? Of(WeekBoard.MarkRoom) : 0);
            var said = BoardWords.Pick(Headlines(), FamilyType.Title, clear, facts.Wide);

            // Beside the mark of a failed sync in the narrowest card it is a step smaller, on the same middle.
            var step = said is null ? FamilyType.BodyStrong : FamilyType.Title;
            sheet.Text(Side, y + ((BoardSheet.LineOf(FamilyType.Title) - BoardSheet.LineOf(step)) / 2), clear, step, said ?? BoardWords.Pick(Headlines(), step, clear, facts.Wide) ?? Number);
        }

        /// <summary>[S-21885] The reasons under the headline: on one line, or free until when and done when on a line each, whatever their words are, where the card is narrow.</summary>
        private List<(string Said, int Lines)> Reasons(double room)
        {
            var whys = Whys();
            if (Free is not { } free || Done is not { } done || _left == 0)
            {
                return BoardWords.Pick(whys, FamilyType.Caption, room, facts.Wide) is { } why ? [(why, 1)] : [];
            }

            if (room >= Of(OneLine) - (2 * Side) && facts.Wide(whys[0], FamilyType.Caption) + 1 <= room)
            {
                return [(whys[0], 1)];
            }

            List<(string, int)> said = [BoardWords.Pick(FreeWords(free), FamilyType.Caption, room, facts.Wide) is { } until ? (until, 1) : (FreeUntilOn(free), 2)];
            if (BoardWords.Pick([DoneWords(done)], FamilyType.Caption, room, facts.Wide) is { } last)
            {
                said.Add((last, 1));
            }

            return said;
        }

        /// <summary>"Free until 11:00 AM" over two lines, the time never parted.</summary>
        private string FreeUntilOn(DateTimeOffset free) => CalendarStr.Calendar_Board_FreeUntil.Format(Locale, ("time", Clock(free).Replace(' ', '\u00a0')));

        /// <summary>The headline and its reasons; returns where what follows them starts.</summary>
        private double Lead(double across)
        {
            var room = across - (2 * Side);
            Title(FamilySpace.S1, room);
            var y = FamilySpace.S1 + BoardSheet.LineOf(FamilyType.Title);
            foreach (var (said, lines) in Reasons(room))
            {
                sheet.Text(Side, y, room, FamilyType.Caption, said, ColourRole.TextSecondary, lines: lines);
                y += lines * BoardSheet.Caption;
            }

            return y;
        }

        /// <summary>The headline, the day's track with its hours, and what comes; returns where that starts.</summary>
        private double Tracked(double across)
        {
            var y = Lead(across) + FamilySpace.S2;
            var axis = height >= y + Of(8) + BoardSheet.AxisHeight;
            sheet.Track(Side, y, across - (2 * Side), _track, axis: axis);
            return y + (axis ? Of(12) + BoardSheet.AxisHeight : Of(16));
        }

        /// <summary>From 180 by 90: what comes under the day's track.</summary>
        private void Stack()
        {
            var top = Tracked(width);
            Rows(new GraphBox(0, top, width, reach - top - 2));
        }

        /// <summary>From 760 wide, too low for the field or with none, and something to come: the day at the left, what comes beside it, in columns wide enough for a row with its length and Join.</summary>
        private void Beside()
        {
            var lead = Of(220);
            var top = Tracked(lead);
            var kept = Whole(new GraphBox(0, top, lead, height - top - FamilySpace.S1), int.MaxValue);
            var across = width - lead - (facts.Marked ? Of(WeekBoard.MarkRoom) : 0);
            var columns = Math.Max(1, (int)Math.Floor(across / EventRowLayout.Arrivals(facts.Times, facts.Wide).Length));
            var lines = Lines(today: true).Where(l => l.Kind != EventLineKind.AllDay || l.Day != day || !_whole.Take(kept).Any(r => r.Name == l.Row!.Name)).ToList();
            Listed(lines, new GraphBox(lead, FamilySpace.S1, Math.Floor(across / columns), reach - FamilySpace.S2), columns);
        }

        /// <summary>The day's entries of whole days, one line each, as many as <paramref name="room"/> holds and <paramref name="most"/>; returns how many.</summary>
        private int Whole(GraphBox room, int most)
        {
            var line = EventRowLayout.QuietLine;
            var kept = Math.Min(most, Math.Min(_whole.Count, (int)Math.Max(0, Math.Floor(room.Height / line))));
            for (var i = 0; i < kept; i++)
            {
                sheet.Add(new BoardRow(new GraphBox(room.X, room.Y + (i * line), room.Width, line), _whole[i], Joins: false));
            }

            return kept;
        }

        /// <summary>The coming events' lines: the day's own and the days after it, or those after it alone.</summary>
        private List<EventLine> Lines(bool today)
            => [.. facts.Lines(today ? day : day.AddDays(1), day.AddDays(DaysAhead(width, height)), new EventListing(Headings: true)).SkipWhile(l => l.Kind == EventLineKind.Heading && l.Day == day)];

        private void Rows(GraphBox room) => Listed(Lines(today: true), room, 1);

        /// <summary>
        /// [S-21882] <paramref name="lines"/> in <paramref name="columns"/> columns, the first one's box <paramref name="room"/>. Under 260 wide a row is 60 (under 180 its
        /// column's 70); wider the next event 60, or 40 or 30 where only that fits, and the others 40 where all of the day fits so, else 30.
        /// </summary>
        private void Listed(List<EventLine> lines, GraphBox room, int columns)
        {
            var narrow = room.Width < EventRowLayout.TimesFrom ? Of(70) : room.Width < EventRowLayout.JoinFrom ? EventRowLayout.Regular : 0;
            var next = narrow > EventRowLayout.Regular || room.Height >= EventRowLayout.Regular ? Math.Max(narrow, EventRowLayout.Regular)
                : room.Height >= EventRowLayout.Dense ? EventRowLayout.Dense
                : EventRowLayout.Compact;
            double Height(EventLine line, double row) => line.Kind != EventLineKind.Event ? BoardRows.HeightOf(line, room.Width, row, next) : line.Row!.Next ? next : narrow > 0 ? narrow : row;
            var own = lines.Where(l => l.Day == day).ToList();
            var row = own.Sum(l => Height(l, EventRowLayout.Dense)) <= room.Height * columns ? EventRowLayout.Dense : EventRowLayout.Compact;
            if (columns == 1 && own.Count > 0 && _events.Count > 0)
            {
                var rest = BoardRows.Lay(sheet, facts, own, 0, room, l => Height(l, row));
                var used = own.Sum(l => Height(l, row));
                if (rest == own.Count)
                {
                    BoardRows.Lay(sheet, facts, [.. lines.Skip(own.Count)], 0, room with { Y = room.Y + used, Height = room.Height - used - Of(DayRoom) }, l => Height(l, row));
                }

                return;
            }

            var from = 0;
            for (var i = 0; i < columns; i++)
            {
                from = BoardRows.Lay(sheet, facts, lines, from, room with { X = room.X + (i * room.Width) }, l => Height(l, row), counts: i == columns - 1);
            }
        }

        /// <summary>
        /// From 300 by 300: the headline, the next event's facts, and the day's field; under it the days that come, from 640 wide beside it.
        /// False, and nothing drawn, for a day without a field: nothing on it at a time, today nothing left, or more events than lines.
        /// </summary>
        private bool Fielded()
        {
            if (_events.Count == 0 || (_today && _left == 0))
            {
                return false;
            }

            var beside = width >= Of(BesideFrom) ? Math.Max(Of(292), Math.Floor(width * 0.42)) : 0;
            var across = width - beside;

            // The rest is known before a part is drawn: two entries of whole days at most, the field is what the card is for.
            var next = _today && facts.Next is { } first && _events.Contains(first) ? first : null;
            var entries = Math.Min(2, _whole.Count);
            var top = FamilySpace.S1 + BoardSheet.LineOf(FamilyType.Title) + (Reasons(across - (2 * Side)).Sum(r => r.Lines) * BoardSheet.Caption) + FamilySpace.S1;
            var under = top + (next is null ? 0 : Of(26)) + (entries * EventRowLayout.QuietLine) + FamilySpace.S1;
            var room = height - Of(10) - under;
            var lines = beside > 0 ? [] : Lines(today: false);
            var coming = Coming(lines, room - Of(LeastField) - FamilySpace.S2);
            if (Field.Of(facts, day, _events, room - (coming > 0 ? coming + FamilySpace.S2 : 0)) is not { } field)
            {
                return false;
            }

            _ = Lead(across);
            if (next is not null)
            {
                Next(next, top, across);
                top += Of(26);
            }

            _ = Whole(new GraphBox(0, top, across, entries * EventRowLayout.QuietLine), entries);
            var tall = Math.Min(field.Hours * Of(MostHour), room - (coming > 0 ? coming + FamilySpace.S2 : 0));
            field.Draw(sheet, new GraphBox(Side, under, across - (2 * Side), tall));
            if (coming > 0)
            {
                BoardRows.Lay(sheet, facts, lines, 0, new GraphBox(0, under + tall + FamilySpace.S2, width, coming), Dense, counts: false);
            }

            if (beside > 0)
            {
                BoardRows.Lay(sheet, facts, Lines(today: false), 0, new GraphBox(across, FamilySpace.S1, beside - (facts.Marked ? Of(WeekBoard.MarkRoom) : 0), height - FamilySpace.S2), Dense, counts: false);
            }

            return true;
        }

        private static double Dense(EventLine line) => BoardRows.HeightOf(line, double.PositiveInfinity, EventRowLayout.Dense, EventRowLayout.Dense);

        /// <summary>How high the whole lines are that <paramref name="room"/> holds; a heading never the last.</summary>
        private static double Coming(List<EventLine> lines, double room)
        {
            var (y, kept) = (0.0, 0.0);
            foreach (var line in lines)
            {
                y += Dense(line);
                if (y > room)
                {
                    break;
                }

                kept = line.IsItem ? y : kept;
            }

            return kept;
        }

        /// <summary>[S-21888] What the next event's block has no room for: "in 18m · Room 4.12 · Ana Silva", and its Join at the right.</summary>
        private void Next(CalendarEvent next, double y, double across)
        {
            var row = EventRows.Of(next, facts.Scope, next);
            var end = across - Side;
            if (row.Joins)
            {
                var button = Math.Max(Of(EventRowLayout.JoinWidth), facts.Wide(Strings.Get(Locale, Str.Schedule_Join), FamilyType.Caption) + (2 * FamilySpace.S2));
                sheet.Add(new BoardJoin(new GraphBox(end - button, y, button, Of(EventRowLayout.JoinHeight)), row));
                end -= button + FamilySpace.ColumnGap;
            }

            var room = end - Side - facts.Wide(row.Soon, BoardWords.Strong) - 1;
            string[] wheres = row.Organizer.Length > 0 ? [.. row.Places.Select(p => p + ScheduleWords.Dot + row.Organizer), row.Organizer, .. row.Places] : [.. row.Places];
            var where = BoardWords.Pick(wheres.Select(w => ScheduleWords.Dot + w), FamilyType.Caption, room, facts.Wide) ?? string.Empty;
            sheet.Text(Side, y + ((Of(EventRowLayout.JoinHeight) - BoardSheet.Caption) / 2), end - Side, FamilyType.Caption,
                [new EventPiece(row.Soon, ColourRole.TextPrimary, Strong: true), new EventPiece(where, ColourRole.TextSecondary)], opens: next);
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
                    sheet.Text(panel.X + BoardSheet.Of(10), from + ((to - from - BoardSheet.Caption) / 2), panel.Width - BoardSheet.Of(20), FamilyType.Caption, ScheduleWords.Free(facts.Locale, gap.Length), ColourRole.TextTertiary);
                }
            }

            for (var i = 0; i < events.Count; i++)
            {
                var block = blocks[i];
                Block(sheet, events[i], block, new GraphBox(room.X, 0, gutter - FamilySpace.S1, 0), panel, ranged, i > 0 && events.Take(i).Any(e => e.End > events[i].Start), i + 1 < events.Count ? blocks[i + 1].Top - blocks[i].Top : block.Height);
            }

            if (day == facts.Today && DaySpan.Hour(facts.Scope.Now, day, facts.Scope.Zone) is var now && now >= first && now <= end)
            {
                sheet.NowLine(panel.X - FamilySpace.S1, At(facts.Scope.Now), panel.Width + FamilySpace.S1, facts.Wide);
            }
        }

        private void Block(BoardSheet sheet, CalendarEvent item, BoardHours.Block block, GraphBox times, GraphBox panel, bool ranged, bool overlaps, double toNext)
        {
            var (next, over) = (facts.IsNext(item), facts.Over(item));
            var caption = BoardSheet.Caption;

            // Its words stand over the block that begins in it.
            var clear = Math.Min(block.Height, toNext);
            var quiet = over ? ColourRole.TextTertiary : ColourRole.TextSecondary;
            var tight = clear < BoardSheet.LineOf(FamilyType.Body);
            var at = tight ? (clear - caption) / 2 : 2;
            var start = ScheduleWords.Clock(facts.Locale, item.Start, facts.Scope.Zone);

            sheet.Text(times.X, block.Top + at, times.Width, FamilyType.Caption, [new EventPiece(start, next ? ColourRole.TextPrimary : quiet, next)]);
            var step = overlaps ? BoardSheet.Of(12) : 0;
            var box = new GraphBox(panel.X + step, block.Top, panel.Width - step, block.Height);
            sheet.Add(new BoardFill(box, BoardPaint.Role, ColourRole.Subtle, Opens: item));
            sheet.Add(new BoardFill(new GraphBox(box.X, box.Y, BoardSheet.Of(4), Math.Max(FamilySpace.S1, Math.Min(block.Height, block.True))), BoardPaint.Calendar, Colour: facts.Scope.Colour(item), Opacity: over ? DayTrack.OverShade : 1, Radius: 1));

            var range = ranged ? ScheduleWords.Range(facts.Locale, item, facts.Scope.Zone) : string.Empty;
            var wide = facts.Wide(range, FamilyType.Caption);

            // The name starts where the rows' names do, and ends where theirs end: the block's own end is the card's inset.
            var x = box.X + BoardSheet.Of(10);
            var room = box.X + box.Width - x - (wide > 0 ? wide + (2 * FamilySpace.S2) : 0);
            var body = BoardSheet.LineOf(FamilyType.Body);
            var place = EventRows.PlacesOf(item.Location);
            var folds = clear >= 2 * body && facts.Wide(EventRows.NameOf(facts.Locale, item), next ? FamilyType.BodyStrong : FamilyType.Body) > room;
            var two = !folds && clear >= BoardSheet.Of(PlaceBlock) && place.Count > 0;
            var y = two ? block.Top + 1 : block.Top + ((clear - ((folds ? 2 : 1) * body)) / 2);
            if (tight)
            {
                // The letters stand on the block's middle, not their line, whose room under them is the larger: the time's baseline is theirs.
                y = block.Top + at - 3;
            }

            sheet.Text(x, y, room, next ? FamilyType.BodyStrong : FamilyType.Body, [new EventPiece(EventRows.NameOf(facts.Locale, item), over ? ColourRole.TextTertiary : ColourRole.TextPrimary, next)], lines: folds ? 2 : 1, opens: item);
            if (wide > 0)
            {
                sheet.Text(box.X + box.Width - FamilySpace.S2 - wide - 1, y + (tight ? 3 : 2), wide + 1, FamilyType.Caption, range, quiet, BoardAlign.End);
            }

            if (two)
            {
                sheet.Text(x, y + body, box.X + box.Width - x - FamilySpace.S2, FamilyType.Caption, BoardWords.Pick(place, FamilyType.Caption, box.X + box.Width - x - FamilySpace.S2, facts.Wide) ?? string.Empty, quiet);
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
