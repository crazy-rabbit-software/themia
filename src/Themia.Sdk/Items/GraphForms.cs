using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Items;

/// <summary>[S-20740] How an item and its graph stand in their card.</summary>
public enum GraphForm
{
    /// <summary>The item on top, the plot under it to the card's foot.</summary>
    Under,

    /// <summary>The item at the start, the plot beside it to the card's end: a card too low or too flat for a plot under it.</summary>
    Beside,

    /// <summary>The item over the whole card, the plot faint behind it.</summary>
    Behind,

    /// <summary>The item alone: no plot could be read as one.</summary>
    Alone,
}

/// <summary>[S-20740] A box in the card, DIPs from its top left corner.</summary>
public readonly record struct GraphBox(double X, double Y, double Width, double Height);

/// <summary>[S-20740] Where the item and its plot stand; the item takes its own form in its box (<see cref="RowForms"/>).</summary>
public readonly record struct GraphFit(GraphForm Form, GraphBox Item, GraphBox Plot);

/// <summary>
/// [S-20740] The forms of an item with its graph. A graph has no scale, so the card's room goes to it: a larger card shows a larger
/// plot. A card with no room for a plot shows the item as it stands alone. The room a plot needs is said once here.
/// [S-20743] The item is the graph's head: its height is the box's alone, whatever the kind writes, so two readings in boxes of one size
/// have heads of one size; it grows to twice its natural size and no further. A card taller than wide stands it up, every other one
/// keeps it a row. Pure.
/// </summary>
public static class GraphForms
{
    /// <summary>The least height a plot is read at under or behind an item: a line's rise and fall, columns of different heights.</summary>
    public const double PlotLeast = 22;

    /// <summary>The least width a plot beside an item is worth its room at.</summary>
    public const double PlotLeastWide = 80;

    /// <summary>The least width of a plot behind an item in a small card.</summary>
    public const double BehindLeastWide = 40;

    /// <summary>The least height of the item over its plot: every part of a row is still legible in it, so a plot costs the item no part.</summary>
    public const double ItemLeast = 48;

    /// <summary>The least card with a plot under its item.</summary>
    public const double UnderLeast = ItemLeast + PlotLeast;

    /// <summary>A card this many times as wide as it is tall stands its plot beside the item.</summary>
    public const double Flat = 4;

    /// <summary>[S-20743] A card this many times as tall as it is wide stands its item up over the plot under it.</summary>
    public const double Upright = 1.6;

    /// <summary>[S-20743] The most the item grows over its plot: a head, never a headline.</summary>
    public const double ItemMost = 2;

    /// <summary>[S-20743] What a grown item takes of the card's height at most.</summary>
    public const double ItemShare = 0.35;

    /// <summary>The height of a row's parts at the natural size, and its lead's side.</summary>
    private const double RowLine = 36;

    /// <summary>[S-20743] The row at its widest: the lead, the most of a name that is not cut, and a wide value. The head grows once this fits.</summary>
    public const double RowWidest = RowLine + FamilySpace.GlyphGap + RowForms.NameMost + FamilySpace.ColumnGap + ValueWidest;

    /// <summary>[S-20743] A lone item stood up, whole (its lead, value, bar, name and second line), and the width its texts keep.</summary>
    public const double StackLine = 138, StackWidest = 144;

    private const double ValueWidest = 98;

    /// <summary>Where <paramref name="item"/> and its graph <paramref name="at"/> stand in a card of <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static GraphFit Fit(RowParts item, ItemGraphAt at, double width, double height)
    {
        var card = new GraphBox(0, 0, width, height);
        if (at == ItemGraphAt.Behind)
        {
            // On the smallest cards a line behind the figure is noise; a strip or a column has room for it past the figure.
            var room = (height >= PlotLeast && width >= BehindLeastWide) || height >= UnderLeast || width >= BesideLeast(item);
            return room
                ? new GraphFit(GraphForm.Behind, new GraphBox(0, 0, width, Math.Min(height, Whole(Head(item, width, height, height, 0)))), card)
                : new GraphFit(GraphForm.Alone, card, default);
        }

        var tall = height >= UnderLeast;
        if (width >= BesideLeast(item) && (!tall || width >= Flat * height))
        {
            return Beside(item, width, height);
        }

        if (!tall)
        {
            // No taller than the item is in the first card with a plot, where it would say more: the plot costs it no part then.
            var kept = height > ItemLeast && Says(item, width, height) > Says(item, width, ItemLeast) ? new GraphBox(0, Down((height - ItemLeast) / 2), width, ItemLeast) : card;
            return new GraphFit(GraphForm.Alone, kept, default);
        }

        var over = Whole(Tall(item, width, Head(item, width, height, Math.Max(ItemLeast, Down(height / 2)), PlotLeast)));
        // Rounded up it may not take the plot's least.
        over = Math.Min(over, Down(height - PlotLeast));
        return new GraphFit(GraphForm.Under, new GraphBox(0, 0, width, over), new GraphBox(0, over, width, height - over));
    }

    /// <summary>What an item beside its plot takes of a wide card at most.</summary>
    private const double BesideShare = 0.6;

    /// <summary>What a name asks for beside a plot: a longer one is cut there, so the plot keeps its share of the card.</summary>
    private const double NameBeside = RowForms.NameMost - Cell;

    /// <summary>The width from which a plot stands beside <paramref name="item"/>: its row whole at the natural size, a long name as far as <see cref="NameBeside"/>, and the least plot.</summary>
    public static double BesideLeast(RowParts item)
        => (RowForms.Need(item with { Title = Math.Min(item.Title, NameBeside), Subtitle = Math.Min(item.Subtitle, NameBeside) }, RowForm.Full)?.Width ?? 0)
            + (2 * FamilySpace.Inset) + PlotLeastWide;

