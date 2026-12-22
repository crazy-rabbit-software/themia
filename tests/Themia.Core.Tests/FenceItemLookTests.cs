using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-19950]..[S-19953] A fence's own item size and style (owner, 2026-12-22, WR-123: "fences themselves should not follow the
/// desktop icon size or style anymore. they should have their own."): the boxes of the fence and its icons, and what an icon
/// of another size than the desktop's does on its way in and out.
/// </summary>
public sealed class FenceItemLookTests
{
    private const string Desk = @"C:\Users\a\Desktop\";

    private static readonly ScreenMetrics Screen = new(1920, 1080);

    private static readonly GridSpace Grid = GridGeometry.GridDims(Screen);

    /// <summary>The desktop's own icons here: Medium, the name below.</summary>
    private static readonly SizeDip FreeCell = DesktopCell.Grid(DesktopIconSize.Medium, DesktopIconLayout.Below);

    private static readonly (double W, double H) FreeBox = DesktopGrid.IconSize(FreeCell, Screen);

    public static TheoryData<DesktopIconSize, DesktopIconLayout> Looks
    {
        get
        {
            var looks = new TheoryData<DesktopIconSize, DesktopIconLayout>();
            foreach (var size in Enum.GetValues<DesktopIconSize>())
            {
                foreach (var layout in Enum.GetValues<DesktopIconLayout>())
                {
                    looks.Add(size, layout);
                }
            }

            return looks;
        }
    }

    private static WidgetInstance Icon(string name, FracRect rect) => new() { Id = "icon-" + name, Config = new DeskIconFake { Item = Desk + name }, Rect = rect };

    private static WidgetInstance Fence(string id, int col, int row, DesktopIconSize size, DesktopIconLayout layout, params string[] names)
        => new()
        {
            Id = id,
            Config = new FenceFake { IconSize = size, IconLayout = layout, Items = [.. names.Select(n => Desk + n)] },
            Rect = Grid.Frac(new Themia.Core.Widgets.CellBox(col, row, 60, 40)),
        };

    private static ViewState View(params WidgetInstance[] fences)
    {
        var view = ViewState.Create("Home", Grid);
        view.AddRange(fences);
        foreach (var key in fences.SelectMany(f => ((FenceFake)f.Config).Items))
        {
            view.Add(Icon(key[Desk.Length..], new FracRect(0, 0, 0, 0)));
        }

        return view;
    }

    private static FenceGrid.Layout CellsOf(WidgetInstance fence) => FenceCells.Of(fence.Rect, (FenceFake)fence.Config, Screen);

    private static FracRect RectOf(ViewLayout layout, string name) => layout.Find("icon-" + name)!.Rect;

    private static void AssertFreeBoxes(IReadOnlyList<FracRect> icons)
    {
        for (var i = 0; i < icons.Count; i++)
        {
            Assert.Equal(FreeBox.W, icons[i].W, 9);
            Assert.Equal(FreeBox.H, icons[i].H, 9);
            for (var j = i + 1; j < icons.Count; j++)
            {
                Assert.False(Lattice.Overlaps(icons[i], icons[j]), $"{icons[i]} on {icons[j]}");
            }
        }
    }

