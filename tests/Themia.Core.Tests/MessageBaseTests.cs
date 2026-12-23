using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-18670]..[S-18673] The message base: its one layout (WR-52) and its one data rule (WR-53, WR-54).</summary>
public sealed class MessageBaseTests
{
    /// <summary>"Couldn't reach the weather service" on one Body line, and a Retry button.</summary>
    private static readonly MessageMeasure Failed = new(Sentence: 230, Action: 64, SmallAction: 44);

    /// <summary>A quiet one: a sentence alone.</summary>
    private static readonly MessageMeasure Quiet = new(Sentence: 150);

    /// <summary>With a detail line under the sentence.</summary>
    private static readonly MessageMeasure Detailed = new(Sentence: 180, Detail: 120, Action: 64, SmallAction: 44);

    /// <summary>The same as words, as the view measures them.</summary>
    private static readonly MessageMeasure Worded = Failed with { Words = [52, 38, 24, 48, 48], Space = 5 };

    private static readonly double[] Widths = [20, 30, 40, 60, 80, 100, 110, 160, 200, 240, 300, 440, 600, 800];

    private static readonly double[] Heights = [20, 30, 40, 60, 80, 100, 130, 160, 240, 400, 800];

    [Fact]
    public void S20790_every_part_stands_inside_every_card_centred_legible_and_apart()
    {
        foreach (var m in new[] { Failed, Quiet, Detailed, Worded })
        {
            foreach (var width in Widths)
            {
                foreach (var height in Heights)
                {
                    var lay = MessageLayout.Lay(width, height, m);
                    var at = $"{width}x{height} {lay}";
                    var boxes = Drawn(lay).ToList();
                    Assert.NotEmpty(boxes);
                    foreach (var box in boxes)
                    {
                        Assert.True(box.X >= FamilySpace.CentredInsetAt(width) - 0.01 && box.Right <= width - FamilySpace.CentredInsetAt(width) + 0.01, at);
                        Assert.True(box.Y >= FamilySpace.CentredInsetAt(height) - 0.01 && box.Bottom <= height - FamilySpace.CentredInsetAt(height) + 0.01, at);
                    }

                    var block = lay.Block;
                    Assert.Equal(width - block.Right, block.X, 3);
                    Assert.Equal(height - block.Bottom, block.Y, 3);
                    Assert.True(lay.GlyphSize is 0 or >= ScaleFloor.Glyph - LayoutMath.Tolerance, at);
                    Assert.True(lay.SentenceLines == 0 || FamilyType.Body.FontSize * lay.Scale >= ScaleFloor.Text - LayoutMath.Tolerance, at);
                    Assert.True(lay.Detail.Width <= 0 || FamilyType.Caption.FontSize * lay.Scale >= ScaleFloor.Text - LayoutMath.Tolerance, at);
                    Assert.True(lay.Scale is > 0 and <= MessageLayout.MostScale, at);

                    // The button never stands without the words that say what it does.
                    Assert.True(lay.Action.Width <= 0 || lay.Sentence.Width > 0, at);
                    for (var i = 0; i < boxes.Count; i++)
                    {
                        for (var j = i + 1; j < boxes.Count; j++)
                        {
                            Assert.True(boxes[i].Right <= boxes[j].X + 0.01 || boxes[j].Right <= boxes[i].X + 0.01
                                || boxes[i].Bottom <= boxes[j].Y + 0.01 || boxes[j].Bottom <= boxes[i].Y + 0.01, at);
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void S20790_a_larger_card_never_says_less()
    {
        foreach (var m in new[] { Failed, Quiet, Detailed, Worded })
        {
            for (var width = 20.0; width < 800; width += 10)
            {
                foreach (var height in Heights)
                {
                    var here = MessageLayout.Lay(width, height, m).Says;
                    Assert.True(MessageLayout.Lay(width + 10, height, m).Says >= here, $"{width}x{height}, wider");
                    Assert.True(MessageLayout.Lay(width, height + 10, m).Says >= here, $"{width}x{height}, taller");
                }
            }
        }
    }

    [Theory]
    [InlineData(20, 20, MessageForm.Icon)]
    [InlineData(40, 20, MessageForm.Icon)]
    [InlineData(30, 400, MessageForm.Icon)]
    [InlineData(600, 20, MessageForm.Line)]
    [InlineData(300, 30, MessageForm.Line)]
    [InlineData(110, 100, MessageForm.Stack)]
    [InlineData(800, 60, MessageForm.Row)]
    [InlineData(400, 400, MessageForm.Stack)]
    public void S20790_the_parts_leave_in_one_order(double width, double height, MessageForm form)
    {
        var lay = MessageLayout.Lay(width, height, Worded);
        Assert.True(form == lay.Form, lay.ToString());
    }

    [Fact]
    public void S18671_it_stacks_at_its_type_where_the_card_holds_the_stack_and_lies_as_a_centred_row_where_it_does_not()
    {
        // Owner, 2026-12-10, WR-52: "V3 Stacked centred".
        var stack = MessageLayout.Lay(300, 200, Failed);
        Assert.Equal((MessageForm.Stack, 1.0, MessageLayout.Glyph), (stack.Form, stack.Scale, stack.GlyphSize));
        Assert.True(stack.Glyph.Bottom <= stack.Sentence.Y && stack.Sentence.Bottom <= stack.Action.Y, "glyph over sentence over action");
        Assert.Equal(MessageLayout.ActionHeight, stack.Action.Height, 6);

        // Under about 100 tall: the row, as wide as its parts, centred.
        var row = MessageLayout.Lay(440, 60, Failed);
        Assert.Equal((MessageForm.Row, 1.0), (row.Form, row.Scale));
        Assert.Equal(Failed.Sentence, row.Sentence.Width, 6);
    }

    [Fact]
    public void S20790_a_large_card_grows_the_message_gently()
    {
        Assert.Equal(1, MessageLayout.Lay(400, 400, Failed).Scale);
        Assert.InRange(MessageLayout.Lay(800, 800, Quiet).Scale, 1.01, MessageLayout.MostScale);
        Assert.Equal(MessageLayout.MostScale, MessageLayout.Lay(3000, 3000, Quiet).Scale);
    }

    [Fact]
    public void S20790_the_sentence_wraps_between_its_words_and_no_line_is_cut()
    {
        Assert.Equal(Worded.Sentence, MessageLayout.Wrapped(Worded, 1));

        // "Couldn't reach the" 124, "weather service" 101: a spare one for the text's own rounding.
        Assert.InRange(MessageLayout.Wrapped(Worded, 2), 124, 127);
        Assert.True(MessageLayout.Wrapped(Worded, 8) >= Worded.Words!.Max());
    }

    [Fact]
    public void S18671_a_parts_absence_takes_no_room()
    {
        var lay = MessageLayout.Lay(320, 240, Quiet);
        Assert.Equal(default, lay.Action);
        Assert.Equal(default, lay.Detail);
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
    public void S18670_a_line_holds_its_small_action_whole()
    {
        var lay = MessageLayout.Lay(400, 30, Failed);
        Assert.True(lay is { Form: MessageForm.Line, Small: true }, lay.ToString());
        Assert.Equal(Failed.SmallAction * lay.Scale, lay.Action.Width, 3);
    }

    private static IEnumerable<DipRect> Drawn(MessageLay lay)
        => new[] { lay.Glyph, lay.Sentence, lay.Detail, lay.Action }.Where(b => b.Width > 0 && b.Height > 0);

    /// <summary>A body its title bar left no height once laid the message at scale 0, whose NaN boxes took the app down.</summary>
    [Theory]
    [InlineData(100, 0)]
    [InlineData(0, 60)]
    [InlineData(0, 0)]
    public void S20790_no_room_is_no_message_and_no_NaN(double width, double height)
    {
        var lay = MessageLayout.Lay(width, height, new MessageMeasure(120, 0, 80, 60));
        Assert.Equal((1.0, 0.0, 0.0), (lay.Scale, lay.GlyphSize, lay.Sentence.Width));
    }

    /// <summary>A card with room for the sentence on one line once broke it into three, for a scale it did not use.</summary>
    [Fact]
    public void S20790_a_sentence_with_room_for_one_line_keeps_it()
        => Assert.Equal((1, 1.0), MessageLayout.Lay(240, 120, new MessageMeasure(138, 0, 58, 48) { Words = [36, 37, 21, 44], Space = 4 }) is var lay ? (lay.SentenceLines, lay.Scale) : default);

    [Fact]
    public void S20790_alone_the_mark_says_what_is_missing()
        => Assert.Equal(3, Enum.GetValues<StatusKind>().Select(MessageRules.Mark).Distinct().Count());
}
