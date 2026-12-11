using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Xunit;

namespace Themia.Widget.Ping.Tests;

/// <summary>[S-18906] The ping item's texts (WR-77): "Ping (1.1.1.1)" over its average and loss.</summary>
public sealed class PingTextsTests
{
    [Fact]
    public void S18906_the_values_are_the_average_of_the_answers_and_the_share_lost()
    {
        SeriesPoint[] points = [new(10), new(20), new(0, Missed: true), new(30)];
        Assert.Equal("avg 20 ms · 25% loss", PingMeter.Values(Locale.En, points));
    }

    [Fact]
    public void S18906_a_gap_is_no_probe_and_nothing_probed_is_empty()
    {
        Assert.Equal("avg 12 ms · 0% loss", PingMeter.Values(Locale.En, [new(double.NaN), new(12)]));
        Assert.Equal(string.Empty, PingMeter.Values(Locale.En, [new(double.NaN)]));
        Assert.Equal("100% loss", PingMeter.Values(Locale.En, [new(0, Missed: true)]));
    }
}
