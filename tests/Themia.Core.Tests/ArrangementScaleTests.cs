using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-20891] [S-20892] [S-20893] [S-20894] An arrangement made on one screen put on another's grid (<see cref="ArrangementScale"/>):
/// whole cells inside the screen, what met still meets, room stays room, sizes stay at least the least, the same screen is
/// the same boxes and growing and shrinking back changes nothing. By hand, and over a seeded sweep of arrangements and screens.
/// </summary>
public sealed partial class ArrangementScaleTests
{
    /// <summary>Screens in DIPs, a taskbar of 48 at the foot of each: from a small tablet to a 4K at 100 %, wide and upright.</summary>
    private static readonly (int W, int H)[] Sizes =
    [
        (1280, 720), (1366, 768), (1440, 900), (1536, 864), (1600, 900), (1707, 960), (1920, 1080), (1920, 1200), (2048, 1152),
        (2560, 1080), (2560, 1440), (2560, 1600), (3072, 1728), (3440, 1440), (3840, 2160), (5120, 1440), (1080, 1920), (1440, 2560),
    ];

    private static ScaleScreen Screen(int w, int h, int bar = 48)
        => ScaleScreen.Of(new ScreenMetrics(w, h) { Allowed = new FracRect(0, 0, 1, (h - bar) / (double)h) });

    private static ScaleScreen At(Random random) => Sizes[random.Next(Sizes.Length)] is var (w, h) ? Screen(w, h) : default;

    private static ScaleItem Card(int x, int y, int w, int h, int least = 2) => new(new CellBox(x, y, w, h), least, least);

    private static ScaleItem Icon(int x, int y) => new(new CellBox(x, y, 8, 9), 8, 9) { Icon = true };

    /// <summary>A random desktop: a column of icons, a grid of cards with one gap, loose cards, a fence.</summary>
    private static List<ScaleItem> Random(Random random, ScaleScreen on)
    {
        var items = new List<ScaleItem>();
        var (cols, rows) = (on.Area.Cols, on.Area.Rows);
        var left = 0;
        if (random.Next(2) == 0)
        {
            var count = random.Next(1, Math.Max(2, Math.Min(6, rows / 9)));
            var at = random.Next(3);
            items.AddRange(Enumerable.Range(0, count).Select(i => Icon(at, i * 9)));
            left = at + 8 + random.Next(4);
        }

        bool Free(CellBox box) => box.X >= 0 && box.Y >= 0 && box.Right <= cols && box.Bottom <= rows && !items.Exists(i => i.Box.Overlaps(box));

        // A block of cards: columns of one width and rows of one height, one gap (none: a panel), some spanning two.
        var (gap, w, h) = (random.Next(3), random.Next(10, 26), random.Next(8, 22));
        var (x0, y0) = (left + random.Next(8), random.Next(8));
        for (var r = 0; r < random.Next(1, 4); r++)
        {
            for (var c = 0; c < random.Next(1, 5); c++)
            {
                var span = random.Next(4) == 0 ? 2 : 1;
                var box = new CellBox(x0 + (c * (w + gap)), y0 + (r * (h + gap)), (span * w) + ((span - 1) * gap), h);
                if (Free(box))
                {
                    items.Add(new ScaleItem(box, 2, 2));
                }
            }
        }

        for (var n = random.Next(1, 5); n > 0; n--)
        {
            var box = new CellBox(left + random.Next(Math.Max(1, cols - left)), random.Next(rows), random.Next(6, 40), random.Next(6, 30));
            box = random.Next(3) == 0 ? box with { X = cols - box.W } : box;
            box = random.Next(3) == 0 ? box with { Y = rows - box.H } : box;
            if (Free(box))
            {
                items.Add(new ScaleItem(box, 2, 2));
            }
        }

        return items;
    }

    private static void Same(IReadOnlyList<CellBox> expected, IReadOnlyList<CellBox> actual, string what)
    {
        for (var i = 0; i < expected.Count; i++)
        {
            Assert.True(expected[i] == actual[i], $"{what}: item {i} {expected[i]} came back {actual[i]}");
        }
    }

