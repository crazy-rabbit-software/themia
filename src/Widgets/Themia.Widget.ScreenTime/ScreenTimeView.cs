using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;

namespace Themia.Widget.ScreenTime;

/// <summary>
/// [S-11500] [S-21144] How long today was, and whether that is usual: the words are <see cref="ScreenTimeShown"/>'s, what stands
/// where <see cref="ScreenTimeArrangement"/>'s, drawn by <see cref="ScreenTimeFaceView"/> under the lists' title bar. It joins the
/// view's links: an app picked or pointed at in Screen time apps is followed in the total's place ([S-11503]), a day selected in a
/// calendar is the day shown ([S-11928]).
/// </summary>
internal sealed partial class ScreenTimeView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware, IWidgetKeys, IWidgetInset, IWidgetGroundAware
{
    private readonly ScreenTimeLinks _links;
    private readonly ScreenTimeDayNav _nav;

    /// <summary>[S-450] [S-3310] The tracker, the day, the app links and the dates: joined and left as one.</summary>
    private readonly ScreenTimeWiring _wiring;

    /// <summary>[S-450] The tracker, followed as every screen-time widget follows it.</summary>
    private readonly ScreenTimeFeed _feed;

    private readonly HeadFrame _frame = new();
    private readonly ScreenTimeBarTrail _trail;
    private readonly ScreenTimeFaceView _face = new();
    private readonly FaceRuler _ruler = new();

    private IWidgetSurface? _surface;
    private ScreenTimeConfig _config = new();
    private ScreenTimeShown _shown = ScreenTimeShown.Off(ScreenTimePeriod.Day);
    private WidgetArea _card;
    private WidgetArea _body;
    private WidgetGround _ground;

    public ScreenTimeView(IWidgetHost host)
    {
        _wiring = new ScreenTimeWiring(host, Render, Render, LinkTopics.HoveredApp, LinkTopics.SelectedApp);
        (_links, _nav, _feed) = (_wiring.Links, _wiring.Nav, _wiring.Feed);

        // [S-11928] A day selected on the view (a calendar's click) is the day a Day period shows.
        _wiring.FollowSelectedDay(LinkTopics.SelectedDate, () => _config.Period);

        _trail = new ScreenTimeBarTrail(_nav);
        _frame.Head.Searchable = false;
        _frame.Head.Trail = _trail.Parts;
        _frame.Titled(static () => ScreenTimeShown.Title);
        _frame.Least(static () => ScreenTimeArrangement.Least);
        _frame.Add(_face);
        _frame.BodySized = Lay;
        Children.Add(_frame);
    }

    /// <summary>[S-454] The title bar's own, and back to today while a past day is pinned.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [.. _frame.Actions, .. _nav.ContextActions];

    /// <summary>[S-20056] On a transparent card the face itself drops its inset, at every size: nothing for the card to take back.</summary>
    public ContentInset Inset => ContentInset.None;

    public void ApplyGround(WidgetGround ground)
    {
        _ground = ground;
        _frame.Ground = ground;
        _frame.Apart = ground == WidgetGround.Transparent;
        Lay(_body);
    }

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as ScreenTimeConfig ?? new ScreenTimeConfig();
        _frame.Attach(_surface);
        _frame.Show(_config.Head);
        _wiring.Attach(_surface);
        Render();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as ScreenTimeConfig ?? new ScreenTimeConfig();
        _frame.Show(_config.Head);
        Render();
    }

    public void ApplySize(WidgetArea area)
    {
        _card = area;
        Lay(_frame.Size(area));
    }

    public void Detach()
    {
        _frame.Detach();
        _wiring.Detach();
    }

    private bool Steps => ScreenTimeRules.ClampPeriod(_config.Period) == ScreenTimePeriod.Day;

    /// <summary>[S-454] Left / Right step the day (a day period).</summary>
    public bool WantsKeys => !_wiring.Detached && Steps;

    public bool HandleKey(WidgetKey key)
        => !_wiring.Detached && !_frame.TakesNoKeys && Steps && key is WidgetKey.Left or WidgetKey.Right && _nav.StepKey(key == WidgetKey.Right);

    private void Render()
    {
        if (_wiring.Detached)
        {
            return;
        }

        _frame.Retitle();
        _trail.Retext();
        _shown = _feed.Source is { } source
            ? ScreenTimeShown.Of(source, _config.Period, _nav.Pinned, _links.Focus)
            : ScreenTimeShown.Off(ScreenTimeRules.ClampPeriod(_config.Period));
        Lay(_body);
    }

    /// <summary>The face in the slot beside the title bar.</summary>
    private void Lay(WidgetArea body)
    {
        _body = body;
        if (!body.IsMeasured)
        {
            return;
        }

        var end = ScreenTimeArrangement.Bar(_shown, _card.Width, _ruler.Wide(_frame.Head.Title, FamilyType.BodyStrong), _ruler.Wide);
        _trail.Show(end.Words, end.App is not null, end.Words, end.App?.Path, end.Steps);

        // The slot begins one inset under the card's top edge, which the frame takes back.
        _face.Show(ScreenTimeArrangement.Arrange(_shown, body.Width, body.Height + FamilySpace.Inset, body.Height < _card.Height, _ground == WidgetGround.Transparent, _ruler.Wide));
    }
}