    /// <summary>[S-20743] How far a row grows in a card of that size, 1 to <see cref="ItemMost"/>: the box's word alone.</summary>
    public static double RowScale(double width, double height)
        => Math.Clamp(Math.Min(Across(width), ((height * ItemShare) - (2 * FamilySpace.Inset)) / RowLine), 1, ItemMost);

    private static double Across(double width) => (width - (2 * FamilySpace.Inset)) / RowWidest;

    /// <summary>A row's box at <paramref name="scale"/>, its insets kept, in whole DIPs.</summary>
    private static double RowHeight(double scale) => Math.Floor((RowLine * scale) + (2 * FamilySpace.Inset));

    /// <summary>
    /// The height the item has at the card's top: a row's, or in an upright card a stood up item's, at most <paramref name="most"/> and clear of the least <paramref name="plot"/> under it. A
    /// card a little too narrow for a row that says as much stands it up too, so a wider or taller card never says less.
    /// </summary>
    private static double Head(RowParts item, double width, double height, double most, double plot)
    {
        var row = Math.Min(RowHeight(RowScale(width, height)), Math.Max(ItemLeast, height - plot));
        row = Math.Min(row, height);
        var stood = Math.Floor(Math.Min(most, (StackLine * Math.Clamp((width - (2 * FamilySpace.Inset)) / StackWidest, 1, ItemMost)) + (2 * FamilySpace.Inset)));
        stood = stood > row ? Best(item, width, Down(stood)) : stood;
        return stood > row && (height >= Upright * width || Says(item, width, stood) > Says(item, width, row)) ? stood : row;
    }

    /// <summary>
    /// The height up to <paramref name="most"/> at which an item stood up says most. A little more height may draw its value larger in place of a part
    /// (<see cref="RowForms"/>, [S-20613]): over a plot the part stays.
    /// </summary>
    private static double Best(RowParts item, double width, double most)
    {
        var said = Says(item, width, most);
        for (var less = most - Pixels; said < WholeDetail && less >= ItemLeast; less -= Pixels)
        {
            if (Says(item, width, less) > said)
            {
                return less;
            }
        }

        return most;
    }

    private static int Says(RowParts item, double width, double height)
        => RowForms.Fit(item, width, height).Need.Detail;

    /// <summary>The row at the start, in the card's middle, and the plot from where it ends: about half the card, never less than its whole row.</summary>
    private static GraphFit Beside(RowParts item, double width, double height)
    {
        var half = Math.Max(width / 2, BesideLeast(item) - PlotLeastWide);
        var scale = Math.Clamp(Math.Max(RowScale(width, height), Across(half)), 1, ItemMost);
        var tall = Math.Min(height, Whole(RowHeight(Math.Min(scale, Math.Max(1, (height - (2 * FamilySpace.Inset)) / RowLine)))));
        var most = Math.Min(width - PlotLeastWide, Math.Max(half, (RowWidest * scale) + (2 * FamilySpace.Inset)));
        most = Math.Min(most, Down(Math.Max(width * BesideShare, BesideLeast(item) - PlotLeastWide)));
        var wide = Whole(Wide(item, most, tall));
        return new GraphFit(GraphForm.Beside, new GraphBox(0, Down((height - tall) / 2), wide, tall), new GraphBox(wide, 0, width - wide, height));
    }

    /// <summary>What an item stood up fills of <paramref name="most"/>: what its width leaves over is the plot's. A row keeps its box.</summary>
    private static double Tall(RowParts item, double width, double most)
    {
        var fit = RowForms.Fit(item, width, most);
        if (fit.Across)
        {
            return most;
        }

        var used = Math.Ceiling((fit.Need.Height * fit.Scale) + (2 * fit.Inset.Y));
        return used < most && RowForms.Fit(item, width, used).Form == fit.Form ? used : most;
    }

    /// <summary>What a form that leaves nothing out says (<see cref="FormNeed.Detail"/>).</summary>
    private const int WholeDetail = 14;

    /// <summary>The width the item fills of <paramref name="most"/>, in whole cells: what its height leaves over is the plot's.</summary>
    private static double Wide(RowParts item, double most, double height)
    {
        var fit = RowForms.Fit(item, most, height);
        var used = (fit.Need.Width * fit.Scale) + (2 * fit.Inset.X);
        used = Math.Ceiling(used / Cell) * Cell;
        for (; used < most; used += Cell)
        {
            // A row grows with its card's width too ([S-20613]): no narrower than keeps its size.
            var narrow = RowForms.Fit(item, used, height);
            if (narrow.Form == fit.Form && narrow.Scale >= fit.Scale - 0.001)
            {
                return used;
            }
        }

        return most;
    }

    /// <summary>Whole cells, so a digit more in its second line does not move the plot's edge.</summary>
    private const double Cell = 12;

    /// <summary>
    /// [S-20743] The item's box in steps of 4 DIPs: whole device pixels at every screen scale of Windows (125, 150, 175 %). An item
    /// fitted to a box the layout rounds takes a new scale at each pass and never settles.
    /// </summary>
    private const double Pixels = FamilySpace.S1;

    private static double Down(double length) => Math.Floor((length + LayoutMath.Tolerance) / Pixels) * Pixels;

    private static double Whole(double length) => Math.Ceiling((length - LayoutMath.Tolerance) / Pixels) * Pixels;
}
