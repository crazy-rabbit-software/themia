using System.Text.Json.Serialization;
using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;

using RiseSet = Themia.Core.Astronomy.MoonTimes;

namespace Themia.Widget.MoonTimes;

/// <summary>[S-11125] The moon's times a kind can be.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<MoonTimeKind>))]
public enum MoonTimeKind
{
    Rise,
    Set,
    NextFull,
    NextNew,
}

/// <summary>
/// [S-11125] [S-22450] [S-22451] The record of each of the moon's times at an instant and a place, from the SDK's astronomy (the moon
/// reading's own, so the two agree): the next moonrise or moonset with the time it is up, the next full or new moon by date. Pure.
/// </summary>
public static class MoonTimeRules
{
    /// <summary>Longer than any two rises stand apart where the moon rises daily.</summary>
    private static readonly TimeSpan LunarDay = TimeSpan.FromHours(26);

    /// <summary>The phases the cycle shows: a whole month of them, the first again at its end.</summary>
    private const int Phases = 5;

    /// <summary>What <paramref name="kind"/> says at <paramref name="now"/> at the place, on <paramref name="zone"/>'s clock.</summary>
    public static FactCard Card(MoonTimeKind kind, DateTimeOffset now, double latitude, double longitude, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var sky = new Sky(now, latitude, longitude, zone);
        return kind switch
        {
            MoonTimeKind.Rise => Event(sky, rises: true),
            MoonTimeKind.Set => Event(sky, rises: false),
            _ => Phase(sky, kind == MoonTimeKind.NextFull),
        };
    }

    /// <summary>What the moon does around now at the place.</summary>
    private sealed class Sky(DateTimeOffset now, double latitude, double longitude, TimeZoneInfo zone)
    {
        public DateTimeOffset Now => now;

        public bool Southern => latitude < 0;

        public MoonInfo Moon { get; } = MoonPhase.At(now);

        public RiseSet Coming { get; } = MoonPhase.NextRiseSet(now, latitude, longitude);

        /// <summary>Whether it is up now: its set comes first, or with neither about it stands over the horizon.</summary>
        public bool Up => Coming.Next is { } next
            ? !next.IsRise
            : SkyPath.PositionOf(MoonPhase.SublunarPoint(now), latitude, longitude).AltitudeDegrees >= MoonPhase.RiseAltitudeDegrees;

        public RiseSet After(DateTimeOffset at) => MoonPhase.NextRiseSet(at.AddMinutes(1), latitude, longitude);

        /// <summary>The rise that began the pass it is on; null: it has been up longer than a day of its own.</summary>
        public DateTimeOffset? Rose
        {
            get
            {
                DateTimeOffset? last = null;
                for (var from = now - LunarDay; MoonPhase.NextRiseSet(from, latitude, longitude).Rise is { } rise && rise <= now; from = rise.AddMinutes(1))
                {
                    last = rise;
                }

                return last;
            }
        }

        public DateOnly Date(DateTimeOffset at) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime);

