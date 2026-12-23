using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>One app's part of the period (or Other's): an item of the list, the app a focus lands on.</summary>
/// <param name="Key">The app key, or <see cref="ScreenTimeRules.OtherKey"/> for the remainder.</param>
/// <param name="Fraction">Share of the total, 0..1.</param>
/// <param name="Start">Where the segment starts, as a share of the total.</param>
public sealed record ScreenTimeSegment(
    string Key,
    string Name,
    string? Path,
    long Seconds,
    double Fraction,
    double Start,
    bool IsOther);

/// <summary>Whether a pinned day is today, yesterday, or just a date.</summary>
public enum ScreenTimeDayKind
{
    Today = 0,
    Yesterday = 1,
    Date = 2,
}

/// <summary>
/// What the screen-time widget draws, decided without drawing it: durations, the apps' parts, the window's days, hidden apps,
/// averages and shares.
/// </summary>
public static class ScreenTimeRules
{
    /// <summary>
    /// [S-3312] How many apps the total's focus tells apart by name; the rest lands on one "Other".
    /// </summary>
    public const int DrawingApps = 7;

    /// <summary>The key of the aggregate remainder wedge. Never a real app key: those are file stems.</summary>
    public const string OtherKey = "__other__";

    /// <summary>[S-454] The day navigation reaches back this many days from today.</summary>
    public const int MaxHistoryOffset = 89;

    /// <summary>[S-452] <c>3h 24m</c> from an hour, <c>12m</c> from a minute, <c>&lt;1m</c> below.</summary>
    public static string FormatDuration(double seconds) => FormatDuration(Strings.Current, seconds);

    /// <summary><see cref="FormatDuration(double)"/> in an explicit language: "3h 24m", "3 Std. 24 Min.".</summary>
    public static string FormatDuration(Locale locale, double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 60)
        {
            return Strings.Format(locale, Str.WidgetsC_ScreenTime_Dur_LessThanMinute, ("minutes", 1));
        }

        var whole = (long)seconds;

        if (whole >= 3600)
        {
            return Strings.Format(locale, Str.WidgetsC_ScreenTime_Dur_HoursMinutes, ("hours", whole / 3600), ("minutes", whole % 3600 / 60));
        }

