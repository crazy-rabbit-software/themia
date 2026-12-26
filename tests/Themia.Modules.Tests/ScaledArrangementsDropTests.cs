using System.Text.Json;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;
using static Themia.Modules.Tests.ScaledArrangementsTests;

namespace Themia.Modules.Tests;

/// <summary>[S-20907] [S-20908] Where a drop on a smaller display lands, on desks as people lay them: the second review's four displays and gestures, counted.</summary>
public sealed class ScaledArrangementsDropTests
{
    /// <summary>What one kind of drop came to: how far off the edited widget stands, and how far the icons nobody touched and whose cells it did not land on went.</summary>
    internal sealed class Tally
    {
        private readonly SortedDictionary<int, int> _cells = [];

        public void Add(int cells) => _cells[cells] = _cells.GetValueOrDefault(cells) + 1;

        public double Within(int most) => _cells.Count == 0 ? 1 : _cells.Where(c => c.Key <= most).Sum(c => c.Value) / (double)_cells.Values.Sum();

        public override string ToString() => $"{Within(1):0.0%} of {_cells.Values.Sum()} within a cell ({string.Join(" ", _cells.Select(c => $"{c.Key}:{c.Value}"))})";
    }

    /// <summary>A desk as people lay one: columns of icons at the left, cards none to two cells apart, some flush with an edge, two hung over one where <paramref name="hung"/>.</summary>
    internal static ViewState Desk(Random random, ScreenMetrics screen, int cards, int icons, bool hung)
    {
        var made = ScaleScreen.Of(screen);
        var (grid, cols, rows) = (made.Grid, made.Area.Cols, made.Area.Rows);
        var view = ViewState.Create("Desk", grid, made.Area);
        var taken = new List<CellBox>();
        var column = Math.Max(1, (rows - 1) / 9);
        for (var i = 0; i < icons; i++)
        {
            var at = new CellBox(1 + (8 * (i / column)), 1 + (9 * (i % column)), 8, 9);
            taken.Add(at);
            view.Add(Icon($"{i}", grid, at.X, at.Y, screen));
        }

        var over = hung ? 2 : 0;
        for (var tries = 0; taken.Count < icons + cards && tries < 6000; tries++)
        {
            var (w, h) = cards <= 40 ? (random.Next(10, 36), random.Next(6, 28)) : (random.Next(6, 17), random.Next(4, 11));
            CellBox box;
            if (over > 0)
            {
                box = random.Next(4) switch
                {
                    0 => new CellBox(-w / 2, random.Next(rows - h), w, h),
                    1 => new CellBox(cols - (w / 2), random.Next(rows - h), w, h),
                    2 => new CellBox(random.Next(cols - w), -h / 2, w, h),
                    _ => new CellBox(random.Next(cols - w), rows - (h / 2), w, h),
                };
            }
            else if (taken.Count > icons && random.Next(5) > 0)
            {
                var by = taken[random.Next(icons, taken.Count)];
                var gap = random.Next(3);
                (w, h) = random.Next(2) == 0 ? (by.W, by.H) : (w, h);
                box = random.Next(2) == 0 ? new CellBox(by.Right + gap, by.Y, w, h) : new CellBox(by.X, by.Bottom + gap, w, h);
            }
            else
            {
                box = random.Next(4) switch
                {
                    0 => new CellBox(cols - w, random.Next(rows - h), w, h),
                    1 => new CellBox(random.Next(cols - w), rows - h, w, h),
                    2 => new CellBox(random.Next(cols - w), 0, w, h),
                    _ => new CellBox(random.Next(cols), random.Next(rows), w, h),
                };
            }

            if (taken.Exists(t => t.Overlaps(box)) || (over == 0 && (box.X < 0 || box.Y < 0 || box.Right > cols || box.Bottom > rows)))
            {
                continue;
            }

            over = Math.Max(0, over - 1);
            view.Add(Card(random.Next(4) switch { 0 => Notes, 1 => new WidgetId("header"), _ => Clock }, $"card-{taken.Count}", grid, box));
            taken.Add(box);
        }

        return view;
    }

