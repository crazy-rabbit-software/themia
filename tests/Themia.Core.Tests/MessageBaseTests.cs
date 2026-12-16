using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-18670]..[S-18674] The message base: its one layout (WR-52), its one data rule (WR-53, WR-54) and its least size.</summary>
public sealed class MessageBaseTests
{
    /// <summary>"Couldn't reach the weather service" on one Body line, and a Retry button.</summary>
    private static readonly MessageMeasure Failed = new(Sentence: 230, Action: 64, SmallAction: 44);

    /// <summary>A quiet one: a sentence alone.</summary>
    private static readonly MessageMeasure Quiet = new(Sentence: 150);

    /// <summary>With a detail line under the sentence.</summary>
    private static readonly MessageMeasure Detailed = new(Sentence: 180, Detail: 120, LineDetail: 140, Action: 64, SmallAction: 44);

    public static TheoryData<double, double> Sizes() => new()
    {
        { 220, 30 }, { 220, 60 }, { 110, 100 }, { 80, 100 }, { 160, 130 }, { 320, 240 }, { 440, 120 },
    };

    [Theory]
    [MemberData(nameof(Sizes))]
    public void S18671_every_part_stands_one_inset_inside_the_card_and_the_block_is_centred(double width, double height)
    {
        foreach (var m in new[] { Failed, Quiet, Detailed })
        {
            var lay = MessageLayout.Lay(width, height, m);
            foreach (var box in Drawn(lay))
            {
                Assert.True(box.X >= FamilySpace.Inset - 0.01, $"{width}x{height}: {box} left of the inset");
                Assert.True(box.Right <= width - FamilySpace.Inset + 0.01, $"{width}x{height}: {box} right of the inset");

                // A line's card is one line tall: centred down, inside the card; else one inset from the top and the foot.
                var edge = lay.Form == MessageForm.Line ? 0 : FamilySpace.Inset;
                Assert.True(box.Y >= edge - 0.01, $"{width}x{height}: {box} over the top");
                Assert.True(box.Bottom <= height - edge + 0.01, $"{width}x{height}: {box} under the foot");
            }

            var block = lay.Block;
            Assert.Equal(width - block.Right, block.X, 3);
            Assert.Equal(height - block.Bottom, block.Y, 3);
        }
    }

    [Fact]
    public void S18671_a_card_one_line_tall_holds_the_message_as_one_line_with_the_small_action_at_its_end()
    {
        var lay = MessageLayout.Lay(220, 30, Detailed);
        Assert.Equal(MessageForm.Line, lay.Form);
        Assert.Equal(MessageLayout.LineGlyph, lay.GlyphSize);
        Assert.Equal(MessageLayout.SmallActionHeight, lay.Action.Height);
        Assert.True(lay.Action.X >= lay.Sentence.Right, "the action stands after the words");

        // The detail is cut first: the sentence keeps its room, the detail has what is left (none here).
        Assert.True(lay.Sentence.Width > 0);
        Assert.True(lay.Detail.Width < Detailed.LineDetail);
    }

    [Fact]
    public void S18671_it_stacks_where_the_card_holds_the_stack_and_lies_as_a_centred_row_where_it_does_not()
    {
        // Owner, 2026-12-10, WR-52: "V3 Stacked centred".
        var gauge = MessageLayout.Lay(200, 150, Failed);
        Assert.Equal(MessageForm.Stack, gauge.Form);
        Assert.Equal(MessageLayout.Glyph, gauge.GlyphSize);
        Assert.True(gauge.Glyph.Bottom <= gauge.Sentence.Y && gauge.Sentence.Bottom <= gauge.Action.Y, "glyph over sentence over action");
        Assert.Equal(200 - gauge.Action.Right, gauge.Action.X, 6);

        // A 60 row is less tall than the stack: the row, as wide as its parts, centred.
        var row = MessageLayout.Lay(440, 60, Failed);
        Assert.Equal(MessageForm.Row, row.Form);
        Assert.Equal(Failed.Sentence, row.Sentence.Width);
    }

