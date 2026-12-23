using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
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
public sealed record BoardTrack(GraphBox Box, DayTrack Track, double Mark, bool Axis) : BoardPart(Box);

/// <summary>An event's row (<see cref="EventRowLayout"/>); <paramref name="Joins"/>: with its Join.</summary>
public sealed record BoardRow(GraphBox Box, EventRow Row, bool Joins) : BoardPart(Box);

/// <summary>The room of one day: a click chooses it, the pointer on it lights it in the other calendars.</summary>
public sealed record BoardDay(GraphBox Box, DateOnly Day) : BoardPart(Box);

/// <summary>[S-21880] What the day and the week draw from: the events loaded, their words' scope, and the ruler of the texts.</summary>
public sealed record BoardFacts(IReadOnlyList<CalendarEvent> Events, IReadOnlyList<Birthday> Birthdays, EventScope Scope, Func<string, TypeStep, double> Wide)
{
    public DateOnly Today => Scope.Today;

    public Locale Locale => Scope.Locale;

    /// <summary>The event that comes next, a running one counted.</summary>
    public CalendarEvent? Next { get; } = NextMeetingRules.Pick(Events, Scope.Now);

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

    private readonly List<BoardPart> _parts = [];

    public IReadOnlyList<BoardPart> Parts => _parts;

    /// <summary>A length of the design at the user's text size.</summary>
    public static double Of(double length) => CardForms.Of(length);

    public static double LineOf(TypeStep step) => Math.Ceiling(step.LineHeight);

    public static double Caption => LineOf(FamilyType.Caption);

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

    /// <summary>A track whose events stand at <paramref name="y"/> (its box starts over them, for the mark of now).</summary>
    public void Track(double x, double y, double width, DayTrack track, double mark = DayTrack.Mark, bool axis = false)
        => Add(new BoardTrack(new GraphBox(x, y - DayTrack.NowOver, width, mark + (2 * DayTrack.NowOver) + (axis ? AxisHeight - DayTrack.NowOver : 0)), track, mark, axis));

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
        => wordings.FirstOrDefault(w => w.Length > 0 && wide(w, step) <= room);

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

    /// <summary>One line in the middle of a small card: the first of <paramref name="wordings"/> that fits between 2 at either side, else the last.</summary>
    public static void Centre(BoardSheet sheet, double width, double height, BoardFacts facts, params (string Sentence, string Figure)[] wordings)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(facts);
        var room = width - FamilySpace.S1;
        var said = wordings.FirstOrDefault(w => w.Sentence.Length > 0 && facts.Wide(w.Sentence, Strong) <= room);
        if (said.Sentence is null)
        {
            said = wordings[^1];
        }

        sheet.Text(FamilySpace.S1 / 2, (height - BoardSheet.Caption) / 2, room, FamilyType.Caption, Around(said.Sentence, said.Figure), BoardAlign.Centre);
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
        for (; i < lines.Count; i++)
        {
            var line = lines[i];
            var height = heightOf(line);
            var needs = height + (line.IsItem ? 0 : i + 1 < lines.Count ? heightOf(lines[i + 1]) : room.Height);
            if (y + needs > foot)
            {
                break;
            }

            Line(sheet, facts, line, new GraphBox(room.X, y, room.Width, height), joins);
            y += height;
        }

        // The timed ones, as the headline counts them.
        var rest = lines.Skip(i).Count(l => l.Kind == EventLineKind.Event && l.Day == facts.Today);
        if (counts && rest > 0 && i > from && foot - y >= BoardSheet.Caption)
        {
            var x = room.Width < EventRowLayout.TimesFrom ? BoardSheet.Side + BoardSheet.Of(10) : EventRowLayout.TextStart(facts.Times);
            sheet.Text(room.X + x, y, room.Width - x - BoardSheet.Side, FamilyType.Caption, CalendarStr.Calendar_Board_MoreToday.Plural(facts.Locale, rest), ColourRole.TextTertiary);
        }

        return i;
    }

    private static void Line(BoardSheet sheet, BoardFacts facts, EventLine line, GraphBox box, bool joins)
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
                List<EventPiece> said = [new(line.Text, ColourRole.TextPrimary, Strong: true)];
                if (line.Unit.Length > 0 && facts.Wide(line.Text, FamilyType.BodyStrong) + facts.Wide(" " + line.Unit, step) <= room)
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
                var x = EventRowLayout.TextStart(facts.Times);
                sheet.Text(box.X + x, box.Y + ((box.Height - BoardSheet.Caption) / 2), box.Width - x - side, FamilyType.Caption, line.Text, ColourRole.TextTertiary);
                break;

            default:
                sheet.Add(new BoardRow(box, line.Row!, joins));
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
