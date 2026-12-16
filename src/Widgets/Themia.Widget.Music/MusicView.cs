using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Music;
using Windows.Foundation;

namespace Themia.App.Widgets;

/// <summary>
/// [S-16500] Now playing: whatever Windows is playing, from Windows' own media session (one <see cref="NowPlayingFeed"/> for
/// the whole widget; no account, no token, no per-player integration). [S-16518] The Side cover and the Strip are one item of
/// the bases (<see cref="MusicFace"/>, drawn by an <see cref="ItemFace"/>: the row item, the thin row); Stacked, Full art and a
/// cover alone are drawn by its own face (<see cref="Face"/>) where <see cref="MusicPlan"/> lays them: the cover, the title, the artist and album, the progress line (the elapsed time, the
/// seek bar, the length) and the transport, each shown or hidden on its own, in the style chosen. Event-driven: it redraws
/// when the session says something changed; the one thing on a clock is the position, a second while a track plays.
/// [S-16509] The face is one item, edge to edge, that lights where a click opens the player (WR-13); a button or the bar
/// under the pointer lights alone.
/// </summary>
internal sealed partial class MusicView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware, IWidgetKeys, IWidgetTopEdge, IWidgetCorners, IWidgetSizeAware
{
    /// <summary>
    /// [S-5700] The plan's face owns its top edge: it lays the inset on every side itself (Full art's art reaches the edge).
    /// [S-16518] The item on its base stands under the card's top inset as every item does.
    /// </summary>
    public bool OwnsTopEdge => !_onBase;

    /// <inheritdoc />
    public CardOpen? Opens => MusicModule.Opens(_feed.Now);

    /// <summary>[S-16509] The face's one item: the card from edge to edge.</summary>
    private readonly Border _item = new();
    private readonly Face _face;

    /// <summary>[S-16509] The item's fill: over the art, under the texts.</summary>
    private readonly Border _light = new() { IsHitTestVisible = false };

    private readonly Border _cover = new();
    private readonly FontIcon _placeholder;
    private readonly Image _picture = new() { Stretch = Stretch.UniformToFill, Visibility = Visibility.Collapsed };
    private readonly Border _scrim = new() { IsHitTestVisible = false };
    private readonly LinearGradientBrush _scrimFill = new() { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };

    private readonly TextBlock _title = Family.Text(FamilyType.BodyStrong, ColourRole.TextPrimary);
    private readonly TextBlock _subtitle = Family.Text(FamilyType.Body, ColourRole.TextSecondary);
    private readonly TextBlock _elapsed = Family.Text(FamilyType.Caption, ColourRole.TextTertiary);
    private readonly TextBlock _slash = Family.Text(FamilyType.Caption, ColourRole.TextTertiary, "/");
    private readonly TextBlock _length = Family.Text(FamilyType.Caption, ColourRole.TextTertiary);
    private readonly MusicSeekBar _bar = new();
    private readonly Button _previous;
    private readonly Button _playPause;
    private readonly Button _next;
    private readonly NowPlayingFeed _feed;

    /// <summary>[S-16518] The Side cover and the Strip: one item on its base.</summary>
    private readonly ItemFace _itemFace;
    private readonly OpensLight _opensLight;

    /// <summary>[S-16518] The cover in the item's lead: the placeholder glyph on the control fill, the picture over it.</summary>
    private readonly Border _leadCover = new();
    private readonly Image _leadPicture = new() { Stretch = Stretch.UniformToFill, Visibility = Visibility.Collapsed };
    private readonly FontIcon _leadPlaceholder;

    /// <summary>[S-16518] Whether the style and the set are drawn on the item bases now.</summary>
    private bool _onBase;

    /// <summary>[S-1465] The seek slider's thumb is held, and where it was dragged to (0..1; null: not moved yet).</summary>
    private bool _seekHeld;
    private double? _scrub;

    private Ticker? _ticker;

    /// <summary>The ticker subscription at the cadence the view needs now (<see cref="Ticker.Slot"/>).</summary>
    private readonly Ticker.Slot _tick = new();
    private MusicConfig _config = new();
    private IWidgetSurface? _surface;
    private CancellationTokenSource? _artwork;
    private string _artKey = string.Empty;
    private CornerRadius _corners;
    private long _scrimColour;
    private (SolidColorBrush Brush, long Token)? _scrimWatch;
    private bool _preview;
    private bool _hidden;

