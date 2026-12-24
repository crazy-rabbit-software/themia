using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21591]..[S-21607] The one list item: where each of its parts stands, at every size and width.</summary>
public sealed class ListItemTests
{
    private static readonly ItemGrid Grid = ItemGrid.Default();

    /// <summary>Half a letter's size each, a strong one a little more: what matters is the rule, not the font.</summary>
    private static readonly ItemMeasure Measure = new(
        (text, step) => Math.Ceiling(text.Length * step.FontSize * (step.SemiBold ? 0.54 : 0.5)),
        step => step.LineHeight * 0.75);

    private static readonly ItemDensity[] Sizes = [ItemDensity.Compact, ItemDensity.Dense, ItemDensity.Regular];

    private static double Height(ItemDensity density) => ItemLayout.RowNatural(density) is var h && density == ItemDensity.Compact ? 30 : h;

    private static ItemRowLay Lay(Item item, ItemDensity density, double width, double mark = 0, IReadOnlyCollection<ItemPart>? hidden = null)
        => ItemRows.Lay(item, item.Lines ?? ItemLines.Of(item, density, hidden ?? []), density, width, Height(density), Measure, hidden, mark);

    private static ItemLine Two(string left, string right) => new(new ItemFact(left), new ItemFact(right));

    /// <summary>One of each: a person, a drive with a bar, a program with a reading, a mail, a meeting with its button, a file, a plain name.</summary>
    private static IEnumerable<(string Name, Func<ItemDensity, Item> Item)> Kinds()
    {
        yield return ("person", d => new Item("p", "Katherine Johnson-Whitfield", new ItemLead("", Monogram: "KJ"), End: ItemEnd.Text("+1 555 010 9988"))
        {
            Lines = new ItemLines { Lead = ItemLeadKind.Person, Also = new ItemFact("Northwind Traders"), Second = Two("Head of Design · Northwind Traders", "katherine@northwind.example"), Third = Two("katherine@northwind.example", "Dec 25") },
        });
        yield return ("drive", d => new Item("d", "Windows (C:)", new ItemLead("", Key: "c"), "512 GB free of 931 GB", ItemEnd.Reading("45", "%"), new ItemBar(0.45))
        {
            Lines = new ItemLines { Lead = ItemLeadKind.Picture, LineBar = 48, Second = new ItemLine(new ItemFact("419 GB free")), Third = Two("419 GB free of 931 GB", "NTFS") },
        });
        yield return ("program", d => new Item("a", "Visual Studio Code", new ItemLead("", Key: "code"), "12 processes", ItemEnd.Reading("12.4", "%"))
        {
            Lines = ItemLines.Of(new Item("a", "Visual Studio Code", Subtitle: "12 processes"), d, []) with { Lead = ItemLeadKind.Picture, KeepsLead = true },
        });
        yield return ("mail", d => new Item("m", "Ada Lovelace", new ItemLead("", Monogram: "AL"), End: ItemEnd.Text("4m"), Strong: true)
        {
            Lines = new ItemLines { Lead = ItemLeadKind.Person, Also = new ItemFact("The engine is ready to be looked at this week"), Second = new ItemLine(new ItemFact("The engine is ready")) { After = new ItemFact("Hello Charles, I have finished the notes you asked for") }, Third = new ItemLine(new ItemFact("Hello Charles, I have finished the notes")), Wide = new ItemWide(new ItemFact("The engine is ready")) },
        });
        yield return ("meeting", d => new Item("e", "Design review", null, "10:00 to 10:45 · Room 4", ItemEnd.Action("Join")));
        yield return ("news", d => new Item("n", "A headline that is a good deal longer than one line of a card of this width can ever hold", null, "The Paper", ItemEnd.Text("3h"))
        {
            Lines = new ItemLines { Sentence = true, EndLast = true, Second = new ItemLine(new ItemFact("The Paper")), Third = new ItemLine(new ItemFact("The Paper")) },
        });
        yield return ("name", d => new Item("x", "Paper"));
    }

    private static IEnumerable<(string Name, ItemDensity Density, double Width, Item Item)> Every()
        => from kind in Kinds()
           from density in Sizes
           from width in Enumerable.Range(0, 79).Select(i => 20.0 + (i * 10)).Concat([159, 239, 399, 599, 719])
           select (kind.Name, density, width, kind.Item(density));

    [Fact]
    public void S21594_every_part_stands_on_whole_dips_inside_the_item_over_nothing_else_at_every_size_from_20_to_800()
    {
        foreach (var (name, density, width, item) in Every())
        {
            var lay = Lay(item, density, width);
            var at = $"{name} {density} at {width}";
            var boxes = lay.Pieces.Select(p => (Part: p.At.ToString(), p.Box)).ToList();
            foreach (var (part, box) in new[] { ("lead", lay.Lead), ("bar", lay.Bar), ("button", lay.Button), ("controls", lay.Controls) })
            {
                if (box is { } stands)
                {
                    boxes.Add((part, stands));
                }
            }

            Assert.True(boxes.Count > 0, $"{at}: nothing");
            foreach (var (part, box) in boxes)
            {
                Assert.True(box.X == Math.Round(box.X) && box.Y == Math.Round(box.Y) && box.Width == Math.Round(box.Width), $"{at}: {part} at {box}");
                Assert.True(box.X >= 0 && box.X + box.Width <= width && box.Y >= 0 && box.Y + box.Height <= Height(density), $"{at}: {part} {box} outside");
            }

            for (var i = 0; i < boxes.Count; i++)
            {
                for (var j = i + 1; j < boxes.Count; j++)
                {
                    var (a, b) = (boxes[i].Box, boxes[j].Box);
                    var meet = a.Width > 0 && b.Width > 0 && a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
                    Assert.False(meet, $"{at}: {boxes[i].Part} {a} over {boxes[j].Part} {b}");
                }
            }
        }
    }

    [Fact]
    public void S21593_what_stands_at_the_right_ends_as_far_from_the_edge_as_the_first_part_stands_from_the_left()
    {
        // Owner, 2026-12-23: "the paddings on the sides are not equal everywhere as well so it look off".
        foreach (var (name, density, width, item) in Every().Where(e => e.Width >= 160))
        {
            var lay = Lay(item, density, width);
            var left = Math.Min(lay.Lead?.X ?? width, lay.Pieces.Min(p => p.Box.X));
            Assert.True(left == 12, $"{name} {density} at {width}: {left} at the left");

            var ends = lay.Pieces.Where(p => p.Align == InkAlign.End).Select(p => p.Box.X + p.Box.Width).ToList();
            if (lay.Button is { } button)
            {
                ends = [button.X + button.Width];
            }

            Assert.All(ends, e => Assert.True(e == width - 12, $"{name} {density} at {width}: ends at {e}"));
        }
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(1.75)]
    public void S21594_a_right_end_never_passes_the_inset_on_a_scaled_display(double scale)
    {
        foreach (var (_, density, width, item) in Every().Where(e => e.Width >= 160))
        {
            foreach (var piece in Lay(item, density, width).Pieces.Where(p => p.Align == InkAlign.End))
            {
                var (x, wide) = CardPixels.On(piece.Box.X, piece.Box.Width, scale, fromEnd: true);
                Assert.True(x + wide <= width - 12 + 1e-6, $"{density} at {width}: ends at {x + wide}");
                Assert.True(x + wide > width - 12 - (1 / scale) - 1e-6);
                Assert.True(wide >= piece.Box.Width - 1e-6);
            }
        }
    }

    [Theory]
    [InlineData(ItemLeadKind.None, 12, 12, 12)]
    [InlineData(ItemLeadKind.Mark, 36, 36, 36)]
    [InlineData(ItemLeadKind.Picture, 36, 36, 52)]
    [InlineData(ItemLeadKind.Person, 12, 52, 52)]
    public void S21591_the_text_starts_at_one_place_for_each_class_of_lead(ItemLeadKind kind, double compact, double dense, double regular)
    {
        double[] starts = [compact, dense, regular];
        foreach (var (density, start) in Sizes.Zip(starts))
        {
            // Also where the item's own lead is missing.
            foreach (var lead in new[] { new ItemLead(""), null })
            {
                var lay = Lay(new Item("a", "Name", lead) { Lines = new ItemLines { Lead = kind } }, density, 300);
                Assert.Equal(start, lay.TextStart);
                Assert.Equal(start, lay[ItemPieceAt.Name]!.Box.X);
            }

            Assert.Equal(12, Lay(new Item("a", "Name", new ItemLead("")) { Lines = new ItemLines { Lead = kind } }, density, 300, hidden: [ItemPart.Lead]).TextStart);
        }

        // Never more than 32: "the icon is basically the thing that scales the most, which i dont like".
        Assert.All(Sizes, d => Assert.True(ItemLeads.Side(kind, d) <= 32));
    }

    [Fact]
    public void S21591_pictures_lead_a_list_only_where_one_of_its_items_has_one()
    {
        // Owner, 2026-12-23: "icons should not just be used as fillers": a column of one placeholder glyph is no lead.
        var with = new Item("a", "Code", new ItemLead("", Key: "code")) { Lines = new ItemLines { Lead = ItemLeadKind.Picture } };
        var without = new Item("b", "svchost", new ItemLead("")) { Lines = new ItemLines { Lead = ItemLeadKind.Picture } };
        Assert.Equal(ItemLeadKind.None, ItemLeads.OfList([without, without]));
        Assert.Equal(ItemLeadKind.Picture, ItemLeads.OfList([without, with, without]));
        Assert.Equal(ItemLeadKind.Picture, ItemLeads.OfList([with, with]));

        // Marks and people say something by themselves.
        var ring = new Item("c", "Task", new ItemLead("")) { Lines = new ItemLines { Lead = ItemLeadKind.Mark } };
        var person = new Item("d", "Ada", new ItemLead("", Monogram: "AL"));
        Assert.Equal(ItemLeadKind.Mark, ItemLeads.OfList([ring, ring]));
        Assert.Equal(ItemLeadKind.Person, ItemLeads.OfList([person, ring]));
        Assert.Equal(ItemLeadKind.None, ItemLeads.OfList([]));
        Assert.Equal(ItemLeadKind.None, ItemLeads.OfList([new Item("e", "Text")]));
    }

    [Fact]
    public void S21592_an_items_height_is_its_sizes_whatever_it_says()
    {
        foreach (var shape in new[] { ItemShape.Device, ItemShape.Of([ItemPart.Title], []), ItemShape.Of([ItemPart.Title, ItemPart.End], [], action: true) })
        {
            Assert.Equal(30, ItemLayout.Size(ItemStyle.ColumnList, shape, ItemCells.Base, Grid).Height);
            Assert.Equal(40, ItemLayout.Size(ItemStyle.DenseList, shape, ItemCells.Base, Grid).Height);
            Assert.Equal(60, ItemLayout.Size(ItemStyle.List, shape, ItemCells.Base, Grid).Height);
        }
    }

    [Fact]
    public void S21592_the_lines_are_one_stack_in_the_middle()
    {
        // A name alone stands in the middle, two lines 1 from the top of 40, three lines 3 from the top of 60: the letters are in the middle, not the lines.
        var name = new Item("a", "Name") { Lines = new ItemLines() };
        Assert.Equal(new[] { 5.0, 10, 20 }, Sizes.Select(d => Lay(name, d, 300)[ItemPieceAt.Name]!.Box.Y));
        var two = Lay(name with { Lines = new ItemLines { Second = Two("a", "b") } }, ItemDensity.Dense, 300);
        Assert.Equal((1.0, 21.0), (two[ItemPieceAt.Name]!.Box.Y, two[ItemPieceAt.Second]!.Box.Y));
        var three = Lay(name with { Lines = new ItemLines { Second = Two("a", "b"), Third = Two("c", "d") } }, ItemDensity.Regular, 300);
        Assert.Equal((3.0, 23.0, 39.0), (three[ItemPieceAt.Name]!.Box.Y, three[ItemPieceAt.Second]!.Box.Y, three[ItemPieceAt.Third]!.Box.Y));

        // A bar between the name and its fact, 4 high.
        var bar = Lay(Kinds().First(k => k.Name == "drive").Item(ItemDensity.Regular), ItemDensity.Regular, 300);
        Assert.Equal((3.0, 29.0, 4.0, 39.0), (bar[ItemPieceAt.Name]!.Box.Y, bar.Bar!.Value.Y, bar.Bar.Value.Height, bar[ItemPieceAt.Third]!.Box.Y));
        Assert.Equal((52.0, 288.0), (bar.Bar.Value.X, bar.Bar.Value.X + bar.Bar.Value.Width));
    }

    [Fact]
    public void S21592_the_fact_behind_a_name_is_never_a_stump()
    {
        foreach (var width in Enumerable.Range(160, 440))
        {
            var person = Lay(Kinds().First().Item(ItemDensity.Compact), ItemDensity.Compact, width);
            Assert.True(person[ItemPieceAt.Also] is not { } also || also.Box.Width >= Math.Min(RowNarrow.NameLeast, Measure.Of(also.Words, also.Step)), $"a stump at {width}");
            var mail = Lay(Kinds().First(k => k.Name == "mail").Item(ItemDensity.Compact), ItemDensity.Compact, width);
            Assert.True(mail[ItemPieceAt.Also] is not { } text || text.Box.Width >= Math.Min(RowNarrow.NameLeast, Measure.Of(text.Words, text.Step)), $"a stump at {width}");
        }
    }

