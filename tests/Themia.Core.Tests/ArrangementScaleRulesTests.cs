using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Xunit;
using static Themia.Core.Tests.ArrangementScaleTests;

namespace Themia.Core.Tests;

/// <summary>[S-20905] The icons in their columns, [S-20906] equal cards side by side, on the screens a second review was made on.</summary>
public sealed class ArrangementScaleRulesTests
{
    /// <summary>The design's 2560 x 1440 over a taskbar, shown on: each with its taskbar.</summary>
    private static readonly (int W, int H, int Bar)[] Others =
    [
        (3840, 2160, 48), (3440, 1440, 48), (2560, 1440, 0), (2560, 1440, 96), (2560, 1080, 48), (1920, 1200, 48), (1920, 1080, 48), (1536, 864, 48),
        (1366, 768, 48), (1280, 720, 48), (1080, 1920, 48), (1024, 768, 48), (800, 600, 48), (640, 480, 48), (480, 320, 48),
    ];

    /// <summary>Icons as Windows lays them, 15 to a column, one cell from the corner; <paramref name="without"/>: the places left empty.</summary>
    private static List<ScaleItem> Columns(int count, params int[] without)
        => [.. Enumerable.Range(0, count + without.Length).Where(i => !without.Contains(i)).Select(i => Icon(1 + (8 * (i / 15)), 1 + (9 * (i % 15))))];

    [Theory]
    [InlineData(1920, 1080, 48, 11)]
    [InlineData(1536, 864, 48, 9)]
    [InlineData(2560, 1440, 96, 14)]
    public void S20905_a_column_that_does_not_fit_goes_on_in_order_as_one_run_beside_it(int w, int h, int bar, int most)
    {
        // Seen: 45 icons in three full columns came as a staircase beside them, in the order 13 14 / 12 28 29 / 26 27 43 / 11 41 42 44.
        var boxes = ArrangementScale.Boxes(Columns(45), Screen(2560, 1440), Screen(w, h, bar));
        for (var i = 0; i < 45; i++)
        {
            var (column, row) = (i / 15, i % 15);
            var expected = new CellBox(1 + (8 * ((2 * column) + (row / most))), boxes[column * 15].Y + (9 * (row % most)), 8, 9);
            Check.True(expected == boxes[i], $"icon {i}: {boxes[i]}, expected {expected}");
        }
    }

    [Fact]
    public void S20905_a_hole_in_a_column_stays_while_the_column_fits_and_closes_only_as_far_as_needed()
    {
        // Seen: the icons under one empty place slid up to the others though the column had room.
        var items = Columns(7, 3);
        foreach (var (w, h, bar) in Others.Where(o => o.H >= 860))
        {
            Same([.. items.Select(i => i.Box)], ArrangementScale.Boxes(items, Screen(2560, 1440), Screen(w, h, bar)), $"{w}x{h}+{bar}");
        }

        // 1,10,19 and 100,109: on 103 rows the last at the foot, the one over it against it, the hole kept above.
        List<ScaleItem> two = [Icon(1, 1), Icon(1, 10), Icon(1, 19), Icon(1, 100), Icon(1, 109)];
        Assert.Equal([1, 10, 19, 85, 94], ArrangementScale.Boxes(two, Screen(2560, 1440), Screen(1920, 1080)).Select(b => b.Y));
    }

    [Fact]
    public void S20905_where_a_column_fits_an_icon_taken_out_or_put_back_moves_no_other()
    {
        var random = new Random(20905);
        for (var run = 0; run < 300; run++)
        {
            var items = Columns(random.Next(2, 9));
            items.AddRange(Enumerable.Range(0, random.Next(0, 6)).Select(i => Icon(247, 1 + (9 * i))));
            items.AddRange(Enumerable.Range(0, 6).Select(i => Card(20 + (36 * i), random.Next(60), random.Next(12, 34), random.Next(10, 70))));
            foreach (var (w, h, bar) in Others.Where(o => o is { H: >= 860, W: >= 1000 }))
            {
                var with = ArrangementScale.Boxes(items, Screen(2560, 1440), Screen(w, h, bar));
                var gone = random.Next(items.Count(i => i.Icon));
                var without = ArrangementScale.Boxes([.. items.Where((_, i) => i != gone)], Screen(2560, 1440), Screen(w, h, bar));
                var others = with.Where((_, i) => i != gone).ToList();
                for (var i = 0; i < others.Count; i++)
                {
                    Check.True(i >= items.Count(x => x.Icon) - 1 || others[i] == without[i], $"run {run} {w}x{h}+{bar}: without icon {gone} another went from {others[i]} to {without[i]}");
                }
            }
        }
    }

