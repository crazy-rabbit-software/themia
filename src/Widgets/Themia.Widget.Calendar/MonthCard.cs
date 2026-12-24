using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.Calendar;

/// <summary>[S-21821] What a month's card can say, beside its title bar.</summary>
public enum MonthPart
{
    /// <summary>The month on view and its year, where the user hid the title bar that says it.</summary>
    Title,

    /// <summary>"23".</summary>
    Day,

    /// <summary>"We" beside the day, "Wed" or "Wednesday" over it.</summary>
    Weekday,

    /// <summary>"Wed, Dec 23".</summary>
    Date,

    /// <summary>The next event's start: "Next at 11:00".</summary>
    Next,

    /// <summary>How long until it: "in 18m".</summary>
    Until,

    /// <summary>"Week 52".</summary>
    Week,

    /// <summary>The month as small squares.</summary>
    Squares,

    /// <summary>The month as days.</summary>
    Days,

    /// <summary>The chosen day's events, then the days after it.</summary>
    Events,

    /// <summary>What comes that lasts whole days.</summary>
    Coming,

    /// <summary>The month with its days' events in their cells.</summary>
    Lines,
}

/// <summary>[S-21822] A month's days as laid in their box: the letters' line, the weeks and their numbers. In the card's DIPs.</summary>
/// <param name="Letters">The height of the weekday letters over the weeks.</param>
/// <param name="Weeks">How many weeks stand.</param>
/// <param name="Numbers">The width the weeks' numbers take before the days; 0: none.</param>
/// <param name="Step">The days' step, the same in every month of this card.</param>
public readonly record struct MonthDays(GraphBox Box, double Letters, int Weeks, double Numbers, TypeStep Step)
{
    public double Column => (Box.Width - Numbers) / 7;

    public double Row => (Box.Height - Letters) / Math.Max(1, Weeks);

    /// <summary>[S-21823] The length of a mark that says a full day: it grows with its cell, its thickness never does.</summary>
    public double FullMark => Math.Clamp(Column - FamilySpace.S2, FamilySpace.S1, Math.Max(MonthCard.LeastFullMark, Column * MonthCard.MarkShare));

    /// <summary>[S-21823] The mark of a day <paramref name="booked"/> long: whole at six hours, never under 4.</summary>
    public double MarkOf(TimeSpan booked)
        => booked <= TimeSpan.Zero ? 0 : Math.Clamp(Math.Round(FullMark * booked.TotalHours / MonthCard.FullDay), FamilySpace.S1, Math.Max(FamilySpace.S1, Math.Floor(FullMark)));
}

/// <summary>
/// [S-21821] The month's card by its size alone: which parts stand where, and on which step. From a day's number to the month beside the
/// chosen day's events and what comes. A card's month keeps one room and one step whatever month is on view, so paging moves nothing but the
/// weeks. Pure.
/// </summary>
/// <param name="Days">The month's days, where they stand.</param>
public sealed record MonthCard(IReadOnlyList<CardPart<MonthPart>> Parts, MonthDays? Days)
{
    /// <summary>
    /// [S-21821] From here the events stand beside the month, with the room for their lengths and Join, and from here what comes stands beside
    /// those, which keep the room they have in a card of 700.
    /// </summary>
    public const double BesideWidth = 690, ThirdWidth = 980;

    /// <summary>What comes, where it stands beside the events: a name of some length whole.</summary>
    private const double ThirdRoom = 270;

    /// <summary>From here the date page has the month's squares beside it, a start whole before them.</summary>
    private const double SquaresFrom = 200;

    /// <summary>[S-21825] The least card whose cells hold their events by name; a smaller one draws the month's days.</summary>
    public const double LinesWidth = 800, LinesHeight = 530;

    /// <summary>[S-21823] The thickness of a mark, the least length of a full one, its share of a larger cell, and the hours that fill it.</summary>
    public const double Mark = 3, LeastFullMark = 30, MarkShare = 0.7, FullDay = 6;

    /// <summary>[S-21824] A small square of the month and the gap after it.</summary>
    public const double Square = 10, SquareGap = 2;

    private const double SquaresWidth = (7 * (Square + SquareGap)) - SquareGap, SquaresHeight = (MostWeeks * (Square + SquareGap)) - SquareGap;

    private const int MostWeeks = 6;
    private const double Letters = FamilyType.CaptionLine;
    private const double LeastRow = FamilyType.CaptionLine + Mark;
    private const double LeastWeeks = MostWeeks * LeastRow;
    private const double Row30 = 30, Row40 = 40, Gap = FamilySpace.S1;

    /// <summary>The weeks' most room: six of them on the largest step with their marks, and a little air.</summary>
    private const double FullWeeks = MostWeeks * 42;

