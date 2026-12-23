using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21000]..[S-21004] The rules the controls' cards share: the form of a box, the head line's frame, the running line, a fact's row, what plays.</summary>
public sealed class CardPartsTests
{
    [Theory]
    [InlineData(20, 20, CardForm.Strip)]
    [InlineData(800, 20, CardForm.Strip)]
    [InlineData(80, 30, CardForm.Line)]
    [InlineData(300, 59, CardForm.Line)]
    [InlineData(60, 60, CardForm.Stack)]
    [InlineData(90, 400, CardForm.Stack)]
    [InlineData(110, 60, CardForm.Head)]
    [InlineData(110, 100, CardForm.Block)]
    [InlineData(110, 90, CardForm.Block)]
    [InlineData(160, 100, CardForm.Head)]
    [InlineData(300, 60, CardForm.Head)]
    [InlineData(590, 400, CardForm.Head)]
    [InlineData(600, 60, CardForm.Halves)]
    public void S21000_the_shape_of_the_box_picks_the_form(double width, double height, CardForm form)
        => Assert.Equal(form, CardForms.For(width, height, BlockReach.Tile));

    [Theory]
    [InlineData(110, 90, CardForm.Head)]
    [InlineData(110, 100, CardForm.Block)]
    [InlineData(250, 100, CardForm.Block)]
    [InlineData(260, 100, CardForm.Head)]
    public void S21000_a_levels_block_reaches_further_and_starts_later(double width, double height, CardForm form)
        => Assert.Equal(form, CardForms.For(width, height, BlockReach.Level));

    [Fact]
    public void S21000_the_halves_meet_and_fill_the_card()
    {
        foreach (var width in new[] { 600.0, 610, 755, 800 })
        {
            var (left, right) = CardForms.Halves(width, 200);
            Assert.Equal((0, left.Width, width), (left.X, right.X, right.X + right.Width));
            Assert.Equal(Math.Round(right.X), right.X);

            // On a transparent card, whose halves keep no side of their own, the same room lies between them.
            var (first, second) = CardForms.Halves(width, 200, bare: true);
            Assert.Equal((0, first.Width + 24, width), (first.X, second.X, second.X + second.Width));
            Assert.Equal(Math.Round(second.X), second.X);
        }
    }

    [Fact]
    public void S21001_the_two_lines_stand_on_the_middle_of_the_60_beside_the_mark()
    {
        var line = TopLine.Of(300, 32, 8, context: true, end: 40, endHeight: 20);
        Assert.Equal(new GraphBox(12, 14, 32, 32), line.Mark);
        Assert.Equal(new GraphBox(52, 12, 184, 20), line.Name);
        Assert.Equal(new GraphBox(52, 32, 184, 16), line.Context);
        Assert.Equal(new GraphBox(248, 20, 40, 20), line.End);
    }

    [Fact]
    public void S21001_a_name_alone_stands_on_the_middle_and_a_transparent_card_has_no_inset()
    {
        Assert.Equal(new GraphBox(12, 20, 276, 20), TopLine.Of(300, 0, 0, context: false).Name);
        Assert.Equal(new GraphBox(0, 20, 300, 20), TopLine.Of(300, 0, 0, context: false, bare: true).Name);
    }

    [Theory]
    [InlineData(300, 60, 12, 52)]
    [InlineData(300, 30, 12, 26)]
    [InlineData(80, 20, 6, 18)]
    [InlineData(20, 20, 6, 18)]
    public void S21002_the_running_line_keeps_clear_of_the_cards_corners(double width, double height, double x, double y)
        => Assert.Equal(new GraphBox(x, y, width - (2 * x), 2), RunningLine.Box(width, height));

    [Theory]
    [InlineData(29, 0)]
    [InlineData(30, 1)]
    [InlineData(89, 2)]
    [InlineData(400, 4)]
    [InlineData(-5, 0)]
    public void S21003_rows_stand_whole_or_not_at_all(double height, int count) => Assert.Equal(count, FactRows.Count(4, height));