    // [S-16509] The pointer: over the item, over one of its controls, pressing it; whether the item lights at all.
    private bool _pointed;
    private bool _onControl;
    private bool _pressed;
    private bool _lit;

    public MusicView(IWidgetHost host)
    {
        _feed = new NowPlayingFeed(host.Media, Present);

        // [S-1113] Media transport and its timeline keep their order and direction in every language.
        FlowDirection = FlowDirection.LeftToRight;

        _placeholder = Family.Glyph(Glyphs.Music, FamilyShape.IconLarge, ColourRole.TextTertiary);
        _placeholder.HorizontalAlignment = HorizontalAlignment.Center;
        _placeholder.VerticalAlignment = VerticalAlignment.Center;
        // The picture is an Image, not a brush: a brush drawn large was decoded again frame after frame and never stood still.
        _cover.Child = new Grid { Children = { _placeholder, _picture } };

        // [S-16514] A picture filling its box: where it is the card's band (Full art, a cover alone) it is the face's edges.
        PictureMark.Mark(_cover);
        _cover.Background = Family.Brush(ColourRole.Control);
        _scrim.Background = _scrimFill;

        foreach (var text in new[] { _title, _subtitle })
        {
            text.TextTrimming = TextTrimming.CharacterEllipsis;
            text.TextWrapping = TextWrapping.NoWrap;
        }


        // [S-16510] The times stand in their template's box (WR-15): the elapsed time at its start, the length at its end.
        _elapsed.TextAlignment = TextAlignment.Left;
        _length.TextAlignment = TextAlignment.Right;
        HoldMark.Mark(_elapsed);
        HoldMark.Mark(_length);

        _previous = ControlsBlock.IconButton(Glyphs.Previous, MusicStr.WidgetsB_Music_Previous.Text(), () => _feed.Press(MediaTransport.Previous));
        _playPause = ControlsBlock.IconButton(Glyphs.Play, MusicStr.WidgetsB_Music_Play.Text(), () => _feed.Press(MediaTransport.PlayPause), main: true);
        _next = ControlsBlock.IconButton(Glyphs.Next, MusicStr.WidgetsB_Music_Next.Text(), () => _feed.Press(MediaTransport.Next));

        _face = new Face(this);
        _face.Add(MusicSlot.Cover, _cover, scaled: false);
        _face.Add(MusicSlot.Scrim, _scrim, scaled: false);
        _face.Children.Add(_light);
        _face.Add(MusicSlot.Title, _title);
        _face.Add(MusicSlot.Subtitle, _subtitle);
        _face.Add(MusicSlot.Elapsed, _elapsed);
        _face.Add(MusicSlot.Slash, _slash);
        _face.Add(MusicSlot.Length, _length);
        _face.Add(MusicSlot.Bar, _bar);
        _face.Add(MusicSlot.Previous, _previous);
        _face.Add(MusicSlot.PlayPause, _playPause);
        _face.Add(MusicSlot.Next, _next);

        // [S-16509] The face is the one thing a click on it opens, the card edge to edge; its light follows the pointer, its
        // controls light alone. [S-16514] It is no item of a list (WidgetItems: a press on it is the widget's, not its
        // background's): the layout dump lists its parts, so the checks measure the face itself.
        WidgetItems.Mark(_item);
        _item.Background = Family.Brush(ColourRole.Clear);
        _item.Child = _face;
        _item.PointerEntered += (_, _) => Point(over: true);
        _item.PointerExited += (_, _) => Point(over: false);
        _item.PointerCaptureLost += (_, _) => Point(over: false);
        _item.PointerCanceled += (_, _) => Point(over: false);
        _item.AddHandler(PointerPressedEvent, new PointerEventHandler((_, _) => Press(true)), handledEventsToo: true);
        _item.AddHandler(PointerReleasedEvent, new PointerEventHandler((_, _) => Press(false)), handledEventsToo: true);
        foreach (var control in new FrameworkElement[] { _previous, _playPause, _next, _bar })
        {
            control.PointerEntered += (_, _) => OnControl(true);
            control.PointerExited += (_, _) => OnControl(false);
        }

        Children.Add(_item);

        // [S-16518] The item on its base: the cover in its lead, the card's light the item's (the base's look).
        _leadPlaceholder = Family.Glyph(Glyphs.Music, FamilyShape.Icon, ColourRole.TextTertiary);
        _leadPlaceholder.HorizontalAlignment = HorizontalAlignment.Center;
        _leadPlaceholder.VerticalAlignment = VerticalAlignment.Center;
        _leadCover.Child = new Grid { Children = { _leadPlaceholder, _leadPicture } };
        _leadCover.Background = Family.Brush(ColourRole.Control);
        _leadCover.CornerRadius = Family.Radius;
        _itemFace = new ItemFace(host);
        _itemFace.List.Lead = (_, _) => LeadCover();
        _itemFace.Visibility = Visibility.Collapsed;
        Children.Add(_itemFace);
        _opensLight = new OpensLight(this, () => _onBase && Opens is not null && _surface?.EditMode != true);

        _bar.Scrubbing += OnScrubbing;
        _bar.Committed += fraction => _feed.Seek(MusicRules.SeekTarget(fraction, _feed.Now.Timeline.Duration));
    }

