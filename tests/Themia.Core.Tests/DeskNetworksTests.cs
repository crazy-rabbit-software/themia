using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-23220]..[S-23224] The networks a desktop icon stands for.</summary>
public sealed class DeskNetworksTests
{
    private static readonly WifiNetwork Home = new("Home", Connected: true, Bars: 4);

    private static NetworkLinksSnapshot Read(WifiNetwork? wifi = null, WifiRadio radio = WifiRadio.On, params NetworkAdapterEntry[] adapters)
        => new(NetworkLinksStatus.Ok, radio, wifi is { } one ? [one] : [], adapters);

    private static DeskThingFace Wifi(NetworkLinksSnapshot read) => DeskThings.Wifi(Locale.En, DeskThings.Of(Home), read);

    [Fact]
    public void S23221_a_joined_network_says_connected_and_its_signal_is_the_level()
    {
        var face = Wifi(Read(Home));
        Assert.Equal((DeskThingState.Here, "Home", "Connected", 0.8), (face.State, face.Name, face.Fact, face.Level));
        Assert.Equal(["State: Connected", "Signal: 4 of 5"], face.Tip);
        Assert.False(face.Faded);

        Assert.Null(Wifi(Read(Home with { Bars = null })).Level);
        Assert.Null(Wifi(Read(Home with { Bars = 9 })).Level);
    }

    [Fact]
    public void S23772_a_network_says_what_comes_in_and_its_wording_does_not_change_with_the_rate()
    {
        var face = Wifi(Read(Home));
        InterfaceRate Rate(double down) => new("{W}", "Wi-Fi", down, 2048, 0, 0, LinkBitsPerSecond: 1_000_000_000);
        var (slow, fast) = (DeskThings.Moving(Locale.En, face, Rate(0)), DeskThings.Moving(Locale.En, face, Rate(3.4 * 1024 * 1024)));

        Assert.Equal(["↓ 3.4 MB/s  ↑ 2.0 KB/s", "↓ 3.4 MB/s"], fast.Words.Select(w => w.Text));
        Assert.Equal(slow.Words.Select(w => w.Measure), fast.Words.Select(w => w.Measure));
        Assert.Equal([.. face.Tip, "Link speed: 1 Gbps"], fast.Tip);
        Assert.Equal(face.Level, fast.Level);

        Assert.Same(face, DeskThings.Moving(Locale.En, face, null));
        var away = Wifi(Read(Home with { Connected = false }));
        Assert.Same(away, DeskThings.Moving(Locale.En, away, Rate(1)));
    }

    [Fact]
    public void S23772_a_wifi_networks_traffic_is_that_of_the_adapter_on_it()
    {
        var thing = DeskThings.Of(Home);
        Assert.Equal("{W}", DeskThings.AdapterOf(thing, Read(Home with { Adapter = "{W}" })));
        Assert.Null(DeskThings.AdapterOf(thing, Read(Home with { Connected = false, Adapter = "{W}" })));
        Assert.Null(DeskThings.AdapterOf(thing, Read()));

        var cable = new NetworkAdapterEntry("{E}", "Ethernet", AdapterMedium.Ethernet, true);
        Assert.Equal("{E}", DeskThings.AdapterOf(DeskThings.Of(cable), Read()));
        Assert.True(DeskThings.Adapter(Locale.En, DeskThings.Of(cable), Read(null, WifiRadio.On, cable)).Shows is GraphTile);
        Assert.False(DeskThings.Adapter(Locale.En, DeskThings.Of(cable), Read()).Shows is GraphTile);
    }

    [Fact]
    public void S23221_one_that_is_not_joined_says_why_faded_and_with_no_level()
    {
        var off = Home with { Connected = false, Bars = null };
        foreach (var (read, why) in new[]
        {
            (Read(off), "Not connected"), (Read(off, WifiRadio.Off), "Wi-Fi off"), (Read(null, WifiRadio.None), "No Wi-Fi"), (Read(), "Not saved"),
            (Read(Home with { Name = "home" }), "Not saved"),
        })
        {
            var face = Wifi(read);
            Assert.Equal((DeskThingState.Away, why, "Offline"), (face.State, face.Fact, face.Words[^1].Text));
            Assert.True(face.Faded);
            Assert.Null(face.Level);
        }

        Assert.Equal((DeskThingState.Reading, "Connecting…"), (Wifi(Read(off with { Connecting = true })).State, Wifi(Read(off with { Connecting = true })).Fact));

        // The whole word is wider than a small icon: a shorter one stands there.
        Assert.Equal("Joining…", Wifi(Read(off with { Connecting = true })).Words[^1].Text);
    }