    [Fact]
    public void S21003_the_value_ends_on_the_inset_and_the_name_keeps_its_distance()
    {
        var row = new FactRow("Battery", FactValue.Plain("3 h 41 min left"), FactValue.Plain("78 %"));
        var wide = FactRows.Of(row, 300, 46, [100, 32]);
        Assert.Equal((0, 288.0), (wide.Said, wide.Value.X + wide.Value.Width));
        Assert.Equal(wide.Value.X - 12, wide.Name.X + wide.Name.Width);

        // Beside its whole name only the shorter one stands.
        Assert.Equal(1, FactRows.Of(row, 160, 46, [100, 32]).Said);
    }

    [Theory]
    [InlineData("5 h", 21)]
    [InlineData("5 h ", 28)]
    [InlineData("5 h\u00A0", 28)]
    [InlineData("5 h\u202F", 28)]
    [InlineData(" h", 14)]
    [InlineData("\u00A0", 7)]
    [InlineData("", 0)]
    public void S21005_a_ruler_counts_the_spaces_at_a_texts_end_that_its_block_leaves_out(string text, double wide)
        => Assert.Equal(wide, RuledText.Wide(text, t => t.TrimEnd().Length * 7));

    [Theory]
    [InlineData(1)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(1.75)]
    [InlineData(2.25)]
    public void S21005_a_text_at_a_lines_end_never_passes_it_and_never_loses_room_at_any_scale(double scale)
    {
        static bool Whole(double pixels) => Math.Abs(pixels - Math.Round(pixels)) < 0.01;
        for (var length = 1.0; length <= 200; length++)
        {
            var (from, held) = CardPixels.On(388 - length, length, scale, fromEnd: true);
            Assert.True(from + held <= 388.001 && held >= length - 0.001, $"{length} at {scale}: {from} + {held}");
            Assert.True(Whole(from * scale) && Whole((from + held) * scale));

            var (at, wide) = CardPixels.On(length, 57, scale, fromEnd: false);
            Assert.True(at <= length + 0.001 && wide >= 57 - 0.001 && Whole(at * scale) && Whole((at + wide) * scale));
        }

        // At 150 %: 137 long, asked to end on 388 (582 pixels), which the layout's own rounding ended on 583.
        Assert.Equal(388, CardPixels.On(251, 137, 1.5, fromEnd: true).Start + CardPixels.On(251, 137, 1.5, fromEnd: true).Length, 6);
    }

    [Fact]
    public void S21003_a_name_is_said_in_the_longest_way_that_stands_whole_beside_a_value()
    {
        var row = new FactRow("First light tomorrow", FactValue.Plain("in 9 h 12 min"), FactValue.Plain("06:58")) { Shorter = ["First light"] };
        (int, int) At(double width) => (FactRows.Of(row, width, [130, 66], [90, 36]).Named, FactRows.Of(row, width, [130, 66], [90, 36]).Said);

        // 12 at each side and 12 between: the value gives way first, then the name, and the short name has the long value again where it fits.
        Assert.Equal([(0, 0), (0, 1), (1, 0), (1, 1), (1, 1)], new double[] { 256, 255, 201, 191, 100 }.Select(At));

        var alone = new FactRow("Tomorrow") { Shorter = ["Thu"] };
        Assert.Equal((0, 1), (FactRows.Of(alone, 84, [60, 24], []).Named, FactRows.Of(alone, 83, [60, 24], []).Named));
        Assert.Equal(-1, FactRows.Of(alone, 83, [60, 24], []).Said);
    }

    [Fact]
    public void S21003_what_is_read_can_carry_a_colour_its_unit_never()
    {
        var plain = FactValue.Figure("91 %");
        Assert.Equal([ColourRole.TextPrimary, ColourRole.TextSecondary], plain.Pieces.Select(p => p.Ink()));
        Assert.Equal([ColourRole.Accent, ColourRole.TextSecondary], plain.In(ColourRole.Accent).Pieces.Select(p => p.Ink()));
        Assert.Equal(plain.Text, plain.In(ColourRole.Accent).Text);
    }

