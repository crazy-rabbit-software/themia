using System.Text.Json.Serialization;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;

namespace Themia.Core.Model;

/// <summary>
/// [S-5120] Rain in the next two hours at a place: one look for every size ([S-21200]), no Style, no trend and no chart type; what it remembers
/// beside its place is its title bar.
/// </summary>
public sealed class RainNextHourConfig : WeatherConfig, IInterests, IHeaded
{
    /// <summary>[S-21200] Its title bar: where it stands, its title once renamed.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-21202] It reads the coming days too: what follows the rain, the next wet days.</summary>
    [JsonIgnore]
    public override bool ReadsWeather => true;

    /// <summary>[S-20660] The weather's shared cadence ([S-5121]).</summary>
    CadenceUse? IInterests.Cadence => new(HostCadences.Weather);

    /// <summary>[S-2608] What the background sync keeps fresh for it.</summary>
    public void AddInterests(InterestsBuilder interests)
    {
        ArgumentNullException.ThrowIfNull(interests);
        if (Interest(OnlineCadence.Rain(interests.Refresh)) is { } rain)
        {
            interests.Of<RainInterest>().Add(rain);
        }

        if (WeatherInterests.For(this, interests.Unit, UpdateCadence.Interval(interests.Refresh, HostCadences.Weather)) is { } days)
        {
            interests.Of<WeatherInterest>().Add(days);
        }
    }

    /// <summary>[S-5121] What it asks for, or null without a place; the running app's cadence ([S-3780]).</summary>
    public RainInterest? Interest() => Interest(OnlineCadence.Rain(UpdateCadence.Current));

    /// <summary>[S-5121] <see cref="Interest()"/> at a given cadence.</summary>
    public RainInterest? Interest(TimeSpan interval)
        => WebInput.AreCoordinates(Latitude, Longitude) ? new RainInterest(Latitude!.Value, Longitude!.Value, interval) : null;

    /// <summary>[S-21200] A title bar that is missing or rolled up against its own setting is put right.</summary>
    public override IReadOnlyList<string> Repair() => [.. base.Repair(), .. RollUps.Repair(this, "rainNextHour")];

    public override WidgetConfig Clone()
    {
        var copy = new RainNextHourConfig { Head = Head.Clone() };
        CopyTo(copy);
        return copy;
    }
}
