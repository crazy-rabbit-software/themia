using System.Text.Json;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Parts;
using Xunit;

namespace Themia.Widget.Music.Tests;

/// <summary>[S-16500] [S-16501] [S-16508] Now playing's config (its style, its element set, its repair) and the words its card says.</summary>
public sealed class MusicConfigTests
{
    /// <summary>Every part but <paramref name="shown"/>: what a card showing just those hides.</summary>
    private static List<MusicPart> Hiding(params MusicPart[] shown) => [.. PartRules.All<MusicPart>().Except(shown)];

    [Fact]
    public void S16500_a_new_card_is_side_showing_every_part()
    {
        var config = new MusicConfig();
        Assert.Equal(MusicStyle.Side, config.Style);
        Assert.Empty(config.HiddenParts);
        Assert.Equal(PartRules.All<MusicPart>(), PartRules.Shown(config));
        Assert.Equal(MusicHideWhenIdle.Never, config.HideWhenIdle);
        Assert.Empty(config.Repair());
    }

    [Fact]
    public void S16501_the_parts_left_out_are_stored_in_camel_case_and_read_back()
    {
        var config = new MusicConfig { Style = MusicStyle.Cover, HiddenParts = [MusicPart.Album, MusicPart.PlayPause] };
        var json = JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig).Replace(" ", string.Empty, StringComparison.Ordinal);
        Assert.Contains("\"hiddenParts\":[", json, StringComparison.Ordinal);
        Assert.Contains("\"playPause\"", json, StringComparison.Ordinal);
        Assert.Contains("\"style\":\"cover\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"shows\"", json, StringComparison.Ordinal);

