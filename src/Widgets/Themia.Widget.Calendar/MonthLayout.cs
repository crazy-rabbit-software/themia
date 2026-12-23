using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Widget.Calendar;

/// <summary>[S-12832] What a month's day cell draws: the day's chips under its number, its dots, or its number alone.</summary>
public enum MonthFace
{
    Chips,
    Dots,
    Number,
}

/// <summary>
/// [S-12832] [S-14500] A month laid on the card: the columns' widths (edge to edge, sharing the width), the weekday line's
/// height (ending on a grid line), the week rows shown (sharing the room under it, all alike) and the first of the six,
/// each cell's face and its chip lanes, and the number's line (it grows with the cell).
/// </summary>
public sealed record MonthLayout(IReadOnlyList<double> Columns, double HeaderHeight, int Rows, int FirstRow, double RowHeight, MonthFace Face, int ChipLanes, double NumberLine)
{
    /// <summary>[S-20822] The height under the weeks for the chosen day's events; 0 where the weeks take the card.</summary>
    public double UnderHeight { get; init; }

    /// <summary>[S-20822] Whether every cell keeps the dots' room under its number; without it the number stands in the cell's middle.</summary>
    public bool KeepsDots { get; init; }

    /// <summary>The narrowest column.</summary>
    public double LeastColumn => Columns.Count == 0 ? 0 : Columns.Min();
}

/// <summary>
/// [S-17680] A dots month's day cell (WR-20, owner 2026-12-08: "calendar dots intersect the text, this should not be"): its
/// number's line and its dots' line, each its own box in the cell, the dots' under the number's with a gap between, never
/// touching. Offsets from the cell's top edge.
/// </summary>
public readonly record struct DotCell(double NumberTop, double NumberLine, double DotTop, double DotHeight)
{
    /// <summary>The number's box's foot.</summary>
    public double NumberBottom => NumberTop + NumberLine;

    /// <summary>Whether the two boxes stand apart, the gap between them at least <see cref="MonthLayouts.DotGap"/>.</summary>
    public bool Apart => DotTop - NumberBottom >= MonthLayouts.DotGap - LayoutMath.Tolerance;
}

/// <summary>
/// [S-12832] The month's one layout rule (owner, 2026-11-19: "the calendar does not follow this design philosophy for
/// example. fix that"; "Bigger numbers too"; "the calendar does not match the fucking design rules i told you"; "and the
/// items dont reach from edge to edge"). The day cells tile the card: seven columns from its left edge to its right,
/// sharing the width evenly, the weeks from under the weekday line to the card's foot, as many of the six as hold a day's
/// number at its optimal (whole cells; the anchor's week among them), sharing that room evenly ([S-14500]: nothing left
/// over at the foot at any size). A cell is filled by its content: its day's events as chips under its number where it
/// in the Events style (Outlook's month view), its dots under it in the Dots style (each in its own room, [S-17680]), its number alone on a day of nothing; the number grows with the cell, as large as what
/// the chips or dots leave of its height and its two figures across the column allow ([S-15782], <see cref="NumberFits"/>).
/// </summary>
public static class MonthLayouts
{
    /// <summary>The least an events month's week holds over its chip line: a day's number line and the cell's 4.</summary>
    public static double LeastRow => FamilyType.Caption.LineHeight + FamilySpace.S1;

    /// <summary>[S-20822] A number's line at the text floor (9): the smallest a day's number is drawn.</summary>
    public static double LeastNumberLine => ScaleFloor.Text * FamilyType.Caption.LineHeight / FamilyType.Caption.FontSize;

    /// <summary>[S-20822] The narrowest a day's cell reads at: two figures at the floor, 2 from the next day's on either side.</summary>
    public static double LeastCellWidth => (2 * FigureAdvance * ScaleFloor.Text) + FamilySpace.S1;

    /// <summary>[S-20822] The lowest a day's cell reads at: its number's line at the floor.</summary>
    public static double LeastCellHeight => LeastNumberLine;

