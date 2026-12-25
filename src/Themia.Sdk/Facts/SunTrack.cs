using Themia.Core.Astronomy;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Facts;

/// <summary>
/// [S-22440] When it is light on a day, by the clock the card writes: <paramref name="From"/> to <paramref name="To"/>, over midnight where the
/// end is the earlier of the two. One end alone reaches midnight; neither is a day without light, or with <paramref name="Always"/> one without dark.
/// </summary>
public readonly record struct SunHours(TimeOnly? From, TimeOnly? To, bool Always = false)
{
    /// <summary>What the sky's own times say, read on <paramref name="zone"/>'s clock.</summary>
    public static SunHours Of(SunTimes times, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        return new(Clock(times.Sunrise), Clock(times.Sunset), times.Polar == PolarState.Day);

        TimeOnly? Clock(DateTimeOffset? at) => at is { } moment ? TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, zone).DateTime) : null;
    }

    /// <summary>The light stretches of the line from midnight to midnight, 0..1: none, one, or the two ends of the day.</summary>
    internal IEnumerable<(double From, double To)> Stretches => (From, To) switch
    {
        (null, null) => Always ? [(0, 1)] : [],
        ({ } from, null) => [(SunTrack.At(from), 1)],
        (null, { } to) => [(0, SunTrack.At(to))],
        ({ } from, { } to) when from <= to => [(SunTrack.At(from), SunTrack.At(to))],
        ({ } from, { } to) => [(0, SunTrack.At(to)), (SunTrack.At(from), 1)],
    };
}

/// <summary>
/// [S-22440] The day's track, the one picture of every card about the sun: the day from midnight to midnight on one line, twilight and daylight
/// on it, and now (<see cref="FactTrack"/>). Pure.
/// </summary>
public static class SunTrack
{
    /// <summary>The day as a line.</summary>
    /// <param name="now">The time now, on the clock the card writes.</param>
    /// <param name="sun">Sunrise to sunset.</param>
    /// <param name="twilight">First to last light, about <paramref name="sun"/>; <c>default</c>: not known, not drawn.</param>
    public static FactTrack Of(TimeOnly now, SunHours sun, SunHours twilight = default) => new(
        [
            .. twilight.Stretches.Select(s => new FactStretch(s.From, s.To, ColourRole.Sun, Faint: true)),
            .. sun.Stretches.Select(s => new FactStretch(s.From, s.To, ColourRole.Sun)),
        ],
        At(now));

    /// <summary>A time's share of the day.</summary>
    internal static double At(TimeOnly time) => time.ToTimeSpan() / TimeSpan.FromDays(1);
}
