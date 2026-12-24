using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Parts;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.AudioVisualizer;

namespace Themia.App.Widgets;

/// <summary>
/// [S-3200] The audio visualizer: what plays and how it sounds. The words and the graph stand where
/// <see cref="VisualizerArrangement"/> puts them; the graph is <see cref="SpectrumCanvas"/>, one a style.
/// <para>
/// The bands come from the host's one shared loopback capture (<see cref="IAudioCapture"/>, [S-3203]), held exactly while
/// this card can be seen: attached, in the tree, not a preview. What is playing comes from Windows' media session and, without
/// a track, the output's name, both held only while the words are on ([S-21336], [S-21337]). After a while without a sound the card
/// says so in place of both ([S-21338]); an output that cannot be captured is the message ([S-14265]).
/// </para>
/// </summary>
internal sealed partial class AudioVisualizerView : Grid, IWidgetView, IWidgetSizeAware, IWidgetSurfaceAware, IWidgetTopEdge, IWidgetInset, IWidgetGroundAware
{
    private const string Scope = "visualizer";

    /// <summary>[S-21333] The words and the graph keep their own distances from the card's edges, on every ground.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-5700] It owns its top edge: a wave runs to the card's edges.</summary>
    public bool OwnsTopEdge => true;

    private readonly Canvas _canvas = new();
    private readonly TextBlock _title = Family.Text(FamilyType.BodyStrong);
    private readonly TextBlock _artist = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly TextBlock _quiet = Family.Text(FamilyType.Caption, ColourRole.TextTertiary);
    private readonly Border _line = new() { Background = Family.Brush(ColourRole.TextTertiary), Width = FamilySpace.S3, Height = FamilyShape.Stroke, CornerRadius = Family.Round(FamilySpace.S3, FamilyShape.Stroke) };

    /// <summary>[S-14265] Why there is no spectrum (no output to listen to), in place of the face.</summary>
    private readonly MessageView _why = new() { Margin = default, IsHitTestVisible = false };

    private readonly IAudioCapture _capture;
    private readonly NowPlayingFeed _track;
    private readonly AudioFeed _output;
    private readonly DispatcherQueueTimer _silence;

    private AudioVisualizerConfig _config = new();
    private SpectrumCanvas _graph = new(AudioVisualizerStyle.Wave);
    private AudioVisualizerStyle _drawn = AudioVisualizerStyle.Wave;
    private WidgetArea _area;
    private WidgetGround _ground;
    private VisualizerWords? _words;
    private string? _outputName;

    /// <summary>The newest frame, so a new size or style starts from it rather than from nothing.</summary>
    private AudioFrame? _last;

    /// <summary>When a sound was last heard, in the PC's running time.</summary>
    private TimeSpan _heardAt;

    private VisualizerPhase _phase;
    private bool _available = true;

    private IDisposable? _loopback;
    private AudioFrame? _pending;
    private int _drawQueued;
    private bool _detached = true;
    private bool _preview;
    private bool _following;

    public AudioVisualizerView(IWidgetHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        _capture = host.Loopback;
        _track = new NowPlayingFeed(host.Media, SayWhat);
        _output = new AudioFeed(host.Audio, OnOutput);
        _silence = DispatcherQueue.CreateTimer();
        _silence.IsRepeating = false;

        _canvas.Children.Add(_graph);
        _canvas.Children.Add(_title);
        _canvas.Children.Add(_artist);
        _canvas.Children.Add(_quiet);
        _canvas.Children.Add(_line);
        Children.Add(_canvas);
        _why.Hide();
        Children.Add(_why);

        Loaded += (_, _) => Sync();
        Unloaded += (_, _) => Sync();
    }

    private static TimeSpan Clock => TimeSpan.FromMilliseconds(Environment.TickCount64);

    /// <summary>Whether a sound came within the last frames: a gap between two is a frame's fall, not silence.</summary>
    private bool Sounding => _last is { } frame && VisualizerSound.Heard(frame.Bands);

    public void Bind(IWidgetSurface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        _preview = surface.IsPreview;
        Sync();
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _detached = false;
        _silence.Tick -= OnSilence;
        _silence.Tick += OnSilence;
        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as AudioVisualizerConfig ?? new AudioVisualizerConfig();
        if (_config.Style != _drawn)
        {
            // [S-6005] Another style is another drawing, laid at once from the newest frame; the capture stays held.
            _drawn = _config.Style;
            var next = new SpectrumCanvas(_drawn);
            _canvas.Children[_canvas.Children.IndexOf(_graph)] = next;
            _graph = next;
        }

        Sync();
        Lay();
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Lay();
    }

    public void ApplyGround(WidgetGround ground)
    {
        _ground = ground;
        Lay();
    }

