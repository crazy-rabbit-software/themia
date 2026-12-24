using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Readings;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.NetworkFacts.Tests;

/// <summary>[S-22320]..[S-22327] What each network fact says, from the hub's one sample.</summary>
public sealed class NetworkCardsTests
{
    private const long Mb = 1L << 20, Gb = 1L << 30;

    private static readonly string[] Keys = ["localAddress", "received", "sent", "linkSpeed", "publicAddress"];

    private static readonly Dictionary<string, string> Addresses = new() { ["w"] = "192.168.1.42", ["v"] = "10.8.0.12", ["e"] = "172.27.240.1" };

    private static ThroughputSample Sample(double down = 3 * Mb, double up = 300 * 1024, long link = 1_201_000_000, string name = "Wi-Fi") => new(
        down * 1.1,
        up * 1.1,
        [
            new InterfaceRate("w", name, down, up, 6 * Gb, 500 * Mb, AdapterMedium.Wireless, LinkBitsPerSecond: link),
            new InterfaceRate("v", "Work VPN", down / 10, up / 10, Gb, 138 * Mb),
            new InterfaceRate("e", "vEthernet (WSL)", 0, 0, 0, 0, AdapterMedium.Ethernet, LinkBitsPerSecond: 10_000_000_000),
        ],
        7 * Gb,
        638 * Mb);

    private static MeterSpan Hour(int seconds, double rate)
    {
        var track = new MeterSpanTrack(3600, 1, MeterWords.AtRest);
        track.Take(Enumerable.Repeat(rate, seconds).ToArray(), seconds);
        return track.Read();
    }

    private static NetworkRead Read(ThroughputSample? sample = null, string? adapter = null, MeterSpan? span = null, PublicAddressReading? address = null)
        => new(sample ?? Sample(), Addresses, address ?? new PublicAddressReading(PublicAddressState.Known, "203.0.113.24"), adapter, adapter is null ? null : "Wi-Fi") { Span = span, Running = TimeSpan.FromHours(7) };

    private static FactCard Card(string key, NetworkRead read, Locale locale = Locale.En) => NetworkCards.Of(locale, key, read);

    private static IReadOnlyList<string> Rows(FactCard card) => [.. card.Rows.Select(r => $"{r.Row.Name}: {r.Row.Values[0].Text}")];

    [Fact]
    public void S22320_before_the_first_read_it_reads_and_a_chosen_adapter_gone_says_so()
    {
        Assert.All(Keys, key => Assert.Equal("Reading…", Card(key, new NetworkRead(null, Addresses, default)).Off!.Single().Ways[0]));
        Assert.All(Keys, key => Assert.Equal(["Wi-Fi is not connected", "not connected"], Card(key, Read(adapter: "gone")).Off!.Single().Ways));
    }

    [Fact]
    public void S22321_an_amount_moved_is_every_adapter_s_so_none_is_named_but_a_chosen_one()
    {
        var all = Card("received", Read(span: Hour(3600, Mb)));
        Assert.Equal(("7.0 GB", "3.5 GB in 1h"), (all.Figures[0].Text, all.Note!.Ways[^1]));
        Assert.Equal("since Themia started", Assert.Single(all.Context).Ways[0]);
        Assert.Equal(["In the last hour: 3.5 GB", "Download now: 3.3 MB/s", "Sent: 638 MB"], Rows(all));
        var graph = Assert.IsType<FactHistory>(all.Graph);
        Assert.Equal(("Download, last hour", "Peak 1.0 MB/s"), (graph.Label, graph.Peak!.Ways[0]));

        var one = Card("sent", Read(adapter: "w", span: Hour(3600, 1024)));
        Assert.Equal(("500 MB", "Wi-Fi"), (one.Figures[0].Text, one.Context[1].Ways[0]));
        Assert.Equal("Upload, last hour", Assert.IsType<FactHistory>(one.Graph).Label);
    }

