using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Habits;

/// <summary>[S-21950] What the habit tracker shows in its box. Every one of them says how many are done today.</summary>
public enum HabitForm
{
    /// <summary>The figure's own lines, at the end of a low one the names of the open habits.</summary>
    Lines,

    /// <summary>The figure over the habits with their checks beside each other, on as many lines as the card has, the open ones first.</summary>
    Strip,

    /// <summary>The figure over the habits with their checks under each other, the open ones first.</summary>
    Tile,

    /// <summary>The title bar and the list.</summary>
    List,
}

/// <summary>[S-21950] Where a small card's parts stand, from its top left corner; an empty box is not drawn.</summary>
/// <param name="Head">The figure.</param>
/// <param name="Left">The open habits' names, all of them, at the end of the figure's line.</param>
/// <param name="Rows">The habits, each a box as wide as it takes the pointer.</param>
/// <param name="Add">"Add a habit", at the card's foot.</param>
public sealed record HabitCardPlan(HabitForm Form, HabitLines Head, GraphBox Left, IReadOnlyList<GraphBox> Rows, GraphBox Add = default);

/// <summary>[S-21950] The tracker's forms by its box, and the parts of the small ones. Lengths that hold text grow with the user's text size. Pure.</summary>
public static class HabitForms
{
    /// <summary>[S-21950] The least card with the title bar.</summary>
    public const double ListWidth = 180, ListHeight = 90;

    /// <summary>[S-21950] The least height of a card with a habit under its figure.</summary>
    public const double RowsHeight = 60;

    /// <summary>[S-21950] A row of the narrow card, its name on up to two Caption lines; of the strip.</summary>
    public const double TileRow = 32, StripRow = 30;

    /// <summary>[S-21950] What the narrow card's rows stand closer to the figure's one line: a row's own room is over its name.</summary>
    private const double Closer = 2;

    /// <summary>[S-21950] The habits a low card names at most: with five the list is the better answer.</summary>
    public const int Most = HabitListPlan.Natural;

    /// <summary>
    /// [S-21950] The height from which the title bar stands over the list of <paramref name="count"/> habits, each <paramref name="row"/> high: where that shows as
    /// many of them whole as the lower card does beside each other, whatever the width, so neither a higher nor a wider card names fewer.
    /// </summary>
    public static double ListFrom(int count, double row) => Math.Max(CardForms.Of(ListHeight), HeadLayout.NaturalBand + (Math.Min(count, Most) * row));

    /// <summary>[S-20439] The room under the title bar that is worth one.</summary>
    public static HeadItem Need(int count, double row) => new(CardForms.Of(ListWidth), ListFrom(count, row) - HeadLayout.NaturalBand, Own: true);

    /// <summary>The form of a card <paramref name="width"/> by <paramref name="height"/> with <paramref name="count"/> habits, each <paramref name="row"/> high in the list.</summary>
    public static HabitForm Of(double width, double height, int count, double row)
    {
        double U(double length) => CardForms.Of(length);
        return width >= U(ListWidth) && height + LayoutMath.Tolerance >= ListFrom(count, row) ? HabitForm.List
            : width < U(100) || height < U(RowsHeight) ? HabitForm.Lines
            : width < U(ListWidth) ? HabitForm.Tile
            : HabitForm.Strip;
    }

