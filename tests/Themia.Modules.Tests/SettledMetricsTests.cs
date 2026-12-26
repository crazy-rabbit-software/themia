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
    private static readonly SizeDip SmallCell = DesktopCell.Grid(DesktopIconSize.Small, DesktopIconLayout.Below);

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

        state.Views[0].IconSize = DesktopIconSize.Small;

        // Made on the 2560 x 1440 display, the boxes as they are.
        state.Views[0].Design.MadeOn(GridGeometry.GridDims(Real.Screen));
        return state;
    }

    private static List<FracRect> Rects(AppState state) => [.. state.Views[0].Design.Widgets.Select(w => w.Rect)];

    private static void Arrange(AppState state, SurfaceMetrics surface)
    {
        foreach (var (widget, rect) in DesktopGrid.Packs(state, [surface]))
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

        // [S-20891] A display of another size never arranges the design: it shows it scaled.
        var other = Home();
        Arrange(other, OtherSize);
        Assert.Equal(Rects(Home()), Rects(other));
    }
}
