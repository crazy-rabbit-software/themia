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

/// <summary>[S-22910] One event of a thick bar: from 0 to 1 along it, and which of how many <paramref name="Lanes"/> it stands in where events overlap.</summary>
public readonly record struct BarRegion(double From, double To, int Lane, int Lanes, string? Colour, double Opacity, CalendarEvent Event);

/// <summary>[S-22910] The system widgets' thick bar, a day along it: a neutral ground with rounded corners, its events regions of it.</summary>
public sealed record BoardBar(GraphBox Box, double Radius, IReadOnlyList<BarRegion> Regions) : BoardPart(Box);

/// <summary>An event's Join.</summary>
public sealed record BoardJoin(GraphBox Box, EventRow Row) : BoardPart(Box);

/// <summary>The room of one day: a click chooses it, the pointer on it lights it in the other calendars.</summary>
public sealed record BoardDay(GraphBox Box, DateOnly Day) : BoardPart(Box);

/// <summary>[S-21880] What the day and the week draw from: the events loaded, their words' scope, and the ruler of the texts.</summary>
public sealed record BoardFacts(IReadOnlyList<CalendarEvent> Events, IReadOnlyList<Birthday> Birthdays, EventScope Scope, Func<string, TypeStep, double> Wide)
{
    public DateOnly Today => Scope.Today;

    public Locale Locale => Scope.Locale;

    /// <summary>The event that comes next, a running one counted; null with nothing to come.</summary>
    public CalendarEvent? Next { get; } = NextMeetingRules.Pick(Events, Scope.Now);

    public bool Over(CalendarEvent item) => BusyTime.Over(item, Scope.Now, Scope.Zone);
}

/// <summary>[S-21880] The parts of a board as they are laid, the later over the earlier. Every box is whole DIPs. Pure.</summary>
public sealed class BoardSheet
{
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

    /// <summary>[S-22926] A week's title: its days as one span, a single one as its date.</summary>
    public static string Days(DateOnly first, DateOnly last, Locale locale) => first == last ? LocaleFormat.Date(locale, first, DateStyle.MonthDayShort) : Span(first, last, locale);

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

/// <summary>[S-22911] Events that overlap stand side by side: each its lane, and how many lanes its group has. Pure.</summary>
public static class BoardLanes
{
    /// <summary>The lane of each of <paramref name="spans"/>, which are in the order of their starts.</summary>
    public static IReadOnlyList<(int Lane, int Lanes)> Of(IReadOnlyList<(double From, double To)> spans)
    {
        ArgumentNullException.ThrowIfNull(spans);
        var laid = new (int Lane, int Lanes)[spans.Count];
        var ends = new List<double>();
        var first = 0;
        for (var i = 0; i < spans.Count; i++)
        {
            if (ends.Count > 0 && spans[i].From >= ends.Max())
            {
                Close(i);
            }

            var lane = ends.FindIndex(e => e <= spans[i].From);
            if (lane < 0)
            {
                lane = ends.Count;
                ends.Add(0);
            }

            ends[lane] = spans[i].To;
            laid[i] = (lane, 0);
        }

        Close(spans.Count);
        return laid;

        void Close(int until)
        {
            for (; first < until; first++)
            {
                laid[first] = laid[first] with { Lanes = ends.Count };
            }

            ends.Clear();
        }
    }
}
