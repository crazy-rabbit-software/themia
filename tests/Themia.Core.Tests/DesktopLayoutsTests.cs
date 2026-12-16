using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-19610] Desktop icons and fences on a view of two layouts of different grids: an icon's cell and a fence's box are per
/// layout, which icons a view shows and what a fence holds are the view's.
/// </summary>
public sealed class DesktopLayoutsTests
{
    private const string Desk = @"C:\Users\a\Desktop\";
    private static readonly ScreenMetrics Wide = new(1920, 1080);
    private static readonly ScreenMetrics Small = new(1280, 800);
    private static readonly (double W, double H) Cell = (90, 100);

    private sealed class OtherConfig : WidgetConfig
    {
        public override WidgetConfig Clone() => new OtherConfig();
    }

    private static DesktopItem File(string name) => new(Desk + name, name, DesktopItemKind.File);

    private static WidgetInstance Create(DesktopItem item, FracRect rect) => new() { Id = Guid.NewGuid().ToString("n"), Config = new DeskIconFake { Item = item.Key }, Rect = rect };

    /// <summary>A view whose first layout is <see cref="Wide"/>'s grid and whose second is <see cref="Small"/>'s.</summary>
    private static (AppState State, ViewState View, ViewLayout A, ViewLayout B) TwoLayouts()
    {
        var view = ViewState.Create("Home", GridGeometry.GridDims(Wide));
        var b = new ViewLayout(view);
        b.Bind(GridGeometry.GridDims(Small));
        view.AddLayout(b);
        return (new AppState { Views = [view], ActiveViewId = view.Id }, view, view.Layouts[0], b);
    }

    private static ScreenMetrics? ScreenOf(ViewLayout layout) => layout.Grid == GridGeometry.GridDims(Wide) ? Wide : Small;

    private static (double W, double H) Size(ScreenMetrics screen) => DesktopGrid.IconSize(new SizeDip(Cell.W, Cell.H), screen);

    private static FracRect FirstFree(IReadOnlyList<FracRect> occupied, ScreenMetrics screen)
        => DesktopGrid.Arrive([.. occupied], Size(screen), null, null, screen)!.Value;

    private static WidgetInstance IconOf(ViewLayout layout, string name)
        => layout.Widgets.Single(w => w.Config is IDesktopItemConfig c && c.Item == Desk + name);

    private static void Whole(ViewLayout layout)
    {
        foreach (var widget in layout.Widgets.Where(w => w.Config is IDesktopItemConfig))
        {
            Assert.True(LayoutGrids.Cells(widget.Rect, layout.Grid).Whole, $"{widget.Id} is not whole cells of {layout.Grid}");
        }
    }

    [Fact]
    public void S19610_an_item_that_arrives_gets_a_cell_on_every_layout_by_the_arrival_rule_on_its_grid()
    {
        var (state, view, a, b) = TwoLayouts();

        var plan = DesktopReconcile.Plan(state, [File("a.txt"), File("b.txt")], []);
        Assert.Empty(DesktopReconcile.Apply(state, plan, Wide, Cell, Create, screenOf: ScreenOf));

        view.CheckInvariants();
        Assert.Equal(2, view.Widgets.Count);
        Assert.Equal(FirstFree([], Wide), IconOf(a, "a.txt").Rect);
        Assert.Equal(FirstFree([IconOf(a, "a.txt").Rect], Wide), IconOf(a, "b.txt").Rect);
        Assert.Equal(FirstFree([], Small), IconOf(b, "a.txt").Rect);
        Assert.Equal(FirstFree([IconOf(b, "a.txt").Rect], Small), IconOf(b, "b.txt").Rect);
        Assert.NotEqual(IconOf(a, "a.txt").Rect, IconOf(b, "a.txt").Rect);
        Whole(a);
        Whole(b);
    }

    [Fact]
    public void S19610_a_full_layout_gives_the_arrival_the_relative_place_of_its_cell_on_the_first_layout_with_room()
    {
        var (state, view, a, b) = TwoLayouts();
        view.Add(new WidgetInstance { Id = "wall", Config = new OtherConfig(), Rect = new FracRect(0, 0, 1, 1) }, b, l => l.Grid.Frac(new Themia.Core.Widgets.CellBox(100, 50, 20, 20)));

        var plan = DesktopReconcile.Plan(state, [File("a.txt")], []);
        DesktopReconcile.Apply(state, plan, Wide, Cell, Create, screenOf: ScreenOf);

        var onA = IconOf(a, "a.txt").Rect;
        Assert.Equal(FirstFree([a.Find("wall")!.Rect], Wide), onA);
        var (w, h) = Size(Small);
        Assert.Equal(LayoutGrids.OnLines(new FracRect(onA.X, onA.Y, w, h), b.Grid), IconOf(b, "a.txt").Rect);
        Whole(b);
    }

