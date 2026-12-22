using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-854] A surface lays out first at provisional metrics (a work area not yet its own) and only
/// then at its real ones (2560 × 1440 DIPs, its taskbar's strip off). A provisional size of another grid (a 4K display's
/// pixels at scale 1) shows a preview and writes nothing on this layout at all ([S-19602]). What writes geometry waits for the real ones: a
/// pass at the provisional metrics followed by the real one stores exactly what the real one alone
/// does. They need the desktop icon kind and a kind with a sizing, so they run here.
/// </summary>
public sealed class SettledMetricsTests
{
    private static readonly FracRect WorkArea = new(0, 0, 1, 1392 / 1440.0);
    private static readonly SurfaceMetrics Provisional = new("home", new ScreenMetrics(2560, 1440) { Allowed = new FracRect(0.3, 0, 0.7, 1) }, 1, Settled: false);
    private static readonly SurfaceMetrics OtherSize = new("home", new ScreenMetrics(3840, 2160) { Allowed = WorkArea }, 1, Settled: true);
    private static readonly SurfaceMetrics Real = new("home", new ScreenMetrics(2560, 1440) { Allowed = WorkArea }, 1, Settled: true);
    private static readonly SizeDip SmallCell = DesktopCell.Grid(DesktopIconSize.Small);

    /// <summary>The owner's Home (2026-11-15): seven small icons in one column 84 DIPs apart, one icon a little off its cell in the next, and a clock.</summary>
    private static AppState Home()
    {
        var state = AppState.CreateDefault();
        state.Views.Clear();
        var widgets = Enumerable.Range(0, 7)
            .Select(k => WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0, k * 84 / 1440.0, 60 / 2560.0, 84 / 1440.0)))
            .ToList();
        widgets.Add(WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(70 / 2560.0, 20 / 1440.0, 60 / 2560.0, 84 / 1440.0)));
        widgets.Add(WidgetInstance.Create(new WidgetId("clock"), new FracRect(0.5, 0.1, 370 / 2560.0, 130 / 1440.0)));
        state.Views.Add(new ViewState { Id = "home", Name = "Home" }.Holding(widgets));

        // [S-19602] His layout of the 2560 x 1440 display, the boxes as they are.
        state.Views[0].OnlyLayout().KeyFrom(GridGeometry.GridDims(Real.Screen), bound: true);
        return state;
    }

    private static List<FracRect> Rects(AppState state) => [.. state.Views[0].OnlyLayout().Widgets.Select(w => w.Rect)];

    private static void Arrange(AppState state, SurfaceMetrics surface)
    {
        foreach (var (widget, rect) in DesktopGrid.Packs(state, [surface], SmallCell))
        {
            widget.Rect = rect;
        }
    }

    [Fact]
    public void S854_icons_arranged_at_provisional_then_real_metrics_end_where_the_real_metrics_alone_put_them()
    {
        var alone = Home();
        Arrange(alone, Real);

        var both = Home();
        Arrange(both, Provisional);
        Assert.Equal(Rects(Home()), Rects(both));
        Arrange(both, Real);

        Assert.Equal(Rects(alone), Rects(both));

        // What the gate stops: the provisional pass taken as real packs the icons in another work area.
        var ungated = Home();
        Arrange(ungated, Provisional with { Settled = true });
        Assert.NotEqual(Rects(alone), Rects(ungated));

        // [S-19602] A display of another size never arranges this layout: it shows a preview of it.
        var other = Home();
        Arrange(other, OtherSize);
        Assert.Equal(Rects(Home()), Rects(other));
    }

    [Fact]
    public void S854_a_refit_waiting_on_provisional_metrics_lands_where_the_real_metrics_alone_put_it()
    {
        static (AppState State, WidgetInstance Tasks, SizingNotes Notes) Changed()
        {
            var state = Home();
            var tasks = WidgetInstance.Create(new WidgetId("tasks"), new FracRect(0.2, 0.2, 300 / 2560.0, 90 / 1440.0));
            state.Views[0].Add(tasks);
            var notes = new SizingNotes();
            notes.NoteAll(state);
            ((TasksConfig)tasks.Config).Density = Themia.Sdk.Items.ItemDensity.Regular;
            return (state, tasks, notes);
        }

        var alone = Changed();
        Assert.Equal(1, alone.Notes.Refit(alone.State, [Real]));

        var both = Changed();
        var before = Rects(both.State);
        Assert.Equal(0, both.Notes.Refit(both.State, [Provisional]));
        Assert.Equal(before, Rects(both.State));
        Assert.True(both.Notes.Waits(both.State));

        Assert.Equal(1, both.Notes.Refit(both.State, [Real]));
        Assert.False(both.Notes.Waits(both.State));
        Assert.Equal(Rects(alone.State), Rects(both.State));

        // What the gate stops: refitted at provisional metrics (a scale not yet the display's), the rect is not the real one
        // and never becomes it.
        var ungated = Changed();
        ungated.Notes.Refit(ungated.State, [Provisional with { DisplayScale = 2, Settled = true }]);
        ungated.Notes.Refit(ungated.State, [Real]);
        Assert.NotEqual(alone.Tasks.Rect, ungated.Tasks.Rect);

        // [S-19602] [S-19605] A display of another size shows a preview: the layout is refitted on its own grid's screen.
        var other = Changed();
        Assert.Equal(1, other.Notes.Refit(other.State, [OtherSize]));
        Assert.Equal(GridGeometry.GridDims(Real.Screen), other.State.Views[0].OnlyLayout().Grid);
    }

    [Fact]
    public void S14500_a_loaded_card_of_any_whole_cells_keeps_its_size()
    {
        // [S-14500] No kind steps: a forecast stored 170 tall (seventeen cells, five rows stretched) is noted as it is.
        var state = Home();
        var forecast = WidgetInstance.Create(new WidgetId("weatherForecast"), new FracRect(0.2, 0.2, 300 / 2560.0, 170 / 1440.0));
        state.Views[0].Add(forecast);
        var notes = new SizingNotes();
        notes.NoteAll(state);
        Assert.False(notes.Waits(state));

        Assert.Equal(0, notes.Refit(state, [Real]));
        Assert.Equal(170 / 1440.0, forecast.Rect.H, 9);
    }

    [Fact]
    public void S19605_a_widget_whose_view_no_display_shows_is_refitted_on_its_layouts_own_grid_at_once()
    {
        static (AppState State, WidgetInstance Tasks, SizingNotes Notes) Changed()
        {
            var state = Home();
            var tasks = WidgetInstance.Create(new WidgetId("tasks"), new FracRect(0.2, 0.2, 0.1, 90 / 1440.0));
            state.Views[0].Add(tasks);
            var notes = new SizingNotes();
            notes.NoteAll(state);
            ((TasksConfig)tasks.Config).Density = Themia.Sdk.Items.ItemDensity.Regular;
            return (state, tasks, notes);
        }

        // Shown nowhere: on its grid's own screen (2560 x 1440, no taskbar), as a display of exactly that would refit it.
        var nowhere = Changed();
        Assert.Equal(1, nowhere.Notes.Refit(nowhere.State, []));
        Assert.False(nowhere.Notes.Waits(nowhere.State));

        var own = Changed();
        Assert.Equal(1, own.Notes.Refit(own.State, [new SurfaceMetrics("home", new ScreenMetrics(2560, 1440), 1, Settled: true)]));
        Assert.Equal(own.Tasks.Rect, nowhere.Tasks.Rect);
        Assert.NotEqual(new FracRect(0.2, 0.2, 0.1, 90 / 1440.0), nowhere.Tasks.Rect);
    }
}
