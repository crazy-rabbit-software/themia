using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-19605] [S-2447] [S-20068] [S-14104] A config change that changes a widget's sizing refits it on every layout of its
/// view, each on its own grid: a layout a display shows on that display's settled metrics, one no display shows on its own
/// grid's screen (always settled); the cards joined to its moved edge follow on each layout as they stand there. On views of
/// layouts of different grids.
/// </summary>
public sealed class LayoutRefitTests
{
    /// <summary>The first layout's grid: 2560 x 1440 DIPs, shown on a display with a 48-DIP taskbar.</summary>
    private static readonly GridSpace Shown = new(256, 144);

    /// <summary>Two grids no display shows: 1920 x 1080 and 1500 x 1000 DIPs.</summary>
    private static readonly GridSpace Wide = new(192, 108), Squarer = new(150, 100);

    private static readonly SurfaceMetrics Real = new("home", new ScreenMetrics(2560, 1440) { Allowed = new FracRect(0, 0, 1, 1392 / 1440.0) }, 1, Settled: true);

    private static readonly SurfaceMetrics Provisional = Real with { Settled = false };

    private static (AppState State, ViewState View) Home()
    {
        var view = ViewState.Create("Home", Shown);
        view.Id = "home";
        foreach (var grid in new[] { Wide, Squarer })
        {
            var layout = new ViewLayout(view);
            layout.Bind(grid);
            view.AddLayout(layout);
        }

        var state = AppState.CreateDefault();
        state.Views.Clear();
        state.Views.Add(view);
        state.ActiveViewId = view.Id;
        return (state, view);
    }

    private static WidgetInstance Card(string id, string kind, int col, int row, int cols, int rows)
    {
        var widget = WidgetInstance.Create(new WidgetId(kind), Shown.Frac(new CellBox(col, row, cols, rows)));
        widget.Id = id;
        return widget;
    }

    /// <summary>Widget <paramref name="id"/>'s box on <paramref name="layout"/> as cells, asserting it is whole cells.</summary>
    private static CellBox Cells(ViewLayout layout, string id)
    {
        var (box, whole) = LayoutGrids.Cells(layout.Find(id)!.Rect, layout.Grid);
        Assert.True(whole, $"'{id}' stands off the lines of {layout.Grid}: {layout.Find(id)!.Rect}");
        return box;
    }

    /// <summary>A task list at its Compact least (the head, one task and the add row: 90 DIP, nine cells) placed on the shown layout and spread to the others.</summary>
    private static (AppState State, ViewState View, WidgetInstance Tasks) WithTasks(params WidgetInstance[] more)
    {
        var (state, view) = Home();
        var tasks = Card("tasks", "tasks", 40, 30, 30, 9);
        view.Add([tasks, .. more], view.Layouts[0], LayoutScreens.Unshown);
        return (state, view, tasks);
    }

    [Fact]
    public void S19605_a_density_change_refits_the_list_on_every_layout_each_on_its_own_grid()
    {
        var (state, view, tasks) = WithTasks();
        var before = view.Layouts.Select(l => Cells(l, "tasks")).ToList();
        var notes = new SizingNotes();
        notes.NoteAll(state);

        ((TasksConfig)tasks.Config).Density = Themia.Sdk.Items.ItemDensity.Regular;

        Assert.Equal(3, notes.Refit(state, [Real]));
        for (var l = 0; l < view.Layouts.Count; l++)
        {
            // The head, one Regular task and the add row: 120 DIP ([S-18850]), twelve cells on every grid, from where it stood there.
            Assert.Equal(before[l] with { H = 12 }, Cells(view.Layouts[l], "tasks"));
        }

        Assert.False(notes.Waits(state));
    }

