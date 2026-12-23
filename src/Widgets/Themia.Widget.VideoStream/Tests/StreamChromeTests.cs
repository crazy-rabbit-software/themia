using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Widget.VideoStream;
using Xunit;

namespace Themia.Widget.VideoStream.Tests;

/// <summary>[S-1312]/[S-1313] The camera's optional chrome: which parts show at which size, and their words. Moved with the widget from Core's StreamChromeTests, unchanged.</summary>
public sealed class StreamChromeTests
{
    [Fact]
    public void S11208_the_chrome_is_the_settings_at_every_size()
    {
        Assert.Equal(new StreamChrome(true, true, false), StreamChromeRules.Chrome(hoverControls: true, showStatus: false));
        Assert.Equal(new StreamChrome(false, false, true), StreamChromeRules.Chrome(hoverControls: false, showStatus: true));
        Assert.Equal(default, StreamChromeRules.Chrome(false, false));
    }

    [Fact]
    public void S11208_S14500_a_shaped_stream_stands_new_in_its_shape_and_takes_every_cell_after()
    {
        var wide = VideoStreamSizing.Sizing(new VideoStreamConfig());
        Assert.Equal(new Themia.Sdk.SizeDip(320, 180), wide.Natural);
        // [S-18715] Its least is the picture base's for its parts (the hover item's 220, a thin row and a band clear), in its shape.
        Assert.Empty(wide.Problems());

        // A quarter turn stands the shape up; never taller than 600.
        var standing = VideoStreamSizing.Sizing(new VideoStreamConfig { Rotation = StreamRotation.Quarter });
        Assert.True(standing.Natural.Height <= 600);
        Assert.Equal(standing.Natural.Width * 16 / 9, standing.Natural.Height, 3);

        var free = VideoStreamSizing.Sizing(new VideoStreamConfig { Aspect = StreamAspect.Free });
        Assert.Equal(new Themia.Sdk.SizeDip(320, 240), free.Natural);
    }

