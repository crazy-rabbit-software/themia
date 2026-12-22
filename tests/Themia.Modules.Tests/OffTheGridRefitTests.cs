using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-19620] Nothing stands off the grid, through a real kind's refit ([S-2447]): the owner's display, 3840 x 2160 at
/// 150 % (2560 x 1440 DIPs, 10-DIP cells), his dock 59 pixels on the right, Windows' taskbar 72 pixels at the foot, so the
/// visible desktop ends at 1392 DIPs, no row line.
/// </summary>
public sealed class OffTheGridRefitTests
{
    private static readonly ScreenMetrics DockRight = GridGeometry.DisplayScreen(new DeviceRect(0, 0, 3840, 2160), new DeviceRect(0, 0, 3781, 2088), 1.5);

    [Fact]
    public void S19620_a_list_that_grows_to_its_least_by_the_taskbar_stays_on_the_grid()
    {
        // A Tasks list at 1000,1290 300 x 90 DIPs (on the lines, clear of the taskbar) given the Regular rows, whose least is 120 ([S-20069]), grows past
        // 1392 and is kept clear of it: flush on 1392 its top would stand 2 DIPs (3 pixels) off the row lines.
        var widget = WidgetInstance.Create(new WidgetId("tasks"), new FracRect(1000.0 / 2560, 1290.0 / 1440, 300.0 / 2560, 90.0 / 1440));
        ((TasksConfig)widget.Config).Density = Themia.Sdk.Items.ItemDensity.Regular;

        Assert.True(SizeFit.Refit(widget, DockRight, 1));
        Assert.Equal(120, widget.Rect.H * 1440, 6);
        Assert.True(widget.Rect.Bottom * 1440 <= 1392, "clear of the taskbar");

        var (cols, rows) = GridGeometry.GridDims(DockRight);
        static bool OnLine(double frac, int lines) => Math.Abs((frac * lines) - Math.Round(frac * lines)) < 1e-6;
        var r = widget.Rect;
        Assert.True(
            OnLine(r.X, cols) && OnLine(r.Right, cols) && OnLine(r.Y, rows) && OnLine(r.Bottom, rows),
            FormattableString.Invariant($"off the grid: {r.X * 2560:0.###},{r.Y * 1440:0.###} {r.W * 2560:0.###} x {r.H * 1440:0.###} DIPs"));
    }
}
