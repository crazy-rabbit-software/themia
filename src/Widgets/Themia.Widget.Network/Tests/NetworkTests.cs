using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Network.Tests;

/// <summary>
/// [S-1193] [S-1194] [S-1195] The network readings (owner, 2026-12-08: "there should be separate widgets as well for upload, download, read
/// and write, and the combined ones that are read/write and up/download."): one source in three roles, never a sum of the two directions.
/// </summary>
public sealed class NetworkTests
{
    private static readonly string[] Kinds = ["network", "networkDownload", "networkUpload"];

    private const double Mb = 1024 * 1024;

    private static MeterReading Reading(double down, double up) => new(0.4, Formatting.Rate(down), true, Value: down, Second: up);

    private static MeterSpan Hour(double value)
    {
        var track = new MeterSpanTrack(3600, 1, MeterWords.AtRest);
        track.Take([.. Enumerable.Repeat(value, 3600)], 3600);
        return track.Read();
    }

    private static readonly ThroughputSample Sample = new(
        3.4 * Mb,
        286 * 1024,
        [new("lan", "Ethernet", 0, 0, 0, 0), new("wifi", "Wi-Fi", 3.4 * Mb, 286 * 1024, 7L << 30, 638L << 20, LinkBitsPerSecond: 1_200_000_000)],
        7L << 30,
        638L << 20);

    private static MeterFacts Say(NetworkRole role, MeterReading reading, params MeterSpan[] spans)
        => NetworkMeter.Say(Locale.En, role, "Title", reading, spans, Sample, DateTimeOffset.Now);

    [Fact]
    public void S1193_network_says_each_direction_for_itself_with_its_own_peak_and_the_same_rows()
    {
        var facts = Say(NetworkRole.Both, Reading(3.4 * Mb, 286 * 1024), Hour(2 * Mb), Hour(100 * 1024));
        Assert.Equal([("Down", "↓", "3.4", " MB/s"), ("Up", "↑", "286", " KB/s")], facts.Directions.Select(d => (d.Name, d.Mark, d.Figure.Value, d.Figure.Unit)));
        Assert.Equal(["Down, peak 2.0 MB/s in the last hour", "Up, peak 100 KB/s in the last hour"], facts.Directions.Select(d => d.Contexts[0].Text));
        Assert.Equal(["Received", "Average", "Since Themia started"], facts.Directions[0].Rows.Select(r => r.Fact.Name));
        Assert.Equal(["7.0 GB", "2.0 MB/s", "7.0 GB"], facts.Directions[0].Rows.Select(r => r.Fact.Values[0].Text));
        Assert.Equal(["352 MB", "100 KB/s", "638 MB"], facts.Directions[1].Rows.Select(r => r.Fact.Values[0].Text));
        Assert.Empty(facts.SmallContexts);

        // The connection that carries all of it is said under the name; one the title names is not, nor one of several.
        Assert.Equal("Wi-Fi", Assert.Single(facts.Contexts).Text);
        Assert.Empty(NetworkMeter.Say(Locale.En, NetworkRole.Both, "Network (Wi-Fi)", Reading(Mb, Mb), [Hour(Mb), Hour(Mb)], Sample, DateTimeOffset.Now).Contexts);
        var two = Sample with { Interfaces = [.. Sample.Interfaces.Select(i => i with { SessionDown = 1 })] };
        Assert.Empty(NetworkMeter.Say(Locale.En, NetworkRole.Both, "Network", Reading(Mb, Mb), [Hour(Mb), Hour(Mb)], two, DateTimeOffset.Now).Contexts);

        // A tunnel over the one connection takes nothing from its name; two connections do.
        InterfaceRate[] tunnelled = [new("wifi", "Wi-Fi", Mb, Mb, 1, 1, AdapterMedium.Wireless), new("vpn", "Work VPN", Mb, Mb, 1, 1)];
        string[] Under(params InterfaceRate[] all) => [.. NetworkMeter.Say(Locale.En, NetworkRole.Both, "Network", Reading(Mb, Mb), [Hour(Mb), Hour(Mb)], Sample with { Interfaces = all }, DateTimeOffset.Now).Contexts.Select(c => c.Text)];
        Assert.Equal(["Wi-Fi"], Under(tunnelled));
        Assert.Empty(Under([.. tunnelled, new("lan", "Ethernet", Mb, Mb, 1, 1, AdapterMedium.Ethernet)]));

        // [S-1193] A connection nothing went over is not listed.
        Assert.Equal([("Wi-Fi", "286 KB/s")], facts.Directions[1].Others.Select(r => (r.Fact.Name, r.Fact.Values[0].Text)));
    }

    [Fact]
    public void S1194_one_direction_says_what_it_moved_and_the_other_as_a_row()
    {
        var facts = Say(NetworkRole.Upload, Reading(3.4 * Mb, 286 * 1024), Hour(100 * 1024));
        Assert.Equal(("286", " KB/s"), (facts.Figure.Value, facts.Figure.Unit));
        Assert.Equal(["352 MB sent in the last hour", "352 MB sent in 1h", "352 MB in 1h", "352 MB sent"], facts.Contexts.Select(c => c.Text));
        Assert.Equal(
            [("Average", "100 KB/s"), ("Download now", "3.4 MB/s"), ("Since Themia started", "638 MB"), ("Connection", "Wi-Fi, 1.2 Gbps")],
            facts.Rows.Select(r => (r.Fact.Name, r.Fact.Values[0].Text)));

        var track = new MeterSpanTrack(3600, 1, MeterWords.AtRest);
        track.Take([.. Enumerable.Repeat(5e6, 200), .. Enumerable.Repeat(100.0, 200)], 400);
        Assert.Equal(["Quiet for 3m", "Quiet"], Say(NetworkRole.Download, Reading(100, 0), track.Read()).Instead.Select(c => c.Text));
    }

