using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.Scratchpad.Tests;

/// <summary>[S-21713] [S-21714] Where a drawing stands on a pad of any size.</summary>
public sealed class PadFrameTests
{
    private static readonly SizeDip Made = new(300, 160);

    private static List<InkStroke> Ink(params double[] points) => [new InkStroke { Width = 4, Points = [.. points] }];

    [Fact]
    public void S21713_a_drawing_is_never_larger_than_it_was_made_and_stands_at_the_top_left()
    {
        foreach (var (w, h) in new[] { (300.0, 160.0), (800, 160), (300, 700), (800, 800) })
        {
            Assert.Equal(new PadView(new PadBox(0, 0, 300, 160), 1), PadFrame.Drawn(Ink(0, 0, 1, 1), Made, w, h));
        }
    }

    [Fact]
    public void S21713_only_ink_that_does_not_fit_shrinks_it_and_as_one()
    {
        Assert.Equal(0.5, PadFrame.Drawn(Ink(0, 0, 1, 1), Made, 150, 160).Scale);
        Assert.Equal(1, PadFrame.Drawn(Ink(0, 0, 0.5, 0.5), Made, 162, 92).Scale);
        Assert.Equal(0.5, PadFrame.Drawn(Ink(0, 0, 0.5, 0.5), Made, 81, 160).Scale);
        Assert.Equal(1, PadFrame.Drawn([], Made, 20, 20).Scale);
    }

    [Fact]
    public void S21711_the_ink_alone_stands_in_the_middle_whole_and_never_enlarged()
    {
        var strokes = Ink(0.5, 0.5, 0.7, 0.5);
        var ink = PadFrame.Ink(strokes, Made);
        Assert.Equal(new PadBox(148, 78, 64, 4), ink);
        var small = PadFrame.Cropped(strokes, Made, 32, 32);
        Assert.Equal(0.5, small.Scale);
        Assert.Equal(16, small.Frame.At(new InkPoint(0.6, 0.5)).X, 6);
        Assert.Equal(16, small.Frame.At(new InkPoint(0.6, 0.5)).Y, 6);
        Assert.Equal(1, PadFrame.Cropped(strokes, Made, 700, 700).Scale);
    }

    [Fact]
    public void S21714_a_stroke_past_the_drawing_grows_it_and_moves_nothing()
    {
        var (frame, room) = (new PadBox(0, 0, 300, 160), new PadBox(0, 0, 600, 100));
        var grown = PadFrame.Grown(frame, room, blank: false);
        Assert.Equal(new PadBox(0, 0, 600, 160), grown);
        var moved = InkGeometry.Unpack(PadFrame.Moved([0.5, 0.5, 1, 1], frame, grown));
        Assert.Equal((150.0, 80.0), (grown.At(moved[0]).X, grown.At(moved[0]).Y));
        Assert.Equal((300.0, 160.0), (grown.At(moved[1]).X, grown.At(moved[1]).Y));
        Assert.Equal(room, PadFrame.Grown(frame, room, blank: true));
    }

    [Fact]
    public void S21713_the_pad_of_a_drawing_kept_without_its_width_is_a_new_cards_across()
    {
        Assert.Equal(new SizeDip(300, 200), PadFrame.Made(new ScratchpadConfig()));
        Assert.Equal(new SizeDip(300, 100), PadFrame.Made(new ScratchpadConfig { Shape = 3 }));
        Assert.Equal(new SizeDip(300, 300), PadFrame.Made(new ScratchpadConfig { Shape = 1, Across = double.NaN }));
        Assert.Equal(new SizeDip(500, 250), PadFrame.Made(new ScratchpadConfig { Shape = 2, Across = 500 }));
    }

    [Fact]
    public void S21713_full_screen_is_the_cards_paper_and_a_new_pads_for_a_card_not_drawn_on()
    {
        Assert.Equal(new SizeDip(600, 400), PadFrame.Paper(new SizeDip(300, 200), 0.5, new SizeDip(600, 100)));
        Assert.Equal(new SizeDip(365, 200), PadFrame.Paper(null, 0.1, new SizeDip(365, 100)));
    }
}
