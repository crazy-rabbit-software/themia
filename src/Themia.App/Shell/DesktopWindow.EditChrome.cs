using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Shell.Motion;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;

namespace Themia.App.Shell;

/// <summary>
/// [S-23580]..[S-23585] How edit mode comes, goes and steps aside on this display (<see cref="EditChrome"/>): one strength for the
/// bar with what hangs from it, the grid, the centre lines and the marks, drawn frame by frame from what is drawn now, so a change met
/// half way turns round where it stands. Input follows at once, never the picture: what comes takes presses from its first
/// frame, what goes takes none. At once while Windows' animations are off.
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>What is drawn now.</summary>
    private EditChromeLook _chrome = EditChromeLook.None;

    /// <summary>What the display shows, or is on its way to.</summary>
    private EditChromeLook _chromeTo = EditChromeLook.None;

    /// <summary>The change under way: where it began; its clock starts with its first drawn frame, so work done as edit mode starts skips none of it.</summary>
    private (EditChromeLook From, long? Began)? _chromeRun;

    /// <summary>[S-23581] The cards the gesture holds: their marks stay whole, until the others' are back.</summary>
    private HashSet<WidgetCard> _heldMarks = [];

    /// <summary>[S-23584] Edit mode has ended and its look is on its way out; what it still draws goes with <see cref="EndLeaving"/>.</summary>
    private bool _leaving;

    /// <summary>[S-23584] What closed as edit mode ended and fades with the bar: taken away once it is gone.</summary>
    private readonly List<Action> _afterLeaving = [];

    /// <summary>[S-23585] How far the view bar stood from its place as edit mode came or went (it clears the edit bar), and whether edit mode alone shows it.</summary>
    private (double From, bool Fades) _viewBarRun;

    private readonly TranslateTransform _barSlide = new();
    private readonly TranslateTransform _flyoutSlide = new();
    private readonly TranslateTransform _gallerySlide = new();
    private readonly TranslateTransform _viewBarSlide = new();

    private void AttachEditChrome()
    {
        _editBar.RenderTransform = _barSlide;
        _flyoutLayer.RenderTransform = _flyoutSlide;
        _galleryLayer.RenderTransform = _gallerySlide;
        _barLayer.RenderTransform = _viewBarSlide;
        DrawChrome(_chrome);
    }

    /// <summary>[S-23581] The cards a gesture on this display holds now.</summary>
    private IEnumerable<WidgetCard> HeldCards()
        => _move is { } move ? move.Cards.Select(c => c.Card)
            : _blockResize is { } block ? block.Cards.Select(c => c.Card)
            : _sizing is { } sizing ? [sizing]
            : [];

    /// <summary>[S-23581] Whether the pointer moves or resizes widgets of this display now: past the first step, not at the press.</summary>
    internal bool HoldsWidgets => !_closed && (_move is { Moved: true } || _blockResize is { Stepped: true } || _sizing is not null);

    /// <summary>[S-24884] Whether an edit-mode lasso is drawn on this display now: past its dead zone, not at the press.</summary>
    internal bool DrawsLasso => !_closed && _band is { Kind: BandKind.Lasso, Gesture.Drawn: true };

    /// <summary>
    /// [S-24581] What the pointer holds here is given up, everything back where it was and nothing stored: its display goes or pauses, or
    /// the widget it holds is gone. No release is heard for it any more.
    /// </summary>
    private void GiveUpHeld()
    {
        if (_move is { } move)
        {
            move.Anchor.GiveUpMove();
        }

        if (_sizing is { } sizing)
        {
            _sizing = null;
            sizing.GiveUpSizing();
            LetGoHeldBoxes([sizing]);
        }

        if (_blockResize is { } block)
        {
            _blockResize = null;
            _markerLayer.Frame.ReleaseHeld();
            LetGoHeldBoxes(block.Cards.ConvertAll(c => c.Card));
        }
    }

    /// <summary>[S-24581] The widgets a resize held stand as they are stored.</summary>
    private void LetGoHeldBoxes(List<WidgetCard> held)
    {
        ShowLocalGrid(null);
        foreach (var card in held)
        {
            PositionCard(card, Standing(card));
        }

        LetGoFences();
        EndFencing();
        JoinCards();
        PressEnded(held[0]);
    }

    /// <summary>[S-24581] <see cref="GiveUpHeld"/> where a held widget is one of <paramref name="gone"/>, the cards about to leave the surface.</summary>
    private void GiveUpGone(IReadOnlyCollection<WidgetCard> gone)
    {
        if ((_move is { } move && gone.Contains(move.Anchor))
            || (_sizing is { } sizing && gone.Contains(sizing))
            || (_blockResize is { } block && block.Cards.Exists(c => gone.Contains(c.Card))))
        {
            GiveUpHeld();
        }
    }

    /// <summary>[S-23580] The display on its way to what it shows now; nothing where it is there or on its way already.</summary>
    internal void SyncChrome()
    {
        if (_closed)
        {
            return;
        }

        var holds = _host.HoldsWidgets || _host.Placing is not null;
        if (holds)
        {
            // [S-24399] What is carried may land here: on the view there is, not on one that is only shown.
            CancelAddView();
        }

        var to = EditChrome.Wanted(EditMode, holds, _host.JudgesLook, AddsView, _host.DrawsLasso);
        if (holds)
        {
            var held = HeldCards().ToHashSet();
            if (held.Count > 0)
            {
                _heldMarks = held;
            }
        }

        // What it shows takes presses from now on, what goes none any more.
        _editBar.IsHitTestVisible = _flyoutLayer.IsHitTestVisible = to.Bar > 0;
        _galleryLayer.IsHitTestVisible = to.Bar > 0 || _host.Placing is not null;
        _markerLayer.Lifts.IsHitTestVisible = EditMode;
        if (EditMode)
        {
            _editBar.Visibility = Visibility.Visible;
            _gridOverlay.Visibility = Visibility.Visible;
        }

        if (to == _chromeTo)
        {
            DrawChrome(_chrome);
            if (_chromeRun is null)
            {
                // [S-24582] There already: no frame will end what waits for it.
                ChromeStands();
            }

            return;
        }

        _chromeTo = to;
        CompositionTarget.Rendering -= OnChromeFrame;
        if (!SystemMotion.AnimationsEnabled || !_root.IsLoaded || _suspended)
        {
            _chromeRun = null;
            DrawChrome(to);
            ChromeStands();
            return;
        }

        _chromeRun = (_chrome, null);
        CompositionTarget.Rendering += OnChromeFrame;

        DrawChrome(_chrome);
    }

    private void OnChromeFrame(object? sender, object args)
    {
        if (_chromeRun is not { } run || _closed)
        {
            CompositionTarget.Rendering -= OnChromeFrame;
            return;
        }

        if (run.Began is not { } began)
        {
            _chromeRun = run with { Began = Stopwatch.GetTimestamp() };
            return;
        }

        var ms = Stopwatch.GetElapsedTime(began).TotalMilliseconds;
        DrawChrome(EditChrome.At(run.From, _chromeTo, ms));
        if (EditChrome.Done(_chromeTo, ms))
        {
            FinishChrome();
        }
    }

    /// <summary>[S-23582] What is under way is drawn as it ends, now.</summary>
    private void FinishChrome()
    {
        if (_chromeRun is null)
        {
            return;
        }

        _chromeRun = null;
        CompositionTarget.Rendering -= OnChromeFrame;
        DrawChrome(_chromeTo);
        ChromeStands();
    }

    /// <summary>The change is over: what it no longer shows goes.</summary>
    private void ChromeStands()
    {
        if (_chromeTo.OtherMarks >= 1 || _chromeTo.Marks <= 0)
        {
            _heldMarks = [];
        }

        if (!EditMode)
        {
            EndLeaving();
        }

        if (_addGoes is { } gone)
        {
            FinishAddViewBar(gone);
        }
    }

    /// <summary>[S-23580] Every part at its strength in <paramref name="look"/>.</summary>
    private void DrawChrome(EditChromeLook look)
    {
        _chrome = look;
        var lift = EditChrome.Lift(look.Bar, EditBar.BarHeight + ChromeTopMargin);
        _editBar.Opacity = _flyoutLayer.Opacity = look.Bar;
        _barSlide.Y = _flyoutSlide.Y = lift;

        // [S-14916] While a placement is aimed the gallery's layer draws the cards that follow the pointer, never the gallery.
        var aims = _host.Placing is not null;
        _galleryLayer.Opacity = aims ? 1 : look.Bar;
        _gallerySlide.Y = aims ? 0 : lift;
        _placementHint.Opacity = 1 - look.Bar;

        _gridOverlay.SetStrength(look.Grid, look.Centre);

        // The marks' plates are whole outside edit mode too, where an icon's move draws on them ([S-11881]).
        _markerLayer.SetStrength(PlatesStrength);

        if (look.OtherMarks >= 1 || look is { Editing: > 0, Marks: <= 0 })
        {
            SetNear(NoneNear);
        }

        DrawMarks();

        // [S-23585] By edit mode's own strength: a gesture never moves the view bar.
        _viewBarSlide.Y = _viewBarRun.From * (EditMode ? 1 - look.Editing : look.Editing);
        _barLayer.Opacity = _viewBarRun.Fades ? look.Editing : 1;

        // [S-24390] The view bar names the views there are: away with the edit bar while one is being added.
        if ((_addView ?? _addGoes) is not null)
        {
            _barLayer.Opacity *= EditMode ? look.Bar : 1;
            DrawAddViewBar(look);
        }
    }

    /// <summary>How strongly the marks' plates are drawn: they come and go with edit mode, and are whole outside it.</summary>
    private double PlatesStrength => EditMode || _leaving ? _chrome.Marks : 1;

    /// <summary>Every card's marks at its strength, over the plates' own and never twice: they fade with edit mode as the bar does.</summary>
    private void DrawMarks()
    {
        var editing = EditMode || _leaving;
        foreach (var card in _cards)
        {
            card.SetEditStrength(_chrome.Editing, editing ? _chrome.MarksOf(_heldMarks.Contains(card), _nearMarks.GetValueOrDefault(card.Model.Id)) : 1, PlatesStrength);
        }
    }

    private static readonly Dictionary<string, double> NoneNear = [];

    /// <summary>
    /// [S-23588] The strength of the marks of the widgets near what a gesture holds in edit mode, by widget id. Kept when it is let
    /// go, until all marks are back, so they never dip on the way.
    /// </summary>
    private Dictionary<string, double> _nearMarks = NoneNear;

    /// <summary>[S-23588] The widgets near <paramref name="box"/>, where what is held would land, show their marks, fading as the local grid does; none with null.</summary>
    private void MarkNear(FracRect? box)
    {
        SetNear(box is { } at
            ? LocalGrid.Borders(at, [], _cards.Where(c => !_heldMarks.Contains(c) && c.Visibility == Visibility.Visible && c.IsShown(EditMode)).Select(c => (c.Model.Id, c.LiveRect)), Metrics)
            : NoneNear);
        DrawMarks();
    }

    /// <summary>[S-23588] Near what is held a widget shows its corners alone, as the held one does; its edge bars are back with all marks.</summary>
    private void SetNear(Dictionary<string, double> near)
    {
        if (near.Count == 0 && _nearMarks.Count == 0)
        {
            return;
        }

        foreach (var card in _cards)
        {
            var (was, now) = (_nearMarks.ContainsKey(card.Model.Id), near.ContainsKey(card.Model.Id));
            if (was != now)
            {
                // [S-24580] One that is moved now shows its corners alone whatever it was near before.
                card.ShowCornersAlone(now || (_move is { Moved: true } move && move.Cards.Exists(c => ReferenceEquals(c.Card, card))));
            }
        }

        _nearMarks = near;
    }

    /// <summary>[S-23584] Edit mode begins: whatever was still going of it is taken away or taken over.</summary>
    private void BeginEntering()
    {
        if (_leaving)
        {
            TakeAwayLeft();
        }
    }

    /// <summary>
    /// [S-23584] Edit mode ends: the desktop is the locked one at once (what is pressed, what the keys do), and what edit mode
    /// drew stays to fade, unchanged and out of reach.
    /// </summary>
    private void BeginLeaving()
    {
        _leaving = true;
        foreach (var card in _cards)
        {
            card.HoldEditLook(true);
        }
    }

    /// <summary>[S-23584] What closes now goes at once, or as edit mode ends with the bar it hangs from.</summary>
    private void AfterLeaving(Action gone)
    {
        if (_leaving)
        {
            _afterLeaving.Add(gone);
        }
        else
        {
            gone();
        }
    }

    /// <summary>[S-23584] The look of edit mode is gone: the bar's buttons, the menus and the marks are let go ([S-3593]).</summary>
    private void EndLeaving()
    {
        if (!_leaving)
        {
            return;
        }

        TakeAwayLeft();
        DropRestingGalleries();
        _editBar.Release();
        _editBar.Visibility = Visibility.Collapsed;
        _gridOverlay.Visibility = Visibility.Collapsed;
        DrawChrome(_chrome);
        SyncFrame();
        RefreshViewBar();
    }

    private void TakeAwayLeft()
    {
        _leaving = false;
        _viewBarRun = default;
        foreach (var gone in _afterLeaving)
        {
            gone();
        }

        _afterLeaving.Clear();
        foreach (var card in _cards)
        {
            card.HoldEditLook(false);
        }
    }

    /// <summary>
    /// [S-23585] The view bar where edit mode wants it: it glides to its new place (it clears the edit bar at the top) and fades in or out where
    /// edit mode alone shows it ([S-907]).
    /// </summary>
    private void ViewBarFollows()
    {
        var shown = _viewBar.Visibility == Visibility.Visible;
        var top = Microsoft.UI.Xaml.Controls.Canvas.GetTop(_viewBar) + _viewBarSlide.Y;
        if (!EditMode && shown && ViewBarRules.Show(false, ViewBarRules.For(_host.State, _monitor.Id), _host.State.Views) == ViewBarShow.None)
        {
            // Kept as it stands; it goes with the rest (EndLeaving).
            _viewBarRun = (0, true);
            return;
        }

        _viewBarRun = default;
        RefreshViewBar();
        if (_viewBar.Visibility == Visibility.Visible)
        {
            _viewBarRun = shown ? (top - Microsoft.UI.Xaml.Controls.Canvas.GetTop(_viewBar), false) : (0, true);
        }
    }

    /// <summary>[S-23581] The local grid round where a placement's or a hand-off's widgets would land here, as round a move's; gone with the ghost. <paramref name="fenced"/>: a fence takes its icons.</summary>
    private void ShowGhostGrid(IReadOnlyList<GhostOutline> outlines, bool fenced)
    {
        if (outlines.Count == 0)
        {
            HideGhostGrid();
            return;
        }

        _ghostGrid = true;

        // [S-25109] Icons about to be placed where the view's stand in cells: those they land in, none in a fence.
        var held = Enumerable.Range(0, outlines.Count).ToDictionary(i => "ghost:" + i, i => outlines[i].Rect, StringComparer.Ordinal);
        var cells = AppHost.IconLanding(this, held, joining: fenced ? [] : [.. held.Keys.Where((_, i) => outlines[i].Config is IDesktopItemConfig)]);
        ShowLocalGrid(BlockGeometry.Bounds([.. outlines.Select(o => o.Rect)]), cells: [.. cells.Values], rest: Rest(held, cells));
    }

    private void HideGhostGrid()
    {
        if (_ghostGrid)
        {
            _ghostGrid = false;
            ShowLocalGrid(null);
            if (_host.Placing is not null)
            {
                // Aimed at another display now.
                MarkNear(null);
            }
        }
    }

    private bool _ghostGrid;

    /// <summary>[S-23581] A placement here lands where the pointer lets go (dragged off the widget or the icon gallery), not on a click.</summary>
    internal bool DragsPlacement => _galleryHeld;

#if DEBUG
    /// <summary>Debug renders: the change under way drawn <paramref name="ms"/> in and held there; <see cref="FinishChromeForCheck"/> ends it.</summary>
    internal void ChromeAtForCheck(double ms)
    {
        if (_chromeRun is { } run)
        {
            CompositionTarget.Rendering -= OnChromeFrame;
            DrawChrome(EditChrome.At(run.From, _chromeTo, ms));
        }
    }

    internal void FinishChromeForCheck() => FinishChrome();

    /// <summary>Debug checks: what is drawn of edit mode now, and whether it is on its way.</summary>
    internal (EditChromeLook Look, bool Runs) ChromeForCheck => (_chrome, _chromeRun is not null);

    /// <summary>How far the edit bar stands out over the surface's top edge (DIPs), slid away; a picture of the surface is that much taller.</summary>
    internal double BarAboveForCheck => _editBar.Visibility == Visibility.Visible ? Math.Max(0, -(_editBar.Margin.Top + _barSlide.Y)) : 0;
#endif
}