    public void Bind(IWidgetSurface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        _surface = surface;
        _preview = surface.IsPreview;
        _feed.Preview = surface.IsPreview;
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        _feed.Attach(DispatcherQueue);
        _opensLight.Attach();

        // [S-16505] The scrim follows its role's colour when the theme recolours it in place.
        if (_scrimWatch is null && Family.Brush(ColourRole.Solid) is SolidColorBrush ground)
        {
            _scrimWatch = (ground, ground.RegisterPropertyChangedCallback(SolidColorBrush.ColorProperty, (_, _) => Scrim()));
        }

        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        Use(config as MusicConfig ?? new MusicConfig());
        _feed.Reload();
        Present();
    }

    /// <summary>[S-16518] Draw <paramref name="config"/>: on its base (the Side cover, the Strip), or the plan's face.</summary>
    private void Use(MusicConfig config)
    {
        _config = config;
        var shown = PartRules.Shown(config);
        _onBase = MusicFace.OnBase(config.Style, shown);
        _item.Visibility = _onBase ? Visibility.Collapsed : Visibility.Visible;
        _itemFace.Visibility = _onBase ? Visibility.Visible : Visibility.Collapsed;
        if (_onBase)
        {
            _itemFace.In(new ItemBaseOf(MusicFace.Base(config.Style)));
        }
        else
        {
            ToolTipService.SetToolTip(this, null);
            _face.Shows(config);
        }
    }

    /// <summary>[S-16518] The card's box: the item stands from its top. [S-16521] Its width says what gives way.</summary>
    public void ApplySize(WidgetArea area)
    {
        _itemFace.Size(area);
        if (!area.Width.Equals(_width))
        {
            _width = area.Width;
            ShowItem();
        }
    }

    /// <summary>[S-16521] The card's width (the last box's); NaN before the first.</summary>
    private double _width = double.NaN;

    /// <summary>[S-16518] The lead's picture: the one cover element, taken from a lead the list made before.</summary>
    private FrameworkElement LeadCover()
    {
        if (_leadCover.Parent is Panel panel)
        {
            panel.Children.Remove(_leadCover);
        }

        return _leadCover;
    }

    /// <summary>[S-16518] The track as the base's item, the held thumb's time while scrubbing ([S-1465]).</summary>
    private void ShowItem()
    {
        if (!_onBase)
        {
            return;
        }

        var now = _feed.Now;
        var shown = MusicFace.Fit(_config.Style, PartRules.Shown(_config), _width);
        var position = _scrub is { } at ? MusicRules.SeekTarget(at, now.Timeline.Duration) : _feed.Position();
        var item = MusicFace.Item(_config.Style, shown, now, position, now.CanSeek && !_preview, _actions ??= new MusicActions(
            () => _feed.Press(MediaTransport.Previous),
            () => _feed.Press(MediaTransport.PlayPause),
            () => _feed.Press(MediaTransport.Next),
            Seek,
            HoldSeek));
        ToolTipService.SetToolTip(this, item.Tooltip.Length > 0 ? item.Tooltip : null);
        _itemFace.Show(item, new ItemDraw([], MusicFace.Shape(_config.Style, shown)) { Held = MusicFace.Held(MusicPlan.TimeTemplate(now.Timeline.Duration), shown) });
    }

    private MusicActions? _actions;

