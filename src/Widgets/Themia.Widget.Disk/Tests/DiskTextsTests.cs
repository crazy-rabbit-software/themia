using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Disk.Tests;

/// <summary>[S-18902] The disk items' texts (WR-77): "Disk (C:)" over its rates.</summary>
public sealed class DiskTextsTests
{
    [Fact]
    public void S18902_the_title_brackets_the_drive_as_windows_writes_it()
    {
        Assert.Equal("C:", DiskTexts.Thing(Locale.En, DiskScope.OneDrive, @"C:\"));
        Assert.Equal("Disk (D:)", Themia.Sdk.Items.ReadingTexts.Title(Locale.En, "Disk", DiskTexts.Thing(Locale.En, DiskScope.OneDrive, @"D:\")));
        Assert.Equal(Strings.Get(Locale.En, Str.WidgetsB_Disk_AllDrives), DiskTexts.Thing(Locale.En, DiskScope.AllDrives, @"C:\"));
    }

    [Fact]
    public void S18902_the_values_are_the_reads_and_the_writes_and_a_side_shows_the_other()
    {
        var rates = new DiskRates(13 * 1024 * 1024, 3.1 * 1024 * 1024);
        Assert.Equal("R 13 MB/s · W 3.1 MB/s", DiskTexts.Values(rates));
        Assert.Equal("W 3.1 MB/s", DiskTexts.Rate(DiskSide.Write, rates));
    }
}