    /// <summary>The least cell of a step: today's round is 2 taller than the line, the mark under it.</summary>
    private const double TitleRow = FamilyType.TitleLine + 2 + Mark, TitleColumn = 32, BodyRow = FamilyType.BodyLine + 2 + Mark, BodyColumn = 24;

    private const double WeekNumbers = 18;

    /// <summary>From here every card but one of a single line says the week: in words, as its rows' numbers or in the title bar.</summary>
    private const double WeekWidth = 290;

    /// <summary>
    /// The card <paramref name="width"/> by <paramref name="height"/>, <paramref name="band"/> of it the title bar's (0: none), for a month of
    /// <paramref name="weeks"/> weeks; <paramref name="lines"/>:
    /// its cells say their events where they can.
    /// </summary>
    public static MonthCard Of(double width, double height, double band, int weeks, bool lines = false)
    {
        weeks = Math.Clamp(weeks, 4, MostWeeks);
        var card = new CardDraft<MonthPart>(width, height, band, CalendarBar.MonthHeight);
        var (w, h) = (card.Width, card.Height);
        var s = FamilySpace.Inset;
        if (card.Barred)
        {
            if (lines && w >= LinesWidth && card.Whole >= LinesHeight)
            {
                var top = 6 + Titled(card, w - (2 * s));
                card.Room(MonthPart.Lines, s, top, w - (2 * s), h - top - FamilySpace.S2);
                return new MonthCard(card.Parts, null);
            }

            return Barred(card, weeks, s);
        }

        if (h < Row30 || w < 40 || (w < 100 && h < 48))
        {
            Smallest(card, s);
        }
        else if (w < 100)
        {
            var top = Middle(h, 44);
            card.Words(MonthPart.Weekday, FamilySpace.S1, top, w - (2 * FamilySpace.S1), FamilyType.Caption, PartSide.Middle);
            card.Words(MonthPart.Day, 0, top + 16, w, FamilyType.Title, PartSide.Middle);
        }
        else if (h < 48)
        {
            var until = w >= 220;
            card.Words(MonthPart.Date, s, Middle(h, 20), until ? 104 : w - (2 * s), FamilyType.BodyStrong);
            if (until)
            {
                card.Words(MonthPart.Until, s + 108, Middle(h, 16), w - (2 * s) - 108, FamilyType.Caption, PartSide.End);
            }
        }
        else if (h < 100)
        {
            var end = w >= WeekWidth ? 64 : 0;
            var room = w - (2 * s) - end - (end > 0 ? Gap : 0);
            var top = Math.Min(10, Middle(h, 38));
            card.Words(MonthPart.Date, s, top, room, FamilyType.BodyStrong);
            card.Words(MonthPart.Next, s, top + 22, w - (2 * s), FamilyType.Caption);
            if (end > 0)
            {
                card.Words(MonthPart.Week, w - s - end, top + 2, end, FamilyType.Caption, PartSide.End);
            }
        }
        else
        {
            return Page(card, weeks, s);
        }

        return new MonthCard(card.Parts, null);
    }

    /// <summary>[S-21822] The step of a day's number in a cell of the design's <paramref name="column"/> by <paramref name="row"/>: the largest whose line and mark stand in it whole.</summary>
    public static TypeStep StepOf(double column, double row)
        => row >= TitleRow && column >= TitleColumn ? FamilyType.Title
            : row >= BodyRow && column >= BodyColumn ? FamilyType.Body
            : FamilyType.Caption;

    /// <summary>One line, or less.</summary>
    private static void Smallest(CardDraft<MonthPart> card, double s)
    {
        var (w, h) = (card.Width, card.Height);
        var y = Middle(h, 16);
        if (w < 40)
        {
            card.Words(MonthPart.Day, 0, y, w, FamilyType.Caption, PartSide.Middle);
        }
        else if (w < 80)
        {
            var half = Math.Floor(w / 2);
            card.Words(MonthPart.Weekday, 0, y, half, FamilyType.Caption, PartSide.End);
            card.Words(MonthPart.Day, half + 3, y, w - half - 3, FamilyType.Caption);
        }
        else if (w < 220)
        {
            card.Line(MonthPart.Date, y);
        }
        else
        {
            card.Words(MonthPart.Date, s, y, 100, FamilyType.Caption);
            card.Words(MonthPart.Until, s + 104, y, w - (2 * s) - 104, FamilyType.Caption, PartSide.End);
        }
    }

