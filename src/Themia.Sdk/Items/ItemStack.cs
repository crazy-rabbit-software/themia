using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Items;

/// <summary>
/// [S-21615] A heading over an item of a list (a day, an app): the item starts a group. It is no item: the keys pass over it and nothing lights.
/// </summary>
/// <param name="Text">Its words ("Tomorrow", "Outlook").</param>
/// <param name="Unit">What stands behind them, quieter ("Thu, Dec 24"); empty for none.</param>
/// <param name="End">What stands at its right ("3 events · 1h 15m", "4"); empty for none.</param>
/// <param name="Current">The group the widget has chosen (today): in the primary colour.</param>
public sealed record ItemHeading(string Text, string Unit = "", string End = "", bool Current = false)
{
    /// <summary>[S-21615] What leads its words where its items all have the one lead (an app's icon): 16 at the card's inset, and the items then carry none; null for none.</summary>
    public ItemLead? Lead { get; init; }

    /// <summary>The unit as it is drawn behind the words, its gap before it.</summary>
    public string Behind => Unit.Length == 0 ? string.Empty : "  " + Unit;

    /// <summary>
    /// [S-21615] What of it stands in <paramref name="room"/> beside its words, whole or not at all: first the end goes, then the unit (a date is never cut);
    /// the words alone may end in an ellipsis. Its lead leaves under 160, as an item's does; its room is counted at every width, so nothing goes where it comes.
    /// </summary>
    public (bool Lead, bool Unit, bool End) Says(double room, ItemMeasure measure)
    {
        var lead = Lead is not null && room >= ItemRows.Slim - (2 * FamilySpace.Inset);
        room -= Lead is null ? 0 : FamilyShape.Icon + FamilySpace.GlyphGap;
        var words = measure.Wide(Text, FamilyType.BodyStrong) + (Unit.Length == 0 ? 0 : measure.Wide(Behind, FamilyType.Caption));
        return (lead, Unit.Length > 0 && words <= room, End.Length > 0 && words + FamilySpace.ColumnGap + measure.Wide(End, FamilyType.Caption) <= room);
    }
}

/// <summary>[S-21615] What a line of a list is.</summary>
public enum ItemStackKind
{
    /// <summary>One item, or one a column.</summary>
    Items,

    /// <summary>The heading over the line's item (<see cref="Item.Heading"/>).</summary>
    Heading,

    /// <summary>The quiet line under the line's item (<see cref="Item.After"/>: "45m free").</summary>
    Quiet,

    /// <summary>[S-23341] The line of now over the line's item (<see cref="Item.Now"/>).</summary>
    Now,
}

/// <summary>[S-21615] A line: what it is, the first item it is of, and how many items stand on it (0 but for <see cref="ItemStackKind.Items"/>).</summary>
public readonly record struct ItemStackLine(ItemStackKind Kind, int Index, int Count);

/// <summary>[S-21615] Where a heading or a quiet line stands, and the item it is of.</summary>
public readonly record struct ItemLinePlace(ItemStackKind Kind, int Index, double Y, double Height);

/// <summary>
/// [S-21615] The lines of a list whose items stand under headings or have quiet lines between them: the items at the list's one height, a heading 30, a quiet
/// line 20, touching, each on whole device pixels. A turn of the wheel is one line. Every list that groups (days, apps) is laid by it. Pure.
/// </summary>
public sealed class ItemStack
{
    /// <summary>[S-21615] The natural heights of a heading and of a quiet line, before the grid: 30 and 20 on it.</summary>
    public const double HeadingTall = FamilyShape.Row1, QuietTall = FamilySpace.HeaderLine;

    private readonly List<ItemStackLine> _lines = [];
    private readonly List<double> _starts = [];
    private readonly double _gap, _raster;