    [Fact]
    public void S19610_a_drop_lands_at_the_drop_on_the_layout_shown_and_at_the_first_free_spot_on_the_others()
    {
        var (state, view, a, b) = TwoLayouts();

        var plan = DesktopReconcile.Plan(state, [File("x.png")], []);
        DesktopReconcile.Apply(state, plan, Wide, Cell, Create, [new DesktopLandingSpot(view.Id, 0.5, 0.5)], ScreenOf);

        var onA = IconOf(a, "x.png").Rect;
        Assert.Equal(0.5, onA.X + (onA.W / 2), 1);
        Assert.Equal(0.5, onA.Y + (onA.H / 2), 1);
        Assert.Equal(FirstFree([], Small), IconOf(b, "x.png").Rect);
    }

    [Fact]
    public void S19610_a_drop_lands_on_the_layout_of_the_drops_grid_whichever_layout_is_first()
    {
        var (state, view, a, b) = TwoLayouts();

        var plan = DesktopReconcile.Plan(state, [File("x.png")], []);
        DesktopReconcile.Apply(state, plan, Wide, Cell, Create, [new DesktopLandingSpot(view.Id, 0.5, 0.5) { Grid = b.Grid }], ScreenOf);

        var onB = IconOf(b, "x.png").Rect;
        Assert.Equal(0.5, onB.X + (onB.W / 2), 1);
        Assert.Equal(0.5, onB.Y + (onB.H / 2), 1);
        Assert.Equal(FirstFree([], Wide), IconOf(a, "x.png").Rect);
    }

    [Fact]
    public void S19604_a_drop_on_a_display_showing_a_preview_saves_that_preview_with_the_icon_at_the_drop_and_the_others_take_their_arrival_spot()
    {
        var (state, view, a, b) = TwoLayouts();
        var there = new ScreenMetrics(1440, 900);
        var previews = new LayoutPreviews();
        var preview = previews.Shown(view, new LayoutMetrics(there, 1, Settled: true), new SizeDip(Cell.W, Cell.H));
        var asked = new List<GridSpace>();
        ViewLayout? LayoutOf(ViewState v, GridSpace grid)
        {
            asked.Add(grid);
            return grid == preview.Grid ? previews.Adopt(preview) : null;
        }

        ScreenMetrics? On(ViewLayout layout) => ReferenceEquals(layout, preview) ? there : ScreenOf(layout);

        var plan = DesktopReconcile.Plan(state, [File("x.png")], []);
        DesktopReconcile.Apply(state, plan, Wide, Cell, Create, [new DesktopLandingSpot(view.Id, 0.5, 0.5) { Grid = preview.Grid }], On, LayoutOf);

        Assert.Equal([preview.Grid], asked);
        Assert.Equal(3, view.Layouts.Count);
        Assert.Same(preview, view.Layouts[2]);
        var onPreview = IconOf(preview, "x.png").Rect;
        Assert.Equal(0.5, onPreview.X + (onPreview.W / 2), 1);
        Assert.Equal(0.5, onPreview.Y + (onPreview.H / 2), 1);
        Assert.Equal(FirstFree([], Wide), IconOf(a, "x.png").Rect);
        Assert.Equal(FirstFree([], Small), IconOf(b, "x.png").Rect);
        Whole(preview);
        Assert.Empty(view.CheckInvariants());
    }

    [Fact]
    public void S19604_an_arrival_with_no_spot_asks_for_no_layout_and_saves_none()
    {
        var (state, view, a, b) = TwoLayouts();
        var asked = 0;

        var plan = DesktopReconcile.Plan(state, [File("x.png")], []);
        DesktopReconcile.Apply(state, plan, Wide, Cell, Create, [null], ScreenOf, (_, _) =>
        {
            asked++;
            return null;
        });

        Assert.Equal(0, asked);
        Assert.Equal(2, view.Layouts.Count);
        Assert.Equal(FirstFree([], Wide), IconOf(a, "x.png").Rect);
        Assert.Equal(FirstFree([], Small), IconOf(b, "x.png").Rect);
    }