    [Fact]
    public void S21003_the_bar_is_60_from_260_on_and_short_only_where_no_figure_stands()
    {
        var app = new FactRow("Spotify") { Share = 0.8, Led = true, Main = true };
        Assert.Equal((60, 32, 0), (FactRows.Of(app, 260, 50, []).Bar.Width, FactRows.Of(app, 200, 50, []).Bar.Width, FactRows.Of(app, 180, 50, []).Bar.Width));
        Assert.Equal((12, 36), (FactRows.Of(app, 300, 50, []).Lead.X, FactRows.Of(app, 300, 50, []).Name.X));

        var device = new FactRow("Pen", FactValue.Figure("18 %")) { Share = 0.18 };
        Assert.Equal((60, 0), (FactRows.Of(device, 300, 24, [28], 40).Bar.Width, FactRows.Of(device, 200, 24, [28], 40).Bar.Width));

        // The value's column is shared, so the bars of rows with other figures end on one line.
        Assert.Equal(FactRows.Of(device, 300, 24, [28], 40).Bar, FactRows.Of(device, 300, 24, [40], 40).Bar);
    }

    [Fact]
    public void S21003_no_part_of_a_row_lies_over_another_at_any_width()
    {
        foreach (var row in new[]
        {
            new FactRow("Name", FactValue.Plain("a"), FactValue.Plain("b")),
            new FactRow("Name", FactValue.Plain("a"), FactValue.Plain("b")) { Share = 0.5, Led = true },
            new FactRow("Name") { Share = 0.5 },
        })
        {
            for (var width = 100.0; width <= 800; width++)
            {
                var b = FactRows.Of(row, width, 60, row.Values.Count > 0 ? [120, 40] : [], 40);
                var at = 12.0;
                foreach (var box in new[] { b.Lead, b.Name, b.Bar, b.Value }.Where(box => box.Width > 0))
                {
                    Assert.True(box.X >= at, $"{width}: {box} from {at}");
                    Assert.Equal(Math.Round(box.X), box.X);
                    at = box.X + box.Width;
                }

                Assert.Equal(width - 12, at);
            }
        }
    }

    [Fact]
    public void S21003_the_words_round_a_reading_are_quiet()
    {
        Assert.Equal([new FactPiece("78 %", false), new FactPiece(", ", true), new FactPiece("3 h 41 min", false), new FactPiece(" left", true)],
            FactValue.Of("78 %, 3 h 41 min left", "78 %", "3 h 41 min").Pieces);
        Assert.Equal([new FactPiece("18", false), new FactPiece(" %", true)], FactValue.Figure("18 %").Pieces);
        Assert.Equal([new FactPiece("Warm", false)], FactValue.Of("Warm", "07:30").Pieces);
    }

    private static AudioSessionInfo Session(string name, bool active = true, bool muted = false, bool system = false)
        => new(name + "#1", name.ToLowerInvariant(), name, null, 0.5, muted, active, system);

    [Fact]
    public void S21004_what_is_heard_goes_by_name_without_the_silent_the_muted_and_windows_own()
    {
        var heard = PlayingApps.Heard([Session("Spotify"), Session("Steam", muted: true), Session("Discord", active: false), Session("Microsoft Edge"), Session("Sounds", system: true), Session("Microsoft Teams")]);
        Assert.Equal(["Microsoft Edge", "Microsoft Teams", "Spotify"], heard.Select(r => r.Name));
        Assert.Equal(["Microsoft Edge and 2 more", "Edge and 2 more", "3 apps"], PlayingApps.Says(heard, narrow: false));
        Assert.Equal(["3 apps"], PlayingApps.Says(heard, narrow: true));
    }

    [Fact]
    public void S21004_one_app_is_its_name_and_none_says_nothing()
    {
        Assert.Equal(["Spotify", "1 app"], PlayingApps.Says(PlayingApps.Heard([Session("Spotify")]), narrow: false));
        Assert.Empty(PlayingApps.Says([], narrow: false));
        Assert.Equal(("Edge", "Microsoft "), (PlayingApps.Short("Microsoft Edge"), PlayingApps.Short("Microsoft ")));
    }
}