    /// <summary>
    /// [S-21950] The parts of a small card; <paramref name="tall"/>: a habit's height in the list. <paramref name="names"/>: how wide the habits' names are on Body, the open ones first, <paramref name="open"/> of them;
    /// <paramref name="left"/>: "Left: " with all the open ones' on Caption; <paramref name="writable"/>: a habit can be added; <paramref name="bare"/>: a transparent card, which cuts what stands past the inset at its sides.
    /// </summary>
    public static HabitCardPlan Plan(double width, double height, IReadOnlyList<double> names, int open, double left, HabitTexts texts, bool writable, double tall, bool bare = false)
    {
        ArgumentNullException.ThrowIfNull(names);
        double U(double length) => CardForms.Of(length);
        const double Side = FamilySpace.Inset;
        var form = Of(width, height, names.Count, tall);
        var head = HabitLines.Of(width, height, texts, bare);
        var over = HabitLines.Over(width, texts);
        switch (form)
        {
            case HabitForm.Tile:
            {
                // Under the span's own line a name on two lines keeps the gap the habits have.
                var (top, row, foot) = (over > U(HabitLines.OneLine) ? over + Closer : over - Closer, U(TileRow), CardForms.Row);

                // As in the list: wherever its height is free under the habits, or in a longer list under as many as the card had without it; never in a habit's place.
                var add = writable && top + (Math.Min(names.Count, HabitListPlan.Natural + 1) * row) + foot <= height + LayoutMath.Tolerance;
                var shown = Math.Clamp((int)Math.Floor((height - top - (add ? foot : 0) + LayoutMath.Tolerance) / row), 0, names.Count);
                return new(form, head, default, [.. Enumerable.Range(0, shown).Select(i => new GraphBox(0, top + (i * row), width, row))], add ? new(0, height - foot, width, foot) : default);
            }

            case HabitForm.Strip:
            {
                var row = U(StripRow);
                return new(form, head, default, Beside(width, names, over, row, (int)Math.Floor((height - over + LayoutMath.Tolerance) / row)));
            }

            default:
            {
                // The names stand here only where the higher card has room for all of them too, and never a part of them.
                var line = Math.Ceiling(FamilyType.Caption.LineHeight);
                var said = open > 0 && height >= U(30) && head.Says == HabitSays.Phrase && left <= width - (2 * Side) - texts.Phrase - FamilySpace.ColumnGap
                    && Beside(width, names, 0, 1, lines: 1).Count >= open;
                return new(form, head, said ? new(width - Side - left, CardForms.Middle(height, line), left, line) : default, []);
            }
        }
    }

    /// <summary>
    /// The habits beside each other on <paramref name="lines"/> lines, each as wide as its name needs: the first of a line always, the next while it stands whole. On more
    /// than one line they stand under each other in columns, where those hold as many.
    /// </summary>
    private static IReadOnlyList<GraphBox> Beside(double width, IReadOnlyList<double> names, double y, double row, int lines)
    {
        var boxes = new List<GraphBox>();
        var (x, line) = (0.0, 0);
        foreach (var name in names.Take(lines > 0 ? Most : 0))
        {
            var wide = HabitColumns.NameAt + name + FamilySpace.Inset;
            if (x > 0 && x + wide > width + LayoutMath.Tolerance)
            {
                (x, line) = (0, line + 1);
            }

            if (line >= lines)
            {
                break;
            }

            boxes.Add(new(x, y + (line * row), Math.Min(wide, width - x), row));
            x += wide;
        }

        if (line == 0 || boxes.Count == 0)
        {
            return boxes;
        }

        var cell = boxes.Max(b => b.Width);
        var columns = (int)Math.Floor((width + LayoutMath.Tolerance) / cell);
        return columns * lines < boxes.Count ? boxes : [.. boxes.Select((b, i) => new GraphBox(i % columns * cell, y + (i / columns * row), cell, row))];
    }
}

