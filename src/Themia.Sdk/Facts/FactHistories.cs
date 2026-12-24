using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Readings;

namespace Themia.Sdk.Facts;

/// <summary>[S-21967] What a series did, as a card's graph: its label says what the line is and how long, its peak how high it came.</summary>
public static class FactHistories
{
    /// <summary>
    /// <paramref name="what"/> ("CPU load") over <paramref name="span"/>, up to <paramref name="top"/> (null: its own highest), its highest
    /// worded by <paramref name="say"/>. Null: nothing read yet, no graph.
    /// </summary>
    public static FactHistory? Of(MeterSpan? span, string what, double? top, Func<double, string> say)
    {
        ArgumentNullException.ThrowIfNull(say);
        if (span is not { HasReadings: true })
        {
            return null;
        }

        var locale = Strings.Current;
        return new FactHistory(new MeterPlot(span, top), Label(locale, what, span), Strings.Format(locale, Str.Facts_Peak, ("value", say(span.Highest)))) { Brief = what };
    }

    /// <summary>"CPU load, last hour"; until the span is full only as long as there are readings of: "CPU load, last 12m".</summary>
    public static string Label(Locale locale, string what, MeterSpan span)
    {
        ArgumentNullException.ThrowIfNull(span);
        var full = span.Seconds >= 3600 && span.Filled >= TimeSpan.FromSeconds(span.Seconds) - TimeSpan.FromMinutes(1);
        return full
            ? Strings.Format(locale, Str.Facts_LastHour, ("what", what))
            : Strings.Format(locale, Str.Facts_LastTime, ("what", what), ("duration", Formatting.Duration(locale, span.Filled < TimeSpan.FromMinutes(1) ? TimeSpan.FromMinutes(1) : span.Filled)));
    }
}
