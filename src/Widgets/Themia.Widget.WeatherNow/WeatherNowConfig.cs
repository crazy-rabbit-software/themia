using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;

namespace Themia.Core.Model;

/// <summary>
/// [S-11100] The weather now and in the coming hours, from open-meteo: one look for every size ([S-21190]), no Style and no Item choice; what it
/// remembers beside its place is its title bar.
/// </summary>
public sealed class WeatherNowConfig : WeatherConfig, IInterests, IHeaded, IGraphLook, IShowsFormats
{
    /// <summary>[S-24370] The temperature now and in the hours to come, and those hours.</summary>
    WidgetFormats IShowsFormats.Formats => WidgetFormats.Clock | WidgetFormats.Temperature;

    /// <summary>[S-22966] How its graph is drawn: bars, an area or a line.</summary>
    public ChartType Chart { get; set; } = ChartType.Bars;

    /// <summary>[S-21190] Its title bar: where it stands, its title once renamed.</summary>
    public HeadConfig Head { get; set; } = new();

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

        if (HoursInterest(interval) is { } hours)
        {
            interests.Of<HoursInterest>().Add(hours);
        }
    }

    /// <summary>[S-21192] The place's coming hours, the answer the weather graphs read too; null without a place.</summary>
    public HoursInterest? HoursInterest(TimeSpan interval)
        => WebInput.AreCoordinates(Latitude, Longitude) ? new HoursInterest(Latitude!.Value, Longitude!.Value, interval) : null;

    /// <summary>[S-21190] A title bar that is missing or rolled up against its own setting is put right.</summary>
    public override IReadOnlyList<string> Repair() => [.. base.Repair(), .. RollUps.Repair(this, "weatherNow"), .. ChartLooks.Repair(this, "weatherNow")];

    public override WidgetConfig Clone()
    {
        var copy = new WeatherNowConfig { Head = Head.Clone(), Chart = Chart };
        CopyTo(copy);
        return copy;
    }
}