    /// <summary><paramref name="runs"/> desks, one card of each dropped by <paramref name="gesture"/> on <paramref name="there"/>.</summary>
    internal static (Tally Drop, Tally Icons, Tally Main) Drops(int seed, int runs, ScreenMetrics there, int cards, int icons, bool hung, Func<Random, CellBox, GridSpace, CellBox?> gesture)
    {
        var random = new Random(seed);
        var (drop, still, main) = (new Tally(), new Tally(), new Tally());
        var area = ScaleScreen.Of(there).Area;
        for (var run = 0; run < runs; run++)
        {
            var world = new World(Desk(random, Qhd, cards, icons, hung), there, Qhd);
            var (stored, before) = (Boxes(world.View.Design), Boxes(world.On(0)));
            var movable = before.Where(b => !b.Key.StartsWith("icon", StringComparison.Ordinal) && gesture(new Random(run), b.Value, area) is not null).Select(b => b.Key).ToList();
            if (movable.Count == 0)
            {
                continue;
            }

            var id = movable[random.Next(movable.Count)];
            var dropped = ArrangementScale.Reached(gesture(new Random(run), before[id], area)!.Value, icon: false, ScaleScreen.Of(there));
            world.Change(on => on.Find(id)!.Rect = on.Grid.Frac(dropped));
            var now = Boxes(world.On(0));

            drop.Add(Missed(now[id], dropped, stored[id], ScaleScreen.Of(Qhd), ScaleScreen.Of(there)));
            foreach (var icon in before.Where(b => b.Key.StartsWith("icon", StringComparison.Ordinal) && !before.Any(o => o.Key.StartsWith("icon", StringComparison.Ordinal) && o.Value.Overlaps(dropped))))
            {
                still.Add(Cells(now[icon.Key], icon.Value));
            }

            foreach (var (other, box) in Boxes(world.View.Design).Where(b => b.Key != id))
            {
                main.Add(Cells(box, stored[other]));
            }
        }

        return (drop, still, main);

        static int Cells(CellBox a, CellBox b) => new[] { a.X - b.X, a.Y - b.Y, a.Right - b.Right, a.Bottom - b.Bottom }.Max(Math.Abs);
    }

    /// <summary>How many cells a drop is missed by: it is to stand where it was let go with one side of each axis, and as large as it was there, or, squeezed there before, up to what its own size makes it.</summary>
    internal static int Missed(CellBox now, CellBox dropped, CellBox stored, ScaleScreen made, ScaleScreen there)
    {
        return Math.Max(Axis(now.X, now.W, dropped.X, dropped.W, stored.W, made.Area.Cols, there.Area.Cols), Axis(now.Y, now.H, dropped.Y, dropped.H, stored.H, made.Area.Rows, there.Area.Rows));

        static int Axis(int at, int size, int to, int was, int stored, int design, int area)
        {
            var own = stored * area / (double)design;
            var side = size == was || at + size < area ? Math.Abs(at - to) : Math.Min(Math.Abs(at - to), Math.Abs(at + size - Math.Max(to + was, area)));
            return Math.Max(side, Math.Max((int)Math.Min(was, own) - size, size - (int)Math.Ceiling(Math.Max(was, own))));
        }
    }

    [Theory]
    [InlineData(1536, 864, 0)]
    [InlineData(1366, 768, 10)]
    public void S20909_an_arrow_press_moves_the_shown_box_or_the_card_is_at_the_edge(int width, int height, int icons)
    {
        // Seen: on 1536x864 every few presses the card stayed, its place in the design showing on the same cell.
        var random = new Random(20909);
        var there = Screen(width, height);
        for (var run = 0; run < 150; run++)
        {
            var world = new World(Desk(random, Qhd, 8, icons, hung: false), there, Qhd);
            var cards = world.On(0).Widgets.Where(w => !w.Id.StartsWith("icon", StringComparison.Ordinal)).ToList();
            var card = cards[random.Next(cards.Count)];
            var direction = (NudgeDirection)random.Next(4);
            for (var press = 0; press < 4; press++)
            {
                IReadOnlyList<FracRect> now = [card.Rect];
                var asked = KeyboardNudge.Until(now, now, from => KeyboardNudge.Move(from, direction, NudgeStep.Cell, there), Shown);
                world.Change(on => on.Find(card.Id)!.Rect = asked[0]);
                Assert.True(world.On(0).Find(card.Id)!.Rect != now[0] || KeyboardNudge.Move(asked, direction, NudgeStep.Cell, there)[0] == asked[0],
                    $"run {run}.{press}: {card.Id} stayed at {Cells(card, world.On(0).Grid)}, pressed {direction}");
            }

            IReadOnlyList<FracRect> Shown(IReadOnlyList<FracRect> at)
            {
                var places = world.Scaled.Settle(world.View, world.Surfaces[0], new Dictionary<string, FracRect>(StringComparer.Ordinal) { [card.Id] = at[0] });
                places!.Search.Finish();
                return [places.Place(card.Id) ?? at[0]];
            }
        }
    }

