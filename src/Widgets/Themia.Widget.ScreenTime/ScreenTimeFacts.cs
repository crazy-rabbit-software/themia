using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.ScreenTime;

/// <summary>[S-22651] One day of the graph: how long it was, and in the split style by which apps, the week's busiest first and the rest last.</summary>
/// <param name="Tip">"Wed, Dec 23, 4h 50m".</param>
public sealed record ScreenTimeGraphDay(string Key, double Seconds, string Tip, IReadOnlyList<double> Parts)
{
    /// <summary>[S-22691] What each of those apps is drawn in (<c>#RRGGBB</c>), its icon's; null while that is read. The rest has none.</summary>
    public IReadOnlyList<string?> Colours { get; init; } = [];
}

/// <summary>
/// [S-22651] What the screen-time card says and draws, for the card every system widget has: the chosen day's time in the title bar, and one
/// graph of it in the style. Pure.
/// </summary>
public static class ScreenTimeFacts
{
    /// <summary>[S-22653] What is usual stands here on the bar and the gauge, so the room past it is always there to see.</summary>
    public const double UsualAt = 0.62;

    /// <summary>[S-22653] With nothing to call usual yet, the bar is this long a day.</summary>
    private const double PlainDay = 12 * 3600;

    /// <summary>[S-22655] The apps a day is split by; what is left of it is one part more.</summary>
    public const int Parted = 3;

    /// <summary>[S-22654] Thirty days from this field's width on, fourteen in a narrower one.</summary>
    public const double MonthFrom = 200;

    /// <summary>The widget's name, then its short one.</summary>
    public static IReadOnlyList<string> Titles => [ScreenTimeStr.ScreenTime_Label.Text(), ScreenTimeStr.ScreenTime_Short.Text()];

    /// <summary>[S-22600] The system widgets' style this one is drawn in; a graph of its own stands in the bars' place.</summary>
    public static MeterStyle Drawn(ScreenTimeStyle style) => style switch
    {
        ScreenTimeStyle.Bar => MeterStyle.Bar,
        ScreenTimeStyle.Gauge => MeterStyle.Gauge,
        _ => MeterStyle.Bars,
    };

    /// <summary>[S-11501] No time to show, and why.</summary>
    public static MeterFacts Nothing(params string[] reasons)
        => new(Titles[0], new MeterWord("--")) { ShortTitles = [.. Titles.Skip(1)], Bare = true, Contexts = [.. reasons.Select(MeterWording.FromString)], Tooltip = reasons[0] };

    /// <summary>
    /// The card of the history. <paramref name="pinned"/>: the day chosen, null for today. <paramref name="focus"/>: the app followed on the view
    /// ([S-3310]), whose time and days these are then; one the days shown do not know, or a hidden one, follows nothing. <paramref name="colours"/>: the colours of apps, busiest first, by their keys ([S-22691]).
    /// </summary>
    public static MeterFacts Of(
        IScreenTimeSource? source, ScreenTimeStyle style, string? pinned, string? focus, Func<IReadOnlyList<ScreenTimeApp>, IReadOnlyDictionary<string, string>>? colours = null)
    {
        if (source is null)
        {
            return Nothing(Str.WidgetsC_ScreenTime_Recorded.Text(), Str.WidgetsC_ScreenTime_NotRecorded.Text(), Str.Message_Off.Text());
        }

        var today = source.Today;
        var hidden = source.Preferences.Hidden;
        var day = pinned is not null && LocalDay.TryParse(pinned, out var chosen) && chosen < today ? chosen : today;
        var back = day.DaysUntil(today);
        var length = style == ScreenTimeStyle.Month ? ScreenTimeRules.RangeLength(ScreenTimePeriod.Month) : ScreenTimeRules.RangeLength(ScreenTimePeriod.Week);
        var range = source.Range(Math.Max(ScreenTimeRules.UsualRange(back), back + length));
        var window = ScreenTimeRules.Window(range, length, back);
        if (window.Days.All(d => ScreenTimeRules.Seconds(d, hidden) == 0))
        {
            return Nothing((back > 0 ? Str.WidgetsC_ScreenTime_NoActivityPeriod : Str.Screentime_NoActivity).Text(), Str.Screentime_NoActivity.Text());
        }

        var apps = ScreenTimeRules.Aggregate(window.Days, hidden);
        var followed = focus is null ? null : apps.FirstOrDefault(a => a.App == focus);
        var seconds = window.Hot >= 0 && window.Hot < window.Days.Count ? ScreenTimeRules.Seconds(window.Days[window.Hot], hidden, followed?.App) : 0;
        var usual = ScreenTimeRules.Usual(range, day, hidden, followed?.App) is { } level and > 0 ? level : default(double?);
        var label = ScreenTimeRules.DayLabel(pinned, today);
        var said = ScreenTimeRules.Length(seconds);
        var facts = new MeterFacts(followed?.Name ?? Titles[0], new MeterWord(said, Held: ScreenTimeRules.Length(ScreenTimeRules.FullDay)))
        {
            ShortTitles = followed is null ? [.. Titles.Skip(1)] : [],
            Contexts = [MeterWording.FromString(label)],
            Tooltip = usual is { } known
                ? $"{said}\n{Str.WidgetsC_ScreenTime_DayUsually.Format(("day", label), ("value", ScreenTimeRules.Length(known)))}"
                : Tip(label, said),
        };
        if (Drawn(style) != MeterStyle.Bars)
        {
            // [S-22653] The day against what is usual: past it the bar and what is filled there are coloured.
            var whole = usual is { } mark ? mark / UsualAt : PlainDay;
            return facts with { Share = Math.Clamp(seconds / whole, 0, 1), Regions = usual is null ? [] : [new GaugeSegment(0, UsualAt), new GaugeSegment(UsualAt, 1, ColourRole.Caution)] };
        }

        var split = style == ScreenTimeStyle.Apps && followed is null ? apps.Take(Parted).ToList() : [];
        var drawn = split.Count == 0 ? null : colours?.Invoke(split);
        List<string> keys = [.. split.Select(a => a.App)];
        List<string?> painted = [.. keys.Select(key => drawn?.GetValueOrDefault(key))];
        List<ScreenTimeGraphDay> days = [.. window.Days.Select(d => Day(d, hidden, followed?.App, keys) with { Colours = painted })];
        return facts with { Picture = new MeterMarks((w, h) => Draw(days, window.Hot, style == ScreenTimeStyle.Usual ? usual : null, w, h)) };
    }

