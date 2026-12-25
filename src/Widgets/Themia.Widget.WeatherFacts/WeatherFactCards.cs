using System.Globalization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using static Themia.Widget.WeatherFacts.WeatherFactsStr;

namespace Themia.Widget.WeatherFacts;

/// <summary>
/// [S-22361]..[S-22371] What each weather fact says on the one card ([S-21960]): its record from the reading and the hours. A sentence that
/// needs an hour is said only from hours that are held, and never past them; without them the day speaks. Pure.
/// </summary>
public static class WeatherFactCards
{
    /// <summary>What a course must move by for a sentence to name where it goes: 2 °C, 5 % humidity, 1 hPa.</summary>
    private const double Warmth = 2, Damp = 5, Weight = 1;

    /// <summary>How far ahead a direction is said to turn, or a level course to stay.</summary>
    private const int Half = 12;

    /// <summary>The air's mean pressure at sea level, in hPa.</summary>
    private const double Normal = 1013;

    /// <summary>From here a UV index asks for sun cream, from there for shade (WHO).</summary>
    private const double Cream = 3, Shade = 8;

    /// <summary>The record of <paramref name="fact"/>; null where the service sent no such figure.</summary>
    public static FactCard? Of(WeatherFactKind fact, WeatherFactSky sky)
    {
        ArgumentNullException.ThrowIfNull(sky);
        if (Told(fact, sky) is not { } card)
        {
            return null;
        }

        // [S-22373] The shared card of the sun's moments keeps its own room.
        var sun = fact is WeatherFactKind.Sunrise or WeatherFactKind.Sunset;
        if (!sun || sky.Day > 0)
        {
            FactCard[] wides = [.. new[] { WeatherWide.Clock, WeatherWide.Midnight, WeatherWide.Weekday }.Select(w => Told(fact, sky with { Wide = w })).OfType<FactCard>()];
            card = WeatherFactHeld.Hold(card, wides, fact switch { WeatherFactKind.Uv => "88", WeatherFactKind.Pressure => "8888", _ => "888" });
        }

        // [S-21977] The hours are asked for only where a sentence has room: until they are here the graph's place is kept.
        var awaits = sky.Day == 0 && sky.Hours is null && WeatherFactRules.HasHours(fact) ? FactAwaits.Graph : FactAwaits.None;

        // The sun keeps its times: an old answer's are as true as a new one's.
        return card with { Awaits = awaits, Ages = !sun, Stale = sun ? null : sky.Stale, Where = sky.Place, HeldNames = sky.Day > 0 ? HeldNames(card, sky) : [] };
    }

    /// <summary>[S-22373] A day ahead's names, each with the widest day it can have in the day's place.</summary>
    private static IReadOnlyList<string> HeldNames(FactCard card, WeatherFactSky sky)
    {
        var (from, day) = (sky.Days[0].Day, sky.Shown!.Day);
        var (whole, brief) = (WeatherWords.Day(sky.Locale, day, from), WeatherWords.Day(sky.Locale, day, from, NameWidth.Short));
        var room = DayRoom(sky, day);
        return [.. card.Names.Select(n => n.Contains(whole, StringComparison.Ordinal) ? n.Replace(whole, room[0], StringComparison.Ordinal) : n.Replace(brief, room[1], StringComparison.Ordinal))];
    }

    /// <summary>The widest a day as far ahead as <paramref name="day"/> is named, whole and short: a weekday, or past them a date.</summary>
    private static IReadOnlyList<string> DayRoom(WeatherFactSky sky, DateOnly day)
    {
        return [Of(NameWidth.Wide), Of(NameWidth.Short)];

        string Of(NameWidth width) => (day.DayNumber - sky.Days[0].Day.DayNumber) switch
        {
            0 => WeatherWords.Day(sky.Locale, day, day, width),
            1 when width == NameWidth.Wide => WeatherWords.Day(sky.Locale, day, sky.Days[0].Day, width),
            >= WeatherWords.NamedDays => HeldTime.Date(sky.Locale, DateStyle.WeekdayMonthDayShort),
            _ => HeldTime.Weekday(sky.Locale, width),
        };
    }

    private static FactCard? Told(WeatherFactKind fact, WeatherFactSky sky) => fact switch
    {
        WeatherFactKind.Temperature => Temperature(sky),
        WeatherFactKind.Today => HighLow(sky),
        WeatherFactKind.FeelsLike => FeelsLike(sky),
        WeatherFactKind.Humidity => Humidity(sky),
        WeatherFactKind.Wind => Wind(sky),
        WeatherFactKind.Precipitation => Rain(sky),
        WeatherFactKind.Pressure => Pressure(sky),
        WeatherFactKind.Uv => Uv(sky),
        WeatherFactKind.CloudCover => Clouds(sky),
        WeatherFactKind.Gusts => Gusts(sky),
        _ => Sun(fact, sky),
    };

    /// <summary>A fact's names, the longest first.</summary>
    public static IReadOnlyList<string> Names(WeatherFactKind fact, Locale locale) => fact switch
    {
        WeatherFactKind.CloudCover => [WidgetsC_Weather_Fact_CloudCover.Text(locale), WeatherFacts_Say_Clouds.Text(locale)],
        WeatherFactKind.Pressure => [WeatherFacts_Say_AirPressure.Text(locale), WidgetsC_Weather_Fact_Pressure.Text(locale)],
        WeatherFactKind.Uv => [WidgetsC_Weather_Fact_UvIndex.Text(locale), WeatherFacts_Say_Uv.Text(locale)],
        WeatherFactKind.Precipitation => [WeatherFacts_Say_RainToday.Text(locale), WeatherFacts_Say_Rain.Text(locale)],
        _ => [WeatherFactKinds.Of(fact).Label.Text(locale)],
    };

    /// <summary>Its one or two words over the figure of a small card.</summary>
    public static IReadOnlyList<string> Tags(WeatherFactKind fact, Locale locale) => fact switch
    {
        WeatherFactKind.Temperature => [WeatherFacts_Say_Outside.Text(locale), WeatherFacts_Say_AirTag.Text(locale)],
        WeatherFactKind.Today => [Strings.Get(locale, Str.Common_Today)],
        WeatherFactKind.FeelsLike => [WeatherFacts_Say_FeelsTag.Text(locale)],
        WeatherFactKind.Pressure => [WidgetsC_Weather_Fact_Pressure.Text(locale), "hPa"],
        WeatherFactKind.Precipitation => [WeatherFacts_Say_Rain.Text(locale)],
        WeatherFactKind.CloudCover => [WeatherFacts_Say_Clouds.Text(locale)],
        WeatherFactKind.Uv => [WeatherFacts_Say_Uv.Text(locale)],
        _ => [Names(fact, locale)[^1]],
    };

    // ---- the kinds ------------------------------------------------------------------------------------------