    /// <summary>[S-16518] The base a style draws its item on, as the item face reads it (no tile: no tile value).</summary>
    private sealed class ItemBaseOf(Themia.Sdk.Bases.ItemBase on) : Themia.Sdk.Bases.IItemBase
    {
        public Themia.Sdk.Bases.ItemBase Base { get; set; } = on;

        public ReadoutText? TileWidest(Themia.Core.Localization.Locale locale) => null;
    }

    /// <summary>[S-1465] The seek slider moved (0..100): dragged, the time follows it and it seeks when let go; a click or a key seeks now.</summary>
    private void Seek(double percent)
    {
        var fraction = Math.Clamp(percent / 100, 0, 1);
        if (_seekHeld)
        {
            _scrub = fraction;
            ShowItem();
            return;
        }

        _feed.Seek(MusicRules.SeekTarget(fraction, _feed.Now.Timeline.Duration));
    }

    /// <summary>[S-1465] The thumb taken or let go: let go after a drag, it seeks where it was let go; the card catches up.</summary>
    private void HoldSeek(bool held)
    {
        if (held)
        {
            _seekHeld = true;
            _scrub = null;
            return;
        }

        _seekHeld = false;
        if (_scrub is { } at)
        {
            _scrub = null;
            _feed.Seek(MusicRules.SeekTarget(at, _feed.Now.Timeline.Duration));
        }

        ShowItem();
    }

    /// <summary>[S-11883] The light and the art band reach the card's edges: they take its corners.</summary>
    public void ApplyCorners(CornerRadius corners)
    {
        // The card tells it on every layout of its own: the same corners lay nothing out again (a pass that asked another).
        if (corners == _corners)
        {
            return;
        }

        _corners = corners;
        _item.CornerRadius = corners;
        _light.CornerRadius = corners;
        _face.InvalidateArrange();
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

        // [S-16508] The face stays with nothing to play (WR-10): "--" and why, every time "-:--", every button there, disabled.
        var track = now.HasTrack;
        var subtitleShown = PartRules.Shows(_config, MusicPart.Artist) || PartRules.Shows(_config, MusicPart.Album);
        var (title, subtitle) = MusicWords.Lines(now, PartRules.Shows(_config, MusicPart.Artist), PartRules.Shows(_config, MusicPart.Album), subtitleShown);
        _title.Text = title;
        _title.Foreground = Family.Brush(track ? ColourRole.TextPrimary : ColourRole.TextDisabled);
        _subtitle.Text = subtitle;

        ToolTipService.SetToolTip(_item, track ? $"{now.Title}\n{now.Subtitle}".Trim() : MusicRules.StatusMessage(now.State));

        // [S-16516] Each text's first ink stands where its box starts (its first letter's side bearing reaches back over it).
        Ink.InkStart(_title);
        Ink.InkStart(_subtitle);
        _face.Template(MusicPlan.TimeTemplate(now.Timeline.Duration));
        _face.Fit(MeasureFit());
        _bar.CanSeek = track && now.CanSeek && !_preview;
        UpdatePosition();
        Transport(now);
        Light(Opens is not null && !_onBase);
        ShowItem();
        Artwork(now);
        // A render's sample stands still (its clock frozen with its feed): the picture settles.
        Resubscribe(now.State == MusicState.Playing && !_hidden && !_feed.Frozen && (PartRules.Shows(_config, MusicPart.Elapsed) || PartRules.Shows(_config, MusicPart.Bar)));
    }

    /// <summary>
    /// [S-16516] What the face's parts measure as they stand now, for the plan to lay them by: each text's width uncut, each
    /// part's ink over and under, in its own units.
    /// </summary>
    private MusicFit MeasureFit()
    {
        var infinite = new Size(double.PositiveInfinity, double.PositiveInfinity);
        double Uncut(TextBlock text)
        {
            text.Measure(infinite);
            return text.DesiredSize.Width;
        }

        var ink = new Dictionary<MusicSlot, LineInk>();
        foreach (var (part, element) in _face.Scaled)
        {
            if (element.Visibility == Visibility.Visible)
            {
                element.Measure(infinite);
                ink[part] = Ink.Of(element).Ink;
            }
        }

        return new MusicFit { Title = Uncut(_title), Subtitle = Uncut(_subtitle), Ink = ink };
    }

