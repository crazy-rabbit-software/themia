using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Services.Office;
using Themia.App.Shell;
using Themia.Core.Accounts;
using Themia.Core.Diagnostics;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Calendar;
using Themia.Widget.Calendar.Boards;

namespace Themia.App.Widgets;

/// <summary>
/// [S-560] Events from the user's Microsoft, Google and CalDAV calendars, through Themia's own
/// accounts, with contacts' birthdays beside the events ([S-575]). [S-3640] One view for the
/// calendar's five styles — month, week, day, year and agenda — read from the config; a style change
/// re-draws, and the range, paging unit and keys follow it ([S-6005]).
/// <para>
/// [S-2700] The widget draws only its layout: a small month is a small month (dots, then bare numbers), never an agenda in its
/// place. [S-20820] A card too small for one whole unit of it shows the week as a row or its headline (<see cref="CalendarForms"/>). Each layout's fit is Core
/// (<see cref="CalendarFit"/>); the drawing is in the partial files.
/// </para>
/// <para>
/// [S-2701] The view owns no connection and no cache: everything comes through one
/// <see cref="ICalendarData"/> load for the range its layout draws. What it keeps is the anchor day
/// being looked at, the agenda page, and the events and birthdays of the range it last asked for.
/// Polls every five minutes; a context-menu Refresh asks past every cache.
/// </para>
/// </summary>
internal sealed partial class CalendarView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetContextActions, IWidgetGroundAware, IWidgetSizeAware, IWidgetKeys
{
    private const string Scope = "calendar-widget";

    private static readonly TimeSpan Poll = TimeSpan.FromMinutes(5);

    private static readonly string ChevronLeft = Glyphs.ChevronLeft;
    private static readonly string ChevronRight = Glyphs.ChevronRight;

    private readonly Grid _content = new();

    /// <summary>[S-12832] [S-18670] Its state (no account, a problem with nothing held): the message in place of the face, under the head.</summary>
    private readonly KitStatePanel _state;

    /// <summary>[S-12481] The problem glyph and the ring, in the head before its search icon (root [S-18800]).</summary>
    private readonly KitStatus _status;

    /// <summary>[S-20827] The lines of the sources whose last sync failed, as last read; the headline says them.</summary>
    private IReadOnlyList<string> _problems = [];

    /// <summary>[S-20230] The head and the body beside it (root [S-18800], [S-20290]): the period, back and forward, the search icon.</summary>
    private readonly HeadFrame _frame = new();

    private HeadView Head => _frame.Head;

    /// <summary>[S-20231] Back and forward in the head, giving way together and after the title is cut ([S-16232]).</summary>
    private readonly LineParts _paging = new() { ButtonsPaired = true, NameGivesWayFirst = true };
    private readonly Border _back;
    private readonly Border _forward;
    private readonly List<IDisposable> _hovers = [];

    private IWidgetSurface? _surface;
    private ICalendarData? _data;
    private IDisposable? _poll;
    private CalendarKindConfig _config = new CalendarWidgetConfig();
    private DateOnly _anchor = DateOnly.FromDateTime(DateTime.Now);
    private bool _followToday = true;

    /// <summary>[S-2709] The agenda page on screen, and how many the last draw had.</summary>
    private int _agendaPage;
    private int _agendaPages = 1;

    /// <summary>The view's slot, from the card ([S-663]); unmeasured until the first layout pass.</summary>
    private WidgetArea _area;

    /// <summary>[S-20820] The card's whole slot, and the form the calendar stands in there.</summary>
    private WidgetArea _card;
    private CalendarShape _shape = new(CalendarForm.Headed, CalendarFaceKind.Month, true, true);
    /// <summary>
    /// [S-7077] The office widgets' one feed: the loads one at a time, the screen they call for, the data of the last that
    /// had any, and the stale rule's outcomes ([S-3651], [S-12481]).
    /// </summary>
    private readonly OfficeFeed<CalendarSlice> _feed;
    private string _requestKey = string.Empty;
    private bool _detached;

    /// <summary>[S-6913] What the view asks of the host: the launcher, settings › Accounts.</summary>
    private readonly IWidgetHost _widgetHost;