    [Fact]
    public void S19950_two_fences_on_one_layout_are_laid_each_at_its_own_cell()
    {
        var small = Fence("small", 10, 10, DesktopIconSize.Small, DesktopIconLayout.IconOnly, "a", "b");
        var large = Fence("large", 90, 10, DesktopIconSize.Large, DesktopIconLayout.Beside, "c", "d");
        var view = View(small, large);

        Assert.True(DesktopFences.Lay(view.OnlyLayout(), Screen));

        foreach (var (fence, names) in new[] { (small, new[] { "a", "b" }), (large, ["c", "d"]) })
        {
            var look = DesktopLook.Of((FenceFake)fence.Config);
            var box = DesktopGrid.IconSize(look.Cell, Screen);
            Assert.Equal(FenceCells.Snap(fence.Rect, Screen, box), fence.Rect);
            for (var i = 0; i < names.Length; i++)
            {
                Assert.Equal(FenceCells.Cell(CellsOf(fence), i), RectOf(view.OnlyLayout(), names[i]));
                Assert.Equal(box, (RectOf(view.OnlyLayout(), names[i]).W, RectOf(view.OnlyLayout(), names[i]).H));
            }
        }

        // Laid once it stands; another size of its own lays it again.
        Assert.False(DesktopFences.Lay(view.OnlyLayout(), Screen));
        ((FenceFake)small.Config).IconSize = DesktopIconSize.Large;
        Assert.True(DesktopFences.Lay(view.OnlyLayout(), Screen));
        Assert.Equal(FenceCells.Cell(CellsOf(small), 1), RectOf(view.OnlyLayout(), "b"));
    }

