using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets.Meters;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Network.Tests;

/// <summary>
/// [S-1193] [S-1194] [S-1195] The network readings (owner, 2026-12-08: "for both the up and download should be combined like the
/// read and write of the disk is, not that there are two header lines for them. there should be separate widgets as well for
/// upload, download, read and write, and the combined ones that are read/write and up/download."): Network one item of both
/// together, Download and Upload a widget each.
/// </summary>
public sealed class NetworkTests
{
    private static readonly string[] Kinds = ["network", "networkDownload", "networkUpload"];

    private static MeterReading Reading(double down, double up) => new(0.4, Formatting.Rate(down), true, Value: down, Second: up);

    [Fact]
    public void S1193_network_is_one_item_its_value_both_together_its_detail_each_apart_without_a_bar()
    {
        var item = Assert.Single(new NetworkMeter().Items(Reading(4.2 * 1024 * 1024, 310 * 1024), ColourRole.Accent));
        Assert.Equal("network", item.Id);
        Assert.Equal("Network", item.Title);
        Assert.Equal(Glyphs.Network, item.Lead!.Glyph);
        Assert.Null(item.Bar);
        Assert.Equal(ReadoutRules.Split(Formatting.Rate((4.2 * 1024 * 1024) + (310 * 1024))).Value, item.End!.Value);
        Assert.Equal($"↓ {Formatting.Rate(4.2 * 1024 * 1024)} · ↑ {Formatting.Rate(310 * 1024)}", item.Subtitle);

        // No upload read: the download alone is the total, the upload "--".
        var half = Assert.Single(new NetworkMeter().Items(new MeterReading(0.4, Formatting.Rate(2048), true, Value: 2048), ColourRole.Accent));
        Assert.Equal(ReadoutRules.Split(Formatting.Rate(2048)).Value, half.End!.Value);
        Assert.Equal($"↓ {Formatting.Rate(2048)} · ↑ --", half.Subtitle);

        // No reading: "--", the line saying why (WR-10).
        var none = Assert.Single(new NetworkMeter().Items(MeterReading.Unavailable("Not connected"), ColourRole.Accent));
        Assert.Equal(("--", "Not connected"), (none.End!.Value, none.Subtitle));
    }

    [Fact]
    public void S1194_download_and_upload_are_one_item_each_their_arrow_their_name_and_their_own_rate()
    {
        var reading = Reading(3.4 * 1024 * 1024, 286 * 1024);
        var down = Assert.Single(new NetworkDirectionMeter(upload: false).Items(reading, ColourRole.Accent));
        var up = Assert.Single(new NetworkDirectionMeter(upload: true).Items(reading, ColourRole.Accent));

        Assert.Equal(("networkDownload", "Download", Glyphs.Download), (down.Id, down.Title, down.Lead!.Glyph));
        Assert.Equal(("networkUpload", "Upload", Glyphs.Upload), (up.Id, up.Title, up.Lead!.Glyph));
        Assert.Equal(ReadoutRules.Split(Formatting.Rate(3.4 * 1024 * 1024)).Value, down.End!.Value);
        Assert.Equal(ReadoutRules.Split(Formatting.Rate(286 * 1024)).Value, up.End!.Value);
        Assert.Null(down.Bar);
        Assert.Null(up.Bar);

        var none = Assert.Single(new NetworkDirectionMeter(upload: true).Items(MeterReading.Unavailable("Not connected"), ColourRole.Accent));
        Assert.Equal(("--", "Not connected"), (none.End!.Value, none.Subtitle));
    }

