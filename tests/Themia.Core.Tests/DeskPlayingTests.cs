using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24084] [S-24085] What is playing as a desktop icon.</summary>
public sealed class DeskPlayingTests
{
    private static readonly NowPlaying Song = NowPlaying.Of(MusicState.Playing) with
    {
        Title = "Northern Lights", Subtitle = "Aurora Quartet", TrackKey = "k", CanPlayPause = true, CanNext = true, CanPrevious = true, Player = "Player",
    };

    private static DeskThingFace Face(NowPlaying now) => DeskThings.Playing(Locale.En, DeskThings.Playing(Locale.En), now);

    [Fact]
    public void S24084_the_song_is_on_the_label_and_its_cover_on_the_tile()
    {
        var face = Face(Song);
        Assert.Equal("Northern Lights", face.Fact);
        Assert.Equal(["Northern Lights", "Aurora Quartet", "Player"], face.Tip);
        Assert.IsType<PictureTile>(face.Shows);
        Assert.Equal("Paused", Face(Song with { State = MusicState.Paused }).Tip[^1]);

        // A browser hands a video's picture over after its title: the same song, another picture.
        Assert.False(face.SameAs(Face(Song with { Media = 1 })));
        Assert.True(face.SameAs(Face(Song with { AnchoredAt = Song.AnchoredAt.AddSeconds(5) })));
    }

    [Fact]
    public void S24084_with_nothing_playing_it_is_the_note_alone()
    {
        var face = Face(NowPlaying.Of(MusicState.Idle));
        Assert.Equal(DeskThingState.Here, face.State);
        Assert.Empty(face.Words);
        Assert.Equal(["Nothing playing"], face.Tip);
        Assert.IsType<PlainTile>(face.Tile);
        Assert.Equal(DeskThingState.Reading, Face(NowPlaying.Of(MusicState.Loading)).State);
    }

    [Fact]
    public void S24085_the_menu_has_what_the_player_takes()
    {
        Assert.Equal([FileCommand.Pause, FileCommand.NextTrack, FileCommand.PreviousTrack], DeskThings.Transport(Song));
        Assert.Equal([FileCommand.Play], DeskThings.Transport(Song with { State = MusicState.Paused, CanNext = false, CanPrevious = false }));
        Assert.Empty(DeskThings.Transport(NowPlaying.Of(MusicState.Idle)));
    }
}