    private static FactCard? Temperature(WeatherFactSky sky)
    {
        if (sky.Reading.Temperature is not { } now || !double.IsFinite(now))
        {
            return null;
        }

        var ahead = Move(sky, now, h => sky.Degrees(h.Temperature), sky.Unit == TemperatureUnit.Fahrenheit ? Warmth * 9 / 5 : Warmth, Degrees);
        FactWords? today = sky.Clocked.Count == 0 && sky.On(0) is { High: { } high, Low: { } low }
            ? new FactWords(Say(WeatherFacts_Say_HighLowToday, sky, ("high", WeatherReport.Degrees(high)), ("low", WeatherReport.Degrees(low))))
            : null;
        return Card(sky, WeatherFactKind.Temperature, Heat(now, sky.Unit)) with
        {
            ShortFigures = [FactFigure.Of(WeatherReport.Degrees(now))],
            Dot = FactFigure.Of(WeatherReport.Degrees(now)),
            Note = sky.Reading.FeelsLike is { } feels ? (FactWords)Say(WeatherFacts_Say_Feels, sky, ("temperature", WeatherReport.Degrees(feels))) : null,
            Context = Pieces(Sky(sky.Locale, sky.Reading.Code), ahead.Words ?? today),
            Line = ahead.Words is { } one ? [one] : null,
            Says = ahead.Words ?? today,
            Rows =
            [
                .. Night(sky, now, h => sky.Degrees(h.Temperature), low: true, ahead.To, Degrees),
                .. DaysAfter(sky, 0, DayWords),
            ],
            Graph = Graph(sky, now, h => sky.Degrees(h.Temperature), Range(sky.Unit), Degrees, low: true, floats: true),
        };
    }

    private static FactCard? HighLow(WeatherFactSky sky)
    {
        if (sky.Shown is not { High: { } high, Low: { } low } shown)
        {
            return null;
        }

        var card = Card(sky, WeatherFactKind.Today, new FactFigure(new FigurePart(WeatherReport.Degrees(high), " " + WeatherReport.Degrees(low)))) with
        {
            Kind = FigureKind.Pair,
            ShortFigures = [FactFigure.Of(WeatherReport.Degrees(high))],
            Dot = FactFigure.Of(WeatherReport.Degrees(high)),
            Rows = Week(sky, sky.Day),
        };
        if (sky.Day > 0)
        {
            return card with { Context = Pieces(Sky(sky.Locale, shown.Code)) };
        }

        var tomorrow = Tomorrow(sky, high);
        return card with
        {
            Note = sky.Reading.Temperature is { } now ? (FactWords)Say(WeatherFacts_Say_Now, sky, ("temperature", WeatherReport.Degrees(now))) : null,
            Context = Pieces(tomorrow),
            Line = tomorrow is { } one ? [one] : null,
        };
    }

    private static FactCard? FeelsLike(WeatherFactSky sky)
    {
        if (sky.Reading.FeelsLike is not { } now || !double.IsFinite(now))
        {
            return null;
        }

        double? Feels(WeatherHour hour) => sky.Degrees(hour.FeelsLike);
        var ahead = Move(sky, now, Feels, sky.Unit == TemperatureUnit.Fahrenheit ? Warmth * 9 / 5 : Warmth, Degrees);
        var next = HourCourse.Highest(sky.Tomorrow(Feels));
        return Card(sky, WeatherFactKind.FeelsLike, Heat(now, sky.Unit)) with
        {
            ShortFigures = [FactFigure.Of(WeatherReport.Degrees(now))],
            Dot = FactFigure.Of(WeatherReport.Degrees(now)),
            Note = sky.Reading.Temperature is { } air ? (FactWords)Say(WeatherFacts_Say_Air, sky, ("temperature", WeatherReport.Degrees(air))) : null,
            Context = Pieces(ahead.Words ?? Apart(sky, now)),
            Line = ahead.Words is { } one ? [one] : null,
            Says = ahead.Words,
            Rows =
            [
                .. Night(sky, now, Feels, low: true, ahead.To, Degrees),
                .. Row(Name(sky, WeatherFactKind.Wind), Reads(WeatherReport.Wind(sky.Reading.WindKilometresPerHour))),
                .. Row(Name(sky, WeatherFactKind.Humidity), Reads(WeatherReport.Humidity(sky.Locale, sky.Reading.Humidity))),
                .. next is { } high
                    ? Row(Strings.Get(sky.Locale, Str.Common_Tomorrow), [Capital(UpAt(sky, WeatherReport.Degrees(high.Value), high.At)), Capital(UpTo(sky, WeatherReport.Degrees(high.Value)))])
                    : [],
            ],
            Graph = Graph(sky, now, Feels, Range(sky.Unit), Degrees, floats: true, partner: (h => sky.Degrees(h.Temperature), sky.Reading.Temperature),
                labels: (v => Say(WeatherFacts_Say_Feels, sky, ("temperature", v)), v => Say(WeatherFacts_Say_Air, sky, ("temperature", v))), under: true),
        };
    }

    private static FactCard? Humidity(WeatherFactSky sky)
    {
        if (sky.Reading.Humidity is not { } now || !double.IsFinite(now))
        {
            return null;
        }

        string Percent(double value) => WeatherReport.Humidity(sky.Locale, value);
        var ahead = Move(sky, now, h => h.Humidity, Damp, Percent, by: true);
        var half = sky.Ahead(h => h.Humidity).Where(h => (h.At - sky.Now).TotalHours <= Half && double.IsFinite(h.Value)).ToList();
        FactWords? same = ahead.Words is null && half.Count >= Half - 1 && half.All(h => Math.Abs(h.Value - now) < Damp) ? new FactWords(WeatherFacts_Say_SameAllDay.Text(sky.Locale)) : null;
        var tomorrow = sky.Tomorrow(h => h.Humidity);
        return Card(sky, WeatherFactKind.Humidity, FactFigure.Read(Percent(now))) with
        {
            Dot = Bare(Percent(now)),
            Note = DewPoint(sky) is { } dew
                ? new FactWords(Say(WeatherFacts_Say_DewPoint, sky, ("temperature", WeatherReport.Degrees(dew))), Say(WeatherFacts_Say_Dew, sky, ("temperature", WeatherReport.Degrees(dew))))
                : null,
            Context = Pieces(ahead.Words ?? same),
            Line = (ahead.Words ?? same) is { } one ? [one] : null,
            Says = ahead.Words ?? same,
            Rows =
            [
                .. Night(sky, now, h => h.Humidity, low: false, ahead.To, Percent),
                .. HourCourse.Lowest(tomorrow) is { } low && HourCourse.Highest(tomorrow) is { } high
                    ? Row(Strings.Get(sky.Locale, Str.Common_Tomorrow), [Say(WeatherFacts_Say_Between, sky, ("low", Percent(low.Value)), ("high", Percent(high.Value)))])
                    : [],
            ],
            Graph = Graph(sky, now, h => h.Humidity, (0, 100, 50), Percent, share: true),
        };
    }

