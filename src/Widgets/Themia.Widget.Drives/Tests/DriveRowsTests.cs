using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Drives.Tests;

/// <summary>[S-22160]..[S-22165] What a drive says in each item size, the order, the phrase, the table's columns and the graph's course.</summary>
public sealed class DriveRowsTests
{
    private const ulong Gb = 1024UL * 1024 * 1024;
    private const double Mb = 1024 * 1024;

    private static readonly DriveEntry System = new("C:\\", VolumeKind.Fixed, DriveState.Ready, "System", "NTFS", 931 * Gb, 419 * Gb);
    private static readonly DriveEntry Games = new("D:\\", VolumeKind.Fixed, DriveState.Ready, "Games", "NTFS", 1863 * Gb, 92 * Gb);
    private static readonly DriveEntry Data = new("F:\\", VolumeKind.Fixed, DriveState.Ready, "Data", "NTFS", 100 * Gb, 25 * Gb);
    private static readonly DriveEntry Disc = new("H:\\", VolumeKind.Optical, DriveState.Ready, "HOLIDAY", "UDF", 4 * Gb, 0);
    private static readonly DriveEntry Share = new("Z:\\", VolumeKind.Network, DriveState.Disconnected, Share: @"\\nas\media");

    private static string[] Texts(ItemLine? line) => [.. (line?.Left ?? []).Select(f => f.Text)];

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S22160_a_larger_item_says_more_in_the_formatters_words(Locale locale)
    {
        var free = DrivesStr.Drives_Row_Free.Format(locale, ("space", Formatting.Bytes(locale, Games.Free)));
        var space = DriveRules.SpaceLine(locale, Games);
        var percent = ItemEnd.Percent(locale, Games.UsedFraction!.Value);

        var compact = DriveRows.Of(locale, Games, ItemStyle.ColumnList);
        Assert.Equal((free, true, percent), (compact.Lines!.Also!.Text, compact.Lines.Also.Uncut, compact.End));
        Assert.Null(compact.Lines.Second);

        var dense = DriveRows.Of(locale, Games, ItemStyle.DenseList);
        Assert.Equal([space, free], Texts(dense.Lines!.Second));
        Assert.Null(dense.Lines.Second!.Right);
        Assert.Equal(percent, dense.End);

        var regular = DriveRows.Of(locale, Games, ItemStyle.List, new DiskRates(3.4 * Mb, 1 * Mb));
        Assert.Equal([space, free], Texts(regular.Lines!.Third));
        Assert.Equal(DrivesStr.Drives_Row_Reading.Format(locale, ("rate", MeterWords.Rate(locale, 3.4 * Mb))), regular.Lines.Third!.Right!.Text);
        Assert.Equal([space, free], Texts(regular.Lines.Slim!.Second));
        Assert.Equal((percent.Value, DrivesStr.Drives_Row_Full.Format(locale, ("percent", percent.Hold))), (regular.End!.Value, regular.End.Hold));
        Assert.All(new[] { compact, dense, regular }, i => Assert.Equal((ItemLeadKind.Picture, ColourRole.Critical), (i.Lines!.Lead, i.Bar!.Role)));
    }

    [Fact]
    public void S22160_only_regular_says_the_word_full()
    {
        Assert.Equal(("95", "% full"), (DriveRows.Of(Locale.En, Games, ItemStyle.List).End!.Value, DriveRows.Of(Locale.En, Games, ItemStyle.List).End!.Unit));
        Assert.All(new[] { ItemStyle.ColumnList, ItemStyle.DenseList, ItemStyle.Table, ItemStyle.Grid }, s => Assert.Equal("%", DriveRows.Of(Locale.En, Games, s).End!.Unit));
    }

    [Fact]
    public void S22161_the_larger_rate_is_said_from_a_tenth_of_a_megabyte_and_nothing_at_rest()
    {
        Assert.Equal("Reading 3.4 MB/s", DriveRows.Activity(Locale.En, new DiskRates(3.4 * Mb, 3.3 * Mb)));
        Assert.Equal("Writing 3.4 MB/s", DriveRows.Activity(Locale.En, new DiskRates(0, 3.4 * Mb)));
        Assert.NotNull(DriveRows.Activity(Locale.En, new DiskRates(0, DriveRows.BusyFrom)));
        Assert.Null(DriveRows.Activity(Locale.En, new DiskRates(DriveRows.BusyFrom - 1, 0)));
        Assert.Null(DriveRows.Activity(Locale.En, null));
        Assert.Null(DriveRows.Of(Locale.En, Games, ItemStyle.List, new DiskRates(0, 0)).Lines!.Third!.Right);

        // Its place is the widest rate's, so what stands beside it does not change as the rate runs.
        Assert.Equal("Reading 888 MB/s", DriveRows.Of(Locale.En, Games, ItemStyle.List, new DiskRates(3.4 * Mb, 0)).Lines!.Third!.Right!.Hold);
    }