    [Fact]
    public void S20906_the_ready_made_views_equal_neighbours_are_equal_on_every_display()
    {
        // Seen: two like cards of Home came three cells wider than one another on 1366x768.
        foreach (var (w, h, bar) in new[]
        {
            (3840, 2160, 48), (3440, 1440, 48), (2560, 1440, 48), (2560, 1440, 0), (2560, 1080, 48), (1920, 1200, 48), (1920, 1080, 48), (1536, 864, 48),
            (1366, 768, 48), (1280, 720, 48), (1080, 1920, 48), (1024, 768, 48), (800, 600, 48), (640, 480, 48), (480, 320, 48),
        })
        {
            foreach (var view in AppState.CreateDefault().Views)
            {
                var world = new World(view, new ScreenMetrics(w, h) { Allowed = new FracRect(0, 0, 1, (h - bar) / (double)h) });
                var (made, shown) = (Boxes(view.Design), Boxes(world.On(0)));
                foreach (var (a, one) in made)
                {
                    foreach (var (b, other) in made.Where(m => m.Key != a && (m.Value.W, m.Value.H) == (one.W, one.H)
                        && ((m.Value.Y == one.Y && m.Value.X - one.Right is >= 0 and <= 4) || (m.Value.X == one.X && m.Value.Y - one.Bottom is >= 0 and <= 4))))
                    {
                        Check.True((shown[a].W, shown[a].H) == (shown[b].W, shown[b].H), $"{view.Name} on {w}x{h}+{bar}: {a} {one} and {b} {other} came to {shown[a]} and {shown[b]}");
                    }
                }
            }
        }
    }

    internal static CellBox? Moved(Random random, CellBox box, GridSpace area)
        => box with { X = random.Next(Math.Max(1, area.Cols - box.W)), Y = random.Next(Math.Max(1, area.Rows - box.H)) };

    internal static CellBox? Hung(Random random, CellBox box, GridSpace area) => random.Next(3) switch
    {
        0 => box with { X = -box.W / 2 },
        1 => box with { X = area.Cols - ((box.W + 1) / 2) },
        _ => box with { Y = area.Rows - ((box.H + 1) / 2) },
    };

    /// <summary>A hung card pulled back whole into the screen.</summary>
    internal static CellBox? Pulled(Random random, CellBox box, GridSpace area)
        => box.X >= 0 && box.Y >= 0 && box.Right <= area.Cols && box.Bottom <= area.Rows ? null
            : box with { X = Math.Clamp(box.X, 0, Math.Max(0, area.Cols - box.W)), Y = Math.Clamp(box.Y, 0, Math.Max(0, area.Rows - box.H)) };
}

/// <summary>[S-20907] [S-20908] The drops on one display. A class a display: the classes run side by side, a class's own tests one after another.</summary>
public abstract class ScaledDropDisplayTests(int width, int height)
{
    [Fact]
    public void S20907_S20908_a_drop_on_a_smaller_display_lands_within_a_cell_and_leaves_the_icons_alone()
    {
        var said = new List<string>();
        foreach (var (name, icons, hung, least, gesture) in new (string, int, bool, double, Func<Random, CellBox, GridSpace, CellBox?>)[]
        {
            ("anywhere", 0, false, 0.98, ScaledArrangementsDropTests.Moved), ("half over an edge", 0, false, 0.98, ScaledArrangementsDropTests.Hung), ("a hung one pulled back in", 0, true, 0.98, ScaledArrangementsDropTests.Pulled), ("anywhere, 10 icons", 10, false, 0.97, ScaledArrangementsDropTests.Moved),

            // Three full columns are up to six there. In the empty part of one that went on, and on a taller display under them all, there is no place
            // the design has: the card comes to stand by the icon nearest.
            ("anywhere, 45 icons", 45, false, 0.88, ScaledArrangementsDropTests.Moved), ("half over an edge, 45 icons", 45, false, 0.9, ScaledArrangementsDropTests.Hung),
        })
        {
            var (drop, still, main) = ScaledArrangementsDropTests.Drops(20907 + icons, 200, Screen(width, height), 8, icons, hung, gesture);
            said.Add($"{(drop.Within(1) >= least && still.Within(1) >= 0.995 && main.Within(0) >= 1 ? "" : "SHORT ")}{name}: {drop}; icons: {still}; stored: {main}");
        }

        Assert.True(!said.Exists(s => s.StartsWith("SHORT", StringComparison.Ordinal)), string.Join(" | ", said.Where(s => s.StartsWith("SHORT", StringComparison.Ordinal))));
    }
}

public sealed class ScaledDropFullHdTests() : ScaledDropDisplayTests(1920, 1080);

public sealed class ScaledDropLaptopTests() : ScaledDropDisplayTests(1536, 864);

public sealed class ScaledDropSmallLaptopTests() : ScaledDropDisplayTests(1366, 768);

public sealed class ScaledDropUprightTests() : ScaledDropDisplayTests(1080, 1920);
