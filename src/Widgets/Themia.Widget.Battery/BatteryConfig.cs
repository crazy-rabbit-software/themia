using Themia.Core.SystemData;

namespace Themia.Core.Model;

/// <summary>
/// [S-1180] [S-21445] This PC's battery: one design, so nothing to choose of its look or its parts, only the span of its graph. What it asks the hub: the charge with
/// its history, and the pack.
/// </summary>
public sealed class BatteryConfig : MeterConfig, IReadsSystem, IShowsFormats
{
    /// <summary>[S-24370] When the charge is full or gone.</summary>
    WidgetFormats IShowsFormats.Formats => WidgetFormats.Clock;

    /// <summary>
    /// [S-2513] [S-21442] The charge and its series (the hour behind), and the pack (the time to full, the power, the energy, the health). The
    /// series is kept from the feed's own readings, one a second as before: Windows is asked no more often for it.
    /// </summary>
    public SystemInterests SystemWants(string systemRoot)
    {
        var charge = SystemInterests.Chart(SystemSource.Battery);
        return charge with { Feeds = [.. charge.Feeds, FeedKey.Create(SystemSource.BatteryPack)] };
    }

    public override WidgetConfig Clone() => With(new BatteryConfig());
}