    /// <summary>Put every part where the arrangement says, in the phase the sound is in.</summary>
    private void Lay()
    {
        if (!_area.IsMeasured)
        {
            return;
        }

        var quiet = _phase == VisualizerPhase.Quiet;
        _canvas.Visibility = Shown(_available);
        _graph.Visibility = Shown(!quiet);
        if (quiet)
        {
            _title.Visibility = _artist.Visibility = Visibility.Collapsed;
            LayQuiet();
            return;
        }

        _quiet.Visibility = _line.Visibility = Visibility.Collapsed;
        var face = VisualizerArrangement.For(_config.Style, _area.Width, _area.Height, PartRules.Shows(_config, VisualizerPart.Playing) && _words is not null);
        SetLeft(_graph, face.Graph);
        _graph.Lay(face, _last?.Bands ?? []);
        LayWords(face);
    }

    private void LayWords(VisualizerFace face)
    {
        _title.Visibility = Shown(face.Title.Shown);
        _artist.Visibility = Shown(face.Artist.Shown);
        if (!face.Title.Shown || _words is not { } words)
        {
            return;
        }

        Family.Step(_title, face.TitleStep);
        Family.Step(_artist, face.ArtistStep);
        _title.Text = words.Title;
        _artist.Text = face.Album ? words.ArtistAndAlbum : words.Artist;
        if (!face.OneLine)
        {
            Place(_title, face.Title);
            Place(_artist, face.Artist);
            return;
        }

        // One line: the name as wide as it is, the artist after it in what is left. The name never gives way.
        var (name, by) = (Math.Min(WidthOf(_title), face.Title.Width), WidthOf(_artist));
        var left = face.Title.Width - name - FamilySpace.ColumnGap;
        _artist.Visibility = Shown(by > 0 && left >= Math.Min(by, VisualizerArrangement.LeastArtist));
        Place(_title, face.Title with { Width = name });
        Place(_artist, new VisualizerBox(
            face.Title.X + name + FamilySpace.ColumnGap,
            Math.Floor(face.Title.Y + ((face.Title.Height - face.ArtistStep.LineHeight) / 2)),
            Math.Min(by, left),
            face.Artist.Height));
    }

    /// <summary>[S-21338] Silence: a few quiet words, a line where none stand, and nothing at all on the wallpaper.</summary>
    private void LayQuiet()
    {
        var says = VisualizerArrangement.Quiet(_area.Width);
        var inset = VisualizerArrangement.Inset(_area.Width, _area.Height);
        var room = Math.Max(0, _area.Width - (2 * inset));
        _quiet.Text = says == VisualizerQuiet.Sentence ? Str.WidgetsB_Music_Idle.Text() : AudioVisualizerStr.Styles_AudioVisualizer_Quiet.Text();
        if (says == VisualizerQuiet.Word && WidthOf(_quiet) > room)
        {
            says = VisualizerQuiet.Line;
        }
        else if (says == VisualizerQuiet.Sentence && WidthOf(_quiet) > room)
        {
            _quiet.Text = AudioVisualizerStr.Styles_AudioVisualizer_Quiet.Text();
        }

        var seen = _ground != WidgetGround.Transparent;
        _quiet.Visibility = Shown(seen && says != VisualizerQuiet.Line);
        _line.Visibility = Shown(seen && says == VisualizerQuiet.Line);
        var top = says == VisualizerQuiet.Sentence ? VisualizerArrangement.QuietTop(_area.Height) : Math.Floor((_area.Height - FamilyType.Caption.LineHeight) / 2);
        _quiet.TextAlignment = says == VisualizerQuiet.Word ? TextAlignment.Center : TextAlignment.Start;
        Place(_quiet, new VisualizerBox(inset, top, room, FamilyType.Caption.LineHeight));
        Canvas.SetLeft(_line, Math.Floor((_area.Width - _line.Width) / 2));
        Canvas.SetTop(_line, Math.Floor((_area.Height - _line.Height) / 2));
    }

