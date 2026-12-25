using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;

namespace Themia.Sdk.Facts;

/// <summary>
/// [S-22441] [S-22442] What a one-fact card about the sun says, whichever family it is of: the next time a moment of the sun's day comes, or
/// how long the day is, with its reason, its partner facts, the weeks ahead and the day's track. Pure over <see cref="SunDays"/>. A family gives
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
            return FactCard.Unread(FactClass.Moment, names, tags ?? names, Never(moment, days));
        }

        var (at, day) = next;
        var until = Whole(at - days.Now);
        var tomorrow = days.Date(at) > days.Today;
        var reason = FactHeld.Length(until, FactHeld.Day, FactSay.In);
        FactWords[] when = tomorrow ? [Str.FactsSky_Tomorrow.Text()] : [];
        var means = Means(moment, day, days);
        return new FactCard(FactClass.Moment, names, [FactHeld.Time(days.Clock(at))])
        {
            Tags = tags ?? names,
            Dot = FactHeld.Short(until) with { StandIn = true },
            Note = reason,
            Context = [.. when, .. means],
            Line = [.. when, reason],
            Says = when.FirstOrDefault() ?? reason,
            Tile = [.. when, reason, .. means],
            Stack = [FactHeld.Length(until, FactHeld.Day, u => new FactWords(FactSay.In(u).Ways[0], Formatting.Duration(u))), .. when, .. means],
            Picture = Track(day, days, (days.Clock(at), names[0])),
            Rows = [.. Partners(moment, day, days), .. Ahead(moment, at, days)],
        };
    }

    /// <summary>[S-22442] The card of the day's length: what of it is left, whether it grows, and with <paramref name="year"/> the year's curve.</summary>
    public static FactCard Daylight(SunDays days, IReadOnlyList<string> names, IReadOnlyList<string>? tags = null, bool year = false)
    {
        ArgumentNullException.ThrowIfNull(days);
        ArgumentNullException.ThrowIfNull(names);
        var day = days.Running;
        var length = Minutes(day.Length);
        if (length <= TimeSpan.Zero)
        {
            return FactCard.Unread(FactClass.Moment, names, tags ?? names, Str.FactsSky_Dark.Text());
        }

        var (note, close, until) = Left(day, days);
        FactWords[] reason = note is null ? [] : [note];
        FactWords[] near = close is null ? [] : [close];
        FactWords[] end = until is { } set ? [FactHeld.Time(set, Until)] : [];
        var change = Change(length, days);
        FactWords[] grows = change is null ? [] : [change.Value.Said];

        // Whether the days grow and until when it is light are two facts and never share a line: a wide card's context has the second and its
        // rows the first. A tile fills its first line with what is left and until when, so the other one has the next; while the sun is down
        // what comes is shorter, they would stand on one line, and a tile leaves the growing out.
        var up = day.Sun.Sunrise <= days.Now && until is not null;
        FactWords[] Told(FactWords[] now) => up || now.Length == 0 ? [.. now, .. end, .. grows] : [.. now, .. end];
        var least = FactHeld.Short(length);
        return new FactCard(FactClass.Moment, names, [FactHeld.Length(length)])
        {
            Tags = tags ?? names,
            ShortFigures = [least],
            Dot = least,
            Note = note,
            Context = end,
            Line = end.Length > 0 ? end : note is null ? grows : reason,
            Tile = Told(reason),
            Stack = Told(near),
            Picture = Track(day, days, null),
            Rows = [.. RiseAndSet(day, days), .. change is { } more ? new[] { more.Row } : [], .. Lengths(length, days)],
            Graph = year ? Year(days) : null,
        };
    }

    /// <summary>The day's track with <paramref name="own"/> on it.</summary>
    private static FactTrack Track(SunDay day, SunDays days, (TimeOnly At, string Label)? own) => SunTrack.Of(
        Strings.Current, days.Clock(days.Now), SunHours.Of(day.Sun, days.Zone), SunHours.Of(day.Twilight, days.Zone), days.Clock(day.Noon.At), own);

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

    /// <summary>The facts beside the moment: the day's other end and its length, named by their day where it is not the moment's.</summary>
    private static List<FactLine> Partners(SunMoment moment, SunDay day, SunDays days)
    {
        var rows = new List<FactLine>();
        switch (moment)
        {
            case SunMoment.Sunrise or SunMoment.Sunset:
                var own = days.Date(day.At(moment)!.Value);
                if (days.Next(moment == SunMoment.Sunrise ? SunMoment.Sunset : SunMoment.Sunrise) is { } other)
                {
                    var date = days.Date(other.At);
                    var today = date == days.Today;
                    var (name, dated) = moment == SunMoment.Sunset
                        ? (Str.WidgetUi_Sunrise, today ? Str.FactsSky_Sunrise_Today : Str.FactsSky_Sunrise_Tomorrow)
                        : (Str.WidgetUi_Sunset, today ? Str.FactsSky_Sunset_Today : Str.FactsSky_Sunset_Tomorrow);
                    rows.Add((date == own ? FactLine.Of(name.Text(), days.Clock(other.At)) : FactLine.Of(dated.Text(), days.Clock(other.At), name.Text())) with { Held = FactHeld.Time() });
                }

                if (SolarPosition.Daylight(day.Sun) is { } length)
                {
                    var of = own == days.Today ? Str.FactsSky_Daylight_Today : Str.FactsSky_Daylight_Tomorrow;
                    rows.Add(FactLine.Of(of.Text(), Minutes(length), Str.FactsSky_Daylight_Short.Text()) with { Held = Formatting.Duration(FactHeld.Day) });
                }

                break;
            case SunMoment.Noon when SolarPosition.Daylight(day.Sun) is { } light:
                rows.Add(FactLine.Of(Str.FactsSky_HalfDay.Text(), Minutes(light / 2), Str.FactsSky_HalfDay_Short.Text()) with { Held = Formatting.Duration(FactHeld.Day) });
                break;
            case SunMoment.Dawn when day.Sun.Sunrise is { } rise:
                rows.Add(FactLine.Of(Str.WidgetUi_Sunrise.Text(), days.Clock(rise)) with { Held = FactHeld.Time() });
                break;
            case SunMoment.Dusk when day.Sun.Sunset is { } set:
                rows.Add(FactLine.Of(Str.WidgetUi_Sunset.Text(), days.Clock(set)) with { Held = FactHeld.Time() });
                break;
        }

        return rows;
    }

    /// <summary>The same moment in two weeks, one, three and six months; the first two against now.</summary>
    private static IEnumerable<FactLine> Ahead(SunMoment moment, DateTimeOffset at, SunDays days)
    {
        foreach (var (date, compared, names) in Dates(days.Date(at)))
        {
            if (days.On(date).At(moment) is not { } then)
            {
                continue;
            }

            var time = LocaleFormat.Time(Strings.Current, days.Clock(then));
            var later = compared ? days.Later(at, then) ?? 0 : 0;
            yield return Row(names, time, later == 0 ? null : (later > 0 ? Str.FactsSky_Later : Str.FactsSky_Earlier).Format(("time", time), ("span", Span(later))), FactHeld.Time());
        }
    }

    private static IEnumerable<FactLine> RiseAndSet(SunDay day, SunDays days)
    {
        if (day.Sun is { Sunrise: { } rise, Sunset: { } set })
        {
            string Clock(DateTimeOffset at) => LocaleFormat.Time(Strings.Current, days.Clock(at));
            yield return new FactLine(new FactRow(Str.FactsSky_RiseAndSet.Text(), FactValue.Plain(Str.FactsSky_RiseAndSet_Times.Format(("rise", Clock(rise)), ("set", Clock(set)))))
            {
                Shorter = [Str.FactsSky_RiseAndSet_Short.Text()],
            }) { Held = Str.FactsSky_RiseAndSet_Times.Format(("rise", FactHeld.Time()), ("set", FactHeld.Time())) };
        }
    }

    /// <summary>The day's length in a month, three and six, against today's.</summary>
    private static IEnumerable<FactLine> Lengths(TimeSpan today, SunDays days)
    {
        foreach (var (date, _, names) in Dates(days.Today).Skip(1))
        {
            var then = Minutes(days.On(date).Length);

            // A day without light has no length to say, and light all day is said once.
            if (then <= TimeSpan.Zero || (then == today && today >= TimeSpan.FromDays(1)))
            {
                continue;
            }

            var length = Formatting.Duration(then);
            var more = (int)(then - today).TotalMinutes;
            yield return Row(names, length, more == 0 ? null : (more > 0 ? Str.FactsSky_Length_Longer : Str.FactsSky_Length_Shorter).Format(("length", length), ("span", Span(more))), Formatting.Duration(FactHeld.Day));
        }
    }

    /// <summary>A day ahead: its figure, and before it the figure with what differs. It stands though the card says the same figure of today.</summary>
    private static FactLine Row(string[] names, string value, string? longer, string held)
    {
        FactValue[] values = longer is null ? [FactValue.Figure(value)] : [FactValue.Plain(longer), FactValue.Figure(value)];
        return new FactLine(new FactRow(names[0], values) { Shorter = names[1..] }) { Keeps = true, Held = held };
    }

    private static (DateOnly Date, bool Compared, string[] Names)[] Dates(DateOnly from) =>
    [
        (from.AddDays(14), true, [Str.FactsSky_In_TwoWeeks.Text(), Str.FactsSky_In_TwoWeeksShort.Text()]),
        (from.AddMonths(1), true, [Str.FactsSky_In_Month.Text()]),
        (from.AddMonths(3), false, [Str.FactsSky_In_ThreeMonths.Text(), Str.FactsSky_In_ThreeMonthsShort.Text()]),
        (from.AddMonths(6), false, [Str.FactsSky_In_SixMonths.Text(), Str.FactsSky_In_SixMonthsShort.Text()]),
    ];

    /// <summary>What the day still has: before its sunrise when it starts, then what is left and until when, after its sunset when it is light again.</summary>
    private static (FactWords? Note, FactWords? Close, TimeOnly? Until) Left(SunDay day, SunDays days)
    {
        if (day.Sun is not { Sunrise: { } rise, Sunset: { } set })
        {
            FactWords light = Str.FactsSky_Light.Text();
            return (light, light, null);
        }

        if (days.Now < rise)
        {
            var from = FactHeld.Time(days.Clock(rise), t => Timed(Str.FactsSky_From, t));
            return (from, from, days.Clock(set));
        }

        if (days.Now < set)
        {
            var left = Whole(set - days.Now);
            string Left(string span) => Str.FactsSky_Left.Format(("span", span));
            return (
                FactHeld.Length(left, FactHeld.Day, s => Left(Formatting.Duration(s))),
                FactHeld.Length(left, FactHeld.Day, s => new FactWords(Left(Formatting.Duration(s)), Left(ShortSpan.One(Strings.Current, s)))),
                days.Clock(set));
        }

        // Not the next day's length: it is mostly the same to the minute.
        FactWords? again = days.On(days.Today.AddDays(1)).Sun.Sunrise is { } next
            ? FactHeld.Time(days.Clock(next), t => new FactWords([.. Timed(Str.FactsSky_LightAgain, t).Ways, .. Timed(Str.FactsSky_From, t).Ways]))
            : null;
        return (again, again, null);
    }

    /// <summary>Whether the days grow: against yesterday's where that is a minute or more, else over two weeks; null: neither is a minute. As a phrase, and as a row.</summary>
    private static (FactWords Said, FactLine Row)? Change(TimeSpan length, SunDays days)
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

        var said = FactHeld.Of(Say(more, yesterday), Say(Widest, true), Say(-Widest, true), Say(Widest, false), Say(-Widest, false));
        return (said, new FactLine(new FactRow(FactCard.Capital(said.Ways[^1]), FactValue.Plain(By(more)), FactValue.Figure(Span(more)))) { Keeps = true, Held = Span(Widest) });

        string By(int minutes) => (yesterday ? Str.FactsSky_Since_Yesterday : Str.FactsSky_Within_TwoWeeks).Format(("span", Span(minutes)));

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

    /// <summary>The length of every day of the coming year from yesterday on, the next longest or shortest day written at its point.</summary>
    private static FactCourse Year(SunDays days)
    {
        var from = days.Today.AddDays(-1);
        var lengths = Enumerable.Range(0, 367).Select(i => days.On(from.AddDays(i)).Length).ToList();
        var values = lengths.ConvertAll(l => l.TotalHours);
        var (low, high) = FactCourse.Scale(values, 6, 18, 6);
        var (longest, shortest) = (values.IndexOf(values.Max()), values.IndexOf(values.Min()));
        var top = longest < shortest;
        var turn = top ? longest : shortest;
        return new FactCourse(values, low, high)
        {
            Now = Str.Common_Today.Text(),
            Other = true,
            Peaks = values[turn] > 0 ? [new FactPeak(turn, Formatting.Duration(Minutes(lengths[turn])), Under: !top)] : [],
            Hours =
            [
                .. Enumerable.Range(1, values.Count - 1).Select(i => (At: i, Date: from.AddDays(i))).Where(d => d.Date.Day == 1 && d.Date.Month % 3 == 0)
                    .Select(d => new FactHour(d.At, LocaleFormat.MonthName(Strings.Current, d.Date.Month, NameWidth.Short))),
            ],
        };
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
