using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;

namespace Themia.Widget.ScreenTime;

/// <summary>One app of the period on the face: its time and its share of all of it.</summary>
public sealed record ScreenTimeShownApp(string Key, string Name, string? Path, string Time, string Share);

/// <summary>The words of a face that change with the time used and with the day shown.</summary>
/// <param name="Periods">What the day can be called, each to be given room; empty where the period's words never change.</param>
/// <param name="ShortPeriods">The same for <see cref="ScreenTimeShown.ShortPeriod"/>.</param>
public sealed record ScreenTimeSaid(
    IReadOnlyList<string> Periods, IReadOnlyList<string> ShortPeriods, IReadOnlyList<string> Figures, string? Compare, string Phrase, IReadOnlyList<string> CompareLines, IReadOnlyList<(FaceSay Says, string Words)> Facts);

/// <summary>
/// [S-21144] Everything the face can say, in words, worked out before anything is laid out: the widest card says all of it, a
/// smaller one less (<see cref="ScreenTimeArrangement"/>).
/// </summary>
/// <param name="Name">"Screen time", or the app followed.</param>
/// <param name="App">The app followed; null: the total.</param>
/// <param name="Figures">The time, longest form first: "2h 7m", "2h", "2". The one form "--" while nothing is recorded.</param>
/// <param name="Period">"Today", "Mon 21 Dec", "7 days".</param>
/// <param name="ShortPeriod">The same for the smallest cards: "Mon".</param>
/// <param name="Compare">"Usually 4h 44m", or a window's "3h 18m a day"; null: nothing to compare with yet.</param>
/// <param name="Phrase">The period and what it is compared with in one line: "Today, usually 4h 44m".</param>
/// <param name="CompareLines">The same as <paramref name="Compare"/> on two lines, for a card a word wide.</param>
/// <param name="Facts">The sum of the days shown and of those before them, as far as there are any.</param>
/// <param name="Month">The last 30 days, for the largest card; null where the days shown are those already, or one app's.</param>
/// <param name="Steps">Whether the day can be stepped.</param>
/// <param name="Reason">Why there is nothing to show; null while there is.</param>
public sealed record ScreenTimeShown(
    string Name,
    ScreenTimeShownApp? App,
    IReadOnlyList<string> Figures,
    string Period,
    string ShortPeriod,
    string? Compare,
    string Phrase,
    IReadOnlyList<string> CompareLines,
    IReadOnlyList<(FaceSay Says, string Words)> Facts,
    ScreenTimeChart? Days,
    ScreenTimeChart? Month,
    string MonthTitle,
    string MonthAverage,
    IReadOnlyList<ScreenTimeShownApp> Apps,
    Func<int, string> RestTime,
    bool Steps,
    string? Reason)
{
    /// <summary>
    /// [S-21144] The same words at the longest they can get (every day used to its last minute): a card's parts and sizes are chosen by
    /// these, so they never change while the time counts up. Null: nothing here changes.
    /// </summary>
    public ScreenTimeSaid? Longest { get; init; }

    /// <summary>[S-21152] <paramref name="Reason"/> said shorter, longest first, for a card without its room.</summary>
    public IReadOnlyList<string> ShortReasons { get; init; } = [];

    /// <summary>[S-21152] It records, only nothing was used: the card says of which day or days, then the reason. False where nothing records.</summary>
    public bool Idle { get; init; }

    /// <summary>[S-21153] Whether any app has a picture: a list where none has starts with the names, not with a column of one glyph.</summary>
    public bool Pictured => Apps.Any(a => a.Path is not null);

    /// <summary>[S-11500] The widget's name.</summary>
    public static string Title => ScreenTimeStr.ScreenTime_Label.Text();

    /// <summary>[S-11501] Nothing records: no time, no days, and why.</summary>
    public static ScreenTimeShown Off(ScreenTimePeriod period)
    {
        var days = ScreenTimeRules.RangeLength(period);
        var words = days == 1 ? Str.Common_Today.Text() : Str.Kit_UnitDays.Plural(days);
        return new ScreenTimeShown(Title, null, ["--"], words, words, null, words, [], [], null, null, string.Empty, string.Empty, [], _ => string.Empty, false,
            Str.WidgetsC_ScreenTime_Recorded.Text())
        {
            ShortReasons = [Str.WidgetsC_ScreenTime_NotRecorded.Text(), Str.Message_Off.Text()],
        };
    }

    /// <summary>
    /// The face of <paramref name="period"/> from the history. <paramref name="pinned"/>: the day stepped back to, null for today.
    /// <paramref name="focus"/>: the app followed on the view ([S-3310]); one the period does not know, or a hidden one, follows nothing.
    /// </summary>
    public static ScreenTimeShown Of(IScreenTimeSource source, ScreenTimePeriod period, string? pinned, string? focus)
    {
        ArgumentNullException.ThrowIfNull(source);
        var today = source.Today;
        var data = ScreenTimeData.Build(source, period, pinned);
        var hidden = data.Hidden;
        var day = !data.Window && pinned is not null && LocalDay.TryParse(pinned, out var chosen) && chosen < today ? chosen : today;
        var back = day.DaysUntil(today);
        var length = data.Window ? data.Days : 7;

        // One read of the history holds the days shown, those before them and what is usual for the chosen one.
        var range = source.Range(Math.Max(Math.Max(ScreenTimeRules.UsualRange(back), 2 * length), 30));
        var followed = focus is null ? null : data.Apps.FirstOrDefault(a => a.App == focus);
        var app = followed?.App;
        var seconds = followed?.Seconds ?? data.Total;
        double? level = data.Window ? ScreenTimeRules.DailyAverage(seconds, data.Days) : ScreenTimeRules.Usual(range, day, hidden, app);
        var label = data.Window ? Str.Kit_UnitDays.Plural(data.Days) : ScreenTimeRules.DayLabel(pinned, today);
        var window = ScreenTimeRules.Window(range, length, data.Window ? 0 : back);
        if (window.Days.All(d => ScreenTimeRules.Seconds(d, hidden) == 0))
        {
            // [S-21152] Nothing in all the days shown: one sentence says it, no row of empty bars.
            return Off(period) with
            {
                Figures = [ScreenTimeRules.Length(0)],
                Period = label,
                ShortPeriod = ShortLabel(),
                Phrase = label,
                Steps = !data.Window,
                Idle = true,
                Reason = (data.Window || back > 0 ? Str.WidgetsC_ScreenTime_NoActivityPeriod : Str.Screentime_NoActivity).Text(),
                ShortReasons = [Str.Screentime_NoActivity.Text()],
                Longest = data.Window ? null : new ScreenTimeSaid(ScreenTimeRules.HeldDays(), ScreenTimeRules.HeldWeekdays(), [ScreenTimeRules.Length(0)], null, string.Empty, [], []),
            };
        }

        var apps = data.Apps.Select(a => Row(a, data.Total)).ToList();
        IReadOnlyList<string> held = data.Window ? [] : ScreenTimeRules.HeldDays();
        var said = Say(label, seconds, level, Sums(range, window, data, hidden, app, seconds, back));
        var longest = Say(
            data.Window ? label : HeldTime.Widest(held), data.Window ? Full(length) : ScreenTimeRules.FullDay, level is null ? null : ScreenTimeRules.FullDay, FullFacts(said.Facts, length, back));

        return new ScreenTimeShown(
            followed?.Name ?? Title,
            followed is null ? null : Row(followed, data.Total),
            said.Figures,
            label,
            ShortLabel(),
            said.Compare,
            said.Phrase,
            said.CompareLines,
            said.Facts,
            Chart(window.Days, hidden, app, window.Hot, level, data.Window),
            data.Window && data.Days > 7 || app is not null ? null : Chart([.. range.TakeLast(30)], hidden, null, back < 30 ? 29 - back : -1, null, false),
            ScreenTimeRules.PeriodLabel(ScreenTimePeriod.Month),
            Str.Screentime_PerDay.Format(("value", ScreenTimeRules.Length(ScreenTimeRules.DailyAverage(range.TakeLast(30).Sum(d => ScreenTimeRules.Seconds(d, hidden)), 30)))),
            apps,
            named => ScreenTimeRules.Length(data.Apps.Skip(named).Sum(a => a.Seconds)),
            !data.Window,
            null)
        {
            Longest = longest,
        };

        string ShortLabel() => !data.Window && back > 0 ? CalendarText.WeekdayShort(day.DayOfWeek) : label;

        ScreenTimeSaid Say(string named, long total, double? against, IReadOnlyList<(FaceSay Says, string Words)> facts)
        {
            IReadOnlyList<string> shorts = data.Window ? [] : ScreenTimeRules.HeldWeekdays();
            if (against is not { } value)
            {
                return new ScreenTimeSaid(held, shorts, Forms(total), null, named, [], facts);
            }

            var words = ScreenTimeRules.Length(value);
            var compare = (data.Window ? Str.Screentime_PerDay : Str.WidgetsC_ScreenTime_Usually).Format(("value", words));
            return data.Window
                ? new ScreenTimeSaid(held, shorts, Forms(total), compare, Str.WidgetsC_ScreenTime_PeriodTotal.Format(("period", named), ("value", compare)), [compare], facts)
                : new ScreenTimeSaid(held, shorts, Forms(total), compare, Str.WidgetsC_ScreenTime_DayUsually.Format(("day", named), ("value", words)), [Str.WidgetsC_ScreenTime_UsuallyWord.Text(), words], facts);
        }
    }

    /// <summary>So many days used to their last minute: "167h 59m".</summary>
    private static long Full(int days) => (days * 24L * 3600) - 60;

    /// <summary>The same facts about <paramref name="length"/> days used to their last minute.</summary>
    private static List<(FaceSay Says, string Words)> FullFacts(IReadOnlyList<(FaceSay Says, string Words)> facts, int length, int back)
    {
        var full = ScreenTimeRules.Length(Full(length));
        return [.. facts.Select(f => (f.Says, f.Says == FaceSay.Sum ? InDays(full, length) : f.Says == FaceSay.Share ? OfDay(ScreenTimeLook.Percent(1, 1), back) : DaysBefore(full, length)))];
    }

    private static string InDays(string value, int count) => Str.WidgetsC_ScreenTime_InDays.Format(("value", value), ("count", count));

    private static string OfDay(string share, int back)
        => (back == 0 ? Str.WidgetsC_ScreenTime_ShareOfToday : Str.WidgetsC_ScreenTime_ShareOfDay).Format(("share", share));

    private static string DaysBefore(string value, int count)
        => count > 7 ? Str.WidgetsC_ScreenTime_DaysBefore.Format(("count", count), ("value", value)) : Str.WidgetsC_ScreenTime_WeekBefore.Format(("value", value));

    private static ScreenTimeShownApp Row(ScreenTimeApp app, long total)
        => new(app.App, app.Name, app.Path, ScreenTimeRules.Length(app.Seconds), ScreenTimeLook.Percent(app.Seconds, total));

    /// <summary>[S-21144] A time from its whole form to the one that fits the smallest card, its hours rounded as over the bars ([S-21143]).</summary>
    internal static IReadOnlyList<string> Forms(long seconds)
    {
        var (hours, minutes) = ((long)Math.Round(seconds / 3600.0, MidpointRounding.AwayFromZero), seconds / 60);
        return seconds >= 3600
            ? [ScreenTimeRules.Length(seconds), ScreenTimeRules.ShortLength(seconds), LocaleFormat.Integer(hours)]
            : [ScreenTimeRules.Length(seconds), LocaleFormat.Integer(minutes)];
    }

    private static ScreenTimeChart Chart(IReadOnlyList<ScreenTimeDay> days, IReadOnlySet<string> hidden, string? app, int hot, double? level, bool across)
        => new([.. days.Select(d => ScreenTimeBar.Of(LocalDay.TryParse(d.Date, out var date) ? date : default, ScreenTimeRules.Seconds(d, hidden, app)))],
            hot, level, across);

    private static List<(FaceSay Says, string Words)> Sums(
        IReadOnlyList<ScreenTimeDay> range, ScreenTimeWindow window, ScreenTimeData data, IReadOnlySet<string> hidden, string? app, long seconds, int back)
    {
        var facts = new List<(FaceSay Says, string Words)>();
        if (!data.Window)
        {
            var sum = window.Days.Sum(d => ScreenTimeRules.Seconds(d, hidden, app));
            facts.Add((FaceSay.Sum, InDays(ScreenTimeRules.Length(sum), window.Days.Count)));
        }

        if (app is not null && !data.Window)
        {
            facts.Add((FaceSay.Share, OfDay(ScreenTimeLook.Percent(seconds, data.Total), back)));
            return facts;
        }

        // The days before those shown: a chosen day that ends its own window is set against the seven before that.
        var shown = back < window.Days.Count ? range : [.. range.Take(range.Count - back)];
        if (ScreenTimeRules.Before(shown, window.Days.Count, hidden, app) is { } before)
        {
            facts.Add((FaceSay.Before, DaysBefore(ScreenTimeRules.Length(before), window.Days.Count)));
        }

        return facts;
    }
}