    /// <summary>[S-20822] The lowest a whole month is: six weeks of bare numbers.</summary>
    public static double LeastMonth => CalendarSizing.MonthWeeks * LeastCellHeight;

    /// <summary>[S-20822] The lowest a month under its weekday letters is.</summary>
    public static double LeastNamedMonth => FamilyType.Caption.LineHeight + LeastMonth;

    /// <summary>[S-20839] The lowest a month under a head is: with every day's dots, which it had without one.</summary>
    public static double LeastHeadedMonth => CalendarSizing.MonthOver + LeastDotWeeks;

    /// <summary>[S-20822] [S-20839] An events month shows its six weeks as the dots month does; with no room for a line in each it is that one.</summary>
    public const int LeastEventWeeks = CalendarSizing.MonthWeeks;

    /// <summary>[S-20822] An events month's narrowest column: a line there holds five letters of a title and its ellipsis; narrower, the day's dots.</summary>
    public const double LeastEventColumn = 72;

    /// <summary>[S-20822] The narrowest column whose lines say an event's start before its title: narrower, the start cost the title.</summary>
    public const double EventTimeColumn = 120;

    /// <summary>[S-20835] A dots month this wide has the chosen day's events beside it, in a list this wide; the month keeps the numbers it had.</summary>
    public const double BesideFrom = 760, BesideList = 280;

    /// <summary>[S-20822] The least rows of the chosen day's events that stand under a tall month.</summary>
    public const int LeastUnderRows = 3;

    /// <summary>[S-20822] The most of a tall month's room its chosen day's events take.</summary>
    public const double MostUnderShare = 0.5;

    /// <summary>[S-20822] A cell's padding: the family's 4, less where a small cell needs the room for what stands in it (<paramref name="content"/>).</summary>
    public static double PadOf(double length, double content) => Math.Clamp((length - content) / 2, 0, FamilySpace.S1);

    /// <summary>The largest a day's number line grows.</summary>
    public const double MostNumberLine = 64;

    /// <summary>[S-15794] The largest a day's number line grows over its chip lines: past it a taller week lists more chips.</summary>
    public const double MostChipNumberLine = 32;

    /// <summary>[S-16442] [S-17680] The least room between a day's figures and its dots under them.</summary>
    public const double DotGap = FamilySpace.S1 / 2;

    /// <summary>[S-17680] What a dots cell keeps under its number for its dots: the gap and a dot.</summary>
    public static double DotRoom => DotGap + CalendarFit.Dot;

    /// <summary>[S-17680] [S-20822] The least a dots month's week holds: a number line of 14 (its text 10.5), the dots' room and what keeps the dots clear of today's circle under them.</summary>
    public static double LeastDotRow => LeastDotLine + DotRoom + DotClear;

    /// <summary>[S-20931] What a week keeps over its number and under its dots together, so its dots stand clear of the circle of today a week later: 3, a hair less, so that a card of 160 holds the six weeks.</summary>
    public const double DotClear = 2.9;

    /// <summary>[S-20931] The lowest the six weeks of a dots month are: the last one's dots the family's 4 from the card's foot.</summary>
    public static double LeastDotWeeks => (CalendarSizing.MonthWeeks * LeastDotRow) + FootOf(LeastDotRow);

    /// <summary>[S-20931] The room under the last of weeks <paramref name="row"/> tall that keeps its dots the family's 4 from the card's foot; none where the cell itself does.</summary>
    public static double FootOf(double row) => FamilySpace.S1 - PadOf(row, SmallLine(row) + DotRoom);

    /// <summary>A number's line in a week too low for more: the Caption's, less where the dots need the room.</summary>
    private static double SmallLine(double row) => Math.Min(FamilyType.Caption.LineHeight, row - DotRoom - DotClear);

    /// <summary>[S-20822] The number's line in the lowest dots row; without dots it is never larger, so they cost no day its size.</summary>
    public const double LeastDotLine = 14;

    /// <summary>[S-20822] The row a dots month fills with its number and its dots inside the cell's 4 over and under: past it, room is spare.</summary>
    private static double FullDotRow => (2 * FamilySpace.S1) + FamilyType.Caption.LineHeight + DotRoom;

