using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Glyphs = Themia.App.Shell.Glyphs;

namespace Themia.App.Widgets;

/// <summary>
/// [S-3321] Everything one render of a screen-time widget draws from, worked out before anything
/// is drawn: the period's apps (hidden ones left out, [S-3322]), its days, and the shared limits.
/// </summary>
public sealed record ScreenTimeData(
    bool Window,
    int Days,
    long Total,
    IReadOnlyList<ScreenTimeApp> Apps,
    IReadOnlyList<ScreenTimeDay> Range,
    IReadOnlyList<(string Date, long Seconds)> Totals,
    long Busiest,
    ScreenTimePreferences Preferences)
{
    public IReadOnlySet<string> Hidden => Preferences.Hidden;

    /// <summary>A period of one day (pinned to <paramref name="pinned"/>, or today), or a rolling window.</summary>
    public static ScreenTimeData Build(IScreenTimeSource source, ScreenTimePeriod period, string? pinned)
    {
        var preferences = source.Preferences;
        var hidden = preferences.Hidden;

        if (ScreenTimeRules.ClampPeriod(period) == ScreenTimePeriod.Day)
        {
            var day = source.Day(pinned);
            var apps = ScreenTimeRules.Visible(day.Apps, hidden);
            var total = ScreenTimeRules.Sum(apps);
            return new ScreenTimeData(false, 1, total, ScreenTimeRules.Top(apps, apps.Count), [day], [(day.Date, total)], total, preferences);
        }

        var length = ScreenTimeRules.RangeLength(period);
        var range = source.Range(length);
        var aggregate = ScreenTimeRules.Aggregate(range, hidden);
        var totals = ScreenTimeRules.DayTotals(range, hidden);

        return new ScreenTimeData(true, length, ScreenTimeRules.Sum(aggregate), aggregate, range, totals, ScreenTimeRules.Busiest(totals), preferences);
    }
}

/// <summary>
/// [S-3310] A screen-time widget's place on its view's links: what is hovered and what is selected,
/// kept in step with the other screen-time widgets on the view. Without a board (no view) it is the
/// same state, unshared. UI thread only, as the board is ([S-3306]).
/// </summary>
public sealed class ScreenTimeLinks
{
    private readonly Action _changed;
    private readonly LinkTopic<AppLink> _hoveredTopic;
    private readonly LinkTopic<AppLink> _selectedTopic;
    private LinkMember? _member;

    /// <param name="changed">Called when another widget hovered or selected something; never for this one's own change.</param>
    /// <param name="hovered">[S-11905] The hover topic, named by the kind that takes part (<see cref="LinkTopics.HoveredApp"/>).</param>
    /// <param name="selected">The selection's topic (<see cref="LinkTopics.SelectedApp"/>).</param>
    public ScreenTimeLinks(Action changed, LinkTopic<AppLink> hovered, LinkTopic<AppLink> selected)
    {
        _changed = changed;
        _hoveredTopic = hovered;
        _selectedTopic = selected;
    }

    /// <summary>[S-11900] The app pointed at, for the look: the hover (this widget's or another's).</summary>
    public string? Pointed => Hovered;

    /// <summary>[S-11900] The app picked, for the look.</summary>
    public string? Picked => Selected;

    /// <summary>The app under the pointer or the keyboard cursor, in this widget or another.</summary>
    public string? Hovered { get; private set; }

    /// <summary>The selected app, sticky until changed or cleared ([S-3302]).</summary>
    public string? Selected { get; private set; }

    /// <summary>What to emphasise: the hover, else the selection ([S-3310]).</summary>
    public string? Focus => ScreenTimeRules.Focus(Hovered, Selected);

    /// <summary>Join the board of the view this widget is on (Attach). Reads what is selected there already.</summary>
    public void Join(LinkBoard? board)
    {
        Leave();

        if (board is null)
        {
            return;
        }

        _member = board.Join();
        Hovered = _member.Get(_hoveredTopic)?.App;
        Selected = _member.Get(_selectedTopic)?.App;
        _member.Watch(_hoveredTopic, value => { Hovered = value?.App; _changed(); });
        _member.Watch(_selectedTopic, value => { Selected = value?.App; _changed(); });
    }

    /// <summary>Leave the board (Detach): this widget's hover goes with it, the selection stays ([S-3304]).</summary>
    public void Leave()
    {
        _member?.Dispose();
        _member = null;
        Hovered = null;
        Selected = null;
        Cursor = null;
    }