    private static Visibility Shown(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;

    private static double WidthOf(TextBlock text)
    {
        if (text.Text.Length == 0)
        {
            return 0;
        }

        text.Width = double.NaN;
        var was = text.Visibility;
        text.Visibility = Visibility.Visible;
        text.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        // Read while it is visible: a collapsed element's desired size is 0.
        var wide = Math.Ceiling(text.DesiredSize.Width);
        text.Visibility = was;
        return wide;
    }

    private static void Place(TextBlock text, VisualizerBox box)
    {
        text.Width = Math.Max(0, box.Width);
        SetLeft(text, box);
    }

    private static void SetLeft(UIElement part, VisualizerBox box)
    {
        Canvas.SetLeft(part, box.X);
        Canvas.SetTop(part, box.Y);
    }

    // ---- what is held -------------------------------------------------------------------------------

    /// <summary>
    /// [S-3203] [S-21336] Hold the capture while the card can be seen, and what is playing while it is also asked for; let go of
    /// both otherwise. The last visualizer to let go stops the capture thread. A preview holds neither.
    /// </summary>
    private void Sync()
    {
        var seen = !_detached && !_preview && IsLoaded;
        if (seen && _loopback is null)
        {
            _heardAt = Clock - (VisualizerSound.QuietAfter - VisualizerSound.FirstWait);
            Wait();
            _loopback = _capture.Subscribe(OnFrame, OnAvailability);
        }
        else if (!seen && _loopback is not null)
        {
            _loopback.Dispose();
            _loopback = null;
            _last = null;
            _silence.Stop();
        }

        Follow(seen && PartRules.Shows(_config, VisualizerPart.Playing));
    }

    private void Follow(bool wanted)
    {
        if (wanted == _following)
        {
            return;
        }

        _following = wanted;
        if (wanted)
        {
            _track.Attach(DispatcherQueue);
            _track.Reload();
            _output.Want(new AudioWant(null, Sessions: false));
            return;
        }

        _track.Dispose();
        _output.Dispose();
        _outputName = null;
        _words = null;
    }

    private void OnOutput(AudioSnapshot snapshot)
    {
        if (snapshot.Output?.Name is var name && name != _outputName)
        {
            _outputName = name;
            SayWhat();
        }
    }

    /// <summary>[S-21336] [S-21337] What stands beside the graph now.</summary>
    private void SayWhat()
    {
        if (!_following)
        {
            return;
        }

        var next = VisualizerSound.Words(_track.Now, _outputName, Str.WidgetsB_Mixer_Detail_Playing.Text(), Sounding, _words);
        if (next != _words)
        {
            _words = next;
            Lay();
        }
    }

    /// <summary>On the capture thread: keep the newest frame, and queue one draw if none is waiting.</summary>
    private void OnFrame(AudioFrame frame)
    {
        Volatile.Write(ref _pending, frame);
        if (Interlocked.Exchange(ref _drawQueued, 1) == 0 && !DispatcherQueue.TryEnqueue(DrawFrame))
        {
            Interlocked.Exchange(ref _drawQueued, 0);
        }
    }

    private void DrawFrame()
    {
        Interlocked.Exchange(ref _drawQueued, 0);
        if (_loopback is null || Volatile.Read(ref _pending) is not { } frame)
        {
            return;
        }

        var was = Sounding;
        _last = frame;
        if (Sounding)
        {
            _heardAt = Clock;
            Turn(VisualizerPhase.Sounding);
            Wait();
        }

        _graph.Draw(frame.Bands);
        if (was != Sounding)
        {
            // A player that stopped keeps its track until the card is quiet; one that starts without a track says so now.
            SayWhat();
        }
    }

    /// <summary>[S-21338] Look again when the card would turn quiet; frames that come meanwhile do not touch the timer.</summary>
    private void Wait()
    {
        if (_silence.IsRunning)
        {
            return;
        }

        var left = VisualizerSound.QuietAfter - (Clock - _heardAt);
        _silence.Interval = left > TimeSpan.Zero ? left : TimeSpan.FromMilliseconds(Spectrum.FrameMs);
        _silence.Start();
    }

    private void OnSilence(DispatcherQueueTimer sender, object args)
    {
        if (_loopback is null)
        {
            return;
        }

        if (VisualizerSound.Phase(Clock - _heardAt) == VisualizerPhase.Quiet)
        {
            Turn(VisualizerPhase.Quiet);
        }
        else
        {
            Wait();
        }
    }

    private void Turn(VisualizerPhase phase)
    {
        if (phase != _phase)
        {
            _phase = phase;
            Lay();
        }
    }

    /// <summary>On the capture thread: whether the output device can be captured. Drawn on the UI thread.</summary>
    private void OnAvailability(bool available)
    {
        if (!DispatcherQueue.TryEnqueue(() => ShowAvailability(available)))
        {
            Log.Debug(Scope, "an availability change arrived with no dispatcher to draw it on");
        }
    }

    /// <summary>[S-3204] [S-14265] While the device cannot be reached: the reason in place of the face, until the worker reaches it.</summary>
    private void ShowAvailability(bool available)
    {
        if (_detached)
        {
            return;
        }

        _available = available;
        var reason = available ? null : AudioVisualizerStr.WidgetsC_Visualizer_Unavailable.Text();
        UnavailableLook.Say(this, reason);
        if (reason is null)
        {
            _why.Hide();
        }
        else
        {
            _last = null;
            _why.Show(StatusKind.Problem, Glyphs.Visualizer, reason, shorter: [AudioVisualizerStr.WidgetsC_Visualizer_UnavailableShort.Text(), AudioVisualizerStr.WidgetsC_Visualizer_UnavailableLeast.Text()]);
        }

        Lay();
    }

    public void Detach()
    {
        _detached = true;
        _silence.Tick -= OnSilence;
        Sync();
    }
}
