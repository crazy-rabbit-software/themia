using Themia.Core.Localization;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Drives.Tests;

/// <summary>[S-22166] The words of the drive list's small forms.</summary>
public sealed class DriveFaceTests
{
    private const ulong Gb = 1024UL * 1024 * 1024;

    private static readonly DriveEntry Games = new("D:\\", VolumeKind.Fixed, DriveState.Ready, "Games", "NTFS", 1863 * Gb, 92 * Gb);
    private static readonly DriveEntry System = new("C:\\", VolumeKind.Fixed, DriveState.Ready, "System", "NTFS", 931 * Gb, 419 * Gb);

    [Fact]
    public void S22166_the_first_drives_reading_its_letter_the_short_name_its_level_and_the_word_full()
    {
        foreach (var style in new[] { ItemStyle.ColumnList, ItemStyle.DenseList, ItemStyle.List })
        {
            var face = DriveFace.Of(Locale.En, [Games, System], style);
            var reading = face.Reading!;
            Assert.Equal(("95%", "95", style == ItemStyle.List ? "full" : null), (reading.Figure, reading.Bare, reading.Note));
            Assert.Equal((ColourRole.Critical, ColourRole.Critical), (reading.Role, reading.LevelRole));
            Assert.Equal(["D:"], reading.Short);
            Assert.Equal(Games.UsedFraction, reading.Level);
            Assert.Equal([DriveRows.Of(Locale.En, System, style).Title], face.Others);
            Assert.Null(face.First);
        }

        Assert.Equal(ColourRole.TextPrimary, DriveFace.Of(Locale.En, [System], ItemStyle.List).Reading!.Role);
    }

    [Fact]
    public void S22166_a_drive_without_figures_is_named_with_the_reason()
    {
        var face = DriveFace.Of(Locale.En, [new("Z:\\", VolumeKind.Network, DriveState.Disconnected, Share: @"\\nas\media")], ItemStyle.List);
        Assert.Null(face.Reading);
        Assert.Equal((new ItemFact("Not connected").Text, "Z:"), (face.First!.End!.Text, face.First.Short[0]));
    }

    public static TheoryData<ItemStyle> Sizes => [ItemStyle.ColumnList, ItemStyle.DenseList, ItemStyle.List];

    [Theory]
    [MemberData(nameof(Sizes))]
    public void S22160_S22166_a_larger_card_never_says_less_of_the_first_drive(ItemStyle style)
    {
        const double Mb = 1024 * 1024;
        DriveEntry[] states = [Games, System, new("H:\\", VolumeKind.Optical, DriveState.Ready, "HOLIDAY", "UDF", 4 * Gb, 0), new("Z:\\", VolumeKind.Network, DriveState.Disconnected, Share: @"\\nas\media")];
        foreach (var locale in new[] { Locale.En, Locale.De })
        {
            foreach (var drive in states)
            {
                foreach (var (rates, graph) in new (DiskRates?, bool)[] { (null, false), (new DiskRates(3.4 * Mb, 0), true) })
                {
                    var item = DriveRows.Of(locale, drive, style, rates);
                    Item Item(double width) => DriveRows.Of(locale, drive, style, rates, roomy: DriveRows.Roomy(locale, [drive, System], style, width, ListWalk.Measure));
                    var percent = drive.UsedFraction is { } share ? ReadoutRules.Split(Formatting.Percent(locale, share)).Value : item.End!.Value;
                    ListWalk.Contain($"{drive.Root} {locale} {style} {rates?.Read}", DriveFace.Of(locale, [drive, System], style), Item, style, DriveRows.Shape([], style, graph), [item.Title, drive.Letter],
                        new("how full", percent),
                        new("the word full", DrivesStr.Drives_Row_Full.Format(locale, ("percent", string.Empty)).Trim()),
                        new("what is free", Formatting.Bytes(locale, drive.Kind == VolumeKind.Optical ? drive.Total : drive.Free)),
                        new("of how much", drive.Kind == VolumeKind.Optical ? "-" : Formatting.Bytes(locale, drive.Total)),
                        new("what it does", DriveRows.Activity(locale, rates) ?? "-"));
                }
            }
        }
    }

    [Fact]
    public void S22160_a_regular_item_says_how_full_the_drive_is_at_every_width()
    {
        for (var width = 110; width <= 800; width += 10)
        {
            var lay = ListWalk.Lay(DriveRows.Of(Locale.En, Games, ItemStyle.List, roomy: false), ItemStyle.List, width);
            Assert.True(lay.Bar is not null || lay.Pieces.Any(p => p.Words.Text.Contains("95%", StringComparison.Ordinal)), $"{width}");
        }
    }

    [Fact]
    public void S16657_a_list_without_a_drive_says_so_in_a_small_card_too()
    {
        foreach (var kind in new[] { DriveListKinds.Drives, DriveListKinds.UsbSticks, DriveListKinds.NetworkDrives })
        {
            var state = kind.Nothing(Locale.En);
            Assert.Equal((StatusKind.Empty, 2), (state.Kind, state.Wordings.Count));
            ListWalk.Message(state);
        }
    }

    [Fact]
    public void S22160_a_list_with_its_graph_stays_one_column_so_a_wider_card_never_loses_it()
    {
        static int Columns(bool graph, ItemStyle style) => DriveRows.Shape([], style, graph) is var shape ? ItemLayout.Columns(800, shape.Flow, shape.ColumnLeast) : 0;
        Assert.Equal((1, 2, 2), (Columns(true, ItemStyle.List), Columns(false, ItemStyle.List), Columns(false, ItemStyle.ColumnList)));
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void S22160_a_drives_level_name_and_rate_change_none_of_its_parts(ItemStyle style)
    {
        DriveEntry Used(ulong percent, string label) => Games with { Total = 1000 * Gb, Free = (100 - percent) * 10 * Gb, Label = label };
        var rate = new DiskRates(1024 * 1024, 0);
        ListWalk.Same("drive", style, [.. new[] { Used(3, "K"), Used(100, "K"), Used(50, new string('a', 60)) }.SelectMany(d => new[] { rate, rate with { Read = 888.0 * 1024 * 1024 } }.Select(r => (Func<double, Item>)(width => DriveRows.Of(Locale.En, d, style, r, roomy: DriveRows.Roomy(Locale.En, [d], style, width, ListWalk.Measure)))))]);
    }
}