    private static FactCard? Wind(WeatherFactSky sky)
    {
        var speed = sky.Day > 0 ? sky.Shown?.WindMax : sky.Reading.WindKilometresPerHour;
        if (speed is not { } now || WeatherReport.Wind(now) is FactCard.None)
        {
            return null;
        }

        var card = Card(sky, WeatherFactKind.Wind, FactFigure.Read(WeatherReport.Wind(now))) with
        {
            Dot = FactFigure.Of(Number(now)),
            Level = FactLevels.Wind(sky.Locale, now),
            Rows = DaysAfter(sky, sky.Day, UpToWind),
        };
        if (sky.Day > 0)
        {
            return card;
        }

        var from = Whole(now) > 0 ? WeatherReport.Compass(sky.Locale, sky.Reading.WindDirection) : string.Empty;
        FactWords? gusts = sky.Reading.WindGusts is { } gust && Whole(gust) > Whole(now) ? (FactWords)Say(WeatherFacts_Say_Gusts, sky, ("speed", Number(gust))) : null;
        var strongest = Strongest(sky, now, h => h.Wind);
        FactLine[] today = strongest.Count == 0 && sky.Clocked.Count == 0 && sky.On(0)?.WindMax is { } most && Whole(most) > Whole(now)
            ? Row(WeatherFacts_Say_Strongest.Text(sky.Locale), [Say(WeatherFacts_Say_Today, sky, ("value", WeatherReport.Wind(most)))])
            : [];
        return card with
        {
            Context = Pieces(from.Length > 0 ? Direction(sky, from) : null, gusts),
            Rows = [.. strongest, .. today, .. Turning(sky, from), .. card.Rows],
            Graph = Graph(sky, now, h => h.Wind, (0, 60, 20), Number, partner: (h => h.Gusts, sky.Reading.WindGusts),
                labels: (v => Say(WeatherFacts_Say_WindOf, sky, ("speed", v)), v => Capital(Say(WeatherFacts_Say_Gusts, sky, ("speed", v)))), under: true),
        };
    }

    private static FactCard? Gusts(WeatherFactSky sky)
    {
        if (sky.Reading.WindGusts is not { } now || WeatherReport.Wind(now) is FactCard.None)
        {
            return null;
        }

        var wind = sky.Reading.WindKilometresPerHour;
        var from = WeatherReport.Compass(sky.Locale, sky.Reading.WindDirection);
        var soon = sky.Soon(h => h.Gusts);
        var top = HourCourse.Highest(soon) is { } most && Whole(most.Value) > Whole(now) ? most : (HourValue?)null;
        var foot = HourCourse.Lowest(soon.Where(h => top is not { } peak || h.At > peak.At)) is { } least && Whole(least.Value) < Whole(now) ? least : (HourValue?)null;
        FactWords? note = top is { } high ? new FactWords(UpAt(sky, Number(high.Value), high.At), ValueAt(sky, Number(high.Value), high.At), UpTo(sky, Number(high.Value)))
            : foot is { } low ? new FactWords(DownBy(sky, Number(low.Value), low.At), ValueBy(sky, Number(low.Value), low.At), DownTo(sky, Number(low.Value)))
            : from.Length > 0 ? new FactWords(Say(WeatherFacts_Say_WindOf, sky, ("speed", from))) : null;
        var next = HourCourse.Highest(sky.Tomorrow(h => h.Gusts));
        return Card(sky, WeatherFactKind.Gusts, FactFigure.Read(WeatherReport.Wind(now))) with
        {
            Dot = FactFigure.Of(Number(now)),
            Level = new FactLevel(null, FactLevels.Wind(sky.Locale, now).Colour),
            Note = note,
            Context = Pieces(Against(sky, now, wind)),
            Rows =
            [
                .. top is not null && foot is { } calm
                    ? Row(WeatherFacts_Say_Calmer.Text(sky.Locale), [ValueBy(sky, WeatherReport.Wind(calm.Value), calm.At), ValueBy(sky, Number(calm.Value), calm.At)])
                    : [],
                .. from.Length > 0 ? Row(WeatherFacts_Say_Direction.Text(sky.Locale), [Capital(Point(sky.Locale, from)), Letters(sky, from)]) : [],
                .. next is { } peakOn
                    ? Row(Strings.Get(sky.Locale, Str.Common_Tomorrow), [Capital(UpTo(sky, WeatherReport.Wind(peakOn.Value)))])
                    : [],
            ],
            Graph = Graph(sky, now, h => h.Gusts, (0, 60, 20), Number, partner: (h => h.Wind, wind),
                labels: (v => Capital(Say(WeatherFacts_Say_Gusts, sky, ("speed", v))), v => Say(WeatherFacts_Say_WindOf, sky, ("speed", v)))),
        };
    }

    private static FactCard? Rain(WeatherFactSky sky)
    {
        var locale = sky.Locale;
        if (sky.Shown is not { } day)
        {
            return null;
        }

        // [S-22367] An hour's rain ends at its stamp, so the hour under way is the first still to come.
        var hours = sky.Clocked.Where(h => h.At > sky.Now).ToList();
        var falls = sky.Day == 0 && WeatherReport.Precipitation(locale, sky.Reading.Precipitation) is { Length: > 0 };
        var snow = WeatherReport.Look(falls ? sky.Reading.Code : day.Code) == WeatherLook.Snow;
        var amount = WeatherReport.Precipitation(locale, day.Precipitation);
        var chance = WeatherReport.Chance(locale, day.PrecipitationChance);
        var figure = falls ? WeatherWords.Millimetres(locale, sky.Reading.Precipitation) : chance.Length > 0 ? chance : WeatherWords.Millimetres(locale, day.Precipitation);
        if (figure == FactCard.None)
        {
            return null;
        }

        var word = (snow ? WeatherFacts_Say_Snow : WeatherFacts_Say_Rain).Text(locale);
        var named = (falls ? snow ? WeatherFacts_Say_SnowHour : WeatherFacts_Say_RainHour : snow ? WeatherFacts_Say_SnowToday : WeatherFacts_Say_RainToday).Text(locale);
        var card = new FactCard(FactClass.Live, sky.Day > 0 ? DayNames(sky, [word]) : [named, word], [FactFigure.Read(figure)])
        {
            Tags = [word],
            Dot = Bare(figure),
            Rows = [.. DaysAfter(sky, sky.Day, DayRain).Select(r => r with { Held = WeatherFactHeld.Rain(locale) })],
        };
        var fallen = amount.Length > 0 && chance.Length > 0 ? new FactWords(amount) : null;
        if (sky.Day > 0)
        {
            return card with { Context = Pieces(fallen) };
        }

        var today = hours.Where(h => DateOnly.FromDateTime(h.At.AddHours(-1).DateTime) == sky.Today).ToList();
        var run = (falls ? hours : today).SkipWhile(h => !WeatherWords.IsWet(h)).TakeWhile(WeatherWords.IsWet).ToList();
        var wet = falls || WeatherWords.IsWet(day);
        var most = falls ? sky.Reading.Precipitation : run.Count > 0 ? run.Max(h => h.Precipitation) : null;
        var last = run.Count > 0 ? run[^1].At : sky.Now;
        var held = run.Count > 0 && run[^1] != hours[^1];

        // Dry from there on is said where the hours reach over midnight; on a day that is not likely wet the day itself says it.
        var reaches = hours.Count > 0 && DateOnly.FromDateTime(hours[^1].At.DateTime) > sky.Today;
        var dry = reaches && (held || run.Count == 0) || (run.Count == 0 && !wet) ? DryUntil(sky, hours, last) : null;
        FactWords? when = run.Count == 0
            ? dry
            : run[0].At.AddHours(-1) <= sky.Now
                ? held ? new FactWords(Say(falls ? WeatherFacts_Say_DryFrom : WeatherFacts_Say_Until, sky, ("time", sky.Hour(last)))) : null
                : !held ? new FactWords(Say(WeatherFacts_Say_From, sky, ("time", sky.Hour(run[0].At.AddHours(-1)))))
                : new FactWords(Say(WeatherFacts_Say_FromTo, sky, ("from", sky.Hour(run[0].At.AddHours(-1))), ("to", sky.Hour(last))));
        return card with
        {
            Level = wet && most is { } heaviest ? FactLevels.Rain(locale, (RainIntensity)Math.Max((int)RainRules.Intensity(heaviest / 4), (int)RainIntensity.Light)) : null,
            Context = Pieces(when, falls ? amount.Length > 0 ? new FactWords(Say(WeatherFacts_Say_Today, sky, ("value", amount))) : null : fallen),
            Rows =
            [
                .. run.Count > 0 && dry is { } after ? Row(WeatherFacts_Say_AfterThat.Text(locale), [.. after.Ways.Select(Capital)]) : [],
                .. card.Rows,
            ],
            Graph = Chances(sky),
        };
    }

