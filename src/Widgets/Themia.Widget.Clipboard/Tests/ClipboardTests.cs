using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Clipboard.Tests;

/// <summary>[S-1440] [S-1441] [S-1442] [S-1443] The clipboard's capacity, its previews, how a row is marked and its ladder. Moved with the widget from Core's TrackersLayoutTests; the ladder is on the family's rows.</summary>
public sealed class ClipboardTests
{
    // The size tiers' slots (card less a 36 header).


    [Fact]
    public void S1440_capacity_is_1_to_200_default_50()
    {
        Assert.Equal(1, ClipboardHistory.MinCapacity);
        Assert.Equal(200, ClipboardHistory.MaxCapacity);
        Assert.Equal(50, new ClipboardConfig().EffectiveCapacity);
        Assert.Equal(200, new ClipboardConfig { Capacity = 500 }.EffectiveCapacity);
        Assert.Equal(1, new ClipboardConfig { Capacity = 0 }.EffectiveCapacity);
    }

    [Fact]
    public void S1441_a_rows_preview_is_the_entry_on_one_line()
        => Assert.Equal("line one line two", ClipboardFormatting.Preview("line one\n  line   two\n", 120));

    [Theory]
    [InlineData("https://example.com/a?b=1", ClipboardContent.Link)]
    [InlineData("anna@example.org", ClipboardContent.Email)]
    [InlineData("#60cdff", ClipboardContent.Colour)]
    [InlineData("rgb(1, 2, 3)", ClipboardContent.Colour)]
    [InlineData("123", ClipboardContent.Number)]
    [InlineData("-1,234.5", ClipboardContent.Number)]
    [InlineData("NaN", ClipboardContent.Text)]
    [InlineData("cafe00", ClipboardContent.Text)]
    [InlineData("two\nlines", ClipboardContent.Lines)]
    [InlineData("hello world", ClipboardContent.Text)]
    [InlineData("a@b", ClipboardContent.Text)]
    [InlineData("C:\\Windows", ClipboardContent.Text)]
    public void S1442_entries_are_classified_conservatively(string text, ClipboardContent expected)
        => Assert.Equal(expected, ClipboardLayout.Classify(text));

    [Fact]
    public void S1442_a_colour_entry_yields_its_swatch()
    {
        Assert.True(ClipboardLayout.TryColour(" #ff0000 ", out var red));
        Assert.Equal(new RgbColor(255, 0, 0), red);
        Assert.False(ClipboardLayout.TryColour("ff0000", out _));
    }

    [Fact]
    public void S11405_a_new_clipboard_is_seven_one_line_entries_with_their_time()
    {
        var config = new ClipboardConfig();
        var choices = ((Themia.Sdk.Kit.IKitConfig)config).Choices;
        Assert.Equal(Themia.Sdk.Kit.KitRowsChoice.Of(7, Themia.Sdk.Items.ItemDensity.Compact), choices.Rows);
        Assert.Equal(Themia.Sdk.Kit.KitShow.Lead | Themia.Sdk.Kit.KitShow.When, choices.Shows);
        Assert.Equal(new Themia.Sdk.SizeDip(300, HeadLayout.NaturalBand + (7 * 30)), new ClipboardModule().Descriptor.Sizing(config).Natural);
        Assert.Equal(2, ((Themia.Sdk.Kit.IKitConfig)new ClipboardConfig { Density = Themia.Sdk.Items.ItemDensity.Regular }).Choices.Rows.Lines);
        Assert.Equal(HeadLayout.NaturalBand + (7 * 60), new ClipboardModule().Descriptor.Sizing(new ClipboardConfig { Density = Themia.Sdk.Items.ItemDensity.Regular }).Natural.Height);
        Assert.Equal(Themia.Sdk.Kit.KitShow.Lead, new ClipboardConfig { HiddenParts = [Themia.Core.Model.ClipboardPart.Timestamp] }.Shows);
    }