    [Fact]
    public void S19610_a_drop_on_a_grid_no_display_can_save_lands_at_the_first_free_spot_everywhere()
    {
        var (state, view, a, b) = TwoLayouts();

        var plan = DesktopReconcile.Plan(state, [File("x.png")], []);
        DesktopReconcile.Apply(state, plan, Wide, Cell, Create, [new DesktopLandingSpot(view.Id, 0.5, 0.5) { Grid = new GridSpace(77, 55) }], ScreenOf, (_, _) => null);

        Assert.Equal(2, view.Layouts.Count);
        Assert.Equal(FirstFree([], Wide), IconOf(a, "x.png").Rect);
        Assert.Equal(FirstFree([], Small), IconOf(b, "x.png").Rect);
    }

    [Fact]
    public void S19610_auto_arrange_packs_the_layout_a_display_shows_and_leaves_the_others_icons_where_they_are()
    {
        var (state, view, a, b) = TwoLayouts();
        var plan = DesktopReconcile.Plan(state, [File("a.txt"), File("b.txt")], []);
        DesktopReconcile.Apply(state, plan, Wide, Cell, Create, screenOf: ScreenOf);
        IconOf(a, "a.txt").Rect = IconOf(a, "a.txt").Rect with { X = a.Grid.X(120), Y = a.Grid.Y(60) };
        IconOf(b, "a.txt").Rect = IconOf(b, "a.txt").Rect with { X = b.Grid.X(60), Y = b.Grid.Y(40) };
        var keptOnB = b.Widgets.Select(w => w.Rect).ToList();

        var moves = DesktopGrid.Packs(state, [new SurfaceMetrics(view.Id, Wide, 1, Settled: true)], new SizeDip(Cell.W, Cell.H));

        Assert.NotEmpty(moves);
        Assert.All(moves, move => Assert.Same(a.Find(move.Widget.Id), move.Widget));
        Assert.Equal(keptOnB, b.Widgets.Select(w => w.Rect));
    }

    [Fact]
    public void S19610_a_fence_holds_its_items_on_every_layout_each_laid_in_its_own_box_there()
    {
        var (_, view, a, b) = TwoLayouts();
        var fence = new WidgetInstance { Id = "fence", Config = new FenceFake(), Rect = a.Grid.Frac(new Themia.Core.Widgets.CellBox(100, 20, 40, 40)) };
        view.Add(fence, a, l => l.Grid.Frac(new Themia.Core.Widgets.CellBox(0, 0, 40, 40)));
        b.Find("fence")!.Rect = b.Grid.Frac(new Themia.Core.Widgets.CellBox(10, 30, 40, 40));

        var added = DesktopFences.MoveIn(a, "fence", [Desk + "a.txt"], 0, key => Create(new DesktopItem(key, "a.txt", DesktopItemKind.File), new FracRect(0, 0, 0, 0)));
        Assert.Equal(1, added);
        view.CheckInvariants();

        DesktopFences.Lay(a, Wide, Size(Wide));
        DesktopFences.Lay(b, Small, Size(Small));

        Assert.Equal([Desk + "a.txt"], ((FenceFake)fence.Config).Items);
        foreach (var layout in new[] { a, b })
        {
            var box = layout.Find("fence")!.Rect;
            var icon = IconOf(layout, "a.txt").Rect;
            Assert.True(icon.X >= box.X && icon.Right <= box.Right + 1e-9 && icon.Y >= box.Y && icon.Bottom <= box.Bottom + 1e-9, $"{icon} outside {box} on {layout.Grid}");
            Assert.Empty(DesktopFences.FreeIcons(layout));
        }
    }

