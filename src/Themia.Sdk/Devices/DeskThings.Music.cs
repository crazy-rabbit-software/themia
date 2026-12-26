using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Sdk.Devices;

/// <summary>[S-24084] [S-24085] What Windows is playing as a desktop icon: its cover, the song on the label, the transport in the menu.</summary>
public static partial class DeskThings
{
    /// <summary>The one id of the icon of what is playing.</summary>
    public const string PlayingId = "music";

    /// <summary>The fewest letters of a song worth writing.</summary>
    private const int LeastSong = 4;

    /// <summary>The icon of what is playing.</summary>
    public static DeskThing Playing(Locale locale) => new() { Kind = DeskThingKind.Playing, Id = PlayingId, Name = Strings.Get(locale, Str.Desktop_Thing_Playing) };

    /// <summary>[S-24084] The face of what is playing, paused or not (the tip says which, nothing stands on the cover); with nothing playing it is the note alone, and the tip says so.</summary>
    public static DeskThingFace Playing(Locale locale, DeskThing thing, NowPlaying now)
    {
        ArgumentNullException.ThrowIfNull(thing);
        var picture = new DeskThingPicture(Glyphs.Music);
        if (!now.HasTrack)
        {
            return new(now.State == MusicState.Loading ? DeskThingState.Reading : DeskThingState.Here, thing.Name, picture, [],
                now.State == MusicState.Loading ? [] : [MusicRules.StatusMessage(now.State, locale)]);
        }

        IReadOnlyList<DeskThingWord> words = now.Title.Length == 0 ? [] : [.. Cuts(now.Title, LeastSong).Select(t => new DeskThingWord(t))];
        return new(DeskThingState.Here, thing.Name, picture, words, [.. new[] { now.Title, now.Subtitle, now.Player, now.State == MusicState.Paused ? Strings.Get(locale, Str.Desktop_Thing_Paused) : string.Empty }.Where(t => t.Length > 0)],
            Shows: new PictureTile(Glyphs.Music, $"{now.TrackKey}|{now.Media}"));
    }

    /// <summary>[S-24085] What the player takes now.</summary>
    public static IReadOnlyList<FileCommand> Transport(NowPlaying now)
    {
        if (!now.HasTrack)
        {
            return [];
        }

        List<FileCommand> takes = [];
        if (now.CanPlayPause)
        {
            takes.Add(now.State == MusicState.Playing ? FileCommand.Pause : FileCommand.Play);
        }

        if (now.CanNext)
        {
            takes.Add(FileCommand.NextTrack);
        }

        if (now.CanPrevious)
        {
            takes.Add(FileCommand.PreviousTrack);
        }

        return takes;
    }
}
