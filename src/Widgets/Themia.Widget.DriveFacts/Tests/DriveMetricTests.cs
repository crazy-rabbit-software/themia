using System.Text.Json;
using System.Text.RegularExpressions;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.DriveFacts.Tests;

/// <summary>[S-14670] [S-22300]..[S-22305] A drive's facts, a single metric each: the drive, what each says, a drive gone.</summary>
[Collection(GlobalLocaleCollection.Name)] // it switches the process's language: never beside a class that reads words
public sealed class DriveMetricTests
{
    private const ulong Gb = 1024UL * 1024 * 1024;

    private static readonly DriveEntry
        C = new("C:\\", VolumeKind.Fixed, DriveState.Ready, "System", "NTFS", 931 * Gb, 419 * Gb),
        D = new("D:\\", VolumeKind.Fixed, DriveState.Ready, "Data", "NTFS", 1863 * Gb, 1104 * Gb),
        E = new("E:\\", VolumeKind.Removable, DriveState.Ready, "STICK", "exFAT", 58 * Gb, 31 * Gb),
        G = new("G:\\", VolumeKind.Fixed, DriveState.Ready, string.Empty, "NTFS", 200 * Gb, 10 * Gb),
        Share = new("Z:\\", VolumeKind.Network, DriveState.Ready, string.Empty, "NTFS", 3726 * Gb, 1201 * Gb, @"\\nas\media"),
        Gone = new("Q:\\", VolumeKind.Unknown, DriveState.Missing),
        NoDisc = new("F:\\", VolumeKind.Optical, DriveState.NoMedia),
        Lost = new("Z:\\", VolumeKind.Network, DriveState.Disconnected, Share: @"\\nas\media");

    private static FactCard Card(DriveEntry drive, string key) => DriveFactRules.Of(Locale.En, DriveKinds.Of(key), drive, [C, D, E, G]);

    private static string Said(IEnumerable<FactWords> words) => string.Join(" · ", words.Select(w => w.Ways[0]));

    [Fact]
    public void S14670_a_drive_that_is_gone_reads_dashes_on_every_fact_and_says_why()
    {
        // WR-10, WR-48: "--" and the reason under it on every fact, its type too (never a made-up "Local Disk").
        var why = Strings.Get(Locale.En, Str.Details_Disk_NotConnected);
        foreach (var kind in DriveKinds.All)
        {
            var card = Card(Gone, kind.Key);
            Assert.Equal(("--", why), (card.Figures[0].Text, card.Off!.Single().Ways[0]));
        }

        // A disc drive with no disc still says what it is, and why it has no figures.
        var none = Strings.Get(Locale.En, Str.Drives_NoMedia);
        Assert.Equal((null, none), (Card(NoDisc, "type").Off, Card(NoDisc, "type").Note!.Ways[0]));
        Assert.Equal(none, Card(NoDisc, "free").Off!.Single().Ways[0]);
        Assert.Equal("Disconnected network drive", Card(Lost, "type").Figures[0].Text);
    }

    [Fact]
    public void S22300_the_room_is_said_of_the_whole_under_the_drives_own_name()
    {
        var free = Card(C, "free");
        Assert.Equal(["Free on System (C:)", "Free on C:"], free.Names);
        Assert.Equal(["419 of 931 GB", "45%"], free.Figures.Select(f => f.Text));
        Assert.Equal(("419 of 931 GB", "45"), (free.Limit!.Ways[0], free.Dot!.Text));
        Assert.Equal(("45% free", "512 GB used"), (((FactRail)free.Picture!).Left!.Ways[0], ((FactRail)free.Picture!).Right!.Ways[0]));

        var used = Card(C, "used");
        Assert.Equal(("512 of 931 GB", 0.55), (used.Figures[0].Text, Math.Round(((FactRail)used.Picture!).To, 2)));

        // A name every drive of its kind has is not worth the room.
        Assert.Equal(["Free on G:"], Card(G, "free").Names);
        Assert.Equal(@"Free on media (\\nas) (Z:)", Card(Share, "free").Names[0]);
    }

    [Theory]
    [InlineData(20, 20, "100")]
    [InlineData(40, 20, "100%")]
    [InlineData(49, 20, "100%")]
    [InlineData(60, 60, "100%")]
    [InlineData(110, 100, "100%")]
    [InlineData(160, 60, "1.8 of 1.8 TB")]
    [InlineData(300, 60, "1.8 of 1.8 TB")]
    public void S22300_a_small_card_says_the_share_until_the_amount_stands_with_its_whole(double width, double height, string figure)
        => Assert.Equal(figure, FactPlans.Of(Card(D with { Free = 0 }, "used"), width, height, bare: false).Parts.OfType<FactText>().Single(t => t.Spot == FactSpot.Figure).Text);

    [Fact]
    public void S22301_every_amount_is_in_the_drives_unit_unless_it_would_read_as_nothing()
    {
        Assert.Equal(["1.1 of 1.8 TB", "59%"], Card(D, "free").Figures.Select(f => f.Text));
        Assert.Equal("763 GB used", ((FactRail)Card(D with { Free = 1100 * Gb }, "free").Picture!).Right!.Ways[0]);

        // 38 GB free of 1.8 TB: beside the whole in its unit, alone in its own.
        var low = Card(D with { Free = 38 * Gb }, "free");
        Assert.Equal(["0.04 of 1.8 TB", "2%"], low.Figures.Select(f => f.Text));
        Assert.Equal("Free 38 GB", string.Join(' ', Card(D with { Free = 38 * Gb }, "capacity").Rows.Select(r => $"{r.Row.Name} {r.Row.Values[0].Text}").Take(1)));
        Assert.Equal("1.8 TB used", ((FactRail)low.Picture!).Right!.Ways[0]);
        Assert.Equal("0 of 1.8 TB", Card(D with { Free = 0 }, "free").Figures[0].Text);
    }