    /// <summary>[S-20891] [S-20892] What a scaled arrangement keeps of the one it was made from, for one the screen has the cells for.</summary>
    private static void Kept(IReadOnlyList<ScaleItem> items, IReadOnlyList<CellBox> boxes, ScaleScreen from, ScaleScreen to, string what)
    {
        for (var i = 0; i < items.Count; i++)
        {
            var (was, now) = (items[i].Box, boxes[i]);
            Assert.True(now.X >= 0 && now.Y >= 0 && now.Right <= to.Area.Cols && now.Bottom <= to.Area.Rows, $"{what}: item {i} {was} left the screen: {now}");
            Assert.True(now.W >= Math.Min(was.W, items[i].LeastW) && now.H >= Math.Min(was.H, items[i].LeastH), $"{what}: item {i} {was} under its least: {now}");
            if (items[i].Icon)
            {
                Assert.True((was.W, was.H) == (now.W, now.H), $"{what}: icon {i} changed its size");
                continue;
            }

            Assert.True(was.X != 0 || now.X == 0, $"{what}: item {i} left the left edge");
            Assert.True(was.Right != from.Area.Cols || now.Right == to.Area.Cols, $"{what}: item {i} left the right edge");
            Assert.True(was.Bottom != from.Area.Rows || from.Grid.Rows == to.Grid.Rows || now.Bottom == to.Area.Rows, $"{what}: item {i} left the foot");
        }

        for (var i = 0; i < items.Count; i++)
        {
            for (var j = 0; j < items.Count; j++)
            {
                if (i == j)
                {
                    continue;
                }

                var (a, b, c, d) = (items[i].Box, items[j].Box, boxes[i], boxes[j]);
                Assert.True(a.Overlaps(b) || !c.Overlaps(d), $"{what}: {i} {a} and {j} {b} came to overlap: {c} {d}");
                if (items[i].Icon || items[j].Icon)
                {
                    continue;
                }

                Assert.True(a.X != b.X || c.X == d.X, $"{what}: {i} and {j} no longer share their left line");
                Assert.True(a.Right != b.X || c.Right == d.X, $"{what}: {i} and {j} no longer meet across: {a} {b} -> {c} {d}");
                Assert.True(a.Bottom != b.Y || c.Bottom == d.Y, $"{what}: {i} and {j} no longer meet down: {a} {b} -> {c} {d}");
                var (acrossRows, acrossCols) = (a.Y < b.Bottom && b.Y < a.Bottom, a.X < b.Right && b.X < a.Right);
                Assert.True(!(acrossRows && b.X > a.Right) || d.X > c.Right, $"{what}: the room between {i} and {j} is gone across: {a} {b} -> {c} {d}");
                Assert.True(!(acrossCols && b.Y > a.Bottom) || d.Y > c.Bottom, $"{what}: the room between {i} and {j} is gone down: {a} {b} -> {c} {d}");
            }
        }
    }

    [Fact]
    public void S20891_an_arrangement_is_scaled_onto_the_lines_of_another_screen()
    {
        var (from, to) = (Screen(2560, 1440, 0), Screen(1280, 720, 0));
        var boxes = ArrangementScale.Boxes([Card(0, 0, 64, 36), Card(64, 0, 64, 36), Card(192, 72, 64, 72)], from, to);
        Same([new CellBox(0, 0, 32, 18), new CellBox(32, 0, 32, 18), new CellBox(96, 36, 32, 36)], boxes, "halved");
    }

    [Fact]
    public void S20891_a_screen_of_the_same_grid_shows_the_boxes_as_they_are()
    {
        var on = Screen(1920, 1080);
        var items = new[] { Card(3, 5, 1, 1), Card(-4, 99, 30, 30), Icon(0, 0) };
        Same([.. items.Select(i => i.Box)], ArrangementScale.Boxes(items, on, on), "the same screen");
    }

    [Fact]
    public void S20892_a_taskbar_on_a_screen_of_the_same_grid_brings_in_what_stood_there()
    {
        // Seen: made on 2560 x 1440 without a taskbar, a card at the foot stayed under one on 3440 x 1440.
        var items = new[] { Card(10, 132, 40, 12), Card(10, 20, 40, 30), Card(200, 60, 56, 20) };
        foreach (var (w, h) in new[] { (2560, 1440), (3440, 1440) })
        {
            var boxes = ArrangementScale.Boxes(items, Screen(2560, 1440, 0), Screen(w, h));
            Assert.Equal(139, boxes[0].Bottom);
            Assert.True(w != 2560 || (boxes[0].X, boxes[0].W, boxes[2].Right) == (10, 40, 256));
        }
    }

    [Fact]
    public void S20892_a_foot_flush_on_the_taskbar_stays_flush_on_the_other_screens()
    {
        var (from, to) = (Screen(2560, 1440), Screen(1536, 864));
        var box = Assert.Single(ArrangementScale.Boxes([Card(200, 119, 56, 20)], from, to));
        Assert.Equal((to.Area.Cols, to.Area.Rows), (box.Right, box.Bottom));
    }

