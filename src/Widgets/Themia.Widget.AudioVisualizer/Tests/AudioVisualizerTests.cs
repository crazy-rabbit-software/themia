using Themia.App.Services;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.AudioVisualizer.Tests;

/// <summary>The audio visualizer: its styles and the ones that went, where its words and its graph stand in every box, and when it is silent.</summary>
public class AudioVisualizerTests
{
    public static TheoryData<AudioVisualizerStyle> Styles => [.. Enum.GetValues<AudioVisualizerStyle>()];

    private static VisualizerFace Face(AudioVisualizerStyle style, double width, double height, bool words = true)
        => VisualizerArrangement.For(style, width, height, words);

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

    // ---- the ladder ---------------------------------------------------------------------------------

    [Theory]
    [InlineData(110, 100, 12, true, 12)]
    [InlineData(200, 100, 14, true, 12)]
    [InlineData(300, 130, 14, true, 12)]
    [InlineData(400, 300, 20, true, 14)]
    [InlineData(800, 200, 20, true, 14)]
    [InlineData(300, 60, 14, true, 12)]
    [InlineData(150, 60, 14, false, 0)]
    [InlineData(290, 60, 14, false, 0)]
    public void S21333_the_words_steps(double width, double height, double title, bool artist, double under)
    {
        var face = Face(AudioVisualizerStyle.Wave, width, height);
        Assert.Equal(title, face.TitleStep.FontSize);
        Assert.Equal(artist, face.Artist.Shown);
        if (artist)
        {
            Assert.Equal(under, face.ArtistStep.FontSize);
        }
    }

    [Theory]
    [InlineData(20, 20)]
    [InlineData(80, 20)]
    [InlineData(210, 20)]
    [InlineData(60, 60)]
    [InlineData(210, 50)]
    [InlineData(99, 400)]
    public void S21333_a_small_card_is_the_graph_alone(double width, double height)
    {
        Assert.False(Face(AudioVisualizerStyle.Wave, width, height).Title.Shown);
        Assert.False(Face(AudioVisualizerStyle.Bars, width, height).Title.Shown);
        Assert.True(Face(AudioVisualizerStyle.Wave, width, height).Graph.Shown);
    }

    [Theory]
    [InlineData(300, 30, 22)]
    [InlineData(300, 60, 48)]
    [InlineData(220, 100, 76)]
    [InlineData(300, 130, 80)]
    [InlineData(300, 140, 80)]
    [InlineData(800, 140, 116)]
    [InlineData(800, 200, 176)]
    [InlineData(800, 390, 320)]
    public void S21335_a_low_ring_stands_at_the_left_with_its_words_beside_it(double width, double height, double side)
    {
        var face = Face(AudioVisualizerStyle.Ring, width, height);
        Assert.Equal(12, face.Graph.X);
        Assert.Equal(side, face.Graph.Width);
        Assert.True(face.Title.X >= face.Graph.Right + 12);
        Assert.True(face.Title.Width >= VisualizerArrangement.BesideWords);
        Assert.Equal(height >= 60, face.Artist.Shown);
    }

    [Theory]
    [InlineData(20, 20, 16, 12)]
    [InlineData(80, 20, 16, 12)]
    [InlineData(60, 60, 48, 24)]
    [InlineData(110, 100, 76, 24)]
    [InlineData(200, 200, 132, 48)]
    [InlineData(400, 400, 320, 48)]
    [InlineData(200, 800, 176, 48)]
    public void S21335_a_ring_stands_in_the_middle_with_as_many_spokes_as_read(double width, double height, double side, int spokes)
    {
        var face = Face(AudioVisualizerStyle.Ring, width, height);
        Assert.Equal((side, side, spokes), (face.Graph.Width, face.Graph.Height, face.Marks));
        Assert.Equal((width - side) / 2, face.Graph.X);
    }

