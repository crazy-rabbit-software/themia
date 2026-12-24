using Themia.App.Widgets.Details;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Themia.Sdk.Readings;

namespace Themia.Widget.BatteryFacts;

/// <summary>Debug renders only (Preview/, [S-11850]): the battery's states on any machine, all at one moment of one day: no picture follows the clock.</summary>
internal sealed partial class BatteryMetricPart
{
    private static readonly DateTimeOffset Moment = new(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);
    private static readonly BatteryPack Pack = new(false, 57_000, 52_000, 33_280, -9_400, 12_400, 210, 31, "Li-ion", "Sample", 1);

    /// <summary>[S-22290] What a battery can be: running the PC, the same a minute after the app began, charging with a whole hour to go, full, held at a charge, nearly empty, without an estimate, worn, warm, hot, and one that says little of itself, none at all ([S-1942]: a desktop).</summary>
    public override IReadOnlyList<PreviewRead> PreviewReads =>
    [
        new("sample", () => Of(new BatteryPower(true, 78, false, false, new TimeSpan(3, 41, 0)), new BatteryPack(false, 70_000, 66_500, 51_870, -14_080, 15_620, 142, 33.5, "Li-ion", "SMP", 1), rises: -0.17)),
        new("started", () => Of(new BatteryPower(true, 78, false, false, new TimeSpan(3, 41, 0)), Pack, rises: -0.01, minutes: 1)),
        new("unavailable", () => Of(new BatteryPower(false, null, true, false, null), null)),
        new("charging", () => Of(new BatteryPower(true, 64, true, true, null), Pack with { Rate = 18_720 }, rises: 0.22)),
        new("full", () => Of(new BatteryPower(true, 100, true, false, null), Pack with { RemainingCapacity = 52_000, Rate = 0 })),
        new("held", () => Of(new BatteryPower(true, 80, true, false, null), Pack with { RemainingCapacity = 41_600, Rate = 0 })),
        new("low", () => Of(new BatteryPower(true, 9, false, false, TimeSpan.FromMinutes(24)), Pack with { RemainingCapacity = 4_680, Rate = -11_700 }, rises: -0.2)),
        new("noestimate", () => Of(new BatteryPower(true, 64, false, false, null), Pack with { Rate = null }, rises: -0.01)),
        new("worn", () => Of(new BatteryPower(true, 64, false, false, TimeSpan.FromMinutes(95)), Pack with { FullCapacity = 26_800, RemainingCapacity = 17_152, Cycles = 1_184 }, rises: -0.3)),
        new("warm", () => Of(new BatteryPower(true, 64, false, false, TimeSpan.FromMinutes(95)), Pack with { TemperatureCelsius = 47 }, rises: -0.2)),
        new("hot", () => Of(new BatteryPower(true, 64, false, false, TimeSpan.FromMinutes(95)), Pack with { TemperatureCelsius = 57 }, rises: -0.2)),
        new("silent", () => Of(new BatteryPower(true, 64, false, false, TimeSpan.FromMinutes(95)), null)),
        new("waiting", () => BatteryFactRules.Of(Strings.Current, BatteryKinds.Of(key), new BatteryRead(Moment, TimeZoneInfo.Utc))),
    ];

    private FactCard Of(BatteryPower power, BatteryPack? pack, double rises = 0, int minutes = 60)
        => BatteryFactRules.Of(Strings.Current, BatteryKinds.Of(key), new BatteryRead(Moment, TimeZoneInfo.Utc)
        {
            Said = true,
            Power = power,
            PackSaid = true,
            Pack = pack,
            Hour = power.Percent is { } percent ? Hour(percent / 100.0, rises, minutes) : null,
        });

    /// <summary>The hour's newest <paramref name="minutes"/>, ending at <paramref name="now"/> having risen by <paramref name="rises"/>, in whole percents as Windows says them.</summary>
    private static MeterSpan Hour(double now, double rises, int minutes)
    {
        const int Every = 10;
        var track = new MeterSpanTrack(MeterTiming.MaxSpanSeconds, Every);
        var count = minutes * 60 / Every;
        var values = Enumerable.Range(1, count).Select(i => Math.Round(now - (rises * (1 - ((double)i / count))), 2)).ToArray();
        track.Take(values, values.Length);
        return track.Read();
    }
}
