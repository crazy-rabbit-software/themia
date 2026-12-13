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
    /// <summary>The least a week's row holds: a day's number line and the cell's 4.</summary>
    public static double LeastRow => FamilyType.Caption.LineHeight + FamilySpace.S1;

    /// <summary>The largest a day's number line grows.</summary>
    public const double MostNumberLine = 64;

    /// <summary>[S-15794] The largest a day's number line grows over its chip lines: past it a taller week lists more chips.</summary>
    public const double MostChipNumberLine = 32;

    /// <summary>[S-16442] [S-17680] The least room between a day's figures and its dots under them.</summary>
    public const double DotGap = FamilySpace.S1 / 2;

    /// <summary>[S-17680] What a dots cell keeps under its number for its dots: the gap and a dot.</summary>
    public static double DotRoom => DotGap + CalendarFit.Dot;

    /// <summary>[S-17680] The least a dots month's week holds: the cell's 4 over and under, a Caption number line and the dots' room.</summary>
    public static double LeastDotRow => (2 * FamilySpace.S1) + FamilyType.Caption.LineHeight + DotRoom;

    /// <summary>
    /// [S-17680] A dots cell a week's <paramref name="row"/> tall with its number on a line <paramref name="numberLine"/>
    /// tall: inside the cell's 4 over and under, the dots on the face's foot, the number centred in the room over the
    /// dots' room. A dots month reserves that room on every day, with dots or none, so a day's number stands where it
    /// would without them and never under a dot (WR-18: nothing moves as events arrive).
    /// </summary>
    public static DotCell DotCellOf(double row, double numberLine)
    {
        var face = Math.Max(0, row - (2 * FamilySpace.S1));
        var over = Math.Max(0, face - DotRoom);
        var top = FamilySpace.S1 + Math.Max(0, (over - numberLine) / 2);
        return new DotCell(top, numberLine, FamilySpace.S1 + face - CalendarFit.Dot, CalendarFit.Dot);
    }

    /// <summary>
    /// [S-16449] How many dots a day's cell in a column <paramref name="column"/> wide draws in a line, the "more" one among
    /// them: as many as stand whole inside its padding (4 either side, the dots 4 apart), at most three and the "more" one
    /// (at 160 wide a column of 22.7 drew three, its first and last cut by the cell's edges), at least one.
    /// </summary>
    public static int DotSlots(double column)
    {
        if (!double.IsFinite(column))
        {
            return 1;
        }

        var inner = column - (2 * FamilySpace.S1);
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
        => Math.Max(0, column - (2 * FamilySpace.S1)) / (2 * FigureAdvance) * (FamilyType.Caption.LineHeight / FamilyType.Caption.FontSize);

    /// <summary>
    /// The month in a card <paramref name="width"/> wide whose month starts <paramref name="top"/> under the card's top
    /// edge and ends at its foot, <paramref name="cardHeight"/> under it, on <paramref name="grid"/>: the anchor's week is
    /// <paramref name="anchorRow"/> (0..5), and the most items a day shown has is <paramref name="mostItems"/>.
    /// </summary>
    /// <param name="events">
    /// [S-17681] The Events style: every cell its day's events as lines under its number at every size; else the Dots style,
    /// every cell its dots under its number at every size (WR-18: the face never turns into the other with the card's size).
    /// </param>
    public static MonthLayout Plan(double width, double cardHeight, double top, ItemGrid grid, int anchorRow, int mostItems, bool events = false)
    {
        width = double.IsFinite(width) ? Math.Max(0, width) : 0;
        var columns = ItemSize.Columns(width, 7, grid);

        // [S-19326] Down the card: the header and the least week on the grid's cells down (stretched where the display is).
        // The top is already on the stretched cells (the line's band): counted back onto them, as a part under others is
        // (LineRules.Under), so the header takes as many cells as where the view was made.
        var headerEnd = top + LineRules.Under(grid, top, FamilyType.Caption.LineHeight);
        var room = Math.Max(0, cardHeight - headerEnd);
        var least = ItemSize.Optimal(events ? LeastRow + CalendarFit.ChipLine : LeastDotRow, grid.Down);
        var rows = Math.Clamp((int)Math.Floor((room + LayoutMath.Tolerance) / least), 1, CalendarSizing.MonthWeeks);
        var rowHeight = Math.Max(least, room / rows);
        var first = rows < CalendarSizing.MonthWeeks ? Math.Clamp(anchorRow - ((rows - 1) / 2), 0, CalendarSizing.MonthWeeks - rows) : 0;

        var column = columns.Min();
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
        var face = mostItems > 0 ? MonthFace.Dots : MonthFace.Number;
        var number = Math.Floor(Math.Clamp(Math.Min(rowHeight - (2 * pad) - DotRoom, NumberFits(column)), FamilyType.Caption.LineHeight, MostNumberLine));
        return new MonthLayout(columns, headerEnd - top, rows, first, rowHeight, face, 0, number);
    }
}
