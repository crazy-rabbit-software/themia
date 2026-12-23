using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;

namespace Themia.Core.Habits;

/// <summary>[S-20831] What the habit tracker shows at its size, the richest first.</summary>
public enum HabitForm
{
    /// <summary>The head, the habits' rows and "Add a habit" under them.</summary>
    Adding,

    /// <summary>The head and the habits as cells, whole ones.</summary>
    Headed,

    /// <summary>The cells alone, from the card's top edge.</summary>
    Bare,

    /// <summary>[S-20837] How many are done, then the habits beside each other: a strip.</summary>
    Strip,

    /// <summary>[S-20837] How many are done over every habit's check: a column.</summary>
    Column,

    /// <summary>How many are done in the period (<see cref="HabitHeadline"/>).</summary>
    Headline,
}

/// <summary>[S-20837] The habits' cells in a room: how many beside and under each other, each one's size, how many stand and whether they have names.</summary>
public readonly record struct HabitCells(int Across, int Down, double Width, double Height, int Shown, bool Named);

/// <summary>
/// [S-20831] The habit tracker's forms by size (WR-156, WR-157), as data over <see cref="FormFit"/>: a habit's cell keeps its size,
/// so each form's need is the least card that holds two whole habits in it, or every one of them in a column. Pure.
/// </summary>
public static class HabitForms
{
    /// <summary>[S-20831] The narrowest a row says its habit's name in, and the narrowest cell that says its run beside it.</summary>
    public const double LeastWidth = 100, StreakFrom = 150;

    /// <summary>[S-20831] The rows a card shows at least.</summary>
    public const int LeastRows = 2;

    /// <summary>[S-20837] The width a habit's cell takes beside another's, in a card and in a strip.</summary>
    public const double CellWidth = 130, StripCell = 100;

    /// <summary>[S-20837] The lowest a habit's cell is with its name, and its check alone.</summary>
    public const double CellHeight = 24, CheckHeight = 20;

    /// <summary>[S-20837] The most room a check alone keeps to the next one in a tall column.</summary>
    public const double MostCheckRoom = 56;

    /// <summary>[S-20837] The room the count ("3/5") takes at a strip's start and at a column's top.</summary>
    public const double CountWidth = 44, CountHeight = 22;

    /// <summary>[S-20837] A column's habits at most that must all stand in it: past them the count says how many there are.</summary>
    public const int ColumnHabits = 5;

    /// <summary>[S-20837] The narrowest cell with a name: the check, the paddings and about five letters.</summary>
    public const double NamedFrom = 76;

    /// <summary>
    /// [S-20831] The form of <paramref name="config"/> with <paramref name="count"/> habits in a card of <paramref name="width"/> by
    /// <paramref name="height"/>. "Add a habit" stands only under every habit, or under as many as a new card shows.
    /// </summary>
    public static HabitForm Of(HabitTrackerConfig config, double width, double height, int count)
    {
        ArgumentNullException.ThrowIfNull(config);
        var row = ItemSize.Optimal(FamilyShape.RowHeight(HabitSizing.Lines(config)), ItemGrid.Default());
        var head = config.Head.Place == HeadPlace.Hidden ? 0 : HeadLayout.NaturalBand;
        var add = ItemSize.Optimal(FamilyShape.Row1, ItemGrid.Default());
        var listed = Math.Clamp(count, LeastRows, HabitTrackerConfig.NaturalItems);
        FormNeed[] needs =
        [
            Least(5, LeastWidth, head + (listed * row) + add),
            Least(4, LeastWidth, head + (LeastRows * add)),
            Least(3, LeastWidth, LeastRows * add),
            Least(2, CountWidth + (2 * StripCell), CheckHeight),
            Least(1, CheckHeight, CountHeight + (Math.Clamp(count, LeastRows, ColumnHabits) * CheckHeight)),
            new(0, 0, 0, 0),
        ];
        return (HabitForm)FormFit.Fit(needs, width, height).Index;
    }

    /// <summary>
    /// [S-20837] The cells of <paramref name="count"/> habits in a room of <paramref name="width"/> by <paramref name="height"/>:
    /// whole ones, under each other first, as many beside each other as it takes to show them all.
    /// </summary>
    public static HabitCells Cells(double width, double height, int count, double cell = CellWidth)
    {
        if (width < LeastWidth)
        {
            var named = width >= NamedFrom;
            var least = named ? CellHeight : CheckHeight;
            var down = Math.Clamp((int)Math.Floor((height + LayoutMath.Tolerance) / least), 1, Math.Max(1, count));
            return new HabitCells(1, down, width, Math.Min(height / down, named ? FamilyShape.Row1 + 2 : MostCheckRoom), Math.Min(count, down), named);
        }

        var rows = Math.Max(1, (int)Math.Floor((height + LayoutMath.Tolerance) / CellHeight));
        var across = Math.Clamp((int)Math.Ceiling(count / (double)rows), 1, Math.Max(1, (int)Math.Floor((width + LayoutMath.Tolerance) / cell)));
        var used = Math.Clamp((int)Math.Ceiling(count / (double)across), 1, rows);
        return new HabitCells(across, used, width / across, Math.Min(height / used, FamilyShape.Row1 + 2), Math.Min(count, used * across), true);
    }

    /// <summary>[S-20834] The room of a list whose <paramref name="lines"/> rows, <paramref name="pitch"/> each, run past it, without the sliver of a last one of which less than a third would show.</summary>
    public static double Unslivered(double room, double pitch, int lines)
    {
        var over = pitch > 0 ? room % pitch : 0;
        return pitch > 0 && lines * pitch > room + LayoutMath.Tolerance && room > pitch && over <= (pitch / 3) + LayoutMath.Tolerance ? room - over : room;
    }

    /// <summary>[S-20837] The habits in the order a card shows them: the list's, or, where not all <paramref name="shown"/> stand, the open ones first.</summary>
    public static IReadOnlyList<Habit> Order(IReadOnlyList<Habit> habits, HabitBucket current, int shown)
    {
        ArgumentNullException.ThrowIfNull(habits);
        return shown >= habits.Count ? habits : [.. habits.OrderBy(h => HabitRules.IsDone(HabitRules.Log(h.Log), current))];
    }

    /// <summary>A form of cells, which are never scaled: legible from a card <paramref name="width"/> by <paramref name="height"/> on.</summary>
    private static FormNeed Least(int detail, double width, double height)
        => new(detail, FamilySpace.Within(width) * Exact, FamilySpace.Within(height) * Exact, ScaleFloor.Text);

    /// <summary>The fit lets a text half a pixel under the floor pass; a cell that stands whole or not at all has no such slack.</summary>
    private static double Exact => ScaleFloor.Text / (ScaleFloor.Text - LayoutMath.Tolerance);
}
