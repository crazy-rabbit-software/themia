using System.Text.RegularExpressions;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-24264]..[S-24266] One switch stops everything that moves, so everything that moves asks it: a file that starts an animation, fades a
/// part, runs by the frame, turns a ring or scrolls something into sight names <c>SystemMotion</c>, or is on this list with its reason.
/// </summary>
public sealed partial class AnimationGuardTests
{
    /// <summary>What moves, and is asked for by one that asked; and what runs by the frame and moves nothing.</summary>
    private static readonly string[] AskedElsewhere =
    [
        "src/Themia.App/Services/DeviceLocationService.cs", // waits for a drawn frame before Windows' question
        "src/Themia.App/Shell/DesktopWindow.Selection.cs", // the pointer's own move, once a frame
        "src/Themia.App/Shell/FrameBuild.cs", // builds cards a slice a frame
        "src/Themia.App/Shell/LayoutRescue.cs", // counts layout passes a frame
        "src/Themia.App/Shell/Motion/HackerTile.cs", // the intros: DesktopWindow.Motion asks before one plays ([S-1010])
        "src/Themia.App/Shell/Motion/HyperspaceOverlay.cs",
        "src/Themia.App/Shell/Motion/MotionKit.cs", // makes the intros' and the confetti's animations, starts none
        "src/Themia.App/Shell/Motion/MotionShow.cs",
        "src/Themia.App/Shell/Pages/ConfettiOverlay.cs", // PageFlyout asks before it is thrown
        "src/Themia.App/Shell/Pages/UsageGauges.cs", // asks its page (PageFlyout.Glides)
        "src/Themia.Sdk.WinUI/Shell/ColorChoice.cs", // the eyedropper follows the pointer
        "src/Themia.Sdk.WinUI/Shell/FlyoutShow.cs", // waits one frame before a menu's second try ([S-25165])
    ];

    [GeneratedRegex(@"\bnew (Storyboard|(Double|Color|Point)Animation|\w+AnimationUsingKeyFrames)\b|\bStartAnimation\(|KeyFrameAnimation\(|\bnew \w*(ThemeTransition|ScalarTransition|Vector3Transition|BrushTransition|ColorTransition)\b|ImplicitAnimations|CompositionTarget\.Rendering \+=|StartBringIntoView\((?!new BringIntoViewOptions \{ AnimationDesired = false \})|\bnew ProgressRing\b|\bProgressRing \w+ = new\b|IsIndeterminate = true")]
    private static partial Regex Moves();

    [GeneratedRegex(@"\bnew (Menu|CommandBar|TextCommandBar)?Flyout\b")]
    private static partial Regex Flyouts();

    private static IEnumerable<string> Code() => RepoFiles.CSharp(RepoFiles.Src).Where(static f => !f.Contains($"{Path.DirectorySeparatorChar}Gallery{Path.DirectorySeparatorChar}", StringComparison.Ordinal) || f.Contains("Widgets", StringComparison.Ordinal));

    [Fact]
    public void S24264_everything_that_moves_asks_the_one_switch()
    {
        var offenders = Code().Where(static f => File.ReadAllText(f) is var text && Moves().IsMatch(text) && !text.Contains("SystemMotion", StringComparison.Ordinal));
        Assert.Empty(RepoFiles.AllowList(offenders, [.. AskedElsewhere]));
    }

    [Fact]
    public void S24265_every_flyout_is_asked_whether_it_may_open_with_a_move()
    {
        foreach (var file in Code())
        {
            var text = File.ReadAllText(file);
            Assert.All(Flyouts().Matches(text), m => Assert.True(
                text[..m.Index].EndsWith("StillParts.Flyout(", StringComparison.Ordinal), $"{RepoFiles.Relative(file)}: a flyout made outside StillParts.Flyout"));
        }
    }

    [Theory]
    [InlineData("var board = new Storyboard();", true)]
    [InlineData("var pass = new DoubleAnimation { From = 0, To = 1 };", true)]
    [InlineData("x.StartBringIntoView();", true)]
    [InlineData("x.StartBringIntoView(new BringIntoViewOptions { AnimationDesired = false });", false)]
    [InlineData("OpacityTransition = new ScalarTransition();", true)]
    [InlineData("private readonly ProgressRing _ring = new();", true)]
    public void S24264_the_guard_sees_what_moves(string code, bool moves) => Assert.Equal(moves, Moves().IsMatch(code));
}