/// <summary>[S-21951] The columns at the right of every row, from the row's end inwards; a width of 0 is no column. The same in every row.</summary>
/// <param name="Dots">How many periods the dots show, the current one the last.</param>
/// <param name="Run">The run's column.</param>
/// <param name="Best">The best run's.</param>
/// <param name="Month">The last thirty periods' ("28/30").</param>
/// <param name="Year">The year's share.</param>
public readonly record struct HabitColumns(int Dots, double Run, double Best, double Month, double Year)
{
    /// <summary>A dot, the current period's ring, and from one dot to the next.</summary>
    public const double Dot = 6, Ring = 10, Pitch = 12;

    /// <summary>[S-21951] The columns' widths, and between two of them.</summary>
    public const double RunWidth = 46, BestWidth = 28, MonthWidth = 60, YearWidth = 48, Gap = FamilySpace.S2;

    /// <summary>[S-21951] The least row with the run.</summary>
    public const double RunFrom = 240;

    /// <summary>The dots' end before the next column.</summary>
    public const double DotsGap = 4;

    /// <summary>[S-21951] The least a name keeps beside the columns, about fourteen letters, however short the list's names are.</summary>
    public const double NameRoom = 96;

    /// <summary>[S-21951] The run the columns keep room for, whatever the runs are today.</summary>
    public const int LongRun = 888;

    /// <summary>[S-21951] From which width on how many dots stand, the most first.</summary>
    private static readonly (double From, int Dots)[] Tiers = [(YearFrom, 30), (MonthFrom, 21), (440, 14), (BestFrom, 10), (300, 7)];

    private const double BestFrom = 380, MonthFrom = 570, YearFrom = 760;

    /// <summary>[S-21951] The fewest dots that say anything.</summary>
    private const int LeastDots = 4;

    /// <summary>The check, and the name after it.</summary>
    public const double NameAt = Lead + FamilySpace.GlyphGap;

    private const double Lead = FamilySpace.Inset + FamilyShape.Icon;

    /// <summary>The dots' own width.</summary>
    public double DotsWidth => Dots * Pitch;

    /// <summary>All of them with the gaps between.</summary>
    public double Width
    {
        get
        {
            var columns = new[] { Run, Best, Month, Year }.Where(c => c > 0).ToList();
            var width = columns.Sum() + (Math.Max(0, columns.Count - 1) * Gap);
            return width + (Dots > 0 ? DotsWidth + (columns.Count > 0 ? DotsGap : 0) : 0);
        }
    }

    /// <summary>
    /// [S-21951] The columns of a row <paramref name="width"/> wide. By the width, the language and the names: the run from 240, seven dots from 300, ten from 380, fourteen from 440, 21
    /// from 570 and 30 from 760; the best run from 380, the last thirty periods from 570 and the year from 760, where the period has one. Each only where the list's longest
    /// name stands whole beside it: a wider row never cuts a name a narrower one had whole.
    /// <paramref name="run"/>: a run of <see cref="LongRun"/>, or the widest there is where that is wider. <paramref name="name"/>: the longest name.
    /// </summary>
    public static HabitColumns Of(double width, bool streaks, bool history, double run, bool year, double name)
    {
        double U(double length) => CardForms.Of(length);
        double Room(HabitColumns beside) => width - NameAt - FamilySpace.ColumnGap - beside.Width - FamilySpace.Inset - Math.Max(U(NameRoom), Math.Ceiling(name)) + LayoutMath.Tolerance;
        int Dots(HabitColumns beside, int most) => Math.Min(most, (int)Math.Floor((Room(beside) - DotsGap) / Pitch));

        var columns = new HabitColumns(0, streaks && width >= U(RunFrom) ? Math.Max(U(RunWidth), Math.Ceiling(run)) : 0, 0, 0, 0);
        if (Room(columns) < 0)
        {
            return default;
        }

        // One after the other: a column comes once the dots of the narrower rows stand beside it, and more dots only after it, so neither ever costs the other.
        (double From, HabitColumns Column, bool Wanted)[] steps =
        [
            (BestFrom, new(0, 0, U(BestWidth), 0, 0), streaks),
            (MonthFrom, new(0, 0, 0, U(MonthWidth), 0), history),
            (YearFrom, new(0, 0, 0, 0, U(YearWidth)), history && year),
        ];
        var most = history ? DotsAt(0) : 0;
        foreach (var (from, column, wanted) in steps)
        {
            var with = !wanted ? columns : columns with { Best = columns.Best + column.Best, Month = columns.Month + column.Month, Year = columns.Year + column.Year };
            if (width < U(from) || (wanted && Dots(with, most) < most))
            {
                break;
            }

            columns = with;
            most = history ? DotsAt(from) : 0;
        }

        var dots = Dots(columns, most);
        return dots >= LeastDots ? columns with { Dots = dots } : columns;

        // The most dots at this width before the next column's.
        int DotsAt(double from)
        {
            var next = steps.Select(s => s.From).Where(f => f > from).DefaultIfEmpty(double.PositiveInfinity).First();
            return Tiers.Where(t => width >= U(t.From) && t.From < next).Select(t => t.Dots).FirstOrDefault();
        }
    }

    /// <summary>[S-21952] Some of them say nothing without a title over them: all but the run, whose word stands beside its figure.</summary>
    public bool WantTitles => Dots > 0 || Best > 0 || Month > 0 || Year > 0;

    /// <summary>[S-21952] What stands in a card with no line for the titles: the run in its word and the dots, no figure that needs a title to be read.</summary>
    public HabitColumns Untitled() => this with { Best = 0, Month = 0, Year = 0 };
}

