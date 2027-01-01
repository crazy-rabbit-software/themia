using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>
/// [S-24834] Where each processor's own graph stands: a grid that fills the field, every cell as large as the next, chosen so that the cells are as
/// near twice as wide as high as the field lets them be, and with no hole in the last row where such a grid has room. Pure.
/// </summary>
public static class CoreGrid
{
    /// <summary>The least a history says something in; under it each processor has one bar of its load now.</summary>
    public const double LeastWidth = FamilySpace.S4 + FamilySpace.S2, LeastHeight = FamilySpace.S3;

    private const double Gap = FamilySpace.S2;

    /// <summary>[S-24902] The most a row of loads leaves free at a side before the loads stand in more rows.</summary>
    private const double Aside = FamilySpace.S1;

    /// <summary>A cell a processor, row by row, on the pixels of <paramref name="scale"/>; empty where <paramref name="count"/> graphs have no room.</summary>
    public static IReadOnlyList<GraphBox> Of(int count, double width, double height, double scale = 1)
    {
        var (wide, high) = (Pixels(width, scale), Pixels(height, scale));
        return Columns(count, wide, high, scale) is > 0 and var columns
            ? [.. Cells(count, columns, wide, high, (Whole(Gap, scale) + wide) / columns - Whole(Gap, scale), scale).Select(c => new GraphBox(c.X / scale, c.Y / scale, c.Width / scale, c.Height / scale))]
            : [];
    }

    /// <summary>
    /// [S-24902] The same for histories of bars, in pixels: each cell exactly as wide as <c>Slots</c> bars of one width with one gap between them. Of the
    /// numbers of bars <paramref name="slots"/> offers for the most there is room for, the one that leaves the least over.
    /// </summary>
    internal static (IReadOnlyList<GraphBox> Cells, int Slots) Bars(int count, double width, double height, double scale, int pitch, int gap, Func<int, int> slots)
    {
        var (wide, high) = (Pixels(width, scale), Pixels(height, scale));
        var columns = Columns(count, wide, high, scale);
        if (columns == 0)
        {
            return ([], 0);
        }

        var apart = Whole(Gap, scale);
        var cell = ((wide + apart) / columns) - apart;
        var most = Math.Max(1, (cell + gap) / pitch);
        var (best, size, least) = (0, 0, double.MaxValue);
        for (var tried = most; tried >= Math.Max(1, most / 2); tried--)
        {
            var held = Math.Max(1, slots(tried));
            var taken = (((cell + gap) / held) * held) - gap;
            if (taken <= 0)
            {
                continue;
            }

            // What is over widens the gaps between the cells, and what those cannot share stands at the sides; fewer bars say less.
            var over = wide - (columns * (taken + apart)) + apart;
            var cost = (columns == 1 ? over : (2 * (over / (columns - 1))) + (over % (columns - 1))) + (apart * (1 - ((double)held / most)));
            if (cost < least)
            {
                (best, size, least) = (held, taken, cost);
            }
        }

        return (Cells(count, columns, wide, high, size, scale), best);
    }

    /// <summary>
    /// [S-22610] [S-24902] A bar's place a processor, in pixels: all of one width with one gap between them, what is over shared by the two sides; in as
    /// few rows as leave no more than <see cref="Aside"/> there, or the least.
    /// </summary>
    internal static IReadOnlyList<GraphBox> Loads(int count, double width, double height, double scale)
    {
        var (wide, high, apart) = (Pixels(width, scale), Pixels(height, scale), Whole(Gap, scale));
        var (rows, least) = (1, double.MaxValue);
        for (var tried = 1; tried <= count && (tried == 1 || ((high + apart) / tried) - apart >= LeastHeight * scale); tried++)
        {
            if (count % tried == 0 && Load(count / tried, wide, scale) is var (pitch, gap) && (wide - (pitch * (count / tried)) + gap) / 2 is var side && side < least)
            {
                (rows, least) = (tried, side);
                if (side <= Aside * scale)
                {
                    break;
                }
            }
        }

        var columns = count / rows;
        var (step, between) = Load(columns, wide, scale);
        var tall = ((high + apart) / rows) - apart;
        var from = Math.Floor((wide - (step * columns) + between) / 2);
        var top = high - (rows * (tall + apart)) + apart;
        return [.. Enumerable.Range(0, count).Select(i => new GraphBox(from + (i % columns * step), top + (i / columns * (tall + apart)), step - between, tall))];
    }

    /// <summary>From one load to the next, and the gap in it; more loads than pixels touch, none left out.</summary>
    private static (double Pitch, int Gap) Load(int count, int wide, double scale)
    {
        var each = wide / scale / count;
        var gap = each >= MeterBars.Pitch ? Whole(MeterBars.Gap, scale) : each >= FamilyShape.Track ? Whole(FamilyShape.Hairline, scale) : 0;
        return wide < count ? ((double)wide / count, 0) : ((wide + gap) / count, gap);
    }

    /// <summary>A length in pixels, a part of one rounded; never none.</summary>
    internal static int Whole(double length, double scale) => Math.Max(1, (int)Math.Round(length * scale));

    /// <summary>The whole pixels a field has.</summary>
    private static int Pixels(double length, double scale) => Math.Max(0, (int)Math.Floor((length * scale) + 0.001));

    /// <summary>How many cells stand beside each other; 0: they have no room.</summary>
    private static int Columns(int count, int width, int height, double scale)
    {
        var apart = Whole(Gap, scale);
        var (best, score) = (0, 0.0);
        var (even, evenScore) = (0, 0.0);
        for (var columns = 1; columns <= count; columns++)
        {
            var rows = Rows(count, columns);
            var (wide, high) = (((width + apart) / columns) - apart, ((height + apart) / rows) - apart);
            if (wide < LeastWidth * scale || high < LeastHeight * scale)
            {
                continue;
            }

            // A row that is not full wastes what its empty cells take.
            var fits = Math.Min(wide / 2.0, high) * count / (columns * rows);
            if (fits > score)
            {
                (best, score) = (columns, fits);
            }

            if (columns * rows == count && fits > evenScore)
            {
                (even, evenScore) = (columns, fits);
            }
        }

        // A full grid, unless its cells are far worse shaped.
        return evenScore > score * 0.6 ? even : best;
    }

    /// <summary>[S-24902] Cells of one size with one gap between columns and one between rows, in pixels: what is over across is at both sides, what is over down at the top, so all stand on the field's foot.</summary>
    private static GraphBox[] Cells(int count, int columns, int width, int height, int wide, double scale)
    {
        var apart = Whole(Gap, scale);
        var rows = Rows(count, columns);
        var high = ((height + apart) / rows) - apart;
        var over = width - (columns * (wide + apart)) + apart;
        var across = columns == 1 ? apart : apart + (over / (columns - 1));
        var left = (columns == 1 ? over : over % (columns - 1)) / 2;
        var top = height - (rows * (high + apart)) + apart;
        return [.. Enumerable.Range(0, count).Select(i => new GraphBox(left + (i % columns * (wide + across)), top + (i / columns * (high + apart)), wide, high))];
    }

    private static int Rows(int count, int columns) => (count + columns - 1) / columns;
}
