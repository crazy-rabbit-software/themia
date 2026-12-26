using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Tests;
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
        var track = new MeterSpanTrack(MeterTiming.Automatic, 1, MeterWords.AtRest);
        track.Take([.. Enumerable.Repeat(value, 3600)], 3600);
        return track.Read();
    }

    private static MeterFacts Say(NetworkRole role, MeterReading reading, params MeterSpan[] spans)
        => NetworkMeter.Say(Locale.En, role, "Title", reading, spans);

    [Fact]
    public void S1193_network_says_each_direction_for_itself_with_its_own_peak()
    {
        var facts = Say(NetworkRole.Both, Reading(3.4 * Mb, 286 * 1024), Hour(2 * Mb), Hour(100 * 1024));
        Assert.Equal([("Down", "↓", "3.4", " MB/s"), ("Up", "↑", "286", " KB/s")], facts.Directions.Select(d => (d.Name, d.Mark, d.Figure.Value, d.Figure.Unit)));
        Assert.Equal(["Down, peak 2.0 MB/s in the last hour", "Up, peak 100 KB/s in the last hour"], facts.Directions.Select(d => d.Hover));
    }

    [Fact]
    public void S1194_one_direction_says_what_it_moved()
    {
        var facts = Say(NetworkRole.Upload, Reading(3.4 * Mb, 286 * 1024), Hour(100 * 1024));
        Assert.Equal(("286", " KB/s"), (facts.Figure.Value, facts.Figure.Unit));
        Assert.Equal(["352 MB in the last hour", "352 MB in 1h"], facts.Contexts.Select(c => c.Text));

        var track = new MeterSpanTrack(MeterTiming.Automatic, 1, MeterWords.AtRest);
        track.Take([.. Enumerable.Repeat(5e6, 200), .. Enumerable.Repeat(100.0, 200)], 400);
        Assert.Equal(["Quiet for 3m", "Quiet"], Say(NetworkRole.Download, Reading(100, 0), track.Read()).Instead.Select(c => c.Text));
    }

    /// <summary>Side by side they are one design: the same parts in the same places in every box, whichever is wider.</summary>
    [Fact]
    public void S1194_download_and_upload_take_one_form_in_one_box()
    {
        MeterFacts One(NetworkRole role) => Say(role, Reading(3.4 * Mb, 286 * 1024), Hour(2 * Mb)) with { Title = role == NetworkRole.Upload ? "Upload" : "Download", ShortTitles = [role == NetworkRole.Upload ? "Up" : "Down"] };
        static string Form(MeterFace face) => string.Join(" ", face.Parts.Select(p => p is MeterText t ? $"{t.Runs[0].Step}@{t.Box.Y}" : $"{p.GetType().Name} {p.Box}"));
        var (down, up) = (One(NetworkRole.Download), One(NetworkRole.Upload));
        foreach (var (width, height, hidden, gauge) in MeterWalk.Boxes())
        {
            Assert.Equal(Form(MeterWalk.Fit(down, width, height, hidden, gauge)), Form(MeterWalk.Fit(up, width, height, hidden, gauge)));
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
            Assert.True(WidgetStyles.Offers(kind.Id));
            var config = Assert.IsAssignableFrom<NetworkReadingConfig>(kind.CreateDefault());
            var natural = kind.Sizing(config).Natural;
            Assert.Equal((300d, 130d), (natural.Width, natural.Height));
            Assert.Equal(SystemInterests.Chart(SystemSource.Network).Series, SystemInterests.For(config, @"C:\").Series);

            // A copy keeps the adapter and the span.
            (config.Adapter, config.AdapterName, config.TimeSpanSeconds) = ("{11111111-2222-3333-4444-555555555555}", "Ethernet", 300);
            var copy = Assert.IsAssignableFrom<NetworkReadingConfig>(config.Clone());
            Assert.Equal(kind.ConfigType, copy.GetType());
            Assert.Equal((config.Adapter, config.AdapterName, config.TimeSpanSeconds), (copy.Adapter, copy.AdapterName, copy.TimeSpanSeconds));
        }

        Assert.Equal("Download speed", ModuleCatalog.Of(new WidgetId("networkDownload")).Label.Text());
        Assert.Equal("Upload speed", ModuleCatalog.Of(new WidgetId("networkUpload")).Label.Text());

        // Whole widgets: each stands in the System tab of the gallery, never a family's part.
        var categories = WidgetGallery.Of(AddPage.Of([.. ModuleCatalog.Widgets.Select(w => w.Id)], ReadyMadeGroups.Offered()));
        var system = Assert.Single(categories, c => c.Id == AddFolderId.System);
        Assert.All(Kinds, id => Assert.Contains(system.Pieces, p => p.Kind == new WidgetId(id)));
    }
}
