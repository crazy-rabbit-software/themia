using Themia.App.Services;
using Themia.Core.Localization;
using Themia.App.Widgets.Meters;
using Xunit;

namespace Themia.Widget.Disk.Tests;

/// <summary>[S-15164] The disk's bars before the counters' first rate.</summary>
public sealed class DiskWaitingTests
{
    /// <summary>
    /// [S-15164] The bars style drew its drive glyph and "--" alone, no rows, until the counters' second collection gave a
    /// rate (a render under load caught it so). Before a rate its rows stand as they will, each "--" without a bar (WR-10).
    /// </summary>
    [Fact]
    public void S15164_before_a_rate_the_bars_are_read_and_write_each_without_a_reading()
    {
        var waiting = new DiskMeter(null!).WaitingItems;

        Assert.Equal(2, waiting.Count);
        Assert.All(waiting, item =>
        {
            Assert.Null(item.Fraction);
            Assert.Equal("--", item.Value);
            Assert.False(string.IsNullOrWhiteSpace(item.Label));
        });
        Assert.NotEqual(waiting[0].Label, waiting[1].Label);
    }

    /// <summary>
    /// [S-15167] Before a rate the Disk, Disk read and Disk write items kept their title alone ("Disk" moved to the middle) or
    /// the drive's name, nothing saying why "--" (WR-10). The line says why: the reading's own reason, else that it is loading.
    /// </summary>
    [Fact]
    public void S15167_before_a_rate_the_line_says_why_there_is_none()
    {
        var loading = Str.Common_Loading.Text();
        Assert.Equal(loading, DiskWaiting.Why(new MeterReading(null, "--", false)));
        Assert.Equal("Drive E: is not answering", DiskWaiting.Why(MeterReading.Unavailable("Drive E: is not answering")));
        Assert.Equal(string.Empty, DiskWaiting.Why(new MeterReading(0.1, "1 MB/s", true)));

        // The meters' own lines before their first read: the combined one and each side alone.
        Assert.Equal(loading, new DiskMeter(null!).Detail(new MeterReading(null, "--", false)));
        Assert.Equal(loading, new DiskSideMeter(null!, DiskSide.Read).Detail(new MeterReading(null, "--", false)));
    }
}
