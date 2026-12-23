using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Picture;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Picture;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Music;

namespace Themia.App.Widgets;

/// <summary>
/// [S-16500] Now playing: whatever Windows is playing, from Windows' own media session (one <see cref="NowPlayingFeed"/> for
/// the whole widget; no account, no token, no per-player integration). [S-16518] [S-16522] It is drawn on the bases and lays
/// nothing out: the Side cover and the Strip are one item of the item bases (<see cref="MusicFace"/>, drawn by an
/// <see cref="ItemFace"/>: the row item, the thin row); Stacked, Full art and a cover alone stand on the picture base
/// (<see cref="PictureView"/>), the cover its picture and the same item under it or over its foot. Event-driven: it redraws
/// when the session says something changed; the one thing on a clock is the position, a second while a track plays.
/// [S-16509] The card lights as one item where a click opens the player; a button or the slider under the pointer lights alone.
/// </summary>
internal sealed partial class MusicView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware, IWidgetKeys, IWidgetTopEdge, IWidgetCorners, IWidgetSizeAware, IWidgetInset
{
    /// <summary>[S-20055] The item keeps its base's padding; the picture base's picture none.</summary>
    public ContentInset Inset => _onBase ? ContentInset.Of(MusicFace.Base(_config.Style)) : ContentInset.None;

    /// <summary>
    /// [S-16522] The picture base's picture runs to the card's edges: it owns its top edge. [S-16518] The item on its base
    /// stands under the card's top inset as every item does.
    /// </summary>
    public bool OwnsTopEdge => !_onBase;

    /// <inheritdoc />
    public CardOpen? Opens => MusicModule.Opens(_feed.Now);

    private readonly NowPlayingFeed _feed;

    /// <summary>[S-16518] The Side cover and the Strip: one item on its base.</summary>
    private readonly ItemFace _itemFace;

    /// <summary>[S-16522] Stacked, Full art and a cover alone: the picture base, the cover its picture.</summary>
    private readonly PictureView _pictureView;

    private readonly OpensLight _opensLight;

    /// <summary>[S-16518] The cover in the item's lead: the placeholder glyph on the control fill, the picture over it.</summary>
    private readonly Border _leadCover = new();
    private readonly Image _leadPicture = new() { Stretch = Stretch.UniformToFill, Visibility = Visibility.Collapsed };
    private readonly FontIcon _leadPlaceholder;

    /// <summary>[S-16522] The picture base's placeholder without a cover: the music glyph on the control fill ([S-16508]).</summary>
    private readonly Border _placeholder = new();

    /// <summary>[S-16518] Whether the style and the set are drawn on the item bases now (else the picture base).</summary>
    private bool _onBase;

    /// <summary>[S-1465] The seek slider's thumb is held, and where it was dragged to (0..1; null: not moved yet).</summary>
    private bool _seekHeld;
    private double? _scrub;

    /// <summary>[S-16521] The card's box (the last one's); not measured before the first.</summary>
    private WidgetArea _area;

    /// <summary>[S-20874] What Stacked and Full art show in that box; null on the item bases and before the first box.</summary>
    private MusicPlace? _place;

    /// <summary>[S-20875] The first letters of a track without a cover, where the cover is all the card holds.</summary>
    private readonly TextBlock _letters = Family.Text(FamilyType.BodyStrong, ColourRole.TextSecondary);
    private readonly FontIcon _glyph;

    private Ticker? _ticker;

    /// <summary>The ticker subscription at the cadence the view needs now (<see cref="Ticker.Slot"/>).</summary>
    private readonly Ticker.Slot _tick = new();
    private MusicConfig _config = new();
    private IWidgetSurface? _surface;
    private CancellationTokenSource? _artwork;
    private string _artKey = string.Empty;
    private ImageSource? _art;
    private MusicActions? _actions;
    private bool _preview;
    private bool _hidden;

