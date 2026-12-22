using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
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

    [Fact]
    public void S16971_S17333_a_message_is_its_sender_s_monogram_its_sender_over_its_subject_its_age_at_the_end_its_account_the_note()
    {
        var item = MailSpec.Base(Message(unread: true), preview: false, Now, Locale.En);

        Assert.Equal(("Dana Ruiz", "Quarterly numbers", "Work"), (item.Title, item.Subtitle, item.Note));

        // [S-17333] The lead: the sender's monogram where the slot holds two initials, the mail glyph where it does not.
        Assert.Equal(new Themia.Sdk.Items.ItemLead(Themia.App.Shell.Glyphs.Mail, Monogram: "DR"), item.Lead);
        Assert.Equal(KitText.When(Locale.En, KitWhen.Instant(Now.AddMinutes(-21)), KitTime.Compact, Now), item.End!.Value);

        // [S-2270] Unread is the name's weight and role alone.
        Assert.Equal((true, false), (item.Strong, item.Muted));
        var read = MailSpec.Base(Message(unread: false), preview: false, Now, Locale.En);
        Assert.Equal((false, true), (read.Strong, read.Muted));
    }

    [Fact]
    public void S16971_the_preview_follows_the_subject_where_it_is_on()
    {
        Assert.Equal("Quarterly numbers – See the attached deck.", MailSpec.Base(Message(true), preview: true, Now, Locale.En).Subtitle);
        Assert.Equal("Quarterly numbers", MailSpec.Base(Message(true, preview: null), preview: true, Now, Locale.En).Subtitle);
    }

    [Fact]
    public void S16971_a_new_list_is_five_messages_and_leaves_the_account_out()
    {
        var config = new EmailConfig();
        Assert.Equal([ItemPart.Note], config.HiddenParts);
        var sizing = new EmailModule().Descriptor.Sizing(config);

        // [S-17470] [S-19991] A new List is Dense: the sender over the subject beside the 24 monogram, 40 a message, five
        // ([S-19929]); Regular 60. [S-18840] Under the head's band of 30.
        Assert.Equal((ItemStyle.List, ItemStyle.DenseList), (config.Style, ((IItemList)config).Arrangement));
        Assert.Equal(new SizeDip(300, 30 + (5 * 40)), sizing.Natural);
        Assert.Equal(30 + (5 * 60), new EmailModule().Descriptor.Sizing(new EmailConfig { Density = ItemDensity.Regular }).Natural.Height);
        Assert.Empty(sizing.Problems());
        Assert.Equal(30 + 30 + (5 * 30), new EmailModule().Descriptor.Sizing(new EmailConfig { Style = ItemStyle.Table }).Natural.Height);
    }

    [Fact]
    public void S18840_the_head_is_counted_in_the_least_natural_and_most()
    {
        foreach (var style in new[] { ItemStyle.List, ItemStyle.Table, ItemStyle.Grid })
        {
            var config = new EmailConfig { Style = style };
            var body = ItemLayout.Sizing(config, MailSpec.Parts);
            var sizing = new EmailModule().Descriptor.Sizing(config);
            Assert.Equal((body.Min.Height + 30, body.Natural.Height + 30), (sizing.Min.Height, sizing.Natural.Height));
            Assert.Equal((body.Min.Width, body.Natural.Width), (sizing.Min.Width, sizing.Natural.Width));
            Assert.True(sizing.Max.Height >= body.Max.Height);
        }
    }

    [Fact]
    public void S18840_the_heads_search_finds_messages_by_sender_and_subject()
    {
        var subject = MailSpec.Base(Message(true), preview: false, Now, Locale.En);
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
        var config = new EmailConfig { Density = ItemDensity.Compact, Gap = 2, Style = ItemStyle.Grid, HiddenDetails = [], ColumnTitles = false, PartOrder = [ItemPart.End], AccountIds = ["w"] };
        var copy = Assert.IsType<EmailConfig>(config.Clone());
        Assert.Equal((ItemDensity.Compact, 2, ItemStyle.Grid, true, false, ItemPart.End, "w"), (copy.Density, copy.Gap, copy.Style, Themia.Sdk.Parts.PartRules.Shows(copy, EmailDetail.Preview), copy.ColumnTitles, copy.PartOrder.Single(), copy.AccountIds!.Single()));

        var wild = new EmailConfig { Density = (ItemDensity)9, Gap = -3 };
        Assert.NotEmpty(wild.Repair());
        Assert.Equal((ItemDensity.Dense, 0), (wild.Density, wild.Gap));
    }
}
