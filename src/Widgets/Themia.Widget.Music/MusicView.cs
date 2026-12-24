using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Music;

namespace Themia.App.Widgets;

/// <summary>
/// [S-16500] Now playing: whatever Windows is playing, from Windows' own media session (one <see cref="NowPlayingFeed"/> for
/// the whole widget; no account, no token, no per-player integration). [S-21081] A view of its own: <see cref="MusicLayout"/> says
/// which parts stand in the card's box, where and on which type step, and the view puts them there and decides nothing.
/// Event-driven: it redraws when the session says something changed; the one thing on a clock is the position, a second while a
/// track plays. [S-16509] The card lights as one item where a click opens the player; a button or the slider under the pointer
/// lights alone.
/// </summary>
internal sealed partial class MusicView : PlacedPanel, IWidgetView, IWidgetOpens, IWidgetSurfaceAware, IWidgetKeys, IWidgetTopEdge, IWidgetCorners, IWidgetInset, IWidgetGroundAware
{
    /// <summary>[S-21090] The arrangement keeps its own insets and takes them back itself on a transparent card.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-21090] The arrangement is given the whole box.</summary>
    public bool OwnsTopEdge => true;

    /// <inheritdoc />
    public CardOpen? Opens => MusicModule.Opens(_feed.Now);

    /// <summary>[S-1465] The seek slider's step on its 0..100: a tenth of a percent, a second of a track of a quarter hour.</summary>
    private const double SeekStep = 0.1;

    /// <summary>[S-21085] The side a missing cover's note is drawn at 32 from; 16 under it.</summary>
    private const double LargeNote = 96;

    private readonly NowPlayingFeed _feed;
    private readonly OpensLight _opensLight;

    /// <summary>[S-21085] The cover: the picture cropped to fill its box, over the music note on the subtle fill for a track without one.</summary>
    private readonly Border _cover = new();
    private readonly Image _picture = new() { Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly FontIcon _missing = Family.Glyph(Glyphs.Music, FamilyShape.Icon, ColourRole.TextTertiary);

    /// <summary>[S-21089] The note alone, in a box no word fits.</summary>
    private readonly FontIcon _note = Family.Glyph(Glyphs.Music, FamilyShape.Icon, ColourRole.TextTertiary);

    private readonly Dictionary<MusicSlot, TextBlock> _texts = [];

    private readonly Button _previous;
    private readonly Button _next;

    /// <summary>[S-21083] Play or pause in the accent, and as the bare glyph of the least boxes.</summary>
    private readonly Button _play;
    private readonly Button _playBare;

    /// <summary>[S-21084] The progress as it is only read: the 4 bar of a session that takes no position, and the 2 line of a small card.</summary>
    private readonly ChartBar _bar = new();
    private readonly RunningLineView _line = new();

    /// <summary>[S-1465] [S-21006] The seek slider: a drag seeks when it is let go, a click or a key at once; what the session says never moves a held thumb.</summary>
    private readonly LevelSlider _slider = new() { Step = SeekStep };

    private readonly TextRuler _ruler = new();

    /// <summary>[S-1465] Where the held thumb of the seek slider was dragged to (0..1; null: not moved yet).</summary>
    private double? _scrub;

    private bool _bare;
    private CornerRadius _corners;

    private Ticker? _ticker;

    /// <summary>The ticker subscription at the cadence the view needs now (<see cref="Ticker.Slot"/>).</summary>
    private readonly Ticker.Slot _tick = new();
    private MusicConfig _config = new();
    private IWidgetSurface? _surface;
    private CancellationTokenSource? _artwork;
    private string _artKey = string.Empty;
    private bool _preview;
    private bool _hidden;

    public MusicView(IWidgetHost host)
    {
        _feed = new NowPlayingFeed(host.Media, Present);

        // [S-1113] Media transport and its timeline keep their order and direction in every language.
        FlowDirection = FlowDirection.LeftToRight;

        foreach (var glyph in new[] { _missing, _note })
        {
            glyph.HorizontalAlignment = HorizontalAlignment.Center;
            glyph.VerticalAlignment = VerticalAlignment.Center;
        }

        _cover.Child = new Grid { Children = { _missing, _picture } };
        PictureMark.Mark(_cover);

        // Under whatever stands on it, whichever part is drawn first.
        Canvas.SetZIndex(_cover, -1);

        _slider.Moved += Seek;
        _slider.HeldChanged += HoldSeek;

        _previous = Bare(ControlsBlock.IconButton(Glyphs.Previous, MusicStr.WidgetsB_Music_Previous.Text(), () => _feed.Press(MediaTransport.Previous)));
        _next = Bare(ControlsBlock.IconButton(Glyphs.Next, MusicStr.WidgetsB_Music_Next.Text(), () => _feed.Press(MediaTransport.Next)));
        _play = ControlsBlock.IconButton(Glyphs.Play, MusicStr.WidgetsB_Music_Play.Text(), () => _feed.Press(MediaTransport.PlayPause), main: true);
        foreach (var (button, kind) in new[] { (_previous, "Button"), (_next, "Button"), (_play, "AccentButton") })
        {
            Reaching(button, kind);
        }

        _playBare = Bare(ControlsBlock.IconButton(Glyphs.Play, MusicStr.WidgetsB_Music_Play.Text(), () => _feed.Press(MediaTransport.PlayPause)));
        _opensLight = new OpensLight(this, () => Opens is not null && _surface?.EditMode != true);
    }

    /// <summary>[S-21083] A button that is its glyph alone at rest and disabled; its fill comes with the pointer.</summary>
    private static Button Bare(Button button)
    {
        button.BorderThickness = new Thickness(0);
        foreach (var state in new[] { string.Empty, "Disabled" })
        {
            button.Resources["ButtonBackground" + state] = Family.Brush(ColourRole.Clear);
        }

        return button;
    }

    /// <summary>[S-21083] A button whose clear border is pressed too: its ground and its fill stay inside the border in every state.</summary>
    private static void Reaching(Button button, string kind)
    {
        button.BackgroundSizing = BackgroundSizing.InnerBorderEdge;
        button.BorderBrush = Family.Brush(ColourRole.Clear);
        foreach (var state in new[] { "PointerOver", "Pressed", "Disabled" })
        {
            button.Resources[$"{kind}BorderBrush{state}"] = Family.Brush(ColourRole.Clear);
        }
    }

    public void Bind(IWidgetSurface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        _surface = surface;
        _preview = surface.IsPreview;
        _feed.Preview = surface.IsPreview;

        // A preview's slider looks as the real one and takes no pointer.
        _slider.IsHitTestVisible = !surface.IsPreview;
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        _feed.Attach(DispatcherQueue);
        _opensLight.Attach();

        // [S-1110] The words follow the app's language. A static event: Detach unsubscribes.
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        ApplyConfig(config);
    }

    private void OnLanguage(Locale locale) => Draw();

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as MusicConfig ?? new MusicConfig();
        _feed.Reload();
        Present();
    }