    /// <summary>Side by side they are one design: the same parts in the same places in every box, whichever is wider.</summary>
    [Fact]
    public void S1194_download_and_upload_take_one_form_in_one_box()
    {
        static double Wide(string text, MeterStep step) => text.Sum(c => c is 'i' or 'l' or '.' or ' ' or ',' ? 3.4 : char.IsDigit(c) ? 6.5 : char.IsUpper(c) ? 7.8 : 6.2) * MeterSteps.Of(step).FontSize / 12;
        MeterFacts One(NetworkRole role) => Say(role, Reading(3.4 * Mb, 286 * 1024), Hour(2 * Mb)) with { Title = role == NetworkRole.Upload ? "Upload" : "Download", ShortTitles = [role == NetworkRole.Upload ? "Up" : "Down"] };
        var (down, up) = (One(NetworkRole.Download), One(NetworkRole.Upload));
        var pair = new[] { down with { Twin = up }, up with { Twin = down } };
        static string Form(MeterFace face) => string.Join(" ", face.Parts.Select(p => p is MeterText t ? $"{t.Runs[0].Step}@{t.Box.Y}" : $"{p.GetType().Name} {p.Box}"));
        for (var w = 20.0; w <= 800; w += 10)
        {
            for (var h = 20.0; h <= 600; h += 10)
            {
                var room = new MeterRoom(w, h, w >= 100 && h >= 90 ? 32 : 0);
                var forms = pair.Select(f => Form(MeterLayout.Fit(f, room, Wide))).ToList();
                Assert.True(forms[0] == forms[1], $"{w}x{h}: {forms[0]} <> {forms[1]}");
            }
        }
    }

    [Fact]
    public void S1194_an_upload_not_read_is_no_figure()
        => Assert.Equal("--", Say(NetworkRole.Upload, new MeterReading(0.4, "2 KB/s", true, Value: 2048), MeterSpan.Empty).Figure.Value);

    [Fact]
    public void S1195_each_span_and_each_moment_is_what_its_reading_is()
    {
        var point = new SeriesPoint(300_000, 100_000);
        var (both, down, up) = (new NetworkMeter(NetworkRole.Both), new NetworkMeter(NetworkRole.Download), new NetworkMeter(NetworkRole.Upload));
        Assert.Equal((2, 1, 1), (both.SpanCount, down.SpanCount, up.SpanCount));
        Assert.Equal((300_000d, 100_000d, 300_000d, 100_000d), (both.SpanValue(point, 0), both.SpanValue(point, 1), down.SpanValue(point, 0), up.SpanValue(point, 0)));
        Assert.Equal(("293 KB/s", "98 KB/s"), (down.ValueAt(point), up.ValueAt(point)));
        Assert.Null(up.ValueAt(new SeriesPoint(3000)));
        Assert.Null(both.ValueAt(new SeriesPoint(double.NaN, 1000)));
    }

    [Fact]
    public void S18905_a_chosen_adapter_is_bracketed_automatic_is_not()
    {
        Assert.Equal("Wi-Fi", NetworkMeter.AdapterThing("{11111111-2222-3333-4444-555555555555}", " Wi-Fi "));
        Assert.Null(NetworkMeter.AdapterThing(null, "Wi-Fi"));
        Assert.Null(NetworkMeter.AdapterThing(" ", "Wi-Fi"));
        Assert.Null(NetworkMeter.AdapterThing("{11111111-2222-3333-4444-555555555555}", null));
    }

    [Fact]
    public void S1194_the_three_are_whole_widgets_under_system_with_the_same_design_and_settings()
    {
        foreach (var id in Kinds)
        {
            var kind = ModuleCatalog.Of(new WidgetId(id));
            Assert.Equal(AddFolderId.System, kind.Add.Shelf);
            Assert.False(WidgetStyles.Offers(kind.Id));
            var config = Assert.IsAssignableFrom<NetworkReadingConfig>(kind.CreateDefault());
            var natural = kind.Sizing(config).Natural;
            Assert.Equal((300d, 130d), (natural.Width, natural.Height));
            Assert.Equal(SystemInterests.Chart(SystemSource.Network).Series, SystemInterests.For(config, @"C:\").Series);

            // A copy keeps the adapter and the span.
            (config.Adapter, config.AdapterName, config.SpanSeconds) = ("{11111111-2222-3333-4444-555555555555}", "Ethernet", 300);
            var copy = Assert.IsAssignableFrom<NetworkReadingConfig>(config.Clone());
            Assert.Equal(kind.ConfigType, copy.GetType());
            Assert.Equal((config.Adapter, config.AdapterName, config.SpanSeconds), (copy.Adapter, copy.AdapterName, copy.SpanSeconds));
        }

        Assert.Equal("Download speed", ModuleCatalog.Of(new WidgetId("networkDownload")).Label.Text());
        Assert.Equal("Upload speed", ModuleCatalog.Of(new WidgetId("networkUpload")).Label.Text());

        // Whole widgets: each stands in the System tab of the gallery, never a family's part.
        var categories = WidgetGallery.Of(AddPage.Of([.. ModuleCatalog.Widgets.Select(w => w.Id)], ReadyMadeGroups.Offered()));
        var system = Assert.Single(categories, c => c.Id == AddFolderId.System);
        Assert.All(Kinds, id => Assert.Contains(system.Pieces, p => p.Kind == new WidgetId(id)));
    }
}