    /// <summary>"Wed, Dec 23, 4h 50m".</summary>
    private static string Tip(string day, string time) => Str.WidgetsC_ScreenTime_PeriodTotal.Format(("period", day), ("value", time));

    private static ScreenTimeGraphDay Day(ScreenTimeDay day, IReadOnlySet<string> hidden, string? app, IReadOnlyList<string> split)
    {
        var seconds = ScreenTimeRules.Seconds(day, hidden, app);
        List<double> parts = [.. split.Select(a => (double)ScreenTimeRules.Seconds(day, hidden, a))];
        var name = LocalDay.TryParse(day.Date, out var date) ? LocaleFormat.Date(Strings.Current, date.Date, DateStyle.WeekdayMonthDayShort) : day.Date;
        return new ScreenTimeGraphDay(day.Date, seconds, Tip(name, ScreenTimeRules.Length(seconds)), parts.Count == 0 ? [] : [.. parts, Math.Max(0, seconds - parts.Sum())]);
    }

    /// <summary>
    /// [S-22652] The days as bars from nothing up, the longest as high as the field: the chosen one in the accent, the others quiet. A day without
    /// use keeps a foot. <paramref name="usual"/>: a line at it; it belongs to the scale.
    /// </summary>
    public static IReadOnlyList<MeterMark> Draw(IReadOnlyList<ScreenTimeGraphDay> days, int hot, double? usual, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(days);
        var many = days.Count > ScreenTimeRules.RangeLength(ScreenTimePeriod.Week);
        var count = MeterMarkLayout.Fitting(many && width < MonthFrom ? 14 : days.Count, width);
        var left = Math.Min(Math.Max(0, days.Count - count), Math.Max(0, hot));
        var shown = days.Skip(left).Take(count).ToList();
        var top = Math.Max(1, Math.Max(shown.Count == 0 ? 0 : shown.Max(d => d.Seconds), usual ?? 0));
        var gap = many ? MeterMarkLayout.Close : MeterMarkLayout.Gap;
        var marks = new List<MeterMark>();
        var targets = new List<MeterMark>();
        for (var i = 0; i < shown.Count; i++)
        {
            var (day, slot) = (shown[i], MeterMarkLayout.Slot(i, shown.Count, width, gap));
            var high = Math.Round(height * day.Seconds / top);
            if (high < FamilyShape.Stroke)
            {
                marks.Add(new MeterFill(new(slot.From, height - FamilyShape.Stroke, slot.Length, FamilyShape.Stroke), ColourRole.Track) { Of = day.Key });
            }
            else if (day.Parts.Count > 0)
            {
                Stack(marks, day, slot, high, height);
            }
            else
            {
                marks.Add(new MeterFill(new(slot.From, height - high, slot.Length, high), ColourRole.Accent, i + left == hot ? 1 : MeterMarkLayout.Quiet, MeterMarkLayout.Radius) { Of = day.Key });
            }

            targets.Add(new MeterTarget(new(slot.From, 0, slot.Length, height), day.Key, day.Tip) { Of = day.Key });
        }

        if (usual is { } line)
        {
            marks.Add(new MeterFill(new(0, Math.Clamp(Math.Round(height * (1 - (line / top))), 0, height - FamilyShape.Stroke), width, FamilyShape.Stroke), ColourRole.TextPrimary));
        }

        return [.. marks, .. targets];
    }

    /// <summary>[S-22655] A day's apps over each other, the week's busiest at the foot, each in its own colour, the rest of them grey.</summary>
    private static void Stack(List<MeterMark> marks, ScreenTimeGraphDay day, (double From, double Length) slot, double high, double height)
    {
        var foot = height;
        var parts = MeterMarkLayout.Split(day.Parts, high, 0);
        for (var i = 0; i < parts.Count; i++)
        {
            var end = Math.Round(height - parts[i].From - parts[i].Length);
            var tall = foot - end - (i < parts.Count - 1 ? FamilyShape.Hairline : 0);
            if (tall >= 1)
            {
                var rest = i == parts.Count - 1;
                marks.Add(new MeterFill(new(slot.From, foot - tall, slot.Length, tall), rest ? ColourRole.Track : ColourRole.TextSecondary, 1, MeterMarkLayout.Radius) { Colour = rest ? null : day.Colours[i], Of = day.Key });
            }

            foot = end;
        }
    }
}