    /// <summary>
    /// The transport as the session allows it. Disabled rather than hidden: a transport whose buttons come and go moves the
    /// two that remain, and the one under the pointer is then a different button than it was.
    /// </summary>
    private void Transport(NowPlaying now)
    {
        var track = now.HasTrack;
        var playing = now.State == MusicState.Playing;
        ControlsBlock.Reglyph(_playPause, playing ? Glyphs.Pause : Glyphs.Play, playing ? MusicStr.WidgetsB_Music_Pause.Text() : MusicStr.WidgetsB_Music_Play.Text());
        Enable(_previous, track && now.CanPrevious);
        _playPause.IsEnabled = track && now.CanPlayPause;
        Enable(_next, track && now.CanNext);
    }

    /// <summary>An icon button enabled or not, its glyph in the role that says so (its glyph names its own brush).</summary>
    private static void Enable(Button button, bool enabled)
    {
        button.IsEnabled = enabled;
        if (button.Content is FontIcon icon)
        {
            icon.Foreground = Family.Brush(enabled ? ColourRole.TextPrimary : ColourRole.TextDisabled);
        }
    }

    /// <summary>The second's tick only while a track plays and a time or the bar shows; nothing otherwise.</summary>
    private void Resubscribe(bool wanted) => _ = _tick.Set(_ticker, wanted ? TimeSpan.FromSeconds(1) : TimeSpan.Zero, UpdatePosition);

    /// <summary>Advance the bar and the times from the anchor. Display only: the next snapshot overwrites it.</summary>
    private void UpdatePosition()
    {
        if (_onBase)
        {
            ShowItem();
            return;
        }

        var now = _feed.Now;
        var position = _feed.Position();
        var (elapsed, length) = MusicWords.Times(now, position);
        if (!_bar.IsScrubbing)
        {
            _bar.Value = now.HasTrack ? MusicRules.Progress(position, now.Timeline.Duration) : 0;
            _elapsed.Text = elapsed;
        }

        _length.Text = length;
    }

    /// <summary>[S-1465] The elapsed time follows the pointer while scrubbing; -1 means the scrub was abandoned.</summary>
    private void OnScrubbing(double fraction)
        => _elapsed.Text = fraction < 0
            ? MusicRules.Clock(_feed.Position())
            : MusicRules.Clock(MusicRules.SeekTarget(fraction, _feed.Now.Timeline.Duration));

