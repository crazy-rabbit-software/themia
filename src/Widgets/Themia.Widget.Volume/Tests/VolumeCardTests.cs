using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Volume.Tests;

/// <summary>[S-21013] [S-21016] The volume card: what its title bar says, its bar and its mute, and no level to show.</summary>
public sealed class VolumeCardTests
{
    private static ShownVolume Shown(bool muted = false, bool canSet = true, AudioStatus? status = AudioStatus.Ready, double level = 0.62)
        => new(status, level, muted, canSet, "Dock");

    [Fact]
    public void S21013_a_new_card_is_the_brightness_cards_size_and_a_hidden_title_bar_takes_its_height_with_it()
    {
        var volume = ModuleCatalog.Of(new WidgetId("volume"));
        Assert.Equal(new SizeDip(300, 60), volume.Sizing(new VolumeConfig()).Natural);
        Assert.Equal(ModuleCatalog.Of(new WidgetId("brightness")).Sizing(new BrightnessConfig()).Natural, volume.Sizing(new VolumeConfig()).Natural);
        Assert.Equal(60 - HeadLayout.NaturalBand, volume.Sizing(new VolumeConfig { Head = new HeadConfig { Place = HeadPlace.Hidden } }).Natural.Height);
        Assert.Empty(WidgetStyles.For(new WidgetId("volume")));
    }

    [Theory]
    [InlineData("""{"kind":"volume","style":"tile"}""")]
    [InlineData("""{"kind":"volume","style":"thin","allowControl":true}""")]
    public void S21013_a_card_saved_in_a_style_that_is_gone_loads_as_the_one_look(string json)
        => Assert.IsType<VolumeConfig>(ConfigJson.Read("volume", json));

    [Fact]
    public void S21013_its_title_bar_is_copied_and_repaired()
    {
        var config = new VolumeConfig { Head = new HeadConfig { Place = (HeadPlace)9, Title = "Desk" } };
        Assert.Single(config.Repair());
        var copy = Assert.IsType<VolumeConfig>(config.Clone());
        Assert.Equal((HeadPlace.Top, "Desk"), (copy.Head.Place, copy.Head.Title));
        Assert.NotSame(config.Head, copy.Head);
    }

    [Fact]
    public void S21013_the_title_bar_says_the_level_and_the_room_of_all_it_can_say_is_held()
    {
        var told = VolumeCard.Told(Shown());
        Assert.Equal((Formatting.Percent(0.62), 0.62, false, true), (told.Says, told.Share, told.Quiet, told.Drags));
        Assert.Equal([Formatting.Percent(1), "Muted"], told.Widest);
        Assert.Equal(Str.Mixer_Mute.Text(), told.Press);
        Assert.Null(told.Absent);
    }

    [Fact]
    public void S21013_muted_says_the_word_over_a_grey_bar_at_the_level_it_goes_back_to()
    {
        var told = VolumeCard.Told(Shown(muted: true));
        Assert.Equal(("Muted", 0.62, true, true), (told.Says, told.Share, told.Quiet, told.Drags));
        Assert.Equal((Glyphs.Mute, Str.Mixer_Unmute.Text()), (told.Glyph, told.Press!));
    }

    [Fact]
    public void S21013_without_changes_the_level_is_only_read_and_its_speaker_is_no_button()
    {
        foreach (var muted in new[] { false, true })
        {
            var told = VolumeCard.Told(Shown(muted, canSet: false));
            Assert.False(told.Drags);
            Assert.Null(told.Press);
            Assert.Equal(AudioLook.OutputGlyph(0.62, muted), told.Glyph);
        }
    }

    [Fact]
    public void S21013_before_the_first_answer_the_bar_is_empty_and_the_button_keeps_its_place()
    {
        var told = VolumeCard.Told(Shown(status: null));
        Assert.Equal(("--", 0.0, false), (told.Says, told.Share, told.Drags));
        Assert.Equal((Glyphs.Volume3, Str.Mixer_Mute.Text()), (told.Glyph, told.Press!));
        Assert.Null(told.Absent);
    }

    [Theory]
    [InlineData(AudioStatus.NoDevice, "No output device", "No output")]
    [InlineData(AudioStatus.DeviceMissing, "Dock is not connected", "Not connected")]
    [InlineData(AudioStatus.Unavailable, "Sound is not available", "Not available")]
    public void S21016_without_a_level_the_message_base_says_why_in_the_mixers_words(AudioStatus status, string whole, string shorter)
    {
        var state = VolumeCard.Told(Shown(status: status)).Absent!;
        Assert.Equal([whole, shorter], state.Wordings);
        Assert.Equal(status == AudioStatus.Unavailable ? StatusKind.Problem : StatusKind.Empty, state.Kind);

        // Without a title bar the sentence says whose card it is, where it has the room.
        Assert.Equal("Volume: " + whole, state.Said(Locale.En, "Volume")[0]);
    }
}
