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
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.Music;

namespace Themia.App.Widgets;

/// <summary>
/// [S-16500] Now playing: whatever Windows is playing, from Windows' own media session (one <see cref="NowPlayingFeed"/> for
/// the whole widget; no account, no token, no per-player integration). [S-22640] The lists' title bar (<see cref="HeadFrame"/>) says the song and
/// its time; <see cref="MusicLayout"/> says which parts stand in the body, where and on which type step, and the view decides nothing.
/// Event-driven: it redraws when the session says something changed; the one thing on a clock is the position, a second while a
/// track plays. [S-16509] The card lights as one item where a click opens the player; a button under the pointer
/// lights alone.
/// </summary>
internal sealed partial class MusicView : Grid, IWidgetView, IWidgetOpens, IWidgetSurfaceAware, IWidgetSizeAware, IWidgetContextActions, IWidgetKeys, IWidgetCorners, IWidgetInset, IWidgetGroundAware
{
    /// <summary>[S-21090] The arrangement keeps its own insets and takes them back itself on a transparent card.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-20164] The title bar's own commands.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [.. _frame.Actions, DeskThingLines.Action(_host, DeskThings.Playing(Strings.Current))];

    /// <inheritdoc />
    public CardOpen? Opens => MusicModule.Opens(_feed.Now);

    /// <summary>[S-1465] The bar's step on its 0..100: a tenth of a percent, a second of a track of a quarter hour.</summary>
    private const double SeekStep = 0.1;

    /// <summary>[S-21085] The side a missing cover's note is drawn at 32 from; 16 under it.</summary>
    private const double LargeNote = 96;

    private readonly NowPlayingFeed _feed;
    private readonly HeadFrame _frame = new();
    private readonly Body _body;
    private WidgetArea _area;

    /// <summary>The title bar's height, 0 where it gave way or is hidden.</summary>
    private double _bar;
    private readonly OpensLight _opensLight;