    private static FactCard? Pressure(WeatherFactSky sky)
    {
        if (sky.Reading.Pressure is not { } now || WeatherReport.Pressure(now) is FactCard.None)
        {
            return null;
        }

        var locale = sky.Locale;
        var ahead = sky.Ahead(h => h.Pressure);
        double? later = ahead.Where(h => h.At <= sky.Now.AddHours(3)).Select(h => (double?)h.Value).LastOrDefault() is { } value && double.IsFinite(value) && ahead[^1].At >= sky.Now.AddHours(2) ? value : null;
        var change = later is { } then ? Whole(then) - Whole(now) : (double?)null;
        var arrow = change is not { } by ? null : by <= -1 ? "↓" : by >= 1 ? "↑" : "=";
        var next = change is { } moves && moves != 0 && HourCourse.Next(now, ahead, Weight) is { } turn && turn.Rises == moves > 0 ? turn : (HourTurn?)null;
        var level = change is { } moved ? Inside(locale, FactLevels.Pressure(locale, moved).Word!) : null;
        var whole = Whole(now).ToString(CultureInfo.InvariantCulture);
        var tomorrow = sky.Tomorrow(h => h.Pressure);
        return Card(sky, WeatherFactKind.Pressure, FactFigure.Read(WeatherReport.Pressure(now))) with
        {
            ShortFigures = arrow is null ? [] : [FactFigure.Of(whole, " " + arrow)],
            Dot = arrow is null ? null : FactFigure.Of(arrow),

            // Four digits stand in no box of 20: cut they are another pressure.
            Glyph = arrow is null ? Glyphs.Gauge : null,
            Note = next is { Turns: true } end
                ? (FactWords)Say(end.Rises ? WeatherFacts_Say_High : WeatherFacts_Say_Low, sky, ("value", Number(end.To.Value)))
                : level is null ? null : new FactWords(Capital(level)),
            Context = Pieces(
                level is null ? new FactWords(Say(WeatherFacts_Say_NormalIs, sky, ("pressure", Number(Normal))))
                : next is { Turns: true } way
                    ? new FactWords(
                        Say(way.Rises ? WeatherFacts_Say_RisingThen : WeatherFacts_Say_FallingThen, sky, ("time", sky.Hour(way.To.At))),
                        Say(way.Rises ? WeatherFacts_Say_RisingUntil : WeatherFacts_Say_FallingUntil, sky, ("time", sky.Hour(way.To.At))),
                        level)
                    : new FactWords(level)),
            Rows =
            [
                .. change is { } step && step != 0
                    ? Row(WeatherFacts_Say_InThreeHours.Text(locale), [(step > 0 ? "+" : "−") + Number(Math.Abs(step)) + " hPa"])
                    : [],
                .. tomorrow.Count > 0 ? TomorrowWeight(sky, tomorrow) : [],
            ],
            Graph = Graph(sky, now, h => h.Pressure, (1000, 1020, 10), Number, floats: true, low: next is not { Rises: true }, high: next is { Rises: true },
                limit: new FactLimit(Normal, Say(WeatherFacts_Say_Normal, sky, ("pressure", Number(Normal))))),
        };
    }

    private static FactCard? Uv(WeatherFactSky sky)
    {
        var index = sky.Day > 0 ? sky.Shown?.UvMax : sky.Reading.UvIndex ?? sky.On(0)?.UvMax;
        if (index is not { } now || WeatherReport.Uv(now) is FactCard.None)
        {
            return null;
        }

        var locale = sky.Locale;
        var level = FactLevels.Uv(locale, now);
        var card = Card(sky, WeatherFactKind.Uv, FactFigure.Of(Number(now)) with { Held = [FactFigure.Of("88")] }) with
        {
            Dot = FactFigure.Of(Number(now)),
            Level = level,
            Says = level.Said,
            SmallPicture = FactSegments.Uv(locale, now),
            Rows = DaysAfter(sky, sky.Day, DayUv),
        };
        if (sky.Day > 0)
        {
            return card with { Context = Pieces(Whole(now) >= Shade ? WeatherFacts_Say_ShadeNoon.Text(locale) : Whole(now) >= Cream ? WeatherFacts_Say_Cream.Text(locale) : NoCream(locale)) };
        }

        // The day's highest is known only from hours that hold the day.
        var all = sky.Ahead(h => h.Uv);
        List<HourValue> hours = all.Count > 0 && DateOnly.FromDateTime(all[^1].At.DateTime) > sky.Today ? [.. all.Where(h => DateOnly.FromDateTime(h.At.DateTime) == sky.Today)] : [];
        var top = HourCourse.Highest(hours) is { } most && Whole(most.Value) > Whole(now) ? most : (HourValue?)null;
        FactWords? peak = top is { } high ? new FactWords(UpAt(sky, Number(high.Value), high.At), ValueAt(sky, Number(high.Value), high.At))
            : hours.Count == 0 && sky.On(0)?.UvMax is { } max && Whole(max) > Whole(now) ? new FactWords(Say(WeatherFacts_Say_UpToToday, sky, ("value", Number(max))))
            : null;
        return card with
        {
            Says = FactLevels.With(level.Said!, peak),
            Context = Pieces(Dark(sky, now) ?? Care(sky, now, hours), peak),
            Rows =
            [
                .. top is { } at ? Row(WeatherFacts_Say_HighestToday.Text(locale), [ValueAt(sky, Number(at.Value), at.At)], WeatherFacts_Say_Highest.Text(locale)) : [],
                .. card.Rows,
            ],
            Graph = Graph(sky, now, h => h.Uv, (0, 8, 4), Number, limit: new FactLimit(Cream, FactLevels.UvWords(locale)[(int)UvLevel.Moderate], Warns: true)),
        };
    }

    private static FactCard? Clouds(WeatherFactSky sky)
    {
        if (sky.Reading.CloudCover is not { } now || !double.IsFinite(now))
        {
            return null;
        }

        var share = WeatherReport.Cover(sky.Locale, now);
        return Card(sky, WeatherFactKind.CloudCover, FactFigure.Read(share)) with
        {
            Dot = Bare(share),
            Context = Pieces(CloudsUntil(sky)),
            Rows =
            [
                .. sky.Days.Skip(1).Where(d => d.Code is not null).Take(Shown).Select(d => new FactLine(
                    new FactRow(WeatherWords.Day(sky.Locale, d.Day, sky.Days[0].Day), Ways([WeatherReport.Describe(sky.Locale, d.Code), WeatherWords.Brief(sky.Locale, d.Code)]))
                    {
                        Shorter = [WeatherWords.Day(sky.Locale, d.Day, sky.Days[0].Day, NameWidth.Short)],
                    })
                {
                    Keeps = true,
                    Held = WeatherFactHeld.Sky(sky.Locale),
                    HeldNames = DayRoom(sky, d.Day),
                    Lead = new FactGlyphLead(WeatherGlyph.Of(WeatherReport.Look(d.Code))),
                }),
            ],
        };
    }

