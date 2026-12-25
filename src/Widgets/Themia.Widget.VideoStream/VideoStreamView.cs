using System.Diagnostics;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml;
using Themia.App.Services.Web;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Bases.Picture;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.VideoStream;
using Windows.Graphics.Imaging;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Media.Streaming.Adaptive;

namespace Themia.App.Widgets;

/// <summary>
/// A camera on the desktop: the widget is the picture, framed under the title bar every list has ([S-21345],
/// <see cref="HeadFrame"/>, <see cref="StreamPanel"/>), and the bar says whether that picture is live ([S-21346]); nothing stands on the picture. A stream that is
/// paused or gave up keeps its last picture, dimmed, with its age ([S-21347]).
/// <para>
/// The cost is a socket that stays open and a JPEG decoded per frame, for as long as the picture
/// can be seen. So the session runs only while it can: it is torn down when the widget is paused,
/// folded away in a stack or a tab, or detached, and started again when it comes back. A refresh
/// interval swaps the open stream for one grabbed frame at a time.
/// </para>
/// <para>
/// MJPEG and snapshots are decoded here, by WIC, at the size they are drawn. A real video stream
/// (MP4, HLS) goes to Windows' own <see cref="MediaPlayer"/>, which is created only for such a
/// stream — a desktop of MJPEG cameras never loads the media pipeline at all.
/// </para>
/// </summary>
internal sealed partial class VideoStreamView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetContextActions, IWidgetSizeAware, IStreamSink, IWidgetKeys, IWidgetTopEdge, IWidgetInset, IWidgetCorners, IWidgetGroundAware
{
    /// <summary>[S-5700] It owns its top edge: without a title bar the stream runs edge to edge.</summary>
    public bool OwnsTopEdge => true;

    /// <summary>[S-21345] The picture and the words keep their own distances from the card's edges, on every ground.</summary>
    public ContentInset Inset => ContentInset.None;

    private const string Scope = "video-stream";

    /// <summary>The title bar over the picture.</summary>
    private readonly HeadFrame _frame = new(ownsTopEdge: true);

    /// <summary>[S-21348] Why there is no picture, in its place.</summary>
    private readonly MessageView _message = new();
    private readonly StreamPanel _panel = new();

    /// <summary>[S-468] The picture as it is turned: the decoded frames, or Windows' player for a video.</summary>
    private readonly RotatedBox _turned = new();
    private readonly Image _picture = new() { Stretch = Stretch.Uniform };
    private SoftwareBitmapSource? _pictureSource;

    /// <summary>[S-11850] A sample's still (<see cref="ShowSampleAsync"/>): no session is started over it.</summary>
    private bool _still;
    private ShownWatch? _shown;

    private VideoStreamConfig _config = new();
    private IWidgetSurface? _surface;
    private IDisposable? _session;
    private StreamPhase _phase = StreamPhase.Connecting;
    private string? _detail;

