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
using Themia.Sdk.Bases.Head;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Lists;

namespace Themia.Widget.Meetings;

/// <summary>
/// [S-16961] The meetings of the chosen calendars on the item base (<see cref="ItemKit"/>, [S-16958]): the kit's binding keeps
/// the feed's screens (no account, loading, a problem, nothing in this time) and the stale rule, the items are
/// <see cref="MeetingItems"/>'s in the config's arrangement. It reads the meeting widgets' one feed for the days its reach
/// asks (back for the past ones) and redraws every minute. A click opens a meeting in its calendar, Join joins it.
/// </summary>
internal sealed partial class MeetingsView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware, IWidgetKeys, IWidgetGrounds
{
    private static readonly TimeSpan Poll = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);

    /// <summary>The Open action's id: the view opens the meeting in its calendar.</summary>
    private const string OpenId = "open";

    /// <summary>The Join action's id.</summary>
    private const string JoinId = "join";

    private readonly IWidgetHost _host;
    private readonly KitBinding _binding;

    /// <summary>[S-20433] The head (its title, the search over the meetings' subjects) and the list beside it.</summary>
    private readonly HeadFrame _frame = new();

    /// <summary>[S-21924] What the widget says where its card is too small for a list.</summary>
    private readonly ListFaceView _small = new();

    private readonly MeetingSource _source;
    private readonly MeetingFeed _feed;
    private IWidgetSurface? _surface;
    private IDisposable? _poll;
    private MeetingsConfig _config = new();
    private bool _attached;

    /// <summary>[S-2050] The clock the items read: the real one, or a preview's sample moment.</summary>
    private Func<DateTimeOffset> _clock = static () => DateTimeOffset.Now;

    public MeetingsView(IWidgetHost host)
    {
        _host = host;
        _feed = new MeetingFeed(() => _config, Window);
        _source = new MeetingSource(this);
        var kit = new ItemKit(host, Map, MeetingItems.Parts, () => _config, action: true)
        {
            Acted = item => Join(item),
            CanOpen = () => _surface is not { EditMode: true } && !_host.IsPreview,

            // Meetings are read in time order: one column at every width.
            Flow = ItemFlow.One,
        };
        kit.List.Fields = MeetingItems.Fields(Strings.Current);
        kit.List.PartTitle = part => MeetingItems.PartName(part, Strings.Current);
        kit.List.GroundsChanged += () => GroundsChanged?.Invoke();
        _binding = new KitBinding(host, Spec(), Actions, Run)
        {
            Arranged = kit,
            Decorate = LinkRow,
            Redrawing = ForgetRows,
        };

        _frame.Head.Searched += query => _binding.Query = query;
        _frame.Head.PickFirst = () => kit.List.Point(0);
        _frame.Titled(static () => MeetingsStr.Meetings_List_Label.Text());
        _frame.GroundsChanged += () => GroundsChanged?.Invoke();
        _frame.BodySized = _binding.Size;
        _frame.Over(kit.List);
        _frame.SmallFace(_small, static size => !HeadForms.IsList(size.Width, size.Height));
        _frame.Message(_binding.State);
        Children.Add(_frame);

        // [S-20434] Rolled up, the head says how many of its meetings are left today; open, the phrase at its end says for how long ([S-21923]).
        _binding.Drawn += () =>
        {
            _frame.Head.Overview(Glyphs.Calendar, _source.LeftToday, static n => MeetingsStr.Meetings_Head_Today.Format(("count", LocaleFormat.Integer(n))));
            _frame.Head.Phrase = ItemFact.Of(_source.Phrase);
            _frame.Head.PhraseFigure = ItemFact.Of(_source.PhraseFigure) ?? HeadPhrase.Count(_frame.Head.Phrase);
            _small.Show(_source.Face);
        };
        _binding.Status.Place(this);
    }

    /// <inheritdoc />
    public event Action? GroundsChanged;

    /// <summary>[S-20054] Transparent, its items stand apart as cards of their own.</summary>
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <summary>[S-16640] While they stand apart, every meeting's box (beside the head).</summary>
    public IReadOnlyList<Themia.Core.Geometry.DipRect>? Grounds => _frame.Grounds(_binding.Arranged!.List.Grounds);

    /// <summary>The head's own, and Refresh, with the age of what is on screen, as every calendar widget has.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [.. _frame.Actions, .. _binding.CardActions];

    public bool WantsKeys => _binding.WantsKeys;

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as MeetingsConfig ?? new MeetingsConfig();
        _binding.Arranged!.List.Cells = _config.Cells();
        _attached = true;
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _frame.Attach(_surface);
        _frame.Show(_config.Head);
        _feed.Start();
        if (_surface is not { IsPreview: true })
        {
            _feed.Use(_host.Office is { } source ? new OfficeCalendarData(source) : null);
        }

        _links.Join(_surface?.Links);

        // [S-588] The poll fires once on subscribing: the first load; the minute redraws the starts.
        _poll = ticker.Subscribe(Poll, () => _ = _feed.RefreshAsync(force: false));
        _binding.Attach(ticker, _source, _config, Minute);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as MeetingsConfig ?? new MeetingsConfig();
        _binding.Arranged!.List.Cells = _config.Cells();
        _frame.Show(_config.Head);
        if (_attached)
        {
            _binding.Apply(_source, _config, Minute, show: false);
            _ = _feed.RefreshAsync(force: false);
        }
    }

    public void ApplySize(WidgetArea area) => _binding.Size(_frame.Size(area));

    private void OnLanguage(Locale locale)
    {
        _binding.Arranged!.List.Fields = MeetingItems.Fields(locale);
        _frame.Relabel();
    }

    public bool HandleKey(WidgetKey key) => !_frame.TakesNoKeys && _binding.HandleKey(key);

    public void Detach()
    {
        if (!_attached)
        {
            return;
        }

        _attached = false;
        Strings.Changed -= OnLanguage;
        _frame.Detach();
        _links.Leave();
        _poll?.Dispose();
        _poll = null;
        _feed.Stop();
        _binding.Dispose();
    }

    /// <summary>[S-16962] The days the feed asks for: from yesterday (one still under way) ahead, back as far as the reach for the past.</summary>
    private (DateOnly First, DateOnly Last) Window(DateOnly today)
    {
        var days = _config.EffectiveDays;
        return _config.When == MeetingWhen.Future ? (today.AddDays(-1), today.AddDays(days)) : (today.AddDays(1 - days), today.AddDays(days));
    }

    /// <summary>[S-16961] The kit's spec: its one-line rows are the item base's; nothing in this time says which.</summary>
    private KitSpec Spec() => new(
        KitRowLook.Line,
        KitShow.When,
        static () => Str.Calendar_NoTitle.Text(),
        () => _config.When == MeetingWhen.Past ? MeetingsStr.Meetings_None_Past.Text() : _config.AfterNext ? MeetingsStr.UpNext_None.Text() : MeetingsStr.Meeting_None.Text(),
        KitTime.None);

    /// <summary>A kit item as its meeting's item.</summary>
    private Themia.Sdk.Items.Item Map(KitItem item, DateTimeOffset now)
        => MeetingItems.Item(_source.RowOf(item.Id), MeetingScope.Of(_feed, _config, now), _source.HeadingOf(item.Id));

    /// <summary>[S-1268] A meeting's menu: Open in its calendar, Join where it has a link.</summary>
    private IReadOnlyList<KitAction> Actions(KitItem item)
    {
        var actions = new List<KitAction> { new(KitActionKind.Open, Str.Common_Open.Text(), KitIcon.Event, Id: OpenId) };
        if (_source.MeetingOf(item.Id) is { JoinUrl: not null } meeting && meeting.End > _clock())
        {
            actions.Add(new KitAction(KitActionKind.Change, MeetingsStr.Meeting_Join.Text(), KitIcon.App, Id: JoinId));
        }

        return actions;
    }

    private void Run(KitItem item, KitAction action)
    {
        if (_host.IsPreview || _surface?.EditMode == true || _source.MeetingOf(item.Id) is not { } meeting)
        {
            return;
        }

        if (action.Id == JoinId)
        {
            Join(item);
            return;
        }

        ProviderId? provider = _feed.Providers.TryGetValue(meeting.AccountId, out var known) ? known : null;
        if (CalendarLinks.Open(meeting, provider, provider == HostProviders.Microsoft && _host.Launcher.OutlookInstalled) is { } link)
        {
            _host.Launcher.OpenCalendarLink(link);
        }
    }

    /// <summary>[S-16948] Join: the meeting's link through the host's launcher; a render joins nothing.</summary>
    private void Join(KitItem item)
    {
        if (!_host.IsPreview && _source.MeetingOf(item.Id)?.JoinUrl is { } link)
        {
            _host.Launcher.OpenMeetingLink(link);
        }
    }

    /// <summary>
    /// [S-16961] The meeting feed as a kit source: the meetings the config selects, the feed's screen where it is not the list
    /// ([S-7077]), its stale accounts as the outcomes.
    /// </summary>
    private sealed class MeetingSource : IKitSource
    {
        private readonly MeetingsView _view;

        /// <summary>The meetings listed, in the list's order, each with its row and its day's heading (null: the day has none).</summary>
        private IReadOnlyList<(CalendarEvent Meeting, EventRow Row, DateOnly Day, ItemHeading? Heading)> _shown = [];

        /// <summary>The first of each day among what a search leaves, and what that was made for.</summary>
        private Dictionary<string, ItemHeading> _headings = [];
        private (IReadOnlyList<KitItem> Items, string Query)? _headed;

        public MeetingSource(MeetingsView view)
        {
            _view = view;
            view._feed.Changed += () => Changed?.Invoke();
        }

        public event Action? Changed;

        public bool Busy => _view._feed.Busy;

        public void Show(bool refresh)
        {
            if (refresh)
            {
                _ = _view._feed.RefreshAsync(force: true);
            }
        }

        public KitRead Read()
        {
            var feed = _view._feed;
            var locale = Strings.Current;

            // [S-3567] The named accounts signed in with calendars switched off say so, not that they are signed out.
            var screen = KitScreens.SwitchedOff(locale, feed.Screen(locale), _view._config.AccountIds, [.. _view._host.AccountsSwitchedOff(HostFeatures.Calendar).Select(a => a.Id)]);
            switch (screen.Kind)
            {
                case KitScreenKind.NoAccounts:
                    // [S-1862] The card's Set up row says so over the face.
                    return new KitRead([], [], Accounts: []);

                case KitScreenKind.Loading:
                    return new KitRead([], [new KitOutcome(null, FetchStatus.Loading)]);

                case not KitScreenKind.Items:
                    return new KitRead([], [], Stated: new KitStated(screen.Sentence) { OffersAccounts = screen.OffersAccounts, Shorter = screen.Shorter });
            }

            if (_view._surface is not { IsPreview: true })
            {
                MeetingsSeen.Last = feed.Events;
            }

            var now = _view._clock();
            var scope = MeetingScope.Of(feed, _view._config, now);
            var lines = MeetingItems.Lines(feed.Events, _view._config, scope);
            var days = lines.Where(l => l.Kind == EventLineKind.Heading).ToDictionary(l => l.Day, l => MeetingItems.Heading(l, scope.Today));
            _shown = [.. lines.Where(l => l.Row?.Event is not null).Select(l => (l.Row!.Event!, l.Row!, l.Day, days.GetValueOrDefault(l.Day)))];
            _headed = null;

            // Nothing in this time is the spec's sentence, whatever an account's last sync said.
            KitOutcome[] outcomes = _shown.Count > 0 ? [.. feed.Outcomes, new KitOutcome(null, FetchStatus.Ok)] : [new KitOutcome(null, FetchStatus.Ok)];
            return new KitRead([.. _shown.Select(m => new KitItem(MeetingItems.Id(m.Meeting), m.Meeting.Subject))], outcomes);
        }

        private IReadOnlyList<CalendarEvent> Meetings => [.. _shown.Select(m => m.Meeting)];

        private EventScope Scope => MeetingScope.Of(_view._feed, _view._config, _view._clock());

        private bool Listed => _view._binding.Last.Items.Count > 0;

        /// <summary>[S-20434] How many of the meetings listed are left today; null while the list is not what is shown.</summary>
        public int? LeftToday => Listed ? MeetingItems.LeftToday(Meetings, Scope).Count : null;

        /// <summary>[S-21923] The title bar's phrase; empty while the list is not what is shown.</summary>
        public string Phrase => Listed ? MeetingItems.Phrase(Meetings, _view._config, Scope) : string.Empty;

        /// <summary>[S-21923] The length in the phrase that a narrow title bar keeps.</summary>
        public string? PhraseFigure => Listed ? MeetingItems.PhraseFigure(Meetings, _view._config, Scope) : null;

        /// <summary>[S-21924] What the small forms say: before the calendars have answered nothing is counted.</summary>
        public ListFace Face => Listed ? MeetingItems.Face([.. _shown.Select(m => m.Row)], _view._config, Scope) : new ListFace { Glyph = Glyphs.Calendar };

        /// <summary>[S-21922] The heading over a meeting: its day's, where it is the first of it a search leaves; the count goes with a search.</summary>
        public ItemHeading? HeadingOf(string id)
        {
            var (items, query) = (_view._binding.Last.Items, _view._binding.Query);
            if (_headed is not { } made || !ReferenceEquals(made.Items, items) || made.Query != query)
            {
                var found = KitSearch.Found(items, query).Select(i => i.Id).ToHashSet(StringComparer.Ordinal);
                var whole = string.IsNullOrWhiteSpace(query);
                _headings = _shown.Where(m => found.Contains(MeetingItems.Id(m.Meeting))).DistinctBy(m => m.Day).Where(m => m.Heading is not null)
                    .ToDictionary(m => MeetingItems.Id(m.Meeting), m => whole ? m.Heading! : m.Heading! with { End = string.Empty }, StringComparer.Ordinal);
                _headed = (items, query);
            }

            return _headings.GetValueOrDefault(id);
        }

        public CalendarEvent? MeetingOf(string id) => Meetings.FirstOrDefault(m => MeetingItems.Id(m) == id);

        public EventRow RowOf(string id) => _shown.First(m => MeetingItems.Id(m.Meeting) == id).Row;
    }
}
