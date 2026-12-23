using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.RecycleBin.Tests;

/// <summary>[S-21692] [S-21693] What the Recycle Bin's card says, and which items it lists.</summary>
public sealed class BinFactsTests
{
    private const long Mb = 1024 * 1024;

    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 0, TimeSpan.FromHours(1));

    private static RecycleBinItem Item(string name, long size, double hoursAgo = 24, bool folder = false)
        => new(name, name, "Downloads", size, Now.AddHours(-hoursAgo), folder);

    [Fact]
    public void S21692_says_the_size_the_count_and_the_oldest()
    {
        var words = BinFacts.Words(Locale.En, new RecycleBinState(37, 1_288_490_189), [Item("a.txt", 10), Item("b.txt", 10, hoursAgo: 24 * 41)], Now);

        Assert.Equal(("1.2", " GB", "37 items", "1.2"), (words.Value, words.Unit, words.Count, words.Least));
        Assert.Equal("Oldest from Nov 12", words.Oldest);
        Assert.Equal(words.Oldest, words.Cause);
        Assert.Equal((2, false), (words.Rows, words.Quiet));
        Assert.Equal("1 item", BinFacts.Words(Locale.En, new RecycleBinState(1, 10), null, Now).Count);
    }

    [Theory]
    [InlineData(57L * Mb, "57", " MB")]
    [InlineData(99L * Mb, "99", " MB")]
    [InlineData(640L * Mb, "0.6", " GB")]
    [InlineData(1023L * Mb, "1.0", " GB")]
    [InlineData(1024L * Mb, "1.0", " GB")]
    [InlineData(500L, "0.5", " KB")]
    [InlineData(42L, "42", " B")]
    public void S21692_the_least_size_has_two_digits_at_most_three_are_said_in_the_next_unit(long bytes, string value, string unit)
    {
        var words = BinFacts.Words(Locale.En, new RecycleBinState(3, bytes), null, Now);
        Assert.Equal((value, unit), (words.Least, words.LeastUnit));
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21692_S21693_sizes_counts_dates_and_ages_are_the_apps_own_wording(Locale locale)
    {
        var item = Item("a.mp4", 640 * Mb, hoursAgo: 72);
        var words = BinFacts.Words(locale, new RecycleBinState(1234, 1_288_490_189), [item], Now);
        var day = LocaleFormat.Date(locale, DateOnly.FromDateTime(item.DeletedAt.DateTime), DateStyle.MonthDayShort);

        Assert.Equal(Formatting.Bytes(locale, 1_288_490_189), words.Value + words.Unit);
        Assert.Equal(RecycleBinStr.RecycleBin_Items.Plural(locale, 1234), words.Count);
        Assert.EndsWith(day, words.Oldest, StringComparison.Ordinal);
        var large = BinRows.Largest(locale, item, Now);
        Assert.Equal((Formatting.Bytes(locale, item.Size), day), (large.End!.Value + large.End.Unit, large.Lines!.Second!.Right!.Text));
        Assert.Equal(KitText.Compact(locale, item.DeletedAt, Now), BinRows.Last(locale, item, Now).End!.Value);
    }

    [Fact]
    public void S21692_an_empty_bin_says_so_and_never_0_B_one_not_counted_yet_that_it_is_counting()
    {
        var empty = BinFacts.Words(Locale.En, new RecycleBinState(0, 0), [], Now);
        Assert.Equal(("Empty", "", "", "0", true), (empty.Value, empty.Unit, empty.Count, empty.Least, empty.Quiet));

        var counting = BinFacts.Words(Locale.En, null, null, Now);
        Assert.Equal(("Counting…", "", "", "", true), (counting.Value, counting.Unit, counting.Count, counting.Least, counting.Quiet));
    }

    [Fact]
    public void S21692_counted_and_not_listed_yet_there_is_no_context()
    {
        var words = BinFacts.Words(Locale.En, new RecycleBinState(37, 100), null, Now);
        Assert.Equal(("", "", 0), (words.Cause, words.Oldest, words.Rows));
    }

    [Theory]
    [InlineData(33, null)]
    [InlineData(34, "Big is a third of it")]
    [InlineData(44, "Big is a third of it")]
    [InlineData(45, "Big is half of it")]
    [InlineData(59, "Big is half of it")]
    [InlineData(60, "Big is most of it")]
    [InlineData(99, "Big is most of it")]
    public void S21692_the_cause_is_the_largest_item_from_a_third_up(int share, string? said)
    {
        var rest = Enumerable.Range(0, 100 - share).Select(i => Item($"r{i}.txt", Mb));
        Assert.Equal(said, BinFacts.Cause(Locale.En, [.. rest, Item("Big.mp4", share * Mb)], 100 * Mb));
    }

    [Fact]
    public void S21692_no_cause_among_fewer_than_two_nor_of_items_without_a_size_and_a_share_is_never_over_the_whole()
    {
        Assert.Null(BinFacts.Cause(Locale.En, [], 100));
        Assert.Null(BinFacts.Cause(Locale.En, [Item("a.txt", 100)], 100));
        Assert.Null(BinFacts.Cause(Locale.En, [Item("a.txt", 0), Item("b.txt", 0)], 0));

        // The shell's sum is behind the records: a quarter of them all, not all of the sum.
        Assert.Null(BinFacts.Cause(Locale.En, [Item("a", 10), Item("b", 10), Item("c", 10), Item("d", 10)], 10));
    }

    [Fact]
    public void S21692_the_oldest_of_another_year_says_its_year()
        => Assert.Equal("Oldest from Dec 24, 2025", BinFacts.Oldest(Locale.En, [Item("a", 1, hoursAgo: 24 * 364)], Now));

    [Fact]
    public void S21693_the_largest_first_alike_the_one_deleted_last_then_by_name()
    {
        var items = new[] { Item("b", 5, 10), Item("old", 5, 90), Item("a", 5, 10), Item("folder", 900, 200, folder: true), Item("none", 0, 1) };
        Assert.Equal(["folder", "a", "b", "old", "none"], BinFacts.Largest(items).Select(i => i.Name));
        Assert.Equal(["none", "a", "b", "old", "folder"], BinFacts.Latest(items).Select(i => i.Name));
    }

    [Theory]
    [InlineData(1, 5, 1, 0)]
    [InlineData(2, 5, 1, 1)]
    [InlineData(5, 5, 3, 2)]
    [InlineData(37, 6, 6, 31)]
    [InlineData(37, 0, 1, 36)]
    public void S21693_the_two_lists_hold_every_item_once_the_largest_at_most_half(int count, int fit, int largest, int last)
    {
        var items = Enumerable.Range(1, count).Select(i => Item($"i{i}", i, hoursAgo: i)).ToList();
        var split = BinFacts.Split(items, fit);

        Assert.Equal((largest, last), (split.Largest.Count, split.Last.Count));
        Assert.Equal(count, split.Largest.Concat(split.Last).DistinctBy(i => i.Id).Count());
        Assert.True(split.Last.Count == 0 || split.Largest.Min(i => i.Size) > split.Last.Max(i => i.Size));
    }

    [Fact]
    public void S21693_a_row_says_the_size_or_the_age_at_its_end_and_the_folder_under_its_name()
    {
        var item = Item("Lisbon offsite.mp4", 640 * Mb, hoursAgo: 72);
        static (string, string, string, string?) Said(Item row) => (row.Title, row.End!.Value + row.End.Unit, row.Lines!.Second!.Left[0].Text, row.Lines.Second.Right?.Text);
        Assert.Equal(("Lisbon offsite", "640 MB", "Downloads", "Dec 20"), Said(BinRows.Largest(Locale.En, item, Now)));
        Assert.Equal(("Lisbon offsite", "3d", "Downloads", "640 MB"), Said(BinRows.Last(Locale.En, item, Now)));

        // No recorded size: none said, on either line.
        var none = Item("a.txt", 0);
        Assert.Null(BinRows.Largest(Locale.En, none, Now).End);
        Assert.Null(BinRows.Last(Locale.En, none, Now).Lines!.Second!.Right);
    }

    [Fact]
    public void S21693_one_list_has_them_all_by_size_two_part_them_and_none_is_longer_than_its_cap()
    {
        var items = Enumerable.Range(1, 500).Select(i => Item($"i{i}", i, hoursAgo: i)).ToList();
        var one = BinRows.Of(Locale.En, items, null, Now);
        Assert.Equal((BinRows.Most, 0, "i500"), (one.Largest.Count, one.Last.Count, one.Largest[0].Title));

        var two = BinRows.Of(Locale.En, items, 4, Now);
        Assert.Equal((4, BinRows.Most, "i1"), (two.Largest.Count, two.Last.Count, two.Last[0].Title));
    }

    [Fact]
    public void S21693_a_name_without_its_extension_but_a_folders_whole()
    {
        Assert.Equal("Report v2.1", BinFacts.Name(Item("Report v2.1.docx", 1)));
        Assert.Equal("Release 4.1", BinFacts.Name(Item("Release 4.1", 1, folder: true)));
        Assert.Equal(".gitignore", BinFacts.Name(Item(".gitignore", 1)));
    }

    [Fact]
    public void S21697_the_sample_is_the_sample_days_37_items_and_no_more_than_its_size()
    {
        var items = BinSample.Items();
        Assert.Equal(BinSample.State.Items, items.Count);
        Assert.True(items.Sum(i => i.Size) <= BinSample.State.Bytes);
        Assert.Equal("Lisbon offsite is half of it", BinFacts.Cause(Locale.En, items, BinSample.State.Bytes));
    }
}