        var read = Assert.IsType<MusicConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
        Assert.Equal([MusicPart.Album, MusicPart.PlayPause], read.HiddenParts);
        Assert.Equal(MusicStyle.Cover, read.Style);
    }

    [Fact]
    public void S16501_an_unknown_or_repeated_part_is_dropped_loudly_and_hiding_every_part_shows_every_one_again()
    {
        var read = Assert.IsType<MusicConfig>(JsonSerializer.Deserialize("""{"kind":"music","hiddenParts":["next","lyrics",3,"title","next"]}""", StateJson.WidgetConfig));
        Assert.Single(read.Repair());
        Assert.Equal([MusicPart.Title, MusicPart.Next], read.HiddenParts);

        var nothing = new MusicConfig { HiddenParts = [.. PartRules.All<MusicPart>()] };
        Assert.Single(nothing.Repair());
        Assert.Empty(nothing.HiddenParts);

        var hiding = new MusicConfig { HideWhenIdle = (MusicHideWhenIdle)9 };
        Assert.Single(hiding.Repair());
        Assert.Equal(MusicHideWhenIdle.Never, hiding.HideWhenIdle);
    }

    [Fact]
    public void S16501_a_toggle_keeps_the_canonical_order_and_never_hides_the_last_part()
    {
        var config = new MusicConfig { HiddenParts = Hiding(MusicPart.Next) };
        Assert.True(PartRules.Set<MusicPart, MusicParts>(config, MusicPart.Cover, on: true));
        Assert.Equal([MusicPart.Cover, MusicPart.Next], PartRules.Shown(config));
        Assert.True(PartRules.Set<MusicPart, MusicParts>(config, MusicPart.Cover, on: false));
        Assert.False(PartRules.Set<MusicPart, MusicParts>(config, MusicPart.Next, on: false));
        Assert.Equal([MusicPart.Next], PartRules.Shown(config));
    }

    [Fact]
    public void S16500_a_copy_keeps_the_style_the_parts_and_the_hiding_and_shares_no_list()
    {
        var config = new MusicConfig { Style = MusicStyle.Cover, HiddenParts = [MusicPart.Title], HideWhenIdle = MusicHideWhenIdle.NotPlaying };
        var copy = Assert.IsType<MusicConfig>(config.Clone());
        Assert.Equal((MusicStyle.Cover, MusicHideWhenIdle.NotPlaying), (copy.Style, copy.HideWhenIdle));
        Assert.Equal([MusicPart.Title], copy.HiddenParts);
        Assert.NotSame(config.HiddenParts, copy.HiddenParts);
    }

    [Theory]
    [InlineData("stacked", MusicStyle.Cover, false)]
    [InlineData("fullArt", MusicStyle.Cover, false)]
    [InlineData("strip", MusicStyle.Side, true)]
    public void S21080_a_saved_card_in_a_cut_style_loads_as_what_the_style_became(string saved, MusicStyle becomes, bool noCover)
    {
        var read = Assert.IsType<MusicConfig>(JsonSerializer.Deserialize($$"""{"kind":"music","style":"{{saved}}","hiddenParts":["album"]}""", StateJson.WidgetConfig));
        Assert.Single(read.Repair());
        Assert.Equal(becomes, read.Style);
        Assert.Equal(noCover ? [MusicPart.Cover, MusicPart.Album] : [MusicPart.Album], read.HiddenParts);

        // Settled: what is saved next names the style it became, and loads without a word.
        var again = Assert.IsType<MusicConfig>(JsonSerializer.Deserialize(JsonSerializer.Serialize<WidgetConfig>(read, StateJson.WidgetConfig), StateJson.WidgetConfig));
        Assert.Empty(again.Repair());
        Assert.Equal(becomes, again.Style);
    }

    [Fact]
    public void S21080_a_strip_that_showed_its_cover_alone_shows_every_part_again()
    {
        var read = Assert.IsType<MusicConfig>(JsonSerializer.Deserialize("""{"kind":"music","style":"strip","hiddenParts":["title","artist","album","elapsed","bar","length","previous","playPause","next"]}""", StateJson.WidgetConfig));
        Assert.NotEmpty(read.Repair());
        Assert.Equal(MusicStyle.Side, read.Style);
        Assert.Empty(read.HiddenParts);
    }

    [Fact]
    public void S16518_the_sizing_follows_the_style_and_a_cover_alone_is_a_square()
    {
        static (double, double) Of(MusicConfig config)
        {
            var natural = new MusicModule().Descriptor.Sizing(config).Natural;
            return (natural.Width, natural.Height);
        }

        Assert.Equal((300d, 60d), Of(new MusicConfig()));
        Assert.Equal((300d, 380d), Of(new MusicConfig { Style = MusicStyle.Cover }));
        Assert.Equal((300d, 60d), Of(new MusicConfig { Style = MusicStyle.Cover, HiddenParts = [MusicPart.Cover] }));
        Assert.Equal((160d, 160d), Of(new MusicConfig { HiddenParts = Hiding(MusicPart.Cover) }));
    }

    private static NowPlaying Track => new(MusicState.Paused, "Northern Lights", "Aurora Quartet · Long Winter", "k",
        new TrackTimeline(TimeSpan.FromSeconds(74), TimeSpan.FromSeconds(222)), DateTimeOffset.UnixEpoch, true, true, true,
        Artist: "Aurora Quartet", Album: "Long Winter");

    [Fact]
    public void S21088_the_words_say_the_track_its_player_and_the_time_left()
    {
        var says = MusicWords.Says(Track with { Player = "Windows Media Player" }, TimeSpan.FromSeconds(74), covered: true, Locale.En);
        Assert.True(says is { Track: true, Covered: true, Timed: true });
        Assert.Equal(("Northern Lights", "Aurora Quartet", "Long Winter", "Windows Media Player"), (says.Title, says.Artist, says.Album, says.Player));
        Assert.Equal(("1:14", "2:28 left"), (says.Elapsed, says.Left));

        // The room of a time is the same for every track: an hour-long one moves no part.
        var hour = MusicWords.Says(Track with { Timeline = new TrackTimeline(TimeSpan.FromSeconds(74), TimeSpan.FromSeconds(3750)) }, TimeSpan.FromSeconds(74), covered: true, Locale.En);
        Assert.Equal("1:01:16 left", hour.Left);
        Assert.Equal(("88:88:88", "88:88:88 left"), (says.ElapsedWidest, says.LeftWidest));
        Assert.Equal((says.ElapsedWidest, says.LeftWidest), (hour.ElapsedWidest, hour.LeftWidest));

        // Between two seconds the two times still add up to the length: 1:14 and 2:28 of 3:42.
        Assert.Equal("2:28 left", MusicWords.Left(TimeSpan.FromSeconds(74.6), TimeSpan.FromSeconds(222.3), Locale.En));

        // Past the length (a player that reports late) nothing is left, never less than nothing.
        Assert.Equal("0:00 left", MusicWords.Left(TimeSpan.FromSeconds(230), TimeSpan.FromSeconds(222), Locale.En));
    }

    [Fact]
    public void S21088_a_stream_without_a_length_has_no_times()
        => Assert.False(MusicWords.Says(Track with { Timeline = new TrackTimeline(TimeSpan.FromSeconds(74), TimeSpan.Zero) }, TimeSpan.FromSeconds(74), true, Locale.En).Timed);

    [Theory]
    [InlineData(MusicState.Idle)]
    [InlineData(MusicState.NoSession)]
    public void S21089_nothing_playing_is_the_same_quiet_words_with_a_player_or_without(MusicState state)
    {
        var says = MusicWords.Says(NowPlaying.Of(state), TimeSpan.Zero, false, Locale.En);
        Assert.False(says.Track);
        Assert.Equal(("Nothing playing", "No music", "Start a song in any player"), (says.Nothing, says.Nobody, says.Hint));
    }

    [Fact]
    public void S21089_before_the_first_reading_no_box_says_that_there_is_no_music()
    {
        var says = MusicWords.Says(NowPlaying.Of(MusicState.Loading), TimeSpan.Zero, false, Locale.En);
        Assert.Equal(("Loading…", "Loading…", string.Empty), (says.Nothing, says.Nobody, says.Hint));
    }

    [Fact]
    public void S11321_the_picture_is_read_per_track_and_per_reading_of_the_media_properties()
    {
        static NowPlaying At(string key, int media, MusicState state = MusicState.Playing)
            => new(state, "t", "s", key, default, DateTimeOffset.UnixEpoch, true, true, true, Media: media);

        // The same track, the same reading: nothing to read again (a position or a play/pause notice).
        Assert.Equal(MusicWords.ArtKey(At("a", 3)), MusicWords.ArtKey(At("a", 3, MusicState.Paused)));

        // The same track after its media properties changed (a browser's picture arriving): read again.
        Assert.NotEqual(MusicWords.ArtKey(At("a", 3)), MusicWords.ArtKey(At("a", 4)));

        // Another track: read again. A key never reads as another track's reading ("1" + "2a" against "12" + "a").
        Assert.NotEqual(MusicWords.ArtKey(At("a", 3)), MusicWords.ArtKey(At("b", 3)));
        Assert.NotEqual(MusicWords.ArtKey(At("2a", 1)), MusicWords.ArtKey(At("a", 12)));

        // Nothing playing: no picture to read.
        Assert.Equal(string.Empty, MusicWords.ArtKey(NowPlaying.Of(MusicState.Idle)));
    }

    [Fact]
    public void S16513_the_parts_fold_back_with_what_each_showed()
    {
        var merges = new MusicModule().Descriptor.Merges;
        Assert.All(merges, m => Assert.Equal(MergeFold.Touching, m.Fold));
        string[] Of(string kind) => [.. merges.Single(m => m.Kind == kind).Shows!.Shows];
        Assert.Equal(["cover"], Of("musicCover"));
        Assert.Equal(["elapsed", "bar", "length"], Of("musicProgress"));
        Assert.Equal(["title", "artist", "album", "previous", "playPause", "next"], Of("music"));
        Assert.All(merges, m => Assert.Equal(10, m.Shows!.All.Count));
    }
}
