using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Readings;

namespace Themia.Widget.Battery;

/// <summary>[S-24835] What the battery says about itself, for the user to add to the card. Pure.</summary>
internal static class BatteryPackRows
{
    public static IReadOnlyList<MeterMetric> All { get; } =
    [
        new("rate", BatteryStr.Battery_Metric_Power.Local()),
        new("health", Str.Details_Battery_Health.Local()),
        new("cycles", Str.Details_Battery_Cycles.Local()),
        new("fullCapacity", Str.Details_Battery_FullCapacity.Local()),
        new("designCapacity", Str.Details_Battery_DesignCapacity.Local()),
        new("voltage", Str.Details_Battery_Voltage.Local()),
        new("temperature", Str.Details_Battery_Temperature.Local()),
    ];

    /// <summary>The picked ones; "--" for what the battery does not say, or not yet.</summary>
    public static IReadOnlyList<MeterRow> Of(Locale locale, IReadOnlyList<MeterMetric> picked, BatteryPack? pack)
        => [.. picked.Select(m => new MeterRow([m.Name.Text(locale)], [(pack is { } read ? Value(locale, m.Key, read) : null) ?? "--"]))];

    private static string? Value(Locale locale, string key, BatteryPack pack) => key switch
    {
        "rate" => pack.Rate is { } rate && !pack.Relative ? BatteryDetailRules.Watts(locale, rate) : null,
        "health" => BatteryDetailRules.Health(pack) is { } health ? Formatting.Percent(locale, health) : null,
        "cycles" => pack.Cycles is { } cycles ? LocaleFormat.Integer(locale, cycles) : null,
        "fullCapacity" => Energy(locale, pack.Relative, pack.FullCapacity),
        "designCapacity" => Energy(locale, pack.Relative, pack.DesignCapacity),
        "voltage" => pack.VoltageMillivolts is { } volts ? BatteryDetailRules.Volts(locale, volts) : null,
        "temperature" => pack.TemperatureCelsius is { } heat ? CpuDetailRules.Celsius(locale, heat) : null,
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "nothing a battery says"),
    };

    /// <summary>A battery that counts in units of its own has no watt-hours.</summary>
    private static string? Energy(Locale locale, bool relative, uint? capacity) => capacity is { } held && !relative ? BatteryDetailRules.WattHours(locale, held) : null;
}
