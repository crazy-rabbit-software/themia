using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Widget.ViewSwitcher;

/// <summary>How a view switcher's card lays its parts.</summary>
/// <param name="Size">The view bar's step its parts are drawn at.</param>
/// <param name="Labels">What names a view there: the config's, or the icon alone where a name has no room.</param>
/// <param name="Cols">How many parts stand side by side.</param>
/// <param name="Rows">How many stand on each other.</param>
/// <param name="CellW">One part's width.</param>
/// <param name="CellH">One part's height.</param>
/// <param name="Shown">The views drawn, by their place in the user's order.</param>
/// <param name="Overflow">Whether the last part is the "…" that lists the rest.</param>
/// <param name="Vertical">Whether the parts are a list's (names on one line under each other, the pill at the start) or stand on each other.</param>
/// <param name="Label">The arrows' style: whether the shown view stands between them. A button: whether its chevron and count stand beside the view.</param>
public sealed record SwitcherPlan(
    ViewBarSize Size,
    ViewBarLabels Labels,
    int Cols,
    int Rows,
    double CellW,
    double CellH,
    IReadOnlyList<int> Shown,
    bool Overflow,
    bool Vertical,
    bool Label = true);

/// <summary>
/// [S-24614] The view switcher's card for any box: the view bar's parts at a step the box holds, laid to fill it. Pure; what a
/// name takes is asked of the caller.
/// </summary>
public static class SwitcherLayout
{
    /// <summary>The room round the parts and between them, the view bar's own.</summary>
    public const double Pad = FamilySpace.S1;

    /// <summary>[S-24614] The least a cut name's part is wide: its icon and enough of the name to tell it by.</summary>
    public const double LeastNamed = 88;

    /// <summary>The least of a name worth showing on a button, beside its icon and chevron.</summary>
    private const double LeastName = 40;

    /// <summary>What a part with a name likes to be, as many times wider than high; one with its icon alone is a square.</summary>
    private const double NamedShape = 4;

    /// <summary>How far a part with its name goes before the next step up: a card of the largest step is asked for, never come by.</summary>
    private const double LargeFrom = 32, ExtraFrom = 72;

    /// <summary>What a hole in the grid weighs against cells of a better shape: a run without one is taken before it.</summary>
    private const double EmptyCost = 3;

    /// <summary>
    /// A part per view, in equal cells that fill the box, as wide or as high as the box is: a row, a column or a grid. Every view
    /// with its whole name where that can be; else names cut, else icons alone; and where not even those all fit, as many icons as do
    /// and "…", the shown view always among them ([S-917]).
    /// </summary>
    /// <param name="longest">The widest part of all views at a step with these labels.</param>
    public static SwitcherPlan Inline(double width, double height, int count, int shown, ViewBarLabels labels, Func<ViewBarSize, ViewBarLabels, double> longest)
    {
        ArgumentNullException.ThrowIfNull(longest);
        count = Math.Max(1, count);
        if (labels != ViewBarLabels.IconOnly)
        {
            var whole = longest(ViewBarSize.Medium, labels);
            if ((Grid(width, height, count, whole, NamedShape) ?? (whole > LeastNamed ? Grid(width, height, count, LeastNamed, NamedShape) : null)) is { } named)
            {
                return Of(named, labels);
            }
        }

        var square = ViewSwitchRules.Square(ViewBarSize.Medium);
        if (Grid(width, height, count, square, 1) is { } icons)
        {
            return Of(icons, ViewBarLabels.IconOnly);
        }

        var (cols, rows) = (Math.Max(1, Holds(width, square)), Math.Max(1, Holds(height, square)));
        var room = Math.Min(count, cols * rows);

        // Room for one part alone: the shown view, the others a turn of the wheel or a right-click away.
        var fit = room == 1
            ? new ViewBarFit([Math.Clamp(shown, 0, count - 1)], Overflow: false)
            : ViewSwitchRules.Fit([.. Enumerable.Repeat(1.0, count)], shown, room, 0, 0, 1);
        return new SwitcherPlan(ViewBarSize.Medium, ViewBarLabels.IconOnly, cols, rows, Cell(width, cols), Cell(height, rows), fit.Shown, fit.Overflow, Vertical: cols == 1 && rows > 1);

        SwitcherPlan Of((int Cols, int Rows) grid, ViewBarLabels drawn)
        {
            var (w, h) = (Cell(width, grid.Cols), Cell(height, grid.Rows));
            var size = drawn == ViewBarLabels.IconOnly
                ? Step(Math.Min(w, h))
                : Largest(Step(h), step => longest(step, drawn) <= w);
            return new SwitcherPlan(size, drawn, grid.Cols, grid.Rows, w, h, [.. Enumerable.Range(0, count)], Overflow: false, Vertical: grid.Rows > 1 && (grid.Cols == 1 || drawn != ViewBarLabels.IconOnly));
        }
    }