    // What stands at the bar's end.
    private readonly LineParts _trail = new();
    private readonly StreamMarkView _mark = new();
    private readonly StackPanel _state = new() { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S2, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _words = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
    private (StreamButton Button, Locale Locale)? _made;
    private readonly Border _press = new() { Width = FamilyShape.LineButton, Height = FamilyShape.LineButton };
    private readonly TextRuler _ruler = new();

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly Ticker.Slot _age = new();
    private Ticker? _ticker;
    private WidgetArea _area;
    private WidgetArea _slot;
    private CornerRadius _corners;
    private bool _bare;

    /// <summary>[S-21347] When the picture on the card came, by the running clock; null: none is kept.</summary>
    private TimeSpan? _cameAt;

    /// <summary>The address that picture came from: another one's is never shown for it.</summary>
    private string _cameFrom = string.Empty;

    /// <summary>The camera's own picture size.</summary>
    private (int Width, int Height) _size;

    /// <summary>The address and cadence the running session was started for, so a cosmetic change does not reconnect.</summary>
    private (string Url, int Refresh) _sessionKey;

    private MediaPlayerElement? _videoElement;
    private MediaPlayer? _player;
    private MediaSource? _videoSource;

    /// <summary>[S-6602] The HLS source, kept to re-cap it when the tile changes size, and its renditions.</summary>
    private AdaptiveMediaSource? _adaptive;
    private IReadOnlyList<HlsVariant> _variants = [];
    private bool _showingVideo;
    private DecodeTarget _target = new(320, 240, StreamFit.Contain, false);
    private bool _detached;

    /// <summary>[S-6913] What the view asks of the host: its camera connections.</summary>
    private readonly IWidgetHost _widgetHost;

    public VideoStreamView(IWidgetHost host)
    {
        _widgetHost = host;
        _picture.HorizontalAlignment = HorizontalAlignment.Center;
        _picture.VerticalAlignment = VerticalAlignment.Center;
        _picture.Visibility = Visibility.Collapsed;
        _turned.Children.Add(_picture);
        _panel.Hold(_turned);
        _panel.PictureSized += UpdateTarget;

        // [S-21345] From 100 by 100 the bar stands over the picture; a smaller card is the picture alone.
        _frame.Add(_panel);
        _frame.Message(_message);
        _frame.Least(static () => new HeadItem(StreamArrangement.BarWide, StreamArrangement.BarFrom - HeadLayout.NaturalBand, Own: true));
        _frame.BodySized = Stand;
        _frame.Titled(static () => VideoStreamStr.WidgetsA_Catalog_VideoStream_Label.Text());
        _frame.Head.Searchable = false;
        Family.Figures(_words);
        _words.VerticalAlignment = VerticalAlignment.Center;
        _state.Children.Add(_mark);
        _state.Children.Add(_words);
        _trail.Add(LinePartKind.Label, _state);
        _trail.Add(LinePartKind.Button, _press);
        _frame.Head.Trail = _trail;
        Children.Add(_frame);
    }

    // ---- IWidgetView ---------------------------------------------------------------------------

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _detached = false;
        _ticker = ticker;
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _frame.Attach(_surface);
        _pictureSource ??= new SoftwareBitmapSource();
        _picture.Source = _pictureSource;
        _shown ??= new ShownWatch(this, _ => Reconcile());
        ApplyConfig(config);
    }

    public void Bind(IWidgetSurface surface)
    {
        _surface = surface;
        _frame.Attach(surface);
    }

    /// <summary>[S-11883] Without a title bar the picture runs into the card's corners.</summary>
    public void ApplyCorners(CornerRadius corners)
    {
        _corners = corners;
        Frame();
    }

    /// <summary>The body has another slot: the picture's frame follows whether a title bar stands over it.</summary>
    private void Stand(WidgetArea slot)
    {
        _slot = slot;
        Frame();
        Render();
    }

    private void Frame()
        => _panel.Stand(PictureFrame.In(_area.Width, _area.Height, _area.IsMeasured ? _area.Height - _slot.Height : 0, _bare), _corners);

    public void ApplyGround(WidgetGround ground)
    {
        _bare = ground == WidgetGround.Transparent;
        _frame.Ground = ground;
        _frame.Apart = _bare;
        Frame();
        Render();
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Stand(_frame.Size(area));
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as VideoStreamConfig ?? new VideoStreamConfig();
        _frame.Show(_config.Head);

        _turned.Turn = _config.EffectiveRotation;
        var stretch = StretchFor(_config.EffectiveFit);
        _picture.Stretch = stretch;

        if (_videoElement is not null)
        {
            _videoElement.Stretch = stretch;
        }

        UpdateTarget(_box);
        Reconcile();
    }

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        Strings.Changed -= OnLanguage;
        _shown?.Dispose();
        _shown = null;
        StopSession();
        _age.Dispose();
        _frame.Detach();
        _ticker = null;
        _cameAt = null;