    /// <summary>
    /// [S-17680] A dots cell a week's <paramref name="row"/> tall with its number on a line <paramref name="numberLine"/>
    /// tall: inside the cell's 4 over and under, the dots right under the number, the two centred in the cell as one
    /// ([S-20822]: in a tall cell the dots stood far under their number). A dots month reserves that room on every day, with dots or none, so a day's number stands where it
    /// would without them and never under a dot (WR-18: nothing moves as events arrive).
    /// </summary>
    public static DotCell DotCellOf(double row, double numberLine)
    {
        var pad = PadOf(row, numberLine + DotRoom);
        var top = pad + Math.Max(0, (row - (2 * pad) - DotRoom - numberLine) / 2);
        return new DotCell(top, numberLine, top + numberLine + DotGap, CalendarFit.Dot);
    }

    /// <summary>
    /// [S-16449] How many dots a day's cell in a column <paramref name="column"/> wide draws in a line, the "more" one among
    /// them: as many as stand apart from the next day's (12 between them, the dots 4 apart), at most three and the "more" one, at
    /// least one.
    /// </summary>
    public static int DotSlots(double column)
    {
        if (!double.IsFinite(column))
        {
            return 1;
        }

        // [S-20822] 12 between two days' dots, or they read as one line of them across the week.
        var inner = column - FamilySpace.S3;
        return Math.Clamp((int)Math.Floor((inner + FamilySpace.S1 + LayoutMath.Tolerance) / (CalendarFit.Dot + FamilySpace.S1)), 1, 4);
    }


    /// <summary>[S-15782] A figure's advance in Segoe UI Variable, a fraction of its size (tabular figures).</summary>
    public const double FigureAdvance = 0.56;

    /// <summary>
    /// [S-15782] The largest number line a day's two figures fit across in a column <paramref name="column"/> wide, inside the
    /// cell's 4 on each side (WR-9, "Bigger numbers too": the number grows with its cell until its width stops it, no longer
    /// at half the column's width).
    /// </summary>
    public static double NumberFits(double column)
        => Math.Max(0, column - (2 * PadOf(column, 2 * FigureAdvance * ScaleFloor.Text))) / (2 * FigureAdvance) * (FamilyType.Caption.LineHeight / FamilyType.Caption.FontSize);