    [Fact]
    public void S22302_a_drive_filling_up_takes_the_levels_colour()
    {
        Assert.Null(Card(C, "free").Level);
        Assert.Equal(ColourRole.Caution, Card(C with { Free = 205 * Gb }, "used").Level!.Colour);
        Assert.Equal(ColourRole.Critical, Card(C with { Free = 38 * Gb }, "free").Level!.Colour);
    }

    [Fact]
    public void S22303_the_other_disks_come_fullest_first_without_sticks()
    {
        var others = Card(C, "free").Causes!;
        Assert.Equal(("Free on other drives", true), (others.Title, others.First));
        Assert.Equal(["Local Disk (G:)", "Data (D:)"], others.Rows.Select(r => r.Row.Name));
        Assert.Equal("1.1 of 1.8 TB", string.Concat(others.Rows[1].Row.Values.Select(v => v.Text)));
        Assert.Null(DriveFactRules.Of(Locale.En, DriveKinds.Of("free"), C, [C, E]).Causes);
    }

    [Fact]
    public void S22304_a_file_system_and_a_drives_name_keep_their_writing()
    {
        // A line opens with a capital, but never by changing a name: "exFAT", "media (\\nas)".
        Assert.All(new[] { (260.0, 60.0), (300, 130), (300, 200), (400, 400) }, size =>
        {
            var texts = string.Join("|", new[] { Card(E, "free"), Card(E with { Label = "backup" }, "type"), Card(Share, "type") }.SelectMany(c => FactPlans.Texts(FactPlans.Of(c, size.Item1, size.Item2))));
            Assert.Contains("exFAT", texts, StringComparison.Ordinal);
            Assert.Contains("backup", texts, StringComparison.Ordinal);
            Assert.Contains(@"media (\\nas)", texts, StringComparison.Ordinal);
            Assert.DoesNotContain("ExFAT", texts, StringComparison.Ordinal);
            Assert.DoesNotContain("Backup", texts, StringComparison.Ordinal);
            Assert.DoesNotContain("Media", texts, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void S22304_size_file_system_and_kind_say_their_partners()
    {
        Assert.Equal(("931 GB", "419 GB free · System · NTFS"), (Card(C, "capacity").Figures[0].Text, Said(Card(C, "capacity").Context)));
        Assert.Equal(("NTFS", "System · Local Disk"), (Card(C, "fileSystem").Figures[0].Text, Said(Card(C, "fileSystem").Context)));
        Assert.Equal(("Local Disk", "System · NTFS"), (Card(C, "type").Figures[0].Text, Said(Card(C, "type").Context)));
        Assert.Equal("Local", Card(C, "type").Figures[1].Text);
        Assert.Equal("Not reported", Card(C with { FileSystem = string.Empty }, "fileSystem").Off!.Single().Ways[0]);
        Assert.Equal(Strings.Get(Locale.En, Str.Facts_Reading), DriveFactRules.Waiting(Locale.En, DriveKinds.Of("free"), "C:").Off!.Single().Ways[0]);
    }

    [Theory]
    [InlineData("free")]
    [InlineData("used")]
    [InlineData("capacity")]
    [InlineData("fileSystem")]
    [InlineData("type")]
    public void S22305_a_kind_holds_in_every_box_in_every_state(string key)
    {
        var kind = DriveKinds.Of(key);
        try
        {
            // The walk over every box is one language's and three drives'; the others stand at the forms' turns.
            foreach (var locale in new[] { Locale.De, Locale.En })
            {
                Strings.SetLocale(locale);
                // A label no other word of the card says: "File system" says "System".
                DriveEntry[] whole = [C with { Label = "Windows" }, Share, D with { Free = 100 * Gb }];
                foreach (var drive in whole.Concat([D, E, G, Gone, NoDisc, Lost, C with { Label = "Backups of the whole studio 2019 to 2026" }, .. kind.Gauge ? [D with { Free = 0 }] : Array.Empty<DriveEntry>()]))
                {
                    var card = DriveFactRules.Of(locale, kind, drive, [C, D, E, G]);
                    FactPlans.Hold(card, turns: locale != Locale.En || !whole.Contains(drive));
                }
            }
        }
        finally
        {
            Strings.SetLocale(Locale.En);
        }
    }

    [Theory]
    [InlineData("free")]
    [InlineData("used")]
    public void S22305_the_gauge_holds_in_every_box_in_every_state(string key)
        => Assert.All([C, D, E, Share, Gone, C with { Free = 38 * Gb }], drive => FactPlans.Hold(Card(drive, key), gauge: true, turns: true));

    [Theory]
    [InlineData("free")]
    [InlineData("used")]
    [InlineData("capacity")]
    public void S22305_a_card_keeps_its_parts_while_the_drive_fills(string key)
    {
        // Alone an amount turns from TB to GB on the way.
        static string Plain(string text) => Regex.Replace(text, "[0-9]+([.,][0-9]+)?", "#").Replace("TB", "GB", StringComparison.Ordinal);
        FactPlans.Same(Card(C with { Free = 380 * Gb }, key), Card(C with { Free = 930 * Gb }, key), Plain);
        FactPlans.Same(Card(D with { Free = 800 * Gb }, key), Card(D with { Free = 1500 * Gb }, key), Plain);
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