    [Fact]
    public void S19605_the_cards_joined_to_the_moved_edge_follow_on_each_layout_as_they_stand_there()
    {
        var (state, view, tasks) = WithTasks(Card("clock", "clock", 40, 39, 30, 13));
        var apart = view.Layouts[1];
        apart.Find("clock")!.Rect = Wide.Frac(new CellBox(150, 80, 30, 13));
        var under = Cells(view.Layouts[2], "clock");
        var notes = new SizingNotes();
        notes.NoteAll(state);

        ((TasksConfig)tasks.Config).Density = Themia.Sdk.Items.ItemDensity.Regular;

        // Three refits and the clock under the list on two layouts.
        Assert.Equal(5, notes.Refit(state, [Real]));
        Assert.Equal(new CellBox(40, 42, 30, 13), Cells(view.Layouts[0], "clock"));
        Assert.Equal(under with { Y = under.Y + 3 }, Cells(view.Layouts[2], "clock"));
        Assert.Equal(Cells(view.Layouts[2], "tasks").Y + 12, Cells(view.Layouts[2], "clock").Y);
        Assert.Equal(new CellBox(150, 80, 30, 13), Cells(apart, "clock"));
    }

    [Fact]
    public void S19605_a_layout_on_a_display_not_settled_waits_while_the_layouts_no_display_shows_refit_at_once()
    {
        var (state, view, tasks) = WithTasks();
        var shownBefore = Cells(view.Layouts[0], "tasks");
        var notes = new SizingNotes();
        notes.NoteAll(state);

        ((TasksConfig)tasks.Config).Density = Themia.Sdk.Items.ItemDensity.Regular;

        Assert.Equal(2, notes.Refit(state, [Provisional]));
        Assert.Equal(shownBefore, Cells(view.Layouts[0], "tasks"));
        Assert.Equal(12, Cells(view.Layouts[1], "tasks").H);
        Assert.Equal(12, Cells(view.Layouts[2], "tasks").H);
        Assert.True(notes.Waits(state));

        Assert.Equal(1, notes.Refit(state, [Real]));
        Assert.Equal(shownBefore with { H = 12 }, Cells(view.Layouts[0], "tasks"));
        Assert.False(notes.Waits(state));
    }

    [Fact]
    public void S19605_each_layout_takes_its_metrics_by_the_one_rule()
    {
        var (_, view, _) = WithTasks();

        Assert.Equal(new LayoutMetrics(Real.Screen, 1, Settled: true), LayoutScreens.Of(view.Layouts[0], [Real]));
        Assert.Equal(new LayoutMetrics(Real.Screen, 1, Settled: false), LayoutScreens.Of(view.Layouts[0], [Provisional]));
        Assert.Equal(new LayoutMetrics(new ScreenMetrics(1920, 1080), 1, Settled: true), LayoutScreens.Of(view.Layouts[1], [Real]));
        Assert.Equal(LayoutScreens.Unshown(view.Layouts[0]), LayoutScreens.Of(view.Layouts[0], [Real with { ViewId = "work" }]));

        // [S-19602] A display shows the layout of its own grid: one of 1920 x 1080 the second, not the first.
        var wide = Real with { Screen = new ScreenMetrics(1925, 1084) };
        Assert.Equal(new LayoutMetrics(wide.Screen, 1, Settled: true), LayoutScreens.Of(view.Layouts[1], [wide]));
        Assert.Equal(LayoutScreens.Unshown(view.Layouts[0]), LayoutScreens.Of(view.Layouts[0], [wide]));
        Assert.True(LayoutScreens.Shows(wide, view.Layouts[1]));
        Assert.False(LayoutScreens.Shows(wide, view.Layouts[2]));
    }

    /// <summary>A contacts Grid at its least on its card: the head over two desktop cells (160 x 130), on every layout.</summary>
    private static (AppState State, ViewState View, WidgetInstance People) WithPeople()
    {
        var (state, view) = Home();
        var people = Card("people", "contacts", 40, 30, 16, 13);
        ((ContactsConfig)people.Config).Style = Themia.Sdk.Items.ItemStyle.Grid;
        view.Add([people], view.Layouts[0], LayoutScreens.Unshown);
        return (state, view, people);
    }

