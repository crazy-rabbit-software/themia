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
using Themia.Sdk.Devices;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Schedule;

namespace Themia.Widget.Meeting;

/// <summary>
/// [S-16960] [S-22940] One meeting on a card of its own, the next one or the one picked: the title bar says when it is and how long until it, the
/// body its name, where, who and what is written about it, with Join (<see cref="MeetingLayout"/>, <see cref="MeetingWords"/>). It reads the calendars through
/// <see cref="MeetingFeed"/> over <see cref="IWidgetHost.Office"/>, on their 5-minute poll and the accounts' change event, and redraws every
/// minute. A click on the meeting opens it in its calendar, Join joins it ([S-2041], WR-113). It lights for itself alone, for the same one pointed
/// at elsewhere on the view too ([S-4825]).
/// </summary>
internal sealed partial class MeetingView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware, IWidgetGroundAware, IWidgetInset
{
    private static readonly TimeSpan Poll = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);

    private readonly IWidgetHost _host;
    private readonly HeadFrame _frame = new();
    private readonly Body _body;

    /// <summary>[S-20827] The mark of a failed sync, in the title bar or the card's corner.</summary>
    private readonly KitStatus _status;
    private IReadOnlyList<string> _problems = [];
    private bool _offers;
    private readonly TextRuler _ruler = new();
    private readonly MeetingFeed _feed;
    private readonly WidgetLinks _links = new();
    private readonly LinkLights _lights;

    /// <summary>[S-24533] The card is the one event it shows: marked while another widget points at it, its day or its organiser.</summary>
    private readonly LinkCard _mark;
    private readonly Dictionary<MeetingSlot, TextBlock> _texts = [];

    /// <summary>The meeting's own ground under its texts: what lights and what a click opens.</summary>
    private readonly Border _item = new() { Background = Family.Brush(ColourRole.Clear), CornerRadius = Family.Radius };
    private readonly Dictionary<bool, Button> _joins = [];
    private IWidgetSurface? _surface;
    private MeetingConfig _config = new();
    private IDisposable? _poll;
    private IDisposable? _tick;
    private CalendarEvent? _shown;
    private MeetingSays _says = MeetingWords.Waiting(string.Empty);
    private bool _near;

    /// <summary>Whether what is held is of a sync before one that failed.</summary>
    private bool _stale;
    private WidgetArea _area;

    /// <summary>The title bar's height, 0 where it gave way or is hidden.</summary>
    private double _bar;
    private bool _bare;
    private bool _attached;

    /// <summary>[S-2050] The clock the meeting is read at: the real one, or a preview's sample moment.</summary>
    private Func<DateTimeOffset> _clock = static () => DateTimeOffset.Now;

    public MeetingView(IWidgetHost host)
    {
        _host = host;
        _feed = new MeetingFeed(() => _config);
        _feed.Changed += Render;
        _lights = new LinkLights(_links, LinkTopics.HoveredEvent, LinkTopics.HoveredDate, LinkTopics.HoveredPerson);
        _mark = new LinkCard(_links, this, fills: false, LinkTopics.HoveredEvent, LinkTopics.HoveredDate, LinkTopics.HoveredPerson);
        _item.Tapped += (_, args) => args.Handled = Open(_shown);
        _body = new Body(this);
        _frame.Head.Searchable = false;
        _frame.Titled(Title);
        _frame.Least(() => MeetingLayout.Least(_area.Width, _area.Height + FamilySpace.ContentTop), host);
        _frame.BodySized = Stand;
        _frame.Add(_body);
        _frame.Message(_message);
        _status = new KitStatus(host);
        Children.Add(_frame);
        _status.Place(this);
    }

    /// <summary>[S-23351] What the title bar says: "Next event", of one the user picked "Event".</summary>
    private string Title() => _shown is { } shown && _config.Pick == MeetingPick.Chosen && MeetingItems.Id(shown) == _config.Chosen ? MeetingStr.Meeting_Picked.Text() : MeetingStr.Meetings_Single_Label.Text();

    /// <summary>Refresh, as every calendar widget has, with the age of what is shown.</summary>
    public IReadOnlyList<WidgetAction> ContextActions
        => [.. _frame.Actions, new(Glyphs.Refresh, KitFreshness.RefreshLabel(Strings.Current, _feed.Outcomes, _clock()), () => _ = _feed.RefreshAsync(force: true)),
            DeskThingLines.Action(_host, DeskThings.Calendar(Strings.Current, _config.AccountIds))];

    public void Bind(IWidgetSurface surface) => _surface = surface;

    /// <summary>[S-20055] What it keeps at its sides it leaves out itself on a transparent card: nothing for the card to take back.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>Transparent, its texts reach the card's sides.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        _bare = ground == WidgetGround.Transparent;
        _frame.Ground = ground;
        _frame.Apart = _bare;
        _body.Again();
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as MeetingConfig ?? new MeetingConfig();
        _attached = true;
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _links.Join(_surface?.Links);
        _frame.Attach(_surface);
        _frame.Show(_config.Head);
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
        _frame.Show(_config.Head);
        if (_area.IsMeasured)
        {
            Stand(_frame.Size(_area));
        }

        Render();
        _ = _feed.RefreshAsync(force: false);
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Stand(_frame.Size(area));
    }

    private void Stand(WidgetArea slot)
    {
        _bar = _area.IsMeasured ? Math.Max(0, _area.Height - slot.Height) : 0;
        StandMark();
        _body.Again();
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
        _mark.Release();
        _links.Leave();
        _frame.Detach();
    }

    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        Render();
    }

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
            _ways ??= new KitStatePanel(_host) { Retry = () => _ = _feed.RefreshAsync(force: true) };
            _message.Subject = MeetingStr.Meetings_Single_Label.Text();
            _message.Show(_ways.Stated(screen));
        }
        else
        {
            _message.Hide();
        }

        _body.Visibility = shown ? Visibility.Collapsed : Visibility.Visible;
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
        _stale = false;
        StandMark();
        _shown = screen.Kind == KitScreenKind.Items ? MeetingItems.Pick(_feed.Events, _config, now, TimeZoneInfo.Local) : null;
        if (_shown is not { } meeting)
        {
            _near = false;
            _mark.Is();
            ToolTipService.SetToolTip(_item, null);
            if (screen.Kind is KitScreenKind.Items or KitScreenKind.Empty)
            {
                // [S-21913] Nothing coming is the message base's, as every empty list's.
                _message.Show(StatusKind.Empty, MeetingStr.Meeting_None.Text(locale), shorter: [Strings.Get(locale, Str.Message_Nothing)]);
                _body.Visibility = Visibility.Collapsed;
                Show(MeetingWords.Waiting(string.Empty));
            }
            else
            {
                Show(MeetingWords.Waiting(screen.Sentence));
            }

            return;
        }

        var scope = MeetingScope.Of(_feed, _config, now);
        var problems = KitFreshness.Lines(locale, _feed.Outcomes, now);
        (_problems, _offers) = (problems, screen.OffersAccounts);
        _stale = problems.Count > 0;
        StandMark();
        _near = MeetingWords.Near(meeting, now);
        ToolTipService.SetToolTip(_item, string.Join(Environment.NewLine, [MeetingItems.Tooltip(meeting, _config, scope), .. problems]));
        var ties = CalendarShare.Ties(meeting, TimeZoneInfo.Local);
        _lights.Row(_item, ties);
        _mark.Is(ties);
        Show(MeetingWords.Of(meeting, _config, scope));
    }

    /// <summary>[S-20827] Without a title bar the mark of a failed sync stands in the card's corner, the texts beside it.</summary>
    private void StandMark()
    {
        var own = _stale && _bar <= 0;
        var room = !own || !_area.IsMeasured || MeetingLayout.MarkRoom(_area.Width) > 0;
        _status.Show(_stale && room ? _problems : [], busy: false, offersAccounts: _stale && _offers);
        if (own)
        {
            KitStatus.Holds(_frame, true);
        }

        _status.StandAt(own ? FamilySpace.S1 - FamilySpace.ContentTop : null, own ? 1 : null);
    }

    /// <summary>Put what is said on the title bar and in the body.</summary>
    private void Show(MeetingSays says)
    {
        _says = says;
        _frame.Retitle();
        IReadOnlyList<MeterRun> Said(string text) => [new MeterRun(text, MeterStep.Caption, ColourRole.TextSecondary, AtEnd: true)];
        IReadOnlyList<IReadOnlyList<MeterRun>> words = [.. says.Heads.Select(h => Said(h.Text))];
        IReadOnlyList<IReadOnlyList<MeterRun>> held = [.. says.Heads.Select(h => Said(h.Held))];
        _frame.Head.Overview(words, 0, held);
        _frame.Head.Answer(words, held);
        _body.Again();
    }

    /// <summary>[S-22941] The body: the parts put where the arrangement says; a part it leaves out is not drawn.</summary>
    private sealed partial class Body(MeetingView owner) : PlacedPanel
    {
        public new void Again() => base.Again();

        protected override void Lay(double width, double height)
        {
            var mark = owner._stale && owner._bar <= 0 ? MeetingLayout.MarkRoom(width) : 0;
            var room = new MeterRoom(width - mark, height + owner._bar, owner._bar, Edgeless: owner._bare);
            var spots = MeetingLayout.Fit(owner._says, room, owner.JoinWidth(), owner._ruler.Wide);
            var texts = spots.Where(s => s.Slot is not (MeetingSlot.Join or MeetingSlot.Say)).ToList();
            if (texts.Count > 0)
            {
                // One ground under the whole event; Join stands on it, a button of its own.
                var over = owner._bare ? 0 : FamilySpace.S1;
                var (left, top) = (texts.Min(s => s.Box.X) - over, Math.Max(0, texts.Min(s => s.Box.Y) - over));
                Put(owner._item, new GraphBox(left, top, texts.Max(s => s.Box.X + s.Box.Width) + over - left, Math.Min(height, texts.Max(s => s.Box.Y + s.Box.Height) + over) - top));
            }

            foreach (var spot in spots)
            {
                Put(spot.Slot == MeetingSlot.Join ? owner.JoinButton(owner._near) : owner.Words(spot), spot.Box);
            }
        }
    }

    /// <summary>A text of the body; the pointer goes through it to the meeting's ground.</summary>
    private TextBlock Words(MeetingSpot spot)
    {
        if (!_texts.TryGetValue(spot.Slot, out var text))
        {
            text = Family.Text(spot.Step);
            text.IsHitTestVisible = false;
            text.TextTrimming = TextTrimming.CharacterEllipsis;
            _texts[spot.Slot] = text;
        }

        Family.Step(text, spot.Step);
        text.Text = spot.Text;
        text.TextWrapping = spot.Lines > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap;
        text.MaxLines = spot.Lines;
        text.Foreground = Family.Brush(spot.Role);
        text.TextAlignment = spot.Middle ? TextAlignment.Center : spot.AtEnd ? TextAlignment.Right : TextAlignment.Left;
        return text;
    }

    private double JoinWidth() => Math.Ceiling(Math.Max(CardForms.Of(EventRowLayout.JoinWidth), _ruler.Wide(Str.Schedule_Join.Text(), FamilyType.Caption) + (2 * FamilySpace.S2)));

    /// <summary>The Join of its look: a button's style is set once, so the plain one and the one in the accent are two.</summary>
    private Button JoinButton(bool near) => _joins.TryGetValue(near, out var button) ? button : _joins[near] = ScheduleParts.Join(near, () => Join(_shown));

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
