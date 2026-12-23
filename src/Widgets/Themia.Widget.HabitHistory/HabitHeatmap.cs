using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Kit;
using Themia.Widget.HabitHistory;

namespace Themia.Core.Habits;

/// <summary>
/// [S-19221] [S-19223] One pass's decisions for the habit history's grid.
/// </summary>
/// <param name="PerHabit">Each habit gets its own grid under its name; otherwise one grid for the whole list.</param>
/// <param name="Weeks">[S-19224] Columns of periods from the card's left edge: every whole one the width holds, the current period's the last.</param>
/// <param name="Box">[S-19223] A cell's box, its one fixed size (whole grid cells): the boxes touch, the mark stands in it.</param>
/// <param name="Name">[S-19223] A habit's name row over its own grid (whole grid cells); 0 for the list's one grid.</param>
public sealed record HabitHeatmapPlan(bool PerHabit, int Weeks, double Box, double Name = 0)
{
    /// <summary>[S-19223] The mark drawn in a box: the box less <see cref="HabitHeatmap.Gap"/>, half of it the padding on each side.</summary>
    public double Cell => Math.Max(1, Box - HabitHeatmap.Gap);

    /// <summary>[S-19223] The padding inside a box round its mark.</summary>
    public double Pad => (Box - Cell) / 2;

    /// <summary>[S-20832] The rows of one grid: the seven of a week, or one of a card too low for a week's.</summary>
    public int Lines { get; init; } = HabitHeatmap.Rows;

    /// <summary>[S-20832] The list's grids under each other: of weeks the newest first, so they keep their place as the card grows and the older come under them; of days the current one last.</summary>
    public int Bands { get; init; } = 1;

    /// <summary>[S-20832] The room between two bands of weeks; none between rows of days.</summary>
    public double BandGap { get; init; }

    /// <summary>The height of one grid: its rows of boxes, touching.</summary>
    public double GridHeight => Weeks == 0 ? 0 : Lines * Box;

    /// <summary>[S-19223] One habit's block (its name row over its grid), or the list's one grid.</summary>
    public double Block => Name + GridHeight;
}

/// <summary>
/// [S-19221] [S-19222] [S-19223] The habit history's rules: GitHub's contribution calendar over a habit log. Columns
/// of seven periods, the newest column at the right; under a daily cadence the rows are the weekdays
/// from the language's first day, so a column is a calendar week and the days after today are left
/// blank. Pure, so every edge is pinned by a test.
/// <para>
/// What it draws is its config's: one grid for the list (each cell's mark filled from its foot by the share of the
/// habits done) or a grid per habit under its name. [S-19223] Every cell is an item of one fixed size (its natural, the
/// mark and the gap, in whole grid cells; docs/WIDGET-RULES.md WR-4, WR-6): the boxes touch (WR-2), the first row on the
/// card's top edge (WR-1), every whole week the width holds from the left edge, the newest the last; the gap between two marks
/// is the padding inside their boxes. [S-20832] A taller card draws nothing larger but the weeks before them, in more bands; a
/// lower one the last days in rows.
/// </para>
/// </summary>
public static class HabitHeatmap
{
    /// <summary>Periods per column.</summary>
    public const int Rows = 7;

    /// <summary>[S-19223] The gap between two marks: the padding inside their boxes, half on each side.</summary>
    public const double Gap = 2;

    public const int DefaultRows = 4;

    /// <summary>[S-19222] A new one's width.</summary>
    public const double NaturalWidth = 300;

    /// <summary>
    /// [S-19222] [S-19223] The sizing of <paramref name="config"/>, from the card's top edge to its foot: the list's one grid
    /// (one height), or with a grid per habit <see cref="DefaultRows"/> of the habits' blocks a new card's height.
    /// </summary>
    public static WidgetSizing Sizing(HabitHistoryConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var grid = ItemGrid.Default();
        return WidgetSizing.Of(NaturalWidth, config.PerHabit ? DefaultRows * BlockOf(true, grid) : BlockOf(false, grid));
    }

    /// <summary>[S-19222] A mark of the list's one grid at its natural (its box the mark and the gap, in whole cells).</summary>
    public const double SharedCell = FamilySpace.S3;

    /// <summary>[S-19222] A mark of a habit's own grid at its natural.</summary>
    public const double PerHabitCell = FamilySpace.S2;

    /// <summary>[S-19223] A cell's box on <paramref name="grid"/>: its mark and the gap in whole grid cells, at every size of its card.</summary>
    public static double BoxOf(bool perHabit, ItemGrid grid) => ItemSize.Optimal((perHabit ? PerHabitCell : SharedCell) + Gap, grid);

    /// <summary>[S-19223] A habit's name row over its own grid on <paramref name="grid"/>: a Body line in whole cells.</summary>
    public static double NameOf(ItemGrid grid) => ItemSize.Optimal(FamilyType.Body.LineHeight, grid);

    /// <summary>[S-19223] One grid's whole height on <paramref name="grid"/> (a habit's own with its name row).</summary>
    public static double BlockOf(bool perHabit, ItemGrid grid) => (Rows * BoxOf(perHabit, grid)) + (perHabit ? NameOf(grid) : 0);

    /// <summary>[S-20832] The fewest weeks a history of weeks shows, and the fewest periods a card too low or too narrow for them does (a working week); under it the headline.</summary>
    public const int LeastWeeks = 3, LeastPeriods = 5;

