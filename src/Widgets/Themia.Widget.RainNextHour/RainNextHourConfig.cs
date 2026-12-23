using System.Text.Json.Serialization;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Widget.RainNextHour;

namespace Themia.Core.Model;

/// <summary>
/// [S-5120] [S-19850] Rain in the next two hours at a place: a weather-family config like air quality, and a single metric's.
/// </summary>
public sealed class RainNextHourConfig : WeatherConfig, IInterests, IMetric
{
    MetricKind IMetric.Kind => RainKind.Kind;

    /// <summary>[S-20660] The weather's shared cadence ([S-5121]).</summary>
    CadenceUse? IInterests.Cadence => new(HostCadences.Weather);

    /// <summary>[S-2608] What the background sync keeps fresh for it.</summary>
    public void AddInterests(InterestsBuilder interests)
    {
        ArgumentNullException.ThrowIfNull(interests);
        if (Interest(OnlineCadence.Rain(interests.Refresh)) is { } wants)
        {
            interests.Of<RainInterest>().Add(wants);
        }
    }

    /// <summary>[S-5121] What it asks for, or null without a place; the running app's cadence ([S-3780]).</summary>
    public RainInterest? Interest() => Interest(OnlineCadence.Rain(UpdateCadence.Current));

    /// <summary>[S-5121] <see cref="Interest()"/> at a given cadence.</summary>
    public RainInterest? Interest(TimeSpan interval)
        => WebInput.AreCoordinates(Latitude, Longitude) ? new RainInterest(Latitude!.Value, Longitude!.Value, interval) : null;

    public override WidgetConfig Clone()
    {
        var copy = new RainNextHourConfig();
        CopyTo(copy);
        return copy;
    }
}
