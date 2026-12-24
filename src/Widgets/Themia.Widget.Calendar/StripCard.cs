using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Widget.Calendar;

/// <summary>[S-21836] What a week strip's card can say, beside its title bar.</summary>
public enum StripPart
{
    /// <summary>"3h today": today's booked hours.</summary>
    Today,

    /// <summary>One letter a day, under its column.</summary>
    Letters,

    /// <summary>The days' heads: the weekday over the number.</summary>
    Heads,

    /// <summary>The booked hours over the columns.</summary>
    Hours,

    /// <summary>The seven columns.</summary>
    Columns,

    /// <summary>The chosen day's events, then the days after it.</summary>
    Events,

    /// <summary>What lasts whole days in this week.</summary>
    AllDay,
}

/// <summary>
/// [S-21836] The week strip's card by its size alone: seven columns as high as their days are booked, from a figure to the columns beside the
/// chosen day's events. Heads, hours, columns and letters share one box across, so each day stands in one line. Pure.
/// </summary>
/// <param name="Bar">How wide a day's column is drawn.</param>
public sealed record StripCard(IReadOnlyList<CardPart<StripPart>> Parts, double Bar)
{
    public const double BesideWidth = 720;

    /// <summary>From here a low card has its columns beside its line, which they leave whole; a narrower one has them under it.</summary>
    public const double LineWidth = 210;

    /// <summary>[S-21836] A column at its widest, and the highest its busiest day stands beside the list.</summary>
    public const double FullBar = 16, MostColumn = 80;

    /// <summary>[S-21836] The columns' room beside the list, and the width of a new card, whose columns keep the inset at both sides: each day's hours stand over its column.</summary>
    public const double BesideRoom = 340, NewWidth = 350;

    public static StripCard Of(double width, double height, double band)
    {
        var card = new CardDraft<StripPart>(width, height, band);
        var (w, h) = (card.Width, card.Height);
        var s = FamilySpace.Inset;
        if (card.Barred)
        {
            Barred(card, s);
            return new StripCard(card.Parts, card.Real(FullBar));
        }

        double bar = 0;
        if (h < 30 || w < 40 || (w < 100 && h < 48))
        {
            if (w >= 280)
            {
                bar = 12;
                card.Words(StripPart.Today, s, Middle(h, 16), w - (2 * s) - 164, FamilyType.Caption);
                card.Room(StripPart.Columns, w - s - 160, 3, 160, h - 6);
            }
            else
            {
                card.Line(StripPart.Today, Middle(h, 16));
            }
        }
        else if (w < 100 || (w < LineWidth && h is >= 48 and < 90))
        {
            bar = w < 100 ? 5 : 8;
            var high = Math.Min(48, h - 36);
            var top = Math.Min(8, Middle(h, 24 + high));
            var side = w < 100 ? 6 : s;
            card.Words(StripPart.Today, side, top, w - (2 * side), FamilyType.BodyStrong);
            card.Room(StripPart.Columns, side, top + 24, w - (2 * side), high);
        }
        else if (h < 48)
        {
            var columns = w >= 260 ? 160 : w >= 200 ? 84 : 0;
            card.Words(StripPart.Today, s, Middle(h, 20), w - (2 * s) - columns, FamilyType.BodyStrong);
            if (columns > 0)
            {
                bar = columns > 100 ? 12 : 8;
                card.Room(StripPart.Columns, w - s - columns, 5, columns, h - 10);
            }
        }
        else if (h < 90)
        {
            var columns = w >= 280 ? 160 : 84;
            bar = columns >= 160 ? 14 : 8;
            var words = w - (2 * s) - columns - FamilySpace.S1;
            card.Words(StripPart.Today, s, Middle(h, 20), words, FamilyType.BodyStrong);
            card.Room(StripPart.Columns, w - s - columns, 6, columns, h - 28);
            card.Words(StripPart.Letters, w - s - columns, h - 20, columns, FamilyType.Caption, PartSide.Middle);
        }
        else if (w < CalendarBar.LeastWidth)
        {
            bar = 8;
            var tall = h >= 200;
            var high = tall ? 48 : h - 60;
            var side = Math.Max(0, s - 2);
            card.Words(StripPart.Today, s, 8, w - (2 * s), FamilyType.BodyStrong);
            card.Room(StripPart.Columns, side, 34, w - (2 * side), high);
            card.Words(StripPart.Letters, side, 34 + high + 4, w - (2 * side), FamilyType.Caption, PartSide.Middle);
            if (tall)
            {
                card.Room(StripPart.Events, 0, 108, w, h - 108);
            }
        }
        else
        {
            bar = h < 120 ? 14 : FullBar;
            card.Room(StripPart.Heads, s, 5, w - (2 * s), 32);
            card.Words(StripPart.Hours, s, 39, w - (2 * s), FamilyType.Caption, PartSide.Middle);
            card.Room(StripPart.Columns, s, 57, w - (2 * s), h - 57 - 8);
        }

        return new StripCard(card.Parts, card.Real(bar));
    }

    private static void Barred(CardDraft<StripPart> card, double s)
    {
        const double Top = 62;
        var (w, h) = (card.Width, card.Height);
        var beside = w >= BesideWidth;
        var left = !beside ? w : BesideRoom;
        var inner = left - s - (beside ? FamilySpace.S1 : s);
        var high = Math.Floor(beside ? Math.Min(MostColumn, h - Top - 10) : card.Whole < 260 ? 26 : Math.Clamp(36 + (0.2 * (card.Whole - 260)), 36, 64));
        card.Room(StripPart.Heads, s, 6, inner, 32);
        card.Words(StripPart.Hours, s, 44, inner, FamilyType.Caption, PartSide.Middle);
        card.Room(StripPart.Columns, s, Top, inner, high);
        var foot = Top + high;
        if (!beside)
        {
            card.Room(StripPart.Events, 0, foot + 6, w, h - foot - 6);
            return;
        }

        if (h - foot - 8 >= 70)
        {
            card.Room(StripPart.AllDay, 0, foot + 8, left, h - foot - 8);
        }

        card.Room(StripPart.Events, left + 8, 2, w - left - 8, h - 2);
    }

    private static double Middle(double room, double size) => Math.Max(0, Math.Floor((room - size) / 2));
}