    /// <summary>
    /// [S-19222] [S-19223] [S-19224] [S-20832] The plan for a card of <paramref name="width"/> by <paramref name="height"/> on
    /// <paramref name="grid"/>, its boxes at their one size, from the card's left edge, whole ones only: a grid per habit or
    /// weeks of the whole list, a taller card the weeks before them in more bands; where no week stands whole the last periods
    /// in rows, the current one the last; null where fewer than a week of those fit (the headline, <see cref="HabitHeadline"/>).
    /// </summary>
    public static HabitHeatmapPlan? Plan(double width, double height, bool perHabit, ItemGrid grid)
    {
        width = double.IsFinite(width) ? Math.Max(0, width) : 0;
        height = double.IsFinite(height) ? Math.Max(0, height) : 0;
        var (box, shared) = (BoxOf(perHabit, grid), BoxOf(false, grid));
        var narrowest = perHabit ? LeastNameWidth : Rows * box;
        if (FormFit.Fit([Least(narrowest, BlockOf(perHabit, grid)), default], width, height).Index == 0 || (!perHabit && height < BlockOf(false, grid) + box && FormFit.Fit([Least(LeastWeeks * box, BlockOf(false, grid)), default], width, height).Index == 0))
        {
            var gap = perHabit ? 0 : BandSpace;
            return new HabitHeatmapPlan(perHabit, Whole(width, box), box, perHabit ? NameOf(grid) : 0)
            {
                Bands = perHabit ? 1 : Whole(height + gap, BlockOf(false, grid) + gap),
                BandGap = gap,
            };
        }

        var (across, down) = (Whole(width, shared), Whole(height, shared));
        return across * down >= LeastPeriods ? new HabitHeatmapPlan(false, across, shared) { Lines = 1, Bands = down } : null;
    }

    /// <summary>[S-20838] The narrowest a habit's own grid stands under its name, about five letters of it; narrower, the list's one grid.</summary>
    public const double LeastNameWidth = 80;

    /// <summary>[S-20832] The room between two bands of weeks: a grid cell.</summary>
    public const double BandSpace = 10;

    /// <summary>The boxes keep their size: a form is legible from a card of <paramref name="width"/> by <paramref name="height"/> on.</summary>
    private static FormNeed Least(double width, double height)
        => new(1, FamilySpace.Within(width) * Exact, FamilySpace.Within(height) * Exact, ScaleFloor.Text);

    /// <summary>The fit lets a text half a pixel under the floor pass; a week that stands whole or not at all has no such slack.</summary>
    private static double Exact => ScaleFloor.Text / (ScaleFloor.Text - LayoutMath.Tolerance);

    private static int Whole(double length, double item) => (int)Math.Floor((length + LayoutMath.Tolerance) / item);

    /// <summary>[S-19223] [S-20832] How many habits' grids a room <paramref name="height"/> tall shows, at most <paramref name="count"/>: the whole ones, touching from its top, at least one.</summary>
    public static int Blocks(double height, int count, HabitHeatmapPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var whole = double.IsFinite(height) && height > 0 && plan.Block > 0 ? Whole(height, plan.Block) : 1;
        return Math.Clamp(whole, 1, Math.Max(1, count));
    }

    /// <summary>[S-20832] The last <paramref name="count"/> periods, the oldest first, <paramref name="current"/> the last.</summary>
    public static IReadOnlyList<HabitBucket?> Last(HabitBucket current, HabitCadence cadence, TimeZoneInfo zone, int count)
    {
        var periods = new HabitBucket?[Math.Max(0, count)];
        for (var i = periods.Length - 1; i >= 0; i--)
        {
            periods[i] = current;
            current = HabitPeriods.Previous(current, cadence, zone);
        }

        return periods;
    }

    /// <summary>
    /// [S-19221] The periods of a grid <paramref name="weeks"/> columns wide, column by column (index
    /// <c>column * 7 + row</c>), the current period in the last column. Null is a cell with no
    /// period: under a daily cadence, the days of this week still to come. Walks the same step as
    /// the streak and the dots ([S-1423]), so the three always agree about which period is which.
    /// </summary>
    public static IReadOnlyList<HabitBucket?> Cells(HabitBucket current, HabitCadence cadence, TimeZoneInfo zone, int weeks, DayOfWeek firstDay)
    {
        ArgumentNullException.ThrowIfNull(zone);

        var columns = Math.Max(0, weeks);
        var cells = new HabitBucket?[columns * Rows];

        if (columns == 0)
        {
            return cells;
        }

        // A daily grid's rows are weekdays; every other cadence fills its last column to the end.
        var row = Rows - 1;
        if (cadence.Period == HabitPeriod.Daily)
        {
            var day = TimeZoneInfo.ConvertTime(current.Start, zone).DayOfWeek;
            row = ((int)day - (int)firstDay + Rows) % Rows;
        }

        var cursor = current;
        for (var i = ((columns - 1) * Rows) + row; i >= 0; i--)
        {
            cells[i] = cursor;
            cursor = HabitPeriods.Previous(cursor, cadence, zone);
        }

        return cells;
    }

    /// <summary>
    /// [S-19221] How full a shared cell is: the share of the list's habits done in its period, 0 to 1.
    /// The cell is a column of the Chart block, its track filled from the foot in the accent to that
    /// share ([S-6717]), never an opacity per share; the tooltip says how many.
    /// </summary>
    public static double Fill(int done, int count)
        => count <= 0 || done <= 0 ? 0 : Math.Clamp(done / (double)count, 0, 1);

    /// <summary>
    /// [S-19221] A cell's corner: the family's radius, round on a cell too small for it (half its side).
    /// </summary>
    public static double Radius(double cell) => Math.Min(FamilyShape.Radius, cell / 2);
}