    /// <summary>[S-21085] The cover: the picture cropped to fill its box, over the music note on the subtle fill for a track without one.</summary>
    private readonly Border _cover = new();
    private readonly Image _picture = new() { Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly FontIcon _missing = Family.Glyph(Glyphs.Music, FamilyShape.Icon, ColourRole.TextTertiary);

    private readonly Dictionary<MusicSlot, TextBlock> _texts = [];

    private readonly Button _previous;
    private readonly Button _next;

    /// <summary>[S-21083] Play or pause in the accent.</summary>
    private readonly Button _play;

    /// <summary>[S-1465] [S-22641] The progress: a drag seeks when it is let go, a click or a key at once; what the session says never moves a held one.</summary>
    private readonly SeekBar _seek = new(SeekStep);

    private readonly TextRuler _ruler = new();

    /// <summary>[S-1465] Where the held bar was dragged to (0..1; null: not moved yet).</summary>
    private double? _scrub;

    private bool _bare;
    private CornerRadius _corners;

    private Ticker? _ticker;

    /// <summary>The ticker subscription at the cadence the view needs now (<see cref="Ticker.Slot"/>).</summary>
    private readonly Ticker.Slot _tick = new();
    private MusicConfig _config = new();
    private readonly IWidgetHost _host;
    private IWidgetSurface? _surface;
    private CancellationTokenSource? _artwork;
    private string _artKey = string.Empty;
    private bool _preview;
    private bool _hidden;

    public MusicView(IWidgetHost host)
    {
        _host = host;
        _feed = new NowPlayingFeed(host.Media, Present);

        // [S-1113] Media transport and its timeline keep their order and direction in every language.
        FlowDirection = FlowDirection.LeftToRight;

        (_missing.HorizontalAlignment, _missing.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);

        _cover.Child = new Grid { Children = { _missing, _picture } };
        PictureMark.Mark(_cover);

        _seek.Moved += Seek;
        _seek.HeldChanged += HoldSeek;

        _previous = Bare(ControlsBlock.IconButton(Glyphs.Previous, MusicStr.WidgetsB_Music_Previous.Text(), () => _feed.Press(MediaTransport.Previous)));
        _next = Bare(ControlsBlock.IconButton(Glyphs.Next, MusicStr.WidgetsB_Music_Next.Text(), () => _feed.Press(MediaTransport.Next)));
        _play = ControlsBlock.IconButton(Glyphs.Play, MusicStr.WidgetsB_Music_Play.Text(), () => _feed.PlayPause(), main: true);
        _body = new Body(this);
        _frame.Head.Searchable = false;
        _frame.Titled(Song);
        _frame.Least(() => MusicLayout.Least(PartRules.Shown(_config), _area.Width, _area.Height - ListEdge.Margin.Top), host);
        _frame.BodySized = Stand;
        _frame.Add(_body);
        Children.Add(_frame);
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

    /// <summary>What the title bar says: the song, else what the widget is.</summary>
    private string Song() => _feed.Now is { HasTrack: true, Title.Length: > 0 } now && PartRules.Shows(_config, MusicPart.Title) ? now.Title : MusicStr.WidgetsA_Catalog_Music_Label.Text();

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Stand(_frame.Size(area));
    }

    private void Stand(WidgetArea slot)
    {
        _bar = _area.IsMeasured ? Math.Max(0, _area.Height - slot.Height) : 0;
        Draw();
    }

    public void Bind(IWidgetSurface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        _surface = surface;
        _preview = surface.IsPreview;
        _feed.Preview = surface.IsPreview;

        // A preview's bar looks as the real one and takes no pointer.
        _seek.IsHitTestVisible = !surface.IsPreview;
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        _frame.Attach(_surface);
        _feed.Attach(DispatcherQueue, ticker.Hold());
        _opensLight.Attach();

        // [S-1110] The words follow the app's language. A static event: Detach unsubscribes.
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        ApplyConfig(config);
    }

    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        Draw();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as MusicConfig ?? new MusicConfig();
        _frame.Show(_config.Head);
        if (_area.IsMeasured)
        {
            Stand(_frame.Size(_area));
        }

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
            _frame.Ground = ground;
            _frame.Apart = bare;
            Draw();
        }
    }

    /// <summary>[S-11883] A cover that reaches the card's edges takes its corners there.</summary>
    public void ApplyCorners(CornerRadius corners)
    {
        _corners = corners;
        Draw();
    }

    /// <summary>The title bar and the body, as the track and the time are now.</summary>
    private void Draw()
    {
        var now = _feed.Now;
        var says = Says(now);
        var title = Song();
        if (title != _song)
        {
            _song = title;
            _frame.Retitle();
        }

        var (words, held) = MusicWords.Times(says, PartRules.Shown(_config));
        _frame.Head.Overview(words, 0, held);
        _frame.Head.Answer(words, held);
        _body.Again();
    }

    private string _song = string.Empty;

    private MusicSays Says(NowPlaying now) => MusicWords.Says(now, Position(now), _picture.Source is not null);

    /// <summary>Where the track is, or where the hand holds it.</summary>
    private TimeSpan Position(NowPlaying now) => _scrub is { } at ? MusicRules.SeekTarget(at, now.Timeline.Duration) : _feed.Position();

    /// <summary>[S-21081] The body: the parts put where the arrangement says; a part it leaves out is not drawn.</summary>
    private sealed partial class Body(MusicView owner) : PlacedPanel
    {
        public new void Again() => base.Again();

        protected override void Lay(double width, double height)
        {
            var now = owner._feed.Now;
            var room = new MeterRoom(width, height + owner._bar, owner._bar, owner._config.Head.Place != HeadPlace.Hidden, owner._bare);
            foreach (var spot in MusicLayout.Fit(owner._config.Style, PartRules.Shown(owner._config), owner.Says(now), room, owner._ruler.Wide))
            {
                Put(owner.Part(spot, now), spot.Box);
            }

            var tip = now.HasTrack ? $"{now.Title}\n{now.Subtitle}".Trim() : now.State == MusicState.Loading ? MusicWords.Nothing(now.State, Strings.Current) : MusicRules.StatusMessage(now.State);
            ToolTipService.SetToolTip(owner, tip.Length > 0 ? tip : null);
        }
    }

    /// <summary>The element a spot is drawn by, dressed for it.</summary>
    private FrameworkElement Part(MusicSpot spot, NowPlaying now)
    {
        switch (spot.Slot)
        {
            case MusicSlot.Cover:
                _missing.FontSize = _missing.Width = _missing.Height = Math.Min(spot.Box.Width, spot.Box.Height) >= LargeNote ? FamilyShape.IconLarge : FamilyShape.Icon;
                _cover.Background = _picture.Source is null ? Family.Brush(ColourRole.Subtle) : null;
                _cover.CornerRadius = spot.Edge ? _corners : Family.Radius;
                return _cover;
            case MusicSlot.Bar:
                _seek.Show(MusicRules.Progress(Position(now), now.Timeline.Duration), now.CanSeek, MusicStr.Music_Element_Bar.Text());
                return _seek;
            case MusicSlot.Previous:
                return Dressed(_previous, spot, Glyphs.Previous, MusicStr.WidgetsB_Music_Previous.Text(), now.CanPrevious);
            case MusicSlot.Next:
                return Dressed(_next, spot, Glyphs.Next, MusicStr.WidgetsB_Music_Next.Text(), now.CanNext);
            case MusicSlot.PlayPause:
                var playing = now.State == MusicState.Playing;
                return Dressed(_play, spot, playing ? Glyphs.Pause : Glyphs.Play, (playing ? MusicStr.WidgetsB_Music_Pause : MusicStr.WidgetsB_Music_Play).Text(), now.CanPlayPause);
            default:
                return Words(spot);
        }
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

        (button.Width, button.Height, button.IsEnabled) = (spot.Box.Width, spot.Box.Height, enabled);
        return button;
    }

    private TextBlock Words(MusicSpot spot)
    {
        if (!_texts.TryGetValue(spot.Slot, out var text))
        {
            text = Family.Text(spot.Step!.Value);
            _texts[spot.Slot] = text;
        }

        Family.Step(text, spot.Step!.Value);
        text.Text = spot.Text;
        text.Foreground = Family.Brush(spot.Role);
        text.TextWrapping = TextWrapping.NoWrap;
        return text;
    }

    /// <summary>[S-1465] The bar moved (0..100): dragged, the time follows it and it seeks when let go; a click or a key seeks now.</summary>
    private void Seek(double percent)
    {
        var fraction = Math.Clamp(percent / 100, 0, 1);
        if (_seek.Held)
        {
            _scrub = fraction;
            Draw();
            return;
        }

        _feed.Seek(MusicRules.SeekTarget(fraction, _feed.Now.Timeline.Duration));
    }

    /// <summary>[S-1465] The bar taken or let go: let go after a drag, it seeks where it was let go; the card catches up.</summary>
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
                _feed.PlayPause();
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
        _frame.Detach();
    }
}
