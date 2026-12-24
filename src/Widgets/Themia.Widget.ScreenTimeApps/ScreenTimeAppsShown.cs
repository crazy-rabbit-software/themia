using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>[S-3350] One app of the list in words.</summary>
/// <param name="Times">Its time over the period: "7h 40m", and its rounded hours for the smallest card: "8h".</param>
/// <param name="Part">Its part of all the period's time, 0..1: what its bar fills.</param>
/// <param name="Share">The same in words: "33%".</param>
/// <param name="Beside">Its time today in a window ("47m"), or what is usual for it on such a day; null: nothing to compare with yet.</param>
/// <param name="BesideWords">The same as a phrase: "47m today", "usually 1h 46m".</param>
/// <param name="Seconds">The same as a length, for the shared list's item.</param>
/// <param name="Before">Its time in the week before a week; null for any other period and where there was none.</param>
public sealed record ScreenTimeAppShown(
    string Key, string Name, string? Path, IReadOnlyList<string> Times, double Part, string Share, string? Beside, string? BesideWords, string? Before, long Seconds);

/// <summary>
/// [S-21162] The widest the running words of a period get, which every form is chosen by: no card changes its form with the time that passes or
/// the day shown.
/// </summary>
/// <param name="Whole">An app's time: "167h 59m".</param>
/// <param name="Short">Its short forms: "168h", "59m".</param>
/// <param name="Beside">Its time today or its usual time: "23h 59m".</param>
/// <param name="BesideWords">"23h 59m today".</param>
/// <param name="Share">"100%".</param>
/// <param name="Phrases">The title bar's: "7 days, 167h 59m", "7 days"; for a day its weekday alone too.</param>
/// <param name="Period">A day at its widest, "Wed, Nov 25"; a window's own words.</param>
/// <param name="Within">The same inside a phrase.</param>
/// <param name="Peak">The days' peak: "Peak 23h 59m".</param>
public sealed record ScreenTimeAppsLongest(string Whole, IReadOnlyList<string> Short, string Beside, string BesideWords, string Share, IReadOnlyList<string> Phrases, string Period, string Within, string Peak);

