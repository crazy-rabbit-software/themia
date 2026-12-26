using System.Text.Json;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Services;
using Themia.App.Services.Files;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Motion;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell;

/// <summary>
/// [S-24390]..[S-24399] Add-view mode on this display (<see cref="AddViewMode"/>): the edit bar is away, the bar of views stands at the
/// foot, and the view chosen is shown for real over the whole display (<see cref="ViewPreview"/>) while the user's own widgets are out
/// of sight. Nothing is stored until Add; Cancel, Escape and whatever else takes the display lead back to exactly what was there.
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>What stands on the surface for the mode: a ground that takes every press, the view shown and the bar.</summary>
    private sealed class AddViewSession(DesktopWindow on, SampleWorld samples, Ticker ticker) : IDisposable
    {
        public AddViewMode Mode { get; } = new();

        public Grid Cover { get; } = new() { Background = Family.Brush(ColourRole.Clear), TabFocusNavigation = KeyboardNavigationMode.Cycle };

        public AddViewBar? Bar { get; set; }

        /// <summary>The view shown, and the one it takes the place of while it is built.</summary>
        public ViewPreview? Preview { get; set; }

        public ViewPreview? Before { get; private set; }

        /// <summary>What the view shown was made for.</summary>
        public NewViewDesk? Desk { get; set; }

        /// <summary>The look and the language the bar and the view shown are drawn in.</summary>
        public string Look { get; set; } = string.Empty;

        public SampleWorld Samples => samples;

        public Ticker Ticker => ticker;

        /// <summary>The views go, with everything they built.</summary>
        public void DropPreviews()
        {
            Drop(Before);
            Drop(Preview);
            (Before, Preview) = (null, null);
        }

        /// <summary>Another view is made in place of the one shown, which stays until <see cref="ShownInPlace"/>; one not whole yet goes.</summary>
        public void MakeAnother()
        {
            if (Before is null)
            {
                Before = Preview;
            }
            else
            {
                Drop(Preview);
            }

            Preview = null;
        }

        /// <summary>The view shown stands whole: the one it took the place of goes.</summary>
        public void ShownInPlace()
        {
            Drop(Before);
            Before = null;
        }

        private void Drop(ViewPreview? preview)
        {
            if (preview is not null)
            {
                _ = Cover.Children.Remove(preview.Layer);
                preview.Dispose();
            }
        }

        public void Dispose()
        {
            Bar?.Rest();
            DropPreviews();
            _ = on._root.Children.Remove(Cover);
            samples.Dispose();
            ticker.Dispose();
        }
    }

    /// <summary>The mode, while it lasts.</summary>
    private AddViewSession? _addView;

    /// <summary>[S-24399] The mode ended by Add: its view stays in sight until the real one stands under it.</summary>
    private AddViewSession? _addLands;

    /// <summary>The mode is over and its bar is on its way out.</summary>
    private AddViewSession? _addGoes;

    /// <summary>[S-24390] Whether add-view mode is on here.</summary>
    internal bool AddsView => _addView is not null;

    /// <summary>[S-24390] Add a view: the mode begins on this display, with edit mode where it was off. Whether it did.</summary>
    internal bool BeginAddView()
    {
        if (_closed || _suspended || _host.Placing is not null || _host.HoldsWidgets)
        {
            return false;
        }

        if (_addView is not null)
        {
            return true;
        }

        _host.SetEditMode(true);
        if (!Surface.Writable || Desk() is not { } desk || !GridBoxes.IsSane(desk.On.Grid))
        {
            Log.Warn(Scope, $"no view can be added on {_monitor.GdiName} yet: its size is not known");
            return false;
        }

        // One display at a time: the others go back to their views.
        foreach (var other in _host.Surfaces.Where(s => !ReferenceEquals(s, this)).ToList())
        {
            other.CancelAddView();
        }

        DropAddViewLeft();
        CloseFlyout(focusEntry: false);
        EndRunningIntro();

        var queue = _root.DispatcherQueue;
        var ticker = new Ticker(queue) { Still = true };
        var session = new AddViewSession(this, new SampleWorld(ticker, queue), ticker);
        TakePresses(session.Cover);
        _addView = session;
        SyncGround();
        _root.Children.Insert(_root.Children.IndexOf(_placementHint) + 1, session.Cover);
        _widgetLayer.Opacity = 0;
        FillAddViewBar(session);
        ShowPreview(session, desk, _pressAt ?? IntroWave.Fixed);
        SyncChrome();
        PlaceNotices();
        return true;
    }

    /// <summary>What a view is made for here and now.</summary>
    private NewViewDesk? Desk()
        => OwnMetrics is { IsUsable: true } metrics
            ? new NewViewDesk(ScaleScreen.Of(metrics), SizesNow.Scale, HostDesktopItems.Instance.Items, ViewForThisMonitor(_host.State).IconLook)
            {
                Name = Str.App_ViewN.Format(("n", _host.State.Views.Count + 1)),
            }
            : null;

    private string AddViewLook() => $"{Strings.Current}|{DesignApplier.IsDark}|{RasterScale}|{JsonSerializer.Serialize(Design, StateJson.DesignState)}";

    /// <summary>The ground of the mode: every press, turn of the wheel and right-click that nothing on it takes ends there.</summary>
    private static void TakePresses(Grid cover)
    {
        cover.PointerPressed += (_, e) => e.Handled = true;
        cover.PointerMoved += (_, e) => e.Handled = true;
        cover.PointerReleased += (_, e) => e.Handled = true;
        cover.PointerWheelChanged += (_, e) => e.Handled = true;
        cover.RightTapped += (_, e) => e.Handled = true;
        cover.DoubleTapped += (_, e) => e.Handled = true;
    }

    private void FillAddViewBar(AddViewSession session)
    {
        session.Look = AddViewLook();
        if (session.Bar is { } old)
        {
            old.Rest();
            _ = session.Cover.Children.Remove(old);
        }

        var bar = new AddViewBar(session.Mode, WindowsBackdrop, ChooseView, AddShownView, CancelAddView);
        session.Bar = bar;
        bar.Place(WorkArea, Metrics);
        session.Cover.Children.Add(bar);
        bar.SizeChanged += (_, _) =>
        {
            DrawAddViewBar(_chrome);
            PlaceNotices();
        };
        bar.Loaded += (_, _) => bar.ShowChosen(FocusState.Programmatic);
        DrawAddViewBar(_chrome);
    }

    private void ShowPreview(AddViewSession session, NewViewDesk desk, DipPoint? from)
    {
        session.Bar?.Rest();
        if (from is not null)
        {
            session.DropPreviews();
        }
        else
        {
            // It follows a change of the desktop: what stands stays until the new one does.
            session.MakeAnother();
        }

        session.Desk = desk;
#if DEBUG
        var asked = System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        var made = NewViews.Make(session.Mode.Chosen.Template, desk);
        var preview = new ViewPreview(this, made, session.Samples, session.Ticker, from, () => OnPreviewBuilt(session))
        {
#if DEBUG
            Asked = asked,
#endif
        };
        session.Preview = preview;
        session.Cover.Children.Insert(session.Before is null ? 0 : 1, preview.Layer);
        if (preview.Stands)
        {
            OnPreviewBuilt(session);
        }
    }

    /// <summary>The view shown stands whole: the one before it goes, and the bar's pictures may be drawn.</summary>
    private void OnPreviewBuilt(AddViewSession session)
    {
        session.ShownInPlace();
        if (ReferenceEquals(session, _addView))
        {
            session.Bar?.Draw();
        }
    }

    /// <summary>[S-24392] A click on a view: shown at once, its wave from the click.</summary>
    private void ChooseView(int index)
    {
        if (_addView is { } session && session.Mode.Choose(index))
        {
            ShowChosenView(session, null);
        }
    }

    private void ShowChosenView(AddViewSession session, FocusState? focus)
    {
        session.Bar?.ShowChosen(focus);
        if (Desk() is { } desk)
        {
            ShowPreview(session, desk, _pressAt ?? IntroWave.Fixed);
        }
    }

    /// <summary>
    /// [S-24399] What the view shown was made for changed under it (an item came or went on the desktop, the display's size, the icons' or
    /// the design's look, the language): it is made again for what is there now, in place.
    /// </summary>
    private void SyncAddView()
    {
        if (_addView is not { } session || _addLands is not null || Desk() is not { } desk || session.Desk is not { } was)
        {
            return;
        }

        var look = AddViewLook();
        if (look != session.Look)
        {
            FillAddViewBar(session);
        }
        else if (desk with { Items = was.Items } == was && desk.Items.SequenceEqual(was.Items))
        {
            return;
        }

        if (!GridBoxes.IsSane(desk.On.Grid))
        {
            CancelAddView();
            return;
        }

        session.Bar?.Place(WorkArea, Metrics);
        ShowPreview(session, desk, null);
    }

    /// <summary>
    /// [S-24399] Add: the very view shown goes into the state, at the end and shown here, one undo step, and edit mode is back with its bar.
    /// Past the free limit nothing happens but the notice that says why ([S-1065]), and the mode stays.
    /// </summary>
    private void AddShownView()
    {
        if (_addView is not { Preview: { } preview } session)
        {
            return;
        }

        // The pass the change brings builds the real cards under the view shown (Relayout, OnSlice).
        _addLands = session;
        if (!_host.AddView(_monitor.Id, preview.View, session.Mode.Chosen.Template?.Count ?? 0))
        {
            _addLands = null;
            return;
        }

        _ = session.Mode.End(); // ignore: it was going, the check above says so
        _addView = null;
        session.Cover.IsHitTestVisible = false;
        session.Bar?.Rest();
        LeaveAddViewBar(session);
        if (!CardBuild.Busy)
        {
            ShowAdded();
        }
    }

    /// <summary>[S-24399] Every card of the view just added stands: it takes the place of the one shown until now, which looks the same.</summary>
    private void ShowAdded()
    {
        if (_addLands is { } session && _addView is null)
        {
            _addLands = null;
            _widgetLayer.Opacity = 1;
            session.DropPreviews();
            FinishAddViewBar(session);
        }
    }

    /// <summary>[S-24399] Cancel, Escape, edit mode left, or something else that takes the display: back to the view and the state there were.</summary>
    internal void CancelAddView()
    {
        if (_addView is not { } session)
        {
            return;
        }

        _ = session.Mode.End(); // ignore: it was going
        _addView = null;
        session.Cover.IsHitTestVisible = false;
        session.Bar?.Rest();
        session.DropPreviews();
        _widgetLayer.Opacity = 1;
        SyncGround();
        LeaveAddViewBar(session);
        FinishAddViewBar(session);
        if (!_suspended && !_closed && _root.IsLoaded && Metrics.IsUsable && _show is null)
        {
            // Its own view comes back as a view switched to does.
            var plan = PlanIntro(Layout, _pressAt ?? IntroWave.Fixed);
            if (Play(IntroMode.Transition, plan))
            {
                JoinShow(plan, _cards, last: !CardBuild.Busy);
            }
        }
    }

    /// <summary>The bar of views leaves as the edit bar comes back; the keyboard is the surface's again.</summary>
    private void LeaveAddViewBar(AddViewSession session)
    {
        _addGoes = session;
        if (EditMode)
        {
            _ = _root.Focus(FocusState.Programmatic); // ignore: the surface may not have the foreground
        }

        SyncChrome();
        PlaceNotices();
    }

    /// <summary>The mode's last trace goes where neither its bar nor its view is still needed.</summary>
    private void FinishAddViewBar(AddViewSession session)
    {
        if (ReferenceEquals(_addGoes, session) && _chromeRun is null && !ReferenceEquals(_addLands, session))
        {
            _addGoes = null;
            session.Dispose();
            DrawChrome(_chrome);
        }
    }

    /// <summary>What an ended mode still shows goes now: another begins, or the surface pauses or closes.</summary>
    private void DropAddViewLeft()
    {
        if (_addLands is not null)
        {
            _addLands = null;
            _widgetLayer.Opacity = 1;
        }

        if (_addGoes is { } goes)
        {
            _addGoes = null;
            goes.Dispose();
        }
    }

    /// <summary>[S-24399] The surface pauses or closes: the mode ends with it, at once.</summary>
    private void DropAddView()
    {
        if (_addView is { } session)
        {
            _ = session.Mode.End(); // ignore: it was going
            _addView = null;
            _addGoes = session;
            _widgetLayer.Opacity = 1;
        }

        DropAddViewLeft();
    }

    /// <summary>[S-24390] The bar of views comes from the foot as the edit bar goes at the top, and goes as it comes, or with edit mode.</summary>
    private void DrawAddViewBar(EditChromeLook look)
    {
        var bar = (_addView ?? _addGoes)?.Bar;
        bar?.Stand((1 - look.Bar) * look.Editing);
    }

    /// <summary>How much of the display's foot the bar of views takes: the notices stand over it.</summary>
    private double AddViewBarRoom => _addView?.Bar is { ActualHeight: > 0 and var tall } ? tall + ShellMetrics.Bar.Top : 0;

    /// <summary>[S-24393] A key while the mode is on; whether the mode has the keys. What it does not know goes nowhere.</summary>
    private bool AddViewKeyDown(KeyRoutedEventArgs args)
    {
        if (_addView is not { Bar: { } bar } session)
        {
            return false;
        }

        if (IsDown(Windows.System.VirtualKey.Menu))
        {
            // Windows' own chords.
            return true;
        }

        var key = WidgetKeys.FromVirtualKey((int)args.Key, IsDown(Windows.System.VirtualKey.Shift), IsDown(Windows.System.VirtualKey.Control), alt: false);
        var does = args.KeyStatus.WasKeyDown && key is WidgetKey.Enter or WidgetKey.Space or WidgetKey.Escape
            ? AddViewKey.None
            : session.Mode.Press(key, bar.FlowDirection == FlowDirection.RightToLeft, bar.CommandFocused);
        args.Handled = does != AddViewKey.Bar;
        switch (does)
        {
            case AddViewKey.Chosen:
                ShowChosenView(session, FocusState.Keyboard);
                break;
            case AddViewKey.Add:
                AddShownView();
                break;
            case AddViewKey.Cancel:
                CancelAddView();
                break;
        }

        return true;
    }