    [Fact]
    public void S1195_each_graph_draws_what_its_reading_is_and_a_moment_reads_the_same()
    {
        var point = new SeriesPoint(3000, 1000);
        var downOnly = new SeriesPoint(3000);
        var total = new NetworkMeter();
        var down = new NetworkDirectionMeter(upload: false);
        var up = new NetworkDirectionMeter(upload: true);

        // [S-20104] Network's upload is its part of the total; one direction alone is one reading.
        Assert.Equal(1000d, total.GraphSecond(point));
        Assert.All(new MeterSource[] { down, up }, one => Assert.True(double.IsNaN(one.GraphSecond(point))));
        Assert.Equal((4000d, 3000d, 1000d), (total.GraphValue(point), down.GraphValue(point), up.GraphValue(point)));
        Assert.Equal((Formatting.Rate(4000), Formatting.Rate(3000), Formatting.Rate(1000)), (total.ValueAt(point), down.ValueAt(point), up.ValueAt(point)));

        // An upload not read: the total is the download, the upload's graph a gap and its moment nothing.
        Assert.Equal(3000d, total.GraphValue(downOnly));
        Assert.True(double.IsNaN(up.GraphValue(downOnly)));
        Assert.Null(up.ValueAt(downOnly));
        Assert.Null(total.ValueAt(new SeriesPoint(double.NaN, 1000)));
    }

    [Theory]
    [InlineData("number")]
    [InlineData("graphBehind")]
    [InlineData("graphBelow")]
    public void S1193_S1194_each_network_reading_is_memorys_card_in_every_style(string style)
    {
        var memory = ModuleCatalog.Of(new WidgetId("memory"));
        var expected = memory.Sizing(Styled(memory, style));
        foreach (var id in Kinds)
        {
            var kind = ModuleCatalog.Of(new WidgetId(id));
            var sizing = kind.Sizing(Styled(kind, style));
            Assert.Equal((expected.Natural.Height, expected.Min.Height, expected.Max.Height, expected.KeepsHeight), (sizing.Natural.Height, sizing.Min.Height, sizing.Max.Height, sizing.KeepsHeight));
            Assert.Equal(SizeStretch.Ceiling, sizing.Max.Width); // relaxed, [S-12411]
        }
    }

    [Fact]
    public void S1194_download_and_upload_are_whole_widgets_under_system_with_the_readings_settings()
    {
        foreach (var id in Kinds)
        {
            var kind = ModuleCatalog.Of(new WidgetId(id));
            Assert.Equal(AddFolderId.System, kind.Add.Shelf);
            Assert.Equal(["number", "graphBehind", "graphBelow"], WidgetStyles.For(kind.Id).Select(s => s.Name));
            var config = Assert.IsAssignableFrom<NetworkReadingConfig>(kind.CreateDefault());
            Assert.Equal(SystemInterests.Chart(SystemSource.Network).Series, SystemInterests.For(config, @"C:\").Series);

            // A copy keeps the adapter, the style and the graph's type.
            (config.Adapter, config.AdapterName, config.Style, config.Chart) = ("{11111111-2222-3333-4444-555555555555}", "Ethernet", NetworkStyle.GraphBelow, ChartType.Bars);
            var copy = Assert.IsAssignableFrom<NetworkReadingConfig>(config.Clone());
            Assert.Equal(kind.ConfigType, copy.GetType());
            Assert.Equal((config.Adapter, config.AdapterName, config.Style, config.Chart), (copy.Adapter, copy.AdapterName, copy.Style, copy.Chart));
        }

        Assert.Equal("Download speed", ModuleCatalog.Of(new WidgetId("networkDownload")).Label.Text());
        Assert.Equal("Upload speed", ModuleCatalog.Of(new WidgetId("networkUpload")).Label.Text());

        // Whole widgets: each stands in the System tab of the gallery, never a family's part.
        var categories = WidgetGallery.Of(AddPage.Of([.. ModuleCatalog.Widgets.Select(w => w.Id)], ReadyMadeGroups.Offered()));
        var system = Assert.Single(categories, c => c.Id == AddFolderId.System);
        Assert.All(Kinds, id => Assert.Contains(system.Pieces, p => p.Kind == new WidgetId(id)));
    }

    private static WidgetConfig Styled(WidgetDescriptor kind, string name)
    {
        var config = kind.CreateDefault();
        var styled = (IStyled)config;
        styled.StyleValue = styled.Styles.Single(s => s.Name == name).Value;
        return config;
    }
}