        return Strings.Format(locale, Str.WidgetsC_ScreenTime_Dur_Minutes, ("minutes", whole / 60));
    }

    /// <summary>
    /// [S-3351] How many apps a list of <paramref name="rows"/> rows names: all of them when they fit,
    /// else all but the last row, which is "Other" — so the rows always add up to the total. [S-20798] One row alone names the
    /// busiest app: "Other" with the whole time says nothing.
    /// </summary>
    public static int ListNamed(int rows, int appCount)
    {
        var apps = Math.Max(0, appCount);
        var shown = Math.Max(0, rows);
        return apps <= shown ? apps : Math.Max(Math.Min(1, shown), shown - 1);
    }

    /// <summary>[S-3321] An unknown period from a hand-edited file reads as a day.</summary>
    public static ScreenTimePeriod ClampPeriod(ScreenTimePeriod period)
        => Enum.IsDefined(period) ? period : ScreenTimePeriod.Day;

    /// <summary>[S-3330] The chart draws days: a day period, or an unknown one, reads as the week.</summary>
    public static ScreenTimePeriod ChartPeriod(ScreenTimePeriod period)
        => period == ScreenTimePeriod.Month ? ScreenTimePeriod.Month : ScreenTimePeriod.Week;

    /// <summary>[S-451] Days a period covers: 1, 7 or 30.</summary>
    public static int RangeLength(ScreenTimePeriod period) => period switch
    {
        ScreenTimePeriod.Week => 7,
        ScreenTimePeriod.Month => 30,
        _ => 1,
    };

    /// <summary>[S-455] The apps that are not hidden.</summary>
    public static List<ScreenTimeApp> Visible(IEnumerable<ScreenTimeApp> apps, IReadOnlySet<string> hidden)
        => [.. apps.Where(app => !hidden.Contains(app.App))];

    /// <summary>[S-455] Seconds of the given apps; negatives count as none. What is shown always sums to what is drawn.</summary>
    public static long Sum(IEnumerable<ScreenTimeApp> apps) => apps.Sum(app => Math.Max(0, app.Seconds));

    /// <summary>[S-452] Busiest first, capped.</summary>
    public static List<ScreenTimeApp> Top(IEnumerable<ScreenTimeApp> apps, int maxApps)
        => [.. apps.OrderByDescending(app => app.Seconds).ThenBy(app => app.App, StringComparer.Ordinal).Take(Math.Max(0, maxApps))];

    /// <summary>
    /// [S-452] The ring's wedges: the busiest apps up to the cap, then one "Other" wedge for the rest,
    /// so the ring always sums to the whole. Offsets are worked out from cumulative seconds rather
    /// than summed fractions, so wedge edges meet without a seam. Empty when there is nothing to draw.
    /// </summary>
    public static List<ScreenTimeSegment> Segments(IEnumerable<ScreenTimeApp> apps, long total, int cap, string otherLabel)
    {
        var segments = new List<ScreenTimeSegment>();

        if (total <= 0)
        {
            return segments;
        }

        long covered = 0;

        foreach (var app in Top(apps, cap))
        {
            var seconds = Math.Max(0, app.Seconds);
            segments.Add(new ScreenTimeSegment(
                app.App,
                app.Name,
                app.Path,
                seconds,
                Math.Min(1, (double)seconds / total),
                Math.Min(1, (double)covered / total),
                false));

            covered += seconds;
        }

        var rest = total - covered;
        if (rest >= 1)
        {
            segments.Add(new ScreenTimeSegment(
                OtherKey,
                otherLabel,
                null,
                rest,
                Math.Min(1, (double)rest / total),
                Math.Min(1, (double)covered / total),
                true));
        }

        return segments;
    }

    /// <summary>[S-454] Each day's shown seconds, oldest first, re-derived without the hidden apps. Zero days stay.</summary>
    public static List<(string Date, long Seconds)> DayTotals(IEnumerable<ScreenTimeDay> days, IReadOnlySet<string> hidden)
        => [.. days.Select(day => (day.Date, Sum(Visible(day.Apps, hidden))))];

    /// <summary>[S-456] The window's busiest day, the scale both window drawings use.</summary>
    public static long Busiest(IEnumerable<(string Date, long Seconds)> totals)
        => totals.Aggregate(0L, (max, day) => Math.Max(max, Math.Max(0, day.Seconds)));

    /// <summary>
    /// [S-455] The hidden apps' list (owner, 2026-12-11: "hidden apps should just be a searchable list with a tick mark when the
    /// app is shown"): every app the history knows (<paramref name="known"/>, hidden ones too) and every hidden key it no longer
    /// knows (named from its key), once each, by name (any case, then key), each shown unless <paramref name="hidden"/> holds it.
    /// </summary>
    public static List<(string App, string Name, bool Shown)> ShownApps(IEnumerable<ScreenTimeApp> known, IReadOnlySet<string> hidden)
    {
        ArgumentNullException.ThrowIfNull(known);
        ArgumentNullException.ThrowIfNull(hidden);
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var app in known)
        {
            names.TryAdd(app.App, app.Name);
        }

        foreach (var key in hidden)
        {
            names.TryAdd(key, AppNames.Prettify(key));
        }

        return [.. names
            .OrderBy(a => a.Value, StringComparer.OrdinalIgnoreCase)
            .ThenBy(a => a.Key, StringComparer.Ordinal)
            .Select(a => (a.Key, a.Value, !hidden.Contains(a.Key)))];
    }

    /// <summary>
    /// [S-456] The window's apps summed into one list, busiest first, hidden apps left out: the
    /// window's legend, and the order every stacked bar is split in.
    /// </summary>
    public static List<ScreenTimeApp> Aggregate(IEnumerable<ScreenTimeDay> days, IReadOnlySet<string> hidden)
    {
        var byApp = new Dictionary<string, ScreenTimeApp>(StringComparer.Ordinal);

        foreach (var day in days)
        {
            foreach (var app in day.Apps)
            {
                if (hidden.Contains(app.App))
                {
                    continue;
                }

                var seconds = Math.Max(0, app.Seconds);
                byApp[app.App] = byApp.TryGetValue(app.App, out var known)
                    ? known with { Seconds = known.Seconds + seconds, Path = known.Path ?? app.Path }
                    : app with { Seconds = seconds };
            }
        }

        return [.. byApp.Values.OrderByDescending(app => app.Seconds).ThenBy(app => app.App, StringComparer.Ordinal)];
    }

    /// <summary>
    /// [S-453] Per-day average over a window: the total divided by the window's length, so idle days
    /// count as zero and the per-app averages add up to the window's.
    /// </summary>
    public static double DailyAverage(double seconds, int days) => days > 0 && seconds > 0 ? seconds / days : 0;

    /// <summary>[S-453] An app's share of the shown total, 0..1; 0 when there is no total.</summary>
    public static double Share(long seconds, long total) => total > 0 && seconds > 0 ? Math.Min(1, (double)seconds / total) : 0;

    /// <summary>[S-454] What a pinned day is relative to today. A null pin follows today.</summary>
    public static ScreenTimeDayKind Describe(string? pinned, LocalDay today)
    {
        if (pinned is null || !LocalDay.TryParse(pinned, out var day) || day >= today)
        {
            return ScreenTimeDayKind.Today;
        }

        return day == today.AddDays(-1) ? ScreenTimeDayKind.Yesterday : ScreenTimeDayKind.Date;
    }

    /// <summary>
    /// [S-454] Step the pinned day by <paramref name="delta"/> days, within today and
    /// <see cref="MaxHistoryOffset"/> days back. Reaching today unpins (null): "today" then follows the
    /// clock, while any other day stays the date it is, even across midnight.
    /// </summary>
    public static string? Step(string? pinned, LocalDay today, int delta)
    {
        var from = pinned is not null && LocalDay.TryParse(pinned, out var day) && day < today ? day : today;
        var oldest = today.AddDays(-MaxHistoryOffset);
        var to = from.AddDays(delta);

        if (to < oldest)
        {
            to = oldest;
        }

        return to >= today ? null : to.Key;
    }

    /// <summary>
    /// [S-11928] The pinned day for a day selected on the view (<c>SelectedDate</c>), as the day arrows could
    /// reach it: today (null, following the clock) for today or any day after it, the oldest day of the
    /// history (<see cref="MaxHistoryOffset"/> back) for a day before that, else the day itself.
    /// </summary>
    public static string? PinFor(DateOnly selected, LocalDay today) => Step(null, today, selected.DayNumber - today.Date.DayNumber);

    /// <summary>[S-454] Whether the navigation can go one day further back.</summary>
    public static bool CanGoBack(string? pinned, LocalDay today)
        => pinned is null || !LocalDay.TryParse(pinned, out var day) || day > today.AddDays(-MaxHistoryOffset);

    /// <summary>[S-454] The navigation's label: Today, Yesterday, or the weekday and date.</summary>
    public static string DayLabel(string? pinned, LocalDay today) => DayLabel(Strings.Current, pinned, today);

    /// <summary><see cref="DayLabel(string?, LocalDay)"/> in an explicit language.</summary>
    public static string DayLabel(Locale locale, string? pinned, LocalDay today) => Describe(pinned, today) switch
    {
        ScreenTimeDayKind.Yesterday => Strings.Get(locale, Str.Common_Yesterday),
        ScreenTimeDayKind.Date when LocalDay.TryParse(pinned, out var day) => LocaleFormat.Date(locale, day.Date, DateStyle.WeekdayMonthDayShort),
        _ => Strings.Get(locale, Str.Common_Today),
    };

    /// <summary>
    /// [S-454] [S-12803] The day line's height over a screen-time widget's content: its line and the gap under it for
    /// a day (its arrows step the day, and the line says which), none for a window (the last 7 or 30 days): words that
    /// only name the period are the group's Header widget's to say, once ([S-12801]). [S-12834] The line's whole-cell band.
    /// </summary>
    public static double DayLine(ScreenTimePeriod period)
        => ClampPeriod(period) == ScreenTimePeriod.Day ? LineRules.NaturalBand : 0;

    /// <summary>[S-454] What a window period is called (the page's choice).</summary>
    /// [S-1115] The day count is a placeholder, so it is written in the language's own digits.
    public static string PeriodLabel(ScreenTimePeriod period) => period switch
    {
        ScreenTimePeriod.Week => Str.Screentime_Last7Days.Format(("count", RangeLength(period))),
        ScreenTimePeriod.Month => Str.Screentime_Last30Days.Format(("count", RangeLength(period))),
        _ => Str.Common_Today.Text(),
    };

    /// <summary>[S-3310] What a screen-time widget emphasises: the hover when there is one, else the selection.</summary>
    public static string? Focus(string? hovered, string? selected) => hovered ?? selected;

    /// <summary>
    /// [S-3312] Where a focused app lands among the parts a widget draws: on its own part, else —
    /// when it is one of the period's <paramref name="apps"/> folded into "Other" — on the Other
    /// part, else nowhere (hidden, or not used in this period). An app linked from a longer list
    /// still lights something in a ring of seven.
    /// </summary>
    public static string? FocusPart(string? focus, IReadOnlyList<ScreenTimeSegment> parts, IEnumerable<ScreenTimeApp> apps)
    {
        if (focus is null)
        {
            return null;
        }

        if (parts.Any(part => part.Key == focus))
        {
            return focus;
        }

        return parts.Any(part => part.IsOther) && apps.Any(app => app.App == focus) ? OtherKey : null;
    }
}
