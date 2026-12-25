using Themia.App.Services.SystemData;
using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.Disk.Tests;

/// <summary>
/// [S-1164] [S-1165] The disk's reads and writes apart (owner, 2026-12-08: "there should be separate widgets as well for
/// upload, download, read and write, and the combined ones that are read/write and up/download."): the series' point carries
/// the writes, and the Disk read and Disk write widgets are whole widgets beside Disk.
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
        Assert.IsAssignableFrom<IMeterStyle>(config);
        Assert.Equal(CardOpen.TaskManager, new DiskSource(null!, DiskRole.Read).Opens(config));
    }
}
