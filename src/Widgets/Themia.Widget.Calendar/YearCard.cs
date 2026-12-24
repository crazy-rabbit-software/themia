using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Widget.Calendar;

/// <summary>[S-21834] What a year's card can say, beside its title bar.</summary>
public enum YearPart
{
    /// <summary>How far off the next trip, holiday or birthday is.</summary>
    When,

    /// <summary>Its name, with its days behind it where they have no line of their own.</summary>
    Name,

    /// <summary>Its days: "Dec 26 – 27".</summary>
    Dates,

    /// <summary>Its colour.</summary>
    Bar,

    /// <summary>When and name on one line.</summary>
    Line,

    /// <summary>The small months.</summary>
    Months,

    /// <summary>What comes after it, then what is over, under their headings.</summary>
    List,

    /// <summary>The next of those, without headings.</summary>
    Rows,
}

/// <summary>
/// [S-21834] The year's card by its size alone. Its months are blocks of one size at every size of the card, never stretched, whole ones only,
/// the room beside them left free (the owner's rule); the list beside them, from the width the design names, never moves or resizes them. Pure.
/// </summary>
public sealed record YearCard(IReadOnlyList<CardPart<YearPart>> Parts, int Columns, int Lines, YearBlock Block)
{
    /// <summary>[S-21834] From here the list stands beside the months; from here a low card has them beside its headline.</summary>
    public const double BesideWidth = 600, LowWidth = 800;

    private const double RowHeight = 40, ListWidth = 228, LowList = 280;

    /// <summary>From here a card of one line says of what it counts the days: its name, or its date.</summary>
    private const double NamedWidth = 160;

    /// <summary>From here a name and its days stand in one line of the quiet text, and from here how far off it is before them.</summary>
    private const double SentenceWidth = 260, LineWidth = 320;

    public int Shown => Math.Min(12, Columns * Lines);

    /// <summary>The card <paramref name="width"/> by <paramref name="height"/>, <paramref name="band"/> of it the title bar's; with <paramref name="numbers"/> its days are numbers where a month of them stands whole.</summary>
    public static YearCard Of(double width, double height, double band, bool numbers = false)
    {
        if (numbers)
        {
            var written = Of(width, height, band, YearBlock.Numbers, numbers);
            var month = written.Parts.FirstOrDefault(p => p.Part == YearPart.Months);
            if (written.Shown > 0 && month.Box.Width >= CardForms.Of(YearBlock.Numbers.Width) && month.Box.Height >= CardForms.Of(YearBlock.Numbers.Height))
            {
                return written;
            }
        }

        return Of(width, height, band, YearBlock.Squares, numbers);
    }