    /// <summary>Light an app (null: let go of this widget's hover). Returns whether the focus moved.</summary>
    public bool Hover(string? app)
    {
        var before = Focus;

        if (_member is { } member)
        {
            member.Set(_hoveredTopic, app is null ? null : new AppLink(app));
            Hovered = member.Get(_hoveredTopic)?.App;
        }
        else
        {
            Hovered = app;
        }

        return before != Focus;
    }

    /// <summary>[S-3302] Select an app, or let it go when it is the selection.</summary>
    public void Toggle(string app)
    {
        Selected = _member is { } member
            ? member.Toggle(_selectedTopic, new AppLink(app))?.App
            : Selected == app ? null : app;
    }

    /// <summary>[S-3307] The keyboard cursor: the app the arrows last landed on, published as the hover.</summary>
    public string? Cursor { get; private set; }

    /// <summary>The pointer entered a part (or left, with null): the keyboard cursor gives way to it.</summary>
    public bool PointerHover(string? app)
    {
        Cursor = null;
        return Hover(app);
    }

    /// <summary>
    /// [S-3307] [S-1989] The keys every screen-time widget shares, over the parts it shows in order
    /// (<paramref name="keys"/>): Up/Down, Page Up/Down and Home/End move the cursor, which is the
    /// hover the other widgets light; Enter and Space select it (again: let it go); the Menu key opens
    /// its Hide menu (never on Other: hiding has no undo, so never a bare key); Escape lets the cursor
    /// go and keeps the selection, because Escape also arrives whenever the lease ends.
    /// </summary>
    public bool HandleKey(WidgetKey key, IReadOnlyList<string> keys, Func<string, FrameworkElement?> anchor, IScreenTimeSource? source)
    {
        switch (key)
        {
            case WidgetKey.Escape:
                var had = Cursor is not null;
                Cursor = null;
                Hover(null);
                return had;

            case WidgetKey.Enter or WidgetKey.Space:
                if (Cursor is not { } chosen)
                {
                    return false;
                }

                Toggle(chosen);
                return true;

            case WidgetKey.Menu:
                return Cursor is { } app && app != ScreenTimeRules.OtherKey && anchor(app) is { } element
                    && ItemMenu.Open(element, ScreenTimeLook.Menu(app, () => source));

            case WidgetKey.Up or WidgetKey.Down or WidgetKey.Home or WidgetKey.End or WidgetKey.PageUp or WidgetKey.PageDown:
                var at = keys.ToList().IndexOf(Cursor ?? Selected ?? string.Empty);
                if (ItemCursor.Move(keys.Count, at < 0 ? null : at, key) is not { } next)
                {
                    return false;
                }

                Cursor = keys[next];
                Hover(Cursor);
                return true;

            default:
                return false;
        }
    }

    /// <summary>Select an app outright, whatever was selected (a debug render's preview state).</summary>
    public void Select(string app)
    {
        _member?.Set(_selectedTopic, new AppLink(app));
        Selected = app;
    }

    /// <summary>[S-3302] Clear the selection (a click on the widget's empty space). Returns whether there was one.</summary>
    public bool ClearSelection()
    {
        if (Selected is null)
        {
            return false;
        }

        _member?.Clear(_selectedTopic);
        Selected = null;
        return true;
    }
}

/// <summary>
/// The screen-time widgets' shared words and the one way to hide an app.
/// </summary>
public static class ScreenTimeLook
{
    /// <summary>[S-2272] An app's icon <paramref name="side"/> square over the program glyph, which stands until the icon is extracted, or for good without one.</summary>
    public static FrameworkElement Icon(string? path, double side)
    {
        var fallback = Family.Glyph(Glyphs.Program, side, ColourRole.TextSecondary);
        if (path is not { Length: > 0 })
        {
            return fallback;
        }

        var holder = new Grid { Width = side, Height = side };
        var icon = new AppIconLead(fallback, () => holder, () => (int)Math.Ceiling(side * Math.Max(1, holder.XamlRoot?.RasterizationScale ?? 2)));
        icon.Image.Width = side;
        icon.Image.Height = side;
        holder.Children.Add(fallback);
        holder.Children.Add(icon.Image);
        holder.ActualThemeChanged += (_, _) => icon.ThemeChanged();
        icon.Show(path);
        return holder;
    }

