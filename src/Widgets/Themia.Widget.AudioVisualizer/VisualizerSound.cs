using Themia.App.Services;

namespace Themia.Core.Widgets;

/// <summary>What the visualizer shows of the sound now.</summary>
public enum VisualizerPhase
{
    /// <summary>The graph and what is playing: sound now, or a moment ago (a gap between two tracks).</summary>
    Sounding,

    /// <summary>[S-21338] Nothing has been heard for a while: the graph is gone and the card says so.</summary>
    Quiet,
}

/// <summary>What the card calls the sound: a track and who plays it, or that something plays and where.</summary>
/// <param name="Title">The first line.</param>
/// <param name="Artist">The second; empty for none.</param>
/// <param name="Album">What may follow the second; empty for none.</param>
public readonly record struct VisualizerWords(string Title, string Artist, string Album)
{
    /// <summary>The second line with the album after it, where there is one.</summary>
    public string ArtistAndAlbum => Album.Length == 0 ? Artist : Artist.Length == 0 ? Album : $"{Artist} · {Album}";
}

/// <summary>[S-21336]..[S-21338] When the visualizer is silent, and what it calls what it hears. Pure.</summary>
public static class VisualizerSound
{
    /// <summary>[S-21338] How long after the last sound the card turns quiet: longer than the gap between two tracks.</summary>
    public static readonly TimeSpan QuietAfter = TimeSpan.FromSeconds(5);

    /// <summary>[S-21338] A new or shown again visualizer waits this long for a first sound before it says there is none.</summary>
    public static readonly TimeSpan FirstWait = TimeSpan.FromSeconds(1);

    /// <summary>Whether a frame holds any sound.</summary>
    public static bool Heard(ReadOnlySpan<float> bands)
    {
        foreach (var level in bands)
        {
            if (level > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The phase <paramref name="since"/> after the last sound.</summary>
    public static VisualizerPhase Phase(TimeSpan since) => since >= QuietAfter ? VisualizerPhase.Quiet : VisualizerPhase.Sounding;

    /// <summary>
    /// [S-21336] [S-21337] What stands beside the graph: the track that plays; without one "Playing" (<paramref name="playing"/>) and the
    /// output it is heard on; without that nothing, and the graph has the whole card. While no sound comes
    /// (<paramref name="sounding"/> false) a track that stopped keeps its <paramref name="before"/>: the card turns quiet next, never "Playing".
    /// </summary>
    public static VisualizerWords? Words(NowPlaying now, string? output, string playing, bool sounding, VisualizerWords? before)
    {
        if (now.State == MusicState.Playing && !string.IsNullOrWhiteSpace(now.Title))
        {
            return new VisualizerWords(now.Title.Trim(), now.Artist?.Trim() ?? string.Empty, now.Album?.Trim() ?? string.Empty);
        }

        return !sounding ? before
            : string.IsNullOrWhiteSpace(output) ? null
            : new VisualizerWords(playing, output.Trim(), string.Empty);
    }
}
