using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Scratchpad.Tests;

/// <summary>[S-20848] What stands round the drawing at every size.</summary>
public sealed class PadFormsTests
{
    [Theory]
    [InlineData(384, 290, PadForm.Whole)]
    [InlineData(383.8, 290, PadForm.Whole)]
    [InlineData(300, 290, PadForm.Inks)]
    [InlineData(200, 290, PadForm.Titled)]
    [InlineData(100, 290, PadForm.Titled)]
    [InlineData(384, 160, PadForm.Titled)]
    [InlineData(384, 60, PadForm.Pad)]
    [InlineData(20, 20, PadForm.Pad)]
    public void S20848_the_nibs_leave_then_the_ink_bar_and_then_the_title_bar(double w, double h, PadForm form)
        => Assert.Equal(form, PadForms.Fit(new ScratchpadConfig(), w, h, 6, 3));

    [Fact]
    public void S20848_a_larger_pad_never_has_a_poorer_form()
    {
        for (var w = 20.0; w <= 800; w += 10)
        {
            for (var h = 20.0; h <= 800; h += 10)
            {
                var here = PadForms.Fit(new ScratchpadConfig(), w, h, 6, 3);
                Assert.True(PadForms.Fit(new ScratchpadConfig(), w + 10, h, 6, 3) <= here && PadForms.Fit(new ScratchpadConfig(), w, h + 10, 6, 3) <= here, $"{w}x{h}");
            }
        }
    }

    [Fact]
    public void S20855_a_drawing_stands_whole_in_the_middle_in_its_own_proportions()
    {
        var room = new PadBox(0, 0, 600, 100);
        Assert.Equal(new PadBox(200, 0, 200, 100), PadFrame.Fit(room, 2));
        Assert.Equal(new PadBox(0, 175, 100, 50), PadFrame.Fit(new PadBox(0, 0, 100, 400), 2));
        Assert.Equal(room, PadFrame.Fit(room, 6.05));
        Assert.Equal(room, PadFrame.Fit(room, 0));
    }

    [Fact]
    public void S20855_a_stroke_on_a_pad_of_another_shape_leaves_the_drawing_where_it_is()
    {
        var room = new PadBox(0, 0, 600, 100);
        var frame = PadFrame.Fit(room, 2);
        var moved = InkGeometry.Unpack(PadFrame.Moved([0, 0, 1, 1], frame, room));
        Assert.Equal((200.0, 0.0), (Math.Round(room.At(moved[0]).X, 1), room.At(moved[0]).Y));
        Assert.Equal((400.0, 100.0), (Math.Round(room.At(moved[1]).X, 1), room.At(moved[1]).Y));
    }

    [Fact]
    public void S20848_a_pad_with_its_tools_off_never_shows_them()
        => Assert.Equal(PadForm.Titled, PadForms.Fit(new ScratchpadConfig { HiddenParts = [ScratchpadPart.Tools] }, 800, 800, 6, 3));

    [Fact]
    public void S20848_a_line_is_thinner_on_a_small_pad_and_never_thicker_on_a_large_one()
    {
        Assert.Equal(1, PadForms.InkScale(384, 220));
        Assert.Equal(1, PadForms.InkScale(800, 800));
        Assert.Equal(0.125, PadForms.InkScale(100, 20));
    }
}