/// <summary>[S-21952] The list in the room under the title bar: whether its columns have titles, whether Add a habit stands, whether every habit does.</summary>
/// <param name="Titles">The titles' height over the rows, 0 for none.</param>
/// <param name="Add">"Add a habit" under the rows.</param>
/// <param name="All">Every habit stands whole: they are in the user's order, else the open ones come first.</param>
public readonly record struct HabitListPlan(double Titles, bool Add, bool All)
{
    /// <summary>[S-21952] The titles' line.</summary>
    public const double TitlesHeight = 20;

    /// <summary>[S-21952] The habits a new card stands.</summary>
    public const int Natural = 5;

    /// <summary>
    /// [S-21952] <paramref name="room"/>: the height under the bar; <paramref name="row"/>: a habit's. A title or the add row never takes a
    /// habit's place, nor a title the add row's: a narrower card, which has no titles, has it too. In a list longer than its card the add row stands once five habits and
    /// half of the next do, which the card a step lower shows no more of, and the titles never: they stand where every habit does under them.
    /// </summary>
    public static HabitListPlan Of(double room, double card, int count, double row, bool titled, bool writable)
    {
        var add = CardForms.Row;
        var titles = CardForms.Of(TitlesHeight);
        var all = Math.Max(1, count) * row;
        double Left(bool withTitles, bool withAdd) => room - (withTitles ? titles : 0) - (withAdd ? add : 0) + LayoutMath.Tolerance;

        var heads = titled && count > 0 && card + LayoutMath.Tolerance >= CardForms.Of(170) && Left(true, writable) >= all;
        var adds = writable && Left(heads, true) >= Math.Min(all, (Natural + 0.5) * row);
        return new(heads ? titles : 0, adds, count * row <= Left(heads, adds));
    }

    /// <summary>[S-20015] A new card: the title bar over five habits, their titles and the add row, each in whole cells.</summary>
    public static WidgetSizing Sizing(double row) => WidgetSizing.Of(300, TitlesHeight + (Natural * ItemSize.Optimal(row, ItemGrid.Default())) + 30);
}

/// <summary>[S-21952] The habits' order on the card, and what a drag in it writes. Pure.</summary>
public static class HabitOrder
{
    /// <summary>The habits' places in the list as they are shown: their own order, or (<paramref name="openFirst"/>) those not done and then those done, each in their own.</summary>
    public static IReadOnlyList<Habit> Of(IReadOnlyList<Habit> habits, HabitBucket current, bool openFirst)
    {
        ArgumentNullException.ThrowIfNull(habits);
        return openFirst ? [.. habits.OrderBy(h => HabitRules.IsDone(HabitRules.Log(h.Log), current))] : habits;
    }

    /// <summary>
    /// [S-21952] The list's own order after a drag: only the habit that was moved changes its place, to right after the one it was dropped
    /// under (or right before the one it was dropped over), whatever order the card shows them in.
    /// </summary>
    /// <param name="stored">The list's order.</param>
    /// <param name="before">The order shown before the drag.</param>
    /// <param name="after">The order shown after it.</param>
    public static IReadOnlyList<string> Moved(IReadOnlyList<string> stored, IReadOnlyList<string> before, IReadOnlyList<string> after)
    {
        ArgumentNullException.ThrowIfNull(stored);
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        var moved = before.FirstOrDefault(id => !before.SequenceEqual(after) && before.Where(b => b != id).SequenceEqual(after.Where(a => a != id)));
        if (moved is null)
        {
            return stored;
        }

        var order = stored.Where(id => id != moved).ToList();
        var at = after.ToList().IndexOf(moved);
        var place = at > 0 ? order.IndexOf(after[at - 1]) + 1 : order.IndexOf(after[1]);
        order.Insert(Math.Clamp(place, 0, order.Count), moved);
        return order;
    }
}
