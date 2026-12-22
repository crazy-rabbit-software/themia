using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.RecentFiles.Tests;

/// <summary>[S-11200] [S-20011] Recent files on the kit's rows ([S-2440]): a new card stands five, its size decides how many are seen.</summary>
public sealed class RecentFilesSizingTests
{
    private static WidgetDescriptor Kind => ModuleCatalog.Of(new WidgetId("recentFiles"));

    [Fact]
    public void S11200_S17470_a_new_one_stands_five_dense_files_and_its_height_follows_the_density()
    {
        var config = new RecentFilesConfig();
        Assert.Equal((5, ItemDensity.Dense), (((IKitRows)config).Rows, config.Density));

        var sizing = Kind.Sizing(config);
        Assert.Equal(new SizeDip(300, 5 * 40), sizing.Natural);
        Assert.Equal((220.0, Themia.Sdk.SizeStretch.Ceiling), (sizing.Min.Width, sizing.Max.Width)); // relaxed, [S-12411]: no practical Max

        Assert.Equal(5 * 30, Kind.Sizing(new RecentFilesConfig { Density = ItemDensity.Compact }).Natural.Height);
        Assert.Equal(5 * 60, Kind.Sizing(new RecentFilesConfig { Density = ItemDensity.Regular }).Natural.Height);
    }

    [Fact]
    public void S20011_S14500_the_card_takes_one_file_and_up_and_no_rows_are_stored()
    {
        Assert.Equal(40, Kind.Sizing(new RecentFilesConfig()).Min.Height);

        // [S-19929] The rows are the card's: writing them changes nothing, and none are in the file.
        IKitRows rows = new RecentFilesConfig();
        rows.Rows = 12;
        Assert.Equal((5, false), (rows.Rows, rows.OffersRows));
        Assert.DoesNotContain("\"rows\"", System.Text.Json.JsonSerializer.Serialize((RecentFilesConfig)rows, RecentFilesJsonContext.Default.RecentFilesConfig), StringComparison.Ordinal);
    }

    [Fact]
    public void S20011_its_page_is_the_layout_tabs_density_alone()
    {
        var lines = new Themia.Sdk.WinUI.WidgetMenuLines(() => { });
        new RecentFilesModule().MenuLines(lines, new RecentFilesConfig());

        Assert.Equal([Str.Kit_Density.Text()], lines.StyleLines.Select(l => l.Text));
        Assert.Empty(lines.Lines);
    }

    [Fact]
    public void S11200_a_density_out_of_range_is_repaired_and_a_copy_keeps_it()
    {
        var config = new RecentFilesConfig { Density = (ItemDensity)9 };
        Assert.NotEmpty(config.Repair());
        Assert.Equal(ItemDensity.Dense, config.Density);

        var copy = (RecentFilesConfig)new RecentFilesConfig { Density = ItemDensity.Compact }.Clone();
        Assert.Equal(ItemDensity.Compact, copy.Density);
        Assert.Empty(new RecentFilesConfig().Repair());
    }
}
