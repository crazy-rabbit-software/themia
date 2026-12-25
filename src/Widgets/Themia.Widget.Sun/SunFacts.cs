using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.Sun;

/// <summary>[S-21251] [S-21252] The sun as the meters' facts: the next sunset or sunrise in the title bar, how much of the day or the night is over under it. Pure.</summary>
public static class SunFacts
{
    /// <summary>What the title bar calls the card: the event ahead; where nothing rises or sets, the sun.</summary>
    public static IReadOnlyList<string> Titles(Locale locale, SunEventKind? next) => next switch
    {
        SunEventKind.Sunset => [Strings.Get(locale, Str.WidgetUi_Sunset), SunStr.Sun_Short_Set.Text(locale)],
        SunEventKind.Sunrise => [Strings.Get(locale, Str.WidgetUi_Sunrise), SunStr.Sun_Short_Rise.Text(locale)],
        _ => [SunStr.WidgetsC_Sun_Label.Text(locale)],
    };

    /// <summary>The time with its "PM" as the unit it is, as every single time has it.</summary>
    private static MeterWord Clock(string time) => FactFigure.Read(time).Parts is [var only] ? new(only.Number, only.Unit) : new(time);

    public static MeterFacts Of(Locale locale, SunSky sky, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(sky);
        ArgumentNullException.ThrowIfNull(zone);
        var titles = Titles(locale, sky.Next?.Kind);
        if (sky.Next is not { } next)
        {
            // [S-21254] All of the day light, or none of it.
            var state = (sky.Light ? SunStr.Sun_LightAllDay : SunStr.Sun_DarkAllDay).Text(locale);
            var back = sky.Return is { } end
                ? (sky.Light ? SunStr.Sun_NextSunset : SunStr.Sun_NextSunrise).Format(locale, ("date", LocaleFormat.Date(locale, DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(end.At, zone).DateTime), DateStyle.MonthDay)))
                : string.Empty;
            return new MeterFacts(titles[0], new MeterWord(state, Least: (sky.Light ? SunStr.Sun_Light : SunStr.Sun_Dark).Text(locale)))
            {
                Picture = new MeterLevel(sky.Light ? 1 : 0, [], ColourRole.Sun, Arched: true),
                Tooltip = back.Length > 0 ? $"{state}\n{back}" : state,
            };
        }

        var time = LocaleFormat.Time(locale, TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(next.At, zone).DateTime));
        var left = Strings.Format(locale, Str.Facts_In, ("duration", Formatting.Duration(locale, next.At - sky.Now)));

        // The day, or the night, from its start to its end.
        var start = sky.Light ? sky.Pass?.From : sky.LastSet;
        var over = start is { } from ? Math.Clamp((sky.Now - from) / (next.At - from), 0, 1) : 0;
        return new MeterFacts(titles[0], Clock(time) with { Held = Clock(HeldTime.Clock(locale)).Value })
        {
            ShortTitles = [.. titles.Skip(1)],
            Detail = new MeterWord(left, Held: Strings.Format(locale, Str.Facts_In, ("duration", HeldTime.Length(locale, TimeSpan.FromDays(1))))),
            Picture = new MeterLevel(over, [], sky.Light ? ColourRole.Sun : ColourRole.Moon, Arched: true),
            Tooltip = $"{titles[0]} {time}\n{left}",
        };
    }
}
