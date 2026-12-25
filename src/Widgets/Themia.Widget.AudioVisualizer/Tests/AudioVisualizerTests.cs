using Themia.App.Services;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.AudioVisualizer.Tests;

/// <summary>The audio visualizer: its styles and the ones that went, where its graph stands in every box, and when it is silent.</summary>
public class AudioVisualizerTests
{
    public static TheoryData<AudioVisualizerStyle> Styles => [.. Enum.GetValues<AudioVisualizerStyle>()];

    private static VisualizerFace Face(AudioVisualizerStyle style, double width, double height, double bar = 0, bool edgeless = false)
        => VisualizerArrangement.Fit(style, new MeterRoom(width, height, bar, Edgeless: edgeless));

    // ---- styles ------------------------------------------------------------------------------------

    [Fact]
    public void S21331_three_styles_the_wave_first_each_with_its_natural_size()
    {
        IStyled config = new AudioVisualizerConfig();
        Assert.Equal(["wave", "bars", "ring"], config.Styles.Select(s => s.Name));
        Assert.Equal(AudioVisualizerStyle.Wave, new AudioVisualizerConfig().Style);
        Assert.Equal(new SizeDip(300, 130), VisualizerArrangement.Sizing(new AudioVisualizerConfig()).Natural);
        Assert.Equal(new SizeDip(300, 130), VisualizerArrangement.Sizing(new AudioVisualizerConfig { Style = AudioVisualizerStyle.Bars }).Natural);
        Assert.Equal(new SizeDip(200, 200), VisualizerArrangement.Sizing(new AudioVisualizerConfig { Style = AudioVisualizerStyle.Ring }).Natural);
    }

    [Theory]
    [InlineData("mirrored", AudioVisualizerStyle.Bars)]
    [InlineData("led", AudioVisualizerStyle.Bars)]
    [InlineData("radial", AudioVisualizerStyle.Ring)]
    [InlineData("waveform", AudioVisualizerStyle.Wave)]
    public void S21332_a_widget_saved_in_a_style_that_went_loads_in_its_successor_said_once(string saved, AudioVisualizerStyle successor)
    {
        var parsed = ConfigJson.Parse("AudioVisualizer", $$"""{"kind":"audioVisualizer","style":"{{saved}}"}""");

        Assert.Equal(successor, Assert.IsType<AudioVisualizerConfig>(parsed.State!.Views[0].Find("w")!.Config).Style);
        Assert.Single(parsed.Repairs, r => r.Contains("style retired", StringComparison.Ordinal));
        Assert.DoesNotContain(saved, ((IStyled)new AudioVisualizerConfig()).Styles.Select(s => s.Name));
    }

    [Fact]
    public void S21336_a_clone_keeps_whether_it_says_what_plays()
        => Assert.Equal([VisualizerPart.Playing], ((AudioVisualizerConfig)new AudioVisualizerConfig { HiddenParts = [VisualizerPart.Playing] }.Clone()).HiddenParts);

    [Fact]
    public void S21333_its_title_bar_is_copied_and_repaired()
    {
        var config = new AudioVisualizerConfig { Head = new HeadConfig { Place = (HeadPlace)9, Title = "Desk" } };
        Assert.Single(config.Repair());
        var copy = (AudioVisualizerConfig)config.Clone();
        Assert.Equal((HeadPlace.Top, "Desk"), (copy.Head.Place, copy.Head.Title));
        Assert.NotSame(config.Head, copy.Head);
    }

    // ---- the graph -----------------------------------------------------------------------------------

    [Fact]
    public void S21333_a_new_cards_graph_is_the_whole_body_within_the_margins()
        => Assert.Equal(new GraphBox(12, MeterLayout.Edge(new MeterRoom(300, 130, 30)).End, 276, 100 - (2 * MeterLayout.Edge(new MeterRoom(300, 130, 30)).End)), Face(AudioVisualizerStyle.Wave, 300, 130, 30).Graph);

