using System.Globalization;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Widgets;

namespace Themia.Widget.Music;

/// <summary>[S-21087] [S-21088] What Now playing's card has to say, whatever its size: the track's names and times, or that nothing plays.</summary>
/// <param name="Track">Whether a track is there; else only the idle words are drawn.</param>
/// <param name="Covered">Whether the track has a cover picture.</param>
/// <param name="Timed">Whether the track has a length: a stream without one has no line, no slider and no times.</param>
/// <param name="ElapsedWidest">The widest time the clock writes: the room every time is given, so neither a second (WR-15) nor another track moves a part.</param>
/// <param name="LeftWidest">The same for the time left.</param>
public sealed record MusicSays(bool Track, bool Covered, bool Timed, string Title, string Artist, string Album, string Player, string Elapsed, string Left, string ElapsedWidest, string LeftWidest)
{
    /// <summary>The idle card's line, its word for a small box and the hint under it.</summary>
    public string Nothing { get; init; } = string.Empty;

    public string Nobody { get; init; } = string.Empty;

    public string Hint { get; init; } = string.Empty;
}

/// <summary>[S-21088] Now playing's words, pure.</summary>
public static class MusicWords
{
    /// <summary>What the card says of <paramref name="now"/> at <paramref name="position"/>.</summary>
    public static MusicSays Says(NowPlaying now, TimeSpan position, bool covered) => Says(now, position, covered, Strings.Current);

    /// <inheritdoc cref="Says(NowPlaying, TimeSpan, bool)"/>
    public static MusicSays Says(NowPlaying now, TimeSpan position, bool covered, Locale locale)
    {
        var length = now.Timeline.Duration;
        return new MusicSays(
            now.HasTrack, covered, now.HasTrack && length > TimeSpan.Zero,
            now.Title, now.Artist, now.Album, now.Player,
            MusicRules.Clock(position), Left(position, length, locale), Widest, MusicStr.Music_TimeLeft.Format(locale, ("time", Widest)))
        {
            Nothing = Nothing(now.State, locale),
            Nobody = now.State == MusicState.Loading ? Nothing(now.State, locale) : MusicStr.Music_NoMusic.Text(locale),
            Hint = now.State == MusicState.Loading ? string.Empty : MusicStr.Music_StartSong.Text(locale),
        };
    }

    /// <summary>[S-21088] "2:28 left": the length less the position, both in whole seconds as they are said (the two times always add up), never under zero.</summary>
    public static string Left(TimeSpan position, TimeSpan length, Locale locale)
        => MusicStr.Music_TimeLeft.Format(locale, ("time", MusicRules.Clock(TimeSpan.FromSeconds(Math.Max(0, Math.Floor(length.TotalSeconds) - Math.Floor(position.TotalSeconds))))));

    /// <summary>[S-21088] The widest time the clock writes, in hours, every figure an 8: what stands on a card never follows a track's length.</summary>
    public const string Widest = "88:88:88";

    /// <summary>[S-21089] Nothing playing, with a player or without one; before the first reading "Loading…" at every size, short enough for a small box and never that there is no music.</summary>
    public static string Nothing(MusicState state, Locale locale) => state == MusicState.Loading ? Strings.Get(locale, Str.Common_Loading) : MusicRules.StatusMessage(MusicState.Idle, locale);

    /// <summary>
    /// [S-11321] What the cover's picture was read for: the track and the reading of the session's media properties
    /// (<see cref="NowPlaying.Media"/>). Another track, or the same track's properties changed (a browser hands over a video's
    /// picture after its title, and may still hold the last video's then), is another key: the picture is read again.
    /// Nothing playing: no key.
    /// </summary>
    public static string ArtKey(NowPlaying now)
        => now.HasTrack ? string.Create(CultureInfo.InvariantCulture, $"{now.Media}\n{now.TrackKey}") : string.Empty;
}