    [Fact]
    public void S20060_S20068_a_list_made_transparent_keeps_its_height_whether_it_stood_at_its_natural_or_the_user_sized_it()
    {
        var (state, view) = Home();
        view.Add([Card("fresh", "drives", 10, 10, 30, 21), Card("sized", "drives", 60, 10, 40, 40)], view.Layouts[0], LayoutScreens.Unshown);
        var notes = new SizingNotes();
        notes.NoteAll(state);

        foreach (var id in new[] { "fresh", "sized" })
        {
            view.Layouts[0].Find(id)!.Background = FillChoice.Transparent();
        }

        // The head, three drives and the two blocks between them would take twenty-three cells: both cards stay as they are.
        Assert.Equal(0, notes.Refit(state, [Real]));
        Assert.All(view.Layouts, l => Assert.Equal((21, 40), (Cells(l, "fresh").H, Cells(l, "sized").H)));

        view.Layouts[0].Find("fresh")!.Background = FillChoice.Default();
        Assert.Equal(0, notes.Refit(state, [Real]));
        Assert.All(view.Layouts, l => Assert.Equal(21, Cells(l, "fresh").H));
    }

    [Fact]
    public void S20060_a_list_made_transparent_refits_as_a_style_change_does_on_every_layout()
    {
        var (state, view, people) = WithPeople();
        var notes = new SizingNotes();
        notes.NoteAll(state);

        people.Background = FillChoice.Transparent();

        // Two cells and the block between them: 170 wide.
        Assert.Equal(3, notes.Refit(state, [Real]));
        Assert.All(view.Layouts, l => Assert.Equal((17, 13), (Cells(l, "people").W, Cells(l, "people").H)));

        // The table's rows touch on either ground: nothing to refit.
        ((ContactsConfig)people.Config).Style = Themia.Sdk.Items.ItemStyle.Table;
        notes.Refit(state, [Real]);
        people.Background = FillChoice.Default();
        Assert.Equal(0, notes.Refit(state, [Real]));
    }
}

/// <summary>[S-20060] The app-wide fill in force is a process-wide value, so these run on their own.</summary>
[Collection(GroundInForceCollection.Name)]
public sealed class GroundInForceTests
{
    private static readonly GridSpace Shown = new(256, 144);

    [Fact]
    public void S20060_an_app_wide_transparent_look_refits_the_lists_that_follow_it_and_no_other()
    {
        var before = WidgetGrounds.AppWide;
        try
        {
            var view = ViewState.Create("Home", Shown);
            view.Id = "home";
            WidgetInstance Grid(string id, int col, FillChoice fill)
            {
                var widget = WidgetInstance.Create(new WidgetId("contacts"), Shown.Frac(new CellBox(col, 30, 16, 13)));
                widget.Id = id;
                widget.Background = fill;
                ((ContactsConfig)widget.Config).Style = Themia.Sdk.Items.ItemStyle.Grid;
                return widget;
            }

            view.Add([Grid("follows", 20, FillChoice.Default()), Grid("own", 60, FillChoice.Of("#102030", 1)), Grid("card", 100, new FillChoice { Kind = FillKind.Card })], view.Layouts[0], LayoutScreens.Unshown);
            var state = AppState.CreateDefault();
            state.Views.Clear();
            state.Views.Add(view);
            state.ActiveViewId = view.Id;
            WidgetGrounds.Apply(FillChoice.Default());
            var notes = new SizingNotes();
            notes.NoteAll(state);

            WidgetGrounds.Apply(FillChoice.Transparent());

            Assert.Equal(1, notes.Refit(state, []));
            Assert.Equal([17, 16, 16], view.Layouts[0].Widgets.Select(w => LayoutGrids.Cells(w.Rect, Shown).Item1.W));

            // A new widget follows the look too: its natural holds the blocks between its items.
            Assert.Equal(new SizeDip(300, 230), SizeFit.Of(new WidgetPick(new WidgetId("drives"))).Natural);
        }
        finally
        {
            WidgetGrounds.Apply(before);
        }
    }
}

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class GroundInForceCollection
{
    public const string Name = "The app-wide fill in force";
}
