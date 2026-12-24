using Themia.Core.Localization;
using Themia.App.Services;
using Themia.Core.Widgets;

namespace Themia.Sdk.Readings;

/// <summary>[S-20968] A source that answered and stopped: the last reading goes on standing, as an old one. Pure.</summary>
public static class MeterStale
{
    /// <summary>
    /// The reading to go on showing in <paramref name="now"/>'s place; null: show <paramref name="now"/>. Only where the source failed: a reading
    /// that says why there is none (a drive or a connection gone, a host without an answer) is news itself.
    /// </summary>
    /// <param name="now">The newest reading.</param>
    /// <param name="last">The newest one with a value; null: none since the series was watched.</param>
    /// <param name="span">What the span holds of it.</param>
    public static MeterReading? Of(MeterReading now, MeterReading? last, MeterSpan span)
    {
        ArgumentNullException.ThrowIfNull(span);
        return now.Available || now.Absent || !span.HasReadings || !Failed(now.Reason) ? null : last;
    }

    private static bool Failed(string? reason)
        => reason is null || reason == Str.WidgetsB_Meters_Unavailable.Text() || reason == Str.WidgetsB_Meters_Error.Text() || reason == Str.Shell_Meter_Unavailable.Text();

    /// <summary>A reason as a card's own line: it begins with a capital, whatever sentence it was a part of.</summary>
    public static string? Sentence(string? reason) => reason is { Length: > 0 } ? char.ToUpperInvariant(reason[0]) + reason[1..] : reason;
}
