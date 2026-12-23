using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk;
using Themia.Widget.AudioVisualizer;

namespace Themia.App.Widgets;

/// <summary>
/// [S-3200] [S-3216] The audio visualizer: the spectrum of whatever the PC is playing, and nothing
/// else, in the style its config names; one view and one drawing (<see cref="SpectrumCanvas"/>) for all six.
/// [S-3212] The waveform style draws the frame's trace instead of its bands; it holds the same capture.
/// [S-6005] A style change swaps the drawing for one of the new style; the capture stays held.
/// <para>
/// The bars come from the one shared loopback capture (the host's, <see cref="IAudioCapture"/>, [S-3203]),
/// held exactly while this tile can be seen: attached, in the tree, not a preview. Game mode
/// detaches every widget, so it lets go too. In silence the bars rest on a flat baseline
/// ([S-3206]); a device the capture cannot reach keeps that baseline, disabled, and says so in the compact
/// line over it ([S-3204], [S-14265]).
/// </para>
/// </summary>
internal sealed partial class AudioVisualizerView : Grid, IWidgetView, IWidgetSizeAware, IWidgetSurfaceAware, IWidgetTopEdge, IWidgetInset
{
    /// <summary>[S-20056] The spectrum is the card's box, its first and last band whole.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-5700] It owns its top edge: the spectrum is drawn to the card's edges.</summary>
    public bool OwnsTopEdge => true;

    private const string Scope = "visualizer";

    private AudioVisualizerStyle _style;
    private SpectrumCanvas _bars;
    private WidgetArea _area;
    private bool _available = true;

    /// <summary>
    /// [S-14265] [S-18670] Why the spectrum cannot be drawn (no output to listen to): the message in the problem tone in place
    /// of the plot (owner, 2026-12-10, WR-44: "it should show a separate base design of the error message").
    /// </summary>
    private readonly MessageView _why = new();

    /// <summary>The newest frame drawn, so a new style's drawing starts from it rather than from nothing.</summary>
    private AudioFrame? _last;

    private DispatcherQueue? _queue;
    private readonly IAudioCapture _capture;
    private IDisposable? _loopback;
    private AudioFrame? _pending;
    private int _drawQueued;
    private bool _detached = true;
    private bool _preview;

    public AudioVisualizerView(IWidgetHost host)
    {
        _capture = host.Loopback;
        _style = AudioVisualizerStyle.Bars;
        _bars = new SpectrumCanvas(_style, available: true);

        // [S-1113] A spectrum is an axis (low to high), not text: left to right in every language.
        FlowDirection = Microsoft.UI.Xaml.FlowDirection.LeftToRight;

        Children.Add(_bars);

        // [S-14265] It owns its top edge: the message is laid in its whole box.
        _why.Margin = default;
        _why.IsHitTestVisible = false;
        _why.Hide();
        Children.Add(_why);

        Loaded += (_, _) => SyncCapture();
        Unloaded += (_, _) => SyncCapture();
    }

    public void Bind(IWidgetSurface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        _preview = surface.IsPreview;
        SyncCapture();
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _detached = false;
        _queue = DispatcherQueue;
        ApplyConfig(config);
        SyncCapture();
    }

    /// <summary>[S-3216] [S-6005] The style is the only setting: a new one replaces the drawing, laid out for the tile at once.</summary>
    public void ApplyConfig(WidgetConfig config)
    {
        var style = (config as AudioVisualizerConfig)?.Style ?? AudioVisualizerStyle.Bars;
        if (style == _style)
        {
            return;
        }

        _style = style;
        Redraw();
    }

    /// <summary>A new drawing for the style and the availability, laid out for the tile at once, from the newest frame.</summary>
    private void Redraw()
    {
        // [S-14265] Unavailable, the message stands in the spectrum's place.
        var next = new SpectrumCanvas(_style, _available) { Visibility = _available ? Visibility.Visible : Visibility.Collapsed };
        Children[Children.IndexOf(_bars)] = next;
        _bars = next;
        _bars.Arrange(VisualizerLayout.Plan(_area, _style));

        if (_available && _last is { } frame)
        {
            _bars.SetFrame(frame);
        }
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        _bars.Arrange(VisualizerLayout.Plan(area, _style));

        // [S-20870] Another width, another count of bars: the newest frame is grouped for it at once.
        if (_available && _last is { } frame)
        {
            _bars.SetFrame(frame);
        }
    }

    /// <summary>
    /// [S-3203] Hold the capture while the bars can be seen, and let it go otherwise; the last tile
    /// to let go stops the capture thread.
    /// </summary>
    private void SyncCapture()
    {
        var wanted = !_detached && !_preview && IsLoaded;

        if (wanted && _loopback is null)
        {
            _loopback = _capture.Subscribe(OnFrame, OnAvailability);
        }
        else if (!wanted && _loopback is not null)
        {
            _loopback.Dispose();
            _loopback = null;
            _last = null;
            _bars.Clear();
        }
    }

    /// <summary>On the capture thread: keep the newest frame, and queue one draw if none is waiting.</summary>
    private void OnFrame(AudioFrame frame)
    {
        Volatile.Write(ref _pending, frame);

        if (Interlocked.Exchange(ref _drawQueued, 1) == 0 && _queue?.TryEnqueue(DrawFrame) != true)
        {
            Interlocked.Exchange(ref _drawQueued, 0);
        }
    }

    private void DrawFrame()
    {
        Interlocked.Exchange(ref _drawQueued, 0);

        if (_loopback is not null && Volatile.Read(ref _pending) is { } frame)
        {
            _last = frame;
            _bars.SetFrame(frame);
        }
    }

    /// <summary>On the capture thread: whether the output device can be captured. Drawn on the UI thread.</summary>
    private void OnAvailability(bool available)
    {
        if (_queue?.TryEnqueue(() => ShowAvailability(available)) != true)
        {
            Log.Debug(Scope, "an availability change arrived with no dispatcher to draw it on");
        }
    }

    /// <summary>
    /// [S-3204] [S-1940] While the device cannot be reached: the idle baseline in the disabled fill, the
    /// reason on hover; the spectrum comes back in the accent when the worker reaches it.
    /// </summary>
    private void ShowAvailability(bool available)
    {
        if (_detached)
        {
            return;
        }

        if (!available)
        {
            _last = null;
        }

        var reason = available ? null : AudioVisualizerStr.WidgetsC_Visualizer_Unavailable.Text();
        UnavailableLook.Say(this, reason);
        if (reason is null)
        {
            _why.Hide();
        }
        else
        {
            _why.Show(StatusKind.Problem, Glyphs.Visualizer, reason);
        }

        _bars.Visibility = reason is null ? Visibility.Visible : Visibility.Collapsed;

        if (available != _available)
        {
            _available = available;
            Redraw();
        }

        if (!available)
        {
            _bars.Clear();
        }
    }

    public void Detach()
    {
        _detached = true;
        SyncCapture();
        _queue = null;
    }
}