    /// <summary>The date page: alone, over the events, or before the month.</summary>
    private static MonthCard Page(CardDraft<MonthPart> card, int weeks, double s)
    {
        var (w, h) = (card.Width, card.Height);
        var beside = w >= SquaresFrom;
        // Too low for a sixth week of numbers, or too narrow for them, the month is its squares, every week of it.
        var said = w >= WeekWidth;
        var squares = beside && (!said || h < 8 + Letters + LeastWeeks + Gap);
        var page = !beside ? w - (2 * s) : squares ? Math.Min(said ? 96 : 84, w - (2 * s) - SquaresWidth - Gap) : 96;
        card.Words(MonthPart.Weekday, s, 10, page, FamilyType.Caption);
        card.Words(MonthPart.Day, s, 26, said ? 40 : page, FamilyType.Big28);
        if (said)
        {
            card.Words(MonthPart.Week, s + 44, 40, page - 44, FamilyType.Caption);
        }

        if (!beside && h >= 200)
        {
            const double Under = 26 + 36 + FamilySpace.S1;
            card.Room(MonthPart.Events, 0, Under, w, h - Under);
            return new MonthCard(card.Parts, null);
        }

        card.Words(MonthPart.Next, s, 64, page, FamilyType.Caption);
        card.Words(MonthPart.Until, s, 80, page, FamilyType.Caption);

        if (!beside)
        {
            return new MonthCard(card.Parts, null);
        }

        if (squares)
        {
            card.Room(MonthPart.Squares, w - s - SquaresWidth, h >= 104 ? 16 : 10, SquaresWidth, SquaresHeight);
            return new MonthCard(card.Parts, null);
        }

        var x = s + page + FamilySpace.S2;
        var room = Math.Min(h - 8 - Letters - Gap, MostWeeks * 24);
        var days = card.Room(MonthPart.Days, x, 8, Math.Min(w - s - x, 7 * 60), Letters + room);
        return new MonthCard(card.Parts, new MonthDays(days, card.Real(Letters), weeks, 0, FamilyType.Caption));
    }

    /// <summary>[S-21820] Without its title bar the card says its month in the bar's place, which the days leave as they do under one: what this takes, 0 with a bar.</summary>
    private static double Titled(CardDraft<MonthPart> card, double width)
    {
        if (!card.Hidden)
        {
            return 0;
        }

        card.Words(MonthPart.Title, FamilySpace.Inset, 4, width, FamilyType.BodyStrong);
        return CalendarBar.Band - CalendarBar.Lead;
    }

    private static MonthCard Barred(CardDraft<MonthPart> card, int weeks, double s)
    {
        var (w, h) = (card.Width, card.Height);
        var beside = w >= BesideWidth;
        var third = w >= ThirdWidth;
        var month = beside ? 300 : w;
        var numbers = w >= (card.Hidden ? WeekWidth : 380) ? WeekNumbers : 0;
        var inner = month - s - (beside ? 0 : s);
        var column = (inner - numbers) / 7;
        var top = 6 + Titled(card, inner);
        var under = h - top - Letters;
        var coming = beside && !third && card.Whole >= 380;
        var room = beside
            ? Math.Min(FullWeeks, under - (coming ? Gap + Row30 + Row40 + Gap : Gap))
            : Weeks(under);
        var box = card.Room(MonthPart.Days, s, top, inner, Letters + room);
        var foot = top + Letters + room + Gap;
        if (beside)
        {
            var from = month + 8;
            var list = third ? w - from - ThirdRoom : w - from;
            card.Room(MonthPart.Events, from, 2, list, h - 2);
            if (third)
            {
                card.Room(MonthPart.Coming, from + list, 2, w - from - list, h - 2);
            }
            else if (coming)
            {
                card.Room(MonthPart.Coming, 0, foot, month, h - foot);
            }
        }
        else if (h - foot >= Row30 - 1e-6)
        {
            card.Room(MonthPart.Events, 0, foot, w, h - foot);
        }

        return new MonthCard(card.Parts, new MonthDays(box, card.Real(Letters), weeks, card.Real(numbers), StepOf(column, room / MostWeeks)));
    }

    /// <summary>
    /// [S-21822] The weeks' room over a list, in <paramref name="under"/> under the letters: all of it while no row fits beside six weeks, then what one
    /// row leaves, and from a new card's height up three fifths of every more, whatever the card's width: a wider month names no event less. The list has the rest.
    /// </summary>
    private static double Weeks(double under)
    {
        if (under < LeastWeeks + Gap + Row30)
        {
            return Math.Min(LeastWeeks, under - Gap);
        }

        const double New = 130;
        var row = under < LeastWeeks + Gap + Row40 ? Row30 : Row40;
        var beside = under - Gap - row;
        return Math.Min(FullWeeks, beside <= New ? Math.Max(beside, LeastWeeks) : New + (0.6 * (beside - New)));
    }

    private static double Middle(double room, double size) => Math.Max(0, Math.Floor((room - size) / 2));
}