        // Release the last frame's surface too; a detached widget holds nothing.
        _picture.Source = null;
        _pictureSource?.Dispose();
        _pictureSource = null;
    }

    // ---- context menu ----------------------------------------------------------------------------

    /// <summary>
    /// [S-469] Pause is a state flipped while looking at the camera, so it lives on the widget, not in settings.
    /// [S-21345] Rotate stands beside it, with the title bar's own lines first.
    /// </summary>
    public IReadOnlyList<WidgetAction> ContextActions =>
    [
        .. _frame.Actions,
        _config.Paused
            ? new WidgetAction(Glyphs.Play, VideoStreamStr.VideoStream_Resume.Text(), () => SetPaused(false))
            : new WidgetAction(Glyphs.Pause, VideoStreamStr.VideoStream_Pause.Text(), () => SetPaused(true)),
        new WidgetAction(Glyphs.Rotate, VideoStreamStr.VideoStream_Rotate.Text(), Rotate),
        new WidgetAction(Glyphs.Refresh, Str.Common_Refresh.Text(), RefreshNow),
    ];

    /// <summary>[S-1991] Only a tile with a stream to pause takes the keyboard on a click.</summary>
    public bool WantsKeys => !_detached && !string.IsNullOrWhiteSpace(_config.Url);

    /// <summary>[S-1991] Space pauses and resumes the stream (<see cref="ControlKeys.Stream"/>).</summary>
    public bool HandleKey(WidgetKey key)
    {
        if (!WantsKeys || ControlKeys.Stream(key) != ControlKey.Toggle)
        {
            return false;
        }

        SetPaused(!_config.Paused);
        return true;
    }

    private void SetPaused(bool paused)
    {
        _config.Paused = paused;
        _surface?.RequestSave();
        Reconcile();
    }

    private void Rotate()
    {
        _config.Rotation = VideoStreamRules.NextRotation(_config.EffectiveRotation);
        _surface?.RequestSave();
        _turned.Turn = _config.Rotation;
        UpdateTarget(_box);
        Render();
    }

    /// <summary>[S-465] Reconnect now, with the backoff reset.</summary>
    private void RefreshNow()
    {
        StopSession();
        Reconcile();
    }

    // ---- the session ----------------------------------------------------------------------------

    /// <summary>
    /// Bring what is running in line with what should be: one session for the configured address
    /// while the widget is visible and not paused, and nothing otherwise.
    /// </summary>
    private void Reconcile()
    {
        if (_detached)
        {
            return;
        }

        var resolved = _config.ResolvedUrl;
        var key = (resolved.Url, _config.EffectiveRefreshSeconds);
        if (!_still && !string.Equals(_cameFrom, resolved.Url, StringComparison.Ordinal))
        {
            // Another camera: the old one's picture is not its last.
            _cameFrom = resolved.Url;
            _cameAt = null;
            _size = default;
            _phase = StreamPhase.Connecting;
            _detail = null;
        }

        if (!resolved.IsValid || _config.Paused || _still || _shown is not { IsShown: true })
        {
            StopSession();
            Render();
            return;
        }

        if (_session is not null && _sessionKey == key)
        {
            Render();
            return;
        }

        StopSession();

        if (DispatcherQueue.GetForCurrentThread() is null || !Uri.TryCreate(resolved.Url, UriKind.Absolute, out var uri))
        {
            Render();
            return;
        }

        _sessionKey = key;
        _phase = StreamPhase.Connecting;
        _detail = null;
        _session = _widgetHost.Streams.Open(uri, key.Item2, DecodeTargetNow, this);
        Render();
    }

    private void StopSession()
    {
        _session?.Dispose();
        _session = null;
        _sessionKey = default;
        StopVideo();
    }

    /// <summary>
    /// Read on the session's thread, so it is a snapshot taken on the UI thread whenever the size,
    /// fit or rotation changes — never a dependency-property read from a worker.
    /// </summary>
    private DecodeTarget DecodeTargetNow() => _target;

    private void UpdateTarget(GraphBox box)
    {
        _box = box;
        var scale = XamlRoot?.RasterizationScale ?? 1;
        _target = new DecodeTarget(
            (int)Math.Ceiling(box.Width * scale),
            (int)Math.Ceiling(box.Height * scale),
            _config.EffectiveFit,
            VideoStreamRules.IsSideways(_config.EffectiveRotation));
        CapBitrate();
    }

    /// <summary>The picture's box in the card.</summary>
    private GraphBox _box;

    /// <summary>
    /// [S-6602] Cap the HLS player at the smallest rendition that fills the tile at its physical size
    /// (turned sideways, the other way round); no cap when none does or the sizes are not declared.
    /// </summary>
    private void CapBitrate()
    {
        if (_adaptive is not { } adaptive)
        {
            return;
        }

        var (width, height) = _target.Sideways ? (_target.Height, _target.Width) : (_target.Width, _target.Height);
        var cap = HlsVariants.CapFor(_variants, width, height, cover: _target.Fit != StreamFit.Contain);

        if (adaptive.DesiredMaxBitrate != (uint?)cap)
        {
            adaptive.DesiredMaxBitrate = (uint?)cap;
            Log.Debug(Scope, cap is { } bits ? $"capped at {bits} bit/s for {width}x{height}" : "not capped");
        }
    }

    // ---- IStreamSink -----------------------------------------------------------------------------

    void IStreamSink.OnPhase(StreamPhase phase, string? detail)
    {
        if (_detached)
        {
            return;
        }

        _phase = phase;
        _detail = detail;
        Render();
    }

    void IStreamSink.OnFrame(SoftwareBitmap frame, FrameFacts facts)
    {
        if (_detached || _session is null || _pictureSource is not { } source)
        {
            frame.Dispose();
            return;
        }

        Came(facts.SourceWidth, facts.SourceHeight);
        _ = ShowFrameAsync(source, frame);
    }

    /// <summary>[S-21347] A picture came. An open stream says "Live" whatever its rate, so only a new shape, a first picture or an interval's draws the words again.</summary>
    private void Came(int width, int height)
    {
        var first = _cameAt is null || _size != (width, height);
        _cameAt = _clock.Elapsed;
        _size = (width, height);
        if (first || _config.EffectiveRefreshSeconds > VideoStreamRules.LiveRefreshSeconds)
        {
            Render();
        }
    }

    private async Task ShowFrameAsync(SoftwareBitmapSource source, SoftwareBitmap frame)
    {
        try
        {
            // The source copies the pixels, so the bitmap is ours to release as soon as it has.
            await source.SetBitmapAsync(frame);
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or ObjectDisposedException or ArgumentException)
        {
            Log.Warn(Scope, "could not show a decoded frame", ex);
        }
        finally
        {
            frame.Dispose();
        }
    }

    void IStreamSink.OnVideo(Uri uri, StreamTransport transport, IReadOnlyList<HlsVariant> variants)
    {
        if (_detached || _session is null)
        {
            return;
        }

        _variants = variants;
        _ = PlayVideoAsync(uri, transport);
    }

    /// <summary>
    /// [S-471] Hand a real video stream to Windows' player. Muted: a desktop widget that starts
    /// talking is not a camera view, and the original had no sound to offer.
    /// </summary>
    private async Task PlayVideoAsync(Uri uri, StreamTransport transport)
    {
        var session = _session;

        try
        {
            MediaSource source;

            if (transport == StreamTransport.Hls)
            {
                var adaptive = await AdaptiveMediaSource.CreateFromUriAsync(uri);

                if (adaptive.Status != AdaptiveMediaSourceCreationStatus.Success)
                {
                    VideoFailed(VideoStreamStr.WidgetsC_VideoStream_PlaylistFailed.Format(("status", adaptive.Status.ToString())));
                    return;
                }

                source = MediaSource.CreateFromAdaptiveMediaSource(adaptive.MediaSource);

                // Re-pointed, paused or hidden while the playlist was opening: not this session's.
                if (!_detached && ReferenceEquals(session, _session))
                {
                    _adaptive = adaptive.MediaSource;
                    _adaptive.InitialBitrate = InitialFor(_adaptive);
                    CapBitrate();
                }
            }
            else
            {
                source = MediaSource.CreateFromUri(uri);
            }

            // Re-pointed, paused or hidden while the playlist was opening.
            if (_detached || !ReferenceEquals(session, _session))
            {
                source.Dispose();
                return;
            }

            EnsurePlayer();
            _videoSource = source;
            _player!.Source = source;
            _player.Play();
            _showingVideo = true;
            _phase = StreamPhase.Connecting;
            Render();
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or ArgumentException or InvalidOperationException)
        {
            Log.Warn(Scope, "could not start the video player", ex);
            VideoFailed(VideoStreamStr.WidgetsC_VideoStream_CannotPlay.Text());
        }
    }

    /// <summary>[S-6602] Start at the highest rendition under the cap rather than above it and stepping down.</summary>
    private uint InitialFor(AdaptiveMediaSource adaptive)
    {
        var (width, height) = _target.Sideways ? (_target.Height, _target.Width) : (_target.Width, _target.Height);
        var cap = HlsVariants.CapFor(_variants, width, height, cover: _target.Fit != StreamFit.Contain);
        var fitting = adaptive.AvailableBitrates.Where(b => cap is not { } c || b <= c).ToList();
        return fitting.Count > 0 ? fitting.Max() : adaptive.InitialBitrate;
    }

    private void EnsurePlayer()
    {
        if (_player is not null)
        {
            return;
        }

        _player = new MediaPlayer
        {
            IsMuted = true,
            IsLoopingEnabled = true,
            AutoPlay = true,
            AudioCategory = MediaPlayerAudioCategory.Other,
        };

        // Not shown in the system media flyout: a camera on the desktop is not "now playing".
        _player.CommandManager.IsEnabled = false;
        _player.MediaOpened += OnMediaOpened;
        _player.MediaFailed += OnMediaFailed;

        _videoElement = new MediaPlayerElement
        {
            AreTransportControlsEnabled = false,
            Stretch = StretchFor(_config.EffectiveFit),
            IsHitTestVisible = false,
        };

        _videoElement.SetMediaPlayer(_player);
        _turned.Children.Add(_videoElement);
    }

    private void OnMediaOpened(MediaPlayer sender, object args)
        => DispatcherQueue.TryEnqueue(() =>
        {
            if (!_detached && _showingVideo)
            {
                _phase = StreamPhase.Live;

                // The player knows the video's own size.
                if (_player?.PlaybackSession is { } playback)
                {
                    Came((int)playback.NaturalVideoWidth, (int)playback.NaturalVideoHeight);
                }

                Render();
            }
        });

    private void OnMediaFailed(MediaPlayer sender, MediaPlayerFailedEventArgs args)
    {
        var error = args.Error;
        DispatcherQueue.TryEnqueue(() => VideoFailed(VideoStreamStr.WidgetsC_VideoStream_PlaybackFailed.Format(("error", error.ToString()))));
    }

    /// <summary>
    /// The player gave up. Start a fresh session after the backoff, which probes the address again —
    /// a camera that rebooted may come back as something else entirely.
    /// </summary>
    private void VideoFailed(string detail)
    {
        if (_detached)
        {
            return;
        }

        Log.Warn(Scope, detail);
        StopSession();
        _phase = StreamPhase.Retrying;
        _detail = detail;
        Render();

        var retry = DispatcherQueue.CreateTimer();
        retry.IsRepeating = false;
        retry.Interval = VideoStreamRules.RetryMax;
        retry.Tick += (timer, _) =>
        {
            timer.Stop();
            Reconcile();
        };
        retry.Start();
    }

    /// <summary>Release the player entirely: a paused or hidden camera keeps no media pipeline alive.</summary>
    private void StopVideo()
    {
        if (_showingVideo)
        {
            // Windows' player takes its picture with it: a stopped video keeps none.
            _showingVideo = false;
            _cameAt = null;
        }

        if (_player is null)
        {
            return;
        }

        _player.MediaOpened -= OnMediaOpened;
        _player.MediaFailed -= OnMediaFailed;
        _player.Pause();
        _player.Source = null;
        _player.Dispose();
        _player = null;

        // The source holds the connection and, for HLS, the playlist's refresh timer.
        _videoSource?.Dispose();
        _videoSource = null;
        _adaptive = null;
        _variants = [];

        if (_videoElement is not null)
        {
            _videoElement.SetMediaPlayer(null);
            _turned.Children.Remove(_videoElement);
            _videoElement = null;
        }
    }

    // ---- drawing ---------------------------------------------------------------------------------

    private static Stretch StretchFor(StreamFit fit) => fit switch
    {
        StreamFit.Cover => Stretch.UniformToFill,
        StreamFit.Stretch => Stretch.Fill,
        _ => Stretch.Uniform,
    };

    /// <summary>[S-21346] The whole card as it is now: the bar's end, the picture's room and what stands beside it.</summary>
    private void Render()
    {
        if (_detached)
        {
            return;
        }

        var resolved = _config.ResolvedUrl;
        var state = StreamWords.State(resolved.IsValid, _config.Paused, _phase);
        var age = Aged();
        var every = _config.EffectiveRefreshSeconds;
        var words = StreamWords.Of(Strings.Current, state, age, DateTime.Now, every);
        _picture.Visibility = _showingVideo ? Visibility.Collapsed : Visibility.Visible;
        if (_videoElement is not null)
        {
            _videoElement.Visibility = _showingVideo ? Visibility.Visible : Visibility.Collapsed;
        }

        var open = state == StreamState.Live && every == VideoStreamRules.LiveRefreshSeconds;
        var bar = _frame.Head.Visibility == Visibility.Visible;
        var failed = SayWhy(state, resolved, age is not null);
        var held = StreamWords.Held(Strings.Current, state, age, DateTime.Now, every);
        var barred = bar && RenderBar(state, resolved.IsValid, failed ?? words, held, failed is not null);
        _panel.Show(state == StreamState.Live, Aspect, _config.EffectiveFit);

        // A dimmed picture whose title bar does not say why says it to the pointer.
        ToolTipService.SetToolTip(_panel, barred || state == StreamState.Live ? null : words[0]);

        // The age is said again while it grows; an open stream's never does, and a still (the sample) stands.
        _age.Set(_ticker, age is { } shown && !open && !_still && _shown is { IsShown: true } ? StreamWords.Tick(shown) : TimeSpan.Zero, Render);
    }

    /// <summary>[S-21348] What stands in the place of a picture there is none of, as the message; null: a picture stands.</summary>
    private IReadOnlyList<string>? SayWhy(StreamState state, WebUrlResult resolved, bool picture)
    {
        var host = Uri.TryCreate(resolved.Url, UriKind.Absolute, out var uri) ? uri.Host : null;
        var why = StreamWords.Why(Strings.Current, state, picture, resolved.IsValid ? null : Explain(resolved.Problem), _detail, host);
        _panel.Visibility = why.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (why.Count == 0)
        {
            _message.Hide();
            return null;
        }

        var problem = state is StreamState.Dropped or StreamState.Refused;

        // An address that cannot be used is mended in the settings; anything else may answer when it is asked again.
        var action = !resolved.IsValid ? new ItemStateAction(Str.Shell_Setup_Button.Text(), () => _surface?.RequestSetup()) { Glyph = Glyphs.Settings }
            : problem ? new ItemStateAction(Str.Common_Retry.Text(), RefreshNow) { Glyph = Glyphs.Refresh }
            : state == StreamState.Paused ? new ItemStateAction(VideoStreamStr.VideoStream_Resume.Text(), () => SetPaused(false)) { Glyph = Glyphs.Play }
            : null;

        // The kind's own name says no more than the sentence does; the user's says which camera it is.
        _message.Show(new ItemListState(problem ? StatusKind.Problem : StatusKind.Empty, why[0], action)
        {
            Shorter = [.. why.Skip(1)],
            Nameless = _config.Head.Title.Length > 0,
            Picture = problem ? null : state == StreamState.Paused ? Glyphs.Pause : VideoStreamModule.Glyph,
        });
        return why;
    }

    /// <summary>
    /// [S-21346] The bar's end: the state's longest words (a warning's mark before them) and the button where all of it leaves the name whole; a narrower bar
    /// has the state's mark in their place (a paused stream's Resume button says it), then the button alone (false: the words do not stand). Rolled up there is no picture: the mark stands always, in one room for every
    /// state, with the longest words that leave the name whole. Over a message (<paramref name="failed"/>) the name stands alone.
    /// </summary>
    private bool RenderBar(StreamState state, bool usable, IReadOnlyList<string> words, string held, bool failed)
    {
        var up = RollUps.IsUp(_config.Head);
        var mark = StreamWords.Mark(state);
        var name = _ruler.Wide(_frame.Head.Title, FamilyType.BodyStrong);
        var warns = mark == StreamMark.Warning;
        var says = !failed && StreamArrangement.BarSays(_area.Width, name, warns ? StreamMarkView.Wide(mark) : 0, _ruler.Wide(held, FamilyType.Caption));
        var marked = up || says || (!failed && mark != StreamMark.Pause && StreamArrangement.BarSays(_area.Width, name, StreamMarkView.Wide(mark), 0));
        var button = !up && !failed && StreamArrangement.BarHasButton(_area.Width, name) ? StreamWords.Button(state, usable) : StreamButton.None;

        // Rolled up the chevron that opens the bar has its room before the words do.
        var said = up
            ? StreamArrangement.Longest(
                [.. words.Select(w => _ruler.Wide(w, FamilyType.Caption))],
                FamilySpace.Within(_area.Width) - name - (2 * HeadLayout.PartGap) - FamilyShape.Icon - FamilySpace.S2 - FamilyShape.LineButton)
            : says ? 0 : -1;

        // The words say it alone; only a warning keeps its mark before them.
        _mark.Show(mark, held: up);
        _mark.Visibility = up || !says || warns ? Visibility.Visible : Visibility.Collapsed;
        _words.Text = said < 0 ? string.Empty : words[said];
        _words.Visibility = said < 0 ? Visibility.Collapsed : Visibility.Visible;
        if (_made != (button, Strings.Current))
        {
            // Made once, not on every tick of an age: a press on it is never lost.
            _made = (button, Strings.Current);
            _press.Child = Button(button);
        }

        if (_press.Child is Border tool)
        {
            // [S-22487] On a transparent card the glyph ends where the picture does.
            ToolLine.Flush(tool, _bare);
        }

        _trail.Want(_state, marked);
        _trail.Want(_press, _press.Child is not null);
        _trail.InvalidateMeasure();
        _frame.Head.InvalidateMeasure();
        return says && !up;
    }

    private TimeSpan? Aged() => _cameAt is { } at ? _clock.Elapsed - at is var age && age > TimeSpan.Zero ? age : TimeSpan.Zero : null;

    /// <summary>The picture's shape as it is turned.</summary>
    private double? Aspect => _size is { Width: > 0, Height: > 0 } size
        ? VideoStreamRules.IsSideways(_config.EffectiveRotation) ? (double)size.Height / size.Width : (double)size.Width / size.Height
        : null;

    private FrameworkElement? Button(StreamButton button) => button switch
    {
        StreamButton.Pause => ToolLine.Button(Glyphs.Pause, VideoStreamStr.VideoStream_Pause.Text(), () => SetPaused(true)),
        StreamButton.Play => ToolLine.Button(Glyphs.Play, VideoStreamStr.VideoStream_Resume.Text(), () => SetPaused(false)),
        StreamButton.Refresh => ToolLine.Button(Glyphs.Refresh, Str.Common_Refresh.Text(), RefreshNow),
        _ => null,
    };

    /// <summary>[S-1110] The words again; the picture is untouched.</summary>
    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        Render();
    }

    private static string Explain(WebUrlProblem problem) => problem switch
    {
        WebUrlProblem.UnsupportedScheme => VideoStreamStr.WidgetsC_VideoStream_OnlyHttp.Text(),
        WebUrlProblem.Credentials => VideoStreamStr.WidgetsC_VideoStream_RemoveCredentials.Text(),
        _ => WebInput.Explain(problem),
    };
}