    [Fact]
    public void S20892_equal_gaps_and_equal_sizes_stay_equal()
    {
        // Five cards of 25 with gaps of 2 on 192 columns, on 256 and on 153 (1536 DIPs): plain rounding gives gaps of 1 and 2.
        var items = Enumerable.Range(0, 5).Select(i => Card(10 + (i * 27), 10, 25, 20)).ToList();
        foreach (var to in new[] { Screen(2560, 1440), Screen(1536, 864) })
        {
            var boxes = ArrangementScale.Boxes(items, Screen(1920, 1080), to);
            Assert.Single(boxes.Select(b => b.W).Distinct());
            Assert.Single(boxes.Zip(boxes.Skip(1), (a, b) => b.X - a.Right).Distinct());
        }
    }

    [Fact]
    public void S20892_a_gap_that_would_round_away_stays_a_cell()
    {
        var boxes = ArrangementScale.Boxes([Card(20, 20, 40, 40), Card(61, 20, 40, 40)], Screen(3840, 2160), Screen(1280, 720));
        Assert.Equal(boxes[0].Right + 1, boxes[1].X);
    }

    [Fact]
    public void S20892_two_that_met_on_a_cell_of_edge_still_meet_and_not_at_a_corner()
    {
        // Seen, and 30 like it in 3,000 random desks of cards: two that shared a cell of edge ended corner to corner. Many small cards alone show it.
        var random = new Random(2089);
        for (var run = 0; run < 600; run++)
        {
            var (from, to) = (At(random), At(random));
            var items = new List<ScaleItem>();
            for (var n = 0; n < 60; n++)
            {
                var (w, h) = (random.Next(4, 22), random.Next(4, 20));
                var box = items.Count > 0 && random.Next(3) > 0 && items[random.Next(items.Count)].Box is var by
                    ? random.Next(2) == 0 ? new CellBox(by.Right, by.Y + random.Next(1 - h, by.H), w, h) : new CellBox(by.X + random.Next(1 - w, by.W), by.Bottom, w, h)
                    : new CellBox(random.Next(from.Area.Cols - w), random.Next(from.Area.Rows - h), w, h);
                if (box.X >= 0 && box.Y >= 0 && box.Right <= from.Area.Cols && box.Bottom <= from.Area.Rows && !items.Exists(i => i.Box.Overlaps(box)))
                {
                    items.Add(new ScaleItem(box, 2, 2));
                }
            }

            var boxes = ArrangementScale.Boxes(items, from, to);
            for (var i = 0; i < items.Count; i++)
            {
                for (var j = 0; j < items.Count; j++)
                {
                    var (a, b, p, q) = (items[i].Box, items[j].Box, boxes[i], boxes[j]);
                    Assert.True(a.Right != b.X || Math.Min(a.Bottom, b.Bottom) <= Math.Max(a.Y, b.Y) || (p.Right == q.X && Math.Min(p.Bottom, q.Bottom) > Math.Max(p.Y, q.Y)), $"run {run}: {a} | {b} came to {p} | {q}");
                    Assert.True(a.Bottom != b.Y || Math.Min(a.Right, b.Right) <= Math.Max(a.X, b.X) || (p.Bottom == q.Y && Math.Min(p.Right, q.Right) > Math.Max(p.X, q.X)), $"run {run}: {a} / {b} came to {p} / {q}");
                }
            }
        }
    }

    [Fact]
    public void S20892_two_equal_cards_beside_columns_of_icons_stay_equal_where_there_is_room()
    {
        // Seen: 15 and 21 cells wide on 1366 x 768, with room free at the right.
        ScaleItem[] items =
        [
            .. Enumerable.Range(0, 18).Select(i => Icon(1 + (8 * (i / 9)), 1 + (9 * (i % 9)))),
            Card(18, 1, 40, 30), Card(59, 1, 40, 30), Card(18, 32, 40, 30),
        ];
        foreach (var (w, h) in new[] { (1920, 1080), (1536, 864), (1366, 768), (1280, 720) })
        {
            var boxes = ArrangementScale.Boxes(items, Screen(2560, 1440), Screen(w, h));
            Assert.True(boxes[18].W == boxes[19].W, $"{w} x {h}: {boxes[18].W} and {boxes[19].W} wide");
        }
    }

    [Fact]
    public void S20891_a_rolled_up_head_keeps_its_height()
    {
        var open = Card(20, 10, 40, 31);
        var rolled = new ScaleItem(new CellBox(100, 10, 40, 4), 2, 2) { KeepsHeight = true };
        foreach (var to in Sizes.Select(s => Screen(s.W, s.H)))
        {
            var boxes = ArrangementScale.Boxes([open, rolled], Screen(2560, 1440), to);
            Assert.Equal(4, boxes[1].H);
        }
    }

