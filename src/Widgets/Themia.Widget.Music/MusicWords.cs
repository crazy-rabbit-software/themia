using System.Globalization;
using Themia.App.Services;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.Widget.Music;

/// <summary>[S-16508] What Now playing's texts and times say, pure: the track's, or its face kept with nothing to play (WR-10).</summary>
public static class MusicWords
{
    /// <summary>[S-16508] A reading it does not have (WR-10: "its reading as '--'").</summary>
    public const string NoReading = "--";

    /// <summary>[S-16508] A time it does not have, in a time's own shape.</summary>
    public const string NoTime = "-:--";

    /// <summary>
    /// [S-16508] The title and the line under it: the track's title and its artist and album, whichever of the two shows; with
    /// no track "--" in the title's place and why in the line under it (WR-10: "says why in a compact line"), or why in the
    /// title's place where no line under it shows.
    /// </summary>
    public static (string Title, string Subtitle) Lines(NowPlaying now, bool artist, bool album, bool subtitleShown)
    {
        if (now.HasTrack)
        {
            var sub = artist && album ? now.Subtitle : MusicRules.Subtitle(artist ? now.Artist : null, album ? now.Album : null);
            return (now.Title, sub);
        }

        var why = MusicRules.StatusMessage(now.State);
        return subtitleShown ? (NoReading, why) : (why, string.Empty);
    }

    /// <summary>[S-20882] Nothing playing in a title's room: with a player or without one the same short words; else what it is doing.</summary>
    public static string Nothing(MusicState state) => MusicRules.StatusMessage(state == MusicState.NoSession ? MusicState.Idle : state);

    /// <summary>[S-16508] The elapsed time and the length: the track's (a stream with no end has no length), or none with no track.</summary>
    public static (string Elapsed, string Length) Times(NowPlaying now, TimeSpan position)
        => !now.HasTrack ? (NoTime, NoTime)
            : (MusicRules.Clock(position), now.Timeline.Duration > TimeSpan.Zero ? MusicRules.Clock(now.Timeline.Duration) : NoTime);

    /// <summary>
    /// [S-11321] What the cover's picture was read for: the track and the reading of the session's media properties
    /// (<see cref="NowPlaying.Media"/>). Another track, or the same track's properties changed (a browser hands over a video's
    /// picture after its title, and may still hold the last video's then), is another key: the picture is read again.
    /// Nothing playing: no key.
    /// </summary>
    public static string ArtKey(NowPlaying now)
        => now.HasTrack ? string.Create(CultureInfo.InvariantCulture, $"{now.Media}\n{now.TrackKey}") : string.Empty;
}
