using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Countdown;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-18703] The countdown as one item on the bases (WR-59, WR-63): its glyph, the event's name, the target's date line
/// ("Dec 14, 4:00 PM"), the time left as its value ("3d 5h"; gone by, in the critical role), the share of the span gone as
/// its bar where the span is known ([S-1448]); no controls. On the gauge the arc is that share.
/// </summary>
public static class CountdownLayout
{
    /// <summary>[S-11803] The least figures a day count is sized on: two, so "88 days ago" fits after the target.</summary>
    public const int LeastDayFigures = 2;

    /// <summary>
    /// [S-11803] How many figures the countdown's own day count needs: as many as the target was days
    /// away when it was set (the count only falls while it is ahead), at least <see cref="LeastDayFigures"/>
    /// (a target passed shows the days since, up to 99). A pure function of the config: the card changes
    /// when the target does, never with the clock.
    /// </summary>
    public static int DayFigures(CountdownConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.Target is not { } target || config.Created == default || config.Created >= target)
        {
            return LeastDayFigures;
        }

        var days = (long)(target - config.Created).TotalDays;
        return Math.Max(LeastDayFigures, days.ToString(System.Globalization.CultureInfo.InvariantCulture).Length);
    }

    /// <summary>The widest day count of <paramref name="figures"/> figures: every one an 8.</summary>
    private static long WidestDays(int figures) => long.Parse(new string('8', Math.Clamp(figures, 1, 12)), System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// [S-1447] A reading's shape: its figures as 8s ("3d 5h" is "8d 8h"), as the widest reading is
    /// measured.
    /// </summary>
    public static string Shape(string reading) => new([.. (reading ?? string.Empty).Select(c => char.IsDigit(c) ? '8' : c)]);

    /// <summary>
    /// [S-11303] [S-11803] The widest reading <paramref name="format"/> writes in <paramref name="locale"/> for a
    /// day count of <paramref name="dayFigures"/> figures, every figure an 8, ahead or gone by ("88 days ago";
    /// within a day hours and minutes): the value is sized on it (WR-51: one value width), so the card does not
    /// move as the time left changes.
    /// </summary>
    public static string Widest(CountdownFormat format, Locale locale, int dayFigures = LeastDayFigures)
    {
        var widestDays = WidestDays(dayFigures);
        List<(string Text, long? Days)> ahead = format switch
        {
            CountdownFormat.Days => [(CountdownStr.WidgetsA_Countdown_Days.Plural(locale, widestDays), widestDays)],
            CountdownFormat.DaysHoursMinutes => [(CountdownStr.WidgetsA_Countdown_Compact_Dhm.Format(locale, ("days", widestDays), ("hours", 88), ("minutes", 88)), null)],
            CountdownFormat.DaysHoursMinutesSeconds => [(CountdownStr.WidgetsA_Countdown_Compact_Dhms.Format(locale, ("days", widestDays), ("hours", 88), ("minutes", 88), ("seconds", 88)), null)],
            _ =>
            [
                (CountdownStr.WidgetsA_Countdown_InAMoment.Text(locale), null),
                (CountdownStr.WidgetsA_Countdown_JustNow.Text(locale), null),
                (CountdownStr.WidgetsA_Countdown_Minutes.Plural(locale, 88), null),
                (CountdownStr.WidgetsA_Countdown_Hours.Plural(locale, 88), null),
                (CountdownStr.WidgetsA_Countdown_Compact_Hm.Format(locale, ("hours", 88), ("minutes", 88)), null),
                (CountdownStr.WidgetsA_Countdown_Compact_Dh.Format(locale, ("days", 8), ("hours", 88)), null),
                (CountdownStr.WidgetsA_Countdown_Days.Plural(locale, widestDays), widestDays),
            ],
        };

        // [S-11803] "in a moment" and "just now" have no "ago" form: under a minute gone by reads "just now"
        // (CountdownFormatter.Read), so "in a moment ago", the widest English wording, is never drawn.
        string[] moments = [CountdownStr.WidgetsA_Countdown_InAMoment.Text(locale), CountdownStr.WidgetsA_Countdown_JustNow.Text(locale)];
        var all = ahead.Select(a => a.Text)
            .Concat(ahead.Where(a => !moments.Contains(a.Text)).Select(a => a.Days is { } days
                ? CountdownStr.WidgetsA_Countdown_DaysAgo.Plural(locale, days)
                : CountdownStr.WidgetsA_Countdown_Ago.Format(locale, ("duration", a.Text))));
        return Shape(all.OrderByDescending(HeroFit.Ems).First());
    }

    /// <summary>[S-18703] Its widest value: the widest reading of its format and day count.</summary>
    public static ReadoutText Worst(CountdownConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        return new ReadoutText(Widest(config.Format, locale, DayFigures(config)), LineUnder: true, OneReadout: true);
    }

    /// <summary>[S-20610] What its value holds room for: the figures it has now, at their widest, as it only ever runs down.</summary>
    public static ReadoutText? Held(Item item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.End is { Kind: ItemEndKind.Reading } end ? new ReadoutText(FigureTemplate.Of(end.Value), end.Unit) : null;
    }

    /// <summary>[S-18703] Its item's parts: the lead, the date line, the time left, the bar under it.</summary>
    public static ItemShape ItemShape { get; } = new(Lead: true, Subtitle: true, End: true, Bar: true, Note: false, Reading: true, BarAt: ItemBarAt.Under);

    /// <summary>[S-18703] Its gauge: the widest reading, the name line under it.</summary>
    public static GaugeSpec Gauge(CountdownConfig config, Locale locale) => new(Worst(config, locale), Title: true);

    /// <summary>[S-18703] The name it reads: its own, or "Untitled".</summary>
    public static string Name(CountdownConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        return string.IsNullOrWhiteSpace(config.Label) ? CountdownFormatter.Untitled(locale) : config.Label.Trim();
    }

    /// <summary>[S-18703] The widest date line, a target in another year at its longest hour, sized once.</summary>
    private static string WidestDate(Locale locale)
        => CountdownFormatter.TargetLabel(new DateTimeOffset(2088, 12, 28, 23, 58, 0, TimeSpan.Zero), new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), TimeZoneInfo.Utc, locale);

    /// <summary>[S-18703] Its card: its base's (<see cref="BaseStyles.Sizing"/>), no controls.</summary>
    public static WidgetSizing Sizing(CountdownConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        var lines = ItemLayout.WidestLine([Name(config, locale), WidestDate(locale)]);
        return BaseStyles.Sizing(config.OnBase, ItemShape, lines, ItemLayout.ValueWidth(Worst(config, locale)), Gauge(config, locale));
    }

    /// <summary>
    /// [S-1448] How far along the countdown is, 0 to 1, from when its target was set to the target;
    /// null when that cannot be said (no target, no creation time, or one at or after the target).
    /// </summary>
    public static double? Progress(CountdownConfig config, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(config);

        if (config.Target is not { } target || config.Created == default || config.Created >= target)
        {
            return null;
        }

        var whole = (target - config.Created).TotalSeconds;
        var gone = (now - config.Created).TotalSeconds;

        return Math.Clamp(gone / whole, 0, 1);
    }

    /// <summary>
    /// [S-18703] Its one item at <paramref name="now"/>, or null without a target (the card asks to be set up, [S-1862]):
    /// the name, the date line, the time left (gone by: critical, [C-40]), the share gone as its bar where known.
    /// </summary>
    public static Item? Item(CountdownConfig config, DateTimeOffset now, TimeZoneInfo zone, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.Target is not { } target)
        {
            return null;
        }

        var reading = CountdownFormatter.Read(target, now, config.Format, locale);
        return new Item(
            "countdown",
            Name(config, locale),
            new ItemLead(Themia.App.Shell.Glyphs.Countdown),
            CountdownFormatter.TargetLabel(target, now, zone, locale),
            new ItemEnd(ItemEndKind.Reading, reading.Text, Role: reading.Elapsed ? ColourRole.Critical : ColourRole.TextPrimary),
            Progress(config, now) is { } share ? new ItemBar(share) : null,
            Tooltip: CountdownFormatter.FullTargetLabel(target, zone, locale));
    }

    /// <summary>[S-18703] On the gauge: the share gone (unknown: the track alone), the time left, the name under it.</summary>
    public static GaugeFill? Fill(CountdownConfig config, DateTimeOffset now, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.Target is not { } target)
        {
            return null;
        }

        var reading = CountdownFormatter.Read(target, now, config.Format, locale);
        return new GaugeFill(Progress(config, now), reading.Text, Title: Name(config, locale), ValueRole: reading.Elapsed ? ColourRole.Critical : null) { Mark = Themia.App.Shell.Glyphs.Countdown, Own = true };
    }
}