    /// <summary>[S-11321] The cover's picture: read once per track and per reading of its media properties, where a cover shows.</summary>
    private void Artwork(NowPlaying now)
    {
        var cover = _onBase ? _config.Style == MusicStyle.Side && PartRules.Shows(_config, MusicPart.Cover) : _face.ShowsCover;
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

    /// <summary>The picture, or the placeholder (the music glyph on the control fill) without one.</summary>
    private void ShowArt(ImageSource? image, string key)
    {
        _picture.Source = image;
        _picture.Visibility = image is null ? Visibility.Collapsed : Visibility.Visible;
        _placeholder.Visibility = image is null ? Visibility.Visible : Visibility.Collapsed;
        _leadPicture.Source = image;
        _leadPicture.Visibility = _picture.Visibility;
        _leadPlaceholder.Visibility = _placeholder.Visibility;
        _artKey = key;
    }

    /// <summary>[S-16505] The scrim: the card's ground (the Solid role, its theme's) fading in from clear over the column.</summary>
    private void Scrim()
    {
        if (Family.Brush(ColourRole.Solid) is not SolidColorBrush solid)
        {
            return;
        }

        var ground = solid.Color;
        var key = ((long)ground.A << 24) | ((long)ground.R << 16) | ((long)ground.G << 8) | ground.B;
        if (key == _scrimColour && _scrimFill.GradientStops.Count > 0)
        {
            return;
        }

        _scrimColour = key;
        var strong = ground;
        strong.A = (byte)Math.Round(ground.A * MusicPlan.ScrimStrength);
        var clear = ground;
        clear.A = 0;
        _scrimFill.GradientStops.Clear();
        _scrimFill.GradientStops.Add(new GradientStop { Color = clear, Offset = 0 });
        _scrimFill.GradientStops.Add(new GradientStop { Color = strong, Offset = 0 });
        _scrimFill.GradientStops.Add(new GradientStop { Color = strong, Offset = 1 });
    }

    /// <summary>[S-16505] Where the scrim is fully in: the lead over the column, as a fraction of the scrim's height.</summary>
    private void ScrimLead(double fraction)
    {
        Scrim();
        if (_scrimFill.GradientStops.Count == 3 && !_scrimFill.GradientStops[1].Offset.Equals(fraction))
        {
            _scrimFill.GradientStops[1].Offset = fraction;
        }
    }

    /// <summary>[S-16509] Whether the face lights at all: only where a click opens the player.</summary>
    private void Light(bool on)
    {
        if (on != _lit)
        {
            _lit = on;
            if (on)
            {
                PointerPreview.Register(_item, pressed => ItemFill.Paint(_light, ItemRole.Row, pressed ? ItemState.Pressed : ItemState.Hover));
            }
            else
            {
                PointerPreview.Forget(_item);
            }
        }

        Paint();
    }

    private void Point(bool over)
    {
        _pointed = over;
        if (!over)
        {
            _onControl = false;
            _pressed = false;
        }

        Paint();
    }

    private void OnControl(bool over)
    {
        _onControl = over;
        Paint();
    }

    private void Press(bool down)
    {
        _pressed = down && !_onControl;
        Paint();
    }

    /// <summary>[S-16509] The light's fill: pressed, under the pointer (not on a control: a control lights alone) or at rest.</summary>
    private void Paint()
    {
        if (!_lit)
        {
            _light.Background = Family.Brush(ColourRole.Clear);
            return;
        }

        var state = _pressed ? ItemState.Pressed : _pointed && !_onControl ? ItemState.Hover : ItemState.Rest;
        ItemFill.Paint(_light, ItemRole.Row, state);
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
        _leadPicture.Source = null;
        _artKey = string.Empty;
        _opensLight.Detach();
        PointerPreview.Forget(_item);
        _lit = false;
        if (_scrimWatch is { } watch)
        {
            watch.Brush.UnregisterPropertyChangedCallback(SolidColorBrush.ColorProperty, watch.Token);
            _scrimWatch = null;
        }
    }

    /// <summary>
    /// [S-16502] The face: each part where <see cref="MusicPlan.Lay"/> puts it in the box the card gives, its texts, times, bar
    /// and buttons at their own size under the plan's one scale, the cover and the scrim at their box. The plan is asked
    /// again on every measure and arrange (a new box, a new style or set, a new time template), never by the pointer: a
    /// hover or a press changes no part's place or size (WR-12).
    /// </summary>
    private sealed partial class Face : Panel
    {
        private readonly MusicView _view;
        private readonly Dictionary<MusicSlot, (FrameworkElement Element, ScaleTransform? Scale)> _parts = [];
        private MusicStyle _style;
        private IReadOnlyCollection<MusicPart> _shown = PartRules.All<MusicPart>();
        private string _template = MusicPlan.TimeTemplate(TimeSpan.Zero);

        /// <summary>How near two boxes are to be one box: the card's pixel rounding.</summary>
        private const double Near = 1;

        /// <summary>The box the face was last arranged in; null before its first arrange.</summary>
        private Size? _arranged;

        /// <summary>The box the last measure planned the face for, and that plan.</summary>
        private (Size Box, MusicLayout Laid) _measured = (Size.Empty, new MusicLayout(1, new Dictionary<MusicSlot, MusicBox>(), false));

        public Face(MusicView view) => _view = view;

        /// <summary>Whether the plan draws a cover in this style and set.</summary>
        public bool ShowsCover { get; private set; }

        public void Add(MusicSlot part, FrameworkElement element, bool scaled = true)
        {
            ScaleTransform? scale = null;
            if (scaled)
            {
                // Drawn at its own size under the face's scale; laid out unrounded, the face on the card's pixels.
                scale = new ScaleTransform();
                element.RenderTransform = scale;
                element.UseLayoutRounding = false;
            }

            _parts[part] = (element, scale);
            Children.Add(element);
        }

        /// <summary>[S-16501] The style and the set: which parts show (the same at every size).</summary>
        public void Shows(MusicConfig config)
        {
            _style = config.Style;
            _shown = PartRules.Shown(config);
            var natural = MusicPlan.Sizing(_style, _shown).Natural;
            var laid = MusicPlan.Lay(_style, _shown, natural.Width, natural.Height, _template);
            foreach (var (part, (element, _)) in _parts)
            {
                element.Visibility = laid.Has(part) ? Visibility.Visible : Visibility.Collapsed;
            }

            ShowsCover = laid.Has(MusicSlot.Cover);
            InvalidateMeasure();
        }

        /// <summary>[S-16510] The times' template: a new one (a track past ten minutes) lays them again; a second never does.</summary>
        public void Template(string template)
        {
            if (template != _template)
            {
                _template = template;
                InvalidateMeasure();
            }
        }

        private MusicFit _fit = MusicFit.None;

        /// <summary>The scaled parts: the texts, the times, the bar, the buttons.</summary>
        public IEnumerable<(MusicSlot Part, FrameworkElement Element)> Scaled
            => _parts.Where(p => p.Value.Scale is not null).Select(p => (p.Key, p.Value.Element));

        /// <summary>[S-16516] What the parts measured: the face is laid by it again.</summary>
        public void Fit(MusicFit fit)
        {
            _fit = fit;
            InvalidateMeasure();
        }

        /// <summary>
        /// [S-16516] The face in <paramref name="size"/>, its parts measured in their boxes. Laid twice: first by the parts' ink
        /// uncut (as the view measured them), then by their ink as they are drawn in those boxes, so a line cut short of its
        /// descenders (stacked's narrow column) stands on the ink it draws, never on letters its ellipsis took away. Two passes
        /// for every box, never more: the same box plans the same face.
        /// </summary>
        private MusicLayout Plan(Size size)
        {
            var laid = MusicPlan.Lay(_style, _shown, size.Width, size.Height, _template, _fit);
            MeasureParts(laid);
            if (_fit.Ink.Count == 0)
            {
                return laid;
            }

            var drawn = new Dictionary<MusicSlot, LineInk>();
            foreach (var (part, (element, scale)) in _parts)
            {
                if (scale is not null && laid.Has(part))
                {
                    var whole = part switch { MusicSlot.Title => _fit.Title, MusicSlot.Subtitle => _fit.Subtitle, _ => 0 };
                    var own = laid[part].Width / laid.Scale;
                    drawn[part] = element is TextBlock text && whole > own + Near
                        ? Shown(text, own - element.Margin.Left - element.Margin.Right)
                        : Ink.Of(element).Ink;
                }
            }

            if (drawn.All(d => _fit.Ink.TryGetValue(d.Key, out var was) && was == d.Value))
            {
                return laid;
            }

            laid = MusicPlan.Lay(_style, _shown, size.Width, size.Height, _template, _fit with { Ink = drawn });
            MeasureParts(laid);
            return laid;
        }

        /// <summary>A text standing in for a cut line as it is drawn: what is left of it and its ellipsis, in its type.</summary>
        private readonly TextBlock _probe = new() { TextWrapping = TextWrapping.NoWrap };

        /// <summary>
        /// [S-16516] The ink of <paramref name="text"/> as it is drawn cut to <paramref name="width"/>: the most of its words
        /// that stand with the ellipsis in that width, as XAML cuts it (a letter at a time), measured as any text.
        /// </summary>
        private LineInk Shown(TextBlock text, double width)
        {
            _probe.FontFamily = text.FontFamily;
            _probe.FontSize = text.FontSize;
            _probe.FontWeight = text.FontWeight;
            _probe.FontStyle = text.FontStyle;
            _probe.CharacterSpacing = text.CharacterSpacing;
            _probe.LineHeight = text.LineHeight;
            _probe.LineStackingStrategy = text.LineStackingStrategy;
            var whole = text.Text ?? string.Empty;
            var infinite = new Size(double.PositiveInfinity, double.PositiveInfinity);
            double Wide(int n)
            {
                _probe.Text = whole[..n] + "…";
                _probe.Measure(infinite);
                return _probe.DesiredSize.Width;
            }

            var (fits, over) = (0, whole.Length);
            while (over - fits > 1)
            {
                var mid = (fits + over) / 2;
                (fits, over) = Wide(mid) <= width ? (mid, over) : (fits, mid);
            }

            Wide(fits);
            return Ink.Of(_probe).Ink;
        }

        /// <summary>Every part measured in its own box of <paramref name="laid"/> (none: nothing).</summary>
        private void MeasureParts(MusicLayout laid)
        {
            foreach (var (part, (element, scale)) in _parts)
            {
                element.Measure(laid.Parts.TryGetValue(part, out var at) ? Own(at, scale is null ? 1 : laid.Scale) : default);
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var natural = MusicPlan.Sizing(_style, _shown).Natural;
            var size = new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : natural.Width,
                double.IsFinite(availableSize.Height) ? availableSize.Height : natural.Height);
            // [S-16502] The parts are measured in the box the face was last arranged in, where it has been: a card may measure
            // its view in one box and arrange it in another (its largest), and a face planned for each in turn measured its
            // parts again in every arrange, asked for another measure and never settled.
            var box = _arranged ?? size;

            _view._light.Measure(size);
            _measured = (box, Plan(box));
            return size;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            // The measure's face where the box is the measure's but for the card's pixel rounding: each part is laid in the
            // very box it was measured in. A face planned again for a box a fraction of a DIP off scaled a hair differently,
            // measured its parts again, asked for another measure and was planned for the first box again: a layout cycle
            // (the strip at its least) or a picture that never settled (a cut line, stacked). A box truly other than the
            // measure's is laid and measured here, and remembered for the next measure.
            var (measured, laid) = _measured;
            var remeasure = Math.Abs(measured.Width - finalSize.Width) >= Near || Math.Abs(measured.Height - finalSize.Height) >= Near;
            if (remeasure)
            {
                laid = Plan(finalSize);
                _measured = (finalSize, laid);
            }

            _arranged = remeasure || _arranged is null ? finalSize : _arranged;

            _view._light.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height));
            foreach (var (part, (element, scale)) in _parts)
            {
                if (!laid.Parts.TryGetValue(part, out var box))
                {
                    element.Arrange(default);
                    continue;
                }

                if (scale is not null)
                {
                    scale.ScaleX = laid.Scale;
                    scale.ScaleY = laid.Scale;
                }

                var own = Own(box, scale is null ? 1 : laid.Scale);
                // [S-16516] A text's ink start (its margin reaching back over its first letter's bearing, Ink.InkStart) is in its
                // own units, which the scale draws larger: the part stands that much further back, so its first ink is the box's start.
                var back = scale is null ? 0 : element.Margin.Left * (laid.Scale - 1);
                element.Arrange(new Rect(box.X + back, box.Y, own.Width, own.Height));
            }

            Dress(laid);
            return finalSize;
        }

