using System.Diagnostics;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml;
using Themia.App.Services.Web;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Core.Model;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.VideoStream;

namespace Themia.App.Widgets;

/// <summary>
/// [S-1312]/[S-1313] The camera's optional chrome on the picture base ([S-18710]): the status chip is the base's chip, and the
/// hover strip the base's foot item in the thin row over the picture's foot, shown under the pointer and with the keyboard
/// focus (its lead the state's glyph in the dot's role, the state and the frame's age, the resolution and rate after it, and
/// Pause, Rotate and Refresh as its controls). What shows when is <see cref="StreamChromeRules"/>' (the widget's data); the
/// drawing is the base's.
/// <para>
/// Everything here is driven by events — a frame, a phase change, the pointer, a resize. The one
/// timer is the shared ticker at one second, subscribed only while the item with the frame's age
/// is on screen, so an unwatched camera wakes nothing.
/// </para>
/// </summary>
internal sealed partial class VideoStreamView
{
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly FrameRateMeter _rate = new();

    private WidgetArea _area;
    private StreamChrome _chrome;
    private Ticker? _ticker;
    private readonly TickLease _ageTick = new();

    /// <summary>Failures in a row since the last frame: the "reconnecting 3" of the status.</summary>
    private int _reconnects;

    private FrameFacts _facts;
    private StreamTransport _transport = StreamTransport.Unsupported;

    // ---- IWidgetSizeAware ------------------------------------------------------------------------

    /// <summary>The card's slot: only the decode size follows it ([S-11208]).</summary>
    public void ApplySize(WidgetArea area)
    {
        _area = area;
        UpdateTarget();
        Render();
    }

    // ---- inputs --------------------------------------------------------------------------------

    private void OnPointerEntered(object sender, PointerRoutedEventArgs e) => RenderChrome();

    private void OnPointerGone(object sender, PointerRoutedEventArgs e) => RenderChrome();

    /// <summary>[S-1313] A frame arrived: count it for the rate and remember what the camera sent.</summary>
    private void NoteFrame(FrameFacts facts)
    {
        _facts = facts;
        _transport = facts.Transport;
        _reconnects = 0;
        _rate.Add(_clock.Elapsed);

        if (_view.Revealed || _chrome.StatusChip)
        {
            RenderChrome();
        }
    }

    private void NotePhase(StreamPhase phase)
    {
        if (phase == StreamPhase.Retrying)
        {
            _reconnects++;
        }
        else if (phase == StreamPhase.Live)
        {
            _reconnects = 0;
        }
    }

    /// <summary>A new connection: nothing measured about the old one applies to it.</summary>
    private void ForgetFrames()
    {
        _rate.Reset();
        _facts = default;
        _transport = StreamTransport.Unsupported;
    }

    // ---- drawing --------------------------------------------------------------------------------

    private void RenderChrome()
    {
        if (_detached)
        {
            return;
        }

        _chrome = StreamChromeRules.Chrome(PartRules.Shows(_config, VideoStreamPart.Controls), PartRules.Shows(_config, VideoStreamPart.Status));
        var configured = _config.ResolvedUrl.IsValid;
        var live = _phase == StreamPhase.Live && !_config.Paused && (_session is not null || _still);
        var status = _config.Paused ? VideoStreamStr.WidgetsC_VideoStream_Status_Paused.Text() : StreamChromeRules.Status(live, _reconnects, _config.EffectiveRefreshSeconds);
        var dot = StreamChromeRules.DotRole(live, _config.Paused);

        var title = live && _rate.Last is { } last ? $"{status} · {StreamChromeRules.FrameAge(_clock.Elapsed - last)}" : status;
        var details = _chrome.HoverDetails && live ? Details() : string.Empty;

        // [S-20884] [S-20887] The foot at the card's size: a new card's before it has one.
        var width = _area.IsMeasured ? _area.Width : VideoStreamSizing.Natural.Width;
        var height = _area.IsMeasured ? _area.Height : VideoStreamSizing.Natural.Height;
        var foot = StreamChromeRules.Foot(width, status, live ? $"{status} · {StreamChromeRules.FrameAge(TimeSpan.Zero)}" : status, title, details);
        var spec = StreamChromeRules.Spec(_chrome);
        spec = spec.Item is null || foot is null ? spec with { Item = null } : spec.Banded(width, height, VideoStreamSizing.Still);
        if (spec != _view.Spec)
        {
            _view.Use(spec);
        }

        // [S-1312] [S-18712] The chip: the user's choice, and only once there is a stream to describe; never over the message,
        // which says the state itself ([S-1314]).
        var transport = StreamChromeRules.Transport(_transport);
        _view.Chip(_chrome.StatusChip && configured
            ? new PictureChip(transport.Length > 0 && live ? $"{status} · {transport}" : status, dot)
            : null);

        // [S-1312] [S-18713] The hover item: the state and the frame's age, the details after it, the three controls.
        var item = _chrome.HoverStrip && configured;
        var shown = item && _view.Revealed;
        if (item && foot is { } says && spec.Item is not null)
        {
            var buttons = _chrome.HoverDetails && PictureSpec.FootPressed(height) ? says.Controls : 0;
            _view.ShowItem(new Item("stream", says.Title, says.Lead ? new ItemLead(VideoStreamModule.Glyph, dot) : null, says.Details, Tooltip: details.Length > 0 ? $"{title} · {details}" : title)
            {
                Controls = ItemControls.Kept(Controls(), buttons),
            });
        }
        else
        {
            _view.ShowItem(null);
        }

        // The age counts up while it is on screen, and only then.
        var ticking = StreamChromeRules.AgeTicks(shown, live, _still);
        if (_ticker is { } ticker)
        {
            _ageTick.Want(ticking, () => ticker.Subscribe(TimeSpan.FromSeconds(1), RenderChrome));
        }
        else
        {
            _ageTick.Dispose();
        }
    }

    /// <summary>
    /// [S-1312] [S-18690] The item's controls, the context menu's handlers: Pause or Resume (the primary), Rotate and Refresh; on a
    /// small face Rotate goes first (it is a setting too).
    /// </summary>
    private IReadOnlyList<ItemControl> Controls()
        => StreamChromeRules.ItemControls(_config.Paused, () => SetPaused(!_config.Paused), Rotate, RefreshNow);

    /// <summary>"1280×720 · 10 fps"; a rate only for an open MJPEG stream, where it means something.</summary>
    private string Details()
    {
        var size = StreamChromeRules.Resolution(_facts.SourceWidth, _facts.SourceHeight);
        var rate = _transport == StreamTransport.Mjpeg && _config.EffectiveRefreshSeconds == VideoStreamRules.LiveRefreshSeconds
            ? StreamChromeRules.Rate(_rate.Rate)
            : string.Empty;

        return string.Join(" · ", new[] { size, rate }.Where(part => part.Length > 0));
    }

    private void StopChrome()
    {
        _ageTick.Dispose();
        _view.Chip(null);
        _view.ShowItem(null);
    }
}
