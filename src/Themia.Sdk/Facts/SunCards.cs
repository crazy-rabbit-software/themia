using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Widgets;

namespace Themia.Sdk.Facts;

/// <summary>
/// [S-22441] [S-22442] What a one-fact card about the sun says, whichever family it is of: the next time a moment of the sun's day comes, or
/// how long the day is, with its reason and the day's track. Pure over <see cref="SunDays"/>. A family gives
/// the kind's names and its days and builds none of these sentences itself.
/// </summary>
public static class SunCards
{
    /// <summary>
    /// The card of <paramref name="moment"/>: always the next one, so tomorrow's once today's is over. Where the sun does not do it, why.
    /// </summary>
    public static FactCard Of(SunMoment moment, SunDays days, IReadOnlyList<string> names, IReadOnlyList<string>? tags = null)
    {
        ArgumentNullException.ThrowIfNull(days);
        ArgumentNullException.ThrowIfNull(names);
        if (days.Next(moment) is not { } next)
        {
            return FactCard.Unread(names, tags ?? names, Never(moment, days));
        }

        var (at, day) = next;
        var until = Whole(at - days.Now);
        var tomorrow = days.Date(at) > days.Today;
        var reason = FactHeld.Length(until, FactHeld.Day, FactSay.In);
        FactWords[] when = tomorrow ? [Str.FactsSky_Tomorrow.Text()] : [];
        return new FactCard(names, [FactHeld.Time(days.Clock(at))])
        {
            Tags = tags ?? names,
            Note = reason,
            Context = [.. when, .. Means(moment, day, days)],
            Says = when.FirstOrDefault() ?? reason,
            Picture = Track(day, days),
        };
    }

    /// <summary>[S-22442] The card of the day's length: what of it is left, else whether it grows.</summary>
    public static FactCard Daylight(SunDays days, IReadOnlyList<string> names, IReadOnlyList<string>? tags = null)
    {
        ArgumentNullException.ThrowIfNull(days);
        ArgumentNullException.ThrowIfNull(names);
        var day = days.Running;
        var length = Minutes(day.Length);
        if (length <= TimeSpan.Zero)
        {
            return FactCard.Unread(names, tags ?? names, Str.FactsSky_Dark.Text());
        }

        var (note, until) = Left(day, days);
        return new FactCard(names, [FactHeld.Length(length)])
        {
            Tags = tags ?? names,
            ShortFigure = ShortSpan.One(Strings.Current, length),
            Note = note,
            Says = note is null ? Change(length, days) : null,
            Context = until is { } set ? [FactHeld.Time(set, Until)] : [],
            Picture = Track(day, days),
        };
    }

    /// <summary>The day's track.</summary>
    private static FactTrack Track(SunDay day, SunDays days)
        => SunTrack.Of(days.Clock(days.Now), SunHours.Of(day.Sun, days.Zone), SunHours.Of(day.Twilight, days.Zone));

    /// <summary>Why the moment does not come: the sun stays up, stays down, or it never gets quite dark.</summary>
    private static string Never(SunMoment moment, SunDays days)
    {
        // On the last day of a season of rises and sets today still has both: the next day says what follows.
        var today = days.On(days.Today);
        PolarState Of(SunDay day) => moment is SunMoment.Dawn or SunMoment.Dusk ? day.Twilight.Polar : day.Sun.Polar;
        var says = Of(today) == PolarState.None ? days.On(days.Today.AddDays(1)) : today;
        return (Of(says) == PolarState.Night ? Str.FactsSky_Dark : says.Sun.Polar == PolarState.Day ? Str.FactsSky_Light : Str.FactsSky_Light_Night).Text();
    }

    /// <summary>What the moment means: when it starts or stops being light, how high the sun stands.</summary>
    private static FactWords[] Means(SunMoment moment, SunDay day, SunDays days)
    {
        switch (moment)
        {
            case SunMoment.Sunrise when day.Twilight.Sunrise is { } dawn:
                return [Light(Str.FactsSky_FirstLight_At, Str.FactsSky_FirstLight_Short, days.Clock(dawn))];
            case SunMoment.Sunset when day.Twilight.Sunset is { } dusk:
                return [Light(Str.FactsSky_LastLight_At, Str.FactsSky_LastLight_Short, days.Clock(dusk))];
            case SunMoment.Dawn when day.Sun.Sunrise is { } rise && day.Twilight.Sunrise is { } first:
                return [FactHeld.Length(Whole(rise - first), FactHeld.Hour, s => new FactWords(Str.FactsSky_FirstLight_Before.Format(("span", Formatting.Duration(s))), Str.FactsSky_FirstLight.Text()))];
            case SunMoment.Dusk when day.Sun.Sunset is { } set && day.Twilight.Sunset is { } last:
                return [FactHeld.Length(Whole(last - set), FactHeld.Hour, s => new FactWords(Str.FactsSky_LastLight_After.Format(("span", Formatting.Duration(s))), Str.FactsSky_LastLight.Text()))];
            case SunMoment.Dawn:
                return [Str.FactsSky_FirstLight.Text()];
            case SunMoment.Dusk:
                return [Str.FactsSky_LastLight.Text()];
            case SunMoment.Noon when day.Sun.Polar == PolarState.Night:
                return [Str.FactsSky_Dark.Text()];
            case SunMoment.Noon:
                return [FactHeld.Of(High((int)Math.Round(day.Noon.AltitudeDegrees)), High(88))];
            default:
                return [];
        }
    }

