using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-19605] What writes geometry takes each layout's metrics by one rule: a display showing it, else its own grid's screen.</summary>
public sealed class LayoutScreensTests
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
            var layout = new Arrangement(view);
            layout.Bind(grid);
            view.AddLayout(layout);
        }

        var state = AppState.CreateDefault();
        state.Views.Clear();
        state.Views.Add(view);
        state.ActiveViewId = view.Id;
        return (state, view);
    }

    [Fact]
    public void S19605_each_layout_takes_its_metrics_by_the_one_rule()
    {
        var (_, view) = Home();

        Assert.Equal(new ArrangementMetrics(Real.Screen, 1, Settled: true), ArrangementScreens.Of(view.Layouts[0], [Real]));
        Assert.Equal(new ArrangementMetrics(Real.Screen, 1, Settled: false), ArrangementScreens.Of(view.Layouts[0], [Provisional]));
        Assert.Equal(new ArrangementMetrics(new ScreenMetrics(1920, 1080), 1, Settled: true), ArrangementScreens.Of(view.Layouts[1], [Real]));
        Assert.Equal(ArrangementScreens.Unshown(view.Layouts[0]), ArrangementScreens.Of(view.Layouts[0], [Real with { ViewId = "work" }]));

        // [S-19602] A display shows the layout of its own grid: one of 1920 x 1080 the second, not the first.
        var wide = Real with { Screen = new ScreenMetrics(1925, 1084) };
        Assert.Equal(new ArrangementMetrics(wide.Screen, 1, Settled: true), ArrangementScreens.Of(view.Layouts[1], [wide]));
        Assert.Equal(ArrangementScreens.Unshown(view.Layouts[0]), ArrangementScreens.Of(view.Layouts[0], [wide]));
        Assert.True(ArrangementScreens.Shows(wide, view.Layouts[1]));
        Assert.False(ArrangementScreens.Shows(wide, view.Layouts[2]));
    }
}
