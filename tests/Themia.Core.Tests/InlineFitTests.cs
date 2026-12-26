using Themia.Core.Model;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-13950] An inline box stands in exactly the box of the words it replaces and moves nothing else (owner, 2026-11-19:
/// "layout shifts for these kind of inputs should never happen"). The judge's cases are the task list's add row at its
/// natural 300 × 220, as the inline check measured it with the platform's text box and with the inline box.
/// </summary>
public class InlineFitTests
{
    private static readonly (double, double) Card = (300, 220);

    // At rest: the list's viewport over the rows, the add row (28) with its + and its line "Add a task".
    private static readonly InlinePart Scroll = new("scroll", 0, 0, 300, 192);
    private static readonly InlinePart AddRow = new("row", 0, 192, 300, 28);
    private static readonly InlinePart Plus = new("glyph E710", 12, 198, 16, 16);
    private static readonly InlinePart Line = new("text Add a task", 36, 196, 65.1, 20);
    private static readonly InlinePart LastTask = new("text Renew the bike insurance", 36, 166, 156.9, 20);

    private static readonly InlinePart[] Rest = [Scroll, LastTask, AddRow, Plus, Line];

    [Fact]
    public void S13950_a_box_is_as_tall_as_the_lines_of_the_words_it_stands_in_for()
    {
        Assert.Equal(FamilyType.BodyLine, InlineFit.Of(FamilyType.BodyLine).Height);
        Assert.Equal(2 * FamilyType.CaptionLine, InlineFit.Of(FamilyType.CaptionLine, 2).Height);
        Assert.Equal(FamilyType.BodyLine, InlineFit.Of(FamilyType.BodyLine, 0).Height);
    }

    [Fact]
    public void S13950_a_box_puts_nothing_between_its_edge_and_its_text()
        => Assert.Equal(0, InlineFit.Of(FamilyType.BodyLine).TextInset);

    [Fact]
    public void S13950_a_box_of_one_line_never_wraps_taller()
    {
        Assert.False(InlineFit.Of(FamilyType.BodyLine).Wraps);
        Assert.True(InlineFit.Of(FamilyType.CaptionLine, 2).Wraps);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void S13950_a_box_in_a_rows_name_is_no_taller_than_the_row_it_stands_in(int lines)
        => Assert.True(InlineFit.Of(FamilyType.BodyLine).Height <= FamilyShape.RowHeight(lines));

    [Fact]
    public void S13950_the_inline_box_in_the_add_row_moves_nothing()
    {
        // The box on the line's own box, as wide as the row's room; the line collapsed under it.
        var box = new InlinePart("box", 36, 196, 252, 20);

        Assert.Empty(InlineFit.Judge(Card, Card, box, Rest, [Scroll, LastTask, AddRow, Plus]));
    }

    [Fact]
    public void S13950_the_platform_box_in_the_add_row_grew_it_and_cut_the_list_short()
    {
        // The bug (2026-11-19): WinUI's box (32 minimum, padding 10,5,6,6, a frame of 1) grew the add row to 32.7, which
        // pushed its + up 2 and took the room of the list's last row.
        var box = new InlinePart("box", 36, 187.3, 252, 32.7);
        var open = new[] { Scroll with { Height = 187.3 }, LastTask, AddRow with { Y = 187.3, Height = 32.7 }, Plus with { Y = 196 } };

        var findings = InlineFit.Judge(Card, Card, box, Rest, open);

        Assert.Contains(findings, f => f.StartsWith("the box", StringComparison.Ordinal) && f.Contains("Add a task", StringComparison.Ordinal));
        Assert.Contains(findings, f => f.StartsWith("\"scroll\" moved", StringComparison.Ordinal));
        Assert.Contains(findings, f => f.StartsWith("\"row\" moved", StringComparison.Ordinal));
        Assert.Contains(findings, f => f.StartsWith("\"glyph E710\" moved", StringComparison.Ordinal));
    }

    [Fact]
    public void S13950_words_wrapped_onto_more_lines_are_a_finding()
    {
        // Typed words longer than the row: the old box wrapped them onto three lines, 50.7 tall.
        var box = new InlinePart("box", 36, 169.3, 252, 50.7);

        Assert.Contains(InlineFit.Judge(Card, Card, box, Rest, [Scroll, LastTask, AddRow, Plus]), f => f.StartsWith("the box", StringComparison.Ordinal));
    }

    [Fact]
    public void S13950_a_box_whose_text_stands_off_the_words_edge_is_a_finding()
    {
        // The fence's and the folder's old boxes: padding 4 and a frame of 1 put the text 5 to the right.
        var box = new InlinePart("box", 31, 196, 257, 20);

        Assert.Contains(InlineFit.Judge(Card, Card, box, Rest, [Scroll, LastTask, AddRow, Plus]), f => f.StartsWith("the box", StringComparison.Ordinal));
    }

    [Fact]
    public void S20455_a_captions_box_is_set_in_the_family_drawn_closer_and_any_other_in_its_words_face()
    {
        // Failed first: named "Segoe UI Variable Text", the box drew plain Segoe UI, and a tile's name went thinner as it opened.
        Assert.Equal(("Segoe UI Variable", -12), InlineFit.BoxFace(InkMeter.FaceOf("Segoe UI Variable", FamilyType.Caption.FontSize), FamilyType.Caption.FontSize));
        Assert.Equal(("Segoe UI Variable Text", 0), InlineFit.BoxFace(InkMeter.FaceOf("Segoe UI Variable", FamilyType.Body.FontSize), FamilyType.Body.FontSize));
        Assert.Equal(("Georgia", 0), InlineFit.BoxFace(InkMeter.FaceOf("Georgia", FamilyType.Caption.FontSize), FamilyType.Caption.FontSize));

        // The check still reads it as its words' face.
        Assert.Equal(InkMeter.FaceOf("Segoe UI Variable", 12), InkMeter.FaceOf(InlineFit.BoxFace("Segoe UI Variable Text", 12).Face, 12));
    }

    [Fact]
    public void S23702_a_headings_box_is_set_in_the_family_as_a_captions_is()
    {
        // Failed first: a title of 40 was drawn in plain Segoe UI while it was typed, its "C" another letter.
        foreach (var size in new double[] { 20, 28, 40, 68, 96 })
        {
            Assert.Equal(("Segoe UI Variable", -16), InlineFit.BoxFace(InkMeter.FaceOf("Segoe UI Variable", size), size));
        }
    }

    [Fact]
    public void S24473_the_box_of_several_lines_is_set_in_the_words_own_cut_from_20_up()
    {
        // The family drawn closer by 16 was 6 to 12 pixels off at the end of a line of 40; the rich box knows the optical size by its name.
        foreach (var size in new double[] { 20, 28, 40, 68, 96 })
        {
            Assert.Equal((InkMeter.FaceOf("Segoe UI Variable", size), 0), InlineFit.WritingFace(InkMeter.FaceOf("Segoe UI Variable", size), size));
        }

        foreach (var size in new[] { FamilyType.Caption.FontSize, FamilyType.Body.FontSize })
        {
            Assert.Equal(InlineFit.BoxFace(InkMeter.FaceOf("Segoe UI Variable", size), size), InlineFit.WritingFace(InkMeter.FaceOf("Segoe UI Variable", size), size));
        }
    }

    [Fact]
    public void S23702_a_large_text_may_ink_a_little_wider_and_its_height_is_judged_at_a_whole_scale()
    {
        // "Weather" at 96: 366.6 wide at rest. Plain Segoe UI's "This PC" was 3.4 of 315 narrower.
        InkEdges words = new(12, 69, 378.6, 141), box = new(12, 69, 382, 141), higher = box with { Top = 67, Bottom = 139 };
        Assert.Null(InlineFit.Inked(words, box, 1, wide: 3.7));
        Assert.NotNull(InlineFit.Inked(words, box, 1));
        Assert.NotNull(InlineFit.Inked(words, box with { Right = 385 }, 1, wide: 3.7));
        Assert.NotNull(InlineFit.Inked(words, higher, 1, wide: 3.7));
        Assert.Null(InlineFit.Inked(words, higher, 1, wide: 3.7, across: true));
    }

    [Theory]
    [InlineData(ContentAlign.Left, 100, true)]
    [InlineData(ContentAlign.Left, 40, false)]
    [InlineData(ContentAlign.Center, 40, true)]
    [InlineData(ContentAlign.Center, 100, false)]
    [InlineData(ContentAlign.Right, -20, true)]
    [InlineData(ContentAlign.Right, 40, false)]
    public void S23701_a_box_wider_than_its_words_holds_them_where_its_text_is_held(ContentAlign align, double x, bool stands)
    {
        // The words are 60 wide at 100; the box is 180.
        InlinePart[] rest = [new("text My day", 100, 6, 60, 28)];
        var box = new InlinePart("box", x, 6, 180, 28, Align: align);

        Assert.Equal(stands, InlineFit.Judge((300, 40), (300, 40), box, rest, []).Count == 0);
    }

    [Fact]
    public void S20456_a_row_built_ahead_under_the_cards_foot_is_not_judged_and_one_cut_by_the_foot_is()
    {
        var under = new InlinePart("text Receipts", 36, Card.Item2, 51, 20);
        Assert.Empty(InlineFit.Judge(Card, Card, null, [under], []));
        Assert.Single(InlineFit.Judge(Card, Card, null, [under with { Y = Card.Item2 - 5 }], []));
    }

    [Fact]
    public void S13950_a_part_that_is_no_longer_drawn_is_a_finding()
    {
        var box = new InlinePart("box", 36, 196, 252, 20);

        var findings = InlineFit.Judge(Card, Card, box, Rest, [Scroll, AddRow, Plus]);

        Assert.Equal(["\"text Renew the bike insurance\" (36,166 156.9x20) is gone"], findings);
    }

    [Fact]
    public void S13950_a_card_that_changes_size_is_a_finding()
    {
        var box = new InlinePart("box", 36, 196, 252, 20);

        Assert.Contains(InlineFit.Judge(Card, (300, 232.7), box, Rest, [Scroll, LastTask, AddRow, Plus]), f => f.StartsWith("the card", StringComparison.Ordinal));
    }

    [Fact]
    public void S13950_a_search_box_taking_the_keys_replaces_nothing_and_must_move_nothing()
    {
        // The contacts' box is there at rest: focused, it stands in for no words, and the rows keep their places.
        var search = new InlinePart("box", 12, 12, 276, 32.7);
        InlinePart[] rows = [new("text Alex Morgan", 52, 56, 120, 20), new("row", 0, 52, 300, 28)];

        Assert.Empty(InlineFit.Judge(Card, Card, search, rows, rows));
    }

    // ---- a search opened on demand ([S-13950]) ------------------------------------------------------

    // The folder at rest: its tool line's label and its two buttons, the list's viewport and three rows (listed).
    private static readonly InlinePart Label = new("text Documents", 12, 0, 70, 20);
    private static readonly InlinePart SearchButton = new("glyph E721", 236, 2, 16, 16);
    private static readonly InlinePart Items = new("scroll", 0, 24, 300, 84);
    private static readonly InlinePart[] Rows =
    [
        new("row", 0, 24, 300, 28, Listed: true), new("text Northwind", 36, 28, 66, 20, Listed: true),
        new("row #2", 0, 52, 300, 28, Listed: true), new("text Onboarding", 36, 56, 75, 20, Listed: true),
        new("row #3", 0, 80, 300, 28, Listed: true), new("text Receipts", 36, 84, 57, 20, Listed: true),
    ];

    private static readonly InlinePart[] Folder = [Label, SearchButton, Items, .. Rows];

    [Fact]
    public void S13950_a_search_opened_on_the_tool_line_stands_in_its_label_and_moves_nothing()
    {
        // The line: the label's box (its left edge, top and 20), as wide as the label's room before the buttons.
        var line = new InlinePart("box", 12, 0, 212, 20);

        Assert.Empty(InlineFit.Judge(Card, Card, line, Folder, [SearchButton, Items, .. Rows]));
    }

    [Fact]
    public void S13950_the_field_opened_over_the_list_pushed_it_down()
    {
        // The bug: the 32 field and its 8 opened under the line and every row stood 40 lower.
        var field = new InlinePart("box", 12, 24, 276, 32.7);
        InlinePart[] open = [Label, SearchButton, Items with { Y = 64.7, Height = 44 }, .. Rows.Select(r => r with { Y = r.Y + 40.7 })];

        var findings = InlineFit.Judge(Card, Card, field, Folder, open);

        Assert.Contains(findings, f => f.StartsWith("\"row\" moved", StringComparison.Ordinal));
        Assert.Contains(findings, f => f.StartsWith("\"scroll\" moved", StringComparison.Ordinal));
    }

    [Fact]
    public void S13950_typing_in_a_search_changes_what_the_rows_say_never_where_they_stand()
    {
        // "re" leaves two items, drawn on the first two rows' places; round the list nothing moved.
        var line = new InlinePart("box", 12, 0, 212, 20);
        InlinePart[] open =
        [
            SearchButton, Items,
            new("row", 0, 24, 300, 28, Listed: true), new("text Receipts", 36, 28, 57, 20, Listed: true),
            new("row #2", 0, 52, 300, 28, Listed: true), new("text Release notes", 36, 56, 90, 20, Listed: true),
        ];

        Assert.Empty(InlineFit.Judge(Card, Card, line, Folder, open, filters: true));
    }

    [Fact]
    public void S13950_a_row_a_search_draws_off_the_rows_places_is_a_finding()
    {
        var line = new InlinePart("box", 12, 0, 212, 20);
        InlinePart[] open = [SearchButton, Items, new("row", 0, 30, 300, 28, Listed: true)];

        Assert.Equal(["a row (0,30 300x28) stands on no row's place"], InlineFit.Judge(Card, Card, line, Folder, open, filters: true));
    }

    // A task list under its head, three rows of 30 and the add row at the card's foot, as the inline check draws it.
    private static readonly InlinePart[] Tasks =
    [
        new("row", 0, 30, 300, 30, Listed: true), new("row #2", 0, 60, 300, 30, Listed: true), new("row #3", 0, 90, 300, 30, Listed: true),
        new("foot", 0, 190, 300, 30, Listed: true), new("row #4", 0, 190, 300, 30, Listed: true), new("text Add a task", 36, 195, 65, 20, Listed: true),
    ];

    private static InlinePart[] Searched(InlinePart? foot) =>
    [
        new("row", 0, 30, 300, 30, Listed: true),
        .. foot is { } f ? (InlinePart[])[f, new("row #2", f.X, f.Y, f.Width, f.Height, Listed: true)] : [],
    ];

    [Fact]
    public void S13950_a_lists_foot_keeps_its_place_while_a_search_filters_the_rows()
    {
        var line = new InlinePart("box", 12, 0, 212, 20);

        Assert.Empty(InlineFit.Judge(Card, Card, line, Tasks, Searched(new("foot", 0, 190, 300, 30, Listed: true)), filters: true));
    }

    [Fact]
    public void S3850_a_lists_foot_a_search_moves_up_under_the_last_row_it_shows_is_a_finding()
    {
        // Before WR-110 the foot followed the last row a search showed; now it stays on the card's foot.
        var line = new InlinePart("box", 12, 0, 212, 20);

        Assert.Contains(
            InlineFit.Judge(Card, Card, line, Tasks, Searched(new("foot", 0, 60, 300, 30, Listed: true)), filters: true),
            f => f == "the list's foot moved from (0,190 300x30) to (0,60 300x30)");
    }

    [Fact]
    public void S3850_the_add_row_on_the_cards_foot_is_no_finding()
        => Assert.Empty(InlineFit.Judge(Card, Card, null, Tasks, Tasks));

    [Fact]
    public void S3850_an_add_row_right_under_the_last_row_with_room_under_it_is_a_finding()
    {
        // The bug (owner, 2026-12-17, WR-110: "add task should be sticked to the bottom"): three tasks in a card of 220, the
        // add row right under them at 120, 70 DIP of nothing under it.
        InlinePart[] rest = [.. Tasks.Take(3), new("foot", 0, 120, 300, 30, Listed: true), new("text Add a task", 36, 125, 65, 20, Listed: true)];

        Assert.Equal(["the list's foot (0,120 300x30) stands off the card's foot at 220 (at rest)", "the list's foot (0,120 300x30) stands off the card's foot at 220 (open)"], InlineFit.Judge(Card, Card, null, rest, rest));
    }

    [Fact]
    public void S13950_a_lists_foot_a_search_drops_is_a_finding()
    {
        var line = new InlinePart("box", 12, 0, 212, 20);

        Assert.Equal(["the list's foot (0,190 300x30) is gone"], InlineFit.Judge(Card, Card, line, Tasks, Searched(null), filters: true));
    }

    [Fact]
    public void S13950_a_lists_foot_a_search_moves_off_the_last_row_is_a_finding()
    {
        var line = new InlinePart("box", 12, 0, 212, 20);

        Assert.Contains(
            InlineFit.Judge(Card, Card, line, Tasks, Searched(new("foot", 0, 120, 300, 30, Listed: true)), filters: true),
            f => f == "the list's foot moved from (0,190 300x30) to (0,120 300x30)");
    }

    [Fact]
    public void S13950_a_search_that_finds_nothing_shows_no_row_and_no_foot()
    {
        var line = new InlinePart("box", 12, 0, 212, 20);

        Assert.Empty(InlineFit.Judge(Card, Card, line, Tasks, [], filters: true));
    }

    [Fact]
    public void S13950_a_filtering_search_still_holds_what_stands_round_the_list()
    {
        var line = new InlinePart("box", 12, 0, 212, 20);
        InlinePart[] open = [SearchButton with { X = 220 }, Items, .. Rows];

        Assert.Contains(InlineFit.Judge(Card, Card, line, Folder, open, filters: true), f => f.StartsWith("\"glyph E721\" moved", StringComparison.Ordinal));
    }

    [Fact]
    public void S13950_a_search_closed_again_leaves_everything_where_it_was()
        => Assert.Empty(InlineFit.Judge(Card, Card, null, Folder, Folder));

    [Theory]
    // What the words' and the box's baselines measured, in DIPs, and the device pixels between them on the window's composed picture (150 %)
    // and the render's (100 %).
    [InlineData(12.981, 12.95, 1.5, 1)]
    [InlineData(12.981, 12.95, 1.0, 1)]
    [InlineData(16.226, 15.11, 1.5, 1)]
    [InlineData(16.226, 15.11, 1.0, 1)]
    [InlineData(22.717, 21.58, 1.5, 2)]
    [InlineData(22.717, 21.58, 1.0, 2)]
    [InlineData(12.913, 11.00, 1.5, 2)]
    [InlineData(12.913, 11.00, 1.0, 2)]
    [InlineData(16.141, 12.84, 1.5, 6)]
    [InlineData(16.141, 12.84, 1.0, 4)]
    [InlineData(22.597, 18.34, 1.5, 7)]
    [InlineData(22.597, 18.34, 1.0, 5)]
    public void S20457_the_boxs_text_moves_onto_its_words_baseline_by_whole_device_pixels(double words, double ascent, double scale, int pixels)
        => Assert.Equal(pixels / scale, InlineFit.BaselineShift(words, ascent, scale), 6);

    [Fact]
    public void S20457_nothing_measured_moves_nothing()
    {
        Assert.Equal(0, InlineFit.BaselineShift(double.NaN, 12, 1.5));
        Assert.Equal(0, InlineFit.BaselineShift(12, 0, 1.5));
    }

    private static readonly InlineType Body = new("Segoe UI Variable Text", 14, 400);

    [Fact]
    public void S15793_a_box_in_its_words_type_is_no_finding()
    {
        var box = new InlinePart("box", 36, 196, 252, 20, Type: Body);

        Assert.Empty(InlineFit.Typed(Body, Body));
        Assert.Empty(InlineFit.Judge(Card, Card, box, [.. Rest.SkipLast(1), Line with { Type = Body }], [Scroll, LastTask, AddRow, Plus]));
    }

    [Fact]
    public void S15793_a_box_in_another_face_size_or_weight_is_a_finding()
    {
        // WR-111 (owner, 2026-12-17: "the add task button input field changes the font type when clicked").
        var box = new InlinePart("box", 36, 196, 252, 20, Type: new InlineType("Segoe UI", 15, 600));

        Assert.Equal(
            ["the box's face Segoe UI is not its words' Segoe UI Variable Text", "the box's size 15 is not its words' 14", "the box's weight 600 is not its words' 400"],
            InlineFit.Judge(Card, Card, box, [.. Rest.SkipLast(1), Line with { Type = Body }], [Scroll, LastTask, AddRow, Plus]));
    }

    [Fact]
    public void S15793_a_box_whose_text_inks_where_its_words_did_is_no_finding()
        => Assert.Null(InlineFit.Inked(new InkEdges(37.3, 200.7, 101.2, 210.5), new InkEdges(37.3, 201.3, 101.6, 210.5), 2 / 3.0));

    [Fact]
    public void S15793_a_box_whose_text_inks_higher_or_narrower_than_its_words_is_a_finding()
    {
        // The serif look's box (3.3 high) and the Harbor look's Bahnschrift drawn narrower by the platform's box.
        Assert.NotNull(InlineFit.Inked(new InkEdges(37.3, 200.7, 101.2, 210.5), new InkEdges(37.3, 197.4, 101.2, 207.2), 2 / 3.0));
        Assert.NotNull(InlineFit.Inked(new InkEdges(37.3, 200.7, 147.9, 210.5), new InkEdges(37.3, 200.7, 144.6, 210.5), 2 / 3.0));
    }

    [Fact]
    public void S15793_an_add_rows_empty_box_says_the_rows_own_words()
    {
        Assert.Null(InlineFit.Hinted("Add a task", "Add a task"));
        Assert.Equal("the empty box says \"Task name\" where its words said \"Add a task\"", InlineFit.Hinted("Add a task", "Task name"));
        Assert.NotNull(InlineFit.Hinted("Add a task", null));
    }
}
