using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Glyphs = Themia.App.Shell.Glyphs;

namespace Themia.Widget.ScreenTime;

/// <summary>
/// [S-11500] [S-11501] [S-17410] The period's screen time as one row item (<see cref="ScreenTimeReading"/>, WR-25, WR-30): the
/// day it reads or a window's average per day, the total as its value, a day's steps as its controls ([S-454]); drawn as its
/// style says (WR-85): the item alone (<see cref="ItemFace"/>), or with the window's days under it on the one chart
/// (<see cref="ScreenTimeBars"/>, [S-3331]). [S-11503] [S-3333] It joins the view's links: a focused app's time over the
/// period, and its share, stand in place of the total, its days in place of the days' totals.
/// </summary>
internal sealed partial class ScreenTimeView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware, IWidgetKeys
{
    private readonly IWidgetHost _host;
    private readonly ScreenTimeLinks _links;
    private readonly ScreenTimeDayNav _nav;

    /// <summary>[S-450] [S-3310] The tracker, the day, the app links and the dates: joined and left as one.</summary>
    private readonly ScreenTimeWiring _wiring;

    /// <summary>[S-450] The tracker, followed as every screen-time widget follows it.</summary>
    private readonly ScreenTimeFeed _feed;

    /// <summary>[S-11500] The one item on the row base, on the card's top edge.</summary>
    private readonly ItemFace _face;

    /// <summary>[S-3331] The window's days under the item (Graph below), or null (the number alone).</summary>
    private Chart? _days;
    private WidgetArea _area;

    private IWidgetSurface? _surface;
    private ScreenTimeConfig _config = new();
    private ScreenTimeData? _data;
    private IReadOnlyList<ScreenTimeSegment> _segments = [];

    public ScreenTimeView(IWidgetHost host)
    {
        _host = host;
        _wiring = new ScreenTimeWiring(host, Render, ApplyFocus, LinkTopics.HoveredApp, LinkTopics.SelectedApp);
        (_links, _nav, _feed) = (_wiring.Links, _wiring.Nav, _wiring.Feed);

        // [S-11928] A day selected on the view (a calendar's click) is the day a Day period shows.
        _wiring.FollowSelectedDay(LinkTopics.SelectedDate, () => _config.Period);
        _face = new ItemFace(host);
        _face.List.Arrangement = ItemStyle.List;
        _face.List.Alone = true;

        // The card lights as the one item: its row does not light of its own.
        _face.List.LightsItems = false;
        RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        RowDefinitions.Add(new RowDefinition { Height = new GridLength(0) });
        Children.Add(_face);
    }

