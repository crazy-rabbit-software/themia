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
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Widget.AudioVisualizer;

namespace Themia.App.Widgets;

/// <summary>
/// [S-3200] The audio visualizer: what plays and how it sounds. The title bar says what plays, the graph
/// (<see cref="SpectrumCanvas"/>, one a style) stands alone under it where <see cref="VisualizerArrangement"/> puts it.
/// <para>
/// The bands come from the host's one shared loopback capture (<see cref="IAudioCapture"/>, [S-3203]), held exactly while
/// this card can be seen: attached, in the tree, not a preview. What is playing comes from Windows' media session and, without
/// a track, the output's name, both held only while the words are on ([S-21336], [S-21337]). After a while without a sound the card
/// says so in place of both ([S-21338]); an output that cannot be captured is the message ([S-14265]).
/// </para>
/// </summary>
internal sealed partial class AudioVisualizerView : Grid, IWidgetView, IWidgetSizeAware, IWidgetSurfaceAware, IWidgetContextActions, IWidgetInset, IWidgetGroundAware
{
    private const string Scope = "visualizer";

    /// <summary>[S-21333] The title bar and the graph keep their own distances from the card's edges, on every ground.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-20164] The title bar's own commands.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => _frame.Actions;

    /// <summary>[S-21333] The title bar, which says what is playing, over the graph.</summary>
    private readonly HeadFrame _frame = new();
    private readonly Canvas _canvas = new();

    /// <summary>[S-14265] [S-21338] Why there is no spectrum (no output to listen to, nothing playing), in place of the face.</summary>
    private readonly MessageView _why = new() { IsHitTestVisible = false };

    private readonly TextRuler _ruler = new();
    private readonly IAudioCapture _capture;
    private readonly NowPlayingFeed _track;
    private readonly AudioFeed _output;
    private readonly DispatcherQueueTimer _silence;

    private AudioVisualizerConfig _config = new();
    private SpectrumCanvas _graph = new(AudioVisualizerStyle.Wave);
    private AudioVisualizerStyle _drawn = AudioVisualizerStyle.Wave;
    private WidgetArea _area;

    /// <summary>The title bar's height, 0 where it gave way or is hidden.</summary>
    private double _bar;
    private IWidgetSurface? _surface;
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
        _frame.Head.Searchable = false;
        _frame.Titled(Title);
        _frame.Least(() => MeterLayout.Body(_area.Width, _area.Height - ListEdge.Margin.Top), host);
        _frame.BodySized = Stand;
        _frame.Add(_canvas);
        _frame.Message(_why);
        _why.Hide();
        Children.Add(_frame);

