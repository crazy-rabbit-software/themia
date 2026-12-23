using System.Text.Json;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.DriveFacts.Tests;

/// <summary>[S-14670] A drive's facts, a single metric each: the drive, the figures, a drive gone.</summary>
public sealed class DriveMetricTests
{
    private const ulong Gb = 1024UL * 1024 * 1024;

    private static FactCard Card(DetailSheet sheet, string key) => MetricRules.Plain(DriveKinds.Of(key), sheet);

    [Fact]
    public void S14670_a_drive_with_figures_has_its_fact_and_one_without_says_so()
    {
        var ready = new DriveEntry("C:\\", VolumeKind.Fixed, DriveState.Ready, "System", "NTFS", 931 * Gb, 419 * Gb);
        Assert.Equal("419 GB", Card(DriveRules.Sheet(Locale.En, ready), "free").Figures[0].Text);
        Assert.Null(Card(DriveRules.Sheet(Locale.En, ready), "type").Off);

        var gone = DriveRules.Sheet(Locale.En, new DriveEntry("Q:\\", VolumeKind.Unknown, DriveState.Missing));
        Assert.NotNull(Card(gone, "used").Off);
    }

    [Fact]
    public void S14670_a_drive_that_is_gone_reads_dashes_on_every_fact_and_says_why()
    {
        // WR-10, WR-48: "--" and the reason under it on every fact, its type too (never a made-up "Local Disk").
        var gone = DriveRules.Sheet(Locale.En, new DriveEntry("Q:\\", VolumeKind.Unknown, DriveState.Missing));
        var why = Strings.Get(Locale.En, Str.Details_Disk_NotConnected);
        foreach (var key in new[] { "used", "free", "capacity", "fileSystem", "type" })
        {
            var card = Card(gone, key);
            Assert.Equal(("--", why), (card.Figures[0].Text, card.Off!.Single().Ways[0]));
        }

        // A disc drive with no disc still says what it is, and why it has no figures.
        var empty = DriveRules.Sheet(Locale.En, new DriveEntry("E:\\", VolumeKind.Optical, DriveState.NoMedia));
        Assert.Null(Card(empty, "type").Off);
        Assert.Equal(Strings.Get(Locale.En, Str.Drives_NoMedia), Card(empty, "free").Off!.Single().Ways[0]);
    }

    [Fact]
    public void S14670_its_drive_survives_a_save_and_a_bad_drive_is_the_system_drive()
    {
        var json = JsonSerializer.Serialize<WidgetConfig>(new DriveFreeConfig { Drive = "D:\\" }, StateJson.WidgetConfig);
        var back = (DriveFreeConfig)((DriveFreeConfig)JsonSerializer.Deserialize(json, StateJson.WidgetConfig)!).Clone();
        Assert.Equal("D:\\", back.Drive);

        var bad = new DriveUsedConfig { Drive = "nope" };
        Assert.NotEmpty(bad.Repair());
        Assert.Equal(string.Empty, bad.Drive);
    }

    [Fact]
    public void S14670_its_source_line_is_the_drive()
    {
        var menu = new WidgetMenuLines(() => { });
        DriveMetricModule.Lines(menu, new DriveFreeConfig(), []);
        Assert.Equal([Str.Details_Disk_Drive.Text()], menu.Lines.Select(l => l.Text));
    }
}
