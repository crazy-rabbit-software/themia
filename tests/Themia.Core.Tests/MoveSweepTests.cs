using Themia.Core.Geometry;
using Themia.Core.Shell;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-24500] [S-24501] A move and a resize followed pixel by pixel over whole displays, by the path a drag takes (the press's travel in
/// fractions of the screen, <see cref="BlockMove"/>, the painted cell): one cell at a time, every line reached, never back, never another size.
/// </summary>
public sealed class MoveSweepTests
{
    private static readonly double[] Scales = [1, 1.25, 1.5, 1.75, 2];

    /// <summary>The displays people have, the bars at each side and none, one second display beside: the owner's 59-pixel dock among them.</summary>
    public static TheoryData<int, int, int, int, int, int> Displays()
    {
        var all = new TheoryData<int, int, int, int, int, int>();
        foreach (var (w, h) in new[] { (3840, 2160), (2560, 1440), (1920, 1080), (1366, 768) })
        {
            foreach (var (l, t, r, b) in new[] { (0, 0, 0, 0), (0, 0, 0, 48), (0, 48, 0, 0), (62, 0, 0, 0), (0, 0, 62, 0), (0, 59, 0, 72), (0, 0, 59, 59) })
            {
                all.Add(w, h, l, t, r, b);
            }
        }

        return all;
    }

    private static ScreenMetrics Screen(int w, int h, int l, int t, int r, int b, double scale)
    {
        // A second display's own corner: the layout knows nothing of it.
        var display = new DeviceRect(-w, 37, w, h);
        return GridGeometry.DisplayScreen(display, new DeviceRect(display.X + l, display.Y + t, w - l - r, h - t - b), scale);
    }

    [Theory]
    [MemberData(nameof(Displays))]
    public void S24500_a_steady_move_goes_one_cell_at_a_time_over_the_whole_screen(int w, int h, int l, int t, int r, int b)
    {
        foreach (var scale in Scales)
        {
            var screen = Screen(w, h, l, t, r, b, scale);
            var grid = GridGeometry.GridDims(screen);
            foreach (var (cols, rows) in new[] { (2, 2), (7, 5), (24, 21), (31, 38) })
            {
                foreach (var across in new[] { true, false })
                {
                    // One card, and a block of two with a gap: the block's own line is what moves.
                    var one = grid.Frac(new(across ? -cols + 4 : 9, across ? 9 : -rows + 4, cols, rows));
                    var two = one with { X = one.X + grid.X(cols + 1) };
                    var start = cols == 7 ? new[] { one, two } : [one];
                    Sweep(start, across, screen, scale, $"{cols}x{rows} {(across ? "across" : "down")} at {scale}");
                }
            }
        }
    }

    private static void Sweep(FracRect[] start, bool across, ScreenMetrics screen, double scale, string what)
    {
        start = [.. start.Select(s => GridGeometry.Clamp(s, screen))];
        var grid = GridGeometry.GridDims(screen);
        var block = new BlockMove(start, screen);
        var extent = across ? screen.Width : screen.Height;
        var from = GridBoxes.Cells(start[0], grid).Box;
        var last = across ? from.X : from.Y;
        var since = 0;
        var drawn = Array.ConvertAll(start, s => GridGeometry.PaintedCell(s, screen, scale));
        for (var px = 0; px <= extent * scale; px++)
        {
            var travel = px / scale / extent;
            if (!block.Step(across ? travel : 0, across ? 0 : travel))
            {
                since++;
                continue;
            }

            var at = block.At(start[0], block.Landing);
            var (box, whole) = GridBoxes.Cells(at, grid);
            // [S-24503] The very size it had, on whole device pixels.
            var painted = Array.ConvertAll(start, s => block.Painted(s, scale));
            for (var i = 0; i < start.Length; i++)
            {
                Check.True(painted[i].Width == drawn[i].Width && painted[i].Height == drawn[i].Height, $"{what}: {drawn[i]} painted {painted[i]}");
                Check.True(painted[i].X - painted[0].X is var apart && Math.Abs(apart - (drawn[i].X - drawn[0].X)) < 1e-6, $"{what}: they came apart");
            }

            var corner = GridGeometry.PaintedCell(at, screen, scale);
            Check.True(Math.Abs(painted[0].X - corner.X) < 1e-6 && Math.Abs(painted[0].Y - corner.Y) < 1e-6, $"{what}: off its line");
            Check.True(whole && box.W == from.W && box.H == from.H, $"{what}: {box} from {from}");
            var line = across ? box.X : box.Y;
            Check.True(line == last + 1, $"{what}: line {last} to {line} at pixel {px} of {screen.GridArea}");

            // Every line is held for a cell of travel: nothing swallows part of one.
            Check.True(last == (across ? from.X : from.Y) || since + 1 >= Math.Floor(10 * scale), $"{what}: line {last} held for {since + 1} pixels");
            Assert.True(Lattice.Same(block.LandingBounds(), BlockGeometry.Bounds([.. start.Select(s => block.At(s, block.Landing))])), what);
            (last, since) = (line, 0);
        }
    }

    [Theory]
    [MemberData(nameof(Displays))]
    public void S24500_an_arrow_press_moves_one_cell_until_the_last(int w, int h, int l, int t, int r, int b)
    {
        foreach (var scale in Scales)
        {
            var screen = Screen(w, h, l, t, r, b, scale);
            var grid = GridGeometry.GridDims(screen);
            foreach (var direction in Enum.GetValues<NudgeDirection>())
            {
                var at = GridGeometry.Clamp(grid.Frac(new(grid.Cols / 2, grid.Rows / 2, 7, 5)), screen);
                var reach = GridGeometry.Reach(screen, at.W, at.H);
                for (var press = 0; press < grid.Cols + grid.Rows; press++)
                {
                    var next = KeyboardNudge.Move([at], direction, NudgeStep.Cell, screen)[0];
                    var (a, c) = (GridBoxes.Cells(at, grid).Box, GridBoxes.Cells(next, grid).Box);
                    if (a == c)
                    {
                        var end = direction switch { NudgeDirection.Left => at.X - reach.LoX, NudgeDirection.Right => reach.HiX - at.X, NudgeDirection.Up => at.Y - reach.LoY, _ => reach.HiY - at.Y };
                        Check.True(Lattice.Same(end, 0), $"{direction} at {scale}: stuck at {a}");
                        break;
                    }

                    Check.True(Math.Abs(a.X - c.X) + Math.Abs(a.Y - c.Y) == 1 && (a.W, a.H) == (c.W, c.H), $"{direction} at {scale}: {a} to {c}");
                    at = next;
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Displays))]
    public void S24501_a_steady_resize_goes_one_cell_at_a_time_and_the_other_edge_stands_still(int w, int h, int l, int t, int r, int b)
    {
        foreach (var scale in Scales)
        {
            var screen = Screen(w, h, l, t, r, b, scale);
            var grid = GridGeometry.GridDims(screen);
            var start = grid.Frac(new(grid.Cols / 2, grid.Rows / 2, 8, 8));
            foreach (var handle in new[] { ResizeHandle.Left, ResizeHandle.Right, ResizeHandle.Top, ResizeHandle.Bottom, ResizeHandle.BottomRight, ResizeHandle.TopLeft })
            {
                var grows = handle is ResizeHandle.Left or ResizeHandle.Top or ResizeHandle.TopLeft ? -1 : 1;
                var last = GridBoxes.Cells(start, grid).Box;
                var first = last;
                for (var px = 0; px <= Math.Max(screen.Width, screen.Height) * scale / 2; px++)
                {
                    var raw = GridGeometry.Resize(start, handle, grows * px / scale / screen.Width, grows * px / scale / screen.Height, screen);
                    var now = GridBoxes.Cells(GridGeometry.Settle(raw, screen, handle), grid).Box;
                    Check.True(now.W - last.W is 0 or 1 && now.H - last.H is 0 or 1, $"{handle} at {scale}: {last} to {now}");
                    Check.True(grows < 0 ? (now.Right, now.Bottom) == (first.Right, first.Bottom) : (now.X, now.Y) == (first.X, first.Y), $"{handle} at {scale}: {first} came to {now}");
                    last = now;
                }
            }
        }
    }
}