    [Fact]
    public void S1312_the_chrome_is_the_picture_bases_chip_and_its_hover_item_over_the_foot()
    {
        var both = StreamChromeRules.Spec(StreamChromeRules.Chrome(hoverControls: true, showStatus: true));
        Assert.True(both.Chip);
        Assert.Equal(Themia.Sdk.Bases.ItemBase.Thin, both.Item);
        Assert.Equal(Themia.Sdk.Bases.Picture.PictureItemAt.Over, both.At);
        Assert.Equal(Themia.Sdk.Bases.Picture.PictureItemShown.Pointer, both.Shown);
        Assert.Equal(3, both.Controls);

        var none = StreamChromeRules.Spec(StreamChromeRules.Chrome(false, false));
        Assert.False(none.Chip);
        Assert.Null(none.Item);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S1312_the_items_controls_keep_the_strips_order_pause_rotate_refresh(bool paused)
    {
        var controls = StreamChromeRules.ItemControls(paused, () => { }, () => { }, () => { });
        Assert.Equal(
            [paused ? Themia.App.Shell.Glyphs.Play : Themia.App.Shell.Glyphs.Pause, Themia.App.Shell.Glyphs.Rotate, Themia.App.Shell.Glyphs.Refresh],
            controls.Select(c => c.Glyph).ToArray());
        Assert.Equal(0, Themia.Sdk.Bases.ItemControls.Primary(controls));
    }

    [Fact]
    public void S11208_with_the_chip_and_the_hover_item_the_least_keeps_both_whole_in_the_shape()
    {
        var config = new VideoStreamConfig { HiddenParts = [] };
        var sizing = VideoStreamSizing.Sizing(config);
        var least = Themia.Sdk.Bases.Picture.PictureLayout.Least(StreamChromeRules.Spec(StreamChromeRules.Chrome(true, true)));
        Assert.True(sizing.Natural.Height >= least.Height);
        Assert.True(sizing.Natural.Width >= least.Width);
    }

    [Fact]
    public void S11208_S14500_a_shaped_stream_is_any_size_its_picture_as_its_fit_says()
    {
        // Owner, 2026-11-20: "lets not limit the user in the alignment": no width steps of 32, no height pinned to the width.
        var sizing = VideoStreamSizing.Sizing(new VideoStreamConfig());
        foreach (var size in new[] { new Themia.Sdk.SizeDip(330, 180), new Themia.Sdk.SizeDip(330, 250), new Themia.Sdk.SizeDip(230, 130) })
        {
            Assert.Equal(size, sizing.Fit(size));
        }
    }
    [Fact]
    public void S20887_the_foot_says_less_as_it_narrows_and_never_a_part_of_a_word()
    {
        StreamFoot? At(double width) => StreamChromeRules.Foot(width, "LIVE", "LIVE · now", "LIVE · now", "1280×720 · 12 fps");
        Assert.Equal(new StreamFoot(true, "LIVE · now", "1280×720 · 12 fps", 3), At(320));
        Assert.Equal(new StreamFoot(true, "LIVE · now", string.Empty, 3), At(240));
        Assert.Equal(new StreamFoot(true, "LIVE · now", string.Empty, 1), At(160));
        Assert.Equal(1, At(120)!.Value.Controls);
        Assert.Equal("LIVE", At(60)!.Value.Title);
        Assert.Null(At(20));

        var before = (0, 0, 0, false);
        for (var width = 20; width <= 800; width += 2)
        {
            var foot = At(width) ?? default;
            var now = (foot.Controls, foot.Title?.Length ?? 0, foot.Details?.Length ?? 0, foot.Lead);
            Assert.True(now.Item1 >= before.Item1 && now.Item2 >= before.Item2 && now.Item3 >= before.Item3 && (now.Lead || !before.Item4), $"{width}: {now} after {before}");
            before = now;
        }
    }

    [Fact]
    public void S20887_an_age_that_ticks_moves_no_button()
    {
        for (var width = 20; width <= 800; width += 4)
        {
            var now = StreamChromeRules.Foot(width, "LIVE", "LIVE · now", "LIVE · now", "1280×720 · 12 fps");
            var later = StreamChromeRules.Foot(width, "LIVE", "LIVE · now", "LIVE · 59 min ago", "1280×720 · 12 fps");
            Assert.Equal((now?.Controls, now?.Lead), (later?.Controls, later?.Lead));
        }
    }

    [Fact]
    public void S20878_a_new_stream_fills_its_card()
        => Assert.Equal(StreamFit.Cover, new VideoStreamConfig().EffectiveFit);

    [Fact]
    public void S1312_the_defaults_are_hover_on_and_status_off()
    {
        var config = new VideoStreamConfig();
        Assert.True(Themia.Sdk.Parts.PartRules.Shows(config, VideoStreamPart.Controls));
        Assert.False(Themia.Sdk.Parts.PartRules.Shows(config, VideoStreamPart.Status));

        var clone = (VideoStreamConfig)new VideoStreamConfig { HiddenParts = [VideoStreamPart.Controls] }.Clone();
        Assert.Equal([VideoStreamPart.Controls], clone.HiddenParts);
    }

    [Theory]
    [InlineData(true, 0, 0, "LIVE")]
    [InlineData(true, 0, 10, "every 10 s")]
    [InlineData(true, 0, 999, "every 300 s")]
    [InlineData(false, 0, 0, "connecting")]
    [InlineData(false, 3, 0, "reconnecting 3")]
    public void S1313_the_status_says_what_the_stream_is_doing(bool live, int reconnects, int refresh, string expected)
        => Assert.Equal(expected, StreamChromeRules.Status(Locale.En, live, reconnects, refresh));

    [Theory]
    [InlineData(0.4, "now")]
    [InlineData(4.9, "4 s ago")]
    [InlineData(59, "59 s ago")]
    [InlineData(150, "2 min ago")]
    [InlineData(7300, "2 h ago")]
    public void S1313_the_frame_age_reads_in_seconds_then_minutes_then_hours(double seconds, string expected)
        => Assert.Equal(expected, StreamChromeRules.FrameAge(Locale.En, TimeSpan.FromSeconds(seconds)));

    [Theory]
    [InlineData(null, "")]
    [InlineData(0.0, "")]
    [InlineData(double.NaN, "")]
    [InlineData(2.46, "2.5 fps")]
    [InlineData(12.4, "12 fps")]
    [InlineData(29.97, "30 fps")]
    public void S1313_the_rate_is_whole_from_ten_and_one_decimal_under(double? fps, string expected)
        => Assert.Equal(expected, StreamChromeRules.Rate(Locale.En, fps));

    [Fact]
    public void S1313_status_age_and_rate_are_in_the_language()
    {
        Assert.Equal("alle 10 s", StreamChromeRules.Status(Locale.De, live: true, 0, 10));
        Assert.Equal("vor 2 Min.", StreamChromeRules.FrameAge(Locale.De, TimeSpan.FromMinutes(2.5)));
        Assert.Equal("2,5 fps", StreamChromeRules.Rate(Locale.De, 2.46));
        Assert.Equal("2 fps", StreamChromeRules.Rate(Locale.En, 2.0));
    }

    [Fact]
    public void S1313_resolution_and_transport_words()
    {
        Assert.Equal("1280×720", StreamChromeRules.Resolution(1280, 720));
        Assert.Equal(string.Empty, StreamChromeRules.Resolution(0, 720));
        Assert.Equal("MJPEG", StreamChromeRules.Transport(StreamTransport.Mjpeg));
        Assert.Equal("Snapshot", StreamChromeRules.Transport(StreamTransport.Image));
        Assert.Equal("HLS", StreamChromeRules.Transport(StreamTransport.Hls));
        Assert.Equal(string.Empty, StreamChromeRules.Transport(StreamTransport.Unsupported));
    }

    [Theory]
    [InlineData(true, true, false, true)]
    [InlineData(false, true, false, false)]
    [InlineData(true, false, false, false)]
    [InlineData(true, true, true, false)]
    public void S1313_the_age_ticks_over_a_live_stream_on_screen_and_never_on_a_still(bool strip, bool live, bool still, bool expected)
        => Assert.Equal(expected, StreamChromeRules.AgeTicks(strip, live, still));

    [Fact]
    public void S1313_the_rate_is_frames_over_the_span_they_arrived_in()
    {
        var meter = new FrameRateMeter();
        Assert.Null(meter.Rate);

        for (var i = 0; i <= 20; i++)
        {
            meter.Add(TimeSpan.FromMilliseconds(100 * i));
        }

        Assert.Equal(10, meter.Rate!.Value, 3);
        Assert.Equal(21, meter.Count);
    }

    [Fact]
    public void S1313_the_rate_follows_a_camera_that_slows_down()
    {
        var meter = new FrameRateMeter();

        for (var i = 0; i < 100; i++)
        {
            meter.Add(TimeSpan.FromMilliseconds(40 * i));
        }

        var start = TimeSpan.FromMilliseconds(40 * 99);
        for (var i = 1; i <= 10; i++)
        {
            meter.Add(start + TimeSpan.FromSeconds(i));
        }

        // Only the last five seconds count: one frame a second.
        Assert.InRange(meter.Rate!.Value, 0.9, 1.1);
    }

    [Fact]
    public void S1313_a_timestamp_running_backwards_is_ignored_and_reset_clears()
    {
        var meter = new FrameRateMeter();
        meter.Add(TimeSpan.FromSeconds(2));
        meter.Add(TimeSpan.FromSeconds(1));
        Assert.Equal(1, meter.Count);
        Assert.Null(meter.Rate);

        meter.Reset();
        Assert.Equal(0, meter.Count);
        Assert.Null(meter.Last);
    }
}

/// <summary>[S-1314] A stream with no picture says so in the Status row at the top; the state dot's role.</summary>
public sealed class StreamStatusTests
{
    [Fact]
    public void S1314_no_address_is_the_set_up_row_and_a_live_stream_says_nothing()
    {
        Assert.Null(StreamChromeRules.Look(hasAddress: false, addressValid: false, paused: false, Themia.App.Services.Web.StreamPhase.Connecting));
        Assert.Null(StreamChromeRules.Look(hasAddress: true, addressValid: true, paused: false, Themia.App.Services.Web.StreamPhase.Live));
    }

