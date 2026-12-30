using Themia.App.Services.Files;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.App.Services;

/// <summary>
/// [S-24800]..[S-24803] The desktop icons of each view and display, carried out. The rules are Core's (<see cref="DesktopViews"/>).
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>The primary display's metrics (else the first live display's): where a view no display shows is laid out.</summary>
    private ScreenMetrics DeskPrimaryScreen
        => (_windows.FirstOrDefault(w => w.IsAlive && w.Monitor.IsPrimary) ?? _windows.FirstOrDefault(w => w.IsAlive))?.Metrics ?? default;

    /// <summary>
    /// [S-19605] The metrics <paramref name="layout"/> is laid out on (<see cref="ArrangementMetricsOf"/>): the display's that shows
    /// it, else the screen it was made on, so what is written there stays on its own lines.
    /// </summary>
    private ScreenMetrics DeskScreenOf(Arrangement layout) => ArrangementMetricsOf(layout).Screen;

    /// <summary>[S-24803] Show the desktop's icons on a display, or none of them (its card's switch, the desktop's View menu).</summary>
    public void ShowDesktopIcons(string displayId, bool on)
    {
        Mutate(state => DesktopViews.ShowIcons(state, displayId, on));
        SettingsOutdated?.Invoke();
    }
}
