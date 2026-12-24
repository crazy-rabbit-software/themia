using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.NetworkFacts.Tests;

/// <summary>[S-2417] [S-14640] The connection's facts, a single metric each: the public address asks only for its own card.</summary>
public sealed class NetworkMetricTests
{
    [Fact]
    public void S2417_only_the_public_address_s_card_asks_the_public_service_and_its_page_says_whom()
    {
        Assert.DoesNotContain(FeedKey.Create(SystemSource.PublicAddress), SystemInterests.For(new NetworkLocalAddressConfig(), @"C:\").Feeds);
        Assert.Contains(FeedKey.Create(SystemSource.PublicAddress), SystemInterests.For(new NetworkPublicAddressConfig(), @"C:\").Feeds);

        var menu = new WidgetMenuLines(() => { });
        ((IWidgetModule)new NetworkPublicAddressModule()).MenuLines(menu, new NetworkPublicAddressConfig());
        Assert.True(Assert.Single(menu.Lines).Note);

        // [S-14962] Another fact's page has its Adapter line alone, no note.
        var local = new WidgetMenuLines(() => { });
        ((IWidgetModule)new NetworkLocalAddressModule()).MenuLines(local, new NetworkLocalAddressConfig());
        Assert.Equal(SharedSettings.NetworkAdapter.Key, Assert.Single(local.Lines).Shares);
    }

    [Fact]
    public void S14640_S22321_only_what_was_moved_reads_a_series_its_own_adapter_s()
    {
        Assert.Empty(SystemInterests.For(new NetworkLocalAddressConfig(), @"C:\").Series);
        Assert.Equal(new SeriesInterest(FeedKey.Create(SystemSource.Network), string.Empty), Assert.Single(SystemInterests.For(new NetworkReceivedConfig(), @"C:\").Series));
        Assert.Equal("{a}", Assert.Single(SystemInterests.For(new NetworkSentConfig { Adapter = "{a}" }, @"C:\").Series).Instance);
        Assert.DoesNotContain(NetworkKinds.All, kind => kind.Id is "networkDownload" or "networkUpload");
    }

    [Fact]
    public void S2019_a_click_opens_its_settings_page()
        => Assert.All(NetworkKinds.All, kind => Assert.Equal("ms-settings:network-status", kind.Opens!.Target(kind.Create())!.Value));
}
