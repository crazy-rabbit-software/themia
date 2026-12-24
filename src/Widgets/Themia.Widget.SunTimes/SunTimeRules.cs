using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Sdk.Facts;

namespace Themia.Widget.SunTimes;

/// <summary>[S-11115] The sun's times a kind can be.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SunTimeKind>))]
public enum SunTimeKind
{
    Sunrise,
    Sunset,

    /// <summary>The daylight's length.</summary>
    Daylight,

    /// <summary>Solar noon.</summary>
    Noon,

    /// <summary>Civil dawn.</summary>
    Dawn,

    /// <summary>Civil dusk.</summary>
    Dusk,
}

/// <summary>[S-11115] [S-22445] The record of each of the sun's times: its names here, everything it says the SDK's (<see cref="SunCards"/>).</summary>
public static class SunTimeRules
{
    /// <summary>What <paramref name="kind"/> says at <paramref name="now"/> at the place, on <paramref name="zone"/>'s clock.</summary>
    /// <param name="year">Whether the card has the room of the year's curve (only daylight has one).</param>
    public static FactCard Card(SunTimeKind kind, DateTimeOffset now, double latitude, double longitude, TimeZoneInfo zone, bool year = false)
    {
        var days = SunDays.Of(now, zone, latitude, longitude);
        return kind switch
        {
            SunTimeKind.Sunrise => SunCards.Of(SunMoment.Sunrise, days, [Str.WidgetUi_Sunrise.Text()], [Str.WidgetUi_Sunrise.Text(), SunTimesStr.SunTimes_Tag_Rise.Text(), Str.FactsSky_Rise.Text()]),
            SunTimeKind.Sunset => SunCards.Of(SunMoment.Sunset, days, [Str.WidgetUi_Sunset.Text()], [Str.WidgetUi_Sunset.Text(), SunTimesStr.SunTimes_Tag_Set.Text(), Str.FactsSky_Set.Text()]),
            SunTimeKind.Noon => SunCards.Of(SunMoment.Noon, days, [SunTimesStr.WidgetsC_SunMoon_SolarNoon.Text()], [SunTimesStr.WidgetsC_SunMoon_SolarNoon.Text(), Str.FactsSky_Noon.Text()]),
            SunTimeKind.Dawn => SunCards.Of(SunMoment.Dawn, days, [SunTimesStr.WidgetsC_SunMoon_Dawn.Text()]),
            SunTimeKind.Dusk => SunCards.Of(SunMoment.Dusk, days, [SunTimesStr.WidgetsC_SunMoon_Dusk.Text()]),
            _ => SunCards.Daylight(days, [SunTimesStr.WidgetUi_Daylight.Text()], [SunTimesStr.WidgetUi_Daylight.Text(), SunTimesStr.SunTimes_Tag_Light.Text(), SunTimesStr.SunTimes_Tag_Day.Text()], year),
        };
    }
}
