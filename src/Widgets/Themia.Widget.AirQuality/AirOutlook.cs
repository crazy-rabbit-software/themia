using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Widget.AirQuality;

/// <summary>[S-21231] How a moment is named: a clock time, or the part of the day it falls in.</summary>
public enum AirDayPart
{
    /// <summary>Still today and near enough for its clock time.</summary>
    Time = 0,

    /// <summary>This evening or the night after it.</summary>
    Tonight,
    Morning,
    Afternoon,
    Evening,

    /// <summary>From late evening to dawn, named by the day it began on.</summary>
    Night,
}

/// <summary>[S-21231] A moment in the coming days as the card names it: the day it is called by, how far off that is, its part, its time.</summary>
public readonly record struct AirMoment(DateOnly Day, int DaysAway, AirDayPart Part, DateTime At)
{
    /// <summary>The hours of the day the afternoon, the evening, the night and the morning begin at.</summary>
    public const int Noon = 12, Evening = 17, Night = 22, Dawn = 5;

    /// <summary>What <paramref name="at"/> is called at <paramref name="now"/>, both in local time.</summary>
    public static AirMoment Of(DateTime at, DateTime now)
    {
        var today = DateOnly.FromDateTime(now);
        var day = DateOnly.FromDateTime(at);

        // The small hours belong to the night before them, unless that night is the one now ending.
        var named = at.Hour < Dawn && day > today ? day.AddDays(-1) : day;
        var part = at.Hour switch
        {
            < Dawn or >= Night => AirDayPart.Night,
            < Noon => AirDayPart.Morning,
            < Evening => AirDayPart.Afternoon,
            _ => AirDayPart.Evening,
        };

        if (named == today)
        {
            part = now.Hour < Evening && (at.Hour >= Evening || day > today) ? AirDayPart.Tonight : AirDayPart.Time;
        }

        return new AirMoment(named, named.DayNumber - today.DayNumber, part, at);
    }
}

/// <summary>One coming hour's index, at its local time.</summary>
public readonly record struct AirPoint(DateTime At, double Index);

/// <summary>A day's worst index in the hours still to come.</summary>
public readonly record struct AirDay(DateOnly Day, double Worst);

/// <summary>
/// [S-21230] What the coming hours say about the air now: how long its band holds and what follows. Fine air (<see cref="AirTone.Good"/>)
/// holds until the first hour in a worse band, a dip to a better one changes nothing; any other air until the first hour in a
/// better one. Pure: the reading's index, the hourly answer and the clock in, the facts out.
/// </summary>
public sealed record AirOutlook(AirQualityScale Scale, double Index, AirBand Band, DateTime Now)
{
    /// <summary>The longest spell called "a few hours".</summary>
    public const int FewHours = 6;

    /// <summary>The hours that have to be held, none of them a change, before the card says "all week": seven days.</summary>
    public const int WeekHours = 7 * 24;

    /// <summary>The days whose worst index is listed.</summary>
    public const int ListedDays = 4;

    /// <summary>The coming hours from the one under way, in order; empty without the hourly answer.</summary>
    public IReadOnlyList<AirPoint> Hours { get; private init; } = [];

    /// <summary>When the band ends; null where nothing held says so.</summary>
    public DateTime? Until { get; private init; }

    /// <summary>The band that follows at <see cref="Until"/>.</summary>
    public AirBand Next { get; private init; }

    /// <summary>What follows is over within <see cref="FewHours"/> and nothing worse comes straight after it.</summary>
    public bool Brief { get; private init; }

    /// <summary>With no change in the hours held, the last day they reach the night of, after today: the card claims no more. Null: none.</summary>
    public DateOnly? Through { get; private init; }

    /// <summary>No change in a whole week of hours.</summary>
    public bool Week { get; private init; }

    /// <summary>The highest index ahead, the first hour that has it.</summary>
    public AirPoint? Highest { get; private init; }

    /// <summary>Each coming day's worst, today first.</summary>
    public IReadOnlyList<AirDay> Days { get; private init; } = [];

    /// <summary>The outlook on <paramref name="index"/> at <paramref name="now"/>, its hours in that moment's own offset; <paramref name="hours"/> null: none held.</summary>
    public static AirOutlook Of(AirQualityScale scale, double index, AirHours? hours, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var band = AirQualityRules.Band(scale, index);
        var clock = TimeZoneInfo.ConvertTime(now, zone).DateTime;
        var bare = new AirOutlook(scale, index, band, clock);

        // The hour under way is the reading's own: its forecast counts from the next one on.
        var under = now.AddHours(-1);
        var held = (hours?.Hours ?? [])
            .Where(h => h.At > under)
            .Select(h => (h.At, Index: scale == AirQualityScale.Us ? h.UsAqi : h.EuropeanAqi))
            .Where(h => h.Index is not null)
            .Select(h => (h.At, Point: new AirPoint(TimeZoneInfo.ConvertTime(h.At, zone).DateTime, h.At <= now ? index : h.Index!.Value)))
            .ToList();
        if (held.Count < 2)
        {
            return bare;
        }

        List<AirPoint> points = [.. held.Select(h => h.Point)];
        var fine = AirQualityRules.Tone(band) == AirTone.Good;
        AirBand BandAt(int i) => AirQualityRules.Band(scale, points[i].Index);
        var at = points.FindIndex(p => AirQualityRules.Band(scale, p.Index) is var b && (fine ? b > band : b < band));
        var outlook = bare with
        {
            Hours = points,
            Highest = points.MaxBy(p => p.Index),
            Days = [.. points.GroupBy(p => DateOnly.FromDateTime(p.At)).Take(ListedDays).Select(d => new AirDay(d.Key, d.Max(p => p.Index)))],
        };
        if (at < 0)
        {
            var last = points[^1].At;
            var day = DateOnly.FromDateTime(last).AddDays(last.Hour >= AirMoment.Night ? 0 : -1);
            return outlook with
            {
                Through = day > DateOnly.FromDateTime(clock) ? day : null,
                Week = held[^1].At - now >= TimeSpan.FromHours(WeekHours - 1),
            };
        }

        var next = BandAt(at);
        var end = at;
        while (end < points.Count && BandAt(end) == next)
        {
            end++;
        }

        return outlook with
        {
            Until = points[at].At,
            Next = next,
            Brief = end < points.Count && held[end].At - held[at].At <= TimeSpan.FromHours(FewHours) && !(fine && BandAt(end) > next),
        };
    }

    /// <summary>When the band ends, as the card names it.</summary>
    public AirMoment? End => Until is { } until ? AirMoment.Of(until, Now) : null;
}