    /// <summary>[S-22372] Today's is the shared card of the sun's moments; a day ahead is that day's time and the days after it.</summary>
    private static FactCard? Sun(WeatherFactKind fact, WeatherFactSky sky)
    {
        var rises = fact == WeatherFactKind.Sunrise;
        TimeOnly? Of(ForecastDay day) => rises ? day.Sunrise : day.Sunset;
        if (sky.Day == 0 && sky.Spot is { } spot)
        {
            return SunCards.Of(rises ? SunMoment.Sunrise : SunMoment.Sunset, WeatherSun.Days(sky, spot.Latitude, spot.Longitude), Names(fact, sky.Locale), Tags(fact, sky.Locale));
        }

        return sky.Shown is { } day && Of(day) is { } at
            ? new FactCard(FactClass.Moment, sky.Day > 0 ? DayNames(sky, Names(fact, sky.Locale)) : Names(fact, sky.Locale), [FactFigure.Read(LocaleFormat.Time(sky.Locale, at)) with { Held = [FactFigure.Read(WeatherFactHeld.Time(sky.Locale))] }])
            {
                Tags = Tags(fact, sky.Locale),
                Rows = DaysAfter(sky, sky.Day, (_, d) => Of(d) is { } then ? [FactValue.Figure(sky.Time(then))] : []),
            }
            : null;
    }

    // ---- what a sentence says ----------------------------------------------------------------------------------

    /// <summary>[S-22362] The dew point by Magnus' formula (over water, -45 to 60 °C) in the reading's scale; null without both of its facts.</summary>
    internal static double? DewPoint(WeatherFactSky sky)
    {
        if (sky.Reading is not { Temperature: { } air, Humidity: > 0 and <= 100 and { } humidity } || !double.IsFinite(air))
        {
            return null;
        }

        const double A = 17.62, B = 243.12;
        var celsius = sky.Unit == TemperatureUnit.Fahrenheit ? (air - 32) * 5 / 9 : air;
        var g = Math.Log(humidity / 100) + (A * celsius / (B + celsius));
        return sky.Degrees(B * g / (A - g));
    }

    /// <summary>Where a figure goes next: "up to 13° at 3 PM", "down to 5° by 6 AM", and at which hour it is there. Nothing where the hours end before it turns.</summary>
    private static (FactWords? Words, DateTimeOffset? To) Move(WeatherFactSky sky, double now, Func<WeatherHour, double?> value, double least, Func<double, string> write, bool by = false)
    {
        // It is said only for the next day and night: a figure farther off is a row's.
        if (HourCourse.Next(now, sky.Ahead(value), least) is not { Turns: true } turn || turn.To.At - sky.Now > TimeSpan.FromDays(1))
        {
            return (null, null);
        }

        var said = write(turn.To.Value);
        var at = turn.To.At;
        return (turn.Rises && !by
            ? new FactWords(UpAt(sky, said, at), ValueAt(sky, said, at), UpTo(sky, said))
            : new FactWords(turn.Rises ? Say(WeatherFacts_Say_UpBy, sky, ("value", said), ("time", sky.Hour(at, near: true))) : DownBy(sky, said, at), ValueBy(sky, said, at), turn.Rises ? UpTo(sky, said) : DownTo(sky, said)), at);
    }

    /// <summary>"Tomorrow 1° colder, 12° 5°"; the difference is between the two highs as they are written.</summary>
    private static FactWords? Tomorrow(WeatherFactSky sky, double high)
    {
        if (sky.On(1) is not { High: { } next, Low: { } low } day)
        {
            return null;
        }

        var pair = WeatherReport.Degrees(next) + " " + WeatherReport.Degrees(low);
        var by = Whole(next) - Whole(high);
        var word = by < 0 ? WeatherFacts_Say_TomorrowColder : by > 0 ? WeatherFacts_Say_TomorrowWarmer : WeatherFacts_Say_TomorrowSame;
        return new FactWords(
            Say(word, sky, ("degrees", WeatherReport.Degrees(Math.Abs(by))), ("pair", pair)),
            Say(WeatherFacts_Say_TomorrowPair, sky, ("pair", pair)),
            WeatherWords.Day(sky.Locale, day.Day, sky.Days[0].Day, NameWidth.Short) + " " + pair);
    }

    /// <summary>"2° colder than the air", as both are written.</summary>
    private static FactWords? Apart(WeatherFactSky sky, double feels)
        => sky.Reading.Temperature is { } air && Whole(feels) - Whole(air) is var by && by != 0
            ? (FactWords)Say(by < 0 ? WeatherFacts_Say_ColderThanAir : WeatherFacts_Say_WarmerThanAir, sky, ("degrees", WeatherReport.Degrees(Math.Abs(by))))
            : null;

    /// <summary>The wind the gusts blow over: how many times it, from nearly twice on.</summary>
    private static FactWords? Against(WeatherFactSky sky, double gusts, double? wind)
    {
        if (wind is not { } speed || WeatherReport.Wind(speed) is FactCard.None)
        {
            return null;
        }

        var said = WeatherReport.Wind(speed);
        var times = Whole(speed) > 0 ? gusts / speed : 0;
        return times switch
        {
            >= 3.5 or < 1.8 => new FactWords(Inside(sky.Locale, Say(WeatherFacts_Say_WindOf, sky, ("speed", said))), Inside(sky.Locale, Say(WeatherFacts_Say_WindOf, sky, ("speed", Number(speed))))),
            >= 2.7 => new FactWords(Say(WeatherFacts_Say_ThriceOf, sky, ("speed", said)), WeatherFacts_Say_Thrice.Text(sky.Locale)),
            _ => new FactWords(Say(WeatherFacts_Say_TwiceOf, sky, ("speed", said)), WeatherFacts_Say_Twice.Text(sky.Locale)),
        };
    }

    private static FactWords Direction(WeatherFactSky sky, string from)
    {
        var point = sky.Wide == WeatherWide.None ? Point(sky.Locale, from)
            : HeldTime.Widest(Enumerable.Range(0, 8).Select(i => Point(sky.Locale, WeatherReport.Compass(sky.Locale, i * 45))));
        return new FactWords(Say(WeatherFacts_Say_FromPoint, sky, ("direction", point)), point, Letters(sky, from));
    }

    /// <summary>A direction's letters on the rose, or the widest of the eight.</summary>
    private static string Letters(WeatherFactSky sky, string from)
        => sky.Wide == WeatherWide.None ? from : HeldTime.Widest(Enumerable.Range(0, 8).Select(i => WeatherReport.Compass(sky.Locale, i * 45)));

    /// <summary>[S-22364] A direction's whole word by its letters on the rose, for a sentence.</summary>
    private static string Point(Locale locale, string compass)
    {
        WeatherFactsStr[] names =
        [
            WeatherFacts_Say_Point_N, WeatherFacts_Say_Point_Ne, WeatherFacts_Say_Point_E, WeatherFacts_Say_Point_Se,
            WeatherFacts_Say_Point_S, WeatherFacts_Say_Point_Sw, WeatherFacts_Say_Point_W, WeatherFacts_Say_Point_Nw,
        ];
        for (var i = 0; i < names.Length; i++)
        {
            if (WeatherReport.Compass(locale, i * 45) == compass)
            {
                return names[i].Text(locale);
            }
        }

        return compass;
    }