#if DEBUG
    /// <summary>Debug checks: what the mode shows now; null while it is off.</summary>
    internal (AddViewMode Mode, AddViewBar Bar, ViewState View, IReadOnlyList<WidgetCard> Cards, (double First, double Last) TookMs)? AddViewForCheck
        => _addView is { Bar: { } bar, Preview: { } preview } session ? (session.Mode, bar, preview.View, preview.Cards, preview.TookMs) : null;

    /// <summary>Debug checks: a click on the view at <paramref name="index"/>, its middle where the press was.</summary>
    internal void ChooseViewForCheck(int index)
    {
        if (_addView?.Bar?.DebugTiles[index] is { } tile)
        {
            var at = tile.TransformToVisual(_root).TransformPoint(new Windows.Foundation.Point(tile.ActualWidth / 2, tile.ActualHeight / 2));
            _pressAt = new DipPoint(at.X, at.Y);
            ChooseView(index);
        }
    }

    internal void AddShownViewForCheck() => AddShownView();

    /// <summary>Debug checks: why add-view mode is not at rest, or null.</summary>
    private string? AddViewBusyForCheck
        => _addLands is not null ? "the view added not shown yet"
            : _addGoes is not null ? "the bar of views on its way out"
            : _addView is { Preview.Stands: false } ? "the view previewed still being built"
            : _addView is { Preview.Plays: true } ? "the preview's intro playing"
            : null;
#endif
}