    public MusicView(IWidgetHost host)
    {
        _feed = new NowPlayingFeed(host.Media, Present);

        // [S-1113] Media transport and its timeline keep their order and direction in every language.
        FlowDirection = FlowDirection.LeftToRight;

        // [S-16518] The item on its base: the cover in its lead.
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

        // [S-16522] The picture base: the cover cropped to fill (a square in a square), the placeholder without one.
        _glyph = Family.Glyph(Glyphs.Music, FamilyShape.IconLarge, ColourRole.TextTertiary);
        _glyph.HorizontalAlignment = HorizontalAlignment.Center;
        _glyph.VerticalAlignment = VerticalAlignment.Center;
        _letters.HorizontalAlignment = HorizontalAlignment.Center;
        _letters.VerticalAlignment = VerticalAlignment.Center;
        _letters.TextWrapping = TextWrapping.NoWrap;
        _letters.LineHeight = 0; // the font's own line: the size follows the cover, no step
        _placeholder.Child = new Grid { Children = { _glyph, _letters } };
        _placeholder.Background = Family.Brush(ColourRole.Control);
        _pictureView = new PictureView(host) { Visibility = Visibility.Collapsed };
        _pictureView.Picture.Fit = PictureFill.Cover;
        Children.Add(_pictureView);

        _opensLight = new OpensLight(this, () => Opens is not null && _surface?.EditMode != true, Light);
    }

    /// <summary>
    /// [S-16509] [S-18721] The light where a click opens the player: Full art's item over the cover's foot (the cover hides the
    /// card's own light), else the card; the other one is let go.
    /// </summary>
    private void Light(ItemState state)
    {
        var foot = MusicFace.LightsFoot(_config.Style, PartRules.Shown(_config));
        LinkLook.Opens(this, foot ? ItemState.Rest : state);
        _pictureView.LightItem(foot ? state : ItemState.Rest);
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
        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        Use(config as MusicConfig ?? new MusicConfig());
        _feed.Reload();
        Present();
    }

    /// <summary>[S-16518] [S-16522] Draw <paramref name="config"/>: on its item base (the Side cover, the Strip), or the picture base.</summary>
    private void Use(MusicConfig config)
    {
        _config = config;
        var shown = PartRules.Shown(config);
        // [S-20881] Stacked and Full art keep their forms with the cover switched off: the item is then the card.
        _onBase = config.Style is MusicStyle.Side or MusicStyle.Strip && MusicFace.OnBase(config.Style, shown);
        _itemFace.Visibility = _onBase ? Visibility.Visible : Visibility.Collapsed;
        _pictureView.Visibility = _onBase ? Visibility.Collapsed : Visibility.Visible;
        if (_onBase)
        {
            _itemFace.In(new ItemBaseOf(MusicFace.Base(config.Style)));
        }
        else
        {
            Place();
        }

        ShowItem();
        ShowPicture();
    }

    /// <summary>[S-16518] The card's box: the item stands from its top. [S-16521] [S-20874] Its size says what gives way.</summary>
    public void ApplySize(WidgetArea area)
    {
        _itemFace.Size(area);
        if (area.Width.Equals(_area.Width) && area.Height.Equals(_area.Height))
        {
            return;
        }

        _area = area;
        if (!_onBase)
        {
            Place();
            ShowPicture();
        }

        ShowItem();
    }

    /// <summary>[S-20874] Give the picture base the form the card's box holds.</summary>
    private void Place()
    {
        var shown = PartRules.Shown(_config);
        _place = _area.IsMeasured ? MusicForms.Fit(_config.Style, shown, _area.Width, _area.Height) : null;
        _pictureView.Use(_place?.Spec ?? MusicFace.Picture(_config.Style, shown));
    }

    /// <summary>[S-16518] The lead's picture: the one cover element, taken from a lead the list made before.</summary>
    private FrameworkElement LeadCover()
    {
        if (_leadCover.Parent is Panel panel)
        {
            panel.Children.Remove(_leadCover);
        }

        return _leadCover;
    }

    /// <summary>[S-16518] [S-16522] The track as the bases' item, the held thumb's time while scrubbing ([S-1465]).</summary>
    private void ShowItem()
    {
        var now = _feed.Now;
        var all = PartRules.Shown(_config);
        var shown = _onBase ? MusicFace.Fit(_config.Style, all, _area.IsMeasured ? _area.Width : double.NaN) : _place?.Parts ?? all;
        var position = _scrub is { } at ? MusicRules.SeekTarget(at, now.Timeline.Duration) : _feed.Position();
        var item = MusicFace.Item(_config.Style, shown, now, position, now.CanSeek && !_preview, _actions ??= new MusicActions(
            () => _feed.Press(MediaTransport.Previous),
            () => _feed.Press(MediaTransport.PlayPause),
            () => _feed.Press(MediaTransport.Next),
            Seek,
            HoldSeek));
        ToolTipService.SetToolTip(this, item.Tooltip.Length > 0 ? item.Tooltip : null);
        var draw = new ItemDraw([], _onBase ? MusicFace.Shape(_config.Style, shown) : _pictureView.Spec.Shape) { Held = MusicFace.Held(MusicFace.TimeTemplate(now.Timeline.Duration), shown), HoldsLine = true };
        if (_onBase)
        {
            _itemFace.Show(item, draw);
        }
        else
        {
            _pictureView.ShowItem(_pictureView.Spec.Item is null ? null : item, draw);
        }
    }

