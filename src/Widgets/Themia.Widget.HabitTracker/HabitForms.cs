using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Core.Habits;

/// <summary>[S-22681] What a habit's row says at its end.</summary>
public enum HabitRowEnd
{
    None,
    Week,
    Run,
}

/// <summary>[S-22681] The last seven periods at a row's end.</summary>
public static class HabitWeek
{
    public const int Days = 7;

    /// <summary>A square, and from one to the next.</summary>
    public const double Side = 10, Pitch = 13;

    public const double Width = ((Days - 1) * Pitch) + Side;
}

/// <summary>[S-22682] The large checks in a card, from its top left corner. Pure.</summary>
/// <param name="Cells">Each habit's cell, as wide and high as it takes the pointer.</param>
/// <param name="Side">A check's.</param>
/// <param name="Named">The name stands under it.</param>
public sealed record HabitCheckPlan(IReadOnlyList<GraphBox> Cells, double Side, bool Named)
{
    /// <summary>The part of a cell a check takes, its neighbours' distance the rest.</summary>
    private const double Part = 0.72, Alone = 0.9;

    /// <summary>[S-22684] Between two checks with names: a name never touches the next one's, nor the check under it.</summary>
    public const double Across = FamilySpace.S2, Down = FamilySpace.S4;

    /// <summary>The least a cell with a name is wide.</summary>
    private const double NamedFrom = 48;

    /// <summary>
    /// <paramref name="count"/> checks over a card <paramref name="width"/> by <paramref name="height"/>, on as many lines as make them largest. Each at least a
    /// row's check: with less room there are fewer.
    /// </summary>
    public static HabitCheckPlan Of(double width, double height, int count)
    {
        var inset = Math.Min(width < CardForms.Of(100) ? FamilySpace.S2 : FamilySpace.Inset, Math.Max(0, (height - FamilyShape.Icon) / 2));
        var (wide, high) = (Math.Max(1, width - (2 * inset)), Math.Max(1, height - (2 * inset)));
        for (var shown = count; shown > 0; shown--)
        {
            var best = (Side: 0.0, Lines: 1, Named: false);
            for (var lines = 1; lines <= shown; lines++)
            {
                var columns = Math.Ceiling((double)shown / lines);
                var (across, down) = (wide / columns, high / lines);
                var name = Math.Ceiling(FamilyType.Caption.LineHeight) + FamilySpace.S1;
                var (apart, under) = (Each(wide, columns, Across), Each(high, lines, Down));
                var named = apart >= CardForms.Of(NamedFrom) && under - name >= FamilyShape.Icon;
                var side = Math.Floor(named ? Math.Min(apart * Part, under - name) : Math.Min(across * Part, lines == 1 ? down : down * Alone));
                if (side > best.Side)
                {
                    best = (side, lines, named);
                }
            }

            if (best.Side >= FamilyShape.Icon || shown == 1)
            {
                var columns = (int)Math.Ceiling((double)shown / best.Lines);
                var (gap, gapDown) = best.Named ? (Across, Down) : (0.0, 0.0);
                var (cell, line) = (Each(wide, columns, gap), Each(high, best.Lines, gapDown));

                // A last line with fewer begins under the first check (WR-210).
                return new([.. Enumerable.Range(0, shown).Select(i => new GraphBox(inset + (i % columns * (cell + gap)), inset + (i / columns * (line + gapDown)), cell, line))], best.Side, best.Named);
            }
        }

        return new([], 0, false);
    }

    /// <summary>One of <paramref name="count"/> along <paramref name="room"/>, <paramref name="gap"/> between two.</summary>
    private static double Each(double room, double count, double gap) => Math.Max(1, (room - ((count - 1) * gap)) / count);

    /// <summary>A name in <paramref name="room"/>: whole, else its first word.</summary>
    public static string Short(string name, double room, Func<string, double> wide)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(wide);
        return wide(name) <= room ? name : name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? name;
    }
}

/// <summary>[S-22681] The list in the room under the title bar: whether "Add a habit" stands under the rows, whether every habit does.</summary>
/// <param name="All">Every habit stands whole: they are in the user's order, else the open ones come first.</param>
public readonly record struct HabitListPlan(bool Add, bool All)
{
    /// <summary>[S-20015] The habits a new card stands.</summary>
    public const int Natural = 5;

    /// <summary>[S-22682] The least card with rows; a smaller one has the large checks.</summary>
    public const double LeastWidth = 100, LeastHeight = 56;

    /// <summary>[S-22681] From this card's width on a row has its week or its run.</summary>
    public const double EndFrom = 240;

    /// <summary>A habit's height.</summary>
    public static double Row => ItemLayout.RowNatural(ItemDensity.Compact);

    /// <summary>Whether a card has rows.</summary>
    public static bool Lists(double width, double height) => width >= CardForms.Of(LeastWidth) && height + LayoutMath.Tolerance >= CardForms.Of(LeastHeight);

    /// <summary>What a row <paramref name="width"/> wide says at its end.</summary>
    public static HabitRowEnd End(HabitRowEnd wanted, double width) => width >= CardForms.Of(EndFrom) ? wanted : HabitRowEnd.None;

    /// <summary>
    /// <paramref name="room"/>: the height under the title bar; <paramref name="row"/>: a habit's. The add row never takes a habit's place; in a list longer
    /// than its card it stands once five habits and half of the next do.
    /// </summary>
    public static HabitListPlan Of(double room, int count, double row, bool writable)
    {
        var add = CardForms.Row;
        var adds = writable && room - add + LayoutMath.Tolerance >= Math.Min(Math.Max(1, count), Natural + 0.5) * row;
        return new(adds, count * row <= room - (adds ? add : 0) + LayoutMath.Tolerance);
    }

    /// <summary>[S-20015] A new card: five habits and the add row, each in whole cells.</summary>
    public static WidgetSizing Sizing() => WidgetSizing.Of(300, (Natural * ItemSize.Optimal(Row, ItemGrid.Default())) + 30);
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
