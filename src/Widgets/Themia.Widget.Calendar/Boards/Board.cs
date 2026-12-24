using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Calendar.Boards;

/// <summary>Where a text stands in its box.</summary>
public enum BoardAlign
{
    Start,
    Centre,
    End,
}

/// <summary>[S-21880] One part of a board and its box, whole DIPs from the body's top left.</summary>
public abstract record BoardPart(GraphBox Box);

/// <summary>A text in its colours; <paramref name="Opens"/>: the event a click on it opens.</summary>
public sealed record BoardText(GraphBox Box, TypeStep Step, IReadOnlyList<EventPiece> Pieces, BoardAlign Align = BoardAlign.Start, int Lines = 1, CalendarEvent? Opens = null, bool Struck = false)
    : BoardPart(Box)
{
    public string Text => string.Concat(Pieces.Select(p => p.Text));
}

/// <summary>What a fill is painted with.</summary>
public enum BoardPaint
{
    /// <summary>A role of the theme.</summary>
    Role,

    /// <summary>An event's calendar colour, null the accent.</summary>
    Calendar,
}

/// <summary>A filled box; <paramref name="Opens"/>: the event it is, which a click opens.</summary>
public sealed record BoardFill(GraphBox Box, BoardPaint Paint, ColourRole Role = ColourRole.Clear, string? Colour = null, double Opacity = 1, double Radius = 0, CalendarEvent? Opens = null)
    : BoardPart(Box);

/// <summary>A day's track (<see cref="DayTrack"/>).</summary>
public sealed record BoardTrack(GraphBox Box, DayTrack Track, double Mark, bool Axis, double Over) : BoardPart(Box);

/// <summary>An event's row (<see cref="EventRowLayout"/>); <paramref name="Joins"/>: with its Join; <paramref name="Folds"/>: a long name takes a second line.</summary>
public sealed record BoardRow(GraphBox Box, EventRow Row, bool Joins, bool Folds = false) : BoardPart(Box);

/// <summary>An event's Join alone, where its facts are a line of the board.</summary>
public sealed record BoardJoin(GraphBox Box, EventRow Row) : BoardPart(Box);

/// <summary>The room of one day: a click chooses it, the pointer on it lights it in the other calendars.</summary>
public sealed record BoardDay(GraphBox Box, DateOnly Day) : BoardPart(Box);

/// <summary>[S-21880] What the day and the week draw from: the events loaded, their words' scope, and the ruler of the texts.</summary>
public sealed record BoardFacts(IReadOnlyList<CalendarEvent> Events, IReadOnlyList<Birthday> Birthdays, EventScope Scope, Func<string, TypeStep, double> Wide)
{
    public DateOnly Today => Scope.Today;

    public Locale Locale => Scope.Locale;

    private readonly CalendarEvent? _next = NextMeetingRules.Pick(Events, Scope.Now);

    /// <summary>The first day shown, before which nothing is known; null: today or before.</summary>
    public DateOnly? First { get; init; }

    /// <summary>The mark of a failed sync stands at the top right corner of the board.</summary>
    public bool Marked { get; init; }

    /// <summary>The event that comes next, a running one counted; null where the days shown start after today, whose next event is another one.</summary>
    public CalendarEvent? Next => First > Today ? null : _next;

    /// <summary>[S-21871] The lines of the days' events; only the one next event is next in them.</summary>
    public IReadOnlyList<EventLine> Lines(DateOnly first, DateOnly last, EventListing listing)
    {
        var lines = EventRows.Lines(Events, Birthdays, first, last, Scope, listing);
        return Next is not null ? lines : [.. lines.Select(l => l.Row is { Next: true } row ? l with { Row = row with { Next = false, Soon = string.Empty } } : l)];
    }

    public bool IsNext(CalendarEvent item) => Next is { } next && CalendarShare.Key(next).Equals(CalendarShare.Key(item));

    public bool Over(CalendarEvent item) => BusyTime.Over(item, Scope.Now, Scope.Zone);

    /// <summary>The width of a row's time column.</summary>
    public double Times { get; } = EventRowLayout.TimeColumn(Scope.Locale, Wide);
}