    /// <summary>Until when it stays dry after <paramref name="from"/>: an hour of the next day, else a day; null: what is held does not say.</summary>
    private static FactWords? DryUntil(WeatherFactSky sky, IReadOnlyList<WeatherHour> hours, DateTimeOffset from)
    {
        var next = hours.FirstOrDefault(h => h.At > from && WeatherWords.IsWet(h));
        if (next is not null)
        {
            var start = next.At.AddHours(-1);
            return Until(sky.Hour(start), start - sky.Now > TimeSpan.FromDays(1) ? sky.Weekday(sky.At(start).DayOfWeek, NameWidth.Short) : null);
        }

        // The days speak from where the hours end; a day the hours hold a part of is not judged by its sum.
        var after = hours.Count > 0 ? DateOnly.FromDateTime(hours[^1].At.DateTime) : sky.Today;
        var days = sky.Days.Where(d => d.Day > sky.Today && d.Day >= after).ToList();
        if (days.FirstOrDefault(WeatherWords.IsWet) is { } wet)
        {
            return Until(sky.Weekday(wet.Day.DayOfWeek, NameWidth.Wide), sky.Weekday(wet.Day.DayOfWeek, NameWidth.Short));
        }

        return days.Count >= 6 ? new FactWords(WeatherFacts_Say_DryWeek.Text(sky.Locale)) : null;

        FactWords Until(string when, string? brief)
            => new(Say(WeatherFacts_Say_DryUntil, sky, ("time", when)), brief is null ? string.Empty : Say(WeatherFacts_Say_DryUntil, sky, ("time", brief)), WeatherFacts_Say_Dry.Text(sky.Locale));
    }

    private static FactWords? Dark(WeatherFactSky sky, double index)
        => Whole(index) == 0 && sky.Hours?.Daylight is { Count: > 0 } days && !days.Any(d => d.Rise <= sky.Now && sky.Now < d.Set)
            && days.Where(d => d.Rise > sky.Now).Select(d => (DateTimeOffset?)d.Rise).FirstOrDefault() is { } rise
            ? (FactWords)Say(WeatherFacts_Say_NoSun, sky, ("time", sky.Time(TimeOnly.FromDateTime(sky.At(rise)))))
            : null;

    private static FactWords NoCream(Locale locale) => new(WeatherFacts_Say_NoProtection.Text(locale), WeatherFacts_Say_NoProtectionShort.Text(locale));

    /// <summary>[S-22369] What to do about it: shade or cream until the index is under its level again, cream from the hour it reaches it, or nothing.</summary>
    private static FactWords Care(WeatherFactSky sky, double index, IReadOnlyList<HourValue> hours)
    {
        var now = Whole(index);
        FactWords Timed(WeatherFactsStr until, WeatherFactsStr plain, double level)
            => HourCourse.When(hours, v => Whole(v) < level) is { } end ? new FactWords(Say(until, sky, ("time", sky.Hour(end, near: true))), plain.Text(sky.Locale)) : new FactWords(plain.Text(sky.Locale));
        return now >= Shade ? Timed(WeatherFacts_Say_ShadeUntil, WeatherFacts_Say_Shade, Shade)
            : now >= Cream ? Timed(WeatherFacts_Say_CreamUntil, WeatherFacts_Say_Cream, Cream)
            : HourCourse.When(hours, v => Whole(v) >= Cream) is { } start ? new FactWords(Say(WeatherFacts_Say_CreamFrom, sky, ("time", sky.Hour(start, near: true))))
            : NoCream(sky.Locale);
    }

    /// <summary>[S-22370] The sky's clouds until the first day with others: rain, snow and thunder come from a closed sky.</summary>
    private static FactWords? CloudsUntil(WeatherFactSky sky)
    {
        static int? Cloud(int? code) => WeatherReport.Look(code) switch
        {
            WeatherLook.Unknown => null,
            WeatherLook.Clear or WeatherLook.PartlyCloudy or WeatherLook.Fog => code,
            _ => 3,
        };

        var locale = sky.Locale;
        if (Cloud(sky.Reading.Code) is not { } now)
        {
            return null;
        }

        var said = Inside(locale, WeatherReport.Describe(locale, now));
        var look = WeatherReport.Look(now);
        var days = sky.Days.Skip(1).ToList();
        var other = days.FirstOrDefault(d => Cloud(d.Code) is { } code && WeatherReport.Look(code) != look);
        if (other is not null)
        {
            var day = sky.Wide == WeatherWide.Weekday ? sky.Weekday(other.Day.DayOfWeek, NameWidth.Wide) : WeatherWords.Day(locale, other.Day, sky.Days[0].Day);
            var when = other == days[0] ? Inside(locale, day) : day;
            return new FactWords(
                Say(WeatherFacts_Say_SkyUntilThen, sky, ("sky", said), ("day", when), ("next", Inside(locale, WeatherReport.Describe(locale, Cloud(other.Code))))),
                Say(WeatherFacts_Say_SkyUntil, sky, ("sky", said), ("day", when)),
                said);
        }

        return days.Count >= 6 && days.All(d => d.Code is not null)
            ? new FactWords(Say(WeatherFacts_Say_SkyWeek, sky, ("sky", said)), said)
            : new FactWords(said);
    }

    // ---- rows ---------------------------------------------------------------------------------------------------

    /// <summary>[S-22361] At most a week of days; the card shows as many as it has room for, none left out for words the sentence has.</summary>
    private const int Shown = 6;

    private static IReadOnlyList<FactLine> DaysAfter(WeatherFactSky sky, int day, Func<WeatherFactSky, ForecastDay, IReadOnlyList<FactValue>> values)
        => [.. sky.Days.Skip(day + 1).Take(Shown).Select(d => (Day: d, Values: values(sky, d))).Where(d => d.Values.Count > 0).Select(d => new FactLine(
            new FactRow(WeatherWords.Day(sky.Locale, d.Day.Day, sky.Days[0].Day), d.Values) { Shorter = [WeatherWords.Day(sky.Locale, d.Day.Day, sky.Days[0].Day, NameWidth.Short)] }) { Keeps = true, HeldNames = DayRoom(sky, d.Day.Day) })];

    private static IReadOnlyList<FactValue> DayWords(WeatherFactSky sky, ForecastDay day)
        => day is not { High: not null, Low: not null } ? []
            : [.. new[] { WeatherReport.Describe(sky.Locale, day.Code), WeatherWords.Brief(sky.Locale, day.Code), string.Empty }.Distinct().Select(w => WeatherWords.HighLowFact(day, w))];

    private static IReadOnlyList<FactValue> UpToWind(WeatherFactSky sky, ForecastDay day)
        => day.WindMax is { } most ? Ways([Capital(UpTo(sky, WeatherReport.Wind(most))), WeatherReport.Wind(most)]) : [];

    private static IReadOnlyList<FactValue> DayRain(WeatherFactSky sky, ForecastDay day)
        => WeatherReport.Precipitation(sky.Locale, day.Precipitation).Length > 0 || day.PrecipitationChance is null
            ? Ways([.. WeatherWords.AmountChance(sky.Locale, day.Precipitation, day.PrecipitationChance).Where(w => w != FactCard.None)])
            : Ways([WeatherReport.Chance(sky.Locale, day.PrecipitationChance)]);