    [Fact]
    public void S21592_a_name_stands_whole_before_the_text_behind_it_which_takes_what_it_leaves()
    {
        var message = new ItemFact("Welcome to the team, here is all you need for your first week");
        foreach (var letters in Enumerable.Range(1, 60))
        {
            var row = new Item("m", new string('n', letters), End: ItemEnd.Text("59m")) { Lines = new ItemLines { Also = message } };
            var alone = row with { Lines = new ItemLines() };
            foreach (var width in Enumerable.Range(16, 61).Select(w => w * 10.0))
            {
                var (lay, bare) = (Lay(row, ItemDensity.Compact, width), Lay(alone, ItemDensity.Compact, width));
                var (name, lone) = (lay[ItemPieceAt.Name]!, bare[ItemPieceAt.Name]!);
                var needs = Measure.Of(name.Words, name.Step);

                // Never cut for the message, which ends where the name alone would.
                Assert.True(name.Box.Width >= Math.Min(needs, lone.Box.Width), $"{letters} letters at {width}: cut to {name.Box.Width}");
                Assert.True(lay[ItemPieceAt.Also] is not { } also || (also.Box.X == name.Box.X + needs + 8 && also.Box.X + also.Box.Width <= lone.Box.X + lone.Box.Width), $"{letters} letters at {width}");
            }
        }

        // A figure stands whole or not at all, by the width alone: for a short name and a long one alike.
        var size = new ItemFact("12.4 MB") { Uncut = true };
        foreach (var width in Enumerable.Range(16, 61).Select(w => w * 10.0))
        {
            var figures = new[] { 3, 32, 60 }.Select(letters => Lay(new Item("f", new string('n', letters)) { Lines = new ItemLines { Also = size } }, ItemDensity.Compact, width)[ItemPieceAt.Also]).ToList();
            Assert.Single(figures.Select(f => f is null).Distinct());
            Assert.All(figures.OfType<ItemPiece>(), f => Assert.Equal(Measure.Of(size, FamilyType.Caption), f.Box.Width));
        }
    }

    [Fact]
    public void S21593_a_percent_and_a_degree_touch_their_figure_and_a_unit_of_letters_stands_a_space_off()
    {
        string Said(string value, string unit) => ItemRows.EndFact(ItemEnd.Reading(value, unit))!.Text;
        Assert.Equal(["95%", "13\u00B0", "13 MB/s", "4.1 GB", "4.1 GB", "42"], new[] { Said("95", "%"), Said("13", "\u00B0"), Said("13", "MB/s"), Said("4.1", " GB"), Said("4.1", "GB"), Said("42", "") });

        // A row words a share as a card does, in every language, and holds the room of its widest in the same words.
        foreach (var locale in Enum.GetValues<Locale>())
        {
            var end = ItemEnd.Percent(locale, 0.95);
            Assert.Equal(Formatting.Percent(locale, 0.95), ItemRows.EndFact(end)!.Text);
            Assert.Equal(Formatting.Percent(locale, 1), end.Hold);
        }
    }

    [Fact]
    public void S21596_a_name_beside_a_reading_in_a_narrow_line_is_a_caption_where_body_would_cut_it()
    {
        ItemRowLay At(double width) => Lay(new Item("p", "explorer", null, "", ItemEnd.Reading("6.1", "%") with { Hold = "88.8%" }), ItemDensity.Compact, width);
        foreach (var width in Enumerable.Range(12, 12).Select(w => w * 10.0))
        {
            var lay = At(width);
            var (name, end) = (lay[ItemPieceAt.Name]!, lay[ItemPieceAt.End]!);
            Assert.True(Measure.Of(name.Words, name.Step) <= name.Box.Width, $"cut at {width}");
            Assert.True(name.Box.X + name.Box.Width + 8 <= end.Box.X);
            Assert.Equal(name.Box.Y + Measure.Baseline(name.Step), end.Box.Y + Measure.Baseline(end.Step), 1.0);
        }

        Assert.Equal((FamilyType.Caption, FamilyType.Body), (At(120)[ItemPieceAt.Name]!.Step, At(230)[ItemPieceAt.Name]!.Step));
    }