    /// <summary>
    /// [S-455] [S-3322] Hide an app from every screen-time widget. Its time is still recorded; the
    /// selection's page lists it with a way back. "Other" is never an app.
    /// </summary>
    public static void Hide(IScreenTimeSource? source, string app)
    {
        if (source is null || app == ScreenTimeRules.OtherKey || source.Preferences.Hidden.Contains(app))
        {
            return;
        }

        var next = source.Preferences.Copy();
        next.Hidden.Add(app);
        source.SetPreferences(next);
    }

    /// <summary>[S-3322] An app's menu: hide it from every screen-time widget.</summary>
    public static IReadOnlyList<ItemMenuEntry> Menu(string app, Func<IScreenTimeSource?> source)
        => [new ItemMenuEntry(Glyphs.Hide, Str.Screentime_HideApp.Text(), () => Hide(source(), app), Section: MenuSection.Remove)];
}

/// <summary>
/// [S-450] [S-1110] How a screen-time widget follows the tracker, the same for the four: it hears the tracker's changes
/// (no timer of its own: the tracker ticks, and says so) and the language, hands its day navigation the tracker's today
/// (so the two never disagree about midnight), and redraws. Owned by the view: <see cref="Attach"/> in its Attach,
/// <see cref="Detach"/> in its Detach; a sample or preview hands its own source through <see cref="Use"/>.
/// </summary>
public sealed class ScreenTimeFeed(Action changed, ScreenTimeDayNav nav)
{
    /// <summary>The tracker followed now, or null while nothing records (or the view is detached).</summary>
    public IScreenTimeSource? Source { get; private set; }

    /// <summary>Follow <paramref name="source"/> (the host's tracker) and the language.</summary>
    public void Attach(IScreenTimeSource? source)
    {
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        Use(source);
    }

    /// <summary>Let go of the tracker and the language.</summary>
    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        Use(null);
    }

    /// <summary>Follow <paramref name="source"/> instead (a sample's or a preview's own); null follows nothing.</summary>
    public void Use(IScreenTimeSource? source)
    {
        if (ReferenceEquals(Source, source))
        {
            return;
        }

        if (Source is not null)
        {
            Source.Changed -= changed;
        }

        Source = source;
        if (source is not null)
        {
            source.Changed += changed;
        }

        nav.Today = source is null ? null : () => source.Today;
    }

    private void OnLanguage(Locale locale) => changed();
}

/// <summary>
/// [S-454] The day a screen-time widget shows: its own, a click on its bar
/// in Screen time, the Left and Right keys and a day selected on the view; back to today is the card
/// menu's (<see cref="ContextActions"/>) too.
/// </summary>
/// <param name="moved">Called after the pinned day changed, to redraw.</param>
public sealed class ScreenTimeDayNav(Action moved)
{
    /// <summary>[S-454] The day shown, or null for today (which follows the clock across midnight).</summary>
    public string? Pinned { get; set; }

    /// <summary>The source's today, so the navigation and the tracker never disagree about midnight.</summary>
    public Func<LocalDay>? Today { get; set; }

    /// <summary>[S-454] Whether there is a day before the one shown.</summary>
    public bool CanBack => ScreenTimeRules.CanGoBack(Pinned, CurrentDay());

    /// <summary>[S-454] The card menu's "Back to today" while a past day is pinned.</summary>
    public IReadOnlyList<WidgetAction> ContextActions
        => Pinned is null ? [] : [new WidgetAction(Glyphs.Calendar, Str.Screentime_BackToToday.Text(), () => { Pinned = null; moved(); })];

    /// <summary>
    /// [S-11928] A day selected on the view (a calendar's click): pinned as far as the arrows could take it
    /// (<see cref="ScreenTimeRules.PinFor"/>: a day after today is today, one before the history its oldest
    /// day); a selection let go is today again. Returns whether the day shown changed; the caller redraws.
    /// </summary>
    public bool Select(DateOnly? day)
    {
        var pin = day is { } d ? ScreenTimeRules.PinFor(d, CurrentDay()) : null;
        if (pin == Pinned)
        {
            return false;
        }

        Pinned = pin;
        return true;
    }

    /// <summary>[S-1989] The day before or after, never past today nor the history. Returns whether it moved.</summary>
    public bool StepKey(bool forward)
    {
        if (forward ? Pinned is null : !CanBack)
        {
            return false;
        }

        Pinned = ScreenTimeRules.Step(Pinned, CurrentDay(), forward ? 1 : -1);
        moved();
        return true;
    }

    private LocalDay CurrentDay() => Today?.Invoke() ?? LocalDay.From(DateTimeOffset.Now);
}
