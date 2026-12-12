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
    public void S16972_the_list_is_the_item_bases_with_the_search_band_over_it()
    {
        var config = new ContactsConfig();
        Assert.Equal([ItemPart.End], config.HiddenParts);
        var sizing = new ContactsModule().Descriptor.Sizing(config);

        // [S-17470] The Dense list: the 24 monogram beside two lines, 40 a person, five, under the field's band of 30; the List 60.
        Assert.Equal(ItemStyle.DenseList, config.Style);
        Assert.Equal(30 + (5 * 40), sizing.Natural.Height);
        Assert.Equal(5 * 40, new ContactsModule().Descriptor.Sizing(new ContactsConfig { HiddenDetails = [ContactsDetail.Search] }).Natural.Height);
        Assert.Equal(30 + (5 * 60), new ContactsModule().Descriptor.Sizing(new ContactsConfig { Style = ItemStyle.List }).Natural.Height);

        var wild = new ContactsConfig { Count = 2, Rows = 0, AccountIds = ["a", "a"] };
        Assert.NotEmpty(wild.Repair());
        Assert.Equal((5, 1, 1), (wild.Count, wild.Rows, wild.AccountIds.Count));
    }

    [Fact]
    public void S18784_the_search_opened_with_the_box_off_stands_in_the_first_rows_box()
    {
        // WR-12: opened from the card menu it takes the first row's box at the row's height, so every other row keeps its
        // place; before, it was the box's band of 30 over the rows and pushed them all down 30.
        var grid = ItemGrid.Default();
        var dense = ItemLayout.Size(ItemStyle.DenseList, ItemShape.Of(ContactItems.Parts, [ItemPart.End]), ItemCells.Base, grid).Height;
        Assert.Equal(40.0, dense);
        Assert.Equal(dense, ContactItems.Band(grid, dense, opened: true));
        Assert.Equal(60.0, ContactItems.Band(grid, 60, opened: true));

        // The Search box setting's own band stays the field's 30 over the rows.
        Assert.Equal(30.0, ContactItems.Band(grid, dense, opened: false));
    }

    [Fact]
    public void S18784_opening_the_search_keeps_every_person_on_their_row()
    {
        // WR-12: the field stands in place of the first person; while nothing is typed the others stay where they were.
        string[] people = ["Alex", "Ana", "Bea"];
        Assert.Equal(["Ana", "Bea"], ContactItems.Under(people, opened: true, query: string.Empty));

        // Typed in, everyone found shows, from the second row's place on.
        Assert.Equal(people, ContactItems.Under(people, opened: true, query: "a"));

        // The Search box setting's own band is over the rows: nobody is under it.
        Assert.Equal(people, ContactItems.Under(people, opened: false, query: string.Empty));
        Assert.Empty(ContactItems.Under(System.Array.Empty<string>(), opened: true, query: string.Empty));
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