    public CalendarView(IWidgetHost host)
    {
        _widgetHost = host;
        _feed = new OfficeFeed<CalendarSlice>(LoadAsync, SyncSubject.Calendar, static locale => Strings.Get(locale, Str.WidgetsA_Calendar_ReadFailed));
        _feed.Changed += OnFeed;
        _state = new(Glyphs.Calendar, host) { Visibility = Visibility.Collapsed };
        _status = new KitStatus(host);

        // [S-20231] Back and forward, the head's own parts.
        _back = _paging.Add(LinePartKind.Button, ToolLine.Button(ChevronLeft, CalendarStr.WidgetsA_Calendar_Previous.Text(), () => Navigate(-1)));
        _forward = _paging.Add(LinePartKind.Button, ToolLine.Button(ChevronRight, CalendarStr.Common_Next.Text(), () => Navigate(1)));
        _paging.Want(_back, false);
        _paging.Want(_forward, false);
        _paging.Add(LinePartKind.Label, _figure);
        _paging.Want(_figure, false);

        _days = FollowLinks();
        _agenda = NewAgenda(host);
        FillHead();
    }

    /// <summary>[S-20230] The head's parts and search, and the body beside it: where the head stands is the frame's (root [S-20290]).</summary>
    private void FillHead()
    {
        Head.Trail = _paging;
        Head.Searched += OnSearch;
        Head.PickFirst = PickFound;

        _frame.Add(_content);
        _frame.Add(RowsHost());
        _frame.Message(_state);

        // [S-20839] The head stands where the body under it shows no less than it did alone.
        _frame.Least(() => CalendarForms.Need(_config, WidestTitle, _problems.Count > 0, _card.Width));
        _frame.BodySized = slot =>
        {
            _area = slot;
            if (!_rendering)
            {
                Stand();
                Render();
            }
        };
        Children.Add(_frame);

        // [S-12481] The problem glyph and the ring, in the head before its search icon.
        _status.Place(this);
    }

