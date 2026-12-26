using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Email.Tests;

/// <summary>[S-16971] Mail on the item base: a message as an item, its sizes and its config's shape.</summary>
public sealed class EmailItemTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 12, 10, 42, 0, TimeSpan.Zero);

    private static KitItem Message(bool unread, string? preview = "See the attached deck.")
        => new("m1", "Dana Ruiz", "Quarterly numbers", preview, When: KitWhen.Instant(Now.AddMinutes(-21)), Emphasis: unread, Badges: [new KitBadge("Work")], Tooltip: "Dana");

    private static Item Drawn(KitItem message, ItemDensity density = ItemDensity.Dense, EmailConfig? config = null, string? address = "dana@example.com", bool merged = false)
    {
        config ??= new EmailConfig();
        config.Density = density;
        return MailSpec.Base(message, config, Now, Locale.En, address, merged);
    }

    [Fact]
    public void S22040_S16971_a_message_is_its_sender_its_subject_its_first_words_and_its_age()
    {
        var item = Drawn(Message(unread: true));

        Assert.Equal(("Dana Ruiz", "Quarterly numbers"), (item.Title, item.Subtitle));
        Assert.Equal(new ItemLead(Themia.App.Shell.Glyphs.Mail, Monogram: "DR"), item.Lead);
        Assert.Equal(ItemEnd.Age(Locale.En, Now.AddMinutes(-21), Now), item.End);
        Assert.Equal(ItemLeadKind.Person, item.Lines!.Lead);
    }

    [Fact]
    public void S22040_a_larger_item_size_says_more_of_the_message()
    {
        var compact = Drawn(Message(true), ItemDensity.Compact).Lines!;
        Assert.Equal("Quarterly numbers", compact.Also!.Text);
        Assert.Null(compact.Second);

        var dense = Drawn(Message(true)).Lines!;
        Assert.Equal(("Quarterly numbers", "See the attached deck."), (dense.Second!.Left.Single().Text, dense.Second.After!.Text));
        Assert.Null(dense.Third);

        var regular = Drawn(Message(true), ItemDensity.Regular).Lines!;
        Assert.Equal(("Quarterly numbers", "See the attached deck."), (regular.Second!.Left.Single().Text, regular.Third!.Left.Single().Text));
        Assert.Null(regular.Second.After);
    }

    [Fact]
    public void S22040_S2270_unread_is_told_by_weight_and_role_alone()
    {
        foreach (var density in ItemDensities.All)
        {
            var (unread, read) = (Drawn(Message(true), density), Drawn(Message(false), density));
            Assert.Equal((true, false, false, true), (unread.Strong, unread.Muted, read.Strong, read.Muted));

            static ColourRole Subject(ItemLines lines) => (lines.Also ?? lines.Second!.Left.Single()).Runs.Single().Role;
            Assert.Equal((ColourRole.TextPrimary, ColourRole.TextSecondary), (Subject(unread.Lines!), Subject(read.Lines!)));

            // The same words on the same lines: nothing else tells them apart.
            Assert.Equal((unread.Lines!.Second is null, unread.Lines.Third is null, unread.Lead, unread.End), (read.Lines!.Second is null, read.Lines.Third is null, read.Lead, read.End));
        }

        ColourRole Words(bool unread) => Drawn(Message(unread), ItemDensity.Regular).Lines!.Third!.Left.Single().Runs.Single().Role;
        Assert.Equal((ColourRole.TextSecondary, ColourRole.TextTertiary), (Words(true), Words(false)));
    }

    [Fact]
    public void S22041_in_a_wide_card_the_address_stands_under_the_sender_and_the_first_words_under_the_subject()
    {
        var wide = Drawn(Message(true)).Lines!.Wide!;
        Assert.Equal(("Quarterly numbers", "dana@example.com", "See the attached deck."), (wide.Text.Text, wide.Under!.Text, wide.Words!.Text));

        // A sender without a name is its address: said once.
        Assert.Null(Drawn(Message(true) with { Title = "dana@example.com" }).Lines!.Wide!.Under);
        Assert.Null(Drawn(Message(true), address: null).Lines!.Wide!.Under);
    }

    [Fact]
    public void S22044_the_account_stands_before_the_age_only_where_several_are_read()
    {
        static (string? Before, string? End) Says(Item item) => (item.Lines!.Before?.Text, item.End?.Value);
        Assert.Equal(("Work ·", "21m"), Says(Drawn(Message(true), merged: true)));
        Assert.Equal((null, "21m"), Says(Drawn(Message(true))));
        Assert.Equal((null, "21m"), Says(Drawn(Message(true), config: new EmailConfig { HiddenParts = [ItemPart.Note] }, merged: true)));

        // In a wide card it stands under the sender, in the address's place.
        Assert.Equal("Work", Drawn(Message(true), merged: true).Lines!.Wide!.Under!.Text);

        // A table has a column for each.
        var row = Drawn(Message(true), config: new EmailConfig { Style = ItemStyle.Table }, merged: true);
        Assert.Equal(("Work", "21m"), (row.Note, row.End!.Value));
        Assert.Empty(Drawn(Message(true), config: new EmailConfig { Style = ItemStyle.Table }).Note);

        // A message without a date says its account alone, never a dot at an end.
        Assert.Equal((null, "Work"), Says(Drawn(Message(true) with { When = null }, merged: true)));
        Assert.Null(Drawn(Message(true) with { When = null }).End);
    }

    [Fact]
    public void S22044_a_wider_item_never_says_less()
    {
        var measure = new ItemMeasure((text, step) => Math.Ceiling(text.Length * step.FontSize * 0.5), step => step.LineHeight * 0.75);
        foreach (var density in ItemDensities.All)
        {
            var item = Drawn(Message(true), density, merged: true);
            string[] said = [];
            for (var width = 110d; width <= 800; width += 10)
            {
                string[] now = [.. ItemRows.Lay(item, item.Lines!, density, width, ItemLayout.RowNatural(density), measure).Pieces.Select(p => p.Words.Text.TrimEnd(' ', '·')).Where(t => t.Length > 0)];
                Assert.True(!said.Except(now).Any(), $"{density} at {width}: {string.Join(", ", said.Except(now))} left");
                Assert.Equal(now.Distinct().Count(), now.Length);
                said = now;
            }
        }
    }

    [Fact]
    public void S22044_what_an_item_says_never_follows_the_length_of_its_name_or_its_age()
    {
        var measure = new ItemMeasure((text, step) => Math.Ceiling(text.Length * step.FontSize * 0.5), step => step.LineHeight * 0.75);
        foreach (var density in ItemDensities.All)
        {
            var (brief, full) = (Drawn(Message(true) with { Title = "Al" }, density, merged: true), Drawn(Message(true) with { Title = "Alexandra Montgomery-Whitfield", When = KitWhen.Instant(Now.AddDays(-20)) }, density, merged: true));
            var held = Math.Max(ItemRows.EndWide(brief.End, measure), ItemRows.EndWide(full.End, measure));
            for (var width = 110d; width <= 800; width += 10)
            {
                // The text behind a name on one line is what the name leaves ([S-21592]).
                ItemPieceAt[] Parts(Item item) => [.. ItemRows.Lay(item, item.Lines!, density, width, ItemLayout.RowNatural(density), measure, held: held).Pieces.Select(p => p.At).Where(p => p != ItemPieceAt.Also).Order()];
                Assert.True(Parts(brief).SequenceEqual(Parts(full)), $"{density} at {width}: {string.Join(", ", Parts(brief))} against {string.Join(", ", Parts(full))}");
            }
        }
    }

    [Fact]
    public void S22044_a_compact_line_gives_its_room_to_the_subject_before_the_account()
    {
        var measure = new ItemMeasure((text, step) => Math.Ceiling(text.Length * step.FontSize * 0.5), step => step.LineHeight * 0.75);
        var item = Drawn(Message(true), ItemDensity.Compact, merged: true);
        ItemPieceAt[] Parts(double width) => [.. ItemRows.Lay(item, item.Lines!, ItemDensity.Compact, width, ItemLayout.RowNatural(ItemDensity.Compact), measure).Pieces.Select(p => p.At)];

        // Never the account without the subject; the account from where a name of 32 letters stays whole beside it (root [S-21612]).
        for (var width = 110d; width <= 800; width += 10)
        {
            Assert.True(!Parts(width).Contains(ItemPieceAt.Before) || Parts(width).Contains(ItemPieceAt.Also) || width >= ItemRows.WideFrom, $"the account alone at {width}");
        }

        var from = (3 * FamilySpace.Inset) + ItemRows.NameWhole + measure.Of(item.Lines!.Before, FamilyType.Caption) + FamilySpace.S1 + ItemRows.EndWide(item.End, measure);
        Assert.DoesNotContain(ItemPieceAt.Before, Parts(from - 1));
        Assert.Contains(ItemPieceAt.Before, Parts(from));
    }

    [Fact]
    public void S22050_a_stored_style_no_longer_offered_draws_the_list()
    {
        // The kinds of list Mail had, and what no build ever wrote: a load repairs each ([S-6004]) and a List is drawn.
        foreach (var style in Enum.GetValues<ItemStyle>().Append((ItemStyle)(-1)).Append((ItemStyle)99).Where(s => s != ItemStyle.Table))
        {
            var stored = new EmailConfig { Style = style };
            WidgetStyles.Repair(stored);
            stored.Repair();
            Assert.Equal((ItemStyle.List, ItemStyle.DenseList), (((IItemListLayout)stored).Kind, ((IItemList)stored).Arrangement));
        }
    }

    [Fact]
    public void S22045_the_first_words_are_shown_on_a_new_list_and_leave_with_their_switch()
    {
        Assert.Empty(new EmailConfig().HiddenDetails);
        foreach (var density in ItemDensities.All)
        {
            var lines = Drawn(Message(true), density, new EmailConfig { HiddenDetails = [EmailDetail.Preview] }).Lines!;
            Assert.Equal((null, null, null), (lines.Second?.After, lines.Third, lines.Wide!.Words));
        }

        var empty = Drawn(Message(true, preview: null), ItemDensity.Regular).Lines!;
        Assert.Null(empty.Third);
    }

    [Fact]
    public void S22042_a_tables_columns_are_from_date_subject_first_words_and_account()
    {
        Assert.Equal(
            [(ItemPart.Title, -1), (ItemPart.End, -1), (ItemPart.Subtitle, -1), (ItemPart.Subtitle, 0), (ItemPart.Note, -1)],
            MailSpec.Fields(Locale.En, merged: true).Select(f => (f.Part, f.Cell)));
        Assert.Equal([60d, 0d, 96d, 160d, 60d], MailSpec.Fields(Locale.En, merged: true).Select(f => f.Least));

        // One account says none on a message, and the words left out have no column.
        Assert.DoesNotContain(MailSpec.Fields(Locale.En, merged: false), f => f.Part == ItemPart.Note);
        Assert.DoesNotContain(MailSpec.Fields(Locale.En, merged: true, preview: false), f => f.Cell == 0);

        var table = new EmailConfig { Style = ItemStyle.Table };
        Assert.Equal("See the attached deck.", Drawn(Message(true), config: table).Cells.Single().Text);
        table.HiddenDetails = [EmailDetail.Preview];
        Assert.Empty(Drawn(Message(true), config: table).Cells.Single().Text);
    }

    /// <summary>One long name took the column that says what the item is about from every row, at the card's own natural width.</summary>
    [Theory]
    [InlineData(26, "in English")]
    [InlineData(44, "in German")]
    public void S22042_a_table_says_what_it_is_about_beside_the_longest_name(double end, string language)
    {
        var fields = MailSpec.Fields(Locale.En, merged: true);
        double Widest(ItemField field) => field switch
        {
            { Part: ItemPart.Title } => 260,
            { Part: ItemPart.End } => end,
            { Part: ItemPart.Note } => 90,
            _ => 400,
        };
        var before = 0;
        for (var width = 300.0; width <= 800; width += 10)
        {
            var columns = ItemTable.Choose([.. fields.Select(f => (f, Widest(f)))], f => fields.ToList().IndexOf(f), width - 24, lead: false);
            var says = columns.Where(c => c.Part != ItemPart.Lead).Select(c => c.Part).ToList();
            Assert.True(says.Contains(ItemPart.Title) && says.Contains(ItemPart.End) && says.Contains(ItemPart.Subtitle), $"{width} {language}: {string.Join(", ", says)}");
            Assert.True(columns.Single(c => c.Part == ItemPart.End).Width >= end, $"{width} {language}: the time is cut");
            Assert.True(columns.First(c => c.Part == ItemPart.Subtitle).Width >= 96, $"{width} {language}: the text is a stub");
            Assert.True(columns.Single(c => c.Part == ItemPart.Title).Width >= 60, $"{width} {language}: the name is a stub");
            Assert.True(says.Count >= before, $"{width} {language}: a column left");
            before = says.Count;
        }
    }

    [Fact]
    public void S22047_the_title_bar_says_how_many_are_unread_and_nothing_where_none_is()
        => Assert.Equal(("3 unread", string.Empty, string.Empty), (MailSpec.Phrase(3), MailSpec.Phrase(0), MailSpec.Phrase(null)));

    [Fact]
    public void S22048_a_card_too_small_for_the_list_says_how_many_are_unread_and_the_first_message()
    {
        Item[] items = [Drawn(Message(true)), Drawn(Message(false) with { Id = "m2", Title = "Sam Okafor" })];
        var face = MailSpec.Face(items, 1, new EmailConfig(), Locale.En);
        Assert.Equal(("1 unread", "1", "unread"), (face.Answer!.Said, face.Answer.Figure, face.Answer.Word));
        Assert.Equal(("Dana Ruiz", "21m", "Quarterly numbers"), (face.First!.Name, face.First.End!.Text, face.First.Second!.Text));
        Assert.Equal(["Sam Okafor"], face.Others);
        Assert.Equal(40, face.Row);

        var none = MailSpec.Face([], 0, new EmailConfig(), Locale.En);
        Assert.Equal(("0 unread", true), (none.Answer!.Said, none.First is null));
    }

    [Fact]
    public void S22047_the_count_is_said_in_every_language_and_its_word_stands_alone()
    {
        foreach (var locale in LanguageResolver.All)
        {
            foreach (var count in new[] { 0, 1, 2, 3, 5, 12 })
            {
                var answer = MailSpec.Face([], count, new EmailConfig(), locale).Answer!;
                var (figure, said, word) = (answer.Figure, answer.Said, answer.Word);
                Assert.True(said.Contains(figure, StringComparison.Ordinal) && word.Length > 0 && !word.Any(char.IsDigit) && !word.Contains('{'), $"{locale} {count}: {said} / {word}");
                Assert.True(locale == Locale.En || word != "unread", $"{locale} says it in English");
            }
        }
    }

    [Theory]
    [InlineData(20, 20, true)]
    [InlineData(80, 20, true)]
    [InlineData(40, 60, true)]
    [InlineData(60, 60, true)]
    [InlineData(100, 300, true)]
    [InlineData(110, 60, false)]
    [InlineData(200, 30, false)]
    [InlineData(300, 250, false)]
    public void S22048_an_empty_folder_is_a_count_where_its_sentence_has_no_room(double width, double height, bool counts)
        => Assert.Equal(counts, MailSpec.CountsNone(width, height));

    [Fact]
    public void S22048_S22523_an_empty_folders_sentence_is_the_count_where_it_is_said_shorter()
    {
        Assert.Equal(["0 unread", "0"], MailSpec.EmptyShorter(Locale.En).Select(w => w.Text()));
        Assert.All(LanguageResolver.All, locale => Assert.Equal(MailSpec.Face([], 0, new EmailConfig(), locale).Answer!.Said, MailSpec.EmptyShorter(locale)[0].Text()));
    }

    [Fact]
    public void S22046_a_new_card_is_five_messages_in_its_item_size_under_the_head()
    {
        var config = new EmailConfig();
        Assert.Equal((ItemStyle.List, ItemStyle.DenseList), (config.Style, ((IItemList)config).Arrangement));
        Assert.Equal(new SizeDip(300, 230), EmailModule.Sizing(config).Natural);
        Assert.Equal(new SizeDip(300, 200), EmailModule.Sizing(new EmailConfig { Head = new() { Place = HeadPlace.Hidden } }).Natural);
        Assert.Equal(new SizeDip(300, 180), EmailModule.Sizing(new EmailConfig { Density = ItemDensity.Compact }).Natural);
        Assert.Equal(new SizeDip(300, 330), EmailModule.Sizing(new EmailConfig { Density = ItemDensity.Regular }).Natural);
        Assert.Empty(new EmailModule().Descriptor.Sizing(config).Problems());
    }

    [Fact]
    public void S18840_the_heads_search_finds_messages_by_sender_and_subject()
    {
        var subject = Drawn(Message(true));
        KitItem[] items = [Message(true), Message(true) with { Id = "m2", Title = "Ana Silva", Subtitle = "Design review" }];

        Assert.Equal(["m2"], KitSearch.Found(items, "silva").Select(i => i.Id));
        Assert.Equal(["m1"], KitSearch.Found(items, "quarterly dana").Select(i => i.Id));
        Assert.Empty(KitSearch.Found(items, "deck"));
        Assert.Equal(2, KitSearch.Found(items, " ").Count);
        Assert.Equal("Dana Ruiz", subject.Title);
    }

    [Fact]
    public void S18840_its_title_is_kept_clean_and_a_copy_keeps_it()
    {
        var config = new EmailConfig { Title = " Inbox\t" };
        Assert.NotEmpty(config.Repair());
        Assert.Equal("Inbox", config.Title);
        Assert.Equal("Inbox", ((EmailConfig)config.Clone()).Title);
    }

    [Fact]
    public void S16971_a_copy_keeps_everything_and_out_of_range_is_repaired()
    {
        var config = new EmailConfig { Density = ItemDensity.Compact, Style = ItemStyle.Grid, HiddenDetails = [EmailDetail.Preview], ColumnTitles = false, PartOrder = [ItemPart.End], AccountIds = ["w"] };
        var copy = Assert.IsType<EmailConfig>(config.Clone());
        Assert.Equal((ItemDensity.Compact, ItemStyle.Grid, true, false, ItemPart.End, "w"), (copy.Density, copy.Style, copy.HiddenDetails.Count == 1, copy.ColumnTitles, copy.PartOrder.Single(), copy.AccountIds!.Single()));

        var wild = new EmailConfig { Density = (ItemDensity)9 };
        Assert.NotEmpty(wild.Repair());
        Assert.Equal(ItemDensity.Dense, wild.Density);
    }
}