    [Fact]
    public void S19610_an_icon_moved_out_of_its_fence_on_one_layout_stands_free_on_the_others_by_the_arrival_rule()
    {
        var (_, view, a, b) = TwoLayouts();
        var fence = new WidgetInstance { Id = "fence", Config = new FenceFake(), Rect = a.Grid.Frac(new Themia.Core.Widgets.CellBox(100, 20, 40, 40)) };
        view.Add(fence, a, l => l.Grid.Frac(new Themia.Core.Widgets.CellBox(0, 0, 40, 40)));
        b.Find("fence")!.Rect = b.Grid.Frac(new Themia.Core.Widgets.CellBox(0, 0, 40, 40));
        DesktopFences.MoveIn(a, "fence", [Desk + "a.txt"], 0, key => Create(new DesktopItem(key, "a.txt", DesktopItemKind.File), new FracRect(0, 0, 0, 0)));
        DesktopFences.Lay(a, Wide, Size(Wide));
        DesktopFences.Lay(b, Small, Size(Small));

        // Dropped on A's free desktop, far from the fence.
        var icon = IconOf(a, "a.txt");
        icon.Rect = icon.Rect with { X = a.Grid.X(10), Y = a.Grid.Y(80) };
        DesktopFences.Land(a, [icon.Id], icon.Id, Wide, Size(Wide));
        DesktopFences.Lay(a, Wide, Size(Wide));
        DesktopFences.Lay(b, Small, Size(Small));

        Assert.Empty(((FenceFake)fence.Config).Items);
        Assert.Equal((a.Grid.X(10), a.Grid.Y(80)), (IconOf(a, "a.txt").Rect.X, IconOf(a, "a.txt").Rect.Y));
        var onB = IconOf(b, "a.txt").Rect;
        Assert.True(DesktopGrid.Free(onB, [b.Find("fence")!.Rect]), $"{onB} stays under the fence on B");
        Assert.Equal(DesktopGrid.Arrive([b.Find("fence")!.Rect], (onB.W, onB.H), null, null, LayoutScreens.Own(b)), onB);
        Assert.Single(DesktopFences.FreeIcons(b));
    }

    [Fact]
    public void S19610_removing_a_fence_takes_it_off_every_layout_and_its_icons_stay_on_each()
    {
        var (_, view, a, b) = TwoLayouts();
        var fence = new WidgetInstance { Id = "fence", Config = new FenceFake(), Rect = a.Grid.Frac(new Themia.Core.Widgets.CellBox(100, 20, 40, 40)) };
        view.Add(fence, a, l => l.Grid.Frac(new Themia.Core.Widgets.CellBox(0, 0, 40, 40)));
        DesktopFences.MoveIn(a, "fence", [Desk + "a.txt"], 0, key => Create(new DesktopItem(key, "a.txt", DesktopItemKind.File), new FracRect(0, 0, 0, 0)));

        Assert.True(view.Remove("fence"));

        view.CheckInvariants();
        Assert.Null(a.Find("fence"));
        Assert.Null(b.Find("fence"));
        Assert.Single(DesktopFences.FreeIcons(a));
        Assert.Single(DesktopFences.FreeIcons(b));
    }

    [Fact]
    public void S19610_a_stand_in_is_recorded_on_the_layout_it_was_given_on_and_moved_off_compares_that_layout_alone()
    {
        var (state, home, a, b) = TwoLayouts();
        var away = ViewState.Create("Away", GridGeometry.GridDims(Wide));
        state.Views.Add(away);
        state.MonitorViews["main"] = home.Id;
        state.MonitorViews["gone"] = away.Id;
        away.Add(Create(File("a.txt"), away.Layouts[0].Grid.Frac(new Themia.Core.Widgets.CellBox(10, 10, 9, 10))), away.Layouts[0], l => l.Grid.Frac(new Themia.Core.Widgets.CellBox(10, 10, 9, 10)));

        var shown = new DesktopShownView(a, Wide);
        var plan = DesktopDisplays.Plan(state, ["main"], [shown], shown, [File("a.txt")], Cell);
        DesktopDisplays.Apply(state, plan, Cell, Create);

        var record = Assert.Single(state.Desktop.Fallbacks!);
        Assert.Equal((a.Grid.Cols, a.Grid.Rows), (record.Columns, record.Rows));
        var standIn = a.Find(record.Widget)!;
        Assert.Equal(record.Rect, standIn.Rect);
        Assert.Equal(FirstFree([], Small), b.Find(record.Widget)!.Rect);

        // Moved on B, the other layout: still a stand-in (its record is A's); moved on A: the user's own.
        b.Find(record.Widget)!.Rect = b.Find(record.Widget)!.Rect with { X = b.Grid.X(50) };
        Assert.Single(DesktopDisplays.Plan(state, ["main"], [shown], shown, [File("a.txt")], Cell).Kept);
        standIn.Rect = standIn.Rect with { X = a.Grid.X(150) };
        Assert.Empty(DesktopDisplays.Plan(state, ["main"], [shown], shown, [File("a.txt")], Cell).Kept);
    }
}
