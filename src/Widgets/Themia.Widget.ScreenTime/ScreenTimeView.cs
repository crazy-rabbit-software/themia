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
using Themia.Sdk.WinUI.Items;
using Glyphs = Themia.App.Shell.Glyphs;

namespace Themia.Widget.ScreenTime;

/// <summary>
/// [S-11500] [S-11501] The period's screen time as one row item (<see cref="ScreenTimeReading"/>, WR-25, WR-30): the day it
/// reads or a window's average per day, the total as its value, a day's steps as its controls ([S-454]). [S-11503] It joins
/// the view's links: a focused app's time over the period, and its share, stand in place of the total.
/// </summary>
internal sealed partial class ScreenTimeView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware, IWidgetKeys
{
    private readonly ScreenTimeLinks _links;
    private readonly ScreenTimeDayNav _nav;

    /// <summary>[S-450] [S-3310] The tracker, the day, the app links and the dates: joined and left as one.</summary>
    private readonly ScreenTimeWiring _wiring;

    /// <summary>[S-450] The tracker, followed as every screen-time widget follows it.</summary>
    private readonly ScreenTimeFeed _feed;

    /// <summary>[S-11500] The one item on the row base.</summary>
    private readonly ItemFace _face;

    private IWidgetSurface? _surface;
    private ScreenTimeConfig _config = new();
    private ScreenTimeData? _data;
    private IReadOnlyList<ScreenTimeSegment> _segments = [];

    public ScreenTimeView(IWidgetHost host)
    {
        _wiring = new ScreenTimeWiring(host, Render, ApplyFocus, LinkTopics.HoveredApp, LinkTopics.SelectedApp);
        (_links, _nav, _feed) = (_wiring.Links, _wiring.Nav, _wiring.Feed);

        // [S-11928] A day selected on the view (a calendar's click) is the day a Day period shows.
        _wiring.FollowSelectedDay(LinkTopics.SelectedDate, () => _config.Period);
        _face = new ItemFace(host);
        _face.List.Arrangement = Themia.Sdk.Items.ItemStyle.List;
        _face.List.Alone = true;

        // The card lights as the one item: its row does not light of its own.
        _face.List.LightsItems = false;
        Children.Add(_face);
    }

    /// <summary>[S-454] Back to today, while a past day is pinned.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => _nav.ContextActions;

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

    public void ApplySize(WidgetArea area) => _face.Size(area);

    public void Detach() => _wiring.Detach();

    /// <summary>[S-454] Left / Right step the day (a day period).</summary>
    public bool WantsKeys => !_wiring.Detached && ScreenTimeReading.Steps(_config.Period) > 0;

    public bool HandleKey(WidgetKey key)
        => !_wiring.Detached && key is WidgetKey.Left or WidgetKey.Right && ScreenTimeReading.Steps(_config.Period) > 0 && _nav.StepKey(key == WidgetKey.Right);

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

    /// <summary>[S-11503] The total's item, or the focused app's.</summary>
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

    private void Show(Item item) => _face.Show(item, new ItemDraw([], ScreenTimeReading.Shape(_config.Period)));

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
