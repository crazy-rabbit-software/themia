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

    /// <summary>A pad alone, drawn on or a picture, with the drawing fitted to it.</summary>
    private static PadPlan Fitted(List<InkStroke> strokes, SizeDip made, double w, double h, bool draws = true, double inset = 12)
    {
        var plan = new PadPlan { Draws = draws, Pad = new(0, 0, w, h), Within = new(inset, inset, Math.Max(0, w - (2 * inset)), Math.Max(0, h - (2 * inset))) };
        return plan with { Scale = PadFrame.Needs(strokes, made).In(plan) };
    }

    private static double Fits(List<InkStroke> strokes, double w, double h, bool draws = true, double inset = 12) => Fitted(strokes, Made, w, h, draws, inset).Scale;

    [Fact]
    public void S21713_a_drawing_is_never_larger_than_it_was_made_and_stands_in_the_middle()
    {
        var strokes = Ink(0.2, 0.2, 0.8, 0.8);
        foreach (var (w, h) in new[] { (300.0, 160.0), (800, 160), (300, 700), (800, 800) })
        {
            Assert.Equal(1, Fits(strokes, w, h));
            Assert.Equal(new PadView(new PadBox((w - 300) / 2, (h - 160) / 2, 300, 160), 1), PadFrame.Drawn(strokes, Made, Fitted(strokes, Made, w, h)));
        }
    }

    [Fact]
    public void S21713_only_ink_that_does_not_fit_shrinks_it_and_as_one()
    {
        // Ink 64 wide: as made with 12 at each side, inside the inset where that is not there, and to the edges on a Transparent card.
        Assert.Equal(1, Fits(Ink(0.4, 0.4, 0.6, 0.6), 88, 160));
        Assert.Equal(0.5, Fits(Ink(0.4, 0.4, 0.6, 0.6), 56, 160));
        Assert.Equal(0.5, Fits(Ink(0.4, 0.4, 0.6, 0.6), 32, 160, inset: 0));
        Assert.Equal(1, Fits([], 20, 20));
    }

    [Fact]
    public void S21713_the_ink_is_whole_in_every_pad_moved_no_further_than_it_must()
    {
        foreach (var strokes in new[] { Ink(0, 0, 0.2, 0.2), Ink(0.8, 0.7, 1, 1), Ink(0, 0, 1, 1), Ink(0.4, 0.1, 0.5, 0.9) })
        {
            var ink = PadFrame.Ink(strokes, Made);
            for (var w = 40; w <= 800; w += 10)
            {
                for (var h = 40; h <= 400; h += 20)
                {
                    var view = PadFrame.Drawn(strokes, Made, Fitted(strokes, Made, w, h));
                    var (left, top) = (view.Frame.X + (Math.Max(0, ink.X) * view.Scale), view.Frame.Y + (Math.Max(0, ink.Y) * view.Scale));
                    var (right, bottom) = (view.Frame.X + (Math.Min(300, ink.X + ink.Width) * view.Scale), view.Frame.Y + (Math.Min(160, ink.Y + ink.Height) * view.Scale));
                    Assert.True(left >= -1e-6 && top >= -1e-6 && right <= w + 1e-6 && bottom <= h + 1e-6, $"{w}x{h}");
                    Assert.True(w < 324 || Math.Abs(view.Frame.X - ((w - (300 * view.Scale)) / 2)) < 1e-6, $"{w}x{h}");
                }
            }
        }
    }

    [Fact]
    public void S21711_the_ink_alone_stands_in_the_middle_whole_and_never_enlarged()
    {
        var strokes = Ink(0.5, 0.5, 0.7, 0.5);
        var ink = PadFrame.Ink(strokes, Made);
        Assert.Equal(new PadBox(148, 78, 64, 4), ink);
        Assert.Equal(0.5, Fits(strokes, 32, 32, draws: false));
        Assert.Equal(1, Fits(strokes, 700, 700, draws: false));
        var small = PadFrame.Cropped(strokes, Made, 32, 32, 0.5);
        Assert.Equal(16, small.Frame.At(new InkPoint(0.6, 0.5)).X, 6);
        Assert.Equal(16, small.Frame.At(new InkPoint(0.6, 0.5)).Y, 6);
    }

    /// <summary>Where the drawing stands as made a stroke may go to the pad's edges, where it is shown smaller to the card's inset: it stays where it was as the pen is lifted.</summary>
    [Theory]
    [InlineData(600, 100)]
    [InlineData(300, 160)]
    [InlineData(250, 400)]
    [InlineData(120, 90)]
    public void S21714_a_stroke_moves_nothing(double w, double h)
    {
        var strokes = Ink(0.3, 0.3, 0.8, 0.6);
        var room = new PadBox(0, 0, w, h);
        var plan = Fitted(strokes, Made, w, h);
        var before = PadFrame.Drawn(strokes, Made, plan);
        var paper = PadFrame.Repapered(before.Frame, room, strokes);
        Assert.Equal(room, paper);

        var seen = InkGeometry.Unpack(strokes[0].Points).Select(before.Frame.At).ToList();
        strokes[0].Points = PadFrame.Moved(strokes[0].Points, before.Frame, paper);
        var (x, y) = plan.Scale < 1 ? (20 / w, 20 / h) : (0, 0);
        strokes.Add(new InkStroke { Width = 4, Points = [x, y, 1 - x, 1 - y] });
        var made = new SizeDip(paper.Width / before.Scale, paper.Height / before.Scale);
        var next = Fitted(strokes, made, w, h);
        Assert.InRange(next.Scale, before.Scale - 1e-3, before.Scale + 1e-3);
        var after = PadFrame.Drawn(strokes, made, next);
        foreach (var (was, now) in seen.Zip(InkGeometry.Unpack(strokes[0].Points).Select(after.Frame.At)))
        {
            // A point is kept to four places of the paper.
            Assert.InRange(now.X, was.X - 0.1, was.X + 0.1);
            Assert.InRange(now.Y, was.Y - 0.1, was.Y + 0.1);
        }
    }

    [Fact]
    public void S21714_a_stroke_an_undo_can_bring_back_past_the_pad_keeps_its_place()
    {
        var frame = new PadBox(-50, 0, 300, 160);
        Assert.Equal(new PadBox(-50, 0, 250, 160), PadFrame.Repapered(frame, new PadBox(0, 0, 200, 160), Ink(0, 0.5, 0.5, 0.5)));
        Assert.Equal(new PadBox(0, 0, 200, 160), PadFrame.Repapered(frame, new PadBox(0, 0, 200, 160), []));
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
        var strokes = Ink(0.4, 0.4, 0.6, 0.6);
        var shown = new PadView(new PadBox(20, -10, 150, 80), 0.5);
        var (paper, at) = PadFrame.Paper(new SizeDip(300, 200), shown, strokes, Made);
        Assert.Equal((new SizeDip(600, 400), new PadBox(40, -20, 300, 160)), (paper, at));
        Assert.Equal(shown, PadFrame.Zoomed(at, 0.5));

        // A new pad's, larger where the ink needs it, the drawing in its middle.
        (paper, at) = PadFrame.Paper(null, new PadView(default, 0.1), strokes, Made);
        Assert.Equal((new SizeDip(300, 200), new PadBox(0, 20, 300, 160)), (paper, at));
        Assert.Equal(new SizeDip(500, 200), PadFrame.Paper(null, default, Ink(0, 0, 1, 1), new SizeDip(500, 100)).Paper);
    }
}
