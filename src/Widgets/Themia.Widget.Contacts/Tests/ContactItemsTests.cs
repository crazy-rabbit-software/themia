using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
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

    /// <summary>Half a letter's size each: what matters is the rule, not the font.</summary>
    private static readonly ItemMeasure Measure = new((text, step) => Math.Ceiling(text.Length * step.FontSize * 0.5), step => step.LineHeight * 0.75);

    /// <summary>The words of <paramref name="contact"/>'s item in a row <paramref name="width"/> wide, by where they stand.</summary>
    private static Dictionary<ItemPieceAt, string> Says(Contact contact, ItemDensity density, double width, params ItemPart[] hidden)
    {
        var config = new ContactsConfig { Density = density, HiddenParts = [.. hidden] };
        var item = ContactItems.Item(contact, config);
        return ItemRows.Lay(item, item.Lines!, density, width, ItemLayout.RowNatural(density), Measure, hidden).Pieces.ToDictionary(p => p.At, p => p.Words.Text);
    }

    [Fact]
    public void S16972_a_larger_item_says_more_of_a_person_and_every_size_says_their_number()
    {
        var compact = Says(Ana, ItemDensity.Compact, 380);
        Assert.Equal(("Ana Silva", "Lumen Labs", "+41 44 555 01 14"), (compact[ItemPieceAt.Name], compact[ItemPieceAt.Also], compact[ItemPieceAt.End]));
        Assert.DoesNotContain(ItemPieceAt.Also, Says(Ana, ItemDensity.Compact, 379).Keys);

        var dense = Says(Ana, ItemDensity.Dense, 400);
        Assert.Equal(("+41 44 555 01 14", "ana@lumen.example"), (dense[ItemPieceAt.End], dense[ItemPieceAt.SecondEnd]));
        dense = Says(Ana, ItemDensity.Dense, 420);
        Assert.Equal(("+41 44 555 01 14", "Design lead · Lumen Labs", "ana@lumen.example"), (dense[ItemPieceAt.End], dense[ItemPieceAt.Second], dense[ItemPieceAt.SecondEnd]));

        var regular = Says(Ana, ItemDensity.Regular, 300);
        Assert.Equal(("+41 44 555 01 14", "Design lead · Lumen Labs", "ana@lumen.example"), (regular[ItemPieceAt.End], regular[ItemPieceAt.Second], regular[ItemPieceAt.Third]));
    }

    private static readonly Contact[] People =
    [
        new() { Id = "3", Name = "Alex Morgan", JobTitle = "Product designer", Company = "Lumen Labs", Email = "alex.morgan@lumen.example", Phone = "+41 44 555 01 10" },
        Ana,
        new() { Id = "4", Name = "Jonas Weber", JobTitle = "Teacher", Email = "jonas@mail.example", Phone = "+41 76 555 77 88" },
        new() { Id = "5", Name = "Lena Fischer", Email = "lena.fischer@mail.example", Phone = "112" },
        new() { Id = "6", Name = "Kim" },
    ];

    [Fact]
    public void S16972_a_line_says_one_kind_of_fact_for_everybody_and_a_missing_one_leaves_its_place_empty()
    {
        var list = ContactItems.Common.Of(People);
        foreach (var density in new[] { ItemDensity.Dense, ItemDensity.Regular })
        {
            foreach (var width in Enumerable.Range(110, 700))
            {
                var kinds = new Dictionary<(ItemPieceAt, double), string>();
                foreach (var person in People)
                {
                    var item = ContactItems.Item(person, new ContactsConfig { Density = density }, list);
                    var lay = ItemRows.Lay(item, item.Lines!, density, width, ItemLayout.RowNatural(density), Measure, held: Measure.Wide(list.Number, FamilyType.Caption));
                    foreach (var piece in lay.Pieces)
                    {
                        var text = piece.Words.Text;
                        var kind = text == person.Name ? "name" : text == person.Phone ? "number" : text == person.Email ? "address" : text == person.Company ? "company" : "work";
                        var at = (piece.Align == InkAlign.End ? ItemPieceAt.End : ItemPieceAt.Name, piece.Box.Y);
                        Assert.True(kinds.TryAdd(at, kind) || kinds[at] == kind || (kinds[at], kind) is ("work", "company") or ("company", "work"), $"{density} at {width}: {kinds[at]} and {kind} of {person.Name}: {text}; {string.Join(" / ", lay.Pieces.Select(p => $"{p.At} {p.Box} {p.Align} {p.Words.Text}"))}");
                    }
                }

                Assert.Single(kinds, k => k.Value == "name");
            }
        }
    }

    /// <summary>What a card says of the first person, whole: by its small face, or by the list as it lays its item or row there.</summary>
    private static IEnumerable<string> Card(ContactsConfig config, double width, double height)
    {
        bool Stands(ItemFact words, TypeStep step, double wide, int lines) => Measure.Drawn(words, step) <= wide * lines;
        var list = ContactItems.Common.Of(People);
        if (!Themia.Sdk.Bases.Head.HeadForms.IsList(width, height))
        {
            return Themia.Sdk.Lists.ListFaces.Lay(ContactItems.Face(People, config, width, Measure), width, height, Measure)
                .Where(p => p.Words is not null && p.At != Themia.Sdk.Lists.ListFaceAt.Other && Stands(p.Words, p.Step, p.Box.Width, p.Lines)).Select(p => p.Words!.Text);
        }

        var item = ContactItems.Item(People[0], config, list);
        if (config.Style == ItemStyle.Table)
        {
            string[] Of(Contact p) => [p.Name, p.Phone ?? string.Empty, p.Company ?? string.Empty, p.Email ?? string.Empty, p.JobTitle ?? string.Empty];
            (ItemField Field, double Widest)[] fields = [.. ContactItems.Fields(Themia.Core.Localization.Locale.En).Select((f, i) => (f, People.Max(p => Measure.Wide(Of(p)[i], i == 0 ? FamilyType.Body : FamilyType.Caption))))];
            var columns = ItemTable.Choose(fields, f => Array.FindIndex(fields, x => x.Field == f), width - 24, lead: false);
            return ItemRows.Table(item, columns, 30, Measure).Pieces.Where(p => Stands(p.Words, p.Step, p.Box.Width, p.Lines)).Select(p => p.Words.Text);
        }

        var density = config.Density;
        var room = width / ItemLayout.Columns(width, ItemFlow.Across, ContactItems.ColumnLeast(density));
        return ItemRows.Lay(item, item.Lines!, density, Math.Floor(room), ItemLayout.RowNatural(density), Measure, held: Measure.Wide(list.Number, FamilyType.Caption))
            .Pieces.Where(p => Stands(p.Words, p.Step, p.Box.Width, p.Lines)).Select(p => p.Words.Text);
    }

    [Fact]
    public void S16972_a_wider_or_a_higher_card_never_says_less_of_a_person()
    {
        ContactsConfig[] configs = [.. ItemDensities.All.Select(d => new ContactsConfig { Density = d }), new ContactsConfig { Style = ItemStyle.Table }];
        foreach (var config in configs)
        {
            foreach (var width in Enumerable.Range(10, 71).Select(i => i * 10.0))
            {
                foreach (var height in Enumerable.Range(10, 71).Select(i => i * 10.0))
                {
                    var says = Card(config, width, height).ToList();
                    foreach (var (w, h) in new[] { (width + 10, height), (width, height + 10) })
                    {
                        var larger = Card(config, w, h).ToList();
                        Assert.All(says, s => Assert.True(larger.Any(l => l.Contains(s, StringComparison.Ordinal)), $"{config.Style} {config.Density} from {width}x{height} to {w}x{h}: {s}"));
                    }
                }
            }
        }
    }

    [Fact]
    public void S16972_the_smallest_tile_names_the_next_person_as_the_equal_of_the_first_in_every_type_and_size()
    {
        ContactsConfig[] configs = [.. ItemDensities.All.Select(d => new ContactsConfig { Density = d }), .. new[] { ItemStyle.Table, ItemStyle.Grid, ItemStyle.RowList }.Select(s => new ContactsConfig { Style = s })];
        foreach (var config in configs)
        {
            var pieces = Themia.Sdk.Lists.ListFaces.Lay(ContactItems.Face(People, config, 110, Measure), 110, 100, Measure);
            var (first, next) = (pieces.First(p => p.At == Themia.Sdk.Lists.ListFaceAt.Name), pieces.First(p => p.At == Themia.Sdk.Lists.ListFaceAt.Other));
            Assert.Equal((first.Step, first.Words!.Runs[0].Role, "Ana Silva"), (next.Step, next.Words!.Runs[0].Role, next.Words.Text));
        }
    }

    [Fact]
    public void S16972_a_card_too_small_for_the_list_says_the_first_person_and_no_more_than_the_list_as_wide()
    {
        var people = new[] { Ana, Ana with { Id = "2", Name = "Bea Lindqvist" } };
        foreach (var density in Enum.GetValues<ItemDensity>())
        {
            var face = (double width) => ContactItems.Face(people, new ContactsConfig { Density = density }, width, Measure);
            Assert.Equal(("Ana Silva", "AS", "Bea Lindqvist"), (face(300).First!.Name, face(300).First!.Short[^1], Assert.Single(face(300).Others)));
            Assert.Null(face(300).Answer);
            foreach (var width in Enumerable.Range(110, 400))
            {
                var says = Says(Ana, density, width).Values;
                var laid = Themia.Sdk.Lists.ListFaces.Lay(face(width), width, 60, Measure);
                Assert.All(laid.Where(p => p.At is Themia.Sdk.Lists.ListFaceAt.Second or Themia.Sdk.Lists.ListFaceAt.End), p => Assert.True(says.Any(s => s.Contains(p.Words!.Text, StringComparison.Ordinal)), $"{density} at {width}: {p.Words!.Text}"));
            }
        }
    }

    [Fact]
    public void S16972_under_240_what_is_called_or_written_stands_under_the_name_once()
    {
        var dense = Says(Ana, ItemDensity.Dense, 239);
        Assert.Equal(["Ana Silva", "+41 44 555 01 14"], dense.Values);
        Assert.Equal(["Ana Silva", "ana@lumen.example"], Says(Ana with { Phone = null }, ItemDensity.Dense, 239).Values);
        Assert.Equal(["Ana Silva", "Lumen Labs", "+41 44 555 01 14"], Says(Ana, ItemDensity.Regular, 239).Values);
        Assert.Equal(["Ana Silva", "Design lead", "+41 44 555 01 14"], Says(Ana with { Company = null }, ItemDensity.Regular, 239).Values);
    }

    [Fact]
    public void S16972_a_wider_card_never_cuts_a_name_to_say_the_number_beside_it()
    {
        // At 240 and 250 the number beside the name left "Alex Mor...".
        var alex = new Contact { Id = "3", Name = "Alex Morgan", Company = "Lumen Labs", Email = "alex.morgan@lumen.example", Phone = "+41 44 555 01 10" };
        foreach (var density in new[] { ItemDensity.Dense, ItemDensity.Regular })
        {
            var item = ContactItems.Item(alex, new ContactsConfig { Density = density });
            foreach (var width in Enumerable.Range(110, 400))
            {
                var name = ItemRows.Lay(item, item.Lines!, density, width, ItemLayout.RowNatural(density), Measure)[ItemPieceAt.Name]!;
                Assert.True(name.Box.Width >= Measure.Of(name.Words, name.Step), $"{density} at {width}");
            }
        }

        Assert.Equal(["Alex Morgan", "+41 44 555 01 10"], Says(alex, ItemDensity.Dense, 250).Values);
        Assert.Contains(ItemPieceAt.End, Says(alex, ItemDensity.Dense, 300).Keys);
    }

    [Fact]
    public void S16972_a_number_to_call_is_never_cut_and_two_columns_say_what_one_said()
    {
        Assert.Equal(["Ana Silva"], Says(Ana, ItemDensity.Dense, 90).Values);
        Assert.Equal(["Ana Silva"], Says(Ana with { Company = null, JobTitle = null }, ItemDensity.Dense, 90).Values);
        foreach (var density in ItemDensities.All)
        {
            var least = ContactItems.ColumnLeast(density);
            Assert.Equal(Says(Ana, density, (2 * least) - 1).Values, Says(Ana, density, least).Values);
        }
    }

    [Fact]
    public void S16972_a_part_left_out_stands_nowhere_and_a_person_with_a_name_alone_has_no_empty_line()
    {
        foreach (var density in ItemDensities.All)
        {
            foreach (var width in new[] { 200.0, 300, 500 })
            {
                var words = Says(Ana, density, width, ItemPart.End, ItemPart.Note, ItemPart.Subtitle).Values;
                Assert.Equal(["Ana Silva"], words);
                Assert.Equal(["Bo"], Says(new Contact { Id = "2", Name = "Bo" }, density, width).Values);
            }
        }
    }

    [Fact]
    public void S16972_a_table_says_the_company_and_the_role_in_columns_of_their_own_round_the_address()
    {
        var item = ContactItems.Item(Ana, new ContactsConfig { Style = ItemStyle.Table });
        Assert.Equal(["Lumen Labs", "Design lead"], item.Cells.Select(c => c.Text));
        Assert.Equal([ItemPart.Title, ItemPart.End, ItemPart.Subtitle, ItemPart.Note, ItemPart.Subtitle], ContactItems.Fields(Themia.Core.Localization.Locale.En).Select(f => f.Part));

        // A cell's one fact is whom they are with; the largest cell says what they do first.
        Assert.Equal("Lumen Labs", ContactItems.Item(Ana, new ContactsConfig { Style = ItemStyle.Grid }).Facts![0].Text);
        Assert.Equal("Design lead", ContactItems.Item(Ana, new ContactsConfig { Style = ItemStyle.Grid, IconSize = DesktopIconSize.Large }).Facts![0].Text);
    }

    [Fact]
    public void S16972_S18830_the_list_is_the_item_bases_with_the_head_over_it()
    {
        var config = new ContactsConfig();
        Assert.Empty(config.HiddenParts);
        Assert.Equal([ItemPart.End], new ContactConfig().HiddenParts);
        var sizing = new ContactsModule().Descriptor.Sizing(config);

        // [S-17470] [S-19911] A new List is Dense: the 32 monogram beside two lines, 40 a person, five ([S-19929]), under the head's band
        // of 30 (root [S-18801]: least, natural and most); Regular 60.
        Assert.Equal((ItemStyle.List, ItemStyle.DenseList), (config.Style, ((IItemList)config).Arrangement));
        var body = ItemLayout.Sizing(config, ContactItems.Parts);
        Assert.Equal(30 + (5 * 40), sizing.Natural.Height);
        Assert.Equal(body.Natural.Height + 30, sizing.Natural.Height);
        Assert.Equal(30 + (5 * 60), new ContactsModule().Descriptor.Sizing(new ContactsConfig { Density = ItemDensity.Regular }).Natural.Height);

        // [S-18830] The title: the user's, cleaned; a copy keeps it.
        var named = new ContactsConfig { Title = "  Team\n " };
        Assert.NotEmpty(named.Repair());
        Assert.Equal("Team", named.Title);
        Assert.Equal("Team", ((ContactsConfig)named.Clone()).Title);

        var wild = new ContactsConfig { AccountIds = ["a", "a"] };
        Assert.NotEmpty(wild.Repair());
        Assert.Single(wild.AccountIds);
    }

    [Fact]
    public void S18830_the_heads_search_finds_people_by_what_the_search_matched_before()
    {
        // [S-585] The same rule as the old box: ContactRules.Filter over name, address, company and number.
        Contact[] people = [Ana, Ana with { Id = "2", Name = "Bea Costa", Email = "bea@north.example", JobTitle = null, Company = "Northwind" }];
        Assert.Equal(["2"], ContactRules.Filter(people, "north").Select(c => c.Id));
        Assert.Equal(["1"], ContactRules.Filter(people, "silva").Select(c => c.Id));
        Assert.Equal(2, ContactRules.Filter(people, string.Empty).Count);
        Assert.Empty(ContactRules.Filter(people, "zzz"));
    }

    [Fact]
    public void S16973_a_contact_is_one_item_tall_and_a_copy_keeps_its_person()
    {
        var face = new ContactModule().Descriptor.Sizing(new ContactConfig());
        Assert.Equal(60.0, face.Natural.Height);
        var copy = Assert.IsType<ContactConfig>(new ContactConfig { Person = "7", AccountIds = ["a"] }.Clone());
        Assert.Equal(("7", "a"), (copy.Person, copy.AccountIds.Single()));
    }
}