    [Fact]
    public void S23221_nothing_is_said_before_the_first_read_and_a_failed_one_keeps_the_last()
    {
        var first = Wifi(NetworkLinksSnapshot.Of(NetworkLinksStatus.Loading));
        Assert.Equal(DeskThingState.Reading, first.State);
        Assert.Empty(first.Words);

        var kept = DeskThings.Kept(Wifi(NetworkLinksSnapshot.Of(NetworkLinksStatus.Failed)), Wifi(Read(Home)));
        Assert.Equal(("Connected", 0.8, true), (kept.Fact, kept.Level, kept.Dim));
    }

    [Fact]
    public void S23222_opening_connects_only_to_a_saved_network_that_is_not_joined_with_wifi_on()
    {
        var off = Home with { Connected = false };
        Assert.True(DeskThings.CanConnect("Home", Read(off)));
        Assert.False(DeskThings.CanConnect("Home", Read(Home)));
        Assert.False(DeskThings.CanConnect("Home", Read(off with { Connecting = true })));
        Assert.False(DeskThings.CanConnect("Home", Read(off, WifiRadio.Off)));
        Assert.False(DeskThings.CanConnect("Other", Read(off)));
        Assert.False(DeskThings.CanConnect("Home", NetworkLinksSnapshot.Of(NetworkLinksStatus.Loading)));
        Assert.True(DeskThings.CanDisconnect("Home", Read(Home)));
        Assert.False(DeskThings.CanDisconnect("Home", Read(off)));
    }

    [Fact]
    public void S23220_an_adapter_is_known_by_its_id_and_follows_a_rename()
    {
        var lan = new NetworkAdapterEntry("{LAN}", "Ethernet", AdapterMedium.Ethernet, true);
        var thing = DeskThings.Of(lan);
        var face = DeskThings.Adapter(Locale.En, thing, Read(null, WifiRadio.On, lan with { Id = "{lan}", Name = "Dock" }));
        Assert.Equal((DeskThingState.Here, "Dock", "Connected"), (face.State, face.Name, face.Fact));
        Assert.Null(face.Level);
        Assert.True(DeskThings.Remember(thing, face, null));
        Assert.Equal("Dock", thing.Name);
        Assert.False(DeskThings.Remember(thing, face, null));

        var down = DeskThings.Adapter(Locale.En, thing, Read(null, WifiRadio.On, lan with { Connected = false }));
        Assert.Equal((DeskThingState.Away, "Not connected"), (down.State, down.Fact));
    }

    [Fact]
    public void S23224_one_that_is_gone_keeps_its_picture()
    {
        var thing = DeskThings.Of(new NetworkAdapterEntry("{sim}", "Cellular", AdapterMedium.Cellular, true));
        Assert.Equal(AdapterMedium.Cellular, DeskThings.Adapter(Locale.En, thing, Read()).Picture.Medium);
        Assert.Equal(AdapterMedium.Cellular, DeskThings.Remembered(thing).Medium);
        Assert.Equal(AdapterMedium.Wireless, DeskThings.Remembered(DeskThings.Of(Home)).Medium);
    }

    [Fact]
    public void S23220_a_name_that_starts_like_a_makers_loses_nothing_and_repair_keeps_a_good_one()
    {
        var thing = DeskThings.Of(new WifiNetwork("Sony guest", false));
        Assert.Equal(["Sony guest"], DeskThings.Names(thing, "Sony guest"));

        List<string> notes = [];
        Assert.True(thing.Repair(notes));
        Assert.Empty(notes);

        thing.Medium = (AdapterMedium)99;
        thing.Device = DeviceKind.Mouse;
        Assert.True(thing.Repair(notes));
        Assert.Equal(2, notes.Count);
        Assert.Equal(((AdapterMedium?)null, (DeviceKind?)null), (thing.Medium, thing.Device));
    }
}