    /// <summary>[S-21090] The ground it stands on changed.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        var bare = ground == WidgetGround.Transparent;
        if (bare != _bare)
        {
            _bare = bare;
            Draw();
        }
    }

    /// <summary>[S-11883] A cover that reaches the card's edges takes its corners there.</summary>
    public void ApplyCorners(CornerRadius corners)
    {
        _corners = corners;
        Draw();
    }

    private void Draw() => Again();

    /// <summary>[S-21081] The track, the time and the box in hand put where the arrangement says; a part it leaves out is not drawn.</summary>
    protected override void Lay(double width, double height)
    {
        var now = _feed.Now;
        var position = _scrub is { } at ? MusicRules.SeekTarget(at, now.Timeline.Duration) : _feed.Position();
        var says = MusicWords.Says(now, position, _picture.Source is not null);
        var shown = PartRules.Shown(_config);
        var lay = _bare ? MusicLayout.FitBare(_config.Style, shown, says, width, height, _ruler.Wide)
            : MusicLayout.Fit(_config.Style, shown, says, width, height, _ruler.Wide);
        ShowProgress(MusicRules.Progress(position, now.Timeline.Duration), now.CanSeek);
        foreach (var spot in lay.Spots)
        {
            var part = Part(spot, now, width, height);
            if (part is Button button)
            {
                var (left, top, right, bottom) = MusicLayout.Reach(lay, spot, width, height);
                Reach(button, spot, new Thickness(left, top, right, bottom));
                Put(button, new GraphBox(spot.X - left, spot.Y - top, button.Width, button.Height));
                continue;
            }

            // The slider's thumb is a hair taller than its band: it stands on the band's middle.
            var tall = part is LevelSlider ? Math.Max(spot.Height, LevelSlider.Band) : spot.Height;
            Put(part, new GraphBox(spot.X, spot.Y + ((spot.Height - tall) / 2), spot.Width, tall));
        }

        var tip = now.HasTrack ? $"{now.Title}\n{now.Subtitle}".Trim() : now.State == MusicState.Loading ? MusicWords.Nothing(now.State, Strings.Current) : MusicRules.StatusMessage(now.State);
        ToolTipService.SetToolTip(this, tip.Length > 0 ? tip : null);
    }

    /// <summary>The element a spot is drawn by, dressed for it.</summary>
    private FrameworkElement Part(MusicSpot spot, NowPlaying now, double width, double height)
    {
        switch (spot.Slot)
        {
            case MusicSlot.Cover:
                _missing.FontSize = _missing.Width = _missing.Height = Math.Min(spot.Width, spot.Height) >= LargeNote ? FamilyShape.IconLarge : FamilyShape.Icon;
                _cover.Background = _picture.Source is null ? Family.Brush(ColourRole.Subtle) : null;
                _cover.CornerRadius = spot.Edge ? EdgeCorners(spot, width, height) : Family.Radius;
                return _cover;
            case MusicSlot.Note:
                return _note;
            case MusicSlot.Slider:
                return now.CanSeek ? _slider : _bar;
            case MusicSlot.Line:
                return _line;
            case MusicSlot.Previous:
                return Dressed(_previous, spot, Glyphs.Previous, MusicStr.WidgetsB_Music_Previous.Text(), now.CanPrevious);
            case MusicSlot.Next:
                return Dressed(_next, spot, Glyphs.Next, MusicStr.WidgetsB_Music_Next.Text(), now.CanNext);
            case MusicSlot.PlayPause:
                var playing = now.State == MusicState.Playing;
                return Dressed(spot.Bare ? _playBare : _play, spot, playing ? Glyphs.Pause : Glyphs.Play, (playing ? MusicStr.WidgetsB_Music_Pause : MusicStr.WidgetsB_Music_Play).Text(), now.CanPlayPause);
            default:
                return Words(spot);
        }
    }

    /// <summary>[S-21083] The button's ground in its spot, and round it the clear border that is pressed too.</summary>
    private static void Reach(Button button, MusicSpot spot, Thickness border)
    {
        button.BorderThickness = border;
        (button.Width, button.Height) = (border.Left + spot.Width + border.Right, border.Top + spot.Height + border.Bottom);

        // The outer corner: the ground inside the border keeps the family's.
        button.CornerRadius = new CornerRadius(FamilyShape.Radius + Math.Max(Math.Max(border.Left, border.Right), Math.Max(border.Top, border.Bottom)));
    }

    private static Button Dressed(Button button, MusicSpot spot, string glyph, string name, bool enabled)
    {
        ControlsBlock.Reglyph(button, glyph, name);
        if (AutomationProperties.GetName(button) != name)
        {
            // [S-1110] The same glyph in another language.
            ToolTipService.SetToolTip(button, name);
            AutomationProperties.SetName(button, name);
        }

        button.IsEnabled = enabled;
        return button;
    }

    private TextBlock Words(MusicSpot spot)
    {
        if (!_texts.TryGetValue(spot.Slot, out var text))
        {
            text = Family.Text(spot.Step!.Value);
            if (spot.Slot is not (MusicSlot.Title or MusicSlot.Album or MusicSlot.Player or MusicSlot.Say or MusicSlot.Hint))
            {
                Family.Figures(text);
            }

            _texts[spot.Slot] = text;
        }

        Family.Step(text, spot.Step!.Value);
        text.Text = spot.Text;
        text.Foreground = Family.Brush(spot.Role);
        text.TextWrapping = spot.Lines > 1 ? TextWrapping.WrapWholeWords : TextWrapping.NoWrap;
        text.MaxLines = spot.Lines;
        text.TextAlignment = spot.Align switch
        {
            MusicAlign.Centre => TextAlignment.Center,
            MusicAlign.End => TextAlignment.Right,
            _ => TextAlignment.Left,
        };
        return text;
    }

    /// <summary>[S-11883] The card's corners where the cover stands on them, square where it ends inside the card.</summary>
    private CornerRadius EdgeCorners(MusicSpot spot, double width, double height)
    {
        var (right, foot) = (spot.Right >= width - 0.5, spot.Bottom >= height - 0.5);
        return new CornerRadius(_corners.TopLeft, right ? _corners.TopRight : 0, right && foot ? _corners.BottomRight : 0, foot ? _corners.BottomLeft : 0);
    }

    private void ShowProgress(double done, bool seeks)
    {
        _bar.Show(done);
        _line.Show(done);
        if (seeks)
        {
            _slider.Show(done * 100, name: MusicStr.Music_Element_Bar.Text());
        }
    }

    /// <summary>[S-1465] The seek slider moved (0..100): dragged, the time follows it and it seeks when let go; a click or a key seeks now.</summary>
    private void Seek(double percent)
    {
        var fraction = Math.Clamp(percent / 100, 0, 1);
        if (_slider.Held)
        {
            _scrub = fraction;
            Draw();
            return;
        }

        _feed.Seek(MusicRules.SeekTarget(fraction, _feed.Now.Timeline.Duration));
    }

    /// <summary>[S-1465] The thumb taken or let go: let go after a drag, it seeks where it was let go; the card catches up.</summary>
    private void HoldSeek(bool held)
    {
        if (held)
        {
            _scrub = null;
            return;
        }

        if (_scrub is { } at)
        {
            _scrub = null;
            _feed.Seek(MusicRules.SeekTarget(at, _feed.Now.Timeline.Duration));
        }

        Draw();
    }

    /// <summary>Put the snapshot in hand on screen and hide or show the card.</summary>
    private void Present()
    {
        var now = _feed.Now;

        // [S-1464] Paint nothing while idle, if asked to. Never in a preview card: it always draws.
        var hide = !_preview && MusicRules.Hides(_config.HideWhenIdle, now.State);
        if (hide != _hidden)
        {
            _hidden = hide;
            _surface?.SetHidden(hide);
        }

        Draw();
        Artwork(now);
        // A render's sample stands still (its clock frozen with its feed): the picture settles.
        Resubscribe(now.State == MusicState.Playing && !_hidden && !_feed.Frozen && (PartRules.Shows(_config, MusicPart.Elapsed) || PartRules.Shows(_config, MusicPart.Bar) || PartRules.Shows(_config, MusicPart.Length)));
    }

    /// <summary>The second's tick only while a track plays and a time or the bar shows; nothing otherwise.</summary>
    private void Resubscribe(bool wanted) => _ = _tick.Set(_ticker, wanted ? TimeSpan.FromSeconds(1) : TimeSpan.Zero, Draw);

    /// <summary>[S-11321] The cover's picture: read once per track and per reading of its media properties, where a cover shows.</summary>
    private void Artwork(NowPlaying now)
    {
        var cover = PartRules.Shows(_config, MusicPart.Cover);
        if (!cover || !now.HasTrack)
        {
            _artwork?.Cancel();
            ShowArt(null, string.Empty);
            return;
        }

        // A preview card (the add page's picture, a render) reads no picture of the machine's: its sample brings its own.
        var key = MusicWords.ArtKey(now);
        if (key != _artKey && !_feed.Frozen && !_preview)
        {
            _ = LoadAsync(key);
        }
    }

    private async Task LoadAsync(string key)
    {
        _artwork?.Cancel();
        var cts = new CancellationTokenSource();
        _artwork = cts;
        try
        {
            var image = await _feed.ArtworkAsync(cts.Token).ConfigureAwait(true);

            // A sample shown meanwhile owns the face: the session's picture read before it never lands over it.
            if (!cts.IsCancellationRequested && !_feed.Frozen)
            {
                // Remembered even when there is none, so a track with no cover is not fetched again on every push.
                ShowArt(image, key);
            }
        }
        catch (OperationCanceledException)
        {
            // ignore: a newer track's art is already on its way.
        }
        finally
        {
            if (ReferenceEquals(_artwork, cts))
            {
                _artwork = null;
            }

            cts.Dispose();
        }
    }

    /// <summary>The picture, or the placeholder (the music note on the subtle fill) without one.</summary>
    private void ShowArt(ImageSource? image, string key)
    {
        _artKey = key;
        if (!ReferenceEquals(_picture.Source, image))
        {
            _picture.Source = image;
            Draw();
        }
    }

    /// <summary>[S-1468] Only a tile with a track takes the keyboard on a click.</summary>
    public bool WantsKeys => _feed.Now.HasTrack && !_hidden;

    /// <summary>
    /// [S-1468] The original's keys: Space or Enter play/pause, Left/Right previous/next track,
    /// Shift+Left/Right five seconds back/forward.
    /// </summary>
    public bool HandleKey(WidgetKey key)
    {
        var now = _feed.Now;
        if (!now.HasTrack)
        {
            return false;
        }

        switch (key)
        {
            case WidgetKey.Space or WidgetKey.Enter when now.CanPlayPause:
                _feed.Press(MediaTransport.PlayPause);
                return true;
            case WidgetKey.Left when now.CanPrevious:
                _feed.Press(MediaTransport.Previous);
                return true;
            case WidgetKey.Right when now.CanNext:
                _feed.Press(MediaTransport.Next);
                return true;
            case WidgetKey.ShiftLeft or WidgetKey.ShiftRight when now.CanSeek:
                var delta = key == WidgetKey.ShiftLeft ? -MusicRules.NudgeStep : MusicRules.NudgeStep;
                _feed.Seek(MusicRules.Nudge(_feed.Position(), delta, now.Timeline.Duration));
                return true;
            default:
                return false;
        }
    }

    public void Detach()
    {
        _tick.Dispose();
        _ticker = null;
        _artwork?.Cancel();
        _artwork = null;
        _feed.Dispose();
        _picture.Source = null;
        Strings.Changed -= OnLanguage;
        _artKey = string.Empty;
        _opensLight.Detach();
    }
}
