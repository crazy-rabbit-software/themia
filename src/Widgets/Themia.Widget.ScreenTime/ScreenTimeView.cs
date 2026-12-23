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
/// [S-11500] [S-11501] [S-19240] The period's screen time as one row item (<see cref="ScreenTimeReading"/>, WR-25, WR-30): the
/// day it reads or a window's average per day, the total as its value, a day's steps as its controls ([S-454]); drawn as its
/// style says (WR-85, WR-87), on the bases Disk's view draws on: the item alone (<see cref="ItemList"/>), or with the
/// window's days behind it or under it as the readings' graph (<see cref="ItemGraphFace"/>, <see cref="ScreenTimeDays"/>).
/// [S-11503] [S-3333] It joins the view's links: a focused app's time over the period, and its share, stand in place of the
/// total, its days in place of the days' totals.
/// </summary>
internal sealed partial class ScreenTimeView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware, IWidgetKeys, IWidgetInset, IWidgetGroundAware
{
    private readonly IWidgetHost _host;
    private readonly ScreenTimeLinks _links;
    private readonly ScreenTimeDayNav _nav;

    /// <summary>[S-450] [S-3310] The tracker, the day, the app links and the dates: joined and left as one.</summary>
    private readonly ScreenTimeWiring _wiring;

    /// <summary>[S-450] The tracker, followed as every screen-time widget follows it.</summary>
    private readonly ScreenTimeFeed _feed;

    /// <summary>[S-19240] What the style draws: the item alone (<see cref="_list"/>) or with its days' graph (<see cref="_graph"/>).</summary>
    private FrameworkElement? _shown;
    private ItemList? _list;
    private ItemGraphFace? _graph;
    private ItemGraphAt? _at;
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
        Use(_config);
    }

    /// <summary>[S-454] Back to today, while a past day is pinned.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => _nav.ContextActions;

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as ScreenTimeConfig ?? new ScreenTimeConfig();
        Use(_config);
        _wiring.Attach(_surface);
        Render();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as ScreenTimeConfig ?? new ScreenTimeConfig();
        Use(_config);
        Render();
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Lay();
    }

    /// <summary>[S-20056] The item keeps its sides' inset; with its graph, the graph keeps the card's box and the words move out.</summary>
    public ContentInset Inset => _list is null ? ContentInset.None : ContentInset.Rows;

    private WidgetGround _ground;

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        _ground = ground;
        Lay();
    }

    public void Detach() => _wiring.Detach();

    /// <summary>[S-454] Left / Right step the day (a day period).</summary>
    public bool WantsKeys => !_wiring.Detached && ScreenTimeReading.Steps(_config.Period) > 0;

    public bool HandleKey(WidgetKey key)
        => !_wiring.Detached && key is WidgetKey.Left or WidgetKey.Right && ScreenTimeReading.Steps(_config.Period) > 0 && _nav.StepKey(key == WidgetKey.Right);

    /// <summary>
    /// [S-19240] The base the config's style draws on, as Disk's view: the item base's item alone, or the same item over its
    /// days' graph or with it under it (<see cref="ItemGraphFace"/>); built once a style, the last one let go ([S-6005]).
    /// </summary>
    private void Use(ScreenTimeConfig config)
    {
        var at = config.GraphAt;
        if (_shown is not null && at == _at)
        {
            return;
        }

        _at = at;
        if (_shown is not null)
        {
            Children.Remove(_shown);
        }

        _list = null;
        _graph = null;
        if (at is { } place)
        {
            _graph = new ItemGraphFace(_host, place);

            // The card lights as the one item: its row does not light of its own.
            _graph.List.LightsItems = false;
            _shown = _graph;
        }
        else
        {
            _list = new ItemList(_host) { LightsItems = false, Alone = true };
            _shown = _list;
        }

        Children.Insert(0, _shown);
        Lay();
    }

    private void Lay()
    {
        if (!_area.IsMeasured)
        {
            return;
        }

        _list?.Size(_area);
        if (_graph is not null)
        {
            GraphEdges.Size(_graph, _area, _ground);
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
        var draw = new ItemDraw([], ScreenTimeReading.Shape(_config.Period));
        if (_graph is { } graph)
        {
            graph.Show([item], draw, [Days()]);
        }
        else
        {
            _list?.Show([item], draw);
        }
    }

    /// <summary>
    /// [S-3331] [S-3333] [S-15774] [S-19241] The window's days as the item's graph (a day period's are the week's, [S-3330]):
    /// each its total, or the focused app's seconds that day; with no recording the window's days empty
    /// (<see cref="NoRecording"/>), the item saying why.
    /// </summary>
    private ItemGraph Days()
    {
        var data = ScreenTimeData.Build(_feed.Source ?? NoRecording.Instance, ScreenTimeRules.ChartPeriod(_config.Period), null);
        var focus = data.Total > 0 ? _links.Focus : null;
        var values = ScreenTimeDays.Values(data.Range, data.Hidden, focus is { } app && app != ScreenTimeRules.OtherKey && data.Apps.Any(a => a.App == app) ? app : null);
        return ScreenTimeDays.Graph(values, ChartLooks.Effective(_config), recorded: _feed.Source is not null);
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
