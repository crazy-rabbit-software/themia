using System.Text.Json.Serialization;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;

namespace Themia.Core.Model;

/// <summary>
/// [S-5120] Rain in the next two hours at a place: one look for every size ([S-21200]), no Style and no trend; what it remembers
/// beside its place is its title bar and how its graph is drawn.
/// </summary>
public sealed class RainNextHourConfig : WeatherConfig, IInterests, IHeaded, IGraphLook
{
    /// <summary>[S-22966] How its graph is drawn: bars, an area or a line.</summary>
    public ChartType Chart { get; set; } = ChartType.Bars;

    /// <summary>[S-21200] Its title bar: where it stands, its title once renamed.</summary>
    public HeadConfig Head { get; set; } = new();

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
    }

    /// <summary>[S-5121] What it asks for, or null without a place; the running app's cadence ([S-3780]).</summary>
    public RainInterest? Interest() => Interest(OnlineCadence.Rain(UpdateCadence.Current));

    /// <summary>[S-5121] <see cref="Interest()"/> at a given cadence.</summary>
    public RainInterest? Interest(TimeSpan interval)
        => WebInput.AreCoordinates(Latitude, Longitude) ? new RainInterest(Latitude!.Value, Longitude!.Value, interval) : null;

    /// <summary>[S-21200] A title bar that is missing or rolled up against its own setting is put right.</summary>
    public override IReadOnlyList<string> Repair() => [.. base.Repair(), .. RollUps.Repair(this, "rainNextHour"), .. ChartLooks.Repair(this, "rainNextHour")];

    public override WidgetConfig Clone()
    {
        var copy = new RainNextHourConfig { Head = Head.Clone(), Chart = Chart };
        CopyTo(copy);
        return copy;
    }
}
