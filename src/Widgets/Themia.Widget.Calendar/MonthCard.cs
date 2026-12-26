using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.Calendar;

/// <summary>[S-21820] What a month's card can say, beside its title bar.</summary>
public enum MonthPart
{
    /// <summary>The month on view and its year, where no title bar says it.</summary>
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

    /// <summary>The month (<see cref="MonthGrid"/>).</summary>
    Grid,
}

/// <summary>
/// [S-24641] The month's card by its size alone: the month fills it wherever its days have room for their numbers, and nothing stands beside or
/// under it. A smaller card says today and what is next. Pure.
/// </summary>
public sealed record MonthCard(IReadOnlyList<CardPart<MonthPart>> Parts)
{
    /// <summary>[S-21824] A small square of the month and the gap after it.</summary>
    public const double Square = 10, SquareGap = 2;

    /// <summary>From here the date page has the month's squares beside it, a start whole before them.</summary>
    private const double SquaresFrom = 200;

    private const int MostWeeks = 6;

    private const double SquaresWidth = (7 * (Square + SquareGap)) - SquareGap, SquaresHeight = (MostWeeks * (Square + SquareGap)) - SquareGap;

    private const double Row30 = 30, Gap = FamilySpace.S1;

    /// <summary>From here every card but one of a single line says the week.</summary>
    private const double WeekWidth = 290;

    /// <summary>The card <paramref name="width"/> by <paramref name="height"/>, <paramref name="band"/> of it the title bar's (0: none).</summary>
    public static MonthCard Of(double width, double height, double band)
    {
        var card = new CardDraft<MonthPart>(width, height, band);
        var (w, h) = (card.Width, card.Height);
        var s = FamilySpace.Inset;
        if (w >= MonthGrid.LeastWidth && h >= MonthGrid.LeastHeight)
        {
            // Without a title bar the card says its month in the bar's place, where that leaves the weeks their room.
            var titled = band <= 0 && h - CalendarBar.Band >= MonthGrid.LeastHeight - Gap;
            var top = band > 0 ? 6 : titled ? CalendarBar.Band : Gap;
            if (titled)
            {
                card.Words(MonthPart.Title, s, 4, w - (2 * s), FamilyType.BodyStrong);
            }

            card.Room(MonthPart.Grid, 0, top, w, h - top);
        }
        else if (h < Row30 || w < 40 || (w < 100 && h < 48))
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
            Page(card, s);
        }

        return new MonthCard(card.Parts);
    }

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

    /// <summary>The date page: today, when the next event starts, and in a card too low for the month its squares beside them.</summary>
    private static void Page(CardDraft<MonthPart> card, double s)
    {
        var (w, h) = (card.Width, card.Height);
        var beside = w >= SquaresFrom;
        var said = w >= WeekWidth;
        var page = !beside ? w - (2 * s) : Math.Min(said ? 96 : 84, w - (2 * s) - SquaresWidth - Gap);
        card.Words(MonthPart.Weekday, s, 10, page, FamilyType.Caption);
        card.Words(MonthPart.Day, s, 26, said ? 40 : page, FamilyType.Big28);
        if (said)
        {
            card.Words(MonthPart.Week, s + 44, 40, page - 44, FamilyType.Caption);
        }

        card.Words(MonthPart.Next, s, 64, page, FamilyType.Caption);
        card.Words(MonthPart.Until, s, 80, page, FamilyType.Caption);
        if (beside)
        {
            card.Room(MonthPart.Squares, w - s - SquaresWidth, h >= 104 ? 16 : 10, SquaresWidth, SquaresHeight);
        }
    }

    private static double Middle(double room, double size) => Math.Max(0, Math.Floor((room - size) / 2));
}
