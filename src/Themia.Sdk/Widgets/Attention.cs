using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Lists;
using Themia.Sdk.Readings;
using Themia.Sdk.Timers;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-25021] Whether what a widget shows asks for attention: something rings or waits for an answer, or a level warns. A widget that does stays whole
/// where the others fade unused. Asked by the frames the kinds draw in, so no kind says it itself.
/// </summary>
public static class Attention
{
    /// <summary>A figure in the caution or the critical colour. A change's own colour (a price that falls) is no warning.</summary>
    public static bool Asks(MeterFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return !facts.Bare && GaugeSegments.Warns(facts.Role);
    }

    /// <summary>An alarm that rings, a phase that is over and waits to be answered.</summary>
    public static bool Asks(TimeShown shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        return shown.Answers.Count > 0 || GaugeSegments.Warns(shown.Role);
    }

    /// <summary>A list whose first reading warns (a battery that is low).</summary>
    public static bool Asks(ListFace face)
    {
        ArgumentNullException.ThrowIfNull(face);
        return face.Reading is { } reading && (GaugeSegments.Warns(reading.Role) || GaugeSegments.Warns(reading.LevelRole));
    }
}