    [Fact]
    public void S22160_a_disc_never_warns_and_a_drive_that_is_away_says_what_it_is_and_why()
    {
        var disc = DriveRows.Of(Locale.En, Disc, ItemStyle.List);
        Assert.Equal((ColourRole.Accent, "Disc, " + Formatting.Bytes(Locale.En, Disc.Total)), (disc.Bar!.Role, Texts(disc.Lines!.Third)[0]));

        foreach (var style in new[] { ItemStyle.List, ItemStyle.DenseList })
        {
            var away = DriveRows.Of(Locale.En, Share, style);
            Assert.Equal((ItemEndKind.Text, "Not connected", true), (away.End!.Kind, away.End.Value, away.Muted));
            Assert.Null(away.Bar);
            Assert.Equal(["Network Drive"], Texts(away.Lines!.Second));
        }

        var pending = DriveRows.Of(Locale.En, Share with { State = DriveState.Pending }, ItemStyle.List);
        Assert.Equal((DriveRules.SpaceLine(Locale.En, Share with { State = DriveState.Pending }), false), (pending.End!.Value, pending.Muted));
    }

    [Fact]
    public void S22160_with_the_subtitle_left_out_an_item_is_its_name_end_and_bar()
    {
        foreach (var style in new[] { ItemStyle.List, ItemStyle.DenseList, ItemStyle.ColumnList })
        {
            var item = DriveRows.Of(Locale.En, Games, style, new DiskRates(5 * Mb, 0), [ItemPart.Subtitle]);
            Assert.Equal((null, null, null, null), (item.Lines!.Also, item.Lines.Second, item.Lines.Third, item.Lines.Slim));
            Assert.Empty(item.Facts!);
            Assert.NotNull(item.End);
            Assert.NotNull(item.Bar);
        }
    }

    [Fact]
    public void S22162_past_seventy_percent_the_fullest_first_the_rest_by_letter_a_disc_never_the_users_order_over_it()
    {
        Assert.Equal("DFCHZ", string.Concat(DriveRows.FullestFirst([Share, Disc, Data, Games, System]).Select(d => d.Root[0])));

        var config = new DrivesConfig { Order = ["C:\\"] };
        Assert.Equal("CDFH", string.Concat(DrivesRules.Arrange([System, Games, Data, Disc, Share], DriveListKinds.Drives, config).Select(d => d.Root[0])));
    }

    [Fact]
    public void S22164_the_phrase_counts_the_drives_almost_full_and_says_nothing_for_none()
    {
        Assert.Equal(new ItemFact("1 almost full", ColourRole.Critical), DriveRows.Phrase(Locale.En, [System, Games, Data, Disc, Share]));
        Assert.Equal("2 almost full", DriveRows.Phrase(Locale.En, [Games, Games with { Root = "E:\\" }])!.Text);
        Assert.Null(DriveRows.Phrase(Locale.En, [System, Data, Disc, Share]));

        // Narrower it keeps its word: "1" alone beside "Drives" reads as one drive.
        Assert.Equal(new ItemFact("1 full", ColourRole.Critical), DriveRows.PhraseBrief(Locale.En, [System, Games]));
        Assert.Null(DriveRows.PhraseBrief(Locale.En, [System]));
    }

    [Fact]
    public void S22188_rolled_up_the_bar_says_the_trouble_else_how_the_first_drive_stands()
    {
        static string[] Said(IReadOnlyList<IReadOnlyList<MeterRun>> words) => [.. words.Select(w => string.Concat(w.Select(r => r.Text)))];
        var trouble = DriveRows.Rolled(Locale.En, [System, Games, Games with { Root = "E:\\" }]);
        Assert.Equal(["2 almost full", "2 full"], Said(trouble.Words));
        Assert.All(trouble.Words, w => Assert.Equal(ColourRole.Critical, Assert.Single(w).Role));

        var calm = DriveRows.Rolled(Locale.En, [Share, Disc, System, Data]);
        Assert.Equal([$"C: {Formatting.Bytes(Locale.En, System.Free)} free", "C: 55%"], Said(calm.Words));
        Assert.Equal(calm.Words.Count, calm.Held.Count);
        Assert.Equal([$"H: {Formatting.Bytes(Locale.En, Disc.Total)}"], Said(DriveRows.Rolled(Locale.En, [Share, Disc]).Words));
        Assert.Empty(DriveRows.Rolled(Locale.En, [Share]).Words);
        Assert.Empty(DriveRows.Rolled(Locale.En, []).Words);
    }

