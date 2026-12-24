using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21580] The columns of a card's small table.</summary>
public sealed class CardTableTests
{
    private static readonly TableColumn[] Laps =
    [
        new(ColumnRoom.Fixed, 40, Heading: "Lap"),
        new(ColumnRoom.Rest, Look: ColumnLook.Bar),
        new(ColumnRoom.Longest, 48, End: true, Heading: "Time"),
        new(ColumnRoom.Longest, 48, ColumnLook.Second, End: true, Heading: "Total"),
    ];

    [Fact]
    public void S21580_stated_widths_the_longest_text_and_the_rest_with_the_inset_at_both_sides()
    {
        var boxes = CardTable.Columns(Laps, [0, 0, 30, 61.2], 300);
        Assert.Equal([12, 64, 166, 226], boxes.Select(b => b.X));

        // The third keeps its stated least, the fourth grows to its longest, the bar has what is left.
        Assert.Equal([40, 90, 48, 62], boxes.Select(b => b.Width));
        Assert.Equal(288, boxes[^1].X + boxes[^1].Width);
        var bare = CardTable.Columns(Laps, [0, 0, 30, 61.2], 300, bare: true);
        Assert.Equal((0, 300), (bare[0].X, bare[^1].X + bare[^1].Width));
    }

    [Fact]
    public void S21580_no_column_stands_over_another_nor_over_the_inset_at_any_width()
    {
        for (var width = 20; width <= 800; width += 10)
        {
            var boxes = CardTable.Columns(Laps, [0, 0, 50, 70], width);
            Assert.All(boxes, b => Assert.True(b.Width >= 0 && b.X == Math.Round(b.X) && b.Width == Math.Round(b.Width)));
            Assert.All(boxes.Zip(boxes.Skip(1)), p => Assert.True(p.First.X + p.First.Width <= p.Second.X));
            Assert.All(boxes, b => Assert.True(b.X + b.Width <= Math.Max(12, width - 12)));
        }
    }

    [Fact]
    public void S21580_columns_that_share_the_rest_share_it_whole()
    {
        var boxes = CardTable.Columns([new(ColumnRoom.Rest), new(ColumnRoom.Rest)], [0, 0], 137);
        Assert.Equal([50, 51], boxes.Select(b => b.Width));
    }

    [Fact]
    public void S21580_the_longest_text_counts_the_note_after_it()
    {
        static double Wide(string text, TypeStep step) => text.Length * (step == FamilyType.Caption ? 6 : 7);
        TableRow[] rows = [new(RowTone.Normal, new TableCell("Runde 11", "schnellste")), new(RowTone.Normal, new TableCell("Runde 2", "langsamste Runde"))];
        var column = new TableColumn(ColumnRoom.Longest, 40, Heading: "Runde");
        Assert.Equal((7 * 7) + CardTable.NoteGap + (16 * 6), CardTable.Longest(column, 0, rows, Wide));

        // A column at its end draws no note, one of a stated width asks for none.
        Assert.Equal(8 * 7, CardTable.Longest(column with { End = true }, 0, rows, Wide));
        Assert.Equal(0, CardTable.Longest(column with { Room = ColumnRoom.Rest }, 0, rows, Wide));
        Assert.Equal(5 * 6, CardTable.Longest(column, 0, [], Wide));
    }

    [Theory]
    [InlineData(79, false, 2)]
    [InlineData(79, true, 1)]
    [InlineData(80, true, 2)]
    [InlineData(10, true, 0)]
    [InlineData(900, false, 6)]
    public void S21580_rows_stand_whole_under_the_heading(double height, bool heading, int rows)
        => Assert.Equal(rows, CardTable.Count(6, height, heading));

    [Fact]
    public void S21580_a_rows_tone_is_every_cells()
    {
        Assert.Equal((FamilyType.BodyStrong, ColourRole.TextPrimary), CardTable.Type(ColumnLook.Main, RowTone.Strong));
        Assert.Equal((FamilyType.Caption, ColourRole.TextPrimary), CardTable.Type(ColumnLook.Small, RowTone.Strong));
        Assert.Equal((FamilyType.Body, ColourRole.TextSecondary), CardTable.Type(ColumnLook.Second, RowTone.Normal));
        Assert.All(Enum.GetValues<ColumnLook>(), look => Assert.Equal(ColourRole.TextTertiary, CardTable.Type(look, RowTone.Quiet).Role));
    }
}
