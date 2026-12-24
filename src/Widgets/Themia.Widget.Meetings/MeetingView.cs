using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.Office;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Schedule;

namespace Themia.Widget.Meetings;

/// <summary>
/// [S-16960] [S-21900] One meeting on a card of its own: the next one or the one picked, how long until it first, then as the card grows its place,
/// who with, what comes after it, the day and the meetings that follow (<see cref="MeetingCard"/>, <see cref="MeetingWords"/>). It reads the
/// meeting widgets' one feed (<see cref="MeetingFeed"/> over <see cref="IWidgetHost.Office"/>, on the calendars' 5-minute poll and the accounts'
/// change event) and redraws every minute. A click on a meeting opens it in its calendar, Join joins it, the rest of the card opens nothing
/// ([S-2041], WR-113). A meeting lights for itself alone, for the same one pointed at elsewhere on the view too ([S-4825]).
/// </summary>
internal sealed partial class MeetingView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware, IWidgetGroundAware, IWidgetTopEdge, IWidgetInset
{
    private static readonly TimeSpan Poll = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);

    private readonly IWidgetHost _host;
    private readonly MeetingFace _face = new();
    private readonly MeetingThenView _then = new();
    private readonly DayTrackView _track = new();
    private readonly TextRuler _ruler = new();
    private readonly MeetingFeed _feed;
    private readonly WidgetLinks _links = new();
    private readonly LinkLights<EventLink> _lights;
    private readonly Dictionary<FrameworkElement, CalendarEvent> _rows = [];
    private readonly Dictionary<bool, Button> _joins = [];
    private IWidgetSurface? _surface;
    private MeetingConfig _config = new();
    private IDisposable? _poll;
    private IDisposable? _tick;
    private CalendarEvent? _shown;
    private bool _attached;

    /// <summary>[S-2050] The clock the meeting is read at: the real one, or a preview's sample moment.</summary>
    private Func<DateTimeOffset> _clock = static () => DateTimeOffset.Now;

    public MeetingView(IWidgetHost host)
    {
        _host = host;
        _feed = new MeetingFeed(() => _config);
        _feed.Changed += Render;
        _lights = new LinkLights<EventLink>(_links, LinkTopics.HoveredEvent);
        _face.Track = _track;
        _face.Then = _then;
        _face.ThenAs = _then.As;
        _face.Item.Tapped += (_, args) => args.Handled = Open(_shown);
        _then.Made = Hook;
        _then.Shown = Row;
        _then.Joined = row => Join(row.Event);
        Children.Add(_face);

        // The view has the whole card already: no top inset for the message to take back.
        _message.Margin = default;
        Children.Add(_message);
    }

    /// <summary>Refresh, as every calendar widget has, with the age of what is shown.</summary>
    public IReadOnlyList<WidgetAction> ContextActions
        => [new(Glyphs.Refresh, KitFreshness.RefreshLabel(Strings.Current, _feed.Outcomes, _clock()), () => _ = _feed.RefreshAsync(force: true))];

    public void Bind(IWidgetSurface surface) => _surface = surface;

    /// <summary>The card's arrangement is of its whole box.</summary>
    public bool OwnsTopEdge => true;

    /// <summary>[S-20055] What it keeps at its sides it leaves out itself on a transparent card: nothing for the card to take back.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>Transparent, its texts reach the card's sides.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        _face.Bare = ground == WidgetGround.Transparent;
        Render();
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as MeetingConfig ?? new MeetingConfig();
        _attached = true;
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _links.Join(_surface?.Links);
        _feed.Start();
        if (_surface is not { IsPreview: true })
        {
            _feed.Use(_host.Office is { } source ? new OfficeCalendarData(source) : null);
        }

        // [S-588] The poll fires once on subscribing: the first load; the minute redraws how long until it.
        _poll = ticker.Subscribe(Poll, () => _ = _feed.RefreshAsync(force: false));
        _tick = ticker.Subscribe(Minute, Render);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as MeetingConfig ?? new MeetingConfig();
        Render();
        _ = _feed.RefreshAsync(force: false);
    }

    /// <summary>The face lays itself in whatever box it gets.</summary>
    public void ApplySize(WidgetArea area)
    {
    }

    public void Detach()
    {
        if (!_attached)
        {
            return;
        }

        _attached = false;
        Strings.Changed -= OnLanguage;
        _poll?.Dispose();
        _poll = null;
        _tick?.Dispose();
        _tick = null;
        _feed.Stop();
        _lights.Clear();
        _links.Leave();
    }

    private void OnLanguage(Locale locale) => Render();

    /// <summary>[S-18673] The message in place of the face, and the kit's ways out for it (Accounts, Retry).</summary>
    private readonly MessageView _message = new();
    private KitStatePanel? _ways;

    /// <summary>
    /// [S-18673] The one rule over the kit's screen: an account to mend or a load that failed with nothing held is the message (its way out the
    /// kit's); loading keeps the face with why (WR-53), nothing coming is the quiet message ([S-21913]); no account at all is the card's Set up ([S-1862]). True when the
    /// message shows.
    /// </summary>
    private bool Stated(KitScreen screen)
    {
        var @case = MessageRules.Of(screen);
        var shown = screen.Kind != KitScreenKind.NoAccounts && @case is MessageCase.Problem or MessageCase.Setup;
        if (shown)
        {
            _ways ??= new KitStatePanel(Glyphs.Meeting, _host) { Retry = () => _ = _feed.RefreshAsync(force: true) };
            _message.Subject = MeetingsStr.Meetings_Single_Label.Text();
            _message.Show(_ways.Stated(screen));
        }
        else
        {
            _message.Hide();
        }

        _face.Visibility = shown ? Visibility.Collapsed : Visibility.Visible;
        return shown;
    }

    /// <summary>[S-16960] The meeting picked (else the next) on the card; none: why (WR-10).</summary>
    private void Render()
    {
        if (!_attached)
        {
            return;
        }

        var locale = Strings.Current;
        var now = _clock();
        // [S-3567] The named accounts signed in with calendars switched off say so, not that they are signed out.
        var screen = KitScreens.SwitchedOff(locale, _feed.Screen(locale), _config.AccountIds, [.. _host.AccountsSwitchedOff(HostFeatures.Calendar).Select(a => a.Id)]);
        if (Stated(screen))
        {
            return;
        }

        if (_surface is not { IsPreview: true } && screen.Kind == KitScreenKind.Items)
        {
            MeetingsSeen.Last = _feed.Events;
        }

        _lights.Clear();
        _rows.Clear();
        _shown = screen.Kind == KitScreenKind.Items ? MeetingItems.Pick(_feed.Events, _config, now) : null;
        if (_shown is not { } meeting)
        {
            _face.Join = null;
            ToolTipService.SetToolTip(_face.Item, null);
            if (screen.Kind is KitScreenKind.Items or KitScreenKind.Empty)
            {
                // [S-21913] Nothing coming is the message base's, as every empty list's.
                _message.Show(StatusKind.Empty, Glyphs.Meeting, MeetingsStr.Meeting_None.Text(locale), shorter: [Strings.Get(locale, Str.Message_Nothing)]);
                _face.Visibility = Visibility.Collapsed;
            }
            else
            {
                _face.Show(MeetingWords.Waiting(screen.Sentence));
            }

            return;
        }

        var scope = MeetingScope.Of(_feed, _config, now);
        var events = _feed.Events;
        var day = CalendarRules.StartDay(meeting, scope.Zone);
        _track.Show(DayTrack.Of(events, day, DaySpan.Of(events, [day], scope.Zone), now, scope.Zone, scope.Colour), axis: true);

        var then = MeetingWords.Then(meeting, events, scope);
        _then.Show(then, MeetingsStr.Meeting_Then.Text(locale), MeetingWords.MoreToday(then, scope), _face.Bare);
        var problems = KitFreshness.Lines(locale, _feed.Outcomes, now);
        _face.Join = MeetingWords.Joins(meeting, now) ? JoinButton(MeetingWords.Near(meeting, now)) : null;
        ToolTipService.SetToolTip(_face.Item, string.Join(Environment.NewLine, [MeetingItems.Tooltip(meeting, _config, scope), .. problems]));
        _lights.Row(_face.Item, CalendarShare.Key(meeting));
        _face.Show(MeetingWords.Of(meeting, events, _config, scope, JoinSize(), DayTrackView.HeightOf(axis: true), then, problems.Count > 0));
    }

    private (double Width, double Height) JoinSize()
        => (Math.Max(CardForms.Of(EventRowLayout.JoinWidth), _ruler.Wide(Str.Schedule_Join.Text(), FamilyType.Caption) + (2 * FamilySpace.S2)), CardForms.Of(EventRowLayout.JoinHeight));

    /// <summary>The Join of its look: a button's style is set once, so the plain one and the one in the accent are two.</summary>
    private Button JoinButton(bool near) => _joins.TryGetValue(near, out var button) ? button : _joins[near] = ScheduleParts.Join(near, () => Join(_shown));

    /// <summary>A row of the meetings after it: its click opens the meeting it shows then.</summary>
    private void Hook(FrameworkElement item) => item.Tapped += (_, args) => args.Handled = Open(_rows.GetValueOrDefault(item));

    private void Row(FrameworkElement item, CalendarEvent meeting)
    {
        if (_rows.TryGetValue(item, out var held) && CalendarShare.Key(held).Equals(CalendarShare.Key(meeting)))
        {
            return;
        }

        _rows[item] = meeting;
        ToolTipService.SetToolTip(item, MeetingItems.Tooltip(meeting, _config, MeetingScope.Of(_feed, _config, _clock())));
        _lights.Row(item, CalendarShare.Key(meeting));
    }

    /// <summary>[S-16948] Join: the meeting's link through the host's launcher; a render joins nothing.</summary>
    private void Join(CalendarEvent? meeting)
    {
        if (!_host.IsPreview && _surface is not { EditMode: true } && meeting?.JoinUrl is { } link)
        {
            _host.Launcher.OpenMeetingLink(link);
        }
    }

    /// <summary>[S-1268] A click on a meeting opens it in its calendar, as a calendar widget's does. True when something was opened.</summary>
    private bool Open(CalendarEvent? meeting)
    {
        if (meeting is null || _host.IsPreview || _surface is { EditMode: true })
        {
            return false;
        }

        ProviderId? provider = _feed.Providers.TryGetValue(meeting.AccountId, out var known) ? known : null;
        if (CalendarLinks.Open(meeting, provider, provider == HostProviders.Microsoft && _host.Launcher.OutlookInstalled) is not { } link)
        {
            return false;
        }

        _host.Launcher.OpenCalendarLink(link);
        return true;
    }
}
