using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.ScreenTime;

/// <summary>
/// [S-3331] [S-11505] The window's days on the one chart (<see cref="Chart"/>, <see cref="ScreenTimeBars"/>): a column per day,
/// the plot the card's whole box. [S-3333] It follows the view's links: a focused app's seconds per day stand in place of the
/// totals. [S-15774] No recording keeps the chart: the window's days empty, why as its caption.
/// </summary>
internal sealed partial class ScreenTimeBarsView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetTopEdge
{
    private readonly ScreenTimeLinks _links;

    /// <summary>[S-450] [S-3310] The tracker and the app links: joined and left as one.</summary>
    private readonly ScreenTimeWiring _wiring;

    /// <summary>[S-450] The tracker, followed as every screen-time widget follows it.</summary>
    private readonly ScreenTimeFeed _feed;
    private readonly Chart _chart = new();

    private IWidgetSurface? _surface;
    private ScreenTimeConfig _config = new();

    public ScreenTimeBarsView(IWidgetHost host)
    {
        _wiring = new ScreenTimeWiring(host, Render, Render, LinkTopics.HoveredApp, LinkTopics.SelectedApp);
        (_links, _feed) = (_wiring.Links, _wiring.Feed);
        Children.Add(_chart);
    }

    /// <summary>[S-11505] The plot reaches the card's top edge.</summary>
    public bool OwnsTopEdge => true;

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as ScreenTimeConfig ?? new ScreenTimeConfig();
        _wiring.Attach(_surface);
        Render();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as ScreenTimeConfig ?? new ScreenTimeConfig();
        Render();
    }

    public void Detach() => _wiring.Detach();

    private void Render()
    {
        if (_wiring.Detached)
        {
            return;
        }

        var period = ScreenTimeRules.ChartPeriod(_config.Period);
        var data = ScreenTimeData.Build(_feed.Source ?? NoRecording.Instance, period, null);
        var focus = data.Total > 0 ? _links.Focus : null;
        var values = ScreenTimeBars.Values(data.Range, data.Hidden, focus is { } app && app != ScreenTimeRules.OtherKey && data.Apps.Any(a => a.App == app) ? app : null);
        var caption = _feed.Source is null
            ? Str.WidgetsC_ScreenTime_NotRecording.Text()
            : data.Total <= 0 ? Str.WidgetsC_ScreenTime_NoActivityPeriod.Text() : string.Empty;
        var count = data.Range.Count;
        var ends = count == 0
            ? new ChartEnds(string.Empty, string.Empty)
            : new ChartEnds(ScreenTimeBars.End(Strings.Current, data.Range[0].Date, count), ScreenTimeBars.End(Strings.Current, data.Range[count - 1].Date, count));
        _chart.Show(size => ScreenTimeBars.Chart(values, ends, caption, size.Width));
    }
}

/// <summary>
/// [S-15774] What the bars draw with no recording at all (WR-10: the widget keeps its face and says why): the window's days as
/// days with nothing in them, ending today, read by the same rules as a real history.
/// </summary>
internal sealed class NoRecording : IScreenTimeSource
{
    public static NoRecording Instance { get; } = new();

    public LocalDay Today => LocalDay.From(DateTimeOffset.Now);

    public ScreenTimePreferences Preferences { get; } = new ScreenTimePreferences();

    public event Action? Changed
    {
        add { }
        remove { }
    }

    public ScreenTimeDay Day(string? date) => new(date ?? Today.Key, 0, [], 0);

    public IReadOnlyList<ScreenTimeDay> Range(int days)
    {
        var today = Today;
        return [.. Enumerable.Range(0, Math.Max(0, days)).Select(back => Day(today.AddDays(back - days + 1).Key))];
    }

    public void SetPreferences(ScreenTimePreferences preferences)
    {
        // ignore: with no recording there is nothing to keep preferences for
    }
}
