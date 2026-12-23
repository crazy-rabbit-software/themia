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

    /// <summary>The head and the rows.</summary>
    Headed,

    /// <summary>The rows alone, from the card's top edge.</summary>
    Bare,

    /// <summary>How many are done in the period (<see cref="HabitHeadline"/>).</summary>
    Headline,
}

/// <summary>
/// [S-20831] The habit tracker's forms by size (WR-156, WR-157), as data over <see cref="FormFit"/>: its rows keep their size, so
/// each form's need is the least card that holds two whole rows in it; a single row is the headline. Pure.
/// </summary>
public static class HabitForms
{
    /// <summary>[S-20831] The narrowest a row says its habit's name in, and the narrowest that says its run beside it.</summary>
    public const double LeastWidth = 100, StreakFrom = 150;

    /// <summary>[S-20831] The rows a list holds at least.</summary>
    public const int LeastRows = 2;

    /// <summary>[S-20831] The form of <paramref name="config"/> in a card of <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static HabitForm Of(HabitTrackerConfig config, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(config);
        var grid = ItemGrid.Default();
        var rows = LeastRows * ItemSize.Optimal(FamilyShape.RowHeight(HabitSizing.Lines(config)), grid);
        var head = config.Head.Place == HeadPlace.Hidden ? 0 : HeadLayout.NaturalBand;
        var add = ItemSize.Optimal(FamilyShape.Row1, grid);
        FormNeed[] needs = [Least(3, head + rows + add), Least(2, head + rows), Least(1, rows), new(0, 0, 0, 0)];
        return (HabitForm)FormFit.Fit(needs, width, height).Index;
    }

    /// <summary>A form of rows, which are never scaled: legible from a card <paramref name="height"/> tall on.</summary>
    private static FormNeed Least(int detail, double height)
        => new(detail, FamilySpace.Within(LeastWidth) * Exact, FamilySpace.Within(height) * Exact, ScaleFloor.Text);

    /// <summary>The fit lets a text half a pixel under the floor pass; a row that stands whole or not at all has no such slack.</summary>
    private static double Exact => ScaleFloor.Text / (ScaleFloor.Text - LayoutMath.Tolerance);
}
