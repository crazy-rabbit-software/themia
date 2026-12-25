using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.Calendar;

/// <summary>[S-22930] What a year's card says where no month stands.</summary>
public enum YearPart
{
    /// <summary>How far off the next trip, holiday or birthday is.</summary>
    When,

    /// <summary>Its name.</summary>
    Name,
}

/// <summary>
/// [S-22930] [S-22931] The year's card by its size alone: the small months fill it, as many as stand at their least size and never fewer lines than the
/// room holds, the days growing with the card; what comes next is one line over them where it costs no month. A card too small for a month says
/// how far off the next trip, holiday or birthday is. Pure.
/// </summary>
/// <param name="Next">The line of what comes next; null: none.</param>
/// <param name="Months">The months' room; null: a card of words.</param>
/// <param name="Columns">How many months stand in a line.</param>
/// <param name="Lines">How many lines of them.</param>
/// <param name="Pitch">From one day to the next.</param>
/// <param name="Named">Whether each month has its name over it; a small card's one has none.</param>
/// <param name="Written">Whether the days are numbers.</param>
public sealed record YearCard(GraphBox? Next, GraphBox? Months, int Columns, int Lines, double Pitch, bool Named, bool Written)
{
    /// <summary>[S-22930] A day square and the gap beside it are at least and at most this wide: larger, the room goes between the months.</summary>
    public const double LeastPitch = 9, MostPitch = 26;

    /// <summary>[S-22930] A day's number has its line's height, square.</summary>
    public const double NumberPitch = FamilyType.CaptionLine;

    /// <summary>What the days of the least card's one month are at least.</summary>
    private const double BarePitch = 6;

    /// <summary>Between two months, and between two lines of them.</summary>
    public const double Across = 12, Down = 8;

    /// <summary>A month's name with the room under it; the line of what comes next with its own.</summary>
    public const double Name = 18, NextLine = 26;

    /// <summary>A day square's share of its pitch, the rest the gap.</summary>
    public const double Square = 7d / 9;

    /// <summary>The ways the months stand: whole lines of them, a year's twelve at the most.</summary>
    private static readonly (int Columns, int Lines)[] Ways =
        [(12, 1), (6, 2), (4, 3), (3, 4), (2, 6), (1, 12), (4, 2), (2, 4), (6, 1), (3, 2), (2, 3), (1, 6), (4, 1), (2, 2), (1, 4), (3, 1), (1, 3), (2, 1), (1, 2), (1, 1)];

    public int Shown => Columns * Lines;

    /// <summary>The weeks of a month that stand under its name, with numbers the weekday letters over them.</summary>
    private static int Rows(bool written) => written ? 7 : 6;

    /// <summary>The card's body <paramref name="room"/>; with <paramref name="numbers"/> its days are numbers where a month of them stands whole.</summary>
    public static YearCard Of(GraphBox room, bool numbers)
    {
        var name = CardForms.Of(Name);
        var line = CardForms.Of(NextLine);
        var written = numbers && Best(room.Width, room.Height, true) is not null;
        if (Best(room.Width, room.Height, written) is not { } whole)
        {
            var bare = Math.Min(room.Width / 7, room.Height / 6);
            return bare >= CardForms.Of(BarePitch)
                ? new YearCard(null, room, 1, 1, bare, false, false)
                : new YearCard(room, null, 0, 0, 0, false, false);
        }

        if (Best(room.Width, room.Height - line, written) is { } under && under.Columns * under.Lines >= whole.Columns * whole.Lines)
        {
            return new YearCard(room with { Height = line }, room with { Y = room.Y + line, Height = room.Height - line }, under.Columns, under.Lines, under.Pitch, true, written);
        }

        return new YearCard(null, room, whole.Columns, whole.Lines, whole.Pitch, true, written);

        // The most months, and of those the largest days.
        (int Columns, int Lines, double Pitch)? Best(double width, double height, bool digits)
        {
            (int Columns, int Lines, double Pitch)? best = null;
            foreach (var (columns, lines) in Ways)
            {
                var pitch = Math.Min(
                    (width - ((columns - 1) * CardForms.Of(Across))) / (7 * columns),
                    (height - (lines * name) - ((lines - 1) * CardForms.Of(Down))) / (Rows(digits) * lines));
                pitch = Math.Min(pitch, CardForms.Of(digits ? NumberPitch * 1.5 : MostPitch));
                if (pitch >= CardForms.Of(digits ? NumberPitch : LeastPitch)
                    && (best is not { } b || columns * lines > b.Columns * b.Lines || (columns * lines == b.Columns * b.Lines && pitch > b.Pitch + 0.01)))
                {
                    best = (columns, lines, pitch);
                }
            }

            return best;
        }
    }

    /// <summary>Where the month at <paramref name="index"/> starts: the first at the room's edge, the last ending at the other, the lines from top to foot.</summary>
    /// <param name="weeks">How many weeks the one month of a small card has: it stands in the middle by them.</param>
    public (double X, double Y) At(int index, int weeks = 6)
    {
        var room = Months!.Value;
        var (column, row) = (index % Columns, index / Columns);
        var wide = 7 * Pitch;
        var high = CardForms.Of(Named ? Name : 0) + (Rows(Written) * Pitch);
        return (room.X + (Columns > 1 ? column * (room.Width - wide) / (Columns - 1) : Named ? 0 : (room.Width - wide) / 2),
            room.Y + (Lines > 1 ? row * (room.Height - high) / (Lines - 1) : Named ? 0 : (room.Height - (weeks * Pitch)) / 2));
    }

    /// <summary>
    /// [S-21835] The first month (1..12) of <paramref name="shown"/>: <paramref name="current"/> is the last of them, where the year has as many
    /// before it; another year (null) starts with its own first.
    /// </summary>
    public static int From(int shown, int? current) => current is { } month ? Math.Clamp(month - shown + 1, 1, 13 - Math.Clamp(shown, 1, 12)) : 1;
}
