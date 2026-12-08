using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-17691] A shared setting a config holds only while it offers it (Screen time's list lines), kept from the removed
/// Metric widget ([S-17690]).
/// </summary>
public sealed class OffersSharedTests
{
    private sealed class Offering : WidgetConfig, IPingHost, IOffersShared
    {
        public string Host { get; set; } = string.Empty;

        public bool Pings { get; set; }

        public bool Offers(string key) => Pings && key == SharedSettings.PingHost.Key;

        public override WidgetConfig Clone() => new Offering { Host = Host, Pings = Pings };
    }

    [Fact]
    public void S17691_a_config_holds_a_shared_setting_only_while_it_offers_it()
    {
        var (a, b) = (new Offering { Host = "a.example" }, new Offering { Host = "b.example" });

        Assert.False(SharedSettings.PingHost.Holds(a));
        Assert.False(SharedSettings.PingHost.Copy(a, b));
        Assert.Equal(0, SharedSettings.Read(SharedSettings.PingHost, [a, b]).Holders);

        (a.Pings, b.Pings) = (true, true);
        Assert.True(SharedSettings.PingHost.Holds(a));
        Assert.True(SharedSettings.PingHost.Copy(a, b));
        Assert.Equal("a.example", b.Host);
    }
}
