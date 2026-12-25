using Themia.Core.Diagnostics;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace Themia.App.Services;

/// <summary>
/// Windows' own media session, as much of it as a widget needs.
/// <para>
/// <c>GlobalSystemMediaTransportControlsSessionManager</c> is the same thing the media keys and the
/// volume flyout's transport drive, which is the entire reason this widget needs no account, no
/// token and no per-player integration: whatever is playing has already told Windows what it is.
/// </para>
/// <para>
/// <b>Event-driven, not polled.</b> The manager raises when the current session changes, and each
/// session raises when its metadata, its playback state or its timeline does. A poll would have to
/// run at a second to feel live and would spend the rest of the day asking a session that has not
/// moved. The one thing that does advance on a clock is the elapsed-time readout, and that is
/// arithmetic on an anchor rather than a question asked of the session.
/// </para>
/// </summary>
internal sealed class MediaSession : IMediaSession
{
    private const string Scope = "music";

    private readonly Action _onChanged;

    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _session;

    /// <summary>Set on the view's thread, read on WinRT's: whoever hooks asks again after hooking, so a teardown in between leaves no handler.</summary>
    private volatile bool _disposed;

    /// <summary>
    /// Kept as fields so the exact delegate instance can be handed back to <c>-=</c>. Subscribing
    /// with a method group would create a new delegate each time and unsubscribe nothing, which on
    /// a widget that is added and removed leaves a handler per instance calling into a torn-down
    /// view.
    /// </summary>
    private readonly Windows.Foundation.TypedEventHandler<
        GlobalSystemMediaTransportControlsSessionManager, CurrentSessionChangedEventArgs> _onCurrentSessionChanged;

    private readonly Windows.Foundation.TypedEventHandler<
        GlobalSystemMediaTransportControlsSession, MediaPropertiesChangedEventArgs> _onMediaPropertiesChanged;

    private readonly Windows.Foundation.TypedEventHandler<
        GlobalSystemMediaTransportControlsSession, PlaybackInfoChangedEventArgs> _onPlaybackInfoChanged;

    private readonly Windows.Foundation.TypedEventHandler<
        GlobalSystemMediaTransportControlsSession, TimelinePropertiesChangedEventArgs> _onTimelineChanged;

    /// <param name="onChanged">
    /// Raised whenever something about the session changed, on whatever thread WinRT used. The
    /// caller marshals; this class deliberately knows nothing about a dispatcher.
    /// </param>
    /// <summary>[S-11321] How many times the session said its media properties changed (and the current session was swapped).</summary>
    private int _media;

    public MediaSession(Action onChanged)
    {
        ArgumentNullException.ThrowIfNull(onChanged);
        _onChanged = onChanged;

        _onCurrentSessionChanged = (_, _) =>
        {
            Interlocked.Increment(ref _media);
            OnSessionSwapped();
        };

        // [S-11321] Counted: a snapshot says which reading of the media properties it is, so the cover reads its
        // picture again when they change under the same track (a browser's picture comes after its title).
        _onMediaPropertiesChanged = (_, _) =>
        {
            Interlocked.Increment(ref _media);
            Notify();
        };
        _onPlaybackInfoChanged = (_, _) => Notify();
        _onTimelineChanged = (_, _) => Notify();
    }

