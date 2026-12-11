using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Network.Tests;

/// <summary>[S-18905] The network items' texts (WR-77): the chosen adapter in brackets, values under the name.</summary>
public sealed class NetworkTextsTests
{
    [Fact]
    public void S18905_a_chosen_adapter_is_bracketed_automatic_is_not()
    {
        Assert.Equal("Wi-Fi", NetworkPart.AdapterThing("{11111111-2222-3333-4444-555555555555}", " Wi-Fi "));
        Assert.Null(NetworkPart.AdapterThing(null, "Wi-Fi"));
        Assert.Null(NetworkPart.AdapterThing(" ", "Wi-Fi"));
        Assert.Null(NetworkPart.AdapterThing("{11111111-2222-3333-4444-555555555555}", null));
    }

    [Fact]
    public void S18905_a_direction_shows_what_it_moved_and_the_other_directions_rate()
    {
        var sample = new ThroughputSample(0, 0, [], SessionDown: 2L << 30, SessionUp: 512L << 20);
        Assert.Equal("2.0 GB received · ↑ 310 KB/s", NetworkDirectionMeter.Values(Locale.En, upload: false, sample, 310 * 1024));
        Assert.Equal("512 MB sent · ↓ 4.0 MB/s", NetworkDirectionMeter.Values(Locale.En, upload: true, sample, 4 * 1024 * 1024));
        Assert.Equal("2.0 GB received", NetworkDirectionMeter.Values(Locale.En, upload: false, sample, double.NaN));
    }
}
