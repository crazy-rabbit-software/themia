using Themia.App.Services.SystemData;
using Themia.App.Shell;
using Themia.App.Widgets.Meters;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Disk.Tests;

/// <summary>
/// [S-1164] [S-1165] [S-15166] The disk's reads and writes apart (owner, 2026-12-08: "there should be separate widgets as well for
/// upload, download, read and write, and the combined ones that are read/write and up/download."): the series' point carries
/// the writes, and the Disk read and Disk write widgets each draw their own rate.
/// </summary>
public sealed class DiskSideTests
{
    private static readonly Dictionary<string, DiskRates> Rates = new(StringComparer.OrdinalIgnoreCase)
    {
        ["C:"] = new DiskRates(3_000_000, 1_000_000),
        ["D:"] = new DiskRates(500_000, 250_000),
    };

    [Fact]
    public void S1164_a_disk_reading_is_the_total_with_the_writes_as_its_second_value()
    {
        var one = DiskRules.Reading(Locale.En, Rates, @"C:\");
        Assert.True(one.Available);
        Assert.Equal((4_000_000d, 1_000_000d), (one.Value, one.Second));

        var all = DiskRules.Reading(Locale.En, Rates, Sources.AllDrives);
        Assert.Equal((4_750_000d, 1_250_000d), (all.Value, all.Second));
    }

    [Fact]
    public void S1164_a_reading_without_a_rate_carries_no_second_value()
    {
        Assert.Null(DiskRules.Reading(Locale.En, new Dictionary<string, DiskRates>(), @"C:\").Second);
        Assert.Null(DiskRules.Reading(Locale.En, Rates, @"E:\").Second);
        Assert.Null(DiskRules.Reading(Locale.En, null, @"C:\").Second);
    }

    [Fact]
    public void S15166_the_reads_are_the_total_less_the_writes_and_the_writes_the_second()
    {
        var point = new SeriesPoint(4_000_000, 1_000_000);

        // [S-20104] Disk draws the two together, the writes their part; each side alone is one reading.
        Assert.Equal((4_000_000d, 1_000_000d), (new DiskMeter(null!).GraphValue(point), new DiskMeter(null!).GraphSecond(point)));
        Assert.True(double.IsNaN(new DiskSideMeter(null!, DiskSide.Read).GraphSecond(point)));
        Assert.Equal(3_000_000, new DiskSideMeter(null!, DiskSide.Read).GraphValue(point));
        Assert.Equal(1_000_000, new DiskSideMeter(null!, DiskSide.Write).GraphValue(point));
        Assert.Equal(Formatting.Rate(3_000_000), new DiskSideMeter(null!, DiskSide.Read).ValueAt(point));
        Assert.Equal(Formatting.Rate(1_000_000), new DiskSideMeter(null!, DiskSide.Write).ValueAt(point));
    }

    [Fact]
    public void S15166_a_point_without_its_second_is_a_gap_and_a_write_over_the_total_reads_nothing()
    {
        foreach (var side in new[] { DiskSide.Read, DiskSide.Write })
        {
            var meter = new DiskSideMeter(null!, side);
            Assert.True(double.IsNaN(meter.GraphValue(new SeriesPoint(4_000_000))));
            Assert.Null(meter.ValueAt(new SeriesPoint(4_000_000)));
        }

        var over = new SeriesPoint(1_000_000, 1_500_000);
        Assert.Equal(0, new DiskSideMeter(null!, DiskSide.Read).GraphValue(over));
        Assert.Equal(1_500_000, new DiskSideMeter(null!, DiskSide.Write).GraphValue(over));
    }

    [Theory]
    [InlineData(DiskSide.Read, "diskRead", "Read")]
    [InlineData(DiskSide.Write, "diskWrite", "Write")]
    public void S1165_one_item_its_name_with_its_drive_its_own_rate_and_no_bar(DiskSide side, string kind, string title)
    {
        var meter = new DiskSideMeter(null!, side);
        Assert.Equal(kind, meter.Kind.Value);
        Assert.Equal(Formatting.Rate(side == DiskSide.Read ? 3_000_000 : 1_000_000), meter.Own(new DiskRates(3_000_000, 1_000_000)));
        Assert.Equal("--", meter.Own(null));

        // Before the hub's disk snapshot: its name with its drive ("Read (C:)", [S-18902]), why there is no rate yet ([S-15167],
        // WR-10), "--", no bar.
        var reading = DiskRules.Reading(Locale.En, Rates, @"C:\");
        var item = Assert.Single(meter.Items(reading, ColourRole.Accent));
        Assert.Equal($"{title} (C:)", item.Title);
        Assert.Equal(Str.Common_Loading.Text(), item.Subtitle);
        Assert.Equal("--", item.End!.Value);
        Assert.Null(item.Bar);
        Assert.Equal(Glyphs.Disk, item.Lead!.Glyph);
    }

    [Theory]
    [InlineData("diskRead", "Disk read")]
    [InlineData("diskWrite", "Disk write")]
    public void S1165_each_is_a_whole_widget_beside_disk_with_its_links_and_drive(string id, string label)
    {
        var kind = ModuleCatalog.Of(new WidgetId(id));
        var disk = ModuleCatalog.Of(new WidgetId("disk"));

        Assert.Equal(label, kind.Label.Text());
        Assert.False(string.IsNullOrWhiteSpace(kind.Describe()));
        Assert.Equal(AddFolderId.System, kind.Add.Shelf);
        Assert.Equal(disk.Glyph, kind.Glyph);
        Assert.Equal(disk.Links.Publishes.ToList(), kind.Links.Publishes.ToList());
        Assert.Equal(disk.Links.Follows.ToList(), kind.Links.Follows.ToList());

        var config = kind.CreateDefault();
        Assert.IsAssignableFrom<IDiskScope>(config);
        Assert.Equal(["number", "graphBehind", "graphBelow"], ((IStyled)config).Styles.Select(s => s.Name));
        Assert.Equal(CardOpen.TaskManager, new DiskSideMeter(null!, DiskSide.Read).Opens(config));
    }
}