    /// <param name="items">The list's items: their headings and quiet lines are read of them.</param>
    /// <param name="columns">How many items stand side by side; a heading or a quiet line breaks the line.</param>
    /// <param name="pitch">An item's height.</param>
    /// <param name="heading">A heading's and a control row's.</param>
    /// <param name="gap">The room between two lines where items stand apart.</param>
    public ItemStack(IReadOnlyList<Item> items, int columns, double pitch, double heading, double quiet, double gap, double raster)
    {
        ArgumentNullException.ThrowIfNull(items);
        (_gap, _raster) = (gap, raster);
        var at = 0.0;
        void Add(ItemStackLine line, double tall)
        {
            _lines.Add(line);
            _starts.Add(at);
            at += tall + gap;
        }

        for (var i = 0; i < items.Count;)
        {
            if (items[i].Heading is not null)
            {
                Add(new ItemStackLine(ItemStackKind.Heading, i, 0), heading);
            }

            if (items[i].Now.Length > 0)
            {
                Add(new ItemStackLine(ItemStackKind.Now, i, 0), quiet);
            }

            var count = 1;
            while (!items[i].Control && count < Math.Max(1, columns) && i + count < items.Count && items[i + count] is { Heading: null, Control: false, Now.Length: 0 } && items[i + count - 1].After.Length == 0)
            {
                count++;
            }

            Add(new ItemStackLine(ItemStackKind.Items, i, count), items[i].Control ? heading : pitch);
            i += count;
            if (items[i - 1].After.Length > 0)
            {
                Add(new ItemStackLine(ItemStackKind.Quiet, i - 1, 0), quiet);
            }
        }

        _starts.Add(at);
    }

    /// <summary>Whether <paramref name="items"/> have a heading, a quiet line or a control row at all; without, a list is laid by its one pitch.</summary>
    public static bool Needed(IReadOnlyList<Item> items) => items.Any(i => i.Heading is not null || i.After.Length > 0 || i.Now.Length > 0 || i.Control);

    public IReadOnlyList<ItemStackLine> Lines => _lines;

    /// <summary>Line <paramref name="line"/>'s top with line <paramref name="first"/> at the list's start.</summary>
    public double Top(int line, int first = 0) => ItemSize.OnPixels(_starts[line] - _starts[first], _raster);

    /// <summary>Its foot, without the gap after it.</summary>
    public double Foot(int line, int first = 0) => ItemSize.OnPixels(_starts[line + 1] - _gap - _starts[first], _raster);

    /// <summary>The furthest first line in <paramref name="viewport"/>: the one that stands the last line whole at the foot (0: they all show).</summary>
    public int LastFirst(double viewport) => _lines.Count == 0 ? 0 : FirstFor(_lines.Count - 1, viewport);

    /// <summary>The least first line with which line <paramref name="line"/> stands whole in <paramref name="viewport"/>.</summary>
    public int FirstFor(int line, double viewport)
    {
        var first = 0;
        while (first < line && Foot(line, first) > viewport + LayoutMath.Tolerance)
        {
            first++;
        }

        return first;
    }

    /// <summary>The line item <paramref name="index"/> stands on.</summary>
    public int LineOf(int index) => Math.Max(0, _lines.FindIndex(l => l.Kind == ItemStackKind.Items && index >= l.Index && index < l.Index + l.Count));

    /// <summary>
    /// The first line that shows item <paramref name="index"/> from the top: its heading, or the line of now over it ([S-23341]), where it has one; the line of
    /// now only where the item stands whole under it in <paramref name="viewport"/>.
    /// </summary>
    public int TopOf(int index, double viewport = double.PositiveInfinity)
    {
        var line = LineOf(index);
        var top = line;
        while (top > 0 && _lines[top - 1] is { Kind: ItemStackKind.Heading or ItemStackKind.Now } over && over.Index == _lines[line].Index
            && (over.Kind == ItemStackKind.Heading || Foot(line, top - 1) <= viewport + LayoutMath.Tolerance))
        {
            top--;
        }

        return top;
    }

    /// <summary>The first line that brings item <paramref name="index"/> into <paramref name="viewport"/> with the least scroll from <paramref name="first"/>.</summary>
    public int Reveal(int index, int first, double viewport)
    {
        var top = TopOf(index);
        return top < first ? top : Math.Max(first, FirstFor(LineOf(index), viewport));
    }

    /// <summary>The item over or under <paramref name="index"/> (<paramref name="by"/> lines of items on), in its column or the line's last.</summary>
    public int Beside(int index, int by)
    {
        var at = LineOf(index);
        var column = index - _lines[at].Index;
        for (var line = at + Math.Sign(by); line >= 0 && line < _lines.Count; line += Math.Sign(by))
        {
            if (_lines[line].Kind == ItemStackKind.Items)
            {
                at = line;
                by -= Math.Sign(by);
                if (by == 0)
                {
                    break;
                }
            }
        }

        return _lines[at].Index + Math.Min(column, _lines[at].Count - 1);
    }
}
