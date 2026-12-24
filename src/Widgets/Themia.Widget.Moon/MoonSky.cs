using Themia.Core.Astronomy;

namespace Themia.Widget.Moon;

/// <summary>[S-21262] A full or new moon the card names by its day: <paramref name="Days"/> from today, -1 (yesterday) to 2.</summary>
public readonly record struct MoonNear(MoonEvent Event, int Days);

/// <summary>[S-21263] What the moon does the coming (or running) night.</summary>
public enum MoonTonight
{
    /// <summary>It is up now.</summary>
    Up,

    /// <summary>It rises before the night is over and is still up in its dark hours; where no night has any, within the day.</summary>
    Rises,

    /// <summary>Its next pass is by day alone, or it does not rise at all.</summary>
    Away,
}

/// <summary>
/// [S-21260] What the moon does around a moment at a place, everything the card says: its phase, the full or new moon at hand and
/// the ones ahead, the pass it draws, the dark hours and whether it is up in them. Pure over <see cref="MoonPhase"/>.
/// </summary>
/// <param name="Near">[S-21262] A full or new moon from yesterday to the day after tomorrow.</param>
/// <param name="Ahead">[S-21264] The next full and new moons, without the one <paramref name="Near"/> names.</param>
/// <param name="Pass">[S-21263] Rise to set: the running pass while it is up, else the coming one; null where one end is missing.</param>
/// <param name="Dark">The coming (or running) night, from last light to first; null where it does not get dark, or never light.</param>
/// <param name="DarkOnPass">The stretches of the pass under a dark sky.</param>
/// <param name="AllNight">The pass holds a whole night.</param>
public sealed record MoonSky(
    DateTimeOffset Now,
    MoonInfo Moon,
    MoonNear? Near,
    IReadOnlyList<MoonEvent> Ahead,
    MoonTonight Tonight,
    DateTimeOffset? Rise,
    DateTimeOffset? Set,
    SkySpan? Pass,
    SkySpan? Dark,
    IReadOnlyList<SkySpan> DarkOnPass,
    bool AllNight)
{
    /// <summary>[S-21264] The full and new moons ahead a card can say.</summary>
    public const int Majors = 3;

    /// <summary>[S-21262] How far ahead a full or new moon is at hand, in days.</summary>
    private const int NearDays = 2;

    /// <summary>The altitude civil twilight ends at.</summary>
    private const double DarkUnder = -6;

    /// <summary>Longer than any two rises stand apart where the moon rises daily.</summary>
    private static readonly TimeSpan LunarDay = TimeSpan.FromHours(26);

    public bool Growing => Moon.Phase < 0.5;

    public static MoonSky Of(DateTimeOffset now, double latitude, double longitude, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var near = NearOf(now, zone);
        var ahead = new List<MoonEvent>();
        for (var at = now; ahead.Count < Majors;)
        {
            var next = MoonPhase.NextMajor(at);

            // Past it by more than the model's rounding, well under the half month to the one after.
            at = next.At.AddHours(1);
            if (near is not { } named || named.Event.Name != next.Name || (next.At - named.Event.At).Duration() > TimeSpan.FromDays(NearDays))
            {
                ahead.Add(next);
            }
        }

        var coming = MoonPhase.NextRiseSet(now, latitude, longitude);
        var up = Altitude(now, latitude, longitude) >= MoonPhase.RiseAltitudeDegrees;
        var pass = up ? Running(now, coming.Set, latitude, longitude) : Coming(coming.Rise, latitude, longitude);
        var dark = DarkSpans(now.AddDays(-1), now.AddDays(2), latitude, longitude);
        SkySpan? night = dark.Where(d => d.To > now).Select(d => (SkySpan?)d).FirstOrDefault();

        // A night cut by the window is no night: the sky is dark all day.
        if (night is { } n && (n.From <= now.AddDays(-1) || n.To >= now.AddDays(2)))
        {
            night = null;
        }

        IReadOnlyList<SkySpan> over = pass is { } drawn ? DarkSpans(drawn.From, drawn.To, latitude, longitude) : [];
        var tonight = up ? MoonTonight.Up
            : pass is { } p && (night is { } hours ? p.Overlaps(hours) : p.From < now.AddDays(1)) ? MoonTonight.Rises
            : MoonTonight.Away;
        return new MoonSky(
            now,
            MoonPhase.At(now),
            near,
            ahead,
            tonight,
            coming.Rise,
            coming.Set,
            pass,
            night,
            over,
            pass is { } whole && over.Any(d => d.From > whole.From && d.To < whole.To));
    }

    /// <summary>How high the moon stands at <paramref name="at"/>, in degrees.</summary>
    public static double Altitude(DateTimeOffset at, double latitude, double longitude)
        => SkyPath.PositionOf(MoonPhase.SublunarPoint(at), latitude, longitude).AltitudeDegrees;

    /// <summary>[S-21262] The full or new moon at hand, counted in days of the calendar in <paramref name="zone"/>.</summary>
    private static MoonNear? NearOf(DateTimeOffset now, TimeZoneInfo zone)
    {
        var today = Day(now);
        foreach (var major in new[] { MoonPhase.NextFull(now.AddDays(-NearDays)), MoonPhase.NextNew(now.AddDays(-NearDays)) })
        {
            var days = Day(major.At).DayNumber - today.DayNumber;
            if (days is >= -1 and <= NearDays)
            {
                return new MoonNear(major, days);
            }
        }

        return null;

        DateOnly Day(DateTimeOffset at) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime);
    }

    /// <summary>The pass the moon is on: from its last rise to <paramref name="set"/>.</summary>
    private static SkySpan? Running(DateTimeOffset now, DateTimeOffset? set, double latitude, double longitude)
    {
        DateTimeOffset? last = null;
        for (var from = now - LunarDay; MoonPhase.NextRiseSet(from, latitude, longitude).Rise is { } rise && rise <= now; from = rise.AddMinutes(1))
        {
            last = rise;
        }

        return last is { } rose && set is { } sets ? new SkySpan(rose, sets) : null;
    }

    private static SkySpan? Coming(DateTimeOffset? rise, double latitude, double longitude)
        => rise is { } rises && MoonPhase.NextRiseSet(rises.AddMinutes(1), latitude, longitude).Set is { } sets ? new SkySpan(rises, sets) : null;

    /// <summary>The dark stretches between two moments, cut at both: whether it is dark at the start, then each dusk and dawn in turn.</summary>
    private static List<SkySpan> DarkSpans(DateTimeOffset from, DateTimeOffset to, double latitude, double longitude)
    {
        var turns = new List<(DateTimeOffset At, bool Dark)>();
        for (var day = from.AddDays(-1); day <= to.AddDays(1); day = day.AddDays(1))
        {
            var twilight = SolarPosition.CivilTwilightFor(day, latitude, longitude);
            if (twilight.Sunrise is { } dawn)
            {
                turns.Add((dawn, false));
            }

            if (twilight.Sunset is { } dusk)
            {
                turns.Add((dusk, true));
            }
        }

        turns.Sort((a, b) => a.At.CompareTo(b.At));

        // The last turn before the start says what the sky is; with none about, the sun's own height does.
        var before = turns.LastOrDefault(t => t.At <= from);
        var isDark = before != default ? before.Dark : SkyPath.PositionOf(SolarPosition.SubsolarPoint(from), latitude, longitude).AltitudeDegrees < DarkUnder;
        var spans = new List<SkySpan>();
        var since = from;
        foreach (var (at, dark) in turns.Where(t => t.At > from && t.At < to))
        {
            if (isDark && !dark)
            {
                spans.Add(new SkySpan(since, at));
            }

            if (dark && !isDark)
            {
                since = at;
            }

            isDark = dark;
        }

        if (isDark)
        {
            spans.Add(new SkySpan(since, to));
        }

        return spans;
    }
}