/// <summary>[S-21880] The parts of a board as they are laid, the later over the earlier. Every box is whole DIPs. Pure.</summary>
public sealed class BoardSheet
{
    /// <summary>The side inset, and the lines of the four steps the boards use.</summary>
    public const double Side = FamilySpace.Inset;

    /// <summary>[S-20827] Where the mark of a failed sync stands on a board <paramref name="width"/> wide without a title bar: at the right end of its headline's line.</summary>
    public static GraphBox Mark(double width) => new(width - Side - FamilyShape.Icon, Of(6), FamilyShape.Icon, FamilyShape.Icon);

    /// <summary>
    /// [S-20827] Where the mark stands in a card of any size without a title bar, and the room the board gives it at its end or over it: from 100 by 100 none,
    /// its lines go round the corner; smaller the board is laid in what is left. No mark where only its one text stands (20 by 20, 40 by 20).
    /// </summary>
    public static (GraphBox Mark, double End, double Top) MarkIn(double width, double height)
    {
        if (width >= Of(100) && height >= Of(100))
        {
            return (Mark(width), 0, 0);
        }

        var (end, top) = CalendarForms.MarkAt(width, height);
        if (end <= 0 && top <= 0)
        {
            return default;
        }

        var icon = FamilyShape.Icon;
        var y = top > 0 ? 1 : height < Of(48) ? Math.Round((height - icon) / 2) : Of(6);
        return (new GraphBox(top > 0 ? Math.Round((width - icon) / 2) : width - icon - 1, y, icon, icon), end, top);
    }

    /// <summary>
    /// [S-20055] How far a transparent board without a title bar stands over its card, at the top and at the foot: the room a board keeps there
    /// at the least. A low one is centred and keeps none, so it takes the form of its real height.
    /// </summary>
    public static (double Top, double Foot) Over(double height) => height < Of(100) ? default : (Of(6), Of(2));

    private readonly List<BoardPart> _parts = [];

    public IReadOnlyList<BoardPart> Parts => _parts;

    /// <summary>A length of the design at the user's text size.</summary>
    public static double Of(double length) => CardForms.Of(length);

    public static double LineOf(TypeStep step) => Math.Ceiling(step.LineHeight);

    public static double Caption => LineOf(FamilyType.Caption);

    /// <summary>The step of a card's one line: Body, and Caption under 24 high, where Body's letters would stand on the card's edge.</summary>
    public static TypeStep Lone(double height) => height < Of(24) ? FamilyType.Caption : FamilyType.Body;

    public void Add(BoardPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        var b = part.Box;
        if (b.Width > 0 && b.Height > 0)
        {
            _parts.Add(part with { Box = new GraphBox(Math.Round(b.X), Math.Round(b.Y), Math.Round(b.Width), Math.Round(b.Height)) });
        }
    }

    /// <summary>One text on its step's lines at <paramref name="x"/>, <paramref name="y"/>.</summary>
    public void Text(double x, double y, double width, TypeStep step, IReadOnlyList<EventPiece> pieces, BoardAlign align = BoardAlign.Start, int lines = 1, CalendarEvent? opens = null, bool struck = false)
    {
        if (pieces.Any(p => p.Text.Length > 0))
        {
            Add(new BoardText(new GraphBox(x, y, width, lines * LineOf(step)), step, pieces, align, lines, opens, struck));
        }
    }

    public void Text(double x, double y, double width, TypeStep step, string text, ColourRole role = ColourRole.TextPrimary, BoardAlign align = BoardAlign.Start, int lines = 1)
        => Text(x, y, width, step, [new EventPiece(text, role)], align, lines);