    [Fact]
    public void S22321_since_a_start_it_claims_no_more_than_there_is()
    {
        Assert.Equal("720 MB in 12m", Card("received", Read(span: Hour(720, Mb))).Note!.Ways[^1]);

        // All of it was moved in that time: how fast it moves now stands there, not the same amount again.
        var fresh = Card("received", Read(Sample() with { SessionDown = 720 * Mb }, span: Hour(720, Mb)));
        Assert.Equal("3.3 MB/s now", fresh.Note!.Ways[0]);
        Assert.DoesNotContain(Rows(fresh), r => r.Contains("720", StringComparison.Ordinal));
        Assert.Null(Card("received", Read()).Graph);

        // A flat line has no peak to name.
        Assert.Null(Assert.IsType<FactHistory>(Card("received", Read(span: Hour(3600, 0))).Graph).Peak);
        var offline = Card("received", Read(new ThroughputSample(0, 0, [], 7 * Gb, 638 * Mb)));
        Assert.Equal(("7.0 GB", "No connection"), (offline.Figures[0].Text, offline.Note!.Ways[0]));
    }

    [Theory]
    [InlineData("received")]
    [InlineData("sent")]
    public void S22321_a_small_card_says_since_when_before_anything_else_and_offline_that_it_is(string key)
    {
        var card = Card(key, Read(span: Hour(3600, Mb)));
        var offline = Card(key, Read(new ThroughputSample(0, 0, [], 7 * Gb, 638 * Mb), span: Hour(3600, 0)));
        Assert.All(new (double, double)[] { (110, 100), (160, 60) }, box =>
        {
            Assert.Contains(FactPlans.Texts(FactPlans.Of(card, box.Item1, box.Item2)), t => t.StartsWith("Since", StringComparison.Ordinal) || t == "In 7h");
            Assert.Contains(FactPlans.Texts(FactPlans.Of(offline, box.Item1, box.Item2)), t => t is "No connection" or "Offline");
        });
    }

    [Fact]
    public void S22322_a_link_says_how_much_of_it_is_in_use_and_names_its_adapter_with_that_adapter_s_rates()
    {
        var card = Card("linkSpeed", Read());
        Assert.Equal(("1.2 Gbps", "2% in use", "Wi-Fi"), (card.Figures[0].Text, card.Note!.Ways[0], card.Context[0].Ways[0]));
        Assert.Equal(["Download now: 3.0 MB/s", "Upload now: 300 KB/s", "Local address: 192.168.1.42"], Rows(card));

        Assert.Equal("idle", Card("linkSpeed", Read(Sample(down: 100, up: 0))).Note!.Ways[0]);
        Assert.Equal(["Wi-Fi reports no speed", "no speed"], Card("linkSpeed", Read(Sample(link: 0))).Off!.Single().Ways);
        Assert.Equal("No connection", Card("linkSpeed", Read(new ThroughputSample(0, 0, [], 0, 0))).Off!.Single().Ways[0]);
    }

    [Fact]
    public void S22323_a_local_address_has_its_adapter_its_link_and_the_other_adapters_addresses()
    {
        var card = Card("localAddress", Read());
        Assert.Equal("192.168.1.42", card.Figures[0].Text);
        Assert.Equal((string[])["link 1.2 Gbps", "1.2 Gbps"], card.Note!.Ways);
        Assert.Equal(["Work VPN: 10.8.0.12", "vEthernet (WSL): 172.27.240.1"], Rows(card));
        Assert.Equal(["Wi-Fi has no address", "no address"], Card("localAddress", Read() with { Addresses = new Dictionary<string, string>() }).Off!.Single().Ways);
    }

    [Fact]
    public void S22324_a_public_address_says_over_what_and_that_another_way_out_is_on()
    {
        var card = Card("publicAddress", Read());
        Assert.Equal(("203.0.113.24", "Wi-Fi"), (card.Figures[0].Text, card.Note!.Ways[0]));
        Assert.Equal("Work VPN is on", Assert.Single(Assert.Single(card.Context).Ways));
        Assert.Equal(["Local address: 192.168.1.42", "Work VPN: 10.8.0.12", "vEthernet (WSL): 172.27.240.1"], Rows(card));
        Assert.Equal("Reading…", Card("publicAddress", Read(address: new(PublicAddressState.Checking))).Off!.Single().Ways[0]);
        Assert.Equal(["no answer from the address service", "no answer"], Card("publicAddress", Read(address: new(PublicAddressState.Failed))).Off!.Single().Ways);
    }