    private static YearCard Of(double width, double height, double band, YearBlock block, bool numbers)
    {
        var card = new CardDraft<YearPart>(width, height, band);
        var (w, h) = (card.Width, card.Height);
        var s = FamilySpace.Inset;
        if (card.Barred)
        {
            return Barred(card, s, block, numbers);
        }

        var inner = w - (2 * s);
        if (h < 30 || w < 40 || (w < 100 && h < 48))
        {
            if (w < NamedWidth)
            {
                card.Line(YearPart.When, Middle(h, 16));
            }
            else
            {
                card.Words(YearPart.Name, s, Middle(h, 16), inner - 72, FamilyType.Caption);
                card.Words(YearPart.When, w - s - 68, Middle(h, 16), 68, FamilyType.Caption, PartSide.End);
            }
        }
        else if (w < 100)
        {
            var top = Math.Min(8, Middle(h, 34));
            card.Line(YearPart.When, top);
            card.Line(YearPart.Dates, top + 18);
        }
        else if (h < 48)
        {
            if (w < NamedWidth)
            {
                card.Words(YearPart.When, s, Middle(h, 20), inner, FamilyType.BodyStrong);
            }
            else if (w < SentenceWidth)
            {
                // The name with its day needs the quiet text's room, as in a lower card.
                card.Words(YearPart.Name, s, Middle(h, 16), inner - 72, FamilyType.Caption);
                card.Words(YearPart.When, w - s - 68, Middle(h, 16), 68, FamilyType.Caption, PartSide.End);
            }
            else
            {
                card.Room(YearPart.Bar, s, Middle(h, 16), FamilyShape.Stroke, 16);
                card.Words(YearPart.Name, s + 10, Middle(h, 20), inner - 10 - 72, FamilyType.Body);
                card.Words(YearPart.When, w - s - 68, Middle(h, 16), 68, FamilyType.Caption, PartSide.End);
            }
        }
        else if (h < 90)
        {
            if (w >= SentenceWidth)
            {
                var top = Math.Min(8, Middle(h, 44));
                card.Words(YearPart.When, s, top, inner, FamilyType.Title);
                card.Words(YearPart.Name, s, top + 28, inner, FamilyType.Caption);
            }
            else if (w >= NamedWidth && h >= 60)
            {
                var top = Math.Min(8, Middle(h, 52));
                card.Words(YearPart.When, s, top, inner, FamilyType.BodyStrong);
                card.Words(YearPart.Name, s, top + 20, inner, FamilyType.Caption, lines: 2);
            }
            else
            {
                // Its days before its name: both do not stand in these.
                var named = w >= NamedWidth;
                var top = Math.Min(10, Middle(h, 36));
                card.Words(YearPart.When, s, top, named ? inner - 70 : inner, FamilyType.BodyStrong);
                card.Words(YearPart.Dates, named ? w - s - 68 : s, named ? top + 2 : top + 20, named ? 68 : inner, FamilyType.Caption, named ? PartSide.End : PartSide.Start);
                if (named)
                {
                    card.Words(YearPart.Name, s, top + 20, inner, FamilyType.Caption);
                }
            }
        }
        else if (w < CalendarBar.LeastWidth)
        {
            var tall = h >= 200;
            // A narrow one keeps the third line a lower one gives its name.
            var over = tall && w < 110 ? 16 : 0;
            card.Words(YearPart.When, s, 8, inner, FamilyType.BodyStrong);
            card.Words(YearPart.Name, s, 30, inner, FamilyType.Caption, lines: h < 98 || (tall && over == 0) ? 2 : 3);
            card.Words(YearPart.Dates, s, tall ? 64 + over : h < 98 ? 66 : 78, inner, FamilyType.Caption);
            if (tall && block.Width <= inner)
            {
                // As many as under a bar, so a wider card shows no fewer.
                var lines = Math.Clamp(block.Down(h - 106 - over), 1, 12);
                Months(card, block, s, 90 + over, 1, lines);
                return new YearCard(card.Parts, 1, lines, block);
            }
        }
        else if (h < (w < SentenceWidth ? 140 : 120))
        {
            var text = block.PitchX - 4;
            Months(card, block, s, 10, 1, 1);
            card.Words(YearPart.When, s + text, 10, inner - text, FamilyType.BodyStrong);
            card.Words(YearPart.Name, s + text, 32, inner - text, FamilyType.Caption, lines: 2);
            card.Words(YearPart.Dates, s + text, 66, inner - text, FamilyType.Caption);
            return new YearCard(card.Parts, 1, 1, block);
        }
        else
        {
            // Four at most, as under a bar: taller it shows no fewer.
            var columns = block.Across(inner, 4);
            var sentence = w >= SentenceWidth;
            card.Words(YearPart.When, s, sentence ? 2 : 6, inner, sentence ? FamilyType.Title : FamilyType.BodyStrong);
            card.Words(YearPart.Name, s, sentence ? 30 : 26, inner, FamilyType.Caption, lines: sentence ? 1 : 2);
            Months(card, block, s, sentence ? 48 : 62, columns, 1);
            return new YearCard(card.Parts, columns, 1, block);
        }

        return new YearCard(card.Parts, 0, 0, block);
    }

