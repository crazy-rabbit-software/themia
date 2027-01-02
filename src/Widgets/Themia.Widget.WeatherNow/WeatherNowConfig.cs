using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-24910] The weather now, from open-meteo: one look for every size, no title bar and no graph, so what it remembers is its place. What an older
/// version saved of those two is not read ([S-24914]).
/// </summary>
public sealed class WeatherNowConfig : WeatherConfig, IInterests, IShowsFormats, IContentAligned
{
    /// <summary>[S-24370] The temperature.</summary>
    WidgetFormats IShowsFormats.Formats => WidgetFormats.Temperature;

    [System.Text.Json.Serialization.JsonIgnore]
    public override bool ReadsWeather => true;

    /// <summary>[S-20660] The weather's shared cadence.</summary>
    CadenceUse? IInterests.Cadence => new(HostCadences.Weather);

    /// <summary>[S-2608] What the background sync keeps fresh for it.</summary>
    public void AddInterests(InterestsBuilder interests)
    {
        ArgumentNullException.ThrowIfNull(interests);
        var interval = UpdateCadence.Interval(interests.Refresh, HostCadences.Weather);
        if (WeatherInterests.For(this, interests.Unit, interval) is { } wants)
        {
            interests.Of<WeatherInterest>().Add(wants);
        }
    }

    public override WidgetConfig Clone()
    {
        var copy = new WeatherNowConfig();
        CopyTo(copy);
        return copy;
    }
}