        Loaded += (_, _) => Sync();
        Unloaded += (_, _) => Sync();
    }

    private static TimeSpan Clock => TimeSpan.FromMilliseconds(Environment.TickCount64);

    /// <summary>Whether a sound came within the last frames: a gap between two is a frame's fall, not silence.</summary>
    private bool Sounding => _last is { } frame && VisualizerSound.Heard(frame.Bands);

    public void Bind(IWidgetSurface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        _surface = surface;
        _preview = surface.IsPreview;
        Sync();
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _detached = false;
        _silence.Tick -= OnSilence;
        _silence.Tick += OnSilence;
        _frame.Attach(_surface);
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        ApplyConfig(config);
    }

    /// <summary>[S-1110] The words again.</summary>
    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        SayWhat();
        Lay();
    }

    /// <summary>What the title bar is called: what is playing, else what the widget is.</summary>
    private string Title() => Playing is { Title.Length: > 0 } words ? words.Title : AudioVisualizerStr.Styles_AudioVisualizer_Label.Text();

    /// <summary>[S-21336] What is playing, where the title bar is to say it.</summary>
    private VisualizerWords? Playing => PartRules.Shows(_config, VisualizerPart.Playing) ? VisualizerSound.Said(_words, _phase) : null;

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

        _frame.Show(_config.Head);
        if (_area.IsMeasured)
        {
            Stand(_frame.Size(_area));
        }

        Sync();
        Lay();
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Stand(_frame.Size(area));
    }

    private void Stand(WidgetArea slot)
    {
        _bar = _area.IsMeasured ? Math.Max(0, _area.Height - slot.Height) : 0;
        Sync();
        Lay();
    }

    public void ApplyGround(WidgetGround ground)
    {
        _ground = ground;
        _frame.Ground = ground;
        _frame.Apart = ground == WidgetGround.Transparent;
        Lay();
    }

    /// <summary>The title bar's words, and the graph where the arrangement says, in the phase the sound is in.</summary>
    private void Lay()
    {
        _frame.Retitle();
        IReadOnlyList<IReadOnlyList<MeterRun>> by = Playing is { Artist.Length: > 0 } words && Holds(words.Artist) ? [[new MeterRun(words.Artist, MeterStep.Caption, ColourRole.TextSecondary)]] : [];
        _frame.Head.Answer(by, by);
        _frame.Head.Overview(by);
        if (!_area.IsMeasured)
        {
            return;
        }

        var quiet = _phase == VisualizerPhase.Quiet;
        _canvas.Visibility = Shown(_available && !quiet);
        SayWhy(quiet);
        if (quiet)
        {
            return;
        }

        var room = new MeterRoom(_area.Width, _area.Height - ListEdge.Margin.Top, _bar, _config.Head.Place != HeadPlace.Hidden, _ground == WidgetGround.Transparent);
        var face = VisualizerArrangement.Fit(_config.Style, room);
        Canvas.SetLeft(_graph, face.Graph.X);
        Canvas.SetTop(_graph, face.Graph.Y);
        _graph.Lay(face, _last?.Bands ?? []);
    }

    /// <summary>[S-21333] The artist stands beside the whole name or not at all: in a narrow title bar the song goes first.</summary>
    private bool Holds(string artist)
        => HeadForms.IconRoom(_config.Head) + _ruler.Wide(_frame.Head.Title, FamilyType.BodyStrong) + HeadLayout.PartGap + _ruler.Wide(artist, FamilyType.Caption) <= FamilySpace.Within(_area.Width);

    /// <summary>[S-14265] [S-21338] The message in place of the face: no output to listen to, or silence, which says nothing on the wallpaper.</summary>
    private void SayWhy(bool quiet)
    {
        if (!_available)
        {
            _why.Show(StatusKind.Problem, AudioVisualizerStr.WidgetsC_Visualizer_Unavailable.Text(), shorter: [AudioVisualizerStr.WidgetsC_Visualizer_UnavailableShort.Text(), AudioVisualizerStr.WidgetsC_Visualizer_UnavailableLeast.Text()]);
        }
        else if (quiet && _ground != WidgetGround.Transparent)
        {
            _why.Show(StatusKind.Empty, Str.WidgetsB_Music_Idle.Text(), shorter: [AudioVisualizerStr.Styles_AudioVisualizer_Quiet.Text()]);
        }
        else
        {
            _why.Hide();
        }
    }

    private static Visibility Shown(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;

    // ---- what is held -------------------------------------------------------------------------------

    /// <summary>
    /// [S-3203] [S-21336] Hold the capture while the graph can be seen (never rolled up), and what is playing while it is also asked for; let go of
    /// both otherwise. The last visualizer to let go stops the capture thread. A preview holds neither.
    /// </summary>
    private void Sync()
    {
        var seen = !_detached && !_preview && IsLoaded;
        var hears = seen && !RollUps.IsUp(_config.Head);
        if (hears && _loopback is null)
        {
            _heardAt = Clock - (VisualizerSound.QuietAfter - VisualizerSound.FirstWait);
            Wait();
            _loopback = _capture.Subscribe(OnFrame, OnAvailability);
        }
        else if (!hears && _loopback is not null)
        {
            _loopback.Dispose();
            _loopback = null;
            _last = null;
            _silence.Stop();

            // Nobody listens, so nobody can say that it is quiet.
            _phase = VisualizerPhase.Sounding;
        }

        // Without a title bar nothing says it.
        Follow(seen && _bar > 0 && PartRules.Shows(_config, VisualizerPart.Playing));
        SayWhat();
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

    /// <summary>[S-21336] [S-21337] What the title bar says now.</summary>
    private void SayWhat()
    {
        if (!_following)
        {
            return;
        }

        var next = VisualizerSound.Words(_track.Now, _outputName, Str.WidgetsB_Mixer_Detail_Playing.Text(), _loopback is null ? null : Sounding, _words);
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
        if (!available)
        {
            _last = null;
        }

        Lay();
    }

    public void Detach()
    {
        _detached = true;
        _silence.Tick -= OnSilence;
        Strings.Changed -= OnLanguage;
        _frame.Detach();
        Sync();
    }
}