    [Fact]
    public void S21333_on_a_transparent_card_the_graph_reaches_the_sides()
        => Assert.Equal((0.0, 300.0), (Face(AudioVisualizerStyle.Bars, 300, 130, 30, edgeless: true).Graph.X, Face(AudioVisualizerStyle.Bars, 300, 130, 30, edgeless: true).Graph.Width));

    [Theory]
    [MemberData(nameof(Styles))]
    public void S21333_a_larger_card_is_the_same_graph_larger_in_every_box(AudioVisualizerStyle style)
    {
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                var (face, at) = (Face(style, width, height), $"{style} {width}x{height}");
                var graph = face.Graph;
                Assert.True(graph.Width >= 1 && graph.Height >= 1 && graph.X >= 0 && graph.Y >= 0 && graph.X + graph.Width <= width && graph.Y + graph.Height <= height, at);
                Assert.Equal((Math.Floor(graph.X), Math.Floor(graph.Y)), (graph.X, graph.Y));
                Assert.True((face.Marks * 1.0) + ((face.Marks - 1) * face.Gap) <= graph.Width || style == AudioVisualizerStyle.Ring, at);
                foreach (var larger in new[] { Face(style, width + 10, height), Face(style, width, height + 10) })
                {
                    Assert.True(larger.Marks >= face.Marks || larger.Graph.Width < graph.Width, $"{at}: fewer marks");

                    // The margins' own steps apart ([S-21500]), a side of the graph never shrinks.
                    Assert.True(larger.Graph.Width >= graph.Width - 8 && larger.Graph.Height >= graph.Height - 8, $"{at}: smaller");
                }
            }
        }
    }

    [Fact]
    public void S21334_bars_are_as_many_as_stand_never_more_than_the_bands()
    {
        Assert.Equal(Spectrum.Bands, Face(AudioVisualizerStyle.Bars, 800, 200).Marks);
        Assert.InRange(Face(AudioVisualizerStyle.Bars, 60, 60).Marks, 2, 6);
        Assert.Equal(2, Face(AudioVisualizerStyle.Bars, 20, 60).Marks);
    }

    [Theory]
    [InlineData(29, 12)]
    [InlineData(30, 24)]
    [InlineData(99, 24)]
    [InlineData(100, 48)]
    [InlineData(700, 48)]
    public void S21335_a_small_ring_has_fewer_spokes(double side, int spokes) => Assert.Equal(spokes, VisualizerArrangement.Spokes(side));

    [Fact]
    public void S21335_the_ring_is_a_square_in_the_middle_whose_spokes_thicken_with_it()
    {
        var (small, large) = (Face(AudioVisualizerStyle.Ring, 300, 200), Face(AudioVisualizerStyle.Ring, 600, 500));
        Assert.Equal(small.Graph.Width, small.Graph.Height);
        Assert.InRange(small.Graph.X + (small.Graph.Width / 2), 149, 151);
        Assert.True(large.Stroke > small.Stroke);
    }

    [Fact]
    public void S21334_a_mark_is_the_loudest_of_its_bands_and_no_level_leaves_the_graph()
    {
        float[] bands = [.. Enumerable.Range(0, Spectrum.Bands).Select(i => i == 5 ? 0.9f : 0.1f)];
        bands[23] = float.NaN;
        bands[22] = 7;
        var marks = new float[4];
        VisualizerBands.Group(bands, marks);
        Assert.Equal([0.9f, 0.1f, 0.1f, 1f], marks);

        VisualizerBands.Group([], marks);
        Assert.All(marks, m => Assert.Equal(0, m));
    }

    [Fact]
    public void S21334_the_wave_goes_through_every_band_and_never_leaves_its_box()
    {
        double[] points = [0, 50, 0, 50, 50, 0];
        var controls = new (double X, double Y)[3 * (points.Length - 1)];
        VisualizerBands.Wave(points, 100, 50, controls);
        for (var i = 1; i < points.Length; i++)
        {
            Assert.Equal((i * 20.0, points[i]), controls[(3 * i) - 1]);
        }

        Assert.All(controls, c => Assert.InRange(c.Y, 0, 50));
    }

    [Fact]
    public void S21335_the_bass_is_at_the_top_and_the_left_half_is_the_rights_mirror()
    {
        const int spokes = 24;
        Assert.Equal(0, VisualizerBands.Spoke(0, spokes).Mark);
        for (var i = 0; i < spokes / 2; i++)
        {
            var (right, left) = (VisualizerBands.Spoke(i, spokes), VisualizerBands.Spoke(spokes - 1 - i, spokes));
            Assert.Equal(right.Mark, left.Mark);
            Assert.Equal(2 * Math.PI, right.Angle + left.Angle, 9);
        }
    }

    // ---- what plays, and silence -------------------------------------------------------------------

    private static readonly NowPlaying Track = NowPlaying.Of(MusicState.Playing) with { Title = "Northern Lights", Artist = "Aurora Quartet", Album = "Long Winter" };

    [Fact]
    public void S21336_the_track_stands_there_only_while_it_plays()
    {
        Assert.Equal(new VisualizerWords("Northern Lights", "Aurora Quartet"), VisualizerSound.Words(Track, "Speakers", "Playing", sounding: true, before: null));
        Assert.Equal(new VisualizerWords("Playing", "Speakers"), VisualizerSound.Words(Track with { State = MusicState.Paused }, "Speakers", "Playing", sounding: true, before: null));
        Assert.Equal(new VisualizerWords("Playing", "Speakers"), VisualizerSound.Words(Track with { Title = " " }, "Speakers", "Playing", sounding: true, before: null));
    }

    [Fact]
    public void S21337_without_a_track_and_an_output_the_graph_has_the_card()
        => Assert.Null(VisualizerSound.Words(NowPlaying.Of(MusicState.Loading), null, "Playing", sounding: true, before: new VisualizerWords("a", "b")));

    [Fact]
    public void S21338_a_track_that_stopped_stands_until_the_card_is_quiet()
    {
        var before = new VisualizerWords("Northern Lights", "Aurora Quartet");
        Assert.Equal(before, VisualizerSound.Words(Track with { State = MusicState.Paused }, "Speakers", "Playing", sounding: false, before));
    }

    [Fact]
    public void S21338_a_quiet_card_says_no_old_song()
    {
        var song = new VisualizerWords("Northern Lights", "Aurora Quartet");
        Assert.Equal(song, VisualizerSound.Said(song, VisualizerPhase.Sounding));
        Assert.Null(VisualizerSound.Said(song, VisualizerPhase.Quiet));
    }

    [Fact]
    public void S21338_rolled_up_a_track_that_stopped_leaves_at_once_for_no_silence_is_heard()
    {
        var before = new VisualizerWords("Northern Lights", "Aurora Quartet");
        Assert.Equal(before, VisualizerSound.Words(Track, "Speakers", "Playing", sounding: null, before: null));
        Assert.Null(VisualizerSound.Words(Track with { State = MusicState.Paused }, "Speakers", "Playing", sounding: null, before));
    }

    [Theory]
    [InlineData(0, VisualizerPhase.Sounding)]
    [InlineData(4.9, VisualizerPhase.Sounding)]
    [InlineData(5, VisualizerPhase.Quiet)]
    public void S21338_the_card_is_quiet_five_seconds_after_the_last_sound(double seconds, VisualizerPhase phase)
        => Assert.Equal(phase, VisualizerSound.Phase(TimeSpan.FromSeconds(seconds)));

    [Fact]
    public void S21338_a_frame_of_zeros_is_no_sound()
    {
        Assert.False(VisualizerSound.Heard(new float[Spectrum.Bands]));
        Assert.True(VisualizerSound.Heard([0, 0.02f]));
    }
}