    /// <summary>
    /// The line of now over a field, from <paramref name="x"/>, <paramref name="y"/> its middle: it leaves out the texts it would run through,
    /// for a name with a line through it reads as called off. Drawn after them.
    /// </summary>
    public void NowLine(double x, double y, double width, Func<string, TypeStep, double> wide)
    {
        ArgumentNullException.ThrowIfNull(wide);
        var (top, end) = (Math.Round(y) - 1, x + width);
        foreach (var text in _parts.OfType<BoardText>().Where(t => t.Box.X >= x && t.Box.X < end && Crossed(t, top)).OrderBy(t => t.Box.X).ToList())
        {
            var said = text.Lines > 1 ? text.Box.Width : Math.Min(text.Box.Width, text.Pieces.Sum(p => wide(p.Text, text.Step with { SemiBold = p.Strong })));
            var from = text.Align == BoardAlign.End ? text.Box.X + text.Box.Width - said : text.Box.X;
            Segment(x, from - FamilySpace.S1);
            x = Math.Max(x, from + said + FamilySpace.S1);
        }

        Segment(x, end);

        void Segment(double from, double to)
        {
            if (to - from >= 2)
            {
                Add(new BoardFill(new GraphBox(from, top, to - from, 2), BoardPaint.Role, ColourRole.TextPrimary, Radius: 1));
            }
        }
    }

    /// <summary>Whether a line 2 high at <paramref name="top"/> runs through the letters of <paramref name="text"/>, not the empty part of their line.</summary>
    private static bool Crossed(BoardText text, double top)
    {
        var air = Math.Floor((text.Step.LineHeight - text.Step.FontSize) / 2);
        return top + 2 > text.Box.Y + air && top < text.Box.Y + text.Box.Height - air;
    }

    /// <summary>A track whose events stand at <paramref name="y"/> (its box starts over them, for the mark of now).</summary>
    public void Track(double x, double y, double width, DayTrack track, double mark = DayTrack.Mark, bool axis = false, double over = DayTrack.NowOver)
        => Add(new BoardTrack(new GraphBox(x, y - over, width, mark + (2 * over) + (axis ? AxisHeight - over : 0)), track, mark, axis, over));

    /// <summary>From the events' foot to the hours' foot under a track.</summary>
    public static double AxisHeight => FamilySpace.S1 + Caption;
}

/// <summary>[S-21881] The words of the boards and which of several wordings a room holds. Pure.</summary>
public static class BoardWords
{
    /// <summary>A strong Caption.</summary>
    public static TypeStep Strong => EventRowLayout.CaptionStrong;

    /// <summary>The first of <paramref name="wordings"/> that fits <paramref name="room"/>, or null: a wording is whole or not said.</summary>
    public static string? Pick(IEnumerable<string> wordings, TypeStep step, double room, Func<string, TypeStep, double> wide)
        => wordings.FirstOrDefault(w => w.Length > 0 && wide(w, step) + 1 <= room);

    /// <summary>
    /// A sentence with its figure in <paramref name="strong"/>: <paramref name="figure"/> strong in the primary colour, the words round it in the
    /// secondary one.
    /// </summary>
    public static IReadOnlyList<EventPiece> Around(string sentence, string figure, ColourRole rest = ColourRole.TextSecondary)
    {
        var at = figure.Length == 0 ? -1 : sentence.IndexOf(figure, StringComparison.Ordinal);
        if (at < 0)
        {
            return [new EventPiece(sentence, rest)];
        }

        EventPiece[] pieces = [new(sentence[..at], rest), new(figure, ColourRole.TextPrimary, Strong: true), new(sentence[(at + figure.Length)..], rest)];
        return [.. pieces.Where(p => p.Text.Length > 0)];
    }

    /// <summary>A length in one unit for the smallest cards, rounded down: "5h", "3d"; under an hour the minutes.</summary>
    public static string Hours(Locale locale, TimeSpan time)
        => time < TimeSpan.FromHours(1) ? ScheduleWords.Length(locale, time)
            : time < TimeSpan.FromDays(1) ? Strings.Format(locale, Str.WidgetsB_Time_HoursCompact, ("count", (long)time.TotalHours))
            : Strings.Format(locale, Str.WidgetsB_Time_DaysCompact, ("count", (long)time.TotalDays));

