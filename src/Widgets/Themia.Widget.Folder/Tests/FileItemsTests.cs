using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Folder.Tests;

/// <summary>[S-22200]..[S-22206] What a file list says of its files, in every item size, and over them.</summary>
public sealed class FileItemsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);

    private static readonly FileFacts Deck = new("18m", "4.6 MB", "Onboarding", "Documents › Onboarding", "10:24 AM", "Online only");

    private static readonly FileFacts Paper = new("Dec 22", "24 KB");

    private static FolderEntry File(string name, double hoursAgo, bool folder = false) => new(name, $@"C:\Root\{name}", folder, 0, Now.AddHours(-hoursAgo), false);

    private static ItemMeasure Measure { get; } = new((text, _) => text.Length * 6, step => step.LineHeight * 0.75);

    private static string[] Said(FileFacts facts, bool scattered, ItemDensity density, double width)
    {
        var item = new Item("x", "Onboarding flow v3", new ItemLead("g", Key: "x"), End: FileItems.End(facts, scattered, density));
        return [.. ItemRows.Lay(item, FileItems.Lines(facts, scattered, density, width), density, width, ItemLayout.RowNatural(density), Measure).Pieces.Select(p => p.Words.Text)];
    }

    [Fact]
    public void S22200_a_file_from_several_folders_says_its_age_its_folder_and_its_size()
    {
        Assert.Equal(["Onboarding flow v3", "18m"], Said(Deck, true, ItemDensity.Compact, 300));
        Assert.Equal(["Onboarding flow v3", "18m", "Onboarding"], Said(Deck, true, ItemDensity.Compact, 400));
        Assert.Equal(["Onboarding flow v3", "18m", "Onboarding", "4.6 MB"], Said(Deck, true, ItemDensity.Dense, 300));
        Assert.Equal(["Onboarding flow v3", "18m", "Documents › Onboarding", "4.6 MB"], Said(Deck, true, ItemDensity.Dense, 400));
        Assert.Equal(["Onboarding flow v3", "18m", "Documents › Onboarding", "4.6 MB · Online only", "10:24 AM"], Said(Deck, true, ItemDensity.Regular, 300));
    }

    [Fact]
    public void S22200_a_folders_file_says_when_it_was_changed_and_its_size()
    {
        Assert.Equal(["Onboarding flow v3", "Dec 22"], Said(Paper, false, ItemDensity.Compact, 300));
        Assert.Equal(["Onboarding flow v3", "Dec 22", "24 KB"], Said(Paper, false, ItemDensity.Compact, 400));
        Assert.Equal(["Onboarding flow v3", "Dec 22", "24 KB"], Said(Paper, false, ItemDensity.Dense, 300));
        Assert.Equal(["Onboarding flow v3", "24 KB", "Dec 22"], Said(Paper, false, ItemDensity.Regular, 300));
        Assert.Equal(["Onboarding flow v3", "Dec 22"], Said(Paper, false, ItemDensity.Dense, 150));
        Assert.Equal(["Onboarding flow v3", "24 KB"], Said(Paper with { Time = "" }, false, ItemDensity.Dense, 150));
        Assert.True(FileItems.End(Paper, false, ItemDensity.Compact)!.Large);
        Assert.False(FileItems.End(Paper, false, ItemDensity.Dense)!.Large);
    }

    [Fact]
    public void S22200_a_clock_that_says_what_the_age_says_is_left_out()
        => Assert.Equal(["Onboarding flow v3", "Dec 12", "Documents › Onboarding", "4.6 MB"], Said(Deck with { Time = "Dec 12", Clock = "Dec 12", Online = "" }, true, ItemDensity.Regular, 300));

    [Theory]
    [InlineData(ItemDensity.Dense)]
    [InlineData(ItemDensity.Regular)]
    public void S22200_a_count_on_its_way_holds_its_line_so_nothing_moves_when_it_comes(ItemDensity density)
    {
        double Name(FileFacts facts)
        {
            var item = new Item("x", "Onboarding", new ItemLead("g", Key: "x"), End: FileItems.End(facts, false, density));
            return ItemRows.Lay(item, FileItems.Lines(facts, false, density, 300), density, 300, ItemLayout.RowNatural(density), Measure).Pieces[0].Box.Y;
        }

        Assert.Equal(Name(Paper with { Size = "14 items" }), Name(Paper with { Size = null }));
    }

    [Fact]
    public void S22200_a_list_takes_columns_only_where_each_says_all_its_items_said_alone()
    {
        foreach (var scattered in new[] { false, true })
        {
            foreach (var density in Enum.GetValues<ItemDensity>())
            {
                string[] before = [];
                for (var width = 300.0; width <= 1600; width += 10)
                {
                    var said = Said(Deck, scattered, density, width / FileItems.Columns(width, scattered, density));
                    Assert.True(before.Length <= said.Length, $"{density} {scattered} {width}: {string.Join('|', before)} then {string.Join('|', said)}");
                    before = said;
                }
            }
        }

        Assert.Equal((1, 2), (FileItems.Columns(790, true, ItemDensity.Dense), FileItems.Columns(800, true, ItemDensity.Dense)));
        Assert.Equal(2, FileItems.Columns(600, false, ItemDensity.Dense));
    }

    [Fact]
    public void S22200_a_folder_says_how_many_items_it_has()
    {
        Assert.Null(FileItems.Items(null, 1000));
        Assert.Equal("Empty", FileItems.Items(0, 1000));
        Assert.Equal("1 item", FileItems.Items(1, 1000));
        Assert.Equal("14 items", FileItems.Items(14, 1000));
        Assert.Equal("999+ items", FileItems.Items(1000, 1000));
    }

    [Theory]
    [InlineData(@"C:\Users\Robin\Documents\Onboarding\a.pptx", @"C:\Users\Robin", "Documents › Onboarding")]
    [InlineData(@"C:\Users\Robin\Documents\a.pptx", @"C:\Users\Robin", "Documents")]
    [InlineData(@"C:\Users\Robin\Documents\Work\2026\Q4\Decks\a.pptx", @"C:\Users\Robin", "2026 › Q4 › Decks")]
    [InlineData(@"D:\Shared\Plans\a.pptx", @"C:\Users\Robin", "D: › Shared › Plans")]
    [InlineData(@"D:\Shared\Plans\a.pptx", @"D:\", "Shared › Plans")]
    public void S22201_a_path_is_its_last_three_folders_below_what_the_list_looks_in(string file, string top, string said)
        => Assert.Equal(said, FilePaths.Below(file, [top]));

    [Fact]
    public void S22202_an_age_goes_through_the_lists_one_formatter_in_every_language()
    {
        foreach (var locale in new[] { Locale.En, Locale.De })
        {
            Assert.Equal(KitText.Compact(locale, Now.AddMinutes(-18), Now), FileTimes.Brief(locale, Now.AddMinutes(-18), Now));
        }

        Assert.Empty(FileTimes.Brief(DateTimeOffset.FromFileTime(0), Now));
    }

    [Fact]
    public void S22202_a_files_parts_stand_by_the_widest_date_and_size_not_by_its_own()
    {
        string[] forms = [.. new[] { Now, Now.AddDays(-100), Now.AddYears(-1) }.Select(at => FolderFormatting.Modified(Locale.En, at, Now))];
        Assert.Equal(["10:42 AM", "Sep 14", "Dec 23, 2025"], forms);

        foreach (var density in Enum.GetValues<ItemDensity>())
        {
            for (var width = 20.0; width <= 800; width += 10)
            {
                var each = forms.SelectMany(form => new[] { "1 KB", "14 items", "999+ items" }.Select(size => Said(
                    new FileFacts(form, size) { Hold = FileTimes.Dates(Locale.En), SizeHold = FileItems.Sizes(Locale.En, folders: true, 1000) }, false, density, width).Length));
                Assert.Single(each.Distinct());
            }
        }
    }

    [Theory]
    [InlineData("*.pptx", "PowerPoint files")]
    [InlineData(".PDF", "PDF files")]
    [InlineData("*.blend", ".blend files")]
    [InlineData("*.pptx; *.pdf", "*.pptx; *.pdf")]
    [InlineData("report*.docx", "report*.docx")]
    [InlineData("*", "*")]
    public void S22203_a_query_for_one_kind_of_file_is_titled_with_its_name(string patterns, string title)
        => Assert.Equal(title, QueryTitle.Of(patterns));

    [Fact]
    public void S22208_a_list_without_files_has_a_word_for_a_card_too_small_for_its_sentence()
    {
        Assert.Equal(["Empty"], FileMessages.Shorter(Locale.En, FolderListingStatus.Empty, folder: true));
        Assert.Equal(["Nothing"], FileMessages.Shorter(Locale.En, FolderListingStatus.Empty, folder: false));
        Assert.Equal(["Missing"], FileMessages.Shorter(Locale.En, FolderListingStatus.NotFound, folder: true));
        Assert.Equal(["Failed"], FileMessages.Shorter(Locale.En, FolderListingStatus.Failed, folder: false));
    }

    [Fact]
    public void S22208_a_failed_list_can_be_read_again_and_one_whose_folder_is_gone_offers_another()
    {
        Assert.Equal(FileWay.Retry, FileMessages.Way(FolderListingStatus.Failed, edits: true));
        Assert.Equal(FileWay.Retry, FileMessages.Way(FolderListingStatus.Failed, edits: false));
        Assert.Equal(FileWay.Choose, FileMessages.Way(FolderListingStatus.NotFound, edits: true));
        Assert.Equal(FileWay.None, FileMessages.Way(FolderListingStatus.NotFound, edits: false));
        Assert.Equal(FileWay.None, FileMessages.Way(FolderListingStatus.Loading, edits: true));
        Assert.Equal(FileWay.None, FileMessages.Way(FolderListingStatus.Empty, edits: true));
    }

    [Fact]
    public void S22204_the_phrase_counts_what_was_changed_today_and_says_nothing_of_a_day_without_a_change()
    {
        Assert.Equal(2, FilePhrases.Today([File("a", 0.3), File("b", 5, folder: true), File("d", 80)], Now));
        Assert.Equal("7 changed today", FilePhrases.Changed(7));
        Assert.Empty(FilePhrases.Changed(0));
    }

    [Fact]
    public void S22204_a_querys_phrase_is_how_many_files_in_how_many_folders()
    {
        Assert.Equal("8 in 3 folders", FilePhrases.Found("8", ["a", "b", "c"]));
        Assert.Equal("8+ in Documents", FilePhrases.Found("8+", ["Documents"]));
    }
}
