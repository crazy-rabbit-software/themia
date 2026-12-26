using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.App.Services;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Windows.Storage.Streams;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11311] One now-playing widget's connection to Windows' media session (the host's
/// <see cref="IMediaSessions"/>): the three now-playing atoms (the track and its transport, the cover,
/// the progress) each hold one and so read the same session, the same snapshot and the same position,
/// and agree to the second. Event-driven: the session's change notification is marshalled to the view's
/// dispatcher, read once (a newer read supersedes an older one by its generation) and handed to
/// <c>changed</c>; the position between pushes is arithmetic against the session's anchor, never a
/// question asked of it. A preview presses, seeks and fetches nothing of the machine.
/// </summary>
public sealed class NowPlayingFeed : IDisposable
{
    private const string Scope = "music";

    private readonly IMediaSessions _media;
    private readonly Action _changed;
    private IMediaSession? _session;
    private DispatcherQueue? _queue;
    private Ticker.Guard? _guard;
    private CancellationTokenSource? _reader;
    private int _generation;
    private bool _detached = true;

    /// <summary>[S-23845] Play and pause: what was pressed stands till the player follows.</summary>
    private readonly SwitchDriver _playing;
    private NowPlaying _now = NowPlaying.Of(MusicState.Loading);

    /// <summary>What the session last said, for the switch's own thread: 1 playing, 0 paused, -1 no track.</summary>
    private volatile int _read = -1;

    /// <param name="media">The host's media sessions.</param>
    /// <param name="changed">Raised on the view's thread with a new snapshot in <see cref="Now"/>.</param>
    public NowPlayingFeed(IMediaSessions media, Action changed)
    {
        ArgumentNullException.ThrowIfNull(media);
        ArgumentNullException.ThrowIfNull(changed);
        _media = media;
        _changed = changed;
        _playing = new SwitchDriver("playback", SendAsync, () => _read < 0 ? null : _read == 1, Moved);
    }

    /// <summary>What is playing, as last read; [S-23845] playing or paused as the person wants it while the player still follows.</summary>
    public NowPlaying Now
    {
        get => _now.HasTrack && _playing.Wanted is { } on ? _now with { State = on ? MusicState.Playing : MusicState.Paused } : _now;
        private set
        {
            _now = value;
            _read = value.State switch { MusicState.Playing => 1, MusicState.Paused => 0, _ => -1 };
        }
    }

    /// <summary>Set from the surface: a preview card presses, seeks and fetches nothing of the machine.</summary>
    public bool Preview { get; set; }

    /// <summary>Debug renders: a sample stands still; the session is not read over it.</summary>
    public bool Frozen { get; private set; }

    /// <summary>Which read is current: a snapshot of an older one belongs to a session the widget moved on from.</summary>
    public int Generation => _generation;

    /// <summary>Open the session (once) and start listening on <paramref name="queue"/>'s thread.</summary>
    /// <param name="guard">[S-24306] The card's, this feed's to let go: while nobody sees it a player's news waits, and is read once when it is in sight again. Null: read at once.</param>
    public void Attach(DispatcherQueue queue, Ticker.Guard? guard = null)
    {
        _queue = queue;
        _guard?.Dispose();
        _guard = guard;
        _detached = false;
        _session ??= _media.Open(OnSessionChanged);
        _ = StartAsync();
    }

    private async Task StartAsync()
    {
        if (_session is not { } session)
        {
            return;
        }

        try
        {
            await session.StartAsync(CancellationToken.None).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "could not start listening to the media session", ex);
        }
    }

    /// <summary>The session said something changed. Raised on a WinRT thread, so it hops to the dispatcher first.</summary>
    private void OnSessionChanged()
    {
        if (_detached)
        {
            return;
        }

        if (_queue is not { } queue || !queue.TryEnqueue(News))
        {
            Log.Debug(Scope, "a session change arrived with no dispatcher to draw it on");
        }
    }

    private void News()
    {
        if (_guard is { } guard)
        {
            guard.Run(Reload);
        }
        else
        {
            Reload();
        }
    }

    /// <summary>Read the session again; a newer read supersedes this one.</summary>
    public void Reload()
    {
        if (_detached || Frozen || _session is null)
        {
            return;
        }

        _reader?.Cancel();
        var cts = new CancellationTokenSource();
        _reader = cts;
        _ = ReadAsync(++_generation, cts);
    }

    private async Task ReadAsync(int generation, CancellationTokenSource cts)
    {
        try
        {
            if (_session is not { } session)
            {
                return;
            }

            var now = await session.ReadAsync(cts.Token).ConfigureAwait(true);
            if (_detached || generation != _generation)
            {
                return;
            }

            Now = now;
            _playing.Noticed();
            _changed();
        }
        catch (OperationCanceledException)
        {
            // ignore: superseded by a newer read, which will draw in this one's place.
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "could not read the media session", ex);
        }
        finally
        {
            if (ReferenceEquals(_reader, cts))
            {
                _reader = null;
            }

            cts.Dispose();
        }
    }

    /// <summary>
    /// [S-2056] The renders' track: paused a third of the way into "Northern Lights" by the Aurora
    /// Quartet, at <paramref name="at"/>, so the three atoms are looked at on the same moment.
    /// </summary>
    public static NowPlaying SampleTrack(DateTimeOffset at) => new(
        MusicState.Paused,
        "Northern Lights",
        "Aurora Quartet · Long Winter",
        "preview-track",
        new TrackTimeline(TimeSpan.FromSeconds(74), TimeSpan.FromSeconds(222)),
        at,
        CanPlayPause: true,
        CanNext: true,
        CanPrevious: true,
        CanSeek: true,
        Artist: "Aurora Quartet",
        Album: "Long Winter",
        Player: "Windows Media Player");

    /// <summary>Debug renders: show <paramref name="sample"/> and stop reading the session over it.</summary>
    public void Show(NowPlaying sample)
    {
        Frozen = true;
        _reader?.Cancel();
        ++_generation;
        Now = sample;
        _changed();
    }

    /// <summary>The position now, from the session's anchor (display only: the next snapshot overwrites it).</summary>
    public TimeSpan Position() => MusicRules.Interpolate(Now.Timeline, Now.AnchoredAt, DateTimeOffset.UtcNow, Now.State == MusicState.Playing);

    /// <summary>
    /// [S-23845] Play or pause, the opposite of what is shown, shown at once: each click is one change, and one the player does
    /// not follow goes back to what it is doing.
    /// </summary>
    public void PlayPause()
    {
        if (_detached || Preview || _session is null || !_now.HasTrack)
        {
            return;
        }

        // The time stands where it is shown, whichever way it goes on from there.
        _now = _now with { Timeline = _now.Timeline with { Position = Position() }, AnchoredAt = DateTimeOffset.UtcNow };
        _playing.Press();
    }

    private async Task<bool> SendAsync(bool on)
        => _session is { } session && await session.InvokeAsync(on ? MediaTransport.Play : MediaTransport.Pause, CancellationToken.None).ConfigureAwait(false);

    /// <summary>The switch moved, on any thread.</summary>
    private void Moved() => _queue?.TryEnqueue(() =>
    {
        if (!_detached)
        {
            _changed();
        }
    });

    /// <summary>Ask the session for another track, and let its own change notification draw the result.</summary>
    public void Press(MediaTransport command)
    {
        if (_detached || Preview || _session is null)
        {
            return;
        }

        _ = PressAsync(command);
    }

    private async Task PressAsync(MediaTransport command)
    {
        if (_session is not { } session)
        {
            return;
        }

        try
        {
            await session.InvokeAsync(command, CancellationToken.None).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, $"the media session refused {command}", ex);
        }
    }

    /// <summary>[S-1465] Seek, and anchor the position there at once; the session's timeline push confirms or corrects it.</summary>
    public void Seek(TimeSpan target)
    {
        if (_detached || Preview || _session is null || !Now.CanSeek)
        {
            return;
        }

        Now = _now with { Timeline = Now.Timeline with { Position = target }, AnchoredAt = DateTimeOffset.UtcNow };
        _changed();
        _ = SeekAsync(target);
    }

    private async Task SeekAsync(TimeSpan target)
    {
        if (_session is not { } session)
        {
            return;
        }

        try
        {
            if (!await session.SeekAsync(target, Now.Origin, CancellationToken.None).ConfigureAwait(true))
            {
                // Refused: read the session again so the position goes back to where the track really is.
                Reload();
            }
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "seeking failed", ex);
        }
    }

    /// <summary>The current track's cover art, decoded; null when it has none, the read was superseded or the bytes are no picture.</summary>
    public async Task<BitmapImage?> ArtworkAsync(CancellationToken token)
    {
        if (_session is not { } session)
        {
            return null;
        }

        return await DecodeAsync(await session.ReadArtworkAsync(token).ConfigureAwait(true), token).ConfigureAwait(true);
    }

    /// <summary>
    /// Decode <paramref name="bytes"/> as a picture. The bytes go into a stream on a background
    /// continuation and decode on XAML's own worker; both streams are disposed on every path, since this
    /// runs once per track for as long as the desktop is up.
    /// </summary>
    public static async Task<BitmapImage?> DecodeAsync(byte[]? bytes, CancellationToken token)
    {
        if (bytes is null || bytes.Length == 0)
        {
            return null;
        }

        using var stream = new InMemoryRandomAccessStream();
        var writer = new DataWriter(stream.GetOutputStreamAt(0));
        try
        {
            writer.WriteBytes(bytes);
            await writer.StoreAsync().AsTask(token).ConfigureAwait(true);
            await writer.FlushAsync().AsTask(token).ConfigureAwait(true);

            // Detached before disposal: a DataWriter closes the stream it was built on, and the
            // decoder is about to read from exactly that stream.
            writer.DetachStream();
        }
        finally
        {
            writer.Dispose();
        }

        stream.Seek(0);
        try
        {
            var image = new BitmapImage();
            await image.SetSourceAsync(stream).AsTask(token).ConfigureAwait(true);
            return image;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Log.Debug(Scope, $"could not decode the album art: {ex.GetType().Name}");
            return null;
        }
    }

    /// <summary>Stop listening: cancel what is in flight (each task frees its own source) and close the session.</summary>
    public void Dispose()
    {
        _detached = true;
        _reader?.Cancel();
        _reader = null;
        _playing.Dispose();
        _guard?.Dispose();
        _guard = null;
        _session?.Dispose();
        _session = null;
    }
}
