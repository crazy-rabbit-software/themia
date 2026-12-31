using Themia.Core.Model;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24845] A surface whose window did not follow its display's scale is made anew, once.</summary>
public sealed class SurfaceScalesTests
{
    private const string Panel = @"\\?\display#a";

    [Fact]
    public void S24845_issue_220_a_window_left_at_the_first_of_two_scales_is_made_anew()
    {
        var scales = new SurfaceScales();

        // 200 %, then Windows' recommended 250 % for the new resolution, which the window took; then 225 %, which it missed.
        Assert.Equal(ScaleStep.None, scales.Judge(Panel, 192, 192));
        Assert.Equal(ScaleStep.None, scales.Judge(Panel, 240, 240));
        Assert.Equal(ScaleStep.LookAgain, scales.Judge(Panel, 216, 240));
        Assert.Equal(ScaleStep.MakeAnew, scales.Judge(Panel, 216, 240));
        Assert.Equal(ScaleStep.None, scales.Judge(Panel, 216, 216));
    }

    [Fact]
    public void S24845_a_window_told_a_moment_later_keeps_its_cards()
    {
        var scales = new SurfaceScales();

        Assert.Equal(ScaleStep.LookAgain, scales.Judge(Panel, 240, 192));
        Assert.Equal(ScaleStep.None, scales.Judge(Panel, 240, 240));

        // Another change is looked at from the start: what was seen before the window followed does not count.
        Assert.Equal(ScaleStep.LookAgain, scales.Judge(Panel, 240, 192));
    }

    [Fact]
    public void S24845_while_the_scale_still_changes_every_look_is_the_first()
    {
        var scales = new SurfaceScales();

        Assert.Equal(ScaleStep.LookAgain, scales.Judge(Panel, 240, 192));
        Assert.Equal(ScaleStep.LookAgain, scales.Judge(Panel, 216, 192));
        Assert.Equal(ScaleStep.LookAgain, scales.Judge(Panel, 216, 240));
        Assert.Equal(ScaleStep.MakeAnew, scales.Judge(Panel, 216, 240));
    }

    [Fact]
    public void S24845_a_new_window_that_does_not_follow_either_is_left_and_said_once()
    {
        var scales = new SurfaceScales();
        scales.Judge(Panel, 216, 240);
        Assert.Equal(ScaleStep.MakeAnew, scales.Judge(Panel, 216, 240));

        Assert.Equal(ScaleStep.GiveUp, scales.Judge(Panel, 216, 240));
        Assert.Equal(ScaleStep.None, scales.Judge(Panel, 216, 240));
        Assert.Equal(ScaleStep.None, scales.Judge(Panel, 216, 192));

        // The display at another scale is another question.
        Assert.Equal(ScaleStep.LookAgain, scales.Judge(Panel, 192, 240));
        Assert.Equal(ScaleStep.MakeAnew, scales.Judge(Panel, 192, 240));
    }

    [Fact]
    public void S24845_a_scale_nobody_could_read_says_nothing_and_displays_are_judged_apart()
    {
        var scales = new SurfaceScales();

        Assert.Equal(ScaleStep.None, scales.Judge(Panel, 0, 240));
        Assert.Equal(ScaleStep.None, scales.Judge(Panel, 216, 0));
        Assert.Equal(ScaleStep.LookAgain, scales.Judge(Panel, 216, 240));
        Assert.Equal(ScaleStep.LookAgain, scales.Judge("other", 216, 240));
        Assert.Equal(ScaleStep.MakeAnew, scales.Judge(Panel, 216, 240));
    }
}