    [Theory]
    [InlineData("203.0.113.24")]
    [InlineData("2001:db8:85a3:1f2:ae3:8a2e:370:7334")]
    public void S22325_an_address_is_whole_or_its_two_ends_and_a_glyph_where_neither_stands(string address)
    {
        foreach (var key in new[] { "publicAddress", "localAddress" })
        {
            var card = Card(key, Read(address: new(PublicAddressState.Known, address)) with { Addresses = new Dictionary<string, string> { ["w"] = address } });
            foreach (var (width, height) in FactPlans.Sizes)
            {
                var figure = string.Concat(FactPlans.Of(card, width, height).Parts.OfType<FactText>().Where(t => t.Spot == FactSpot.Figure).Select(t => t.Text));
                Assert.True(figure.Length == 0 || figure == address || (address.Contains(':', StringComparison.Ordinal) && figure is "2001:…:7334" or "…:7334"), $"{key} at {width}x{height}: {figure}");
            }
        }
    }

    [Theory]
    [InlineData(638 * Mb, "0.6")]
    [InlineData(7 * Gb, "7.0")]
    [InlineData(20 * Mb, "0.1")]
    [InlineData(0, "0")]
    [InlineData(45 * Gb, "45")]
    public void S22326_the_least_card_counts_every_amount_in_gigabytes(long bytes, string dot)
        => Assert.Equal(dot, Card("received", Read(Sample() with { SessionDown = bytes })).Dot!.Text);

    [Fact]
    public void S22327_every_card_holds_in_every_box_and_state()
    {
        NetworkRead[] states =
        [
            new(null, Addresses, default),
            Read(span: Hour(3600, Mb)),
            Read(span: Hour(700, Mb)),
            Read(span: MeterSpan.Empty),
            Read(new ThroughputSample(0, 0, [], 7 * Gb, 638 * Mb)),
            Read(Sample(name: "vEthernet (Default Switch of a very long name)", link: 866_700_000), span: Hour(3600, 900 * 1024)),
            Read(adapter: "gone"),
            Read(address: new(PublicAddressState.Failed)),
        ];
        // Data sent is data received the other way round; German has the longest words: over the fullest state it is walked in every box, the rest at the forms' turns.
        Assert.All(states, read => Assert.All(Keys.Where(k => k != "sent"), key => Hold(Card(key, read), turns: true)));
        Assert.All(Keys, key => Hold(Card(key, states[5], Locale.De)));
    }

    /// <summary>An address may take two or three lines, each a figure of the plan: together they are the address.</summary>
    private static void Hold(FactCard card, bool turns = false)
    {
        FactPlans.NeverLess(card, turns: turns);
        foreach (var (width, height) in FactPlans.Sizes)
        {
            foreach (var bare in new[] { false, true })
            {
                var figures = FactPlans.Of(card, width, height, bare).Parts.OfType<FactText>().Where(t => t.Spot == FactSpot.Figure).ToList();
                if (card.Address && figures.Count > 1)
                {
                    Assert.Equal(card.Figures[0].Text, string.Concat(figures.Select(f => f.Text)));
                    continue;
                }

                FactPlans.Hold(card, width, height, bare, gauge: false);
            }
        }
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S22327_its_numbers_are_the_meters_and_the_app_s(Locale locale)
    {
        Assert.Equal(MeterWords.Amount(locale, 7 * Gb), Card("received", Read(), locale).Figures[0].Text);
        Assert.Equal(NetworkDetailRules.LinkSpeed(locale, 1_201_000_000), Card("linkSpeed", Read(), locale).Figures[0].Text);
        Assert.Contains(MeterWords.Rate(locale, 3 * Mb), Rows(Card("linkSpeed", Read(), locale))[0], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("received")]
    [InlineData("linkSpeed")]
    public void S22327_a_card_keeps_its_parts_from_a_quiet_hour_to_a_busy_one(string key)
        => FactPlans.Same(
            Card(key, Read(Sample(down: 2 * Mb, up: Mb) with { SessionDown = 9 * Mb, SessionUp = 5 * Mb }, span: Hour(3600, 1024))),
            Card(key, Read(Sample(down: 104 * Mb, up: 88 * Mb) with { SessionDown = 88 * Gb, SessionUp = 45 * Gb }, span: Hour(3600, 24 * Mb))),
            text => System.Text.RegularExpressions.Regex.Replace(text, "[0-9]+([.][0-9]+)?|MB|GB|KB", "#"));
}