    [Fact]
    public void S20891_icons_keep_their_size_and_their_column_and_cards_make_room()
    {
        List<ScaleItem> items = [.. Enumerable.Range(0, 5).Select(i => Icon(0, i * 9)), Card(10, 0, 60, 60)];
        var boxes = ArrangementScale.Boxes(items, Screen(2560, 1440), Screen(1280, 720));
        Same([.. Enumerable.Range(0, 5).Select(i => new CellBox(0, i * 9, 8, 9))], [.. boxes.Take(5)], "the column");
        Assert.True(boxes[5].X >= 8, $"the card stands on the icons: {boxes[5]}");
    }

    [Fact]
    public void S6608_a_widget_hung_over_an_edge_hangs_over_it_there_and_stays_in_reach()
    {
        foreach (var to in Sizes.Select(s => Screen(s.W, s.H)))
        {
            var boxes = ArrangementScale.Boxes([Card(-10, 20, 14, 20), Card(252, 60, 30, 20)], Screen(2560, 1440), to);
            Assert.True(boxes[0] is { X: < 0, Right: >= 4 }, $"left: {boxes[0]}");
            Assert.True(boxes[1].Right > to.Area.Cols && boxes[1].X <= to.Area.Cols - 4, $"right: {boxes[1]} of {to.Area.Cols}");
        }
    }

    [Fact]
    public void S20894_a_screen_too_small_for_every_least_size_keeps_the_sizes_and_the_screen()
    {
        var from = Screen(2560, 1440);
        var to = Screen(320, 240);
        List<ScaleItem> items = [.. Enumerable.Range(0, 60).Select(i => Card((i % 10) * 25, (i / 10) * 23, 24, 22, 12))];
        var boxes = ArrangementScale.Boxes(items, from, to);
        Assert.All(boxes, b => Assert.True(b.W >= 12 && b.H >= 12 && b.X >= 0 && b.Y >= 0 && b.Right <= to.Area.Cols && b.Bottom <= to.Area.Rows, $"{b}"));
    }

    [Fact]
    public void S20891_S20892_a_sweep_of_arrangements_and_screens_keeps_what_they_were()
    {
        var random = new Random(20891);
        for (var n = 0; n < 1500; n++)
        {
            var (fw, fh) = Sizes[random.Next(Sizes.Length)];
            var (tw, th) = Sizes[random.Next(Sizes.Length)];
            var (from, to) = (Screen(fw, fh), Screen(tw, th, random.Next(2) * 48));
            var items = Random(random, from);
            Kept(items, ArrangementScale.Boxes(items, from, to), from, to, $"#{n} {fw}x{fh} -> {tw}x{th}");
        }
    }

    [Fact]
    public void S20893_growing_and_shrinking_back_is_the_same_arrangement_but_for_a_cell_now_and_then()
    {
        // Equal neighbours stay equal first ([S-20906]), so a few come back a cell off.
        var random = new Random(20893);
        var off = new List<string>();
        for (var n = 0; n < 1500; n++)
        {
            var (fw, fh) = Sizes[random.Next(Sizes.Length)];
            var larger = Sizes.Where(s => s.W >= fw && s.H >= fh).ToList();
            var (tw, th) = larger[random.Next(larger.Count)];
            var (from, to) = (Screen(fw, fh), Screen(tw, th));
            var items = Random(random, from);
            var there = ArrangementScale.Boxes(items, from, to);
            var back = ArrangementScale.Boxes([.. items.Select((item, i) => item with { Box = there[i] })], to, from);
            var most = items.Select((item, i) => new[] { item.Box.X - back[i].X, item.Box.Y - back[i].Y, item.Box.Right - back[i].Right, item.Box.Bottom - back[i].Bottom }.Max(Math.Abs)).Max();
            if (most == 0)
            {
                continue;
            }

            off.Add($"{most} cells #{n} {fw}x{fh} -> {tw}x{th} and back ({string.Join("; ", items.Select((item, i) => $"{(item.Icon ? "icon " : "")}{item.Box.X},{item.Box.Y} {item.Box.W}x{item.Box.H} -> {there[i].X},{there[i].Y} {there[i].W}x{there[i].H}"))})");
        }

        Assert.True(off.Count <= 0.02 * 1500 && off.TrueForAll(o => o.StartsWith("1 ", StringComparison.Ordinal)), $"{off.Count} of 1500: {string.Join(" | ", off.OrderDescending().Take(3))}");
    }
}