    [Fact]
    public void S19951_an_icon_wears_its_fences_look_while_the_fence_holds_it()
    {
        var fence = Fence("fence", 10, 10, DesktopIconSize.Large, DesktopIconLayout.Beside, "a");
        var view = View(fence);
        view.Add(Icon("free", new FracRect(0.8, 0.1, FreeBox.W, FreeBox.H)));
        view.Add(new WidgetInstance { Id = "own", Config = new DeskIconFake { Target = "https://example.com" }, Rect = new FracRect(0.8, 0.5, FreeBox.W, FreeBox.H) });
        DesktopLook? Look(string id) => ((IDesktopItemConfig)view.Find(id)!.Config).HeldLook;

        Assert.True(DesktopFences.Dress(view));
        Assert.Equal(new DesktopLook(DesktopIconSize.Large, DesktopIconLayout.Beside), Look("icon-a"));
        Assert.Null(Look("icon-free"));
        Assert.Null(Look("own"));
        Assert.False(DesktopFences.Dress(view));

        ((FenceFake)fence.Config).IconSize = DesktopIconSize.Small;
        Assert.True(DesktopFences.Dress(view));
        Assert.Equal(DesktopIconSize.Small, Look("icon-a")!.Value.Size);

        // Out of the fence, or the fence gone: the desktop's again.
        view.Remove(fence.Id);
        Assert.True(DesktopFences.Dress(view));
        Assert.Null(Look("icon-a"));
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void S19952_an_icon_of_the_desktops_size_lands_on_the_cell_the_move_showed(DesktopIconSize size, DesktopIconLayout layout)
    {
        var fence = Fence("fence", 40, 10, size, layout, "a", "b", "c", "d", "e");
        var view = View(fence);
        DesktopFences.Lay(view.OnlyLayout(), Screen);
        var x = Icon("x", new FracRect(0, 0, FreeBox.W, FreeBox.H));
        view.Add(x);
        var moving = new HashSet<string>([x.Id], StringComparer.Ordinal);
        var cells = CellsOf(fence);

        for (var slot = 0; slot < Math.Min(5, cells.Shown); slot++)
        {
            // Its centre over the cell's: the move puts its corner on that cell, and asked again the answer is the same.
            var cell = FenceCells.Cell(cells, slot);
            var over = new FracRect(cell.X + ((cell.W - FreeBox.W) / 2), cell.Y + ((cell.H - FreeBox.H) / 2), FreeBox.W, FreeBox.H);
            var landing = DesktopFences.DropCell(view.OnlyLayout(), over, Screen, moving);
            Assert.Equal((cell.X, cell.Y), (landing.X, landing.Y));

            var shown = over with { X = landing.X, Y = landing.Y };
            Assert.Equal(cell, DesktopFences.DropCell(view.OnlyLayout(), shown, Screen, moving));

            x.Rect = shown;
            DesktopFences.Land(view.OnlyLayout(), [x.Id], x.Id, Screen, FreeBox);
            Assert.Equal(slot, ((FenceFake)fence.Config).Items.IndexOf(Desk + "x"));
            DesktopFences.TakeOut(view, [Desk + "x"]);
        }
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void S19953_icons_moved_out_take_the_desktops_box_and_none_covers_another(DesktopIconSize size, DesktopIconLayout layout)
    {
        var fence = Fence("fence", 100, 10, size, layout, "a", "b", "c");
        var view = View(fence);
        var other = new ScreenMetrics(1280, 720);
        var second = new ViewLayout(view);
        second.Bind(GridGeometry.GridDims(other));
        foreach (var widget in view.Widgets)
        {
            second.Place(new WidgetInstance(widget) { Rect = ReferenceEquals(widget, fence.Widget) ? second.Grid.Frac(new Themia.Core.Widgets.CellBox(60, 10, 60, 40)) : new FracRect(0, 0, 0, 0) });
        }

        view.AddLayout(second);
        var first = view.Layouts[0];
        DesktopFences.Lay(first, Screen);
        DesktopFences.Lay(second, other);

        // One: its corner where it was let go.
        var a = first.Find("icon-a")!;
        a.Rect = a.Rect with { X = Grid.X(10), Y = Grid.Y(80) };
        Assert.Equal(1, DesktopFences.Land(first, [a.Id], a.Id, Screen, FreeBox));
        Assert.Equal((Grid.X(10), Grid.Y(80)), (a.Rect.X, a.Rect.Y));

        // Two side by side as the fence had them, moved together.
        var (b, c) = (first.Find("icon-b")!, first.Find("icon-c")!);
        (b.Rect, c.Rect) = (b.Rect with { X = Grid.X(10), Y = Grid.Y(30) }, b.Rect with { X = Grid.X(10) + b.Rect.W, Y = Grid.Y(30) });
        Assert.Equal(2, DesktopFences.Land(first, [b.Id, c.Id], b.Id, Screen, FreeBox));
        Assert.Empty(((FenceFake)fence.Config).Items);
        Assert.Equal((Grid.X(10), Grid.Y(30)), (b.Rect.X, b.Rect.Y));
        AssertFreeBoxes([a.Rect, b.Rect, c.Rect]);

        // On the other layout: free spots at the desktop's box there.
        var there = DesktopGrid.IconSize(FreeCell, other);
        var spots = new[] { "a", "b", "c" }.Select(n => RectOf(second, n)).ToList();
        Assert.All(spots, r => Assert.Equal((there.W, there.H), (Math.Round(r.W, 9), Math.Round(r.H, 9)), new Near()));
        Assert.False(Lattice.Overlaps(spots[0], spots[1]) || Lattice.Overlaps(spots[0], spots[2]) || Lattice.Overlaps(spots[1], spots[2]));
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void S19953_a_removed_fence_leaves_its_icons_in_the_desktops_box(DesktopIconSize size, DesktopIconLayout layout)
    {
        var names = Enumerable.Range(0, 14).Select(i => $"f{i}").ToArray();
        var fence = Fence("fence", 60, 20, size, layout, names);
        var view = View(fence);
        DesktopFences.Lay(view.OnlyLayout(), Screen);
        var first = RectOf(view.OnlyLayout(), "f0");

        Assert.Equal(0, DesktopFences.PutBack(view, fence.Id, _ => Screen, FreeCell));

        AssertFreeBoxes([.. names.Select(n => RectOf(view.OnlyLayout(), n))]);
        Assert.Equal((first.X, first.Y), (RectOf(view.OnlyLayout(), "f0").X, RectOf(view.OnlyLayout(), "f0").Y));
    }

    private sealed class Near : IEqualityComparer<(double W, double H)>
    {
        public bool Equals((double W, double H) x, (double W, double H) y) => Math.Abs(x.W - y.W) < 1e-6 && Math.Abs(x.H - y.H) < 1e-6;

        public int GetHashCode((double W, double H) obj) => 0;
    }
}