        /// <summary>A part's own size: its box at the scale it is drawn under.</summary>
        private static Size Own(MusicBox box, double scale)
            => scale > 0 ? new Size(Math.Max(0, box.Width / scale), Math.Max(0, box.Height / scale)) : default;

        /// <summary>The cover's corners (the card's as a band, the one radius as a square), its glyph's size, the scrim's lead.</summary>
        private void Dress(MusicLayout laid)
        {
            var view = _view;
            if (laid.Parts.TryGetValue(MusicSlot.Cover, out var cover))
            {
                var corners = laid.Band ? view._corners : Family.Radius;
                if (view._cover.CornerRadius != corners)
                {
                    view._cover.CornerRadius = corners;
                }

                // [S-16505] Full art's placeholder stands in the art's room over the scrim, never behind the texts.
                var room = laid.Band && laid.Parts.TryGetValue(MusicSlot.Scrim, out var under) ? Math.Max(0, under.Y) : cover.Height;
                var margin = new Thickness(0, 0, 0, Math.Max(0, cover.Height - room));
                if (view._placeholder.Margin != margin)
                {
                    view._placeholder.Margin = margin;
                }

                var side = Math.Min(cover.Width, room);
                var glyph = side >= 2 * FamilyShape.IconHuge ? FamilyShape.IconHuge : side >= 2 * FamilyShape.IconLarge ? FamilyShape.IconLarge : FamilyShape.Icon;
                if (!view._placeholder.FontSize.Equals(glyph))
                {
                    // Its box with it: a glyph larger than its box is cut.
                    view._placeholder.FontSize = glyph;
                    view._placeholder.Width = glyph;
                    view._placeholder.Height = glyph;
                }
            }

            if (laid.Parts.TryGetValue(MusicSlot.Scrim, out var scrim) && scrim.Height > 0)
            {
                view.ScrimLead(Math.Clamp(MusicPlan.ScrimLead * laid.Scale / scrim.Height, 0, 1));
            }
        }
    }
}