    /// <summary>[S-16522] The picture base's picture: the cover, or the placeholder without one.</summary>
    private void ShowPicture()
    {
        if (_onBase)
        {
            return;
        }

        // [S-20881] A cover switched off is never drawn, whatever picture the track brought.
        if (_art is { } art && PartRules.Shows(_config, MusicPart.Cover))
        {
            _pictureView.Picture.Hold(null);
            _pictureView.Picture.Source = art;
        }
        else
        {
            _pictureView.Picture.Source = null;
            _pictureView.Picture.Hold(_placeholder);
            Placeholder();
        }
    }

    /// <summary>
    /// [S-20875] The placeholder as large as its box asks: the music glyph; for a track where nothing but the cover is drawn, its
    /// title's first letters, so even the least card says what plays.
    /// </summary>
    private void Placeholder()
    {
        if (!_area.IsMeasured)
        {
            return;
        }

        var lay = PictureLayout.Lay(_pictureView.Spec, _area.Width, _area.Height);
        var box = lay.Picture;
        var clear = _pictureView.Spec.At == PictureItemAt.Over && lay.Item is { } foot ? box.Height - foot.Height : box.Height;
        var shown = PartRules.Shown(_config);

        // [S-20881] No cover, so no ground of one: the letters or the glyph stand on the card's.
        _placeholder.Background = shown.Contains(MusicPart.Cover) ? Family.Brush(ColourRole.Control) : null;
        var named = shown.Contains(MusicPart.Title) || shown.Contains(MusicPart.Cover);
        var letters = _feed.Now.HasTrack && named && _pictureView.Spec.Item is null ? MusicForms.Letters(_feed.Now.Title) : string.Empty;
        _letters.Text = letters;
        _letters.FontSize = MusicForms.LettersSize(letters, box.Width, box.Height);
        _glyph.FontSize = _glyph.Width = _glyph.Height = MusicForms.GlyphSize(box.Width, clear);
        var lift = MusicForms.GlyphLift(box.Height, clear, _glyph.Height);
        _glyph.Margin = new Thickness(0, 0, 0, lift + lift); // centred: a margin moves it by half
        _glyph.Visibility = letters.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
    }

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

    /// <summary>[S-11883] The picture and its scrim reach the card's edges: they take its corners.</summary>
    public void ApplyCorners(CornerRadius corners) => _pictureView.Corners(corners);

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

        ShowItem();
        Artwork(now);
        // A render's sample stands still (its clock frozen with its feed): the picture settles.
        Resubscribe(now.State == MusicState.Playing && !_hidden && !_feed.Frozen && (PartRules.Shows(_config, MusicPart.Elapsed) || PartRules.Shows(_config, MusicPart.Bar)));
    }

    /// <summary>The second's tick only while a track plays and a time or the bar shows; nothing otherwise.</summary>
    private void Resubscribe(bool wanted) => _ = _tick.Set(_ticker, wanted ? TimeSpan.FromSeconds(1) : TimeSpan.Zero, ShowItem);

    /// <summary>[S-11321] The cover's picture: read once per track and per reading of its media properties, where a cover shows.</summary>
    private void Artwork(NowPlaying now)
    {
        var cover = PartRules.Shows(_config, MusicPart.Cover) && (_config.Style == MusicStyle.Side || !_onBase);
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
        _art = image;
        _leadPicture.Source = image;
        _leadPicture.Visibility = image is null ? Visibility.Collapsed : Visibility.Visible;
        _leadPlaceholder.Visibility = image is null ? Visibility.Visible : Visibility.Collapsed;
        _artKey = key;
        ShowPicture();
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
        _art = null;
        _pictureView.Picture.Source = null;
        _leadPicture.Source = null;
        _artKey = string.Empty;
        _opensLight.Detach();
    }
}