    /// <summary>
    /// The month in a card <paramref name="width"/> wide whose month starts <paramref name="top"/> under the card's top
    /// edge and ends at its foot, <paramref name="cardHeight"/> under it, on <paramref name="grid"/>: the anchor's week is
    /// <paramref name="anchorRow"/> (0..5), and the most items a day shown has is <paramref name="mostItems"/>.
    /// </summary>
    /// <param name="events">
    /// [S-17681] The Events style: every cell its day's events as lines under its number; else the Dots style, every cell its
    /// dots under its number. [S-20822] A cell too small for its lines shows its dots, one too small for those its number.
    /// </param>
    /// <param name="beside">[S-20835] The chosen day's events stand beside the month: none under it.</param>
    public static MonthLayout Plan(double width, double cardHeight, double top, ItemGrid grid, int anchorRow, int mostItems, bool events = false, bool beside = false)
    {
        width = double.IsFinite(width) ? Math.Max(0, width) : 0;
        var columns = ItemSize.Columns(width, 7, grid);

        // Down the card: the header, a part under the line's band (LineRules.Under), and the weeks.
        var column = columns.Min();
        var headerEnd = top + LineRules.Under(grid, top, FamilyType.Caption.LineHeight);
        var room = Math.Max(0, cardHeight - headerEnd);
        var eventRow = ItemSize.Optimal(LeastRow + CalendarFit.ChipLine, grid);
        events = events && column >= LeastEventColumn && room + LayoutMath.Tolerance >= LeastEventWeeks * eventRow;

        // [S-20822] A dots month is always its six weeks: under a dots cell's least the dots leave, then the weekday letters.
        var dotted = !events && room + 0.01 >= LeastDotWeeks;
        if (dotted)
        {
            // The foot takes from the weeks, whose cells then keep a little less themselves: twice is exact to a tenth.
            var weeks = room - FootOf(room / CalendarSizing.MonthWeeks);
            room -= FootOf((room - FootOf(weeks / CalendarSizing.MonthWeeks)) / CalendarSizing.MonthWeeks);
        }

        if (!events && !dotted)
        {
            // The numbers alone: the weekday letters on their own line, 2 free at the foot, as much as over the letters; no
            // letters where they would cost a number.
            headerEnd = cardHeight - top + LayoutMath.Tolerance >= LeastNamedMonth ? top + FamilyType.Caption.LineHeight : top;
            var bottom = Math.Clamp(cardHeight - headerEnd - LeastMonth, 0, FamilySpace.S1 / 2);
            room = Math.Max(0, cardHeight - headerEnd - bottom);
        }

        var rows = events ? Math.Clamp((int)Math.Floor((room + LayoutMath.Tolerance) / eventRow), 1, CalendarSizing.MonthWeeks) : CalendarSizing.MonthWeeks;

        // [S-20822] A tall month's weeks grow till their numbers fill their columns; the room past that is the chosen day's events'.
        var under = 0.0;
        if (dotted && !beside)
        {
            var hour = ItemSize.Optimal(FamilyShape.Row1, grid);
            var full = Math.Max(ItemSize.Optimal(FullDotRow, grid), Math.Min(NumberFits(column), MostNumberLine) + DotRoom + (2 * FamilySpace.S1));
            var spare = Math.Min(room - (rows * full), room * MostUnderShare);
            var listed = (int)Math.Floor((spare + LayoutMath.Tolerance) / hour);
            under = listed >= LeastUnderRows ? listed * hour : 0;
        }

        var rowHeight = (room - under) / rows;
        var first = rows < CalendarSizing.MonthWeeks ? Math.Clamp(anchorRow - ((rows - 1) / 2), 0, CalendarSizing.MonthWeeks - rows) : 0;

        var pad = FamilySpace.S1;
        var chipLine = CalendarFit.ChipLine;

        if (events)
        {
            // [S-15794] [S-17681] The number takes what one chip line leaves of the row, up to its largest; the lines are
            // every one the rest of the cell holds (the day's "+n" on the number's line says what they leave out).
            var chipNumber = Math.Floor(Math.Clamp(Math.Min(Math.Min(rowHeight - pad - chipLine, NumberFits(column)), MostChipNumberLine), FamilyType.Caption.LineHeight, MostNumberLine));
            var lanes = Math.Clamp((int)Math.Floor((rowHeight - pad - chipNumber + 1e-6) / chipLine), 1, MonthPlan.MaxLines);
            return new MonthLayout(columns, headerEnd - top, rows, first, rowHeight, MonthFace.Chips, lanes, chipNumber);
        }

        // [S-17680] The dots have their own room under the number on every day: the number takes the rest.
        if (dotted)
        {
            var face = mostItems > 0 ? MonthFace.Dots : MonthFace.Number;
            var number = Math.Floor(Math.Clamp(Math.Min(rowHeight - (2 * pad) - DotRoom, NumberFits(column)), Math.Min(NumberFits(column), SmallLine(rowHeight)), MostNumberLine) + 0.01);
            return new MonthLayout(columns, headerEnd - top, rows, first, rowHeight, face, 0, number) { UnderHeight = under, KeepsDots = true };
        }

        // [S-20822] Without the dots' room the number is never larger than it is with them, nor without the weekday letters than
        // under them, so a taller card never draws a smaller one.
        var bare = headerEnd > top
            ? Math.Max(LeastNumberLine, Math.Min(LeastDotLine, Math.Min(rowHeight, NumberFits(column))))
            : LeastNumberLine;
        return new MonthLayout(columns, headerEnd - top, rows, first, rowHeight, MonthFace.Number, 0, bare);
    }
}
