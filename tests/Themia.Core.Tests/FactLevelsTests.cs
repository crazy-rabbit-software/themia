using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21968] The one table of levels: each row at its edges.</summary>
public sealed class FactLevelsTests
{
    private const Locale En = Locale.En;

    private static (string? Word, ColourRole? Colour) Of(FactLevel? level) => (level?.Word, level?.Colour);

    [Fact]
    public void S21968_how_full_a_thing_is_takes_the_meters_steps()
    {
        Assert.Null(FactLevels.Memory(En, 0.5));
        Assert.Equal(("Nearly full", ColourRole.Critical), Of(FactLevels.Memory(En, 0.97)));
        Assert.Equal(("Tight", ColourRole.Caution), Of(FactLevels.Memory(En, 0.8)));
        const ulong Gb = 1UL << 30;
        DriveEntry Drive(ulong free) => new("C:\\", VolumeKind.Fixed, DriveState.Ready, "System", "NTFS", 100 * Gb, free * Gb);
        Assert.Null(FactLevels.Drive(En, Drive(60)));
        Assert.Equal(("Filling up", ColourRole.Caution), Of(FactLevels.Drive(En, Drive(20))));
        Assert.Equal(("Nearly full", ColourRole.Critical), Of(FactLevels.Drive(En, Drive(2))));
    }

    [Theory]
    [InlineData(84.4, "Normal", null)]
    [InlineData(85, "Warm", ColourRole.Caution)]
    [InlineData(94, "Warm", ColourRole.Caution)]
    [InlineData(95, "Hot", ColourRole.Critical)]
    public void S21968_a_processor_is_warm_from_85_and_hot_from_95(double celsius, string word, ColourRole? colour)
        => Assert.Equal((word, colour), Of(FactLevels.CpuTemperature(En, celsius)));

    [Fact]
    public void S21968_a_graphics_card_takes_its_own_limits_where_it_names_them_and_a_battery_its_cells()
    {
        Assert.Equal(("Normal", null), Of(FactLevels.GpuTemperature(En, 79)));
        Assert.Equal(("Warm", ColourRole.Caution), Of(FactLevels.GpuTemperature(En, 80)));
        Assert.Equal(("Hot", ColourRole.Critical), Of(FactLevels.GpuTemperature(En, 90)));
        Assert.Equal(("Hot", ColourRole.Critical), Of(FactLevels.GpuTemperature(En, 84, 75, 83)));
        Assert.Equal(("Normal", null), Of(FactLevels.BatteryTemperature(En, 44)));
        Assert.Equal(("Warm", ColourRole.Caution), Of(FactLevels.BatteryTemperature(En, 45)));
        Assert.Equal(("Hot", ColourRole.Critical), Of(FactLevels.BatteryTemperature(En, 55)));
    }

    [Fact]
    public void S21968_a_battery_s_health_is_good_from_80_and_poor_under_60_and_its_charge_low_only_on_battery()
    {
        Assert.Equal(("Good", null), Of(FactLevels.Health(En, 0.8)));
        Assert.Equal(("Worn", ColourRole.Caution), Of(FactLevels.Health(En, 0.79)));
        Assert.Equal(("Worn", ColourRole.Caution), Of(FactLevels.Health(En, 0.6)));
        Assert.Equal(("Poor", ColourRole.Critical), Of(FactLevels.Health(En, 0.59)));
        Assert.Equal(("Low", ColourRole.Critical), Of(FactLevels.Charge(En, 0.03, onBattery: true)));
        Assert.Null(FactLevels.Charge(En, 0.03, onBattery: false));
        Assert.Null(FactLevels.Charge(En, 0.6, onBattery: true));
    }

    [Fact]
    public void S21968_a_connection_s_words_begin_where_the_table_says()
    {
        Assert.Equal(["Quick", "Fine", "Fine", "Slow", "Slow", "Very slow"], new double[] { 30, 31, 80, 81, 150, 151 }.Select(ms => FactLevels.Latency(En, ms).Word));
        Assert.Equal(["Steady", "Uneven", "Uneven", "Unsteady"], new double[] { 9, 10, 29, 30 }.Select(ms => FactLevels.Jitter(En, ms).Word));
        Assert.Null(FactLevels.Loss(En, 0, 60));
        Assert.Equal(ColourRole.Caution, FactLevels.Loss(En, 2, 60)!.Colour);
        Assert.Equal(ColourRole.Critical, FactLevels.Loss(En, 3, 60)!.Colour);
    }

    [Fact]
    public void S21968_the_uv_and_the_wind_take_their_published_steps()
    {
        Assert.Equal(["Low", "Moderate", "Moderate", "High", "High", "Very high", "Very high", "Extreme"],
            new[] { 2.4, 2.6, 5, 6, 7, 8, 10, 11 }.Select(uv => FactLevels.Uv(En, uv).Word));
        Assert.Equal(["Calm", "Light", "Light", "Moderate", "Fresh", "Strong", "Gale", "Storm"],
            new double[] { 1, 2, 19, 20, 29, 39, 62, 89 }.Select(kmh => FactLevels.Wind(En, kmh).Word));
        Assert.Equal([null, ColourRole.Caution, ColourRole.Critical], new double[] { 61, 62, 89 }.Select(kmh => FactLevels.Wind(En, kmh).Colour));
    }

    [Fact]
    public void S21968_a_pollutant_is_over_its_guide_only_past_it_and_never_in_a_colour()
    {
        Assert.Equal((15d, 45d, 100d), (FactLevels.Pm25Guide, FactLevels.Pm10Guide, FactLevels.OzoneGuide));
        var at = FactLevels.Guide(En, 15, FactLevels.Pm25Guide);
        var over = FactLevels.Guide(En, 15.1, FactLevels.Pm25Guide);
        Assert.NotEqual(at.Word, over.Word);
        Assert.Contains("15", over.Word, StringComparison.Ordinal);
        Assert.Null(over.Colour);
    }

    [Fact]
    public void S21968_the_worst_air_is_one_word_on_both_indexes_and_the_two_longest_bands_have_a_shorter_one()
    {
        Assert.Equal("Hazardous", FactLevels.Air(En, AirQualityScale.European, 400).Word);
        Assert.Equal("Hazardous", FactLevels.Air(En, AirQualityScale.Us, 400).Word);
        Assert.Equal(["Unhealthy for sensitive groups", "Risky"], FactLevels.Air(En, AirQualityScale.Us, 120).Said!.Ways);
        Assert.Equal(["Very unhealthy", "Very bad"], FactLevels.Air(En, AirQualityScale.Us, 250).Said!.Ways);
        Assert.Equal(["Unhealthy"], FactLevels.Air(En, AirQualityScale.Us, 180).Said!.Ways);
    }

    [Fact]
    public void S21968_a_pressure_moves_from_a_hectopascal_in_three_hours()
        => Assert.Equal(["Falling", "Steady", "Steady", "Rising"], new[] { -1, -0.9, 0.9, 1 }.Select(hpa => FactLevels.Pressure(En, hpa).Word));
}
