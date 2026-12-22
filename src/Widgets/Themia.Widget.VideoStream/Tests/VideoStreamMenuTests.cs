using Themia.App.Shell.Config;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Parts;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.VideoStream.Tests;

/// <summary>[S-473] [S-467] The camera's options on its page: the address asked for and checked as typed.</summary>
public sealed class VideoStreamMenuTests
{
    private int _saves;

    private WidgetTextAsk? _asked;

    private WidgetMenuLines Build(VideoStreamConfig config)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        VideoStreamMenu.Lines(lines, config);
        return lines;
    }

    [Fact]
    public void S473_its_parts_then_the_address_and_its_refresh_and_the_picture()
    {
        var lines = Build(new VideoStreamConfig());

        Assert.Equal(
            [
                VideoStreamStr.WidgetsC_VideoStream_Settings_Address_Label.Text(),
                Str.Common_Refresh.Text(),
                string.Empty,
                VideoStreamStr.WidgetsC_VideoStream_Settings_Fit_Label.Text(),
                VideoStreamStr.VideoStream_RotationLabel.Text(),
                VideoStreamStr.VideoStream_Aspect.Text(),
                string.Empty,
                VideoStreamStr.WidgetsC_VideoStream_Settings_Note.Text(),
            ],
            lines.Lines.Select(l => l.IsSeparator ? string.Empty : l.Text));

        // [S-1312] Its parts, each in its group's card: the status chip (Details), the hover controls (Controls).
        Assert.Equal([PartGroups.Name(PartGroup.Details), PartGroups.Name(PartGroup.Controls)], lines.StyleLines.Select(l => l.Text));
        Assert.Equal(
            [VideoStreamStr.WidgetsC_VideoStream_Settings_Chip_Label.Text(), VideoStreamStr.WidgetsC_VideoStream_Settings_Hover_Label.Text()],
            lines.StyleLines.SelectMany(l => l.Children!).Select(l => l.Text));
    }

    [Fact]
    public void S473_the_refresh_reads_live_at_zero()
        => Assert.Equal(VideoStreamStr.VideoStream_Menu_Live.Text(), Build(new VideoStreamConfig { RefreshSeconds = 0 }).Lines[1].Value);

    [Fact]
    public void S20397_refresh_and_rotation_are_sliders_with_their_steps()
    {
        var config = new VideoStreamConfig { RefreshSeconds = 45 };
        var refresh = Assert.IsType<SettingsSteps>(Build(config).Lines[1]);

        Assert.Equal(["Live", "1 s", "2 s", "5 s", "10 s", "30 s", "1 min", "2 min", "5 min"], refresh.Stops.Select(s => s.Text));
        Assert.Equal("30 s", refresh.Value);
        refresh.Stops[^1].Pick();
        Assert.Equal(VideoStreamRules.MaxRefreshSeconds, config.RefreshSeconds);

        var rotation = Assert.IsType<SettingsSteps>(Build(config).Lines.Single(l => l.Text == VideoStreamStr.VideoStream_RotationLabel.Text()));
        Assert.Equal(["0°", "90°", "180°", "270°"], rotation.Stops.Select(s => s.Text));
        rotation.Stops[1].Pick();
        Assert.Equal(StreamRotation.Quarter, config.Rotation);
        Assert.Equal(2, _saves);
    }

    [Theory]
    [InlineData("ftp://cam.local/stream")]
    [InlineData("http://user:secret@cam.local/stream")]
    [InlineData(@"\server\share\cam")]
    [InlineData("not an address")]
    public void S467_an_address_that_cannot_be_used_is_refused_with_a_reason(string typed)
        => Assert.False(string.IsNullOrEmpty(VideoStreamMenu.AddressRefusal(typed)));

    [Fact]
    public void S467_a_scheme_other_than_http_says_only_http()
        => Assert.Equal(VideoStreamStr.WidgetsC_VideoStream_Settings_OnlyHttp.Text(), VideoStreamMenu.AddressRefusal("rtsp://cam.local/live"));

    [Fact]
    public void S473_an_address_is_stored_trimmed_once_and_empty_clears_it()
    {
        var config = new VideoStreamConfig();
        var line = Build(config).Lines[0];
        Assert.Null(line.Value);

        _asked = Typed.Ask(line);
        Assert.Null(_asked!.Refuse(string.Empty));
        _asked.Done("  http://octopi.local/webcam/?action=stream ");
        Assert.Equal("http://octopi.local/webcam/?action=stream", config.Url);
        Assert.Equal(1, _saves);
        Assert.Equal("http://octopi.local/webcam/?action=stream", Build(config).Lines[0].Field!.Initial);

        _asked = Typed.Ask(Build(config).Lines[0]);
        _asked!.Done(string.Empty);
        Assert.Equal(string.Empty, config.Url);
        Assert.Equal(2, _saves);
    }
}