/// <summary>
/// [S-3350] [S-21160] Everything the app list can say, in words, busiest app first and every app there is; what of it stands in a
/// box is <see cref="ScreenTimeAppsArrangement"/>'s.
/// </summary>
/// <param name="Period">"7 days", "Today", "Mon 21 Dec".</param>
/// <param name="Total">All the apps' time together.</param>
/// <param name="Phrases">What the title bar says at its end, longest first: "7 days, 23h 8m", "7 days"; for a day "Tue, Dec 22", then "Tue".</param>
/// <param name="Within">The period inside a phrase: "in 7 days", "today".</param>
/// <param name="BesideTitle">The title over the column of <see cref="ScreenTimeAppShown.Beside"/>: "Today", "Usually".</param>
/// <param name="Days">The days of the app picked, else of the busiest; null for a day.</param>
/// <param name="DaysTitle">"Visual Studio Code, day by day".</param>
/// <param name="DaysPeak">"Peak 2h 3m".</param>
/// <param name="Steps">Whether the day can be stepped.</param>
/// <param name="Reason">Why there are no apps; null while there are.</param>
public sealed record ScreenTimeAppsShown(
    string Period,
    string Total,
    IReadOnlyList<string> Phrases,
    string Within,
    string BesideTitle,
    IReadOnlyList<ScreenTimeAppShown> Apps,
    ScreenTimeChart? Days,
    string DaysTitle,
    string DaysPeak,
    bool Steps,
    string? Reason)
{
    /// <summary>[S-21153] Whether any app has a picture: a list where none has starts with the names, not with a column of one glyph.</summary>
    public bool Pictured => Apps.Any(a => a.Path is not null);

    /// <summary>[S-21162] A window's length in short for the least title bar: "7d"; null for a day.</summary>
    public string? Brief { get; init; }

    /// <summary>[S-21167] The app whose days stand under the list, where its title has no room: "Visual Studio Code".</summary>
    public string DaysApp { get; init; } = string.Empty;

    /// <summary>The widest its running words get; null where there are none.</summary>
    public ScreenTimeAppsLongest? Longest { get; init; }

    /// <summary>[S-21161] Nothing records: no apps, and why.</summary>
    public static ScreenTimeAppsShown Off(ScreenTimePeriod period)
    {
        var words = ScreenTimeRules.ClampPeriod(period) == ScreenTimePeriod.Day ? Str.Common_Today.Text() : Str.Kit_UnitDays.Plural(ScreenTimeRules.RangeLength(period));
        return new ScreenTimeAppsShown(words, string.Empty, [words], words, string.Empty, [], null, string.Empty, string.Empty, false, Str.WidgetsC_ScreenTime_Recorded.Text());
    }

    /// <summary>
    /// The list of <paramref name="period"/> from the history. <paramref name="pinned"/>: the day stepped back to, null for today;
    /// <paramref name="picked"/>: the app picked on the view, whose days stand under the list.
    /// </summary>
    public static ScreenTimeAppsShown Of(IScreenTimeSource source, ScreenTimePeriod period, string? pinned, string? picked)
    {
        ArgumentNullException.ThrowIfNull(source);
        var today = source.Today;
        var data = ScreenTimeData.Build(source, period, pinned);
        var hidden = data.Hidden;
        var day = !data.Window && pinned is not null && LocalDay.TryParse(pinned, out var chosen) && chosen < today ? chosen : today;
        var back = day.DaysUntil(today);
        var words = data.Window ? Str.Kit_UnitDays.Plural(data.Days) : ScreenTimeRules.DayLabel(pinned, today);
        var held = data.Window ? words : HeldTime.Widest(ScreenTimeRules.HeldDays());

        // A narrow card's bar has no room for a date: today, or the weekday alone.
        IReadOnlyList<string> brief = data.Window ? [] : [back > 0 ? CalendarText.WeekdayShort(day.DayOfWeek) : words];
        var apps = data.Apps.Where(a => a.Seconds > 0).ToList();
        if (apps.Count == 0)
        {
            return Off(period) with
            {
                Period = words,
                Phrases = [words, .. brief],
                Brief = Short(),
                Steps = !data.Window,
                Reason = (data.Window ? Str.WidgetsC_ScreenTime_NoActivityPeriod : Str.Screentime_NoActivity).Text(),
            };
        }

        // One read of the history holds the period, the week before it and what is usual for the chosen day.
        var range = source.Range(data.Window ? 2 * data.Days : ScreenTimeRules.UsualRange(back));
        var total = ScreenTimeRules.Length(data.Total);
        var chart = data.Window ? apps.FirstOrDefault(a => a.App == picked) ?? apps[0] : null;
        var days = chart is null ? null : Chart([.. range.TakeLast(data.Days)], hidden, chart.App);
        return new ScreenTimeAppsShown(
            words,
            total,
            [Str.WidgetsC_ScreenTime_PeriodTotal.Format(("period", words), ("value", total)), words, .. brief],
            data.Window ? Str.WidgetsC_ScreenTime_WithinDays.Format(("count", data.Days)) : back == 0 ? Str.WidgetsC_ScreenTime_WithinToday.Text() : words,
            (data.Window ? Str.Common_Today : Str.WidgetsC_ScreenTime_UsuallyWord).Text(),
            [.. apps.Select(App)],
            days,
            chart is null ? string.Empty : Str.WidgetsC_ScreenTime_DayByDay.Format(("app", chart.Name)),
            days is null ? string.Empty : Str.WidgetsC_ScreenTime_Peak.Format(("value", ScreenTimeRules.Length(days.Bars.Max(b => b.Seconds)))),
            !data.Window,
            null)
        {
            Longest = Widest(),
            Brief = Short(),
            DaysApp = chart?.Name ?? string.Empty,
        };

        string? Short() => data.Window ? ScreenTimeAppsStr.ScreenTimeApps_DaysShort.Format(("count", LocaleFormat.Integer(data.Days))) : null;

        ScreenTimeAppsLongest Widest()
        {
            var most = data.Days * ScreenTimeRules.FullDay;
            var (whole, one) = (ScreenTimeRules.Length(most), ScreenTimeRules.Length(ScreenTimeRules.FullDay));
            return new ScreenTimeAppsLongest(
                whole, [ScreenTimeRules.ShortLength(most), ScreenTimeRules.Length(59 * 60)], one, BesideOf(one), ScreenTimeLook.Percent(1, 1),
                [Str.WidgetsC_ScreenTime_PeriodTotal.Format(("period", held), ("value", whole)), held, .. data.Window ? [] : new[] { HeldTime.Widest(ScreenTimeRules.HeldWeekdays()) }],
                held, data.Window ? Str.WidgetsC_ScreenTime_WithinDays.Format(("count", data.Days)) : held,
                Str.WidgetsC_ScreenTime_Peak.Format(("value", one)));
        }

        string BesideOf(string time) => (data.Window ? Str.WidgetsC_ScreenTime_ValueToday : Str.WidgetsC_ScreenTime_UsuallyAfter).Format(("value", time));

        ScreenTimeAppShown App(ScreenTimeApp app)
        {
            double? beside = data.Window ? ScreenTimeRules.Seconds(range[^1], hidden, app.App) : ScreenTimeRules.Usual(range, day, hidden, app.App);
            var time = beside is { } b ? ScreenTimeRules.Length(b) : null;
            var before = data.Window && data.Days == 7 ? ScreenTimeRules.Before(range, data.Days, hidden, app.App) : null;
            var whole = ScreenTimeRules.Length(app.Seconds);
            return new ScreenTimeAppShown(
                app.App,
                app.Name,
                app.Path,
                app.Seconds >= 3600 ? [whole, ScreenTimeRules.ShortLength(app.Seconds)] : [whole],
                ScreenTimeRules.Share(app.Seconds, data.Total),
                ScreenTimeLook.Percent(app.Seconds, data.Total),
                time,
                time is null ? null : BesideOf(time),
                before is { } earlier ? ScreenTimeRules.Length(earlier) : null,
                app.Seconds);
        }
    }

    private static ScreenTimeChart Chart(IReadOnlyList<ScreenTimeDay> days, IReadOnlySet<string> hidden, string app)
        => new([.. days.Select(d => ScreenTimeBar.Of(LocalDay.TryParse(d.Date, out var date) ? date : default, ScreenTimeRules.Seconds(d, hidden, app)))],
            days.Count - 1, null, false);
}