    [Fact]
    public void S18671_a_card_too_narrow_for_a_rows_words_takes_the_tight_stack()
    {
        // The tile and the forecast grid's day, 100 tall: no room for the large glyph's stack, and a row would leave its words none.
        foreach (var width in new[] { 110.0, 80.0 })
        {
            var lay = MessageLayout.Lay(width, 100, Failed);
            Assert.Equal(MessageForm.Stack, lay.Form);
            Assert.Equal(MessageLayout.LineGlyph, lay.GlyphSize);
        }
    }

    [Fact]
    public void S18671_a_parts_absence_takes_no_room()
    {
        var lay = MessageLayout.Lay(320, 240, Quiet);
        Assert.Equal(default, lay.Action);
        Assert.Equal(default, lay.Detail);
        Assert.Equal(MessageLayout.Glyph, MessageLayout.RowHeight(Quiet));
        Assert.Equal(FamilyType.Body.LineHeight + FamilyType.Caption.LineHeight, MessageLayout.RowHeight(Detailed));
    }

    [Theory]
    [InlineData(FetchStatus.Offline)]
    [InlineData(FetchStatus.Unreachable)]
    [InlineData(FetchStatus.RateLimited)]
    [InlineData(FetchStatus.SignInRequired)]
    [InlineData(FetchStatus.Forbidden)]
    [InlineData(FetchStatus.BadResponse)]
    public void S18672_data_from_before_and_a_refresh_that_failed_keep_the_face_with_the_corner_glyph(FetchStatus status)
    {
        // Owner, 2026-12-10, WR-54: "they should as good as possible keep their old state and keep showing it with a little
        // warning icon somewhere".
        Assert.Equal(MessageCase.Stale, MessageRules.Of(status, held: true, list: true));
        Assert.Equal(MessageCase.Stale, MessageRules.Of(status, held: true, list: false));
        Assert.False(MessageRules.ShowsMessage(MessageCase.Stale));
    }

    [Theory]
    [InlineData(FetchStatus.Ok)]
    [InlineData(FetchStatus.Loading)]
    [InlineData(FetchStatus.Empty)]
    public void S18672_data_from_before_and_a_refresh_that_worked_or_is_out_is_the_face(FetchStatus status)
        => Assert.Equal(MessageCase.Face, MessageRules.Of(status, held: true, list: true));

    [Fact]
    public void S18672_nothing_held_and_a_failed_load_is_the_problem_message_in_a_list()
    {
        Assert.Equal(MessageCase.Problem, MessageRules.Of(FetchStatus.Offline, held: false, list: true));
        Assert.Equal(MessageCase.Problem, MessageRules.Of(FetchStatus.Unreachable, held: false, list: true));
        Assert.Equal(StatusKind.Problem, MessageRules.Tone(MessageCase.Problem));
    }

    [Fact]
    public void S18672_a_list_empty_or_loading_is_the_quiet_message()
    {
        Assert.Equal(MessageCase.Quiet, MessageRules.Of(FetchStatus.Empty, held: false, list: true));
        Assert.Equal(MessageCase.Quiet, MessageRules.Of(FetchStatus.Loading, held: false, list: true));
        Assert.Equal(StatusKind.Empty, MessageRules.Tone(MessageCase.Quiet));
    }

    [Theory]
    [InlineData(FetchStatus.NotConfigured, true)]
    [InlineData(FetchStatus.NotConfigured, false)]
    [InlineData(FetchStatus.SignInRequired, false)]
    [InlineData(FetchStatus.Forbidden, false)]
    public void S18672_not_set_up_or_access_denied_with_nothing_held_is_the_set_up_message(FetchStatus status, bool held)
    {
        Assert.Equal(MessageCase.Setup, MessageRules.Of(status, held, list: true));
        Assert.Equal(StatusKind.Setup, MessageRules.Tone(MessageCase.Setup));
    }

    [Theory]
    [InlineData(FetchStatus.Loading)]
    [InlineData(FetchStatus.Offline)]
    [InlineData(FetchStatus.Empty)]
    [InlineData(FetchStatus.Ok)]
    public void S18673_a_face_that_is_no_list_keeps_its_face_while_loading_offline_or_without_data(FetchStatus status)
    {
        // Owner, 2026-12-10, WR-53: "Keep face with "--"".
        Assert.Equal(MessageCase.Face, MessageRules.Of(status, held: false, list: false));
    }

