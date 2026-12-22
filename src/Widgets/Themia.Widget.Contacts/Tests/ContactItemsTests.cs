using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Xunit;

namespace Themia.Widget.Contacts.Tests;

/// <summary>[S-16972] [S-16973] The people on the item base: a person as an item, the list's and the Contact's sizes.</summary>
public sealed class ContactItemsTests
{
    private static readonly Contact Ana = new() { Id = "1", Name = "Ana Silva", JobTitle = "Design lead", Company = "Lumen Labs", Email = "ana@lumen.example", Phone = "+41 44 555 01 14" };

    [Fact]
    public void S16972_a_person_is_their_monogram_name_role_address_and_number()
    {
        var item = ContactItems.Item(Ana);

        Assert.Equal(("1", "Ana Silva", "AS", "Design lead · Lumen Labs", "ana@lumen.example", "+41 44 555 01 14"), (item.Id, item.Title, item.Lead!.Monogram, item.Subtitle, item.Note, item.End!.Value));
        Assert.Null(ContactItems.Item(Ana with { Phone = " " }).End);
        Assert.True(ContactItems.Nobody("why").Muted);
    }

    [Fact]
    public void S16972_S18830_the_list_is_the_item_bases_with_the_head_over_it()
    {
        var config = new ContactsConfig();
        Assert.Equal([ItemPart.End], config.HiddenParts);
        var sizing = new ContactsModule().Descriptor.Sizing(config);

        // [S-17470] [S-19911] A new List is Dense: the 24 monogram beside two lines, 40 a person, five, under the head's band
        // of 30 (root [S-18801]: least, natural and most); Regular 60.
        Assert.Equal((ItemStyle.List, ItemStyle.DenseList), (config.Style, ((IItemList)config).Arrangement));
        var body = ItemLayout.Sizing(config, ContactItems.Parts);
        Assert.Equal(30 + (5 * 40), sizing.Natural.Height);
        Assert.Equal((body.Min.Height + 30, body.Natural.Height + 30), (sizing.Min.Height, sizing.Natural.Height));
        Assert.True(sizing.Max.Height >= body.Max.Height);
        Assert.Equal(30 + (5 * 60), new ContactsModule().Descriptor.Sizing(new ContactsConfig { Density = ItemDensity.Regular }).Natural.Height);

        // [S-18830] The title: the user's, cleaned; a copy keeps it.
        var named = new ContactsConfig { Title = "  Team\n " };
        Assert.NotEmpty(named.Repair());
        Assert.Equal("Team", named.Title);
        Assert.Equal("Team", ((ContactsConfig)named.Clone()).Title);

        var wild = new ContactsConfig { Count = 2, Rows = 0, AccountIds = ["a", "a"] };
        Assert.NotEmpty(wild.Repair());
        Assert.Equal((5, 1, 1), (wild.Count, wild.Rows, wild.AccountIds.Count));
    }

    [Fact]
    public void S18830_the_heads_search_finds_people_by_what_the_search_matched_before()
    {
        // [S-585] The same rule as the old box: ContactRules.Visible over name, address, company and number.
        Contact[] people = [Ana, Ana with { Id = "2", Name = "Bea Costa", Email = "bea@north.example", JobTitle = null, Company = "Northwind" }];
        Assert.Equal(["2"], ContactRules.Visible(people, "north", 20).Select(c => c.Id));
        Assert.Equal(["1"], ContactRules.Visible(people, "silva", 20).Select(c => c.Id));
        Assert.Equal(2, ContactRules.Visible(people, string.Empty, 20).Count);
        Assert.Empty(ContactRules.Visible(people, "zzz", 20));
    }

    [Fact]
    public void S16973_a_contact_is_one_item_tall_and_a_copy_keeps_its_person()
    {
        var face = new ContactModule().Descriptor.Sizing(new ContactConfig());
        Assert.Equal((60.0, 60.0), (face.Min.Height, face.Natural.Height));
        var copy = Assert.IsType<ContactConfig>(new ContactConfig { Person = "7", AccountIds = ["a"] }.Clone());
        Assert.Equal(("7", "a"), (copy.Person, copy.AccountIds.Single()));
    }
}