    [Fact]
    public void S22187_more_waits_until_the_space_stands_whole_for_the_whole_list_and_by_the_width_alone()
    {
        static bool Says(double width, params DriveEntry[] drives) => DriveRows.Roomy(Locale.En, drives, ItemStyle.List, width, Core.Tests.ListWalk.Measure);
        Assert.Equal((false, true), (Says(250, System), Says(400, System)));
        for (var width = 240; width <= 800; width += 10)
        {
            Assert.Equal(Says(width, System) && Says(width, Games), Says(width, System, Games, Disc, Share));
            Assert.Equal(Says(width, System), Says(width, System with { Free = 1 * Gb }));
        }

        Assert.Null(DriveRows.Of(Locale.En, System, ItemStyle.List, new DiskRates(5 * Mb, 0), roomy: false).Lines!.Third!.Right);

        // A Dense item without its bar warns by its figure.
        var barless = DriveRows.Of(Locale.En, Games, ItemStyle.DenseList, roomy: false);
        Assert.Equal((null, "95", ColourRole.Critical), (barless.Bar, barless.End!.Value, barless.End.Role));

        // In two columns an item is as wide as its column.
        Assert.Equal((500, 494), (DriveRows.ItemWidth(500, DriveRows.Shape([], ItemStyle.List)), DriveRows.ItemWidth(1000, DriveRows.Shape([], ItemStyle.ColumnList))));
    }

    [Fact]
    public void S22163_a_tables_rates_keep_their_columns_width_and_what_a_drive_has_not_stays_empty()
    {
        var fields = DriveRows.Fields(Locale.En);
        Assert.Equal(["Drive", "Full", "Free", "Size", "Read", "Write", "File system"], fields.Select(f => f.Title));
        Assert.DoesNotContain(DriveRows.Fields(Locale.En, counted: false), f => f.Cell is 2 or 3);
        var cells = DriveRows.Of(Locale.En, Games, ItemStyle.Table, new DiskRates(3.4 * Mb, 0)).Cells;
        Assert.Equal(fields.Count(f => f.Cell >= 0), cells.Count);
        Assert.Equal([Formatting.Bytes(Locale.En, Games.Free), Formatting.Bytes(Locale.En, Games.Total), "3.4 MB/s", "", "NTFS"], cells.Select(c => c.Text));
        Assert.All(fields.Where(f => f.Cell is 2 or 3), f => Assert.Equal(MeterWords.RateHeld(Locale.En), f.Hold));
        Assert.All(DriveRows.Of(Locale.En, Share, ItemStyle.Table).Cells, c => Assert.Empty(c.Text));
    }

    [Fact]
    public void S22161_the_rates_are_read_for_this_pcs_drives_never_for_network_drives()
    {
        Assert.Equal([FeedKey.Create(SystemSource.DiskActivity)], new DrivesConfig().SystemWants("C:\\").Feeds);
        Assert.Empty(new DrivesConfig { Shows = DrivesShows.NetworkDrives }.SystemWants("C:\\").Feeds);
    }

    [Fact]
    public void S22710_WR193_the_owners_list_types_come_first_and_a_new_list_is_the_first_of_them()
    {
        IItemListLayout config = new DrivesConfig();
        Assert.Equal([ItemStyle.Cells, ItemStyle.Lines, ItemStyle.Standing, ItemStyle.Columns, ItemStyle.Table, ItemStyle.List, ItemStyle.RowList, ItemStyle.Grid], config.Kinds.Select(k => (ItemStyle)k.Value));
        Assert.Equal(ItemStyle.Cells, config.Arrangement);
    }

    [Theory]
    [InlineData(ItemStyle.Cells)]
    [InlineData(ItemStyle.Lines)]
    [InlineData(ItemStyle.Standing)]
    [InlineData(ItemStyle.Columns)]
    public void S22714_a_drives_figure_is_how_full_it_is_and_its_detail_what_is_free(ItemStyle style)
    {
        var item = DriveRows.Of(Locale.En, Games, style);
        var end = ItemRows.EndOf(item, [])!;
        Assert.Equal((ItemEndKind.Reading, "95", ColourRole.Critical), (end.Kind, end.Value, end.Role));
        Assert.Contains("free", item.Facts![0].Text, StringComparison.Ordinal);
        Assert.NotNull(item.Bar);
    }
}