    [Fact]
    public void S18673_a_face_that_is_no_list_swaps_for_the_message_on_a_real_error()
        => Assert.Equal(MessageCase.Problem, MessageRules.Of(FetchStatus.Unreachable, held: false, list: false));

    [Fact]
    public void S18672_a_kit_screen_takes_the_case_its_kind_says()
    {
        KitScreen Screen(KitScreenKind kind, params string[] problems) => new(kind, "x", false, problems);
        Assert.Equal(MessageCase.Face, MessageRules.Of(Screen(KitScreenKind.Items)));
        Assert.Equal(MessageCase.Stale, MessageRules.Of(Screen(KitScreenKind.Items, "Work: No network")));
        Assert.Equal(MessageCase.Setup, MessageRules.Of(Screen(KitScreenKind.SignInRequired)));
        Assert.Equal(MessageCase.Setup, MessageRules.Of(Screen(KitScreenKind.NoAccounts)));
        Assert.Equal(MessageCase.Problem, MessageRules.Of(Screen(KitScreenKind.Problem)));
        Assert.Equal(MessageCase.Quiet, MessageRules.Of(Screen(KitScreenKind.Empty)));
        Assert.Equal(MessageCase.Quiet, MessageRules.Of(Screen(KitScreenKind.Loading)));
    }

    [Fact]
    public void S18674_the_least_holds_the_action_whole_and_a_few_characters_of_the_sentence()
    {
        // The forecast curve's old least, 60 wide: its Retry was cut to "R".
        Assert.False(MessageLayout.Holds(60, 168, Failed));
        var least = MessageLayout.LeastWidth(168, Failed);
        Assert.True(MessageLayout.Holds(least, 168, Failed));
        Assert.False(MessageLayout.Holds(least - 1, 168, Failed));
        var lay = MessageLayout.Lay(least, 168, Failed);
        Assert.Equal(Failed.Action, lay.Action.Width, 3);
        Assert.True(lay.Sentence.Width * lay.SentenceLines >= MessageLayout.MinText - 0.01);
    }

    [Fact]
    public void S18674_a_line_holds_its_small_action_whole()
    {
        var least = MessageLayout.LeastWidth(30, Failed);
        var lay = MessageLayout.Lay(least, 30, Failed);
        Assert.Equal(MessageForm.Line, lay.Form);
        Assert.Equal(Failed.SmallAction, lay.Action.Width, 3);
    }

    [Fact]
    public void S19682_a_face_that_scales_as_one_is_held_along_its_shape_in_whole_cells_never_widened()
    {
        // A small gauge's least (WR-99): the message at its least height would want a card wider than its natural.
        var spec = new Themia.Sdk.Bases.Gauge.GaugeSpec(ReadoutRules.Split("100%"), Title: true);
        var sizing = Themia.Sdk.Bases.Gauge.GaugeLayout.Sizing(spec);
        Assert.True(MessageLayout.LeastWidth(sizing.Min.Height, MessageLayout.Widest) > sizing.Natural.Width);

        var held = MessageLayout.Holding(sizing);
        Assert.Equal(sizing.Natural, held.Natural);
        Assert.Equal(sizing.Max, held.Max);
        Assert.True(held.Min.Width <= held.Natural.Width && held.Min.Height <= held.Natural.Height);
        Assert.True(MessageLayout.Holds(held.Min.Width, held.Min.Height, MessageLayout.Widest), $"{held.Min}");
        Assert.True(held.Min.Width % 10 == 0 && held.Min.Height % 10 == 0, $"{held.Min}: not whole cells");
        Assert.True(held.Min.Width < MessageLayout.LeastWidth(sizing.Min.Height, MessageLayout.Widest), "widened at a flat least");
    }

    private static IEnumerable<DipRect> Drawn(MessageLay lay)
        => new[] { lay.Glyph, lay.Sentence, lay.Detail, lay.Action }.Where(b => b.Width > 0 && b.Height > 0);
}
