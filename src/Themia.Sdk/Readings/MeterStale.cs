using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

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

    /// <summary>
    /// What an old card's title bar says in <paramref name="room"/>: the name outlasts the words. "From 8:12 AM" stands only beside the whole
    /// longest name; without that room the warning mark alone, and then the longest name that is whole beside it.
    /// </summary>
    /// <param name="titles">The name's wordings, longest first.</param>
    /// <param name="from">Since when ("From 8:12 AM").</param>
    /// <param name="room">Between the bar's insets, without its buttons.</param>
    public static (string Title, bool Words) Bar(IReadOnlyList<string> titles, string from, double room, MeterRuler ruler)
    {
        ArgumentNullException.ThrowIfNull(titles);
        ArgumentNullException.ThrowIfNull(ruler);
        var left = room - HeadLayout.PartGap - FamilyShape.Icon;
        double Wide(string title) => Math.Ceiling(ruler(title, MeterStep.BodyStrong));
        return Wide(titles[0]) + Math.Ceiling(ruler(from, MeterStep.Caption)) + FamilySpace.S1 <= left
            ? (titles[0], true)
            : (titles.FirstOrDefault(t => Wide(t) <= left) ?? titles[^1], false);
    }

    /// <summary>A reason as a card's own line: it begins with a capital, whatever sentence it was a part of.</summary>
    public static string? Sentence(string? reason) => reason is { Length: > 0 } ? char.ToUpperInvariant(reason[0]) + reason[1..] : reason;
}