    [Fact]
    public void S20905_the_order_down_a_column_never_changes()
    {
        var random = new Random(209050);
        for (var run = 0; run < 400; run++)
        {
            var items = Columns(random.Next(4, 46), [.. Enumerable.Range(0, random.Next(4)).Select(_ => random.Next(45)).Distinct()]);
            items.AddRange(Enumerable.Range(0, 5).Select(i => Card(36 + (44 * i), random.Next(60), random.Next(12, 40), random.Next(10, 70))));
            foreach (var (w, h, bar) in Others.Where(o => o is { H: >= 700, W: >= 1200 }))
            {
                var boxes = ArrangementScale.Boxes(items, Screen(2560, 1440), Screen(w, h, bar));
                foreach (var column in Enumerable.Range(0, items.Count).Where(i => items[i].Icon).GroupBy(i => items[i].Box.X))
                {
                    var order = column.OrderBy(i => boxes[i].X).ThenBy(i => boxes[i].Y).ToList();
                    Check.True(order.SequenceEqual(column.OrderBy(i => items[i].Box.Y)), $"run {run} {w}x{h}+{bar}: {string.Join(" ", column.Select(i => boxes[i]))}");
                }
            }
        }
    }

    [Fact]
    public void S20906_two_equal_cards_side_by_side_differ_only_where_they_cannot_be_equal()
    {
        var random = new Random(20906);
        var (seen, unequal) = (0, new SortedDictionary<string, int>(StringComparer.Ordinal));
        string? first = null;
        for (var run = 0; run < 200; run++)
        {
            var from = Screen(2560, 1440);
            var items = Desk(random, from);
            foreach (var (w, h, bar) in Others)
            {
                var to = Screen(w, h, bar);
                var boxes = ArrangementScale.Boxes(items, from, to);
                for (var i = 0; i < items.Count; i++)
                {
                    for (var j = 0; j < items.Count; j++)
                    {
                        var (a, b) = (items[i].Box, items[j].Box);
                        if (i == j || items[i].Icon || items[j].Icon || (a.W, a.H) != (b.W, b.H) || b.X - a.Right is < 0 or > 4 && b.Y - a.Bottom is < 0 or > 4
                            || (a.X != b.X && a.Y != b.Y))
                        {
                            continue;
                        }

                        seen++;
                        if ((boxes[i].W, boxes[i].H) != (boxes[j].W, boxes[j].H))
                        {
                            unequal[$"{w}x{h}+{bar}"] = unequal.GetValueOrDefault($"{w}x{h}+{bar}") + 1;
                            first ??= $"run {run} {w}x{h}+{bar}: {a} and {b} came to {boxes[i]} and {boxes[j]} of {string.Join("; ", items.Select((x, n) => $"{(x.Icon ? "icon " : "")}{x.Box.X},{x.Box.Y} {x.Box.W}x{x.Box.H}->{boxes[n].X},{boxes[n].Y} {boxes[n].W}x{boxes[n].H}"))}";
                        }
                    }
                }
            }
        }

        // On the smallest, where nearly everything is at its least, now and then an order of three others stands against it.
        Check.True(unequal.Keys.All(k => k.StartsWith("480", StringComparison.Ordinal) || k.StartsWith("640", StringComparison.Ordinal) || k.StartsWith("800", StringComparison.Ordinal)) && unequal.Values.Sum() * 1000 <= seen, $"{string.Join(", ", unequal)} of {seen}; {first}");
    }

    /// <summary>A desk as people lay one: icon columns or none, cards in rows and columns none to two cells apart, many of one size, some flush with an edge.</summary>
    private static List<ScaleItem> Desk(Random random, ScaleScreen on)
    {
        var items = random.Next(3) switch { 0 => Columns(10), 1 => Columns(random.Next(20, 46)), _ => [] };
        var icons = items.Count;
        for (var tries = 0; items.Count < icons + 8 && tries < 400; tries++)
        {
            var (w, h) = (random.Next(10, 36), random.Next(6, 28));
            CellBox box;
            if (items.Count > icons && random.Next(5) > 0)
            {
                var by = items[random.Next(icons, items.Count)].Box;
                var gap = random.Next(3);
                (w, h) = random.Next(2) == 0 ? (by.W, by.H) : (w, h);
                box = random.Next(2) == 0 ? new CellBox(by.Right + gap, by.Y, w, h) : new CellBox(by.X, by.Bottom + gap, w, h);
            }
            else
            {
                box = random.Next(4) switch
                {
                    0 => new CellBox(on.Area.Cols - w, random.Next(on.Area.Rows - h), w, h),
                    1 => new CellBox(random.Next(on.Area.Cols - w), on.Area.Rows - h, w, h),
                    2 => new CellBox(random.Next(on.Area.Cols - w), 0, w, h),
                    _ => new CellBox(random.Next(on.Area.Cols), random.Next(on.Area.Rows), w, h),
                };
            }

            if (box.X >= 0 && box.Y >= 0 && box.Right <= on.Area.Cols && box.Bottom <= on.Area.Rows && !items.Exists(i => i.Box.Overlaps(box)))
            {
                items.Add(new ScaleItem(box, 2, 2));
            }
        }

        return items;
    }
}
