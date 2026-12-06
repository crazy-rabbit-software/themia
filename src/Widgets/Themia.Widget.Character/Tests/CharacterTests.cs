using Themia.Core.Model;
using Xunit;

namespace Themia.Widget.Character.Tests;

/// <summary>[S-10200] The character widget's rules.</summary>
public sealed class CharacterTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void S10201_a_clone_keeps_its_character()
    {
        var config = new CharacterConfig { Style = CharacterStyle.Bolt };
        var clone = Assert.IsType<CharacterConfig>(config.Clone());
        Assert.NotSame(config, clone);
        Assert.Equal(CharacterStyle.Bolt, clone.Style);
    }

    [Fact]
    public void S10202_near_is_curious_over_is_happy_and_far_is_idle()
    {
        var brain = new CharacterBrain(Start);
        Assert.Equal(CharacterMood.Idle, brain.Mood);
        Assert.Equal(CharacterMood.Curious, brain.Moved(150, 0, 100, Start));
        Assert.Equal(CharacterMood.Happy, brain.Moved(10, 10, 100, Start));
        Assert.Equal(CharacterMood.Idle, brain.Moved(400, 0, 100, Start));
        Assert.Equal(CharacterMood.Idle, brain.Left(Start));
    }

    [Fact]
    public void S10202_a_click_excites_it_for_a_while_then_it_settles()
    {
        var brain = new CharacterBrain(Start);
        brain.Moved(0, 0, 100, Start);
        Assert.Equal(CharacterMood.Excited, brain.Clicked(Start));
        Assert.Equal(Start + CharacterBrain.ExcitedFor, brain.NextChange(Start));
        Assert.Equal(CharacterMood.Excited, brain.Tick(Start + TimeSpan.FromSeconds(1)));
        Assert.Equal(CharacterMood.Happy, brain.Tick(Start + CharacterBrain.ExcitedFor));
    }

    [Fact]
    public void S10202_it_gets_sleepy_then_sleeps_and_wakes_startled()
    {
        var brain = new CharacterBrain(Start);
        Assert.Equal(Start + CharacterBrain.SleepyAfter, brain.NextChange(Start));
        Assert.Equal(CharacterMood.Sleepy, brain.Tick(Start + CharacterBrain.SleepyAfter));
        Assert.Equal(Start + CharacterBrain.AsleepAfter, brain.NextChange(Start + CharacterBrain.SleepyAfter));
        var late = Start + CharacterBrain.AsleepAfter;
        Assert.Equal(CharacterMood.Asleep, brain.Tick(late));
        Assert.Null(brain.NextChange(late));

        // a far move does not wake it
        Assert.Equal(CharacterMood.Asleep, brain.Moved(900, 0, 100, late));
        Assert.Equal(CharacterMood.Startled, brain.Moved(120, 0, 100, late));
        Assert.Equal(CharacterMood.Curious, brain.Tick(late + CharacterBrain.StartledFor));
    }

    [Fact]
    public void S10202_a_pointer_near_keeps_it_awake()
    {
        var brain = new CharacterBrain(Start);
        brain.Moved(120, 0, 100, Start);
        Assert.Null(brain.NextChange(Start));
        Assert.Equal(CharacterMood.Curious, brain.Tick(Start + TimeSpan.FromMinutes(5)));
    }

    [Fact]
    public void S10203_three_turns_over_it_are_a_stroke()
    {
        var brain = new CharacterBrain(Start);
        var t = Start;
        double[] xs = [-20, 20, -20, 20, -20];
        var mood = CharacterMood.Idle;
        foreach (var x in xs)
        {
            t += TimeSpan.FromMilliseconds(200);
            mood = brain.Moved(x, 0, 100, t);
        }

        Assert.Equal(CharacterMood.Excited, mood);
    }

    [Fact]
    public void S10203_slow_turns_are_no_stroke()
    {
        var brain = new CharacterBrain(Start);
        var t = Start;
        var mood = CharacterMood.Idle;
        foreach (var x in new double[] { -20, 20, -20, 20 })
        {
            t += TimeSpan.FromSeconds(1);
            mood = brain.Moved(x, 0, 100, t);
        }

        Assert.Equal(CharacterMood.Happy, mood);
    }

    [Fact]
    public void S10204_the_gaze_turns_toward_the_pointer_and_stops_at_its_reach()
    {
        Assert.Equal(new CharacterGaze(0, 0), CharacterFace.Gaze(0, 0, 100));
        Assert.Equal(new CharacterGaze(1, 0), CharacterFace.Gaze(500, 0, 100));
        Assert.Equal(new CharacterGaze(0, -0.5), CharacterFace.Gaze(0, -50, 100));
        var far = CharacterFace.Gaze(300, 400, 100);
        Assert.Equal(1, Math.Sqrt((far.X * far.X) + (far.Y * far.Y)), 6);
    }

    [Fact]
    public void S10204_every_mood_draws_a_face()
    {
        foreach (var mood in Enum.GetValues<CharacterMood>())
        {
            var mouth = CharacterFace.Mouth(50, 70, 9, mood, out _);
            Assert.NotEmpty(ArtPath.Parse(mouth));
            if (!CharacterFace.EyesOpen(mood))
            {
                Assert.NotEmpty(ArtPath.Parse(CharacterFace.ShutEye(40, 60, 8, mood)));
            }
            else
            {
                Assert.InRange(CharacterFace.EyeOpening(mood), 0.1, 1.5);
            }
        }
    }

    [Fact]
    public void S10206_every_style_has_its_design_and_every_path_reads()
    {
        foreach (var style in Enum.GetValues<CharacterStyle>())
        {
            var design = CharacterDesigns.Of(style);
            Assert.Equal(style, design.Style);
            foreach (var shape in design.Ground.Concat(design.Body).Concat(design.Light))
            {
                var steps = ArtPath.Parse(shape.Path);
                Assert.Equal('M', steps[0].Command);
                Assert.True(shape.Fill is not null || shape.Stroke is not null, $"{style}: a shape draws nothing");
            }

            Assert.InRange(design.Frame.X, 0, design.LeftEye.X);
            Assert.InRange(design.Frame.Y, 0, design.LeftEye.Y);
            Assert.InRange(design.Frame.Right, design.RightEye.X, CharacterDesigns.Box);
            Assert.InRange(design.Frame.Bottom, design.Mouth.Y, CharacterDesigns.Box);
            Assert.InRange(design.LeftEye.X, 0, CharacterDesigns.Box);
            Assert.InRange(design.RightEye.X, design.LeftEye.X, CharacterDesigns.Box);
        }

        Assert.Equal(Enum.GetValues<CharacterStyle>().Length, CharacterDesigns.All.Count);
    }

    [Fact]
    public void S10206_path_data_reads_its_subset_and_refuses_the_rest()
    {
        var steps = ArtPath.Parse("M 1,2 3 4 C 1 2 3 4 5 6 Q 1,2 3,4 A 5 5 0 0 1 9 9 Z");
        Assert.Equal(['M', 'L', 'C', 'Q', 'A', 'Z'], steps.Select(s => s.Command));
        Assert.Throws<FormatException>(() => ArtPath.Parse("m 1 2"));
        Assert.Throws<FormatException>(() => ArtPath.Parse("1 2"));
        Assert.Throws<FormatException>(() => ArtPath.Parse("M 1"));
        Assert.Throws<FormatException>(() => ArtPath.Parse("M 1 x"));
    }
}