    /// <summary>
    /// Connect to the session manager and start listening. Safe to call once; a second call is a
    /// no-op rather than a second set of handlers.
    /// </summary>
    public async Task StartAsync(CancellationToken token)
    {
        if (_manager is not null || _disposed)
        {
            return;
        }

        try
        {
            var manager = await GlobalSystemMediaTransportControlsSessionManager
                .RequestAsync()
                .AsTask(token)
                .ConfigureAwait(false);

            if (_disposed)
            {
                // Torn down while the request was out. Nothing was hooked yet, so there is nothing
                // to unhook — but hooking now would leave handlers on a manager nobody owns.
                return;
            }

            _manager = manager;
            _manager.CurrentSessionChanged += _onCurrentSessionChanged;
            OnSessionSwapped();
            if (_disposed)
            {
                manager.CurrentSessionChanged -= _onCurrentSessionChanged;
            }
        }
        catch (OperationCanceledException)
        {
            // ignore: the widget was detached before the manager answered.
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "could not open the media session manager", ex);
            Notify();
        }
    }

    /// <summary>
    /// Move the per-session handlers onto whichever session is current now.
    /// <para>
    /// The manager's own event only says "the current session changed" — the metadata and timeline
    /// events belong to the session object, so they have to follow it. Unhooking the old one first
    /// is what stops a paused Spotify from still pushing updates over a video that has since taken
    /// the transport.
    /// </para>
    /// </summary>
    private void OnSessionSwapped()
    {
        try
        {
            DetachSession();

            if (_disposed)
            {
                return;
            }

            var session = _manager?.GetCurrentSession();
            _session = session;

            if (session is not null)
            {
                session.MediaPropertiesChanged += _onMediaPropertiesChanged;
                session.PlaybackInfoChanged += _onPlaybackInfoChanged;
                session.TimelinePropertiesChanged += _onTimelineChanged;
                if (_disposed)
                {
                    _session = null;
                    Unhook(session);
                }
            }
        }
        catch (Exception ex)
        {
            // Raised on a WinRT callback thread: an exception escaping here crosses the ABI.
            Log.Warn(Scope, "could not follow the current media session", ex);
        }

        Notify();
    }

    private void Notify()
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            _onChanged();
        }
        catch (Exception ex)
        {
            // Same reason: this runs on a WinRT callback, and an exception that escapes it is not
            // a managed exception any more.
            Log.Error(Scope, "a media session listener threw", ex);
        }
    }

    /// <summary>
    /// Read everything the tile draws, in one pass.
    /// <para>
    /// The timeline is anchored to <c>LastUpdatedTime</c> rather than to now: the session may have
    /// reported its position seconds ago, and treating a stale position as current is how a readout
    /// jumps backwards every time it refreshes.
    /// </para>
    /// </summary>
    public async Task<NowPlaying> ReadAsync(CancellationToken token)
    {
        var session = _session;

        if (session is null)
        {
            return NowPlaying.Of(MusicState.NoSession);
        }

        try
        {
            // Read before the properties: a change that lands while they are read is the next snapshot's.
            var media = Volatile.Read(ref _media);
            var properties = await session.TryGetMediaPropertiesAsync().AsTask(token).ConfigureAwait(false);

            var title = MusicRules.Title(properties?.Title);
            var subtitle = MusicRules.Subtitle(properties?.Artist, properties?.AlbumTitle);
            var key = MusicRules.TrackKey(properties?.Title, properties?.Artist, properties?.AlbumTitle);

            var playback = session.GetPlaybackInfo();
            var status = playback?.PlaybackStatus
                ?? GlobalSystemMediaTransportControlsSessionPlaybackStatus.Closed;

            var raw = session.GetTimelineProperties();

            var timeline = raw is null
                ? default
                : MusicRules.Normalise(raw.StartTime, raw.Position, raw.EndTime);

            // A session that is open but has nothing loaded is not the same as no session at all:
            // one means "your player is running", the other means "nothing on this PC claims the
            // media keys".
            var nothingLoaded = properties is null
                || (string.IsNullOrWhiteSpace(properties.Title) && string.IsNullOrWhiteSpace(properties.Artist));

            var state = status switch
            {
                _ when nothingLoaded => MusicState.Idle,
                GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing => MusicState.Playing,
                GlobalSystemMediaTransportControlsSessionPlaybackStatus.Paused => MusicState.Paused,
                _ => MusicState.Idle,
            };

            var controls = playback?.Controls;

            // LastUpdatedTime is the epoch when the session never reported one, which would anchor
            // the position in 1601 and interpolate a few centuries forward on the first tick.
            var anchoredAt = raw is not null && raw.LastUpdatedTime > DateTimeOffset.UnixEpoch
                ? raw.LastUpdatedTime
                : DateTimeOffset.UtcNow;

            return new NowPlaying(
                state,
                title,
                subtitle,
                key,
                timeline,
                anchoredAt,
                CanPlayPause: (controls?.IsPlayEnabled ?? false) || (controls?.IsPauseEnabled ?? false),
                CanNext: controls?.IsNextEnabled ?? false,
                CanPrevious: controls?.IsPreviousEnabled ?? false,
                CanSeek: (controls?.IsPlaybackPositionEnabled ?? false) && timeline.Duration > TimeSpan.Zero,
                Artist: MusicRules.Artist(properties?.Artist),
                Album: MusicRules.Album(properties?.Artist, properties?.AlbumTitle),
                Origin: raw?.StartTime ?? TimeSpan.Zero,
                AppId: session.SourceAppUserModelId ?? string.Empty,
                Media: media,
                Player: MediaPlayerNames.Of(session.SourceAppUserModelId ?? string.Empty));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // A session that closes between the handles being taken and the properties being read
            // throws rather than returning null. That is an idle tile, not a broken one.
            Log.Debug(Scope, $"the media session went away mid-read: {ex.GetType().Name}");
            return NowPlaying.Of(MusicState.NoSession);
        }
    }

    /// <summary>
    /// The album art as bytes, read off the UI thread.
    /// <para>
    /// The session hands over a stream <i>reference</i>, not a picture: opening it is I/O against
    /// whichever app is playing. Returns null whenever there is no art, which is most of the time —
    /// a browser tab playing a video usually has none.
    /// </para>
    /// </summary>
    public async Task<byte[]?> ReadArtworkAsync(CancellationToken token)
    {
        var session = _session;

        if (session is null)
        {
            return null;
        }

        IRandomAccessStreamWithContentType? stream = null;
        DataReader? reader = null;

        try
        {
            var properties = await session.TryGetMediaPropertiesAsync().AsTask(token).ConfigureAwait(false);
            var thumbnail = properties?.Thumbnail;

            if (thumbnail is null)
            {
                return null;
            }

            stream = await thumbnail.OpenReadAsync().AsTask(token).ConfigureAwait(false);

            var size = stream.Size;

            // An empty stream is a player that offered art and had none. A huge one is not art a
            // 96px tile has any use for, and is not worth the allocation.
            if (size == 0 || size > MaxArtworkBytes)
            {
                return null;
            }

            reader = new DataReader(stream);
            await reader.LoadAsync((uint)size).AsTask(token).ConfigureAwait(false);

            var bytes = new byte[size];
            reader.ReadBytes(bytes);
            return bytes;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Log.Debug(Scope, $"no album art from the session: {ex.GetType().Name}");
            return null;
        }
        finally
        {
            // Both hold a handle on the playing app's stream, and this runs once per track for as
            // long as the desktop is up.
            reader?.Dispose();
            stream?.Dispose();
        }
    }

    /// <summary>Four megabytes of cover art is already far more than a widget can show.</summary>
    private const ulong MaxArtworkBytes = 4 * 1024 * 1024;

    /// <summary>
    /// Press a transport button. Returns false when the session refused, so the view can leave the
    /// button showing what the machine is actually doing rather than what was asked of it.
    /// </summary>
    public async Task<bool> InvokeAsync(MediaTransport command, CancellationToken token)
    {
        var session = _session;

        if (session is null)
        {
            return false;
        }

        try
        {
            var operation = command switch
            {
                MediaTransport.Next => session.TrySkipNextAsync(),
                MediaTransport.Previous => session.TrySkipPreviousAsync(),

                // [S-23845] The state wanted, not the other one: a second click before the player followed the first asks for its own.
                // A player with neither button of the two enabled is asked to toggle.
                MediaTransport.Play when session.GetPlaybackInfo()?.Controls is { IsPlayEnabled: false, IsPlayPauseToggleEnabled: true } => session.TryTogglePlayPauseAsync(),
                MediaTransport.Pause when session.GetPlaybackInfo()?.Controls is { IsPauseEnabled: false, IsPlayPauseToggleEnabled: true } => session.TryTogglePlayPauseAsync(),
                MediaTransport.Play => session.TryPlayAsync(),
                _ => session.TryPauseAsync(),
            };

            return await operation.AsTask(token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, $"the media session refused {command}", ex);
            return false;
        }
    }

    /// <summary>
    /// [S-1465] Move the track to <paramref name="position"/> (zero-based, as the tile shows it).
    /// Returns false when the session refused or cannot seek; the next timeline push says where it
    /// really is either way.
    /// </summary>
    public async Task<bool> SeekAsync(TimeSpan position, TimeSpan origin, CancellationToken token)
    {
        var session = _session;

        if (session is null)
        {
            return false;
        }

        try
        {
            // The session's frame starts at its own StartTime ([S-250]), so the zero-based position
            // the tile scrubbed to is shifted back into it.
            var ticks = (origin + position).Ticks;
            return await session.TryChangePlaybackPositionAsync(Math.Max(0, ticks)).AsTask(token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "the media session refused a seek", ex);
            return false;
        }
    }

    private void DetachSession()
    {
        var session = _session;
        _session = null;

        if (session is not null)
        {
            Unhook(session);
        }
    }

    private void Unhook(GlobalSystemMediaTransportControlsSession session)
    {
        try
        {
            session.MediaPropertiesChanged -= _onMediaPropertiesChanged;
            session.PlaybackInfoChanged -= _onPlaybackInfoChanged;
            session.TimelinePropertiesChanged -= _onTimelineChanged;
        }
        catch (Exception ex)
        {
            // Unhooking from a session whose player has already exited throws. The handlers die
            // with it either way; what matters is that this does not take the teardown down.
            Log.Debug(Scope, $"could not unhook a dead media session: {ex.GetType().Name}");
        }
    }

    /// <summary>Releases the manager and every handler. Safe to call twice.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        DetachSession();

        var manager = _manager;
        _manager = null;

        if (manager is null)
        {
            return;
        }

        try
        {
            manager.CurrentSessionChanged -= _onCurrentSessionChanged;
        }
        catch (Exception ex)
        {
            Log.Debug(Scope, $"could not unhook the media session manager: {ex.GetType().Name}");
        }
    }
}

/// <summary>[S-6913] The media session a widget asks for (<see cref="IWidgetHost.Media"/>): a <see cref="MediaSession"/> per widget over Windows' one manager.</summary>
internal sealed class HostMediaSessions : IMediaSessions
{
    public static HostMediaSessions Instance { get; } = new();

    private HostMediaSessions()
    {
    }

    public IMediaSession Open(Action onChanged) => new MediaSession(onChanged);
}