    private static YearCard Barred(CardDraft<YearPart> card, double s, YearBlock block, bool numbers)
    {
        var (w, h) = (card.Width, card.Height);
        var most = numbers ? 4 : 6;
        if (w >= LowWidth && card.Whole < 300 && block.Across(w - LowList - s - s, most) >= 4)
        {
            // One line, as over the months of a narrower low card: the rows have the room its list has under its heading.
            card.Words(YearPart.Line, s, 6, LowList - s, FamilyType.BodyStrong);
            card.Room(YearPart.Rows, 0, 32, LowList, h - 32);
            var (across, down) = Even(block.Across(w - LowList - s - s, most), block.Down(h - 8));
            Months(card, block, LowList + s, 8, across, down);
            return new YearCard(card.Parts, across, down, block);
        }

        // The months beside a list stand where a new card has them: 332 wide, or as wide as four of its own blocks.
        var four = (2 * FamilySpace.Inset) + block.RoomOf(4);
        var beside = w >= BesideWidth && w - ListWidth >= (numbers ? (2 * FamilySpace.Inset) + YearBlock.Numbers.RoomOf(4) : four);
        var months = beside ? four : w;
        var room = months - (2 * s);
        var two = w < SentenceWidth;

        // The large headline comes where it costs no line of months.
        var slim = card.Whole < (two ? 260 : 244) || (w >= LineWidth && card.Whole < 326);
        double top;
        if (slim && w < LineWidth)
        {
            card.Words(YearPart.When, s, 6, room, FamilyType.BodyStrong);
            card.Words(YearPart.Name, s, 26, room, FamilyType.Caption, lines: two ? 2 : 1);
            top = two ? 60 : 44;
        }
        else if (slim)
        {
            card.Words(YearPart.Line, s, 6, room, FamilyType.BodyStrong);
            top = 32;
        }
        else
        {
            card.Words(YearPart.When, s, 6, room, FamilyType.Title);
            card.Words(YearPart.Name, s, 34, room, FamilyType.Caption, lines: two ? 2 : 1);
            top = two ? 76 : 60;
        }

        var (columns, lines) = Even(block.Across(room, 4), block.Down(h - top));
        Months(card, block, s, top, columns, lines);
        var foot = top + (lines * block.PitchY);

        // What comes next has rows once the whole year stands: before that every taller card gives its room to the months.
        if (beside)
        {
            card.Room(YearPart.List, months, 2, w - months, h - 2);
        }
        else if (!slim && columns * lines >= 12 && h - foot >= RowHeight)
        {
            card.Room(YearPart.Rows, 0, foot, w, h - foot);
        }

        return new YearCard(card.Parts, columns, lines, block);
    }

    private static void Months(CardDraft<YearPart> card, YearBlock block, double x, double y, int columns, int lines)
        => card.Room(YearPart.Months, x, y, block.RoomOf(columns), ((lines - 1) * block.PitchY) + block.Height);

    /// <summary>As many lines as the twelve need, all of them even where all twelve stand.</summary>
    private static (int Columns, int Lines) Even(int columns, int lines)
    {
        if (columns * lines >= 12)
        {
            columns = Enumerable.Range(1, columns).Last(c => 12 % c == 0 && 12 / c <= lines);
        }

        return (columns, Math.Min(lines, (12 + columns - 1) / columns));
    }

    /// <summary>
    /// [S-21835] The first month (1..12) of <paramref name="shown"/>: <paramref name="current"/> is the last of them, where the year has as many
    /// before it; another year (null) starts with its own first.
    /// </summary>
    public static int From(int shown, int? current) => current is { } month ? Math.Clamp(month - shown + 1, 1, 13 - Math.Clamp(shown, 1, 12)) : 1;

    private static double Middle(double room, double size) => Math.Max(0, Math.Floor((room - size) / 2));
}

/// <summary>[S-21835] A small month at its one size: its name over six weeks of days <paramref name="Day"/> wide, <paramref name="Gap"/> apart; with numbers the weekday letters over them.</summary>
public readonly record struct YearBlock(double Day, double Gap, double Under, bool Written)
{
    /// <summary>A day a square of 7, 2 apart: the design's.</summary>
    public static YearBlock Squares { get; } = new(7, 2, 18, false);

    /// <summary>A day its number, under the letters.</summary>
    public static YearBlock Numbers { get; } = new(FamilyType.CaptionLine, 0, 18 + FamilyType.CaptionLine, true);

    public double Width => (7 * (Day + Gap)) - Gap;

    public double Height => Under + (6 * (Day + Gap)) - Gap;

    /// <summary>From one month to the next.</summary>
    public double PitchX => Width + 19;

    public double PitchY => Height + 10;

    /// <summary>The room <paramref name="columns"/> take.</summary>
    public double RoomOf(int columns) => ((columns - 1) * PitchX) + Width;

    /// <summary>The whole months a line of <paramref name="room"/> holds, at most <paramref name="most"/>.</summary>
    public int Across(double room, int most) => Math.Clamp((int)Math.Floor((room - Width) / PitchX) + 1, 1, most);

    /// <summary>The whole lines of months <paramref name="room"/> holds over 4 at its foot.</summary>
    public int Down(double room) => Math.Clamp((int)Math.Floor((room - FamilySpace.S1 - Height) / PitchY) + 1, 1, 12);
}
