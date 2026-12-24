using Themia.Core.Astronomy;
using Themia.Core.Localization;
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
/// on it, now, and the card's own moment. Pure: the card draws it in its slot (<see cref="FactTrack"/>).
/// </summary>
public static class SunTrack
{
    /// <summary>The day as a line.</summary>
    /// <param name="locale">The language of the words under it.</param>
    /// <param name="now">The time now, on the clock the card writes.</param>
    /// <param name="sun">Sunrise to sunset.</param>
    /// <param name="twilight">First to last light, about <paramref name="sun"/>; <c>default</c>: not known, not drawn.</param>
    /// <param name="noon">When the sun stands highest; null: not said.</param>
    /// <param name="own">The card's own moment and its name; null: it has none (a length), or it does not happen.</param>
    public static FactTrack Of(Locale locale, TimeOnly now, SunHours sun, SunHours twilight = default, TimeOnly? noon = null, (TimeOnly At, string Label)? own = null)
    {
        var stretches = twilight.Stretches.Select(s => new FactStretch(s.From, s.To, ColourRole.TextDisabled))
            .Concat(sun.Stretches.Select(s => new FactStretch(s.From, s.To, ColourRole.TextTertiary)));

        // The more telling first: the slot leaves out a word that would touch one before it.
        var labels = new List<FactStop>();
        void Say(TimeOnly? at, Str name)
        {
            if (at is { } moment && moment != own?.At)
            {
                labels.Add(new FactStop(At(moment), Strings.Get(locale, name)));
            }
        }

        // A length's track has no name of its own, and its two ends stand together or not at all: the short words, which have room on a tile.
        Say(sun.From, own is null ? Str.FactsSky_Rise : Str.WidgetUi_Sunrise);
        Say(sun.To, own is null ? Str.FactsSky_Set : Str.WidgetUi_Sunset);
        var midnight = Strings.Get(locale, Str.FactsSky_Midnight);
        labels.Add(new FactStop(0, midnight));
        labels.Add(new FactStop(1, midnight));
        Say(noon, Str.FactsSky_Noon);
        return new FactTrack([.. stretches], At(now), own is { } mark ? new FactStop(At(mark.At), mark.Label) : null, labels);
    }

    /// <summary>A time's share of the day.</summary>
    internal static double At(TimeOnly time) => time.ToTimeSpan() / TimeSpan.FromDays(1);
}
