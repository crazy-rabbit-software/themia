using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;
using static Themia.Modules.Tests.ScaledArrangementsTests;

namespace Themia.Modules.Tests;

/// <summary>[S-24502] Cards dragged over a display that shows its view otherwise than it was made: a taskbar or a dock more.</summary>
public sealed class ScaledMoveSweepTests
{
    private static readonly ScreenMetrics Bare = new(2560, 1440);

    private static ScreenMetrics Of(int cols, int rows, int areaCols, int areaRows)
        => new(cols * 10, rows * 10) { Allowed = new FracRect(0, 0, areaCols / (double)cols, areaRows / (double)rows) };

    [Theory]
    [InlineData(256, 139)] // 4K at 150 %: the view made with no taskbar, now one
    [InlineData(252, 139)] // and the owner's dock at a side
    [InlineData(256, 135)]
    public void S24502_with_a_taskbar_or_a_dock_more_a_card_stands_where_it_is_let_go_and_nothing_else_moves(int cols, int rows)
    {
        // Seen: the calendar 28 rows tall came 27 and 28 by turns while it was dragged, and went two cells at once.
        var there = Of(256, 144, cols, rows);
        var random = new Random(24502);
        for (var run = 0; run < 25; run++)
        {
            var world = new World(ScaledArrangementsDropTests.Desk(random, Bare, 4 + random.Next(16), random.Next(12), hung: false), there);
            var id = world.On(0).Widgets.First(w => !w.Id.StartsWith("icon", StringComparison.Ordinal)).Id;
            for (var step = 0; step < 4; step++)
            {
                var before = Boxes(world.On(0));
                var was = before[id];

                // Drawn in the pointer's cell: nothing is worked out for it.
                var to = was with { X = random.Next(Math.Max(1, cols - was.W)), Y = random.Next(Math.Max(1, rows - was.H)) };
                Assert.Null(world.Scaled.Settle(world.View, world.Surfaces[0], new Dictionary<string, FracRect>(StringComparer.Ordinal) { [id] = there.Frac(to) }));

                world.Change(on => on.Find(id)!.Rect = there.Frac(to));
                before[id] = to;
                Assert.Equal(before, Boxes(world.On(0)));

                // The next start shows the same.
                Assert.Equal(before, Boxes(new World(world.View, there).On(0)));
                Assert.Equal(to == was ? world.View.Design.Area : new GridSpace(cols, rows), world.View.Design.Area);
            }
        }
    }

    [Fact]
    public void S24502_a_taskbar_that_comes_and_goes_between_edits_makes_nothing_drift()
    {
        var random = new Random(24503);
        for (var run = 0; run < 25; run++)
        {
            var docked = Of(256, 144, 252, 139);
            var world = new World(ScaledArrangementsDropTests.Desk(random, Bare, 8, 0, hung: false), docked);
            world.Change(on => on.Find("card-0")!.Rect = on.Grid.Frac(new CellBox(3, 3, 20, 20)));
            var stood = Boxes(world.On(0));
            for (var turn = 0; turn < 6; turn++)
            {
                // A start without them, an edit there, a start with them.
                var bare = new World(world.View, Bare);
                bare.Change(on => on.Find("card-0")!.Rect = on.Find("card-0")!.Rect with { X = on.Grid.X(5 + turn) });
                world = new World(world.View, docked);
                world.Change(on => on.Find("card-0")!.Rect = on.Grid.Frac(stood["card-0"]));
            }

            var now = Boxes(world.On(0));
            Assert.All(stood, s => Check.True(new[] { now[s.Key].X - s.Value.X, now[s.Key].Y - s.Value.Y, now[s.Key].Right - s.Value.Right, now[s.Key].Bottom - s.Value.Bottom }.Max(Math.Abs) <= 1, $"run {run}: {s.Key} {s.Value} came to {now[s.Key]}"));
        }
    }
}

file static class Screens
{
    public static FracRect Frac(this ScreenMetrics screen, CellBox box) => GridGeometry.GridDims(screen).Frac(box);
}