    /// <summary>[S-21891] Two days as one span, the month once where both are of it: "Dec 20 – 26", "Dec 27 – Jan 2".</summary>
    public static string Span(DateOnly first, DateOnly last, Locale locale)
    {
        var (from, to) = (LocaleFormat.Date(locale, first, DateStyle.MonthDayShort), LocaleFormat.Date(locale, last, DateStyle.MonthDayShort));
        if (first.Month == last.Month && first.Year == last.Year)
        {
            var (a, b) = (LocaleFormat.Integer(locale, first.Day), LocaleFormat.Integer(locale, last.Day));
            if (to.StartsWith(from[..^Math.Min(a.Length, from.Length)], StringComparison.Ordinal) && from.EndsWith(a, StringComparison.Ordinal) && to.EndsWith(b, StringComparison.Ordinal))
            {
                to = b;
            }
            else if (from.StartsWith(a, StringComparison.Ordinal) && to.StartsWith(b, StringComparison.Ordinal) && from[a.Length..] == to[b.Length..])
            {
                // The day first: the month is the last one's.
                from = from[a.Length..] is ['.', ..] ? a + "." : a;
            }
        }

        return Strings.Format(locale, Str.WidgetsA_Calendar_Range, ("from", from), ("to", to));
    }

    /// <summary>How wide <paramref name="text"/> is on two lines, parted where that is narrowest; a single word its own width.</summary>
    public static double OnTwoLines(string text, TypeStep step, Func<string, TypeStep, double> wide)
    {
        ArgumentNullException.ThrowIfNull(text);
        var least = wide(text, step);
        for (var at = text.IndexOf(' ', StringComparison.Ordinal); at > 0; at = text.IndexOf(' ', at + 1))
        {
            least = Math.Min(least, Math.Max(wide(text[..at], step), wide(text[(at + 1)..], step)));
        }

        return least + 1;
    }

    /// <summary>The family's least step, 9 and strong: a word alone in a card with no room for Caption.</summary>
    public static TypeStep Least => MeterSteps.Of(MeterStep.Least);

    /// <summary>One line in the middle of a small card: the first of <paramref name="wordings"/> that fits between 2 at either side, else the last, from edge to edge.</summary>
    public static void Centre(BoardSheet sheet, double width, double height, BoardFacts facts, params (string Sentence, string Figure)[] wordings)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(facts);
        var room = width - FamilySpace.S1;
        var said = wordings.FirstOrDefault(w => w.Sentence.Length > 0 && facts.Wide(w.Sentence, Strong) <= room);
        var side = FamilySpace.S1 / 2;
        if (said.Sentence is null)
        {
            (said, side) = (wordings[^1], 0);
        }

        // The least word still too wide (20 wide at a larger widget scale) takes the least step: cut, "18′" is no time at all.
        var step = side > 0 || facts.Wide(said.Sentence, Strong) <= width ? FamilyType.Caption : Least;
        sheet.Text(side, (height - BoardSheet.Caption) / 2, width - (2 * side), step, Around(said.Sentence, said.Figure), BoardAlign.Centre);
    }
}

/// <summary>[S-21882] Rows of events under or beside a picture: whole ones only, and what is left said. Pure.</summary>
public static class BoardRows
{
    /// <summary>
    /// The <paramref name="lines"/> from <paramref name="from"/> in a column: <paramref name="heightOf"/> gives a line's height; a heading or a
    /// free line never ends the column. Where not all of today stands and a line is free, "2 more today". Returns the first line not drawn.
    /// </summary>
    public static int Lay(BoardSheet sheet, BoardFacts facts, IReadOnlyList<EventLine> lines, int from, GraphBox room, Func<EventLine, double> heightOf, bool joins = true, bool counts = true)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(heightOf);
        var (y, foot, i) = (room.Y, room.Y + room.Height, from);

        // Free time and the count stand where the names of the events' rows do; a narrow card's rows have their time over the name.
        var rows = lines.Where(l => l.Kind == EventLineKind.Event).Select(heightOf).DefaultIfEmpty(EventRowLayout.Dense).Min();
        var start = room.Width < EventRowLayout.JoinFrom ? BoardSheet.Side + BoardSheet.Of(10) : EventRowLayout.TextStart(room.Width, rows, facts.Times, facts.Wide);
        for (; i < lines.Count; i++)
        {
            var line = lines[i];
            var height = heightOf(line);
            var needs = height + (line.IsItem ? 0 : i + 1 < lines.Count ? heightOf(lines[i + 1]) : room.Height);
            if (y + needs > foot)
            {
                break;
            }

            Line(sheet, facts, line, new GraphBox(room.X, y, room.Width, height), joins, start);
            y += height;
        }

