using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-11100] The reading right now, from open-meteo's <c>current</c> block: the sky, the temperature, the condition. One look,
/// the item on its base ([S-723]; Large icon and Minimal retired 2026-12-09, [S-6160]): no Style choice.
/// </summary>
public sealed class WeatherNowConfig : WeatherConfig, IInterests, Themia.Sdk.Bases.IItemBase
{
    /// <summary>[S-18649] Its tiles' widest value (WR-51): the temperature, "-129 °F".</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => Themia.Sdk.Bases.TileValues.Temperature(locale);

    /// <summary>[S-18645] The item base its item is drawn in.</summary>
    public Themia.Sdk.Bases.ItemBase Base { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public override bool ReadsWeather => true;

    /// <summary>[S-20660] The weather's shared cadence.</summary>
    CadenceUse? IInterests.Cadence => new(HostCadences.Weather);

    /// <summary>[S-2608] What the background sync keeps fresh for it.</summary>
    public void AddInterests(InterestsBuilder interests)
    {
        if (WeatherInterests.For(this, interests.Unit, UpdateCadence.Interval(interests.Refresh, HostCadences.Weather)) is { } wants)
        {
            interests.Of<WeatherInterest>().Add(wants);
        }
    }

    public override WidgetConfig Clone()
    {
        var copy = new WeatherNowConfig { Base = Base };
        CopyTo(copy);
        return copy;
    }
}