    private static IReadOnlyList<FactValue> DayUv(WeatherFactSky sky, ForecastDay day)
        => day.UvMax is { } most
            ? Ways([Say(WeatherFacts_Say_LevelUpTo, sky, ("level", FactLevels.Uv(sky.Locale, most).Word!), ("value", Number(most))), Capital(UpTo(sky, Number(most)))])
            : [];

    /// <summary>[S-22363] The days as stretches of the week's coldest to its warmest.</summary>
    private static IReadOnlyList<FactLine> Week(WeatherFactSky sky, int day)
    {
        var days = sky.Days.Skip(day + 1).Take(Shown).Where(d => d is { High: not null, Low: not null }).ToList();
        if (days.Count == 0)
        {
            return [];
        }

        var (coldest, warmest) = (days.Min(d => d.Low!.Value), days.Max(d => d.High!.Value));
        return
        [
            .. days.Select(d =>
            {
                var (from, to) = WeatherReport.RangeBar(d.Low!.Value, d.High!.Value, coldest, warmest);
                return new FactLine(new FactRow(WeatherWords.Day(sky.Locale, d.Day, sky.Days[0].Day), WeatherWords.HighLowFact(d))
                {
                    Shorter = [WeatherWords.Day(sky.Locale, d.Day, sky.Days[0].Day, NameWidth.Short)],
                })
                {
                    HeldNames = DayRoom(sky, d.Day),
                    Range = new FactRange(WeatherReport.Degrees(d.Low), WeatherReport.Degrees(d.High), from, to)
                    {
                        Said = d.Code is null ? null : WeatherWords.Brief(sky.Locale, d.Code),
                        Chance = d.PrecipitationChance >= WeatherWords.WetDayChance ? WeatherReport.Chance(sky.Locale, d.PrecipitationChance) : null,
                    },
                };
            }),
        ];
    }

    /// <summary>The coming night's lowest or highest; nothing where the sentence names that hour already.</summary>
    private static FactLine[] Night(WeatherFactSky sky, double now, Func<WeatherHour, double?> value, bool low, DateTimeOffset? said, Func<double, string> write)
    {
        var night = sky.Night(value);
        if ((low ? HourCourse.Lowest(night) : HourCourse.Highest(night)) is not { } end || end.At == said)
        {
            return [];
        }

        var figure = write(end.Value);
        var moves = low ? Whole(end.Value) < Whole(now) : Whole(end.Value) > Whole(now);
        var way = low ? Say(WeatherFacts_Say_DownAt, sky, ("value", figure), ("time", sky.Hour(end.At))) : UpAt(sky, figure, end.At);
        return Row(WeatherFacts_Say_Tonight.Text(sky.Locale), moves ? [Capital(way), ValueAt(sky, figure, end.At)] : [ValueAt(sky, figure, end.At)]);
    }

    /// <summary>The strongest hour of the next day and night, or past it when it is calmest.</summary>
    private static IReadOnlyList<FactLine> Strongest(WeatherFactSky sky, double now, Func<WeatherHour, double?> value)
    {
        var soon = sky.Soon(value);
        if (HourCourse.Highest(soon) is { } top && Whole(top.Value) > Whole(now))
        {
            return Row(WeatherFacts_Say_Strongest.Text(sky.Locale), [ValueAt(sky, WeatherReport.Wind(top.Value), top.At), ValueAt(sky, Number(top.Value), top.At)]);
        }

        return HourCourse.Lowest(soon) is { } foot && Whole(foot.Value) < Whole(now)
            ? Row(WeatherFacts_Say_Calmer.Text(sky.Locale), [ValueBy(sky, WeatherReport.Wind(foot.Value), foot.At), ValueBy(sky, Number(foot.Value), foot.At)])
            : [];
    }

    /// <summary>[S-22364] The first hour within twelve from which the wind comes from another of the eight points, for two hours at least.</summary>
    private static FactLine[] Turning(WeatherFactSky sky, string from)
    {
        if (from.Length == 0)
        {
            return [];
        }

        var hours = sky.Clocked.Where(h => h.At > sky.Now && (h.At - sky.Now).TotalHours <= Half + 1).ToList();
        for (var i = 0; i + 1 < hours.Count; i++)
        {
            var to = WeatherReport.Compass(sky.Locale, hours[i].WindDirection);
            if (to.Length > 0 && to != from && to == WeatherReport.Compass(sky.Locale, hours[i + 1].WindDirection))
            {
                return Row(WeatherFacts_Say_Turning.Text(sky.Locale), [ValueBy(sky, Capital(Point(sky.Locale, to)), hours[i].At), ValueBy(sky, Letters(sky, to), hours[i].At)]);
            }
        }

        return [];
    }

    /// <summary>Where the pressure stands as tomorrow ends.</summary>
    private static FactLine[] TomorrowWeight(WeatherFactSky sky, IReadOnlyList<HourValue> hours)
    {
        var end = WeatherReport.Pressure(hours[^1].Value);
        var by = Whole(hours[^1].Value) - Whole(hours[0].Value);
        var way = by > 0 ? WeatherFacts_Say_RisingTo : by < 0 ? WeatherFacts_Say_FallingTo : WeatherFacts_Say_SteadyAt;
        return Row(Strings.Get(sky.Locale, Str.Common_Tomorrow), [Say(way, sky, ("pressure", end)), end]);
    }

    private static FactLine[] Row(string name, IReadOnlyList<string> values, params string[] shorter)
        => values.Count == 0 ? [] : [new FactLine(new FactRow(name, Ways(values)) { Shorter = shorter })];

    private static IReadOnlyList<string> Reads(string value) => value is FactCard.None or "" ? [] : [value];

    /// <summary>A value's wordings; one that only begins like a figure ("20 km/h at 3 PM") is all read.</summary>
    private static IReadOnlyList<FactValue> Ways(IReadOnlyList<string> values) => [.. values.Distinct().Select(FactValue.Plain)];

    // ---- the graph ------------------------------------------------------------------------------------------------

    /// <summary>The temperatures' scale: 0 to 20 °C, 30 to 70 °F, widened by its step.</summary>
    private static (double Low, double High, double Step) Range(TemperatureUnit unit) => unit == TemperatureUnit.Fahrenheit ? (30, 70, 20) : (0, 20, 10);