        // The timed ones, as the headline counts them.
        var rest = lines.Skip(i).Count(l => l.Kind == EventLineKind.Event && l.Day == facts.Today);
        if (counts && rest > 0 && i > from && foot - y >= BoardSheet.Caption)
        {
            var wide = room.Width - start - BoardSheet.Side;
            var more = BoardWords.Pick([CalendarStr.Calendar_Board_MoreToday.Plural(facts.Locale, rest), "+" + LocaleFormat.Integer(facts.Locale, rest)], FamilyType.Caption, wide, facts.Wide);
            sheet.Text(room.X + start, y, wide, FamilyType.Caption, more ?? string.Empty, ColourRole.TextTertiary);
        }

        return i;
    }

    private static void Line(BoardSheet sheet, BoardFacts facts, EventLine line, GraphBox box, bool joins, double start)
    {
        var side = BoardSheet.Side;
        switch (line.Kind)
        {
            case EventLineKind.Heading:
                var end = facts.Wide(line.End, FamilyType.Caption);
                var shows = line.End.Length > 0 && facts.Wide(line.Text, FamilyType.BodyStrong) + end + FamilySpace.S2 <= box.Width - (2 * side);
                var step = FamilyType.Body;
                var y = box.Y + Math.Max(0, box.Height - BoardSheet.LineOf(step) - FamilySpace.S1);
                var room = box.Width - (2 * side) - (shows ? end + FamilySpace.S2 : 0);

                // A date is never cut: in the narrowest column its weekday alone.
                var day = BoardWords.Pick([line.Text], FamilyType.BodyStrong, room, facts.Wide) ?? LocaleFormat.WeekdayName(facts.Locale, line.Day.DayOfWeek, NameWidth.Short);
                List<EventPiece> said = [new(day, ColourRole.TextPrimary, Strong: true)];
                if (line.Unit.Length > 0 && facts.Wide(line.Text, FamilyType.BodyStrong) + facts.Wide(" " + line.Unit, step) + 1 <= room)
                {
                    said.Add(new EventPiece(" " + line.Unit, ColourRole.TextSecondary));
                }

                sheet.Text(box.X + side, y, room, step, said);
                if (shows)
                {
                    sheet.Text(box.X + box.Width - side - end, y + ((BoardSheet.LineOf(step) - BoardSheet.Caption) / 2), end, FamilyType.Caption, line.End, ColourRole.TextSecondary, BoardAlign.End);
                }

                break;

            case EventLineKind.Free:
                sheet.Text(box.X + start, box.Y + ((box.Height - BoardSheet.Caption) / 2), box.Width - start - side, FamilyType.Caption, line.Text, ColourRole.TextTertiary);
                break;

            default:
                sheet.Add(new BoardRow(box, line.Row!, joins, Folds: line.Row!.Next || box.Width < EventRowLayout.JoinFrom || (line.Kind == EventLineKind.AllDay && start <= side + BoardSheet.Of(10))));
                break;
        }
    }

    /// <summary>A line's height under or beside a picture: a row <paramref name="row"/>, the next event <paramref name="next"/>; on a card under 260 wide every event 60, under 180 its narrow form's 70.</summary>
    public static double HeightOf(EventLine line, double width, double row, double next)
    {
        ArgumentNullException.ThrowIfNull(line);
        return line.Kind switch
        {
            EventLineKind.Heading => BoardSheet.Of(34),
            EventLineKind.Free or EventLineKind.AllDay => EventRowLayout.QuietLine,
            _ when width < EventRowLayout.TimesFrom => BoardSheet.Of(70),
            _ when width < EventRowLayout.JoinFrom => EventRowLayout.Regular,
            _ => line.Row!.Next ? Math.Max(row, next) : row,
        };
    }
}
