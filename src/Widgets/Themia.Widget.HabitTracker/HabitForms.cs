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

    /// <summary>The head and every habit as a cell.</summary>
    Headed,

    /// <summary>The cells alone, from the card's top edge.</summary>
    Bare,

    /// <summary>[S-20837] The habits beside each other: a strip, how many are done before them where not all of them stand.</summary>
    Strip,

    /// <summary>[S-20837] How many are done over every habit's check: a column.</summary>
    Column,

    /// <summary>How many are done in the period (<see cref="HabitHeadline"/>).</summary>
    Headline,
}

/// <summary>[S-20837] The habits' cells in a room: how many beside and under each other, each one's size, how many stand and whether they have names.</summary>
/// <param name="Counted">[S-20936] Not all of them stand: how many are done says so at the room's start (<see cref="HabitForms.CountWidth"/>).</param>
public readonly record struct HabitCells(int Across, int Down, double Width, double Height, int Shown, bool Named, bool Counted = false);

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

    /// <summary>[S-20837] The width a habit's cell takes beside another's, in a card (with its run, or a wider card would lose it) and in a strip, where two stand in less.</summary>
    public const double CellWidth = StreakFrom, StripCell = 100;

    /// <summary>[S-20837] The lowest a habit's cell is with its name, and its check alone.</summary>
    public const double CellHeight = 24, CheckHeight = 20;

    /// <summary>[S-20837] The most room a check alone keeps to the next one in a tall column.</summary>
    public const double MostCheckRoom = 56;

    /// <summary>[S-20837] The room the count ("3/5") takes at a strip's start and at a column's top.</summary>
    public const double CountWidth = 44, CountHeight = 22;

    /// <summary>[S-20837] The narrowest cell with a name: the check, the paddings and about five letters.</summary>
    public const double NamedFrom = 76;

    /// <summary>
    /// [S-20831] [S-20936] The body's need under the head: every habit as a cell, or, of many, the rows of a new card with "Add a habit"
    /// under them; so a title never costs a habit its place.
    /// </summary>
    public static HeadItem Need(HabitTrackerConfig config, double width, int count)
    {
        ArgumentNullException.ThrowIfNull(config);
        var across = Math.Max(1, (int)Math.Floor((width + LayoutMath.Tolerance) / CellWidth));
        var cells = Math.Max(LeastRows, (int)Math.Ceiling(count / (double)across)) * CellHeight;
        return new HeadItem(LeastWidth, Math.Min(cells, Listed(config, width, count)), Own: true);
    }

    /// <summary>The height of the rows and "Add a habit", which stands only under every habit, or, in a card as wide as a new one, under as many as that shows.</summary>
    private static double Listed(HabitTrackerConfig config, double width, int count)
        => (Math.Clamp(count, LeastRows, width + LayoutMath.Tolerance >= HabitSizing.NaturalWidth ? HabitTrackerConfig.NaturalItems : Math.Max(LeastRows, count)) * ItemSize.Optimal(FamilyShape.RowHeight(HabitSizing.Lines(config)), ItemGrid.Default()))
            + ItemSize.Optimal(FamilyShape.Row1, ItemGrid.Default());

    /// <summary>
    /// [S-20831] The form of <paramref name="config"/> with <paramref name="count"/> habits in a card of <paramref name="width"/> by
    /// <paramref name="height"/>.
    /// </summary>
    public static HabitForm Of(HabitTrackerConfig config, double width, double height, int count)
    {
        ArgumentNullException.ThrowIfNull(config);
        var head = config.Head.Place == HeadPlace.Hidden ? 0 : HeadLayout.NaturalBand;
        FormNeed[] needs =
        [
            Least(5, LeastWidth, head + Listed(config, width, count)),
            Least(4, LeastWidth, head + Need(config, width, count).Height),
            Least(3, LeastWidth, LeastRows * CellHeight),
            Least(2, CountWidth + (2 * NamedFrom), CheckHeight),
            Least(1, CheckHeight, CountHeight + (LeastRows * CheckHeight)),
            new(0, 0, 0, 0),
        ];
        return (HabitForm)FormFit.Fit(needs, width, height).Index;
    }

    /// <summary>
    /// [S-20837] The cells of <paramref name="count"/> habits in a room of <paramref name="width"/> by <paramref name="height"/>:
    /// whole ones, under each other first, as many beside each other as it takes to show them all; in a <paramref name="strip"/> on
    /// one line. A larger room never shows fewer.
    /// </summary>
    public static HabitCells Cells(double width, double height, int count, bool strip = false)
    {
        count = Math.Max(1, count);
        if (width < LeastWidth)
        {
            var named = width >= NamedFrom;
            var least = named ? CellHeight : CheckHeight;
            var down = Math.Clamp((int)Math.Floor((height + LayoutMath.Tolerance) / least), 1, count);
            return new HabitCells(1, down, width, Math.Min(height / down, named ? FamilyShape.Row1 + 2 : MostCheckRoom), down, named);
        }

        // The count takes its room where not all of them stand, from the width two names stand beside it in.
        var counting = width + LayoutMath.Tolerance >= CountWidth + (2 * NamedFrom);
        var room = counting ? width - CountWidth : width;
        if (strip)
        {
            var beside = Math.Clamp((int)Math.Floor((room + LayoutMath.Tolerance) / StripCell), 2, Math.Max(2, count));
            var held = Math.Min(count, beside);
            return new HabitCells(held, 1, (held < count ? room : width) / held, height, held, true, held < count);
        }

        var rows = Math.Max(1, (int)Math.Floor((height + LayoutMath.Tolerance) / CellHeight));
        int Across(double across) => Math.Max(1, (int)Math.Floor((across + LayoutMath.Tolerance) / CellWidth));
        var all = rows * Across(width) >= count;
        var most = all ? Across(width) : Across(room);
        var columns = Math.Clamp((int)Math.Ceiling(count / (double)rows), 1, most);
        var used = Math.Clamp((int)Math.Ceiling(count / (double)columns), 1, rows);
        return new HabitCells(columns, used, (all ? width : room) / columns, Math.Min(height / used, FamilyShape.Row1 + 2), Math.Min(count, used * columns), true, !all && counting);
    }

    /// <summary>
    /// [S-20837] The habits a card of <paramref name="shown"/> cells shows, in the list's order: all of them, or the open ones before the
    /// done ones, so none changes its place where the next one comes in.
    /// </summary>
    public static IReadOnlyList<Habit> Order(IReadOnlyList<Habit> habits, HabitBucket current, int shown)
    {
        ArgumentNullException.ThrowIfNull(habits);
        if (shown >= habits.Count)
        {
            return habits;
        }

        var held = habits.OrderBy(h => HabitRules.IsDone(HabitRules.Log(h.Log), current)).Take(shown).ToHashSet();
        return [.. habits.Where(held.Contains)];
    }

    /// <summary>A form of cells, which are never scaled: legible from a card <paramref name="width"/> by <paramref name="height"/> on.</summary>
    private static FormNeed Least(int detail, double width, double height)
        => new(detail, FamilySpace.Within(width) * Exact, FamilySpace.Within(height) * Exact, ScaleFloor.Text);

    /// <summary>The fit lets a text half a pixel under the floor pass; a cell that stands whole or not at all has no such slack.</summary>
    private static double Exact => ScaleFloor.Text / (ScaleFloor.Text - LayoutMath.Tolerance);
}