    [Theory]
    [InlineData(false, false, Themia.App.Services.Web.StreamPhase.Live, Themia.Sdk.Kit.StatusKind.Problem, StreamAction.None)]
    [InlineData(true, true, Themia.App.Services.Web.StreamPhase.Live, Themia.Sdk.Kit.StatusKind.Empty, StreamAction.Resume)]
    [InlineData(true, false, Themia.App.Services.Web.StreamPhase.Connecting, Themia.Sdk.Kit.StatusKind.Empty, StreamAction.None)]
    [InlineData(true, false, Themia.App.Services.Web.StreamPhase.Retrying, Themia.Sdk.Kit.StatusKind.Problem, StreamAction.Retry)]
    [InlineData(true, false, Themia.App.Services.Web.StreamPhase.Unsupported, Themia.Sdk.Kit.StatusKind.Problem, StreamAction.None)]
    public void S1314_each_state_is_plain_or_a_problem_with_its_one_action(bool valid, bool paused, Themia.App.Services.Web.StreamPhase phase, Themia.Sdk.Kit.StatusKind kind, StreamAction action)
        => Assert.Equal(new StreamLook(kind, action), StreamChromeRules.Look(hasAddress: true, valid, paused, phase));

    [Fact]
    public void S1314_the_dot_is_the_accent_while_live_caution_while_waiting_tertiary_while_paused_never_critical()
    {
        Assert.Equal(Themia.Sdk.Kit.ColourRole.Accent, StreamChromeRules.DotRole(live: true, paused: false));
        Assert.Equal(Themia.Sdk.Kit.ColourRole.Caution, StreamChromeRules.DotRole(live: false, paused: false));
        Assert.Equal(Themia.Sdk.Kit.ColourRole.TextTertiary, StreamChromeRules.DotRole(live: false, paused: true));
    }

    [Fact]
    public void S1314_set_up_asks_for_a_stream()
        => Assert.Equal(VideoStreamStr.VideoStream_Setup.Text(), ((ISetupRule)new VideoStreamConfig()).SetupSentence);
}