    /// <summary>"sun at its highest, 19° up".</summary>
    private static FactWords High(int altitude)
    {
        var degrees = LocaleFormat.Integer(Strings.Current, altitude) + "°";
        return new FactWords(Str.FactsSky_DegreesUp.Format(("degrees", degrees)), Str.FactsSky_DegreesUpShort.Format(("degrees", degrees)));
    }

    /// <summary>"first light at 7:35 AM"; the shortest leaves AM or PM out: the figure over it has said it.</summary>
    private static FactWords Light(Str whole, Str shorter, TimeOnly time) => FactHeld.Time(time, t =>
    {
        var said = LocaleFormat.Time(Strings.Current, t);
        var bare = FactFigure.Read(said).Parts[0].Number;
        return new FactWords(whole.Format(("time", said)), shorter.Format(("time", said)), shorter.Format(("time", bare)));
    });

    /// <summary>What the day still has: before its sunrise when it starts, then what is left and until when, after its sunset when it is light again.</summary>
    private static (FactWords? Note, TimeOnly? Until) Left(SunDay day, SunDays days)
    {
        if (day.Sun is not { Sunrise: { } rise, Sunset: { } set })
        {
            return (Str.FactsSky_Light.Text(), null);
        }

        if (days.Now < rise)
        {
            return (FactHeld.Time(days.Clock(rise), t => Timed(Str.FactsSky_From, t)), days.Clock(set));
        }

        if (days.Now < set)
        {
            return (FactHeld.Length(Whole(set - days.Now), FactHeld.Day, s => Str.FactsSky_Left.Format(("span", Formatting.Duration(s)))), days.Clock(set));
        }

        // Not the next day's length: it is mostly the same to the minute.
        FactWords? again = days.On(days.Today.AddDays(1)).Sun.Sunrise is { } next
            ? FactHeld.Time(days.Clock(next), t => new FactWords([.. Timed(Str.FactsSky_LightAgain, t).Ways, .. Timed(Str.FactsSky_From, t).Ways]))
            : null;
        return (again, null);
    }

    /// <summary>Whether the days grow: against yesterday's where that is a minute or more, else over two weeks; null: neither is a minute.</summary>
    private static FactWords? Change(TimeSpan length, SunDays days)
    {
        TimeSpan On(int ahead) => days.On(days.Today.AddDays(ahead)).Length;
        var day = (int)(On(0) - On(-1)).TotalMinutes;
        var weeks = (int)(Minutes(On(14)) - length).TotalMinutes;
        var (more, yesterday) = day != 0 ? (day, true) : (weeks, false);
        const int Widest = 48;
        if (more == 0)
        {
            return null;
        }

        return FactHeld.Of(Say(more, yesterday), Say(Widest, true), Say(-Widest, true), Say(Widest, false), Say(-Widest, false));

        static FactWords Say(int more, bool yesterday) => new(
            ((more > 0, yesterday) switch
            {
                (true, true) => Str.FactsSky_Longer_Yesterday,
                (false, true) => Str.FactsSky_Shorter_Yesterday,
                (true, false) => Str.FactsSky_Longer_TwoWeeks,
                (false, false) => Str.FactsSky_Shorter_TwoWeeks,
            }).Format(("span", Span(more))),
            (more > 0 ? Str.FactsSky_Growing : Str.FactsSky_Shrinking).Text());
    }

    /// <summary>"from 8:11 AM", the shortest without AM or PM: it is when it gets light.</summary>
    private static FactWords Timed(Str words, TimeOnly time)
    {
        var said = LocaleFormat.Time(Strings.Current, time);
        return new(words.Format(("time", said)), words.Format(("time", FactFigure.Read(said).Parts[0].Number)));
    }

    /// <summary>"light until 4:38 PM".</summary>
    private static FactWords Until(TimeOnly time)
        => new(Str.FactsSky_LightUntil.Format(("time", LocaleFormat.Time(Strings.Current, time))), FactSay.Until(time).Ways[0]);

    /// <summary>A time to go in whole minutes, rounded down; the last minute is one, never none.</summary>
    private static TimeSpan Whole(TimeSpan span) => TimeSpan.FromMinutes(Math.Max(1, Math.Floor(span.TotalMinutes)));

    private static TimeSpan Minutes(TimeSpan span) => TimeSpan.FromMinutes(Math.Floor(span.TotalMinutes));

    private static string Span(int minutes) => Formatting.Duration(TimeSpan.FromMinutes(Math.Abs(minutes)));
}