    /// <summary>The dots, a row in a wide box and a column in a high one, at the step the box is thick.</summary>
    /// <param name="length">A dot's part along the run at a step, the shown one's or another's.</param>
    public static SwitcherPlan Dots(double width, double height, int count, int shown, Func<ViewBarSize, bool, double> length)
    {
        ArgumentNullException.ThrowIfNull(length);
        var vertical = height > width;
        var (along, across) = vertical ? (height, width) : (width, height);
        var size = Largest(Step(across), step => Total(step) <= along);
        var fit = ViewSwitchRules.Fit([.. Enumerable.Range(0, count).Select(i => length(size, i == shown))], shown, along, 0, 0, ViewSwitchRules.Square(size));
        return new SwitcherPlan(size, ViewBarLabels.IconOnly, vertical ? 1 : fit.Shown.Count, vertical ? fit.Shown.Count : 1, 0, 0, fit.Shown, fit.Overflow, vertical);

        double Total(ViewBarSize step) => Enumerable.Range(0, count).Sum(i => length(step, i == shown));
    }

    /// <summary>The one button of the select and the one-button styles, the whole box: its label whole or cut, the icon alone where a name has no room, and nothing beside it where that has none.</summary>
    /// <param name="whole">What the button is wide at a step with these labels.</param>
    public static SwitcherPlan Button(double width, double height, ViewBarLabels labels, Func<ViewBarSize, ViewBarLabels, double> whole)
    {
        ArgumentNullException.ThrowIfNull(whole);
        var icon = whole(ViewBarSize.Medium, ViewBarLabels.IconOnly);
        var drawn = width < Math.Min(icon + LeastName, whole(ViewBarSize.Medium, labels)) ? ViewBarLabels.IconOnly : labels;
        var size = Largest(Step(height), step => whole(step, drawn) <= width);
        return new SwitcherPlan(size, drawn, 1, 1, width, height, [], Overflow: false, Vertical: false, Label: drawn != ViewBarLabels.IconOnly || icon <= width);
    }

    /// <summary>
    /// Previous and Next at the ends, the shown view between them: side by side, or on each other in a box higher than wide; the
    /// two alone where the view has no room.
    /// </summary>
    public static SwitcherPlan Arrows(double width, double height, ViewBarLabels labels, Func<ViewBarSize, ViewBarLabels, double> whole)
    {
        ArgumentNullException.ThrowIfNull(whole);
        var square = ViewSwitchRules.Square(ViewBarSize.Medium);
        var vertical = height > width && height >= (2 * square) + Pad;
        var (along, across) = vertical ? (height, width) : (width, height);
        if (along < (2 * square) + Pad)
        {
            // No room for the two arrows: the shown view alone, its list a click away.
            return Button(width, height, ViewBarLabels.IconOnly, whole) with { Label = true };
        }

        if (along < (3 * square) + (2 * Pad))
        {
            return new SwitcherPlan(ViewBarSize.Medium, ViewBarLabels.IconOnly, vertical ? 1 : 2, vertical ? 2 : 1, vertical ? width : Cell(width, 2), vertical ? Cell(height, 2) : height, [], Overflow: false, vertical, Label: false);
        }

        var between = vertical
            ? Button(width, along - (2 * (square + Pad)), labels, whole)
            : Button(along - (2 * (square + Pad)), height, labels, whole);
        var size = Largest(between.Size, step => (3 * ViewSwitchRules.Square(step)) + (2 * Pad) <= along && ViewSwitchRules.Square(step) <= across
            && (vertical || whole(step, between.Labels) <= along - (2 * (ViewSwitchRules.Square(step) + Pad))));
        var rest = along - (2 * (ViewSwitchRules.Square(size) + Pad));
        return between with { Size = size, Cols = vertical ? 1 : 3, Rows = vertical ? 3 : 1, CellW = vertical ? width : rest, CellH = vertical ? rest : height, Vertical = vertical, Label = true };
    }

    /// <summary>The grid of <paramref name="count"/> equal cells at least <paramref name="least"/> wide whose cells come nearest <paramref name="shape"/>, the fewest left empty first among equals; null where none holds them.</summary>
    private static (int Cols, int Rows)? Grid(double width, double height, int count, double least, double shape)
    {
        (int, int)? best = null;
        var worst = double.PositiveInfinity;
        for (var cols = 1; cols <= count; cols++)
        {
            var rows = (count + cols - 1) / cols;
            var (w, h) = (Cell(width, cols), Cell(height, rows));
            if (w < least || h < ViewSwitchRules.Square(ViewBarSize.Medium))
            {
                continue;
            }

            var off = Math.Abs(Math.Log(w / h / shape)) + (EmptyCost * ((cols * rows) - count) / count);
            if (off < worst)
            {
                (best, worst) = ((cols, rows), off);
            }
        }

        return best;
    }

    private static int Holds(double length, double part) => (int)Math.Floor((length + Pad) / (part + Pad));

    private static double Cell(double length, int parts) => Math.Max(0, (length - ((parts - 1) * Pad)) / parts);

    private static ViewBarSize Step(double thick) => thick >= ExtraFrom ? ViewBarSize.ExtraLarge : thick >= LargeFrom ? ViewBarSize.Large : ViewBarSize.Medium;

    private static ViewBarSize Largest(ViewBarSize from, Func<ViewBarSize, bool> fits)
    {
        while (from > ViewBarSize.Medium && !fits(from))
        {
            from--;
        }

        return from;
    }
}