    [Fact]
    public void S20431_the_search_finds_an_entry_by_its_words_whatever_their_case_and_its_lines()
    {
        var now = new DateTimeOffset(2026, 11, 12, 10, 42, 0, TimeSpan.Zero);
        string[] texts = ["Room 4.12", "Uferweg 12\n8008 Zürich\nSwitzerland", "Please find the signed contract attached."];
        KitItem[] items = [.. texts.Select((text, i) => ClipboardSpec.Item(new ClipboardEntry(text, now), i == 0, Locale.En))];

        Assert.Equal([ClipboardSpec.Id(texts[1])], KitSearch.Found(items, "zürich uferweg").Select(i => i.Id));
        Assert.Equal([ClipboardSpec.Id(texts[2])], KitSearch.Found(items, "CONTRACT").Select(i => i.Id));
        Assert.Empty(KitSearch.Found(items, "invoice"));
    }

    [Fact]
    public void S20431_the_search_reads_the_whole_entry_and_not_its_caption()
    {
        // Failed first: a word past the row's 120 characters found nothing, and "characters" found every entry.
        var text = string.Concat(Enumerable.Repeat("lorem ipsum ", 80)) + "signature";
        var items = KitItems.Clean([ClipboardSpec.Item(new ClipboardEntry(text, DateTimeOffset.UnixEpoch), current: true, Locale.En)]);
        Assert.Contains("characters", items[0].Tooltip, StringComparison.Ordinal);
        Assert.Single(KitSearch.Found(items, "signature"));
        Assert.Empty(KitSearch.Found(items, "characters"));
    }

    private static KitItem Entry(string text, bool current = false, ItemDensity density = ItemDensity.Compact)
        => ClipboardSpec.Item(new ClipboardEntry(text, DateTimeOffset.UnixEpoch), current, Locale.En, density);

    [Fact]
    public void S22105_a_copied_text_keeps_one_column_at_every_width()
        => Assert.Equal(1, ItemLayout.Columns(1400, ClipboardSpec.Spec.Flow, ClipboardSpec.Spec.ColumnLeast));

    [Theory]
    [InlineData("https://themia.app/download", "themia.app/download")]
    [InlineData("http://nas.local/share", "http://nas.local/share")]
    [InlineData("https://", "https://")]
    [InlineData("see https://themia.app", "see https://themia.app")]
    public void S22105_a_link_leaves_out_what_every_link_starts_with(string text, string said)
        => Assert.Equal(said, Entry(text).Title);

    [Fact]
    public void S22105_compact_is_one_line_regular_the_texts_first_two()
    {
        const string Address = "Uferweg 12\r\n\r\n  8008 Zürich\nSwitzerland";
        Assert.Equal(("Uferweg 12 8008 Zürich Switzerland", null), (Entry(Address).Title, Entry(Address).Preview));
        var two = Entry(Address, density: ItemDensity.Regular);
        Assert.Equal(("Uferweg 12", "8008 Zürich"), (two.Title, two.Preview));
        var lines = ClipboardSpec.Lines(two, ItemDensity.Regular);
        Assert.Equal((true, true, "8008 Zürich", null), (lines.Sentence, lines.EndLast, lines.Second!.Left[0].Text, lines.Third));
        Assert.Null(ClipboardSpec.Lines(Entry("One line", density: ItemDensity.Regular), ItemDensity.Regular).Second);
    }

    [Fact]
    public void S22105_only_the_entry_on_the_clipboard_now_says_it_is_ready_to_paste()
    {
        Assert.Equal("Ready to paste", ClipboardSpec.Lines(Entry("a", current: true), ItemDensity.Compact).Also?.Text);
        Assert.Equal("Ready to paste", ClipboardSpec.Lines(Entry("a", current: true), ItemDensity.Regular).Third?.Left[0].Text);
        Assert.Null(ClipboardSpec.Lines(Entry("a"), ItemDensity.Compact).Also);
        Assert.Null(ClipboardSpec.Lines(Entry("a"), ItemDensity.Regular).Third);
    }

    [Fact]
    public void S22105_a_stored_dense_draws_compact_and_stays_stored()
    {
        var config = new ClipboardConfig { Density = ItemDensity.Dense };
        Assert.Empty(config.Repair());
        Assert.Equal((ItemDensity.Dense, (ItemDensity?)ItemDensity.Compact), (config.Density, config.RowsShown.Density));
    }

