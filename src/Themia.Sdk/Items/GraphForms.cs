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
/// plot, and the item over it grows by its own forms on a smaller share. A card with no room for a plot shows the item as it stands
/// alone. The room a plot needs is said once here. Pure.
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

    /// <summary>What the item takes at most of the height a card has over its natural one.</summary>
    public const double ItemShare = 0.25;

    /// <summary>Where <paramref name="item"/> and its graph <paramref name="at"/> stand in a card of <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static GraphFit Fit(RowParts item, ItemGraphAt at, double width, double height)
    {
        var card = new GraphBox(0, 0, width, height);
        if (at == ItemGraphAt.Behind)
        {
            // On the smallest cards a line behind the figure is noise; a strip or a column has room for it past the figure.
            var room = (height >= PlotLeast && width >= BehindLeastWide) || height >= UnderLeast || width >= BesideLeast(item);
            return room ? new GraphFit(GraphForm.Behind, card, card) : new GraphFit(GraphForm.Alone, card, default);
        }

        var tall = height >= UnderLeast;
        if (width >= BesideLeast(item) && (!tall || width >= Flat * height))
        {
            // At most half the card, never less than its whole row: a plot that comes in takes no part of the item away.
            var beside = Wide(item, Math.Max(width / 2, BesideLeast(item) - PlotLeastWide), height);
            return new GraphFit(GraphForm.Beside, new GraphBox(0, 0, beside, height), new GraphBox(beside, 0, width - beside, height));
        }

        if (!tall)
        {
            return new GraphFit(GraphForm.Alone, card, default);
        }

        var over = Tall(item, width, Most(item, height));
        return new GraphFit(GraphForm.Under, new GraphBox(0, 0, width, over), new GraphBox(0, over, width, height - over));
    }

    /// <summary>The width from which a plot stands beside <paramref name="item"/>: the whole row at its natural size, its name cut to its start, and the least plot.</summary>
    public static double BesideLeast(RowParts item)
    {
        var row = RowForms.Need(item, RowForm.Full);
        var least = row is not { } need ? 0 : need.Cut > 0 ? Math.Min(need.Cut, need.Width) : need.Width;
        return least + (2 * FamilySpace.Inset) + PlotLeastWide;
    }

    /// <summary>The most height the item takes over its plot: half a small card, its natural in a new one, then its share of what the card has more.</summary>
    private static double Most(RowParts item, double height)
    {
        var row = item.Line + (2 * FamilySpace.Inset);
        var natural = row + ItemGraphs.UnderNatural;
        return height > natural ? row + ((height - natural) * ItemShare) : Math.Min(row, Math.Max(ItemLeast, height / 2));
    }

    /// <summary>The height the item fills of <paramref name="most"/>: what its width leaves over is the plot's.</summary>
    private static double Tall(RowParts item, double width, double most)
    {
        var fit = RowForms.Fit(item, width, most);
        var used = Math.Ceiling((RowForms.Need(item, fit.Form) is { } need ? need.Height * fit.Scale : most) + (2 * fit.Inset.Y));
        return used < most && RowForms.Fit(item, width, used).Form == fit.Form ? used : most;
    }

    /// <summary>The width the item fills of <paramref name="most"/>, in whole cells: what its height leaves over is the plot's.</summary>
    private static double Wide(RowParts item, double most, double height)
    {
        var fit = RowForms.Fit(item, most, height);
        var used = (RowForms.Need(item, fit.Form) is { } need ? need.Width * fit.Scale : most) + (2 * fit.Inset.X);
        used = Math.Ceiling(used / Cell) * Cell;
        return used < most && RowForms.Fit(item, used, height).Form == fit.Form ? used : most;
    }

    /// <summary>Whole cells, so a digit more in its second line does not move the plot's edge.</summary>
    private const double Cell = 10;
}