    [Fact]
    public void S21604_a_name_a_hair_wider_than_its_cell_stands_on_one_line_with_nothing_empty_under_it()
    {
        var cell = ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below, value: false).Icon!;
        var room = ItemRows.Cell(new Item("a", "A"), cell, 80, 100, Measure)[ItemPieceAt.Name]!.Box;
        var hair = new ItemMeasure((text, step) => text == "Jonas Weber" ? room.Width + 1 : Measure.Wide(text, step), Measure.Baseline);
        var name = ItemRows.Cell(new Item("a", "Jonas Weber"), cell, 80, 100, hair)[ItemPieceAt.Name]!;
        Assert.Equal((1, room.X - 1, room.Width + 2), (name.Lines, name.Box.X, name.Box.Width));
        var wider = new ItemMeasure((text, step) => text == "Jonas Weber" ? room.Width + 2 : Measure.Wide(text, step), Measure.Baseline);
        Assert.Equal(2, ItemRows.Cell(new Item("a", "Jonas Weber"), cell, 80, 100, wider)[ItemPieceAt.Name]!.Lines);
    }

    [Fact]
    public void S21592_a_word_is_never_broken_inside()
    {
        bool Breaks(string text, double room) => Measure.Breaks(text, FamilyType.Body, room);
        Assert.True(Breaks("Northwind", 60));
        Assert.False(Breaks("Northwind", 63));
        Assert.True(Breaks("My Northwind", 60));
        Assert.False(Breaks("Alex Morgan", 60));
        Assert.False(Breaks("lumen.example/onboarding", 98));
        Assert.False(Breaks("\u6771\u4EAC\u90FD\u5E81\u820E\u524D\u5E83\u5834", 20));
        Assert.False(Breaks(string.Empty, 0));

        // A cell and a headline with such a word are cut on one line; the small face says the same (ListFaceTests).
        var cell = ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below, value: false).Icon!;
        int Lines(string title) => ItemRows.Cell(new Item("a", title), cell, 80, 100, Measure)[ItemPieceAt.Name]!.Lines;
        Assert.Equal((2, 1), (Lines("Alexander Morgan"), Lines("Onboardingprogram")));
        foreach (var (title, lines) in new[] { (new string('n', 60), 1), (string.Join(' ', Enumerable.Repeat("words", 20)), 2) })
        {
            Assert.Equal(lines, Lay(new Item("c", title) { Lines = new ItemLines { Sentence = true } }, ItemDensity.Regular, 200)[ItemPieceAt.Name]!.Lines);
        }
    }

    [Fact]
    public void S21592_the_lines_that_are_there_stand_in_the_middle_and_none_is_empty()
    {
        // A message on one line in the largest size, and a clip of one line whose time stands under it, are as high in it as any two lines.
        var two = Lay(new Item("a", "Ana") { Lines = new ItemLines { Second = new ItemLine(new ItemFact("Hello")) } }, ItemDensity.Regular, 300);
        var message = Lay(new Item("a", "Ana") { Lines = new ItemLines { Lead = ItemLeadKind.Picture, Second = new ItemLine(new ItemFact("Hello")) { Rows = 2 } }, Lead = new ItemLead("") }, ItemDensity.Regular, 300);
        Assert.Equal((two[ItemPieceAt.Name]!.Box.Y, two[ItemPieceAt.Second]!.Box.Y), (message[ItemPieceAt.Name]!.Box.Y, message[ItemPieceAt.Second]!.Box.Y));
        Assert.InRange(message.Lead!.Value.Y + 16 - 30, -1, 1);
        foreach (var width in new[] { 180.0, 300, 500 })
        {
            foreach (var (text, lines) in new[] { ("One", 1), (string.Join(' ', Enumerable.Repeat("words", 40)), 2) })
            {
                var clip = Lay(new Item("c", text, End: ItemEnd.Text("3m")) { Lines = new ItemLines { Sentence = true, EndLast = true } }, ItemDensity.Regular, width);
                var (name, end) = (clip[ItemPieceAt.Name]!, clip[ItemPieceAt.End]!);
                Assert.Equal(lines, name.Lines);
                Assert.InRange(end.Box.Y - (name.Box.Y + name.Box.Height), 0, 2);
                Assert.InRange(name.Box.Y - (60 - (end.Box.Y + end.Box.Height)), -4, 1);
            }
        }

        // What somebody lacks is no line of theirs.
        var mail = Lay(new Item("a", "Ana") { Lines = new ItemLines { Second = new ItemLine((ItemFact?)null), Third = new ItemLine(new ItemFact("Hello")) } }, ItemDensity.Regular, 300);
        Assert.Equal(two[ItemPieceAt.Second]!.Box.Y, mail[ItemPieceAt.Third]!.Box.Y);
    }

    [Fact]
    public void S21593_the_longest_wording_that_fits_stands_and_the_right_part_is_never_cut()
    {
        var item = new Item("a", "Ada") { Lines = new ItemLines { Second = new ItemLine([new ItemFact("Head of Design · Northwind"), new ItemFact("Northwind"), new ItemFact("Design")], new ItemFact("ada@example.org")) } };
        string? Left(double width) => Lay(item, ItemDensity.Dense, width)[ItemPieceAt.Second]?.Words.Text;
        Assert.Equal("Head of Design · Northwind", Left(320));
        Assert.Equal("Northwind", Left(240));
        foreach (var width in Enumerable.Range(240, 200))
        {
            var right = Lay(item, ItemDensity.Dense, width)[ItemPieceAt.SecondEnd]!;
            Assert.Equal(Measure.Of(right.Words, right.Step), right.Box.Width);
        }

        // Where none stands whole the shortest is cut: the right part stands at the right in every row, whatever a person's words are.
        var long_ = item with { Lines = new ItemLines { Second = new ItemLine([new ItemFact("Head of International Development"), new ItemFact("Northwind Traders International")], new ItemFact("ada@example.org")) } };
        foreach (var width in Enumerable.Range(240, 200))
        {
            var lay = Lay(long_, ItemDensity.Dense, width);
            Assert.Equal(width - 12.0, lay[ItemPieceAt.SecondEnd]!.Box.X + lay[ItemPieceAt.SecondEnd]!.Box.Width);
            Assert.True(lay[ItemPieceAt.Second] is not { } left || left.Box.X + left.Box.Width + 8 <= lay[ItemPieceAt.SecondEnd]!.Box.X);
        }

        Assert.Equal("Northwind Traders International", Lay(long_, ItemDensity.Dense, 240)[ItemPieceAt.Second]?.Words.Text);
    }

    [Fact]
    public void S21596_under_240_the_lead_leaves_and_the_end_moves_to_the_last_line_under_160_it_goes()
    {
        var program = Kinds().First(k => k.Name == "drive").Item(ItemDensity.Dense);
        var wide = Lay(program, ItemDensity.Dense, 240);
        Assert.NotNull(wide.Lead);
        Assert.Equal(wide[ItemPieceAt.Name]!.Box.Y, wide[ItemPieceAt.End]!.Box.Y);
        Assert.NotNull(wide.Bar);

        var narrow = Lay(program, ItemDensity.Dense, 230);
        Assert.Null(narrow.Lead);
        Assert.Null(narrow.Bar);
        Assert.Equal((12.0, 21.0), (narrow.TextStart, narrow[ItemPieceAt.End]!.Box.Y));
        Assert.Equal(FamilyType.Caption, narrow[ItemPieceAt.End]!.Step);

        // [S-21596] A reading stands at every width its card's tile says it at; a context leaves under 160.
        foreach (var width in Enumerable.Range(110, 130))
        {
            foreach (var density in Sizes)
            {
                foreach (var figure in new[] { "18", "100" })
                {
                    var pen = Lay(new Item("p", "Pen", new ItemLead(""), "2 h left", ItemEnd.Reading(figure, "%")), density, width);
                    Assert.Equal($"{figure}%", pen[ItemPieceAt.End]?.Words.Text);
                    Assert.True(pen[ItemPieceAt.Name]!.Box.Width >= ItemRows.ReadingLeast);
                }
            }
        }

        Assert.Null(Lay(new Item("m", "Ada", End: ItemEnd.Text("4m")), ItemDensity.Dense, 150)[ItemPieceAt.End]);

        // A ring, a file's and a program's icon stay, at 16.
        var file = Kinds().First(k => k.Name == "program").Item(ItemDensity.Regular);
        Assert.Equal(16, Lay(file, ItemDensity.Regular, 230).Lead!.Value.Width);
        Assert.Null(Lay(file, ItemDensity.Regular, 150).Lead);
    }

    [Fact]
    public void S21592_an_items_parts_follow_its_width_never_its_names_length()
    {
        // A headline alone takes a second line for its own words; the text behind a name on one line is what the name leaves.
        foreach (var (name, density, width, item) in Every().Where(e => e.Name != "news"))
        {
            string Parts(int letters)
            {
                var lay = Lay(item with { Title = new string('n', letters) }, density, width);
                return string.Join(' ', lay.Pieces.Where(p => p.At != ItemPieceAt.Also).Select(p => $"{p.At}:{p.Words.Text}").Where(p => !p.StartsWith("Name", StringComparison.Ordinal)).Append($"{lay.Lead is null}{lay.Bar is null}{lay.Button is null}"));
            }

            Assert.True(Parts(7) == Parts(60), $"{name} {density} at {width}: {Parts(7)} / {Parts(60)}");
        }

        // A headline's second line takes the place of line 2's facts, whole; its end stands on the same line all the same.
        var news = Kinds().First(k => k.Name == "news").Item(ItemDensity.Regular);
        foreach (var width in Enumerable.Range(110, 490))
        {
            var (brief, full) = (Lay(news with { Title = new string('n', 7) }, ItemDensity.Regular, width), Lay(news with { Title = new string('n', 64) }, ItemDensity.Regular, width));
            Assert.Equal((brief[ItemPieceAt.End]?.Words, brief[ItemPieceAt.End]?.Box, brief[ItemPieceAt.Third]?.Words), (full[ItemPieceAt.End]?.Words, full[ItemPieceAt.End]?.Box, full[ItemPieceAt.Third]?.Words));
            Assert.Equal((4.0, 4.0), (brief[ItemPieceAt.Name]!.Box.Y, full[ItemPieceAt.Name]!.Box.Y));
            Assert.Equal((1, true), (brief[ItemPieceAt.Name]!.Lines, brief[ItemPieceAt.Second] is not null));
            Assert.Equal(full[ItemPieceAt.Name]!.Lines == 1, full[ItemPieceAt.Second] is not null);
        }

        // A message's text on one line or two: the name and the end stand on one line in both; so in a wide card.
        foreach (var width in new[] { 300.0, 750, 760, 900 })
        {
            var tops = new[] { 7, 300 }.SelectMany(letters => new ItemWide?[] { null, new(new ItemFact(new string('n', letters)), new ItemFact("Outlook")), new(new ItemFact("n"), new ItemFact("Outlook"), new ItemFact(new string('n', letters))) }
                .Select((wide, i) => (Kind: i, Lay: Lay(new Item("m", "Ada", End: ItemEnd.Text("3m")) { Lines = new ItemLines { Second = new ItemLine(new ItemFact(new string('n', letters))) { Rows = 2 }, Wide = wide } }, ItemDensity.Regular, width))))
                .GroupBy(l => l.Kind, l => l.Lay[ItemPieceAt.End]!.Box.Y - l.Lay[ItemPieceAt.Name]!.Box.Y);
            Assert.All(tops, t => Assert.Single(t.Distinct()));
        }

        // A cell's facts neither.
        foreach (var layout in new[] { DesktopIconLayout.Below, DesktopIconLayout.Beside })
        {
            var cell = ItemCells.Icons(DesktopIconSize.Large, layout, value: false);
            int Facts(int letters) => ItemRows.Cell(new Item("a", new string('n', letters)) { Facts = [new ItemFact("a"), new ItemFact("b"), new ItemFact("c")] }, cell.Icon!, layout == DesktopIconLayout.Below ? 130 : 280, layout == DesktopIconLayout.Below ? 150 : 110, Measure).Pieces.Count(p => p.At == ItemPieceAt.Fact);
            Assert.Equal((3, 3), (Facts(7), Facts(60)));
        }
    }

    [Fact]
    public void S21593_a_running_figure_holds_its_widest_so_the_words_beside_it_never_flip()
    {
        ItemRowLay At(string rate, double width) => Lay(new Item("w", "Wi-Fi") { Lines = new ItemLines { Second = new ItemLine([new ItemFact("192.168.1.42 · 1.2 Gbps link"), new ItemFact("192.168.1.42")], new ItemFact(rate) { Hold = "↑ 999.9 MB/s" }) } }, ItemDensity.Dense, width);
        foreach (var width in Enumerable.Range(240, 200))
        {
            var (low, high) = (At("↑ 0 B/s", width), At("↑ 999.9 MB/s", width));
            Assert.Equal(high[ItemPieceAt.Second]?.Words.Text, low[ItemPieceAt.Second]?.Words.Text);
            Assert.Equal("↑ 0 B/s", low[ItemPieceAt.SecondEnd]!.Words.Text);
            Assert.Equal(width - 12, low[ItemPieceAt.SecondEnd]!.Box.X + low[ItemPieceAt.SecondEnd]!.Box.Width);
        }
    }

    [Fact]
    public void S21596_a_tasks_ring_stands_at_every_width_and_its_words_are_cut()
    {
        foreach (var density in Sizes)
        {
            foreach (var width in Enumerable.Range(40, 561))
            {
                foreach (var title in new[] { "Call", "Reply to the landlord about the heating" })
                {
                    var lay = Lay(new Item("t", title, new ItemLead("")) { Lines = new ItemLines { Lead = ItemLeadKind.Mark, KeepsLead = true } }, density, width);
                    Assert.True(lay.Lead is { Width: 16, Height: 16 } ring && ring.X >= 0 && ring.X + 16 <= width, $"{density} at {width}");
                    Assert.True(lay[ItemPieceAt.Name] is not { } name || (name.Box.X >= lay.Lead!.Value.X + 16 && name.Box.Width >= RowNarrow.NameLeast), $"{density} at {width}");
                }
            }
        }
    }

    [Fact]
    public void S21596_a_readings_place_follows_neither_its_digits_nor_a_status_word_in_the_list()
    {
        Item Pen(double share) => new("p", "Surface Slim Pen", End: ItemEnd.Percent(Locale.En, share)) { Lines = new ItemLines { Second = new ItemLine([new ItemFact("Pen · Low"), new ItemFact("Low")]), Third = new ItemLine([new ItemFact("Pen · Low"), new ItemFact("Low")]) } };
        foreach (var density in Sizes)
        {
            foreach (var width in Enumerable.Range(110, 300))
            {
                var (low, full) = (Lay(Pen(0.08), density, width), Lay(Pen(1), density, width));
                Assert.NotNull(low[ItemPieceAt.End]);
                Assert.Equal(full.Pieces.Select(p => p.At == ItemPieceAt.End ? "end" : $"{p.At} {p.Words.Text} {p.Box}"), low.Pieces.Select(p => p.At == ItemPieceAt.End ? "end" : $"{p.At} {p.Words.Text} {p.Box}"));
            }
        }

        // "Not connected" on another item is wider than the card can hold beside a name; the figure stands all the same.
        var pen = Pen(0.18);
        Assert.NotNull(ItemRows.Lay(pen, pen.Lines!, ItemDensity.Compact, 110, 30, Measure, held: 78, like: 37)[ItemPieceAt.End]);
    }

    [Fact]
    public void S21593_a_context_joins_the_words_drawn_and_the_age_holds_its_widest_form()
    {
        var now = new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
        Item Mail(DateTimeOffset at) => new("m", "The engine is ready", End: ItemEnd.Age(Locale.En, at, now)) { Lines = new ItemLines { Before = ItemLines.Context("Outlook") } };
        foreach (var width in Enumerable.Range(160, 300))
        {
            var (fresh, old) = (Lay(Mail(now.AddMinutes(-3)), ItemDensity.Dense, width), Lay(Mail(now.AddDays(-30)), ItemDensity.Dense, width));
            Assert.Equal(old.Pieces.Select(p => p.At), fresh.Pieces.Select(p => p.At));
            Assert.Equal(old[ItemPieceAt.Name]!.Box, fresh[ItemPieceAt.Name]!.Box);
            foreach (var lay in new[] { fresh, old }.Where(l => l[ItemPieceAt.Before] is not null))
            {
                var (before, end) = (lay[ItemPieceAt.Before]!.Box, lay[ItemPieceAt.End]!);
                Assert.Equal(FamilySpace.S1, end.Box.X + end.Box.Width - Measure.Drawn(end.Words, end.Step) - (before.X + before.Width));
            }
        }

        Assert.NotNull(Lay(Mail(now), ItemDensity.Dense, 400)[ItemPieceAt.Before]);
        Assert.Equal(Themia.Core.Time.HeldTime.Date(Locale.En, DateStyle.MonthDayShort), ItemEnd.Age(Locale.En, now, now).Hold);
    }

    [Fact]
    public void S21595_the_bar_on_a_dense_items_second_line_is_60_and_from_400_120()
    {
        var drive = Kinds().First(k => k.Name == "drive").Item(ItemDensity.Dense);
        var bar = Lay(drive, ItemDensity.Dense, 399).Bar!.Value;
        Assert.Equal((60.0, 4.0, 27.0, 387.0), (bar.Width, bar.Height, bar.Y, bar.X + bar.Width));
        Assert.Equal(120, Lay(drive, ItemDensity.Dense, 400).Bar!.Value.Width);
        Assert.Equal(48, Lay(drive, ItemDensity.Compact, 300).Bar!.Value.Width);
    }

    [Fact]
    public void S21597_a_button_stands_at_the_right_in_the_middle_and_the_lines_end_before_it()
    {
        foreach (var density in Sizes)
        {
            var lay = Lay(new Item("e", "Design review with a name that is much too long for it", null, "10:00 to 10:45 · Room 4 · with a great many people", ItemEnd.Action("Join")), density, 300);
            var button = lay.Button!.Value;
            Assert.Equal((288.0, Height(density) / 2), (button.X + button.Width, button.Y + (button.Height / 2)));
            Assert.All(lay.Pieces, p => Assert.True(p.Box.X + p.Box.Width <= button.X - 12));
        }
    }

    [Theory]
    [InlineData(590, 1)]
    [InlineData(600, 1)]
    [InlineData(750, 1)]
    [InlineData(760, 2)]
    [InlineData(1140, 3)]
    public void S21600_a_kind_whose_item_needs_more_states_its_columns_least(double width, int columns)
    {
        Assert.Equal(columns, ItemLayout.Columns(width, least: ItemRows.StateFrom));
        Assert.Equal(columns, ItemLayout.Lay(ItemStyle.DenseList, 20, width, 100, WidgetGround.Card, ItemShape.Device with { ColumnLeast = ItemRows.StateFrom }, ItemCells.Base, Grid).Columns);
        Assert.Equal(300, ItemShape.Device.ColumnLeast);
        Assert.Equal(300, default(ItemShape).ColumnLeast);

        // The word for a slider's state never leaves as the card grows.
        for (var card = ItemRows.StateFrom; card <= 1600; card += 10)
        {
            Assert.True(card / ItemLayout.Columns(card, least: ItemRows.StateFrom) >= ItemRows.StateFrom);
        }
    }

    [Theory]
    [InlineData(300, 1)]
    [InlineData(599, 1)]
    [InlineData(600, 2)]
    [InlineData(899, 2)]
    [InlineData(900, 3)]
    [InlineData(1200, 4)]
    public void S21600_short_items_stand_in_equal_columns_from_600_across_then_down_one_line_a_scroll_step(double width, int columns)
    {
        Assert.Equal(columns, ItemLayout.Columns(width));
        Assert.Equal(1, ItemLayout.Columns(width, ItemFlow.One));
        var lay = ItemLayout.Lay(ItemStyle.DenseList, 20, width, 100, WidgetGround.Card, ItemShape.Device, ItemCells.Base, Grid);
        Assert.Equal(columns, lay.Columns);

        // Equal shares, every edge on a pixel.
        double Edge(int i) => Math.Round(width * i / columns, MidpointRounding.AwayFromZero);
        Assert.All(lay.Boxes, b => Assert.Equal((Edge(b.Index % columns), Edge((b.Index % columns) + 1), 40.0, b.Index / columns * 40.0), (b.X, b.X + b.Width, b.Height, b.Y)));

        // One step on: the first line gone, not one item.
        var on = ItemLayout.Lay(ItemStyle.DenseList, 20, width, 100, WidgetGround.Card, ItemShape.Device, ItemCells.Base, Grid, first: 1);
        Assert.Equal(columns, on.Boxes[0].Index);

        // How many there are never counts: one item stands in the first column.
        var one = ItemLayout.Lay(ItemStyle.DenseList, 1, width, 100, WidgetGround.Card, ItemShape.Device, ItemCells.Base, Grid);
        Assert.Equal(Edge(1), Assert.Single(one.Boxes).Width);
    }

    [Fact]
    public void S21602_items_run_down_each_column_none_left_out_and_the_rest_a_scroll_away()
    {
        var shape = ItemShape.Device with { Flow = ItemFlow.Down };
        var lay = ItemLayout.Lay(ItemStyle.List, 9, 600, 280, WidgetGround.Card, shape, ItemCells.Base, Grid);
        Assert.Equal([(0, 0.0, 0.0), (1, 0, 60), (2, 0, 120), (3, 0, 180), (4, 0, 240), (5, 300, 0), (6, 300, 60), (7, 300, 120), (8, 300, 180)],
            lay.Boxes.OrderBy(b => b.Index).Select(b => (b.Index, b.X, b.Y)));
        Assert.Equal((5, 1), (lay.Lines, lay.LastFirst));

        // One step on: the first of each column gone.
        var on = ItemLayout.Lay(ItemStyle.List, 9, 600, 280, WidgetGround.Card, shape, ItemCells.Base, Grid, first: 1);
        Assert.Equal([1, 2, 3, 4, 6, 7, 8], on.Boxes.Select(b => b.Index).Order());

        // Across is the next column's on that line, or its last; past the last column it stays.
        Assert.Equal((7, 8, 7, 2), (lay.Beside(2, 1), lay.Beside(4, 1), lay.Beside(7, 1), lay.Beside(7, -1)));
        Assert.Equal((4, 3), (lay.LineOf(4), lay.LineOf(8)));

        // Fewer than fill the columns alike: one more in the first ones, none empty before another has two.
        var few = ItemLayout.Lay(ItemStyle.List, 4, 900, 250, WidgetGround.Card, shape, ItemCells.Base, Grid);
        Assert.Equal([(0, 0.0, 0.0), (1, 0, 60), (2, 300, 0), (3, 600, 0)], few.Boxes.OrderBy(b => b.Index).Select(b => (b.Index, b.X, b.Y)));
        Assert.Single(ItemLayout.Lay(ItemStyle.List, 1, 900, 250, WidgetGround.Card, shape, ItemCells.Base, Grid).Boxes);
    }

    [Fact]
    public void S21601_a_sentence_item_gives_its_name_a_column_from_760_at_the_same_height()
    {
        var mail = Kinds().First(k => k.Name == "mail").Item(ItemDensity.Dense);
        mail = mail with { Lines = mail.Lines! with { Wide = new ItemWide(new ItemFact("The engine is ready"), new ItemFact("Work"), new ItemFact("Hello Charles")) } };
        Assert.Null(Lay(mail, ItemDensity.Dense, 750)[ItemPieceAt.Text]);
        var wide = Lay(mail, ItemDensity.Dense, 760);
        Assert.Equal((52.0, 200.0, 268.0), (wide[ItemPieceAt.Name]!.Box.X, wide[ItemPieceAt.Name]!.Box.Width, wide[ItemPieceAt.Text]!.Box.X));
        Assert.Equal(748, wide[ItemPieceAt.End]!.Box.X + wide[ItemPieceAt.End]!.Box.Width);
    }

    [Fact]
    public void S21601_no_text_of_a_message_or_a_person_that_is_whole_is_cut_ten_wider()
    {
        var words = new ItemFact("Room 4.12, or join on Teams. I'll walk through the onboarding flow first.");
        var wide = new ItemWide(new ItemFact("Design review at 11"), new ItemFact("ana.silva@lumen.example"), words);
        foreach (var density in Sizes)
        {
            var subject = new ItemLine(wide.Text) { After = density == ItemDensity.Dense ? words : null };
            Item[] items =
            [
                new Item("m", "Ana Silva", End: ItemEnd.Text("4m"), Strong: true)
                {
                    Lines = new ItemLines { Lead = ItemLeadKind.Person, Wide = wide, Also = density == ItemDensity.Compact ? wide.Text : null, Second = subject, Third = density == ItemDensity.Regular ? new ItemLine(words) : null },
                },
                new Item("c", "Alex Morgan", End: ItemEnd.Text("+41 44 555 01 10"))
                {
                    Lines = new ItemLines { Lead = ItemLeadKind.Person, Second = new ItemLine([new ItemFact("Product designer · Lumen Labs"), new ItemFact("Lumen Labs")], new ItemFact("alex.morgan@lumen.example")) },
                },
            ];
            foreach (var item in items)
            {
                foreach (var width in Enumerable.Range(40, 51).Select(w => w * 10.0))
                {
                    var after = Whole(Lay(item, density, width + 10));
                    Assert.All(Whole(Lay(item, density, width)), text => Assert.Contains(after, a => a.Contains(text, StringComparison.Ordinal)));
                }
            }
        }

        static string[] Whole(ItemRowLay lay) => [.. lay.Pieces.Where(p => Measure.Drawn(p.Words, p.Step) <= p.Box.Width * p.Lines).Select(p => p.Words.Text)];
    }

    [Fact]
    public void S21601_a_text_on_two_lines_keeps_them_across_760()
    {
        var words = new ItemFact(string.Join(' ', Enumerable.Repeat("The meeting moved to the large room", 6)));
        var note = new Item("n", "Design review", null, End: ItemEnd.Text("3m"))
        {
            Lines = new ItemLines { Second = new ItemLine(words) { Rows = 2 }, Before = ItemLines.Context("Outlook"), Wide = new ItemWide(words, new ItemFact("Outlook")) },
        };
        Assert.Equal(2, Lay(note, ItemDensity.Regular, 750)[ItemPieceAt.Second]!.Lines);
        Assert.Equal(2, Lay(note, ItemDensity.Regular, 760)[ItemPieceAt.Text]!.Lines);
        Assert.Equal(1, Lay(note, ItemDensity.Dense, 760)[ItemPieceAt.Text]!.Lines);
        Assert.All(Lay(note, ItemDensity.Regular, 760).Pieces, p => Assert.InRange(p.Box.Y + p.Box.Height, 0, 60));

        // The app stands under the name there, so it is not said before the end as well.
        Assert.NotNull(Lay(note, ItemDensity.Regular, 750)[ItemPieceAt.Before]);
        Assert.Null(Lay(note, ItemDensity.Regular, 760)[ItemPieceAt.Before]);
        Assert.NotNull(Lay(note, ItemDensity.Compact, 760)[ItemPieceAt.Before]);
    }

    [Fact]
    public void S21612_a_context_joins_by_the_width_alone_where_a_name_of_32_letters_stays_whole()
    {
        foreach (var density in Sizes)
        {
            foreach (var width in Enumerable.Range(11, 65).Select(w => w * 10.0))
            {
                ItemRowLay Row(int letters, string app) => ItemRows.Lay(
                    new Item("n", new string('n', letters), End: ItemEnd.Text("3m")),
                    new ItemLines { Before = ItemLines.Context(app), Also = density == ItemDensity.Compact ? new ItemFact("See you at 11") : null },
                    density, width, Height(density), Measure, held: Measure.Wide("59m", FamilyType.Caption), contexts: Measure.Wide("Contoso Chat ·", FamilyType.Caption));
                ItemRowLay[] rows = [Row(3, "Teams"), Row(25, "Contoso Chat"), Row(32, "Teams"), Row(60, "Contoso Chat")];
                Assert.Single(rows.Select(r => r[ItemPieceAt.Before] is null).Distinct());

                // 32 letters whole beside it: from 12 + 224 + 12 + 84 + 4 + 18 + 12.
                Assert.Equal(width >= 366, rows[0][ItemPieceAt.Before] is not null);
                Assert.True(rows[2][ItemPieceAt.Before] is null || rows[2][ItemPieceAt.Name]!.Box.Width >= 224, $"{density} at {width}");
            }
        }
    }

    [Fact]
    public void S21612_a_context_stands_whole_before_the_end_or_not_at_all()
    {
        Item Of(string app) => new Item("n", "A title that is as long as a title of a message can be in a list", null, End: ItemEnd.Text("3m")) { Lines = new ItemLines { Before = ItemLines.Context(app) } };
        var lay = Lay(Of("Contoso Chat"), ItemDensity.Dense, 400);
        var (name, before, end) = (lay[ItemPieceAt.Name]!.Box, lay[ItemPieceAt.Before]!, lay[ItemPieceAt.End]!.Box);
        Assert.Equal("Contoso Chat ·", before.Words.Text);
        Assert.Equal((388.0, 4.0), (end.X + end.Width, end.X - (before.Box.X + before.Box.Width)));
        Assert.True(name.Width >= 224 && name.X + name.Width + 12 <= before.Box.X);

        // Too long, too narrow, nothing to say: the end stays where it was.
        foreach (var without in new[] { Lay(Of(new string('w', 40)), ItemDensity.Dense, 400), Lay(Of("Contoso Chat"), ItemDensity.Dense, 340), Lay(Of(" "), ItemDensity.Dense, 400) })
        {
            Assert.Null(without[ItemPieceAt.Before]);
            Assert.NotNull(without[ItemPieceAt.End]);
        }
    }

    [Fact]
    public void S21613_a_readings_arrow_leads_it_quiet_and_is_no_word_of_it()
    {
        var end = ItemEnd.Reading("3.4", "MB/s");
        var plain = ItemRows.EndFact(end)!;
        var fact = ItemRows.EndFact(end with { Arrow = "x" })!;
        Assert.True(fact.Runs[0] is { Icon: true, Role: ColourRole.TextSecondary, Strong: false });
        Assert.Equal(plain.Text, fact.Text);
        Assert.True(ItemRows.EndWide(end with { Arrow = "x" }, Measure) >= ItemRows.EndWide(end, Measure) + 14);

        // No way known yet: no room, the figure stands on the right all the same.
        Assert.Equal(plain, ItemRows.EndFact(end with { Arrow = "" }));
    }

    [Fact]
    public void S21594_every_part_stands_once_and_an_item_ends_one_way()
    {
        foreach (var (name, density, width, item) in Every())
        {
            var lay = Lay(item, density, width);
            Assert.True(lay.Pieces.Select(p => (p.At, p.Index)).Distinct().Count() == lay.Pieces.Count, $"{name} {density} {width}: a part twice");
            if (item.End is { } end && width >= ItemRows.Narrow)
            {
                Assert.True((lay[ItemPieceAt.End] is null) == (end.Kind == ItemEndKind.Action) && (lay.Button is null) == (end.Kind != ItemEndKind.Action), $"{name} {density} {width}: its end");
            }
        }
    }

    [Theory]
    [InlineData(240 + 79, 0)]
    [InlineData(240 + 80, 80)]
    [InlineData(240 + 130, 130)]
    [InlineData(240 + 400, 170)]
    [InlineData(230, 0)]
    public void S21605_a_graph_stands_under_a_list_with_80_left_under_its_last_whole_item(double height, double room)
    {
        ItemLay Of(double width) => ItemLayout.Lay(ItemStyle.List, 4, width, height, WidgetGround.Card, ItemShape.Device, ItemCells.Base, Grid);
        Assert.Equal(room, ItemLayout.GraphRoom(Of(300), 4, height));

        // Never in columns, in another list type or under nothing.
        Assert.Equal(0, ItemLayout.GraphRoom(Of(600), 4, height));
        Assert.Equal(0, ItemLayout.GraphRoom(ItemLayout.Lay(ItemStyle.Table, 4, 300, height, WidgetGround.Card, ItemShape.Device, ItemCells.Base, Grid), 4, height));
        Assert.Equal(0, ItemLayout.GraphRoom(Of(300), 0, height));
    }

    [Fact]
    public void S21606_a_tables_columns_stand_whole_in_the_kinds_order_of_importance_the_spare_shared_between_them()
    {
        (ItemField Field, double Widest)[] fields =
        [
            (new(ItemPart.Title), 130), (new(ItemPart.End, Right: true), 90), (new(ItemPart.Note), 170), (new(ItemPart.Subtitle), 80),
        ];
        int Rank(ItemField f) => Array.FindIndex(fields, x => x.Field == f);
        IReadOnlyList<ItemColumn> At(double inner) => ItemTable.Choose(fields, Rank, inner, lead: false);

        // The mail is too wide at 330: the company after it waits, or it would stand there and leave again for the mail.
        Assert.Equal(new[] { ItemPart.Title, ItemPart.End }, At(230).Select(c => c.Part));
        Assert.Equal(new[] { ItemPart.Title, ItemPart.End }, At(330).Select(c => c.Part));
        Assert.Equal(new[] { ItemPart.Title, ItemPart.End, ItemPart.Note, ItemPart.Subtitle }, At(520).Select(c => c.Part));

        foreach (var inner in Enumerable.Range(60, 700))
        {
            var columns = At(inner);
            Assert.Equal(0, columns[0].X);
            Assert.True(columns.Count == 1 || columns[^1].Right == inner, $"ends at {columns[^1].Right} of {inner}");
            foreach (var (before, after) in columns.Zip(columns.Skip(1)))
            {
                Assert.True(after.X - before.Right >= 12, $"at {inner}: {after.X - before.Right} between two columns");
            }

            // Only the first is ever cut.
            Assert.All(columns.Skip(1), c => Assert.Equal(fields.First(f => f.Field.Part == c.Part).Widest, c.Width));
        }

        // [S-21606] A column that stands never leaves in a wider table.
        foreach (var inner in Enumerable.Range(60, 700))
        {
            Assert.Subset(At(inner + 1).Select(c => c.Part).ToHashSet(), At(inner).Select(c => c.Part).ToHashSet());
        }

        // What nobody has something to say in is no column.
        Assert.DoesNotContain(ItemTable.Choose([.. fields.Take(3), (new(ItemPart.Subtitle), 0)], Rank, 700, false), c => c.Part == ItemPart.Subtitle);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S21606_a_mail_tables_columns_come_in_the_order_of_importance_and_stay(bool accounts)
    {
        // A mail's: the sender, the age, the subject, the first words, the account.
        List<(ItemField Field, double Widest)> fields = [(new(ItemPart.Title), 110), (new(ItemPart.End, Right: true), 40), (new(ItemPart.Subtitle) { Least = 120 }, 400), (new(ItemPart.Note, 0) { Least = 160 }, 600)];
        if (accounts)
        {
            fields.Add((new(ItemPart.Note), 48));
        }

        IReadOnlyList<ItemColumn> At(double inner) => ItemTable.Choose(fields, f => fields.FindIndex(x => x.Field == f), inner, lead: false);
        foreach (var inner in Enumerable.Range(60, 700))
        {
            var stands = At(inner).Select(c => (c.Part, c.Cell)).ToHashSet();
            Assert.Subset(At(inner + 1).Select(c => (c.Part, c.Cell)).ToHashSet(), stands);
            var missing = fields.FindIndex(f => !stands.Contains((f.Field.Part, f.Field.Cell)));
            Assert.True(missing < 0 || stands.Count == missing, $"at {inner}: {stands.Count} columns, the first missing is {missing}");
        }
    }

    [Fact]
    public void S21596_a_messages_age_comes_to_the_first_line_and_costs_its_words_nothing()
    {
        var mail = Kinds().First(k => k.Name == "mail");
        foreach (var density in new[] { ItemDensity.Dense, ItemDensity.Regular })
        {
            var at = density == ItemDensity.Dense ? ItemPieceAt.Second : ItemPieceAt.Third;
            var (before, aged) = (0.0, false);
            foreach (var width in Enumerable.Range(110, 129))
            {
                var lay = Lay(mail.Item(density), density, width);
                var words = lay[at]!;
                var shown = Math.Min(words.Box.Width, Measure.Of(words.Words, words.Step));
                Assert.True(shown >= before, $"{density} at {width}: {shown} after {before}");
                before = shown;

                // On the name's line, the name keeping its least; once there it stays.
                var (name, end) = (lay[ItemPieceAt.Name]!, lay[ItemPieceAt.End]);
                Assert.True(!aged || end is not null, $"{density} at {width}: the age went");
                Assert.True(end is null || (end.Box.Y < name.Box.Y + name.Box.Height && name.Box.Width >= ItemRows.TextLeast), $"{density} at {width}");
                aged = end is not null;
            }

            Assert.NotNull(Lay(mail.Item(density), density, 200)[ItemPieceAt.End]);
            Assert.Null(Lay(mail.Item(density), density, 159)[ItemPieceAt.End]);

            // Without its words it says its age beside its name too, under it nowhere.
            var item = mail.Item(density);
            var bare = Lay(item with { Lines = item.Lines! with { Second = null, Third = null } }, density, 220);
            Assert.True(bare[ItemPieceAt.End]!.Box.Y < bare[ItemPieceAt.Name]!.Box.Y + 20);
        }
    }

    [Fact]
    public void S21614_a_column_that_may_be_cut_stands_from_its_least_and_takes_the_room_before_the_gaps()
    {
        (ItemField Field, double Widest)[] fields =
        [
            (new(ItemPart.Title), 110), (new(ItemPart.Subtitle) { Least = 120 }, 400), (new(ItemPart.End, Right: true), 40), (new(ItemPart.Note) { Least = 160 }, 600),
        ];
        int Rank(ItemField f) => Array.FindIndex(fields, x => x.Field == f);
        IReadOnlyList<ItemColumn> At(double inner) => ItemTable.Choose(fields, Rank, inner, lead: false);
        double Wide(double inner, ItemPart part) => At(inner).Where(c => c.Part == part).Select(c => c.Width).FirstOrDefault();

        // The age, which would fit, waits for the subject before it.
        Assert.Equal((0.0, 0.0), (Wide(241, ItemPart.Subtitle), Wide(241, ItemPart.End)));
        Assert.Equal((120.0, 0.0), (Wide(242, ItemPart.Subtitle), Wide(242, ItemPart.End)));

        // The subject grows to twice its least before the age comes, and the age before the first words do.
        Assert.Equal((291.0, 0.0), (Wide(362 + 51, ItemPart.Subtitle), Wide(362 + 51, ItemPart.End)));
        Assert.Equal((240.0, 40.0), (Wide(362 + 52, ItemPart.Subtitle), Wide(362 + 52, ItemPart.End)));
        Assert.Equal((240.0, 160.0), (Wide(414 + 172, ItemPart.Subtitle), Wide(414 + 172, ItemPart.Note)));
        Assert.Equal((400.0, 320.0), (Wide(586 + 320, ItemPart.Subtitle), Wide(586 + 320, ItemPart.Note)));
        foreach (var columns in Enumerable.Range(60, 1300).Select(w => (Inner: (double)w, Columns: At(w))))
        {
            Assert.True(columns.Columns.Count == 1 || columns.Columns[^1].Right == columns.Inner);
            Assert.All(columns.Columns.Zip(columns.Columns.Skip(1)), p => Assert.True(p.Second.X - p.First.Right >= 12));
        }
    }

    [Theory]
    [InlineData(DesktopIconSize.Small, DesktopIconLayout.Below)]
    [InlineData(DesktopIconSize.Medium, DesktopIconLayout.Below)]
    [InlineData(DesktopIconSize.Large, DesktopIconLayout.Below)]
    [InlineData(DesktopIconSize.Small, DesktopIconLayout.Beside)]
    [InlineData(DesktopIconSize.Medium, DesktopIconLayout.Beside)]
    [InlineData(DesktopIconSize.Large, DesktopIconLayout.Beside)]
    public void S21604_a_cells_parts_stand_inside_it_the_picture_never_over_48(DesktopIconSize size, DesktopIconLayout layout)
    {
        foreach (var value in new[] { false, true })
        {
            var cell = ItemCells.Icons(size, layout, value).Icon!;
            var (width, height) = ItemLayout.Size(ItemStyle.Grid, ItemShape.Device, ItemCells.Icons(size, layout, value), Grid);
            var item = new Item("a", "A name of several words", new ItemLead("", Key: "a"), "Head of Design", ItemEnd.Reading("45", "%"), new ItemBar(0.45), "ada@example.org")
            {
                Facts = [new ItemFact("Head of Design"), new ItemFact("Northwind"), new ItemFact("+1 555 0100"), new ItemFact("ada@example.org")],
            };
            var lay = ItemRows.Cell(item, cell, width, height, Measure);
            Assert.True(lay.Lead!.Value.Width <= 48);
            var foot = 0.0;
            foreach (var piece in lay.Pieces)
            {
                Assert.True(piece.Box.X >= 4 && piece.Box.X + piece.Box.Width <= width - 4 && piece.Box.Y >= foot && piece.Box.Y + piece.Box.Height <= height, $"{size} {layout}: {piece.At} {piece.Box} in {width} x {height}");
                foot = piece.Box.Y + piece.Box.Height;
            }

            Assert.Equal(value, lay[ItemPieceAt.End] is not null);
        }
    }

    [Fact]
    public void S21607_a_size_or_a_list_type_a_kind_no_longer_offers_draws_the_nearest_and_stays_stored()
    {
        Assert.Equal(ItemDensity.Compact, ItemDensities.Nearest([ItemDensity.Compact, ItemDensity.Regular], ItemDensity.Dense));
        Assert.Equal(ItemDensity.Dense, ItemDensities.Nearest([ItemDensity.Compact, ItemDensity.Dense], ItemDensity.Regular));
        Assert.Equal(ItemDensity.Regular, ItemDensities.Nearest([ItemDensity.Regular, ItemDensity.Compact], ItemDensity.Dense));
        Assert.All(Sizes, d => Assert.Equal(d, ItemDensities.Nearest(ItemDensities.All, d)));
        Assert.Equal(ItemStyle.Grid, ListLayouts.Nearest(Offers(ItemStyle.List, ItemStyle.Grid, ItemStyle.Table), ItemStyle.RowList));
        Assert.Equal(ItemStyle.List, ListLayouts.Nearest(Offers(ItemStyle.List, ItemStyle.Table), ItemStyle.RowList));
        Assert.Equal(ItemStyle.List, ListLayouts.Nearest(Offers(ItemStyle.List, ItemStyle.Table), ItemStyle.Grid));

        static StyleOption[] Offers(params ItemStyle[] kinds) => [.. kinds.Select(k => new StyleOption((int)k, $"{k}", default, 0))];
    }

    [Theory]
    [InlineData(DesktopIconSize.Small, DesktopIconLayout.Below)]
    [InlineData(DesktopIconSize.Medium, DesktopIconLayout.Below)]
    [InlineData(DesktopIconSize.Large, DesktopIconLayout.Below)]
    [InlineData(DesktopIconSize.Small, DesktopIconLayout.Beside)]
    [InlineData(DesktopIconSize.Medium, DesktopIconLayout.Beside)]
    [InlineData(DesktopIconSize.Large, DesktopIconLayout.Beside)]
    public void S21604_a_cell_a_low_card_made_lower_keeps_its_name_and_figure(DesktopIconSize size, DesktopIconLayout layout)
    {
        var icon = ItemCells.Icons(size, layout, value: true).Icon!;
        foreach (var height in Enumerable.Range(40, (int)icon.Cell.Height - 39))
        {
            double? picture = null;
            foreach (var name in new[] { "Pen", "A name of several words that runs on" })
            {
                var lay = ItemRows.Cell(new Item("a", name, new ItemLead("", Key: "a"), End: ItemEnd.Reading("45", "%"), Bar: new ItemBar(0.45)), icon, icon.Cell.Width, height, Measure);
                Assert.NotNull(lay[ItemPieceAt.Name]);
                Assert.NotNull(lay[ItemPieceAt.End]);
                Assert.All(lay.Pieces, p => Assert.True(p.Box.Y >= 0 && p.Box.Y + p.Box.Height <= height, $"{p.At} {p.Box} in {height}"));
                Assert.True(lay.Bar is not { } bar || bar.Y + bar.Height <= height);

                // One picture in every cell of a list, whatever its names are.
                Assert.Equal(picture ??= lay.Lead?.Width ?? 0, lay.Lead?.Width ?? 0);
            }
        }
    }

    [Fact]
    public void S21604_a_card_narrower_than_its_cells_beside_keeps_the_name_before_the_picture()
    {
        var icon = ItemCells.Icons(DesktopIconSize.Large, DesktopIconLayout.Beside, value: false).Icon!;
        ItemRowLay At(double width, string? monogram) => ItemRows.Cell(new Item("a", "Alex Morgan", new ItemLead("", Key: "a", Monogram: monogram)), icon, width, icon.Cell.Height, Measure);

        Assert.Equal((48.0, 32.0), (At(200, "AM").Lead!.Value.Width, At(170, "AM").Lead!.Value.Width));
        Assert.Null(At(120, "AM").Lead);
        Assert.Equal(12, At(120, "AM")[ItemPieceAt.Name]!.Box.X);
        Assert.Equal(16, At(120, null).Lead!.Value.Width);
    }

    [Fact]
    public void S21606_a_reading_stands_before_the_whole_of_a_name()
    {
        (ItemField, double)[] fields = [(new ItemField(ItemPart.Title), 140), (new ItemField(ItemPart.End) { Bare = 40 }, 90), (new ItemField(ItemPart.Subtitle, 0), 40)];
        IReadOnlyList<ItemColumn> At(double inner) => ItemTable.Choose(fields, f => Array.FindIndex(fields, x => x.Item1 == f), inner, lead: false);

        Assert.Equal([ItemPart.Title, ItemPart.End], At(140).Select(c => c.Part));
        Assert.True(At(140)[0].Width >= ItemTable.NameLeastByReading);
        Assert.Single(At(ItemTable.NameLeastByReading + 40));

        // A kind that says what its name keeps: a column joins only beside that much.
        (ItemField, double)[] kept = [(new ItemField(ItemPart.Title) { Least = 165 }, 200), (new ItemField(ItemPart.Subtitle, 0), 40)];
        IReadOnlyList<ItemColumn> Kept(double inner) => ItemTable.Choose(kept, f => Array.FindIndex(kept, x => x.Item1 == f), inner, lead: false);
        Assert.Equal(216, Assert.Single(Kept(216)).Width);
        Assert.Equal((2, 165), (Kept(217).Count, Kept(217)[0].Width));

        // What does not read waits for the name.
        (ItemField, double)[] said = [(new ItemField(ItemPart.Title), 140), (new ItemField(ItemPart.Subtitle, 0), 40)];
        Assert.Single(ItemTable.Choose(said, f => Array.FindIndex(said, x => x.Item1 == f), 140, lead: false));
    }

    [Fact]
    public void S21606_a_narrow_tables_reading_loses_its_bar_before_its_figure_and_before_another_column_comes()
    {
        (ItemField Field, double Widest)[] fields = [(new(ItemPart.Title), 110), (new(ItemPart.End, Right: true) { Bare = 40 }, 88), (new(ItemPart.Subtitle), 60)];
        IReadOnlyList<ItemColumn> At(double inner) => ItemTable.Choose(fields, f => Array.FindIndex(fields, x => x.Field.Part == f.Part), inner, lead: false);

        // The name's 60, 12 and the figure's 40; the name whole at 110; then the bar's 48; then 12 and the state's 60.
        Assert.Single(At(111));
        Assert.Equal((60.0, 40.0, true), (At(112)[0].Width, At(112)[1].Width, At(112)[1].Barless));
        Assert.Equal((40.0, true), (At(162)[1].Width, At(162)[1].Barless));
        Assert.Equal((40.0, true), (At(209)[1].Width, At(209)[1].Barless));
        Assert.Equal((88.0, false), (At(210)[1].Width, At(210)[1].Barless));
        Assert.Equal(2, At(281).Count);
        Assert.Equal(3, At(282).Count);

        var item = new Item("a", "Pen", End: ItemEnd.Reading("45", "%"), Bar: new ItemBar(0.45));
        var narrow = ItemRows.Table(item, At(200), 30, Measure);
        Assert.Null(narrow.Bar);
        Assert.Equal(12 + 200, narrow[ItemPieceAt.End]!.Box.X + narrow[ItemPieceAt.End]!.Box.Width);
        Assert.NotNull(ItemRows.Table(item, At(220), 30, Measure).Bar);
    }

    [Fact]
    public void S21604_a_cells_fact_that_stands_whole_goes_before_one_that_would_be_cut()
    {
        var cell = ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below, value: false).Icon!;
        ItemFact[] Shown(params string[] facts)
            => [.. ItemRows.Cell(new Item("p", "Ana", new ItemLead("", Monogram: "A")) { Facts = [.. facts.Select(f => new ItemFact(f))] }, cell, 80, 100, Measure).Pieces.Where(p => p.At == ItemPieceAt.Fact).Select(p => p.Words)];

        Assert.Equal("Contoso", Assert.Single(Shown("Contoso", "Engineer")).Text);
        Assert.Equal("Engineer", Assert.Single(Shown("Northwind Traders International", "Engineer")).Text);
        Assert.Equal("Northwind Traders International", Assert.Single(Shown("Northwind Traders International", "Principal product designer")).Text);
    }

    [Fact]
    public void S21591_a_leads_stand_in_is_made_again_over_16_and_a_picture_only_scaled_elsewhere()
    {
        Assert.True(ItemLeads.MadeAgain(32, 16) && ItemLeads.MadeAgain(16, 32) && ItemLeads.MadeAgain(48, 16));
        Assert.False(ItemLeads.MadeAgain(32, 48) || ItemLeads.MadeAgain(16, 16) || ItemLeads.MadeAgain(48, 32));
    }

    [Fact]
    public void S21614_a_text_that_may_be_cut_grows_before_the_name_and_before_another_column_comes()
    {
        // A notification's: its title, its message, its age, its app.
        (ItemField Field, double Widest)[] fields =
            [(new(ItemPart.Title), 200), (new(ItemPart.Subtitle) { Least = 96 }, 500), (new(ItemPart.End, Right: true), 30), (new(ItemPart.Note), 60)];
        IReadOnlyList<ItemColumn> At(double inner) => ItemTable.Choose(fields, f => Array.FindIndex(fields, x => x.Field == f), inner, lead: false);
        double Wide(double inner, ItemPart part) => At(inner).FirstOrDefault(c => c.Part == part).Width;

        var parts = 0;
        foreach (var inner in Enumerable.Range(60, 1000))
        {
            // No column goes; a text with a column after it keeps twice its least; the name keeps its 120 beside it.
            var columns = At(inner);
            Assert.True(columns.Count >= parts, $"at {inner}");
            Assert.True(columns.Count < 3 || Wide(inner, ItemPart.Subtitle) >= 192, $"at {inner}: {Wide(inner, ItemPart.Subtitle)}");
            Assert.True(columns.Count < 2 || Wide(inner, ItemPart.Title) >= ItemTable.NameLeast);
            Assert.True(Wide(inner, ItemPart.Title) <= ItemTable.NameLeast || columns.Count < 2 || Wide(inner, ItemPart.Subtitle) >= 192, $"at {inner}: the name grew first");
            parts = columns.Count;
        }

        Assert.Equal((4, 0.0), (parts, Wide(376, ItemPart.Note)));
    }

    [Fact]
    public void S21606_a_table_of_people_has_no_column_of_leads_and_one_of_files_has()
    {
        var person = new Item("p", "Ana", new ItemLead("", Monogram: "A"));
        Assert.False(ItemLeads.InTable([person, person]));
        Assert.True(ItemLeads.InTable([new Item("f", "Notes", new ItemLead("", Key: "f"))]));
        Assert.False(ItemLeads.InTable([new Item("f", "Notes")]));
    }

    [Theory]
    [InlineData(ItemDensity.Dense)]
    [InlineData(ItemDensity.Regular)]
    public void S21592_a_narrow_item_whose_lines_say_the_end_draws_it_once_at_the_left(ItemDensity density)
    {
        var slim = new ItemLines { Second = new ItemLine(new ItemFact("+1 555 010")), SaysEnd = true };
        var item = new Item("p", "Ana", End: ItemEnd.Text("+1 555 010")) { Lines = new ItemLines { Slim = slim } };

        var narrow = Lay(item, density, 200);
        Assert.Null(narrow[ItemPieceAt.End]);
        Assert.Equal(12, narrow[ItemPieceAt.Second]!.Box.X);
        Assert.NotNull(Lay(item, density, 240)[ItemPieceAt.End]);
    }

    [Fact]
    public void S21603_a_phrase_without_a_figure_stands_whole_or_not_at_all_and_leaves_before_the_title_is_cut()
    {
        // Without a figure: whole, or gone before the title gives anything up; 12 before it, 8 after it only where something follows.
        HeadSaid At(double room, double parts = 0) => HeadForms.Say(room, 100, 0, parts, 0, 0, [80], figure: false);
        Assert.Equal((0, 14.0), (At(192).Phrase, At(192).Line.Type));
        Assert.Equal((-1, 14.0), (At(191).Phrase, At(191).Line.Type));
        Assert.Equal((0, -1), (At(220, 20).Phrase, At(219, 20).Phrase));

        // A block over the list: only where an item still stands whole under it.
        Assert.Equal(56, HeadLayout.Block(116, 56, 60));
        Assert.Equal(0, HeadLayout.Block(115, 56, 60));
    }

    [Fact]
    public void S22480_a_phrase_is_its_parts_in_their_own_roles()
    {
        var phrase = HeadPhrase.Of(ItemFact.Of("1 late", ColourRole.Critical), ItemFact.Of("1 today"))!;
        Assert.Equal([new ItemRun("1 late", ColourRole.Critical), new ItemRun(" · "), new ItemRun("1 today")], phrase.Runs);

        // The theme's own critical brush, no colour of ours: red in light and in dark; the rest is quiet.
        Assert.Equal(["SystemFillColorCriticalBrush", "Themia.Family/TextFillColorSecondaryBrush", "Themia.Family/TextFillColorSecondaryBrush"],
            phrase.Runs.Select(r => ColourRoles.WidgetKey(r.Role)));

        // Two wrong parts: the separator stays quiet.
        Assert.Equal(ColourRole.TextSecondary, HeadPhrase.Of(ItemFact.Of("2 late", ColourRole.Critical), ItemFact.Of("1 low", ColourRole.Critical))!.Runs[1].Role);

        // A part that is nothing leaves no separator, and nothing at all is no phrase.
        Assert.Equal(ItemFact.Of("1 today"), HeadPhrase.Of(null, ItemFact.Of("1 today")));
        Assert.Equal(ItemFact.Of("1 late", ColourRole.Critical), HeadPhrase.Of(ItemFact.Of("1 late", ColourRole.Critical), ItemFact.Of(" "), new ItemFact(string.Empty)));
        Assert.Null(HeadPhrase.Of(null, ItemFact.Of(string.Empty)));
        Assert.Null(HeadPhrase.Of());
    }

    [Fact]
    public void S22485_a_phrase_says_less_down_to_its_figure_in_its_own_role()
    {
        string[] Words(ItemFact? phrase, ItemFact? figure = null) => [.. HeadPhrase.Wordings(phrase, figure ?? HeadPhrase.Count(phrase)).Words.Select(w => w.Text)];

        var late = HeadPhrase.Of(ItemFact.Of("1 late", ColourRole.Critical), ItemFact.Of("1 today"));
        Assert.Equal(["1 late · 1 today", "1 late", "1"], Words(late));
        Assert.Equal(ColourRole.Critical, HeadPhrase.Wordings(late, HeadPhrase.Count(late)).Words[^1].Runs.Single().Role);

        // A separator inside a run is one too.
        Assert.Equal(["2 late · 1 today", "2 late", "2"], Words(new ItemFact([new ItemRun("2 late", ColourRole.Critical), new ItemRun(" · 1 today")])));
        Assert.Equal(["5 today", "5"], Words(ItemFact.Of("5 today")));
        Assert.Equal(["heute 5", "5"], Words(ItemFact.Of("heute 5")));
        Assert.Equal(["31 % CPU", "31 %"], Words(ItemFact.Of("31 % CPU")));
        Assert.Equal(["1,204 unread", "1,204"], Words(ItemFact.Of("1,204 unread")));
        Assert.Equal(["8+ in 3 folders", "8+"], Words(ItemFact.Of("8+ in 3 folders")));
        Assert.Equal(["7 days, 23h 8m", "23h 8m"], Words(ItemFact.Of("7 days, 23h 8m"), ItemFact.Of("23h 8m")));
        Assert.Equal(["5"], Words(ItemFact.Of("5")));

        // No number, no figure.
        Assert.Null(HeadPhrase.Count(ItemFact.Of("main")));
        Assert.Null(HeadPhrase.Count(null));
        Assert.Empty(HeadPhrase.Wordings(null).Words);
    }

    [Theory]
    [InlineData("Rate of Dec 23")]
    [InlineData("Opens 15:30")]
    [InlineData("38 min ago")]
    [InlineData("Edited 3 hours ago")]
    [InlineData("5 unread")]
    public void S22485_a_number_is_the_figure_only_where_the_kind_says_so(string phrase)
    {
        // Said by nobody, it is whole or gone, before the title gives anything up: "23" of a date is no answer, and the bar cannot tell.
        var (words, figured) = HeadPhrase.Wordings(ItemFact.Of(phrase));
        Assert.Equal((phrase, false), (Assert.Single(words).Text, figured));

        // Of several parts the first still stands, whole.
        Assert.Equal([phrase + " · 2 more", phrase], HeadPhrase.Wordings(ItemFact.Of(phrase + " · 2 more")).Words.Select(w => w.Text));
    }

    [Theory]
    [InlineData("Email", null, "3 unread")]
    [InlineData("News", null, "5 today")]
    [InlineData("Tasks", null, "1 late · 1 today")]
    [InlineData("Notifications", null, "10 new")]
    [InlineData("Top processes", "Processes", "31 % CPU")]
    [InlineData("Device batteries", "Batteries", "1 low")]
    [InlineData("A list its owner gave a very long name", null, "1,204 unread")]
    public void S22485_the_phrase_leaves_before_a_button_and_a_wider_bar_never_says_less(string title, string? shorter, string phrase)
    {
        double Strong(string? text) => text is null ? 0 : Measure.Wide(text, FamilyType.BodyStrong);
        var (words, figured) = HeadPhrase.Wordings(ItemFact.Of(phrase), HeadPhrase.Count(ItemFact.Of(phrase)));
        double[] wide = [.. words.Select(w => Measure.Of(w, FamilyType.Caption))];
        foreach (var (chevron, lead, more) in new[] { (0.0, false, 0.0), (24, false, 0), (0, true, 0), (24, true, 60), (0, false, 6) })
        {
            HeadSaid? before = null;
            for (var width = 110; width <= 700; width++)
            {
                var room = width - (2 * HeadLayout.Side);
                var said = HeadForms.Say(room, Strong(title), Strong(shorter), 0, 28, chevron, wide, figured, lead, more);
                var all = said.Line.Search && said.Line.Chevron == chevron > 0;
                Assert.True(all || said.Phrase < 0, $"{width}: a button left before the phrase");

                // What stands fits; the title is whole beside a phrase.
                var left = room - (said.Phrase < 0 ? 0 : HeadForms.PhraseGap + wide[said.Phrase] + HeadForms.PhraseEnd) - (said.Line.Search ? 28 : 0) - (said.Line.Chevron ? chevron : 0)
                    - (said.Lead ? HeadForms.LeadRoom : 0) - (said.More ? more + FamilySpace.GlyphGap : 0);
                var name = Strong(said.Short ? shorter : title);
                Assert.True(left >= (said.Phrase < 0 && said.Line.Type < 14 ? HeadForms.LeastLetters : Math.Min(name, room)), $"{width}: {left} left for the title");

                // The one order: the words after the title, the phrase's words, the phrase, the search, the chevron, the mark, the shorter word, the type.
                // Each that is still there has every one after it whole.
                bool?[] order =
                [
                    more > 0 ? said.More : null, said.Phrase == 0, said.Phrase >= 0, said.Line.Search, chevron > 0 ? said.Line.Chevron : null,
                    lead ? said.Lead : null, shorter is null ? null : !said.Short, said.Line.Type >= 14,
                ];
                Assert.True(order.OfType<bool>().SkipWhile(stands => !stands).All(stands => stands), $"{width}: {string.Join(' ', order)}");

                if (before is { } less)
                {
                    Assert.True((less.Phrase < 0 || (said.Phrase >= 0 && said.Phrase <= less.Phrase)) && (less.Short || !said.Short) && said.Line.Type >= less.Line.Type
                        && (said.Line.Search || !less.Line.Search) && (said.Line.Chevron || !less.Line.Chevron)
                        && (said.Lead || !less.Lead) && (said.More || !less.More), $"{width} says less than {width - 1}");
                }

                before = said;
            }

            // Wide enough, all of it stands.
            Assert.Equal((true, chevron > 0, 0, false, lead, more > 0), (before!.Value.Line.Search, before.Value.Line.Chevron, before.Value.Phrase, before.Value.Short, before.Value.Lead, before.Value.More));
        }
    }

    [Fact]
    public void S21130_the_words_after_a_title_stand_whole_beside_all_else_and_the_mark_leaves_before_the_title_does()
    {
        // A symbol 40 wide, its company 100, the search 28 and no phrase: the mark 24, a gap of 8, the status' own 24.
        HeadSaid At(double room) => HeadForms.Say(room, 40, 0, 0, 28, 0, [], figure: false, lead: true, more: 100);
        Assert.True(At(24 + 40 + 28 + 8 + 100 + 24).More);
        Assert.False(At(24 + 40 + 28 + 8 + 100 + 23).More);
        Assert.Equal((true, true), (At(92).Line.Search, At(92).Lead));
        Assert.Equal((false, true), (At(91).Line.Search, At(91).Lead));
        Assert.Equal((true, 14.0), (At(64).Lead, At(64).Line.Type));
        Assert.Equal((false, 14.0), (At(63).Lead, At(63).Line.Type));
        Assert.True(At(39).Line.Type < 14);
        Assert.All(Enumerable.Range(20, 400), room => Assert.Equal(-1, At(room).Phrase));
    }

    [Theory]
    [InlineData("December 2026", "Week 52")]
    [InlineData("December 2026", "4 left · 2h 45m")]
    [InlineData("Thursday, 24 December 2026", "Week 52 · 3 free")]
    public void S22488_a_phrase_without_a_figure_leaves_before_a_date_gives_a_letter(string title, string phrase)
    {
        var (words, figured) = HeadPhrase.Wordings(ItemFact.Of(phrase), HeadPhrase.NoFigure);
        Assert.False(figured);
        Assert.Equal(phrase, words[0].Text);
        Assert.All(words, w => Assert.StartsWith(w.Text, phrase, StringComparison.Ordinal));

        // Unsaid it has none either; only a phrase the kind calls a count has its number.
        Assert.False(HeadPhrase.Wordings(ItemFact.Of(phrase)).Figured);
        Assert.True(HeadPhrase.Wordings(ItemFact.Of(phrase), HeadPhrase.Count(ItemFact.Of(phrase))).Figured);

        double[] wide = [.. words.Select(w => Measure.Of(w, FamilyType.Caption))];
        var name = Measure.Wide(title, FamilyType.BodyStrong);
        foreach (var parts in new[] { 0.0, 56 })
        {
            var stood = -1;
            for (var width = 110; width <= 700; width++)
            {
                var room = width - (2 * HeadLayout.Side);
                var said = HeadForms.Say(room, name, 0, parts, 24, 24, wide, figured);
                if (said.Phrase >= 0)
                {
                    Assert.True(said.Line.Type >= 14 && !said.Short && name + parts + HeadForms.PhraseGap + wide[said.Phrase] <= room, $"{width}: the title is cut beside \"{words[said.Phrase].Text}\"");
                }

                Assert.True(stood < 0 || (said.Phrase >= 0 && said.Phrase <= stood), $"{width} says less than {width - 1}");
                stood = said.Phrase;
            }

            Assert.Equal(0, stood);
        }
    }

    [Fact]
    public void S22485_only_where_two_letters_of_the_title_do_not_fit_beside_it_the_figure_goes()
    {
        // Only in a bar with no button at all: with one the phrase has left before the title gives anything up.
        HeadSaid At(double room, double search = 0) => HeadForms.Say(room, 100, 0, 0, search, 0, [40, 10], figure: true);
        Assert.Equal((1, 9.0), (At(12 + 10 + 24).Phrase, At(12 + 10 + 24).Line.Type));
        Assert.Equal(-1, At(12 + 10 + 23).Phrase);
        Assert.True(At(12 + 10 + 23).Line.Title);
        Assert.Equal((1, true), (At(100 + 12 + 10 + 8 + 28, 28).Phrase, At(100 + 12 + 10 + 8 + 28, 28).Line.Search));
        Assert.Equal((-1, true), (At(100 + 12 + 10 + 8 + 27, 28).Phrase, At(100 + 12 + 10 + 8 + 27, 28).Line.Search));
        Assert.All(Enumerable.Range(20, 100), room => Assert.Equal(-1, At(room, 28).Phrase));
    }

    [Theory]
    [InlineData("Groceries", "3 left", 2, true)]
    [InlineData("Groceries", "3 left · Edited yesterday", 2, true)]
    [InlineData("Groceries", "Not saved, trying again", 2, true)]
    [InlineData("Groceries", "3 left", 2, false)]
    [InlineData("A note with a very long name of its own", "3 left", 2, true)]
    [InlineData("Tasks", "10 open", 0, false)]
    [InlineData("Tasks", "1 late · 1 today", 0, false)]
    [InlineData("Contacts", "124 people", 0, false)]
    [InlineData("Contacts", "", 0, false)]
    public void S22485_no_button_leaves_a_narrowing_bar_while_a_phrase_stands(string title, string words, int own, bool nameFirst)
    {
        // Notes with its picker and "…", tasks and contacts: with and without the roll button, on the inset (24 of the search) and on the card's edge (28).
        var name = Measure.Wide(title, FamilyType.BodyStrong);
        var (said, figured) = HeadPhrase.Wordings(ItemFact.Of(words), HeadPhrase.Count(ItemFact.Of(words)));
        double[] phrase = [.. said.Select(w => Measure.Of(w, FamilyType.Caption))];
        LinePart[] parts = [.. Enumerable.Repeat(new LinePart(LinePartKind.Button, 24), own)];
        foreach (var (search, chevron) in new[] { (24.0, 0.0), (28, 0), (24, 24), (28, 24) })
        {
            var before = 0;
            var stood = false;
            for (var width = 100; width <= 420; width += 2)
            {
                var (bar, shown) = Bar(width - (2 * HeadLayout.Side), name, parts, nameFirst, phrase, figured, search, chevron, search - 4, lead: false);
                var buttons = shown.Count(s => s) + (bar.Line.Search ? 1 : 0) + (bar.Line.Chevron ? 1 : 0);
                Assert.True(buttons >= before, $"{width}: {buttons} buttons, {before} at {width - 2}");
                Assert.True(bar.Phrase < 0 || buttons == own + 1 + (chevron > 0 ? 1 : 0), $"{width}: wording {bar.Phrase} stands and only {buttons} buttons do");
                Assert.True(!stood || bar.Phrase >= 0, $"{width}: the phrase of {width - 2} is gone");
                (before, stood) = (buttons, bar.Phrase >= 0);
            }
        }
    }

    [Theory]
    [InlineData("December 2026", "Dec 2026", "Week 52", 2, true)]
    [InlineData("September 2026", "Sep 2026", "", 2, true)]
    [InlineData("Groceries", null, "3 left", 2, true)]
    [InlineData("Tasks", null, "10 open", 0, false)]
    [InlineData("Contacts", null, "124 people", 0, false)]
    public void S22489_a_problems_mark_stands_at_every_width_and_the_title_is_shortened_before_it_is_cut(string title, string? shorter, string words, int own, bool nameFirst)
    {
        const double Mark = FamilyShape.Icon + FamilySpace.S2;
        var (name, little) = (Measure.Wide(title, FamilyType.BodyStrong), shorter is null ? 0 : Measure.Wide(shorter, FamilyType.BodyStrong));
        double[] phrase = words.Length == 0 ? [] : [Measure.Of(ItemFact.Of(words)!, FamilyType.Caption)];
        LinePart[] parts = [.. Enumerable.Repeat(new LinePart(LinePartKind.Button, 24, Paired: true), own)];
        foreach (var chevron in new[] { 0.0, 24 })
        {
            var before = 0;
            for (var width = 100; width <= 420; width++)
            {
                var room = width - (2 * HeadLayout.Side);
                var (bar, shown) = Bar(HeadForms.Beside(room, Mark), name, parts, nameFirst, phrase, false, 24, chevron, 20, lead: false, little);
                var buttons = shown.Count(s => s) + (bar.Line.Search ? 1 : 0) + (bar.Line.Chevron ? 1 : 0);
                Assert.True(buttons >= before, $"{width}: {buttons} buttons, {before} at {width - 1}");
                before = buttons;

                // What the title has beside the mark and all else that stands.
                var trail = shown.Contains(true) ? FamilySpace.S2 + (24 * shown.Count(s => s)) : 0;
                var left = room - Mark - trail - (bar.Line.Search ? 24 : 0) - (bar.Line.Chevron ? chevron : 0) - (bar.Phrase < 0 ? 0 : HeadForms.PhraseGap + phrase[bar.Phrase]);
                Assert.True(bar.Line.Type < 14 || left >= (bar.Short ? little : name), $"{width}: the title is cut in {left}");
                Assert.True(bar.Line.Type >= 14 || shorter is null || bar.Short, $"{width}: smaller before it is shorter");
            }
        }
    }

    [Theory]
    [InlineData("Forecast", "From 10:38 AM")]
    [InlineData("Wettervorhersage", "Von 10:38")]
    public void S22489_an_old_forecasts_age_leaves_before_its_title_is_cut_and_the_mark_never_does(string title, string from)
    {
        double Wide(string text, MeterStep step) => Measure.Wide(text, step == MeterStep.BodyStrong ? FamilyType.BodyStrong : FamilyType.Caption);
        var name = Wide(title, MeterStep.BodyStrong);
        foreach (var chevron in new[] { 0.0, 24 })
        {
            for (var width = 100; width <= 420; width++)
            {
                // The age and the mark are the bar's own part, 8 after the title: the age only where the title is whole beside both.
                var room = width - (2 * HeadLayout.Side);
                var words = MeterStale.Bar([title], from, room - chevron, Wide).Words;
                var part = HeadLayout.PartGap + (words ? Wide(from, MeterStep.Caption) + FamilySpace.S1 : 0) + FamilyShape.Icon;
                var said = HeadForms.Say(room, name, 0, part, 0, chevron, [], figure: false);
                Assert.True(!words || said.Line is { Type: 14, Chevron: var stands } && stands == chevron > 0, $"{width}: the age stands beside a title that gave way");
                Assert.True(said.Line.Type < 14 || name + part <= room, $"{width}: the title touches the mark");
            }
        }
    }

    [Fact]
    public void S22491_a_phrase_that_warns_brings_its_ground_where_the_card_has_none()
    {
        ColourRole? On(WidgetGround ground, params ItemFact?[] parts) => HeadPhrase.Plate(HeadPhrase.Of(parts), ground);
        var (low, late, quiet) = (ItemFact.Of("1 low", ColourRole.Critical), ItemFact.Of("Not saved, trying again", ColourRole.Caution), ItemFact.Of("3 unread"));
        Assert.Equal(ColourRole.CriticalGround, On(WidgetGround.Transparent, low));
        Assert.Equal(ColourRole.CriticalGround, On(WidgetGround.Transparent, low, quiet));
        Assert.Equal(ColourRole.CautionGround, On(WidgetGround.Transparent, late));
        Assert.Null(On(WidgetGround.Transparent, quiet));
        Assert.Null(On(WidgetGround.Card, low));
        Assert.Null(HeadPhrase.Plate(null, WidgetGround.Transparent));

        // Each wording by what it says itself: the quiet rest of a phrase that warns has none.
        Assert.All(HeadPhrase.Wordings(HeadPhrase.Of(low, quiet), HeadPhrase.Count(low)).Words, w => Assert.Equal(ColourRole.CriticalGround, HeadPhrase.Plate(w, WidgetGround.Transparent)));

        // It lies in the gaps the phrase keeps: 8 are left before it, 4 before a button.
        Assert.True(HeadForms.PlateSide < HeadForms.PhraseEnd && HeadForms.PlateSide < HeadForms.PhraseGap);
    }

    [Fact]
    public void S22492_an_open_search_keeps_its_whole_cross_at_every_width_it_can_be_opened_at()
    {
        foreach (var (side, cross) in new[] { (HeadLayout.Side, 24.0), (0, 28) })
        {
            foreach (var mark in new[] { 0.0, 24 })
            {
                foreach (var chevron in new[] { 0.0, 24 })
                {
                    (bool Mark, bool Chevron, double Parts)? before = null;
                    for (var width = 20; width <= 800; width++)
                    {
                        var room = width - (2 * side);
                        if (!HeadForms.Searches(room, cross))
                        {
                            Assert.True(room < HeadForms.LeastBox + cross && before is null, $"{width}: a wider bar has no search");
                            continue;
                        }

                        var beside = HeadForms.Searching(room, cross, mark, chevron);
                        LinePart[] parts = [new(LinePartKind.Button, 24), new(LinePartKind.Button, 24)];
                        var shown = LineRules.Shown(beside.Parts, 0, parts, [true, true], nameFirst: true, beside.Parts);
                        var own = shown.Contains(true) ? LineRules.Needs(0, parts, shown) + LineRules.ButtonOverhang : 0;
                        var box = room - cross - (beside.Mark ? mark : 0) - (beside.Chevron ? chevron : 0) - own;
                        Assert.True(box >= HeadForms.LeastBox, $"{width}: {box} left for the box");
                        if (before is { } less)
                        {
                            Assert.True((beside.Mark || !less.Mark) && (beside.Chevron || !less.Chevron) && beside.Parts >= less.Parts, $"{width} has less than {width - 1}");
                        }

                        before = beside;
                    }

                    Assert.Equal((true, chevron > 0), (before!.Value.Mark, before.Value.Chevron));
                }
            }
        }
    }

    [Fact]
    public void S22485_a_count_among_the_parts_leaves_before_the_phrase_and_never_brings_a_button_back()
    {
        // Name 40, phrase 20, a button of 48 and a count of 20: beside the count alone the button would leave and come again.
        LinePart[] parts = [new(LinePartKind.Button, 48), new(LinePartKind.Count, 20)];
        bool[] before = [false, false];
        for (var width = 1; width <= 300; width++)
        {
            var shown = LineRules.Shown(width, 40, parts, [true, true], nameFirst: false, double.PositiveInfinity, phrase: 20);
            Assert.True((shown[0] || !before[0]) && (shown[1] || !before[1]) && (shown[0] || !shown[1]), $"{width}: {shown[0]} {shown[1]}");
            before = shown;
        }

        Assert.Equal([true, true], before);
    }

    /// <summary>What a bar shows as the head puts it together: the kind's parts folded, then the line.</summary>
    private static (HeadSaid Bar, bool[] Shown) Bar(double room, double name, LinePart[] parts, bool nameFirst, double[] phrase, bool figured, double search, double chevron, double button, bool lead, double shorter = 0)
    {
        var folds = HeadForms.Folds(room, search, chevron, button, lead, nameFirst);
        var shown = LineRules.Shown(folds.Width, name, parts, [.. parts.Select(_ => true)], nameFirst, folds.Labels, phrase.Length > 0 ? HeadForms.PhraseGap + phrase[0] : 0);
        var trail = shown.Contains(true) ? LineRules.Needs(0, parts, shown) + (parts[Array.LastIndexOf(shown, true)].Kind == LinePartKind.Button ? LineRules.ButtonOverhang : 0) : 0;
        var left = parts.Where((p, i) => p.Kind == LinePartKind.Button && !shown[i]).Any();
        var own = parts.Any(p => p.Kind == LinePartKind.Button);
        return (HeadForms.Say(room, name, shorter, trail - (trail > 0 && phrase.Length > 0 ? HeadForms.PhraseEnd : 0), search, chevron, phrase, figured && !own, lead, left: left, let: nameFirst && left), shown);
    }

    [Fact]
    public void S22484_a_kinds_shorter_word_stands_before_the_title_is_made_smaller_or_cut()
    {
        // "Air quality" 80 wide, "Air" 24: whole down to its own width beside the parts, the short word under it.
        Assert.False(HeadForms.Shortens(100, 80, 20, 24));
        Assert.True(HeadForms.Shortens(99, 80, 20, 24));
        var under = HeadForms.Up(99, 80, 24, 20, 28, 24, 0, mark: true, lead: false);
        Assert.Equal((true, new HeadLine(false, false, false, true, FamilyType.BodyStrong.FontSize)), (under.Short, under.Line));

        // A kind without one, or one no shorter than the title, keeps the title.
        Assert.False(HeadForms.Shortens(40, 80, 20, 0));
        Assert.False(HeadForms.Shortens(40, 80, 20, 80));

        // It never comes and goes: once the title is whole, every wider bar has it.
        Assert.All(Enumerable.Range(20, 781), room => Assert.Equal(room < 100, HeadForms.Shortens(room, 80, 20, 24)));
    }

    [Fact]
    public void S22486_a_part_never_takes_the_place_of_a_button_a_narrower_bar_has()
    {
        LinePart back = new(LinePartKind.Button, 24, Paired: true);
        LinePart[][] lines =
        [
            [], [new(LinePartKind.Label, 78), back, back], [back, back], [new(LinePartKind.Label, 60)],
            [new(LinePartKind.Label, 40), new(LinePartKind.Button, 24), new(LinePartKind.Button, 24)], [new(LinePartKind.Count, 20)],
        ];
        foreach (var parts in lines)
        {
            foreach (var nameFirst in new[] { false, true })
            {
                foreach (var title in new[] { "Today, Dec 24", "Notes", "A list its owner gave a very long name" })
                {
                    foreach (var phrase in new[] { null, "4 open · 1 today", "No meetings" })
                    {
                        foreach (var (search, chevron, lead) in new[] { (true, false, false), (true, true, false), (false, true, false), (true, true, true), (false, false, false) })
                        {
                            Walk(parts, nameFirst, title, phrase, search, chevron, lead);
                        }
                    }
                }
            }
        }

        static void Walk(LinePart[] parts, bool nameFirst, string title, string? words, bool searches, bool rolls, bool lead)
        {
            var name = Measure.Wide(title, FamilyType.BodyStrong);
            var (said, figured) = HeadPhrase.Wordings(ItemFact.Of(words), HeadPhrase.Count(ItemFact.Of(words)));
            double[] phrase = [.. said.Select(w => Measure.Of(w, FamilyType.Caption))];
            var (search, chevron) = (searches ? 24.0 : 0, rolls ? 24.0 : 0);
            bool[]? before = null;
            for (var width = 110; width <= 700; width++)
            {
                var room = width - (2 * HeadLayout.Side);
                var (bar, shown) = Bar(room, name, parts, nameFirst, phrase, figured, search, chevron, searches ? 20 : 0, lead);
                bool[] stands = [.. shown, bar.Line.Search, bar.Line.Chevron, bar.Lead, .. phrase.Select((_, i) => bar.Phrase >= 0 && bar.Phrase <= i), bar.Line.Type >= 14];

                // [S-16232] Where the name gives way first, a button that comes takes the title's letters.
                if (before is not null && nameFirst && !before.Take(parts.Length).SequenceEqual(shown))
                {
                    before[^1] = false;
                }

                if (before is not null)
                {
                    Assert.True(before.Zip(stands).All(p => !p.First || p.Second), $"{title} · {words} · {string.Join(',', parts.Select(p => p.Kind))} · name first {nameFirst} · search {searches} chevron {rolls} lead {lead}: {width} lost what {width - 1} had: {string.Join(' ', stands)}");
                }

                before = stands;
            }

            Assert.All(before!.Take(parts.Length), Assert.True);
            Assert.Equal((searches, rolls, lead), (before![parts.Length], before[parts.Length + 1], before[parts.Length + 2]));
        }
    }

    [Fact]
    public void S22495_only_an_overview_that_warns_has_a_plate_and_only_on_no_card()
    {
        ColourRole[] full = [ColourRole.Critical], mixed = [ColourRole.TextSecondary, ColourRole.Caution, ColourRole.Critical], late = [ColourRole.TextPrimary, ColourRole.Caution], plain = [ColourRole.TextPrimary, ColourRole.TextSecondary];
        ColourRole? On(ColourRole[] roles) => HeadPhrase.PlateOf(roles, WidgetGround.Transparent);
        Assert.Equal([ColourRole.CriticalGround, ColourRole.CriticalGround, ColourRole.CautionGround, null, null], new[] { On(full), On(mixed), On(late), On(plain), On([]) });
        Assert.All(new[] { full, mixed, late, plain }, r => Assert.Null(HeadPhrase.PlateOf(r, WidgetGround.Card)));
    }

    [Theory]
    [InlineData("Top processes", "Processes", "31%")]
    [InlineData("Processes", null, "31%")]
    [InlineData("Ping", null, "24 ms")]
    [InlineData("Ping example.com", "Ping", "24 ms")]
    [InlineData("A name its owner gave it", null, "17 GB")]
    public void S22490_a_rolled_up_bar_keeps_its_figure_and_the_name_gives_way(string title, string? shorter, string figure)
    {
        double Strong(string? text) => text is null ? 0 : Measure.Wide(text, FamilyType.BodyStrong);
        var overview = HeadLayout.PartGap + Strong(figure);
        foreach (var (search, chevron, lead, mark) in new[] { (0.0, 24.0, false, 0.0), (24, 24, false, 0), (24, 24, true, 0), (24, 24, false, 24) })
        {
            HeadSaid? before = null;
            for (var width = 100; width <= 420; width++)
            {
                var room = HeadForms.Beside(width - (2 * HeadLayout.Side), mark);
                var said = HeadForms.Up(room, Strong(title), Strong(shorter), 0, search, chevron, overview, mark: true, lead);
                Assert.True(said.Line.Overview, $"{width}: no figure");

                // Its shorter word before a smaller type, and a button only beside the whole of it.
                var name = said.Line.Title ? said.Line.Type < 14 ? Math.Min(HeadForms.LeastLetters, Strong(title)) : Strong(said.Short ? shorter : title) : 0;
                Assert.True(name + overview + (said.Line.Search ? search : 0) + (said.Line.Chevron ? chevron : 0) + (said.Lead ? HeadForms.LeadRoom : 0) <= room, $"{width}: more than there is room for");
                Assert.True(said.Line.Type >= 14 || shorter is null || said.Short, $"{width}: smaller before it is shorter");
                Assert.True(!(said.Line.Search || said.Line.Chevron || said.Lead) || (said.Line.Title && !said.Short && said.Line.Type >= 14), $"{width}: a button beside a cut name");
                if (before is { } less)
                {
                    Assert.True((said.Line.Title || !less.Line.Title) && (!less.Line.Title || said.Line.Type >= less.Line.Type) && (less.Short || !said.Short || !less.Line.Title)
                        && (said.Line.Chevron || !less.Line.Chevron) && (said.Line.Search || !less.Line.Search), $"{width} says less than {width - 1}");
                }

                before = said;
            }

            Assert.Equal((true, search > 0, true, false, lead), (before!.Value.Line.Title, before.Value.Line.Search, before.Value.Line.Chevron, before.Value.Short, before.Value.Lead));
        }

        // [S-22493] The title's first letters are its least, and a short one is never cut.
        Assert.Equal(["Netw\u2026", "Top\u2026", "Ping", string.Empty], new[] { "Network adapters", "Top processes", "Ping", string.Empty }.Select(HeadForms.Letters));
        Assert.False(HeadForms.Up(overview + 29, 100, 0, 0, 0, 24, overview, mark: true, lead: false, letters: 30).Line.Title);
        Assert.True(HeadForms.Up(overview + 30, 100, 0, 0, 0, 24, overview, mark: true, lead: false, letters: 30).Line.Title);
        Assert.True(HeadForms.Up(overview + 22, 100, 0, 0, 0, 24, overview, mark: true, lead: false, letters: 30, end: 8).Line.Title);

        // They do not fit beside it: the figure alone. Without a figure the title has the bar, as ever.
        var alone = HeadForms.Up(overview + 10, 100, 0, 0, 0, 24, overview, mark: true, lead: false);
        Assert.Equal((false, true), (alone.Line.Title, alone.Line.Overview));
        Assert.True(HeadForms.Up(80, 100, 0, 0, 0, 24, 0, mark: true, lead: false).Line.Title);
    }

    [Fact]
    public void S22484_a_rolled_up_bar_brings_nothing_back_as_it_gets_narrower()
    {
        // Title 80, a count of 40, the search 28, the chevron 24; with and without a mark and a shorter word.
        foreach (var (lead, shorter) in new[] { (false, 0.0), (true, 0), (false, 30), (true, 30) })
        {
            HeadSaid? before = null;
            for (var room = 10; room <= 400; room++)
            {
                var said = HeadForms.Up(room, 80, shorter, 0, 28, 24, 40, mark: true, lead);
                if (before is { Line.Title: true } less)
                {
                    Assert.True(said.Line.Title && said.Line.Type >= less.Line.Type && (less.Short || !said.Short) && (said.Lead || !less.Lead)
                        && (said.Line.Overview || !less.Line.Overview) && (said.Line.Chevron || !less.Line.Chevron) && (said.Line.Search || !less.Line.Search), $"{room} says less than {room - 1}");
                }

                before = said;
            }

            Assert.Equal((new HeadLine(true, true, true, true, 14), false, lead), (before!.Value.Line, before.Value.Short, before.Value.Lead));
        }
    }

    [Fact]
    public void S22483_a_text_of_another_step_stands_on_the_titles_baseline()
    {
        // The calendar's "2h 45m to come": both boxes from the same top, the caption's baseline 2.5 over the title's.
        Assert.Equal(2, HeadForms.OntoBaseline(5, 15, 5, 12.5, 1));
        Assert.Equal(2.5, HeadForms.OntoBaseline(5, 15, 5, 12.5, 2));

        // Centred beside it instead: what is left of the difference, by whole pixels; nothing where they already meet.
        Assert.Equal(0.5, HeadForms.OntoBaseline(5, 15, 7, 12.5, 2));
        Assert.Equal(0, HeadForms.OntoBaseline(5, 15, 7.5, 12.5, 1.25));
        Assert.Equal(-1, HeadForms.OntoBaseline(5, 14, 7, 13, 1));

        // At every scale of a display both baselines land on one pixel line.
        foreach (var scale in new[] { 1, 1.25, 1.5, 1.75, 2, 2.5 })
        {
            var by = HeadForms.OntoBaseline(5.33, 14.9, 5.33, 12.4, scale);
            Assert.Equal(ItemSize.OnPixels(5.33 + 14.9, scale), ItemSize.OnPixels(5.33 + 12.4, scale) + by, 6);
        }

        Assert.Equal(0, HeadForms.OntoBaseline(5, 0, 5, 12.5, 1));
    }

    [Fact]
    public void S22481_a_graphs_key_of_two_values_stands_whole_beside_the_peak_or_not_at_all()
    {
        // Six DIPs a letter: "Read" 24, "Write" 30, "1 hour" 36, the peak 42.
        var key = new ListGraphKey("Read", "Write");
        Assert.Equal(8 + 4 + 24 + 12 + 8 + 4 + 30, key.Wide(Measure));
        Assert.Equal(key.Wide(Measure) + 12 + 36, (key with { Span = "1 hour" }).Wide(Measure));

        var least = 12 + 90 + 12 + 42 + 12;
        Assert.True(key.Stands(least, "48 MB/s", Measure));
        Assert.False(key.Stands(least - 1, "48 MB/s", Measure));
        Assert.True(key.Stands(least - 42, string.Empty, Measure));

        // The span is part of the whole: the key never stands without it.
        Assert.False((key with { Span = "1 hour" }).Stands(least, "48 MB/s", Measure));

        // Once it stands, every wider graph has it.
        Assert.All(Enumerable.Range(20, 781), w => Assert.Equal(w >= least, key.Stands(w, "48 MB/s", Measure)));
    }

    [Fact]
    public void S21593_an_age_a_share_and_a_length_of_time_are_worded_by_the_apps_one_formatter()
    {
        var now = new DateTimeOffset(2026, 12, 23, 18, 0, 0, TimeSpan.Zero);
        foreach (var locale in new[] { Locale.En, Locale.De })
        {
            Assert.Equal(KitText.Compact(locale, now.AddMinutes(-4), now), ItemEnd.Age(locale, now.AddMinutes(-4), now).Value);
            Assert.Equal(Formatting.Duration(locale, TimeSpan.FromMinutes(260)), ItemEnd.Length(locale, TimeSpan.FromMinutes(260)).Value);
            Assert.Equal(Letters(Formatting.Percent(locale, 0.45)), Letters(ItemRows.EndFact(ItemEnd.Percent(locale, 0.45))!.Text));
        }

        static string Letters(string text) => string.Concat(text.Where(c => !char.IsWhiteSpace(c)));
    }

    [Fact]
    public void S21618_sliders_on_one_line_stand_in_one_column_and_leave_to_a_bar_where_they_have_no_travel()
    {
        Item App(string name, string state) => new(name, name, new ItemLead("x", Key: "x"), End: state.Length > 0 ? ItemEnd.Text(state) : null) { Slider = new ItemSlider(40, _ => { }) };
        Item[] apps = [App("Spotify", "Playing"), App("Microsoft Teams (work)", ""), App("Game", "Muted")];
        ItemRowLay Of(Item app, double width) => ItemRows.Lay(app, ItemLines.Of(app, ItemDensity.Compact, []), ItemDensity.Compact, width, 30, Measure, controls: 22, held: 42, names: 154);

        foreach (var width in Enumerable.Range(0, 60).Select(i => 160.0 + (i * 10)))
        {
            var laid = apps.Select(a => Of(a, width)).ToList();
            Assert.All(laid, l => Assert.NotNull(l.Controls));

            // The widest name, 139 at most in Caption, has 40 % of the row from 350 on.
            Assert.Equal(width < 350, laid.All(l => l.Slider is null));
            Assert.Equal(width < 350, laid.All(l => l.Bar is not null));
            Assert.Single(laid.Select(l => l.Slider).Distinct());
            Assert.Equal(width >= 380 ? 2 : 0, laid.Count(l => l[ItemPieceAt.End] is not null));
            foreach (var lay in laid)
            {
                var name = lay[ItemPieceAt.Name]!;
                Assert.True(name.Box.Width <= (width < 350 ? width : width * 0.4));
                Assert.InRange(name.Box.Y + name.Box.Height, 0, 30);
                if (lay.Slider is { } slider)
                {
                    Assert.True(slider.X >= name.Box.X + name.Box.Width + 12);
                    Assert.Equal(lay.Controls!.Value.X - 12, slider.X + slider.Width);
                }

                if (lay[ItemPieceAt.End] is { } state)
                {
                    Assert.Equal((name.Box.X + name.Box.Width + 12, 48.0), (state.Box.X, state.Box.Width));
                    Assert.Equal(state.Box.X + 48 + 12, lay.Slider!.Value.X);
                }
            }
        }

        var narrow = Of(apps[0], 200);
        Assert.Equal((4.0, 16.0, 22.0, 4.0), (narrow[ItemPieceAt.Name]!.Box.Y, narrow[ItemPieceAt.Name]!.Box.Height, narrow.Bar!.Value.Y, narrow.Bar!.Value.Height));

        // Regular says the state over the slider's end at every width, the slider under both.
        foreach (var width in new[] { 160.0, 230, 300, 590 })
        {
            var tall = ItemRows.Lay(apps[0], ItemLines.Of(apps[0], ItemDensity.Regular, []), ItemDensity.Regular, width, 60, Measure, controls: 22);
            var end = tall[ItemPieceAt.End]!.Box;
            Assert.Equal(tall.Slider!.Value.X + tall.Slider!.Value.Width, end.X + end.Width);
            Assert.True(end.Y + end.Height <= tall.Slider!.Value.Y);
        }
    }

    [Fact]
    public void S21618_a_name_whole_over_its_bar_is_whole_before_the_slider()
    {
        var app = new Item("vlc", "VLC media player", null, End: ItemEnd.Text("Playing")) { Slider = new ItemSlider(40, _ => { }) };
        var type = 0.0;
        foreach (var width in Enumerable.Range(160, 500))
        {
            var lay = ItemRows.Lay(app, ItemLines.Of(app, ItemDensity.Compact, []), ItemDensity.Compact, width, 30, Measure, controls: 22, held: 42, names: Measure.Wide("VLC media player", FamilyType.Body));
            var name = lay[ItemPieceAt.Name]!;
            Assert.True(Measure.Of(name.Words, name.Step) <= name.Box.Width, $"{width}: cut to {name.Box.Width}");
            Assert.True(name.Step.FontSize >= type, $"{width}: smaller than one narrower");
            type = name.Step.FontSize;
            Assert.True(width < 380 || lay.Slider is not null);
        }

        Assert.Equal(FamilyType.Body.FontSize, type);
    }
}