    /// <summary>[S-20167] The head's hairline follows what the calendar stands on.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        _frame.Ground = ground;
        var bare = ground == WidgetGround.Transparent;
        if (bare != _bareGround)
        {
            _bareGround = bare;
            Render();
        }
    }

    /// <summary>[S-7077] The screen the last load calls for, worded now ([S-1109]).</summary>
    /// <summary>[S-3567] The named accounts signed in with calendars switched off say so, not that they are signed out.</summary>
    private Themia.Sdk.Kit.KitScreen Screen => Themia.Sdk.Kit.KitScreens.SwitchedOff(
        Strings.Current, _feed.Screen(Strings.Current), _config.AccountIds, [.. _widgetHost.AccountsSwitchedOff(HostFeatures.Calendar).Select(a => a.Id)]);

    /// <summary>Whether the style's events are on screen (not a state).</summary>
    private bool Ready => Screen.Kind == Themia.Sdk.Kit.KitScreenKind.Items;

    private IReadOnlyList<CalendarEvent> Events => _feed.Data?.Events ?? [];

    private IReadOnlyList<Birthday> Birthdays => _feed.Data?.Birthdays ?? [];

    private IReadOnlyList<CalendarTarget> Targets => _feed.Data?.Targets ?? [];

    private IReadOnlyDictionary<string, ProviderId> Providers => _feed.Data?.Providers ?? new Dictionary<string, ProviderId>();

    /// <summary>[S-2050] The clock the view reads: the real one, or a preview's sample moment.</summary>
    private Func<DateTimeOffset> _clock = static () => DateTimeOffset.Now;

    /// <summary>Whether a message stood in place of the face as it was last drawn.</summary>
    private bool _stated;

    private DateOnly Today => DateOnly.FromDateTime(_clock().LocalDateTime);

    private CalendarStyle Layout => _config.Layout;

    public void Bind(IWidgetSurface surface)
    {
        _surface = surface;
        Render();
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _detached = false;
        _feed.Start();
        _config = config as CalendarKindConfig ?? new CalendarWidgetConfig();
        _frame.Attach(_surface);
        ShowHead();
        UseData(_widgetHost.Office is { } source ? new OfficeCalendarData(source) : null);

        Strings.Changed += OnLanguage;
        _agenda.Attach();

        // [S-3620] The view's links: a day selected there already is shown at once.
        JoinLinks(_surface?.Links);

        // [S-588] The ticker fires once on subscribing, which is the first load.
        _poll = ticker.Subscribe(Poll, () => _ = RefreshAsync(force: false));
    }

    /// <summary>[S-2701] Put a data seam in place, moving the change subscription with it.</summary>
    private void UseData(ICalendarData? data)
    {
        if (_data is not null)
        {
            _data.Changed -= OnAccountsChanged;
        }

        _data = data;

        if (_data is not null)
        {
            _data.Changed += OnAccountsChanged;
        }
    }

    /// <summary>[S-1109] Names, dates and states are worded again from what is in hand; nothing is refetched.</summary>
    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        ToolLine.Retip(_back, CalendarStr.WidgetsA_Calendar_Previous.Text());
        ToolLine.Retip(_forward, CalendarStr.Common_Next.Text());
        Render();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        var before = Layout;
        _config = config as CalendarKindConfig ?? new CalendarWidgetConfig();

        ShowHead();

        Stand();

        if (Layout != before)
        {
            ChangedStyle();
        }

        // Only a change to what is asked for is worth a round trip; a colour or the agenda count
        // re-draws what is in hand.
        if (RequestKey() != _requestKey)
        {
            _ = RefreshAsync(force: false);
        }

        Render();
    }

    /// <summary>
    /// [S-6005] Another style: the agenda starts on its first page, a dated style anchors on the
    /// selected day (or keeps the anchor), and the view's links hear the new range ([S-3625]).
    /// </summary>
    private void ChangedStyle()
    {
        _agendaPage = 0;
        _agendaJump = null;

        if (_selected is { } day)
        {
            _anchor = CalendarShare.AnchorFor(Layout, _anchor, day);
        }

        _followToday = Layout == CalendarStyle.Agenda || InView(Today);

        if (Layout == CalendarStyle.Agenda)
        {
            _links.Set(LinkTopics.VisibleRange, null);
        }
        else
        {
            PublishRange();
        }
    }

    /// <summary>
    /// [S-569] The card menu: Today while the view is away from it (the head has room for back and
    /// forward only, [S-20231]; the key is Home) and Refresh with the age of what is on screen.
    /// </summary>
    public IReadOnlyList<WidgetAction> ContextActions
    {
        get
        {
            var actions = new List<WidgetAction>(_frame.Actions);
            if (Ready && AwayFromToday)
            {
                actions.Add(new(Glyphs.Calendar, CalendarStr.Calendar_Today.Text(), GoToday));
            }

            actions.Add(Refresh());
            return actions;
        }
    }

    private WidgetAction Refresh() => new(Glyphs.Refresh, Themia.Sdk.Kit.KitFreshness.RefreshLabel(Strings.Current, _feed.Outcomes, _clock()), () => _ = RefreshAsync(force: true));

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        _feed.Stop();
        Strings.Changed -= OnLanguage;
        _poll?.Dispose();
        _poll = null;
        UseData(null);
        LeaveLinks();

        _frame.Detach();
        _surface?.RequestTextInput(false);
        _state.Detach();
        _status.Detach();
        ClearDrawing();
        _agenda.Detach();
    }

    // -----------------------------------------------------------------------------------------
    // Data
    // -----------------------------------------------------------------------------------------

    private void OnAccountsChanged() => _ = RefreshAsync(force: false);

    /// <summary>Everything that changes what is asked: accounts, calendars, birthdays and the range.</summary>
    private string RequestKey()
    {
        var range = Asked();
        var calendars = string.Join(";", _config.Calendars.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => $"{kv.Key}={string.Join(",", kv.Value)}"));
        return $"{string.Join(",", _config.AccountIds)}|{calendars}|{_config.ShowBirthdays}|{range.First}|{range.Last}";
    }

    /// <summary>
    /// [S-7077] Ask for the range on screen through the office feed: one load at a time, one asked for meanwhile runs after
    /// it, so the widget can never settle on a range it has moved away from.
    /// </summary>
    private Task RefreshAsync(bool force) => _detached ? Task.CompletedTask : _feed.RefreshAsync(force);

    /// <summary>One load of the range the style draws, read when it goes out.</summary>
    private async Task<OfficeLoad<CalendarSlice>> LoadAsync(bool force, CancellationToken token)
    {
        // [S-569] Until the user pages away, the widget stays on today, across midnight too.
        if (_followToday)
        {
            _anchor = Today;
        }

        _requestKey = RequestKey();
        if (_data is not { } data)
        {
            return OfficeLoad<CalendarSlice>.Of(OfficeLoadState.NoAccounts);
        }

        var range = Asked();
        return (await data.LoadAsync(_config, range.First, range.Last, force, token).ConfigureAwait(true)).AsLoad();
    }

    /// <summary>A load went out (the ring) or came back (drawn).</summary>
    private void OnFeed()
    {
        if (_detached)
        {
            return;
        }

        if (_feed.Busy)
        {
            UpdateState();
            return;
        }

        Render();
    }

    /// <summary>
    /// [S-3651] [S-7042] [S-12481] The state, in the head: the problem glyph while events are on screen that some account's
    /// last sync could not improve on, one line per account and problem (a click on it opens Accounts
    /// where only the user can mend it); the ring while a load is out.
    /// </summary>
    private void UpdateState()
    {
        var screen = Screen;
        var ready = screen.Kind == Themia.Sdk.Kit.KitScreenKind.Items;
        var marked = _problems.Count > 0;
        _problems = ready ? Themia.Sdk.Kit.KitFreshness.Lines(Strings.Current, _feed.Outcomes, _clock()) : [];
        if (marked != _problems.Count > 0)
        {
            Stand();
        }


        // [S-20827] Without the head the face gives the mark a place of its own as it is drawn; the ring stands in a head only.
        var room = !Bare;
        _status.StandAt(_shape.Form == CalendarForm.Bare ? ((ItemSize.Optimal(FamilyShape.Row1, ItemGrid.Default()) - KitStatus.Side) / 2) - FamilySpace.ContentTop : null);
        if (room || _problems.Count == 0)
        {
            _status.Show(_problems, room && _feed.Busy, ready && screen.OffersAccounts);
        }
    }

    // -----------------------------------------------------------------------------------------
    // Navigation
    // -----------------------------------------------------------------------------------------

    /// <summary>[S-568] [S-17685] What the card shows of its period: the config's at every size.</summary>
    private CalendarPeriod Shown => _config.Period;

    /// <summary>[S-568] The days the layout covers, which is what is drawn.</summary>
    private (DateOnly First, DateOnly Last) Range() => CalendarRules.ViewRange(Layout, _anchor, Today, Shown);

    /// <summary>[S-21887] The days asked for: those on screen, and after a day those its card lists beside it.</summary>
    private (DateOnly First, DateOnly Last) Asked()
    {
        var (first, last) = Range();
        return (first, Layout == CalendarStyle.Day ? last.AddDays(DayBoard.DaysAhead(_card.Width, _card.Height)) : last);
    }

    /// <summary>Whether a day is in the period on screen, so the today button can hide when it would do nothing.</summary>
    private bool InView(DateOnly day) => CalendarRules.InView(Layout, _anchor, Today, Shown, day);

    /// <summary>Whether the today button would do anything: today is off screen, or the agenda is past its first page.</summary>
    private bool AwayFromToday => Layout == CalendarStyle.Agenda ? _agendaPage > 0 : !InView(Today);

    /// <summary>[S-569] / [S-2709] One unit back or forward: the layout's period, an agenda page, or a page of what a search found ([S-20232]).</summary>
    private void Navigate(int direction)
    {
        if (Finding)
        {
            _foundPage = Math.Clamp(_foundPage + Math.Sign(direction), 0, Math.Max(0, _foundPages - 1));
            Render();
            return;
        }

        if (Layout == CalendarStyle.Agenda)
        {
            _agendaPage = Math.Clamp(_agendaPage + Math.Sign(direction), 0, Math.Max(0, _agendaPages - 1));
            Render();
            return;
        }

        _anchor = CalendarRules.Step(Layout, _anchor, direction, Shown);

        // Paging back to the period holding today picks following it up again.
        _followToday = InView(Today);
        PublishRange();
        Render();
        _ = RefreshAsync(force: false);
    }

    /// <summary>
    /// [S-2710]/[S-806] A key from the shell's keyboard lease (the classic S-31..34), which the
    /// calendar holds once it is clicked. [S-3624] The cursor day is the selected day: Up / Down move
    /// it (and the other calendars on the view with it); Escape (also the lease ending) lets it go.
    /// Returns whether the key was used.
    /// </summary>
    public bool HandleKey(WidgetKey key)
    {
        if (_detached || _frame.TakesNoKeys || !Ready)
        {
            return false;
        }

        if (Finding)
        {
            // [S-20232] What was found is the agenda's list: its cursor keys and Enter, and the keys that page.
            switch (CalendarFit.Key(key, CalendarStyle.Agenda))
            {
                case CalendarKeyCommand.Back:
                    Navigate(-1);
                    return true;

                case CalendarKeyCommand.Forward:
                    Navigate(1);
                    return true;

                default:
                    return _agenda.HandleKey(key);
            }
        }

        if (key == WidgetKey.Escape)
        {
            // [S-3652] Escape lets the agenda's cursor go as well as the selected day.
            var released = Layout == CalendarStyle.Agenda && _agenda.HandleKey(key);
            if (_selected is null)
            {
                return released;
            }

            Select(null);
            return true;
        }

        // [S-3652] The agenda's cursor keys are its kit list's; paging and today stay the calendar's.
        if (Layout == CalendarStyle.Agenda && CalendarFit.Key(key, Layout) == CalendarKeyCommand.None)
        {
            return _agenda.HandleKey(key);
        }

        var command = CalendarFit.Key(key, Layout);
        switch (command)
        {
            case CalendarKeyCommand.Back:
                Navigate(-1);
                return true;

            case CalendarKeyCommand.Forward:
                Navigate(1);
                return true;

            case CalendarKeyCommand.WeekBack or CalendarKeyCommand.WeekForward:
                Select(CalendarShare.Step(_selected, SelectedInView, _anchor, command == CalendarKeyCommand.WeekBack ? -7 : 7));
                return true;

            case CalendarKeyCommand.Today:
                GoToday();
                return true;

            case CalendarKeyCommand.OpenFirst:
                return OpenFirst();

            default:
                return false;
        }
    }

    /// <summary>
    /// [S-2710] Enter: the selected day's first event (the anchor's when none is on screen; the week's
    /// chosen day's, [S-2284]); the agenda's is its list's ([S-3652]).
    /// </summary>
    private bool OpenFirst()
    {
        var (from, last) = Range();
        var day = Layout == CalendarStyle.Week
            ? CalendarFit.ChosenDay(_selected, from, last.DayNumber - from.DayNumber + 1, Today)
            : SelectedInView ? _selected!.Value : _anchor;
        var first = CalendarRules.DayItems(Events, [], day, TimeZoneInfo.Local).Select(i => i.Event).FirstOrDefault();

        if (first is null)
        {
            return false;
        }

        Open(first);
        return true;
    }

    private void GoToday()
    {
        _anchor = Today;
        _followToday = true;
        _agendaPage = 0;
        PublishRange();
        Render();
        _ = RefreshAsync(force: false);
    }

    /// <inheritdoc />
    public void ApplySize(WidgetArea area)
    {
        _card = area;
        Stand();
        Render();

        // [S-21887] A larger day lists more of the days after it.
        if (_poll is not null && RequestKey() != _requestKey)
        {
            _ = RefreshAsync(force: false);
        }
    }

    /// <summary>
    /// [S-20820] Take the form the card holds: the head there or its room the face's. [S-20160] Rolled up the body is not drawn:
    /// it stays as it is, for the size it opens to again.
    /// </summary>
    private void Stand()
    {
        if (!_card.IsMeasured || RollUps.IsUp(_config.Head))
        {
            _ = _frame.Size(_card);
            return;
        }

        _shape = CalendarForms.Of(_config, _card.Width, _card.Height + FamilySpace.ContentTop, WidestTitle, _problems.Count > 0);

        // A search that is open keeps its box: it is the user's.
        if (Head.Searchable != _shape.Search && !Head.Searching)
        {
            Head.Searchable = _shape.Search;
        }

        // The frame has the last word: an open search or a rename keeps the head on a card that is smaller.
        _area = _frame.Size(_card);
        var headed = Head.Visibility == Visibility.Visible;
        if (headed != (_shape.Form == CalendarForm.Headed))
        {
            _shape = _shape with { Form = headed ? CalendarForm.Headed : CalendarForm.Bare };
        }

        // [S-20294] With the head away the rows' list takes the status.
        if (_agenda.TakesStatus == headed)
        {
            _agenda.TakesStatus = !headed;
            KitStatus.Ask(_agenda);
        }
    }

    /// <summary>[S-20823] The widest title of the year the head says.</summary>
    private double WidestTitle => CalendarForms.WidestTitle(Layout, _anchor.Year, _config.Period.Days, Strings.Current);

    /// <summary>The face stands without a head and draws the mark of a failed sync itself; rows have their list's.</summary>
    private bool Bare => _shape.Form != CalendarForm.Headed && _shape is not { Form: CalendarForm.Bare, Face: CalendarFaceKind.Rows };

    // -----------------------------------------------------------------------------------------
    // Drawing
    // -----------------------------------------------------------------------------------------

    /// <summary>A message coming or going while the calendar is drawn changes its slot, not its drawing again.</summary>
    private bool _rendering;

    private void Render()
    {
        if (_detached || _rendering)
        {
            return;
        }

        _rendering = true;
        try
        {
            Draw();
        }
        finally
        {
            _rendering = false;
        }
    }

    private void Draw()
    {
        ClearDrawing();
        _content.Margin = default;

        var screen = Screen;
        var ready = screen.Kind == Themia.Sdk.Kit.KitScreenKind.Items;
        // The agenda, the week strip ([S-2285]), a day's list and what a search found draw their rows themselves; no other style has any.
        if (!ready || !(Finding || Layout is CalendarStyle.Agenda or CalendarStyle.Week))
        {
            HideAgenda();
        }

        // [S-20230] The head is part of the face: it stands in every state, the state's message under it. [S-568] It says the
        // period; the agenda, which always starts today, its name.
        Head.Title = Layout == CalendarStyle.Agenda
            ? CalendarStr.Calendar_Board_TodayTitle.Format(("date", LocaleFormat.Date(Strings.Current, Today, DateStyle.MonthDayShort)))
            : _config is CalendarWeekConfig ? BoardWords.Span(Range().First, Range().Last, Strings.Current)
            : CalendarRules.Title(Layout, _anchor, Today, Shown, Strings.Current);
        UpdateState();
        UpdateOverview();
        ShowFigure(ready);

        // [S-12832] [S-18672] No account, an account gone or a problem with nothing held is the message in place of the face
        // (owner, 2026-12-10, WR-44); events held and a sync that failed keep the face with the head's glyph (WR-54);
        // loading shows the face and the head's ring (WR-53).
        switch (screen.Kind)
        {
            case Themia.Sdk.Kit.KitScreenKind.NoAccounts:
                _state.Show(_config.SetupSentence ?? OfficeProblems.Message(FetchStatus.NotConfigured, SyncSubject.Calendar, Strings.Current), offerAccounts: true);
                break;

            case Themia.Sdk.Kit.KitScreenKind.AccountsGone or Themia.Sdk.Kit.KitScreenKind.Problem:
                _state.Show(screen);
                break;

            default:
                _state.Hide();
                break;
        }

        var stated = _state.Visibility == Visibility.Visible;
        if (stated != _stated)
        {
            _stated = stated;
            Stand();
        }

        _content.Visibility = stated ? Visibility.Collapsed : Visibility.Visible;
        if (stated)
        {
            ShowNavigation(false);
            return;
        }

        // [S-20230] The box the style is drawn in: what the head leaves of the card.
        var width = _area.Width;
        var height = _area.Height + FamilySpace.ContentTop;

        if (Finding)
        {
            DrawFound(width, height);
            ShowNavigation(ready);
            return;
        }

        // [S-21880] The day, the week and the small agenda are boards.
        if (Boarded && !(Layout == CalendarStyle.Agenda && AgendaBoard.Lists(width, height)))
        {
            HideAgenda();
            DrawBoard(screen, width, height);
            ShowNavigation(ready);
            return;
        }

        // [S-20930] The mark of a failed sync has its own room beside a face without a head, or the face gives way to a smaller one.
        if (Marked && _shape is { Form: CalendarForm.Bare, Face: not CalendarFaceKind.Year })
        {
            if (CalendarForms.MarkBeside(_shape.Face, width, height) is not { } room)
            {
                HideAgenda();
                DrawSmall(CalendarForm.WeekRow, width, height);
                return;
            }

            MarkAt(width - KitStatus.Side - 1, room.End > 0 ? FamilySpace.S1 : 1, width);
            (width, height) = (width - room.End, height - room.Top);
            _content.Margin = new Thickness(0, room.Top, room.End, 0);
        }

        // [S-20820] A card too small for its face; a message has its own small forms.
        if (_shape.Form > CalendarForm.Bare)
        {
            HideAgenda();
            DrawSmall(_shape.Form, width, height);
            return;
        }

        switch (Layout)
        {
            case CalendarStyle.Week:
                DrawWeek(width, height);
                break;

            case CalendarStyle.Year:
                DrawYear(width, height);
                break;

            case CalendarStyle.Agenda:
                DrawAgenda(width, height);
                break;

            default:
                DrawMonth(width, height);
                break;
        }

        // After drawing: the agenda only knows its pages once it has fitted them.
        ShowNavigation(ready);
    }

    /// <summary>
    /// [S-569] [S-20231] Back and forward in the head, there whatever its pages (WR-18), each disabled where it has nowhere to
    /// step. [S-20823] A head too narrow for its widest title beside them has neither.
    /// </summary>
    private void ShowNavigation(bool ready)
    {
        // [S-21895] An agenda with no room for its list has no pages.
        var turns = _shape.Arrows && !(_config is CalendarAgendaConfig && _shape.Face == CalendarFaceKind.Board && !Finding);
        _paging.Want(_back, ready && turns);
        _paging.Want(_forward, ready && turns);

        var steps = Finding ? CalendarPaging.Pages(_foundPage, _foundPages)
            : Layout == CalendarStyle.Agenda ? CalendarPaging.Pages(_agendaPage, _agendaPages)
            : CalendarPaging.Periods;
        ToolLine.SetEnabled(_back, steps.Back, ColourRole.TextSecondary);
        ToolLine.SetEnabled(_forward, steps.Forward, ColourRole.TextSecondary);
    }

    /// <summary>The head as the config has it now; [S-20294] with it hidden the rows' list takes the status.</summary>
    private void ShowHead()
    {
        _frame.Show(_config.Head);
        Stand();
    }

    /// <summary>
    /// [S-20298] Rolled up: how many events today has, birthdays not among them. Paged to days without today, today's are not
    /// loaded: it says nothing rather than a number that is not today's.
    /// </summary>
    private void UpdateOverview()
    {
        var (first, last) = Range();
        int? today = Ready && Today >= first && Today <= last
            ? CalendarRules.DayItems(Events, [], Today, TimeZoneInfo.Local).Count
            : null;
        Head.Overview(Glyphs.Calendar, today, static n => CalendarStr.Calendar_Head_Today.Plural(n));
    }

    private void ClearDrawing()
    {
        foreach (var hover in _hovers)
        {
            hover.Dispose();
        }

        _hovers.Clear();

        // [S-3623] [S-11923] A chip or a day redrawn under the pointer never hears it leave: its hover goes with it.
        _eventElements.Clear();
        _otherMarks.Clear();
        _links.Set(LinkTopics.HoveredEvent, null);
        _days.Clear();
        _rowDays.Clear();
        _days.Point(null);
        _content.Children.Clear();
        _content.RowDefinitions.Clear();
        _content.ColumnDefinitions.Clear();
    }

    // ---- shared pieces ------------------------------------------------------------------------

    private bool ShowColors => CalendarRules.ShowColors(Targets, _config.CalendarColors);

    /// <summary>[S-566] An event's calendar colour, resolved at draw time so a settings change repaints at once.</summary>
    /// <summary>[S-566] An event's calendar colour: a data colour ([S-6705]), never a typed one.</summary>
    private static Brush ColorOf(string hex) => Family.Data(hex);

    private Brush ColorOf(CalendarEvent item)
        => ColorOf(CalendarRules.ResolveColor(CalendarRules.ColorKey(item.AccountId, item.CalendarId), item.SourceIndex, _config.CalendarColors));

    /// <summary>
    /// An item's mark: its calendar's colour where colours are shown, the accent otherwise (a chart's
    /// role: the mark is a bar or a dot, never a text); a birthday's is the tertiary role (not a state).
    /// </summary>
    private Brush MarkOf(DayItem item, bool showColors)
        => item.Birthday is not null ? BirthdayBrush() : showColors ? ColorOf(item.Event!) : Accent();

    private static Brush Accent() => Family.Brush(ColourRole.Accent);

    private static Brush BirthdayBrush() => Family.Brush(ColourRole.TextTertiary);

    private void Open(CalendarEvent item)
    {
        ProviderId? provider = Providers.TryGetValue(item.AccountId, out var known) ? known : null;
        if (CalendarLinks.Open(item, provider, provider == HostProviders.Microsoft && _widgetHost.Launcher.OutlookInstalled) is { } link)
        {
            _widgetHost.Launcher.OpenCalendarLink(link);
        }
    }

    private void MakeOpenable(FrameworkElement element, CalendarEvent item)
    {
        Describe(element, item);

        if (Openable(item))
        {
            // [S-2040] The event's click opens it; the card around it opens nothing (WR-113).
            element.Tapped += (_, args) =>
            {
                args.Handled = true;
                Open(item);
            };
        }
    }

    /// <summary>An event's element: its tooltip, its links across widgets ([S-3623]), and an item to the surface ([S-814]).</summary>
    private void Describe(FrameworkElement element, CalendarEvent item)
    {
        ToolTipService.SetToolTip(element, Describe(item));
        LinkEvent(element, item);
        WidgetItems.Mark(element); // [S-814]
    }

    /// <summary>[S-1268] Whether an event has somewhere to open: its web page, or a Microsoft event (Outlook or its page).</summary>
    private bool Openable(CalendarEvent item)
        => item.WebLink is not null || (Providers.TryGetValue(item.AccountId, out var provider) && provider == HostProviders.Microsoft);

    /// <summary>Everything a chip had to leave out, on hover.</summary>
    private static string Describe(CalendarEvent item)
    {
        var lines = new List<string> { Title(item) };

        if (item.AllDay)
        {
            var days = item.EndDay.DayNumber - item.FirstDay.DayNumber;
            lines.Add(CalendarStr.WidgetsA_Calendar_AllDayOn.Format(("date", days > 1
                ? CalendarRules.Range(item.FirstDay, item.EndDay.AddDays(-1), Strings.Current)
                : Formatting.ShortDate(item.FirstDay))));
        }
        else
        {
            var start = item.Start.ToLocalTime();
            var span = item.End > item.Start
                ? CalendarStr.WidgetsA_Calendar_SpanWithLength.Format(("from", Clock(item.Start)), ("to", Clock(item.End)), ("length", Formatting.Duration(item.End - item.Start)))
                : Clock(item.Start);
            lines.Add($"{Formatting.ShortDate(DateOnly.FromDateTime(start.DateTime))} · {span}");
        }

        if (item.Location is { } place)
        {
            lines.Add(place);
        }

        if (item.Organizer is { } who)
        {
            lines.Add(who);
        }

        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>A day's date and everything on it, for the hover of a cell that cannot show it all.</summary>
    private static string DayTooltip(DateOnly day, IReadOnlyList<DayItem> items)
    {
        var lines = new List<string> { CalendarStr.WidgetsA_Clock_Date.Format(("weekday", CalendarText.WeekdayName(day.DayOfWeek)), ("date", Formatting.ShortDate(day))) };

        foreach (var item in items)
        {
            if (item.Birthday is { } b)
            {
                lines.Add(Str.WidgetsA_Calendar_BirthdayOf.Format(("name", BirthdayRules.Label(b, day))));
            }
            else if (item.Event is { } e)
            {
                lines.Add($"{(e.AllDay ? Str.Calendar_AllDay.Text() : Clock(e.Start))}  {Title(e)}");
            }
        }

        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>[S-2702] A weekday as much as its column holds.</summary>
    private static string WeekdayText(DayOfWeek day, WeekdayLabel label) => label switch
    {
        WeekdayLabel.Short => CalendarText.WeekdayShort(day),
        WeekdayLabel.Initials => CalendarText.WeekdayInitial(day),
        WeekdayLabel.Narrow => LocaleFormat.WeekdayName(Strings.Current, day, NameWidth.Narrow),
        _ => string.Empty,
    };

    private static string Title(CalendarEvent item) => string.IsNullOrWhiteSpace(item.Subject) ? Str.Calendar_NoTitle.Text() : item.Subject;

    /// <summary>
    /// [S-2717] Whether a one-line text runs past <paramref name="width"/>: a title that would take a
    /// second line if it had one. Measured as drawn (its step, weight and language).
    /// </summary>
    private static bool Overflows(TextBlock text, double width)
    {
        if (!(width > 0) || string.IsNullOrEmpty(text.Text))
        {
            return false;
        }

        var trimming = text.TextTrimming;
        text.Language = UiLanguage.Tag(Strings.Current);
        text.TextTrimming = TextTrimming.None;
        text.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        var wide = text.DesiredSize.Width > width + LayoutMath.Tolerance;
        text.TextTrimming = trimming;
        return wide;
    }

    /// <summary>[S-2717] A title given its second line: it wraps by word and ends in an ellipsis after it.</summary>
    private static void WrapTitle(TextBlock text)
    {
        text.TextWrapping = TextWrapping.WrapWholeWords;
        text.MaxLines = Themia.Sdk.Kit.KitPages.MaxTitleLines;
        text.TextTrimming = TextTrimming.CharacterEllipsis;
    }

    private static string Clock(DateTimeOffset moment) => Formatting.Clock24(moment);
}