        public TimeOnly Clock(DateTimeOffset at) => TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime);

        /// <summary>Days of the calendar from today.</summary>
        public int Days(DateTimeOffset at) => Date(at).DayNumber - Date(now).DayNumber;

        /// <summary>The start of <paramref name="date"/>.</summary>
        public DateTimeOffset Midnight(DateOnly date)
        {
            var start = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
            return new DateTimeOffset(start, zone.GetUtcOffset(start));
        }

        /// <summary>The next full or new moon, today's own until the day is over.</summary>
        public DateTimeOffset Major(bool full)
        {
            var today = Midnight(Date(now)).AddSeconds(-1);
            return (full ? MoonPhase.NextFull(today) : MoonPhase.NextNew(today)).At;
        }

        /// <summary>How much of it is lit: all or nothing of it only on the day it is full or new.</summary>
        public string Lit
        {
            get
            {
                var turns = Days(Major(full: true)) == 0 || Days(Major(full: false)) == 0;
                return Formatting.Percent(Strings.Current, turns ? Math.Round(Moon.Illumination) : Moon.Illumination);
            }
        }
    }

    // ---- moonrise and moonset -------------------------------------------------------------------------------

    private static FactCard Event(Sky sky, bool rises)
    {
        IReadOnlyList<string> names = [(rises ? MoonTimesStr.WidgetsC_Moon_Rise : MoonTimesStr.WidgetsC_Moon_Set).Text()];
        IReadOnlyList<string> tags = [names[0], (rises ? MoonTimesStr.MoonTimes_Tag_Rise : MoonTimesStr.MoonTimes_Tag_Set).Text(), (rises ? MoonTimesStr.WidgetsC_Moon_Short_Rise : MoonTimesStr.WidgetsC_Moon_Short_Set).Text()];
        if ((rises ? sky.Coming.Rise : sky.Coming.Set) is not { } at)
        {
            var stays = sky.Coming.Next is null && sky.Up;
            return FactCard.Unread(FactClass.Moment, names, tags, (stays ? MoonTimesStr.MoonTimes_UpAlways : MoonTimesStr.MoonTimes_NotToday).Text());
        }

        // The other end of the pass the event belongs to.
        var other = rises ? sky.After(at).Set : sky.Up ? sky.Rose : sky.Coming.Rise;
        var until = Whole(at - sky.Now);
        var days = sky.Days(at);
        var reason = FactHeld.Length(until, FactHeld.Day, FactSay.In);
        FactWords[] when = days switch
        {
            0 => [],
            1 => [Str.FactsSky_Tomorrow.Text()],
            _ => [FactHeld.Of(LocaleFormat.WeekdayName(Strings.Current, sky.Date(at).DayOfWeek, NameWidth.Short), HeldTime.Weekday(Strings.Current, NameWidth.Short))],
        };
        FactWords[] pass = other is { } end ? [Pass(rises ? MoonTimesStr.MoonTimes_UpUntil : sky.Up ? MoonTimesStr.MoonTimes_UpSince : MoonTimesStr.MoonTimes_UpFrom, end)] : [];
        FactWords[] means = [.. pass, Share(sky.Lit, s => MoonTimesStr.MoonTimes_Lit.Format(("share", s)))];
        var rows = new List<FactLine>();
        if (other is { } far)
        {
            rows.Add(FactLine.Of(MoonTimesStr.MoonTimes_UpFor.Text(), Whole((at - far).Duration())) with { Held = Formatting.Duration(FactHeld.Day) });
        }

        rows.AddRange(new[] { true, false }.OrderBy(sky.Major).Select(full => Dated(sky, full)));
        return new FactCard(FactClass.Moment, names, [FactHeld.Time(sky.Clock(at))])
        {
            Tags = tags,
            Dot = FactHeld.Short(until) with { StandIn = true },
            Note = reason,
            Context = [.. when, .. means],
            Line = [.. when, reason],
            Says = when.FirstOrDefault() ?? reason,
            Tile = [.. when, reason, .. means],
            Stack = [FactHeld.Length(until, FactHeld.Day, u => new FactWords(FactSay.In(u).Ways[0], Formatting.Duration(u))), .. when, .. means],
            Picture = Track(sky, at, rises),
            Rows = rows,
        };

        FactWords Pass(MoonTimesStr words, DateTimeOffset end) => FactHeld.Time(sky.Clock(end), t =>
        {
            var time = LocaleFormat.Time(Strings.Current, t);
            return rises
                ? new FactWords(words.Format(("time", time)), Str.Facts_Until.Format(("time", time)))
                : new FactWords(words.Format(("time", time)), words.Format(("time", FactFigure.Read(time).Parts[0].Number)));
        });
    }

    /// <summary>[S-22450] The next 24 hours, now at their start: when it is up, the own event, the other one and midnight.</summary>
    private static FactTrack Track(Sky sky, DateTimeOffset own, bool rises)
    {
        double At(DateTimeOffset at) => (at - sky.Now) / TimeSpan.FromDays(1);
        var stretches = new List<FactStretch>();
        var labels = new List<FactStop> { new(0, AnswerSay.Now(Strings.Current)) };
        var (up, since, coming) = (sky.Up, 0.0, sky.Coming);
        while (coming.Next is { } next && At(next.At) <= 1)
        {
            if (!next.IsRise)
            {
                stretches.Add(new FactStretch(since, At(next.At), ColourRole.Moon));
            }

            (up, since) = (next.IsRise, At(next.At));
            if (next.At != own)
            {
                labels.Add(new FactStop(since, Word(next.IsRise)));
            }

            coming = sky.After(next.At);
        }

        if (up)
        {
            stretches.Add(new FactStretch(since, 1, ColourRole.Moon));
        }

        labels.Add(new FactStop(At(sky.Midnight(sky.Date(sky.Now).AddDays(1))), Str.FactsSky_Midnight.Text()));

        // A set may be 25 hours off: past the line's end it has no mark.
        return new FactTrack(stretches, 0, At(own) <= 1 ? new FactStop(At(own), Word(rises)) : null, labels);

        static string Word(bool rise) => (rise ? MoonTimesStr.WidgetsC_Moon_Short_Rise : MoonTimesStr.WidgetsC_Moon_Short_Set).Text();
    }

    /// <summary>The next full or new moon as a row: "Tomorrow, Dec 24", "Thu, Jan 7, in 15 days".</summary>
    private static FactLine Dated(Sky sky, bool full)
    {
        var at = sky.Major(full);
        var days = sky.Days(at);
        var date = LocaleFormat.Date(Strings.Current, sky.Date(at), DateStyle.MonthDayShort);
        var whole = LocaleFormat.Date(Strings.Current, sky.Date(at), DateStyle.WeekdayMonthDayShort);
        FactValue[] values = days switch
        {
            0 => [FactValue.Plain(Str.Common_Today.Text())],
            1 => [Said(Str.Common_Tomorrow.Text(), date), FactValue.Plain(Str.Common_Tomorrow.Text())],
            _ => [Said(whole, In(days)), FactValue.Plain(whole)],
        };
        return new FactLine(new FactRow(Name(full), values) { Shorter = [Word(full)] }) { Lead = new FactMoonLead(full ? 0.5 : 0, sky.Southern), Keeps = true, Held = FactHeld.Date(DateStyle.WeekdayMonthDayShort) };

        static FactValue Said(string day, string more) => FactValue.Plain(MoonTimesStr.MoonTimes_Dated.Format(("day", day), ("date", more)));
    }

    // ---- full and new moon ----------------------------------------------------------------------------------

    private static FactCard Phase(Sky sky, bool full)
    {
        var at = sky.Major(full);
        var days = sky.Days(at);
        var date = sky.Date(at);
        FactFigure[] figures = days == 0
            ? [FactFigure.Of(Str.Common_Today.Text())]
            : [FactHeld.Date(date, DateStyle.MonthDayShort)];
        FactWords[] note = days == 0 ? [] : [FactHeld.Of(In(days), Counts.Select(d => (FactWords)In(d)))];

        // On the day of either phase the share says that phase again: its own card says when the moon is up, the other one names the phase.
        var turns = days > 0 && sky.Days(sky.Major(!full)) == 0;
        var lit = turns ? MoonTimesStr.MoonTimes_TurnsToday.Format(("phase", Name(!full))) : Share(sky.Lit, s => days == 0
            ? MoonTimesStr.MoonTimes_Lit_Now.Format(("share", s))
            : new FactWords(
                (sky.Moon.Phase < 0.5 ? MoonTimesStr.MoonTimes_Lit_Growing : MoonTimesStr.MoonTimes_Lit_Shrinking).Format(("share", s)),
                MoonTimesStr.MoonTimes_Lit_Now.Format(("share", s)),
                MoonTimesStr.MoonTimes_Lit.Format(("share", s))));

        FactWords[] tonight = Tonight(sky) is { } up ? [up] : [];
        FactWords[] means = days == 0 && tonight.Length > 0 ? tonight : days <= 1 ? [.. tonight, lit] : [lit, .. tonight];

        // On a narrow card the first piece without room ends the lines, and the share always has it.
        FactWords[] narrow = days == 0 && tonight.Length > 0 ? tonight : [lit, .. tonight];
        return new FactCard(FactClass.Moment, [Name(full)], figures)
        {
            Kind = FigureKind.Text,
            Tags = [Name(full), Word(full)],

            // The days to go stand in for the date: one moment in two notations.
            ShortFigures = days == 0 ? [] : [FactFigure.Read(Days(days)) with { StandIn = true }],
            Dot = FactFigure.Read(Days(days)) with { StandIn = true },
            Note = note.FirstOrDefault(),
            Context = means,
            Line = days == 0 ? means : note,
            Tile = [.. note, .. narrow],
            Stack = days == 0 ? narrow : [FactHeld.Of(Close(days), Counts.Select(Close)), .. narrow],
            Picture = Cycle(sky, full),
            Rows = Now(sky, full, days == 0 || turns),
        };
    }

    /// <summary>What the moon is like now, when it is up tonight or else rises or sets next, and the other of the two phases.</summary>
    private static List<FactLine> Now(Sky sky, bool full, bool turns)
    {
        var share = FactValue.Figure(sky.Lit);
        var rows = new List<FactLine>
        {
            new(new FactRow(MoonTimesStr.MoonTimes_LitNow.Text(), turns
                ? [share]
                : [FactValue.Plain((sky.Moon.Phase < 0.5 ? MoonTimesStr.MoonTimes_Growing : MoonTimesStr.MoonTimes_Shrinking).Format(("share", sky.Lit))), share])) { Held = Whole() },
        };
        if (!sky.Up && Evening(sky) is { } rise)
        {
            string Clock(DateTimeOffset at) => LocaleFormat.Time(Strings.Current, sky.Clock(at));
            var from = FactValue.Plain(MoonTimesStr.MoonTimes_Tonight_From.Format(("time", Clock(rise))));
            FactValue[] values = sky.After(rise).Set is { } set
                ? [FactValue.Plain(MoonTimesStr.MoonTimes_Tonight_Range.Format(("from", Clock(rise)), ("to", Clock(set)))), from]
                : [from];
            rows.Add(new FactLine(new FactRow(MoonTimesStr.MoonTimes_Tonight.Text(), values) { Shorter = [MoonTimesStr.MoonTimes_Tonight_Short.Text()] })
            {
                Held = MoonTimesStr.MoonTimes_Tonight_From.Format(("time", FactHeld.Time())),

                // The context says from when; until when is the row's own.
                Keeps = true,
            });
        }
        else if (sky.Coming.Next is { } next)
        {
            var time = LocaleFormat.Time(Strings.Current, sky.Clock(next.At));
            var said = sky.Days(next.At) == 0 ? time : MoonTimesStr.MoonTimes_Dated.Format(("day", Str.Common_Tomorrow.Text()), ("date", time));
            FactValue[] values = said == time ? [FactValue.Plain(time)] : [FactValue.Plain(said), FactValue.Plain(time)];
            rows.Add(new FactLine(new FactRow((next.IsRise ? MoonTimesStr.WidgetsC_Moon_Rise : MoonTimesStr.WidgetsC_Moon_Set).Text(), values)) { Held = FactHeld.Time() });
        }

        rows.Add(Dated(sky, !full));
        return rows;
    }

    /// <summary>"up until 8:53 AM" while it is up, "up tonight from 3:38 PM" before it rises in the afternoon or evening; null: not tonight.</summary>
    private static FactWords? Tonight(Sky sky)
    {
        if (sky.Up)
        {
            return sky.Coming.Set is { } set
                ? FactHeld.Time(sky.Clock(set), t => new FactWords(MoonTimesStr.MoonTimes_UpUntil.Format(("time", LocaleFormat.Time(Strings.Current, t))), FactSay.Until(t).Ways[0], Str.Facts_Until.Format(("time", Bare(t)))))
                : MoonTimesStr.MoonTimes_UpAlways.Text();
        }

        if (Evening(sky) is not { } rise)
        {
            return null;
        }

        return FactHeld.Time(sky.Clock(rise), t =>
        {
            var time = LocaleFormat.Time(Strings.Current, t);
            return new FactWords(MoonTimesStr.MoonTimes_UpTonight.Format(("time", time)), MoonTimesStr.MoonTimes_UpFrom.Format(("time", time)), MoonTimesStr.MoonTimes_UpFrom.Format(("time", Bare(t))));
        });

        // The shortest leaves AM or PM out: tonight says it.
        static string Bare(TimeOnly at) => FactFigure.Read(LocaleFormat.Time(Strings.Current, at)).Parts[0].Number;
    }

    /// <summary>Its rise, where that is today from noon on: a moon that rises in the morning hours is no moon of tonight.</summary>
    private static DateTimeOffset? Evening(Sky sky)
        => sky.Coming.Rise is { } rise && sky.Days(rise) == 0 && sky.Clock(rise).Hour >= 12 ? rise : null;

    /// <summary>[S-22451] The next five phases by date, the own one the first of its name.</summary>
    private static FactCycle Cycle(Sky sky, bool full)
    {
        var fresh = MoonPhase.NextNew(sky.Now).At;
        var quarter = (MoonPhase.NextNew(fresh.AddDays(1)).At - fresh) / 4;
        var today = sky.Midnight(sky.Date(sky.Now));
        var phases = Enumerable.Range(-4, 4 + Phases + 4).Select(k => (At: fresh + (k * quarter), Phase: ((k % 4) + 4) % 4 / 4.0)).Where(p => p.At >= today).Take(Phases).ToList();
        var span = phases[^1].At - sky.Now;
        var own = phases.FindIndex(p => p.Phase == (full ? 0.5 : 0));
        return new FactCycle(
            [
                .. phases.Select((p, i) => new FactPhase(
                    Math.Clamp((p.At - sky.Now) / span, 0, 1),
                    p.Phase,
                    i == own ? Word(full) : LocaleFormat.Date(Strings.Current, sky.Date(p.At), DateStyle.MonthDayShort),
                    i == own)),
            ],
            sky.Southern)
        {
            Over = sky.Days(sky.Major(full)) == 0 ? 1 : Math.Clamp(1 - ((sky.Major(full) - sky.Now) / TimeSpan.FromDays(MoonPhase.SynodicMonth)), 0, 1),
        };
    }

    // ---- words ----------------------------------------------------------------------------------------------

    /// <summary>The days a phase is off that read widest: tomorrow, and two digits of them.</summary>
    private static readonly int[] Counts = [1, 28];

    /// <summary>"in 15 days", "15 days".</summary>
    private static FactWords Close(int days) => new(In(days), MoonTimesStr.MoonTimes_Days.Plural(days));

    /// <summary>What <paramref name="say"/> says of the lit share, with the room of the whole moon.</summary>
    private static FactWords Share(string lit, Func<string, FactWords> say) => FactHeld.Of(say(lit), say(Whole()));

    private static string Whole() => Formatting.Percent(Strings.Current, 1);

    private static string Name(bool full) => (full ? MoonTimesStr.MoonTimes_FullMoon : MoonTimesStr.MoonTimes_NewMoon).Text();

    private static string Word(bool full) => (full ? MoonTimesStr.MoonTimes_Full : MoonTimesStr.MoonTimes_New).Text();

    /// <summary>"tomorrow", "in 15 days": the cycle is good to under a day, so never hours.</summary>
    private static string In(int days) => days == 1 ? Str.FactsSky_Tomorrow.Text() : LocaleFormat.Relative(Strings.Current, RelativeUnit.Day, days);

    /// <summary>"15d", "0d" on the day itself: the formatter says no time at all as "0s".</summary>
    private static string Days(int days) => days == 0 ? Str.WidgetsB_Units_Days.Format(("days", days)) : Formatting.Duration(Strings.Current, TimeSpan.FromDays(days), 1);

    /// <summary>A time to go in whole minutes, rounded down; the last minute is one, never none.</summary>
    private static TimeSpan Whole(TimeSpan span) => TimeSpan.FromMinutes(Math.Max(1, Math.Floor(span.TotalMinutes)));
}