    [Fact]
    public void S22107_the_small_forms_say_the_text_on_the_clipboard_now_and_no_count()
    {
        var now = DateTimeOffset.UnixEpoch.AddMinutes(2);
        var face = ClipboardSpec.Face(Locale.En, [Entry("Meet at ten", current: true), Entry("older")], now, ItemDensity.Regular, ages: true, "x");
        Assert.Null(ClipboardSpec.Face(Locale.En, [Entry("Meet at ten", current: true)], now, ItemDensity.Compact, ages: true, "x").First!.Second);
        Assert.Null(face.Answer);
        Assert.Equal(("Meet at ten", "2m", "Ready to paste", true), (face.First!.Name, face.First.End!.Text, face.First.Second!.Text, face.First.Strong));
        Assert.Equal(("older", "x"), (Assert.Single(face.Others), face.Glyph));
        Assert.Null(ClipboardSpec.Face(Locale.En, [], now, ItemDensity.Compact, ages: true, "x").First);
    }

    [Fact]
    public void S22106_only_a_colour_has_a_lead_also_when_it_is_the_current_one()
    {
        Assert.Equal((KitLeadKind.Icon, "colour:#60CDFF"), (Entry("#60cdff", current: true).Lead.Kind, Entry("#60cdff", current: true).Lead.Value));
        Assert.Equal(ItemLeadKind.Mark, ClipboardSpec.Lines(Entry("#60cdff"), ItemDensity.Compact).Lead);
        foreach (var text in new[] { "https://themia.app", "123", "hello", "two\nlines" })
        {
            Assert.Equal((KitLeadKind.None, ItemLeadKind.None), (Entry(text).Lead.Kind, ClipboardSpec.Lines(Entry(text), ItemDensity.Compact).Lead));
        }
    }

    [Fact]
    public void S20430_a_hidden_head_takes_no_room()
    {
        var hidden = new ClipboardConfig { Head = new HeadConfig { Place = HeadPlace.Hidden } };
        var sizing = new ClipboardModule().Descriptor.Sizing(hidden);
        Assert.Equal(7 * 30d, sizing.Natural.Height);
    }

    [Fact]
    public void S20010_the_card_takes_one_entry_and_up_no_rows_are_stored_and_an_unknown_density_is_repaired()
    {
        var sizing = new ClipboardModule().Descriptor.Sizing(new ClipboardConfig());
        Assert.Equal(HeadLayout.NaturalBand + (7 * 30), sizing.Natural.Height);

        // [S-19929] The rows are the card's: none are in the file.
        Themia.Sdk.Kit.IKitRows rows = new ClipboardConfig();
        Assert.Equal(7, rows.Rows);
        Assert.DoesNotContain("\"rows\"", System.Text.Json.JsonSerializer.Serialize((ClipboardConfig)rows, ClipboardJsonContext.Default.ClipboardConfig), StringComparison.Ordinal);

        var wild = new ClipboardConfig { Density = (Themia.Sdk.Items.ItemDensity)5 };
        Assert.Single(wild.Repair());
        Assert.Equal(Themia.Sdk.Items.ItemDensity.Compact, ((ClipboardConfig)wild.Clone()).Density);
        Assert.Equal(Themia.Sdk.Items.ItemDensity.Regular, ((ClipboardConfig)new ClipboardConfig { Density = Themia.Sdk.Items.ItemDensity.Regular }.Clone()).Density);
    }

    [Fact]
    public void S1441_an_entrys_id_is_a_short_fingerprint_of_its_text()
    {
        var longText = new string('x', 10_000);
        Assert.Equal(ClipboardSpec.Id("Room 4.12"), ClipboardSpec.Id("Room 4.12"));
        Assert.NotEqual(ClipboardSpec.Id("Room 4.12"), ClipboardSpec.Id("Room 4.13"));
        Assert.True(ClipboardSpec.Id(longText).Length <= Themia.Sdk.Kit.KitBounds.Id);
        Assert.DoesNotContain("Room", ClipboardSpec.Id("Room 4.12"), StringComparison.Ordinal);
    }

    [Fact]
    public void S1444_an_entry_copies_back_first_and_its_copy_is_the_primary_action()
    {
        var actions = ClipboardSpec.Actions("secret");
        Assert.Same(actions[0], Themia.Sdk.Kit.KitMenu.Primary(actions));
        Assert.Equal("secret", actions[0].Text);
        Assert.Equal(Themia.Sdk.Kit.KitActionKind.Delete, actions[1].Kind);
        Assert.Empty(ClipboardSpec.Actions(null));
        Assert.True(ClipboardSpec.Spec.ClickRuns);
    }
}
