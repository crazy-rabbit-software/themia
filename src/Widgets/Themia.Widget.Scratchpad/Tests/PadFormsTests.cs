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
    [InlineData(200, 290, PadForm.Tools)]
    [InlineData(100, 290, PadForm.Titled)]
    [InlineData(384, 90, PadForm.Titled)]
    [InlineData(384, 60, PadForm.Pad)]
    [InlineData(20, 20, PadForm.Pad)]
    public void S20848_the_ink_bar_leaves_by_its_groups_and_then_the_title_bar(double w, double h, PadForm form)
        => Assert.Equal(form, PadForms.Fit(new ScratchpadConfig(), w, h, 6, 3));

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
