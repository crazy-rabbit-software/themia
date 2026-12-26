using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Readings;

namespace Themia.Widget.ScreenTime;

/// <summary>
/// [S-11500] [S-22650] How long the day was, on the system widgets' card (<see cref="MeterFrame"/>): the facts are
/// <see cref="ScreenTimeFacts"/>'s. A click on a day's bar shows that day, again today. It joins the view's links: an app picked or pointed at
/// in Screen time apps is followed in the total's place ([S-11503]), a day selected in a calendar is the day shown ([S-11928]), a day
/// pointed at anywhere stands out among its bars ([S-24530]).
/// </summary>
internal sealed partial class ScreenTimeView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware, IWidgetKeys, IWidgetInset, IWidgetGroundAware
{
    private readonly ScreenTimeLinks _links;
    private readonly ScreenTimeDayNav _nav;

    /// <summary>[S-450] [S-3310] The tracker, the day, the app links and the dates: joined and left as one.</summary>
    private readonly ScreenTimeWiring _wiring;

    /// <summary>[S-450] The tracker, followed as every screen-time widget follows it.</summary>
    private readonly ScreenTimeFeed _feed;

    private readonly MeterFrame _frame;

    /// <summary>[S-22691] The apps' colours, from their icons.</summary>
    private readonly ScreenTimeColours _colours;
    private IWidgetSurface? _surface;
    private ScreenTimeConfig _config = new();

    /// <summary>The app followed, whose name the title bar has then.</summary>
    private string? _followed;

    public ScreenTimeView(IWidgetHost host)
    {
        _wiring = new ScreenTimeWiring(host, Render, Render, LinkTopics.HoveredApp, LinkTopics.SelectedApp);
        (_links, _nav, _feed) = (_wiring.Links, _wiring.Nav, _wiring.Feed);

        // [S-11928] A day selected on the view (a calendar's click) is the day shown.
        _wiring.FollowSelectedDay(LinkTopics.SelectedDate, static () => ScreenTimePeriod.Day);
        _colours = new ScreenTimeColours(this, Render);
        _frame = new MeterFrame(host, () => _followed is { } app ? [app] : ScreenTimeFacts.Titles);
        _frame.Picture.Marked = (element, key) =>
        {
            _days[element] = key;
            element.Tapped -= OnDay;
            element.Tapped += OnDay;
        };
        _frame.Picture.Unmarked = element => _days.Remove(element);

        // [S-24530] A bar is its day: the pointer on it points at the day, and the others step back for the one pointed at in another widget.
        _lights = new LinkLights(_dates, LinkTopics.HoveredDate);
        _frame.Picture.Linked = Link;
        _frame.Picture.Unlinked = _lights.Remove;
        Children.Add(_frame);
    }

    private readonly WidgetLinks _dates = new();
    private readonly LinkLights _lights;

    private void Link(FrameworkElement element, MeterMark mark)
    {
        LinkTie?[] day = [LinkTie.It(LinkTopics.HoveredDate, LocalDay.TryParse(mark.Of, out var on) ? new DateLink(on.Date) : null)];
        if (mark is MeterTarget)
        {
            _lights.Mark(element, day);
        }
        else
        {
            _lights.Echo(element, day);
        }
    }

    /// <summary>Each day drawn and its key.</summary>
    private readonly Dictionary<FrameworkElement, string> _days = [];

    /// <summary>[S-22652] A day's bar clicked: that day, or today again.</summary>
    private void OnDay(object sender, Microsoft.UI.Xaml.Input.TappedRoutedEventArgs args)
    {
        if (sender is FrameworkElement element && _days.TryGetValue(element, out var key) && LocalDay.TryParse(key, out var day))
        {
            args.Handled = true;
            if (_nav.Select(key == _nav.Pinned ? null : day.Date))
            {
                Render();
            }
        }
    }

    /// <summary>[S-454] The title bar's own, and back to today while a past day is shown.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [.. _frame.Actions, .. _nav.ContextActions];

    /// <summary>[S-20056] The body keeps the card's box and stands in from it itself.</summary>
    public ContentInset Inset => ContentInset.None;

    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _frame.Attach(_surface);
        _wiring.Attach(_surface);
        _dates.Join(_surface?.Links);
        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as ScreenTimeConfig ?? new ScreenTimeConfig();
        _frame.Use(_config.Head, ScreenTimeFacts.Drawn(_config.Style));
        Render();
    }

    public void ApplySize(WidgetArea area) => _frame.Size(area);

    public void Detach()
    {
        _frame.Detach();
        _lights.Clear();
        _dates.Leave();
        _wiring.Detach();
    }

    /// <summary>[S-454] Left / Right step the day.</summary>
    public bool WantsKeys => !_wiring.Detached;

    public bool HandleKey(WidgetKey key)
        => !_wiring.Detached && !RollUps.IsUp(_config.Head) && key is WidgetKey.Left or WidgetKey.Right && _nav.StepKey(key == WidgetKey.Right);

    private void Render()
    {
        if (_wiring.Detached)
        {
            return;
        }

        var facts = ScreenTimeFacts.Of(_feed.Source, _config.Style, _nav.Pinned, _links.Focus, apps => _colours.Of(apps, _feed.Source));
        _followed = facts.Title == ScreenTimeFacts.Titles[0] ? null : facts.Title;
        _frame.Show(facts);
        _frame.Relabel();
    }
}