    [Theory]
    [MemberData(nameof(Styles))]
    public void S21333_every_box_stands_whole_apart_and_on_whole_places(AudioVisualizerStyle style)
    {
        foreach (var words in new[] { true, false })
        {
            for (var width = 20; width <= 800; width += 7)
            {
                for (var height = 20; height <= 800; height += 7)
                {
                    var face = Face(style, width, height, words);
                    var at = $"{style} {width}x{height}";
                    foreach (var box in new[] { face.Title, face.Artist, face.Graph }.Where(b => b.Shown))
                    {
                        Assert.True(box.X >= 0 && box.Y >= 0 && box.Right <= width && box.Bottom <= height, at);
                        Assert.Equal((Math.Round(box.X), Math.Round(box.Y), Math.Round(box.Width), Math.Round(box.Height)), (box.X, box.Y, box.Width, box.Height));
                    }

                    Assert.True(face.Graph.Shown && face.Marks >= 3, at);
                    Assert.False(Overlap(face.Title, face.Graph) || Overlap(face.Artist, face.Graph), at);
                    Assert.False(!face.OneLine && Overlap(face.Title, face.Artist), at);
                    if (!face.Title.Shown || face.Title.X == FamilySpace.Inset)
                    {
                        // The same room at the left as at the right (a pixel where a ring's room is odd).
                        Assert.InRange(width - face.Graph.Right - face.Graph.X, 0, 1);
                    }

                    if (face.Title.Shown)
                    {
                        // A low ring's words end where they end beside its largest.
                        Assert.True(width - face.Title.Right >= FamilySpace.Inset, at);
                    }
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Styles))]
    public void S21333_a_larger_card_never_says_less_nor_smaller(AudioVisualizerStyle style)
    {
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                var face = Face(style, width, height);
                NeverLess(face, Face(style, width + 10, height), $"{style} {width}x{height} wider");
                NeverLess(face, Face(style, width, height + 10), $"{style} {width}x{height} higher");
            }
        }
    }

    [Fact]
    public void S21333_the_artist_on_the_names_line_never_costs_the_name_its_room()
    {
        for (var width = 100; width <= 800; width += 10)
        {
            var face = Face(AudioVisualizerStyle.Wave, width, 60);
            Assert.Equal((width - 24, width >= 300), (face.Title.Width, face.OneLine));
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S21335_a_larger_card_never_has_a_smaller_ring(bool words)
    {
        for (var width = 20; width <= 800; width += 2)
        {
            for (var height = 20; height <= 800; height += 2)
            {
                var face = Face(AudioVisualizerStyle.Ring, width, height, words);
                var at = $"{width}x{height} words {words}: {face.Graph.Width}";
                Assert.True(Face(AudioVisualizerStyle.Ring, width + 2, height, words).Graph.Width >= face.Graph.Width, at);
                Assert.True(Face(AudioVisualizerStyle.Ring, width, height + 2, words).Graph.Width >= face.Graph.Width, at);
                Assert.True(!face.Title.Shown || height < 40 || face.Graph.Width >= 32, at);
            }
        }
    }

    [Fact]
    public void S21335_a_ring_under_its_words_stands_one_gap_below_them()
    {
        for (var width = 100; width <= 800; width += 10)
        {
            for (var height = 150; height <= 800; height += 10)
            {
                var face = Face(AudioVisualizerStyle.Ring, width, height);
                if (face.Title.X > FamilySpace.Inset)
                {
                    Assert.True(width > 2 * height, $"{width}x{height}: beside");
                    continue;
                }

                Assert.Equal(FamilySpace.S2, face.Graph.Y - face.Artist.Bottom);
            }
        }
    }

    /// <summary>From the width a name of the held length stands whole beside it no wide card has its ring in the middle of bare room, from 300 high from the width it does at 20.</summary>
    [Fact]
    public void S21335_a_ring_in_a_card_more_than_twice_as_wide_as_high_has_its_words_beside_it()
    {
        for (var width = 480; width <= 800; width += 10)
        {
            for (var height = 100; height * 2 < width && (height < 300 || width >= 680); height += 10)
            {
                var face = Face(AudioVisualizerStyle.Ring, width, height);
                Assert.True(face.Graph.X == 12 && face.Title.X == face.Graph.Right + 24 && face.Artist.Shown, $"{width}x{height}: {face}");
                Assert.InRange(face.Title.Y + face.Artist.Bottom - height, -1, 1);
            }
        }

        var wide = Face(AudioVisualizerStyle.Ring, 800, 200);
        Assert.Equal((20, 14, true), (wide.TitleStep.FontSize, wide.ArtistStep.FontSize, wide.Album));

        // A name that would be cut beside it keeps its line over it.
        VisualizerNames names = new(560, 800, 100);
        Assert.Equal(12, VisualizerArrangement.For(AudioVisualizerStyle.Ring, 800, 200, words: true, names).Title.X);
    }

    [Theory]
    [InlineData(50, 82, 60, false)]
    [InlineData(60, 82, 60, true)]
    [InlineData(30, 30, 30, true)]
    [InlineData(29, 30, 30, false)]
    [InlineData(100, 0, 0, false)]
    public void S21333_the_artist_joins_the_name_whole_or_with_eight_letters(double left, double whole, double letters, bool joins)
        => Assert.Equal(joins, VisualizerArrangement.Joins(left, whole, letters));

    [Fact]
    public void S21333_a_low_card_says_the_name_from_one_width_in_every_style()
    {
        foreach (var style in Enum.GetValues<AudioVisualizerStyle>())
        {
            Assert.False(Face(style, 219, 30).Title.Shown);
            Assert.True(Face(style, 220, 30).Title.Width >= VisualizerArrangement.BesideWords);
            Assert.True(Face(style, 220, 20).Title.Width >= VisualizerArrangement.BesideWords);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S21334_a_larger_card_never_has_fewer_bars(bool words)
    {
        for (var height = 20; height <= 800; height += 10)
        {
            for (var width = 20; width <= 800; width++)
            {
                var face = Face(AudioVisualizerStyle.Bars, width, height, words);
                Assert.True(Face(AudioVisualizerStyle.Bars, width + 1, height, words).Marks >= face.Marks, $"{width}x{height}");
                Assert.True((face.Graph.Width - (face.Gap * (face.Marks - 1))) / face.Marks >= 2, $"{width}x{height}: {face.Marks} in {face.Graph.Width}");
            }
        }
    }

    private static void NeverLess(VisualizerFace from, VisualizerFace to, string at)
    {
        Assert.True(!from.Title.Shown || (to.Title.Shown && to.TitleStep.FontSize >= from.TitleStep.FontSize), at);
        Assert.True(!from.Artist.Shown || (to.Artist.Shown && to.ArtistStep.FontSize >= from.ArtistStep.FontSize), at);
        Assert.True(!from.Album || to.Album, at);
        Assert.True(to.Graph.Shown, at);

        // Words beside a larger ring have less room, never less than a name of 32 letters needs.
        var beside = to.Title.X > FamilySpace.Inset && to.Title.Width >= FamilyType.EstimateWidth(to.TitleStep, 32);
        Assert.True(!from.Title.Shown || beside || to.Title.Width >= from.Title.Width, $"{at}: the name {from.Title.Width} to {to.Title.Width}");
        Assert.True(!from.Artist.Shown || beside || to.Artist.Width >= from.Artist.Width, $"{at}: the artist");
    }


    private static bool Overlap(VisualizerBox a, VisualizerBox b)
        => a.Shown && b.Shown && a.X < b.Right && b.X < a.Right && a.Y < b.Bottom && b.Y < a.Bottom;

    // ---- the graph -----------------------------------------------------------------------------------

    [Theory]
    [InlineData(300, 23)]
    [InlineData(800, 24)]
    [InlineData(60, 6)]
    [InlineData(50, 6)]
    [InlineData(40, 6)]
    [InlineData(20, 3)]
    public void S21334_bars_are_as_many_as_stand_never_more_than_the_bands(double width, int bars)
        => Assert.Equal(bars, Face(AudioVisualizerStyle.Bars, width, 60, words: false).Marks);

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
        Assert.Equal(new VisualizerWords("Northern Lights", "Aurora Quartet", "Long Winter"), VisualizerSound.Words(Track, "Speakers", "Playing", sounding: true, before: null));
        Assert.Equal(new VisualizerWords("Playing", "Speakers", ""), VisualizerSound.Words(Track with { State = MusicState.Paused }, "Speakers", "Playing", sounding: true, before: null));
        Assert.Equal(new VisualizerWords("Playing", "Speakers", ""), VisualizerSound.Words(Track with { Title = " " }, "Speakers", "Playing", sounding: true, before: null));
    }

    [Fact]
    public void S21337_without_a_track_and_an_output_the_graph_has_the_card()
        => Assert.Null(VisualizerSound.Words(NowPlaying.Of(MusicState.Loading), null, "Playing", sounding: true, before: new VisualizerWords("a", "b", "c")));

    [Fact]
    public void S21338_a_track_that_stopped_stands_until_the_card_is_quiet()
    {
        var before = new VisualizerWords("Northern Lights", "Aurora Quartet", "");
        Assert.Equal(before, VisualizerSound.Words(Track with { State = MusicState.Paused }, "Speakers", "Playing", sounding: false, before));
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

    /// <summary>A name the smaller step shows whole is never cut by the larger one, at any width, in every style; a short one keeps the card's own steps.</summary>
    [Theory]
    [MemberData(nameof(Styles))]
    public void S21333_a_larger_type_never_cuts_a_name(AudioVisualizerStyle style)
    {
        foreach (var letters in new[] { 14, 24, 32, 45, 60 })
        {
            VisualizerNames names = new(FamilyType.EstimateWidth(FamilyType.BodyStrong, letters), FamilyType.EstimateWidth(FamilyType.Title, letters), FamilyType.EstimateWidth(FamilyType.Body, 14));
            var caption = FamilyType.EstimateWidth(FamilyType.Caption, letters);
            VisualizerFace At(double width, double height) => VisualizerArrangement.For(style, width, height, words: true, names);
            bool Whole(VisualizerFace face) => (face.TitleStep.FontSize == 20 ? names.Title : face.TitleStep.FontSize == 14 ? names.Strong : caption) <= face.Title.Width;
            for (var width = 20; width <= 800; width += 10)
            {
                for (var height = 20; height <= 800; height += 10)
                {
                    var face = At(width, height);
                    foreach (var larger in new[] { At(width + 10, height), At(width, height + 10) })
                    {
                        NeverLess(face, larger, $"{style} {letters} letters {width}x{height}");

                        // Past the held length Strong is the card's own from its width on, as a cut name is read better there.
                        Assert.True(letters > 32 && larger.TitleStep.FontSize == 14 && face.TitleStep.FontSize == 12 || !face.Title.Shown || !Whole(face) || Whole(larger), $"{style} {letters} letters {width}x{height}: cut");
                    }
                }
            }

            Assert.Equal(letters <= 32 ? 20 : 14, At(400, 400).TitleStep.FontSize);
        }
    }

    [Theory]
    [InlineData("Aurora Quartet", "Long Winter", "Aurora Quartet · Long Winter")]
    [InlineData("Aurora Quartet", "", "Aurora Quartet")]
    [InlineData("", "Long Winter", "Long Winter")]
    [InlineData("", "", "")]
    public void S21336_the_second_line_joins_what_there_is(string artist, string album, string line)
        => Assert.Equal(line, new VisualizerWords("t", artist, album).ArtistAndAlbum);
}