    /// <summary>[S-22371] The hours ahead on the fact's own scale, now the figure on the card; null: fewer than two hours are held.</summary>
    private static FactCourse? Graph(
        WeatherFactSky sky,
        double now,
        Func<WeatherHour, double?> value,
        (double Low, double High, double Step) scale,
        Func<double, string> write,
        (Func<WeatherHour, double?> Value, double? Now)? partner = null,
        (Func<string, string> Own, Func<string, string> Other)? labels = null,
        bool under = false,
        bool high = true,
        bool low = false,
        FactLimit? limit = null,
        bool floats = false,
        bool share = false)
    {
        return Course(sky.Span);

        FactCourse? Course(int span)
        {
            var hours = sky.Clocked;
            var (read, words) = FactHours.Of(sky.Locale, hours, h => h.At, value, sky.Now, span);
            if (read.Count < 3)
            {
                return null;
            }

            var values = Told(read, now);
            IReadOnlyList<double> other = partner is { } second ? Told(FactHours.Of(sky.Locale, hours, h => h.At, second.Value, sky.Now, span).Values, second.Now) : [];
            var (floor, top) = FactCourse.Scale(values.Concat(other), scale.Low, scale.High, scale.Step);
            var peaks = new List<FactPeak>();
            if (high)
            {
                Mark(values, highest: true, under, false, labels?.Own);
            }

            if (low)
            {
                Mark(values, highest: false, true, false, labels?.Own);
            }

            if (other.Count > 0)
            {
                Mark(other, highest: true, !under, true, labels?.Other);
            }

            return new FactCourse(values, floor, top) { Now = AnswerSay.Now(sky.Locale), Hours = words, Peaks = peaks, Partner = other, Limit = limit, Floats = floats, Share = share };

            void Mark(IReadOnlyList<double> line, bool highest, bool below, bool dashed, Func<string, string>? label)
            {
                var ahead = line.Select((v, i) => (Value: v, At: i)).Skip(1).Where(p => double.IsFinite(p.Value)).ToList();
                if (ahead.Count == 0)
                {
                    return;
                }

                var end = highest ? ahead.MaxBy(p => p.Value) : ahead.MinBy(p => p.Value);

                // Where it is highest now, the figure says it; the partner's now is not on the card.
                if (end.At > 1 || dashed)
                {
                    peaks.Add(new FactPeak(end.At, label is null ? write(end.Value) : label(write(end.Value)), below, dashed));
                }
            }
        }

        // The dot at now is the figure on the card, not the hour's forecast; an old figure is not now's.
        IReadOnlyList<double> Told(IReadOnlyList<double> values, double? reading)
            => sky.Stale is null && reading is { } known && double.IsFinite(known) && values.Count > 1 ? [values[0], known, .. values.Skip(2)] : values;
    }

    /// <summary>[S-22367] The chance of rain an hour, each bar at the hour it is for (the service stamps its end); null: fewer than two are held.</summary>
    private static FactCourse? Chances(WeatherFactSky sky)
    {
        return Course(sky.Span);

        FactCourse? Course(int span)
        {
            var (values, words) = FactHours.Of(sky.Locale, sky.Clocked, h => h.At.AddHours(-1), h => h.PrecipitationChance, sky.Now, span);
            if (values.Count < 3 || !values.Any(double.IsFinite))
            {
                return null;
            }

            var top = values.Select((v, i) => (Value: v, At: i)).Skip(1).SkipLast(1).Where(p => double.IsFinite(p.Value)).DefaultIfEmpty().MaxBy(p => p.Value);
            return new FactCourse(values, 0, 100)
            {
                Now = AnswerSay.Now(sky.Locale),
                Hours = words,
                Likely = WeatherWords.WetHourChance,
                Share = true,
                Peaks = top.At > 0 ? [new FactPeak(top.At, WeatherReport.Chance(sky.Locale, top.Value))] : [],
            };
        }
    }

    // ---- words and figures ------------------------------------------------------------------------------------------

    private static FactCard Card(WeatherFactSky sky, WeatherFactKind fact, FactFigure figure)
    {
        if (sky.Day == 0)
        {
            return new FactCard(FactClass.Live, Names(fact, sky.Locale), [figure]) { Tags = Tags(fact, sky.Locale) };
        }

        // The high and low's tag is the day itself: a name too, for a tag has the room of the name it is.
        var brief = WeatherWords.Day(sky.Locale, sky.Shown!.Day, sky.Days[0].Day, NameWidth.Short);
        var names = DayNames(sky, Names(fact, sky.Locale));
        return fact == WeatherFactKind.Today
            ? new FactCard(FactClass.Live, [.. names.Append(brief).Distinct()], [figure]) { Tags = [brief] }
            : new FactCard(FactClass.Live, names, [figure]) { Tags = Tags(fact, sky.Locale) };
    }

    /// <summary>[S-15560] A day ahead is in the name: "High and low, Friday", "High and low, Fri", then the day alone.</summary>
    private static IReadOnlyList<string> DayNames(WeatherFactSky sky, IReadOnlyList<string> names)
    {
        string Day(NameWidth width) => WeatherWords.Day(sky.Locale, sky.Shown!.Day, sky.Days[0].Day, width);
        string Of(string name, NameWidth width) => Say(WeatherFacts_Say_NameDay, sky, ("name", name), ("day", Day(width)));
        return [.. names.Select(n => Of(n, NameWidth.Wide)).Concat(names.Select(n => Of(n, NameWidth.Short))).Append(Day(NameWidth.Wide)).Distinct()];
    }

    private static string Name(WeatherFactSky sky, WeatherFactKind fact) => WeatherFactKinds.Of(fact).Name.Text(sky.Locale);

    private static FactFigure Heat(double value, TemperatureUnit unit)
    {
        var (number, symbol) = WeatherReport.TemperatureParts(value, unit);
        return FactFigure.Of(number, " " + symbol);
    }

    /// <summary>The number of a reading alone; the whole where its number does not come first ("%84").</summary>
    private static FactFigure Bare(string text) => FactFigure.Read(text) is { Parts: [{ Unit.Length: > 0 } only] } ? FactFigure.Of(only.Number) : FactFigure.Of(text);

    private static FactWords? Sky(Locale locale, int? code)
        => code is null ? null : new FactWords([.. new[] { WeatherReport.Describe(locale, code), WeatherWords.Brief(locale, code) }.Distinct().Select(w => Inside(locale, w))]);

    private static IReadOnlyList<FactWords> Pieces(params ReadOnlySpan<FactWords?> pieces)
    {
        var said = new List<FactWords>();
        foreach (var piece in pieces)
        {
            if (piece is { Ways.Count: > 0 })
            {
                said.Add(piece);
            }
        }

        return said;
    }

    private static string UpAt(WeatherFactSky sky, string value, DateTimeOffset at) => Say(WeatherFacts_Say_UpAt, sky, ("value", value), ("time", sky.Hour(at, near: true)));

    private static string ValueAt(WeatherFactSky sky, string value, DateTimeOffset at) => Say(WeatherFacts_Say_ValueAt, sky, ("value", value), ("time", sky.Hour(at, near: true)));

    private static string DownBy(WeatherFactSky sky, string value, DateTimeOffset at) => Say(WeatherFacts_Say_DownBy, sky, ("value", value), ("time", sky.Hour(at, near: true)));

    private static string ValueBy(WeatherFactSky sky, string value, DateTimeOffset at) => Say(WeatherFacts_Say_ValueBy, sky, ("value", value), ("time", sky.Hour(at, near: true)));

    private static string UpTo(WeatherFactSky sky, string value) => Say(WeatherFacts_Say_UpTo, sky, ("value", value));

    private static string DownTo(WeatherFactSky sky, string value) => Say(WeatherFacts_Say_DownTo, sky, ("value", value));

    private static string Say(WeatherFactsStr words, WeatherFactSky sky, params ReadOnlySpan<StringArg> args) => words.Format(sky.Locale, args);

    private static string Inside(Locale locale, string said) => WeatherWords.Inside(locale, said);

    /// <summary>A phrase that begins a line.</summary>
    private static string Capital(string said)
        => said.Length > 0 && char.IsLower(said[0]) ? char.ToUpper(said[0], CultureInfo.CurrentCulture) + said[1..] : said;

    private static string Degrees(double value) => WeatherReport.Degrees(value);

    private static double Whole(double value) => Math.Round(value, MidpointRounding.AwayFromZero) + 0.0;

    private static string Number(double value) => Whole(value).ToString("F0", CultureInfo.InvariantCulture);
}