    /// <summary>[S-454] Back to today, while a past day is pinned.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => _nav.ContextActions;

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as ScreenTimeConfig ?? new ScreenTimeConfig();
        Use(_config.Style);
        _wiring.Attach(_surface);
        Render();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as ScreenTimeConfig ?? new ScreenTimeConfig();
        Use(_config.Style);
        Render();
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Lay();
    }

    public void Detach() => _wiring.Detach();

    /// <summary>[S-454] Left / Right step the day (a day period).</summary>
    public bool WantsKeys => !_wiring.Detached && ScreenTimeReading.Steps(_config.Period) > 0;

    public bool HandleKey(WidgetKey key)
        => !_wiring.Detached && key is WidgetKey.Left or WidgetKey.Right && ScreenTimeReading.Steps(_config.Period) > 0 && _nav.StepKey(key == WidgetKey.Right);

    /// <summary>[S-17410] The days' chart under the item for Graph below, built once; let go for the number ([S-6005]).</summary>
    private void Use(ScreenTimeStyle style)
    {
        var below = style == ScreenTimeStyle.GraphBelow;
        if (below == _days is not null)
        {
            return;
        }

        if (_days is { } days)
        {
            Children.Remove(days);
            _days = null;
        }

        if (below)
        {
            _days = new Chart();
            SetRow(_days, 1);
            Children.Add(_days);
        }

        Lay();
    }

    /// <summary>[S-17410] The item keeps its one row from the card's top; the days take the rest down to its foot.</summary>
    private void Lay()
    {
        if (_days is null)
        {
            RowDefinitions[0].Height = new GridLength(1, GridUnitType.Star);
            RowDefinitions[1].Height = new GridLength(0);
            if (_area.IsMeasured)
            {
                _face.Size(_area);
            }

            return;
        }

        // The item's own height, as the sizing counts it (ScreenTimeBars.Sizing): the chart starts on its foot. The item
        // stands on the card's top edge, over the top inset the card gives the view (ListEdge), so its row here is that less.
        var row = ScreenTimeReading.Sizing(_config.Period).Natural.Height;
        RowDefinitions[0].Height = new GridLength(Math.Max(0, row + ListEdge.Margin.Top));
        RowDefinitions[1].Height = new GridLength(1, GridUnitType.Star);
        if (_area.IsMeasured)
        {
            _face.Size(_area with { Height = Math.Min(_area.Height, row) });
        }
    }

    private void Render()
    {
        if (_wiring.Detached)
        {
            return;
        }

        _nav.Update(_config.Period);
        if (_feed.Source is null)
        {
            _data = null;
            _segments = [];
            Show(ScreenTimeReading.Total(ScreenTimeRules.ClampPeriod(_config.Period) != ScreenTimePeriod.Day, null, 1, DayLabel(), Steps()));
            return;
        }

        _data = ScreenTimeData.Build(_feed.Source, _config.Period, _nav.Pinned);
        _segments = _data.Total <= 0 ? [] : ScreenTimeRules.Segments(_data.Apps, _data.Total, ScreenTimeRules.DrawingApps, Str.Screentime_Other.Text());
        ApplyFocus();
    }

    /// <summary>[S-11503] [S-3333] The total's item and its days, or the focused app's.</summary>
    private void ApplyFocus()
    {
        if (_wiring.Detached || _data is not { } data)
        {
            return;
        }

        var part = ScreenTimeRules.FocusPart(_links.Focus, _segments, data.Apps);
        Show(part is not null && _segments.FirstOrDefault(s => s.Key == part) is { } focused
            ? ScreenTimeReading.Focused(focused, data.Total, Steps())
            : ScreenTimeReading.Total(data.Window, data.Total, data.Days, DayLabel(), Steps()));
    }

    private void Show(Item item)
    {
        _face.Show(item, new ItemDraw([], ScreenTimeReading.Shape(_config.Period)));
        ShowDays();
    }

    /// <summary>
    /// [S-3331] [S-3333] [S-15774] The window's days under the item (a day period's are the week's, [S-3330]): each its total, or
    /// the focused app's seconds that day; with no recording the window's days empty (<see cref="NoRecording"/>), the item
    /// saying why.
    /// </summary>
    private void ShowDays()
    {
        if (_days is not { } chart)
        {
            return;
        }

        var data = ScreenTimeData.Build(_feed.Source ?? NoRecording.Instance, ScreenTimeRules.ChartPeriod(_config.Period), null);
        var focus = data.Total > 0 ? _links.Focus : null;
        var values = ScreenTimeBars.Values(data.Range, data.Hidden, focus is { } app && app != ScreenTimeRules.OtherKey && data.Apps.Any(a => a.App == app) ? app : null);
        var count = data.Range.Count;
        var ends = count == 0
            ? new ChartEnds(string.Empty, string.Empty)
            : new ChartEnds(ScreenTimeBars.End(Strings.Current, data.Range[0].Date, count), ScreenTimeBars.End(Strings.Current, data.Range[count - 1].Date, count));
        chart.Show(size => ScreenTimeBars.Chart(values, ends, string.Empty, size.Width));
    }

    /// <summary>[S-454] The day shown: "Today", "Yesterday" or its date.</summary>
    private string DayLabel() => ScreenTimeRules.DayLabel(_nav.Pinned, _nav.Today?.Invoke() ?? LocalDay.From(DateTimeOffset.Now));

    /// <summary>[S-454] A day's two steps as the item's controls, each off where it cannot go (past today, past the history).</summary>
    private IReadOnlyList<ItemControl> Steps()
    {
        if (ScreenTimeReading.Steps(_config.Period) == 0)
        {
            return [];
        }

        var today = _nav.Today?.Invoke() ?? LocalDay.From(DateTimeOffset.Now);
        return
        [
            new ItemControl(Glyphs.ChevronLeft, Str.Screentime_PrevDay.Text(), () => _nav.StepKey(false), ScreenTimeRules.CanGoBack(_nav.Pinned, today)),
            new ItemControl(Glyphs.ChevronRight, Str.Screentime_NextDay.Text(), () => _nav.StepKey(true), _nav.Pinned is not null),
        ];
    }
}

/// <summary>
/// [S-15774] What the days draw with no recording at all (WR-10: the widget keeps its face; the item says why): the window's
/// days as days with nothing in them, ending today, read by the same rules as a real history.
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
