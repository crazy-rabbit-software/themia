using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell.Motion;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Motion;
using Themia.Core.Widgets;

namespace Themia.App.Shell;

/// <summary>[S-24394] [S-24398] A view that is in no state, shown on this display as it will stand once added.</summary>
internal sealed partial class DesktopWindow
{
    /// <summary>
    /// [S-24398] One view of add-view mode on the display: every widget a real card on its sample, every desktop icon the real one, each
    /// where the view has it, in the user's own look over the wallpaper. Its cards stand on a preview's host, so nothing of it
    /// is stored, synced or clickable. Built as a view switch is: a few cards a frame in the order the wave reaches them
    /// ([S-23502]), the wave from the press that chose it ([S-23510]). Everything it built goes with <see cref="Dispose"/>.
    /// </summary>
    private sealed class ViewPreview : IDisposable
    {
        private readonly DesktopWindow _on;
        private readonly PreviewCardHost _host;
        private readonly ScreenMetrics _screen;
        private readonly IntroPlan _plan;
        private readonly FrameBuild<WidgetInstance> _build;
        private readonly Dictionary<string, int> _order;
        private readonly List<WidgetCard> _cards = [];
        private readonly List<WidgetCard> _slice = [];
        private readonly Action _built;
        private MotionShow? _show;
        private bool _gone;

        /// <param name="on">The surface it is shown on.</param>
        /// <param name="view">The view, as it will be added.</param>
        /// <param name="samples">What its widgets read in place of this PC.</param>
        /// <param name="ticker">A ticker that stands still.</param>
        /// <param name="from">Where the wave begins; null: it stands at once (it follows a change of the desktop).</param>
        /// <param name="built">Its last card stands; not called for a view with none.</param>
        public ViewPreview(DesktopWindow on, ViewState view, SampleWorld samples, Ticker ticker, DipPoint? from, Action built)
        {
            _on = on;
            _built = built;
            View = view;
            _screen = on.OwnMetrics;
            _host = new Host(ticker, on.WindowsBackdrop, _screen) { Design = on.Design, Samples = samples };
            var layout = view.Arrangement;
            var hidden = on._host.FenceHidden(layout, _screen);
            _order = Order(on, layout);
            _plan = on.PlanIntro(layout, from ?? IntroWave.Fixed, _screen, hidden);
            _build = new FrameBuild<WidgetInstance>(BuildOne, OnSlice);
            if (from is not null)
            {
                Play();
            }

            var shown = layout.Widgets.Where(w => !hidden.Contains(w.Id)).OrderBy(_plan.StartOf).ToList();
            if (shown.Count == 0)
            {
                Stands = true;
                return;
            }

            _build.Start(shown);
        }

        public ViewState View { get; }

        /// <summary>The cards' layer; put on the surface by who made this.</summary>
        public Canvas Layer { get; } = new() { IsHitTestVisible = false };

        /// <summary>Every card stands (their samples may still load).</summary>
        public bool Stands { get; private set; }

        public bool Plays => _show is not null;

#if DEBUG
        internal IReadOnlyList<WidgetCard> Cards => _cards;

        /// <summary>When its first cards stood, in ms after it was asked for, and its last.</summary>
        internal (double First, double Last) TookMs { get; private set; }

        /// <summary>When it was asked for: before its view was made.</summary>
        internal long Asked { get; init; } = System.Diagnostics.Stopwatch.GetTimestamp();
#endif

        public void Dispose()
        {
            if (_gone)
            {
                return;
            }

            _gone = true;
            _build.Drop();
            _show?.Stop();
            foreach (var card in _cards.Concat(_slice))
            {
                card.Detach();
            }

            // The layer keeps them: who made this has taken it off the surface already, whole.
            _cards.Clear();
            _slice.Clear();
        }

        private static Dictionary<string, int> Order(DesktopWindow on, Arrangement layout)
            => DesktopFences.PaintOrder(on._host.FencesOf(layout)).Select((w, i) => (w.Id, i)).DistinctBy(p => p.Id).ToDictionary(p => p.Id, p => p.i, StringComparer.Ordinal);

        /// <summary>The user's own view-change intro ([S-1001]), none while Windows' animations are off or it is set to none.</summary>
        private void Play()
        {
            var style = IntroMotion.StyleFor(_on.Design, IntroMode.Transition);
            if (!IntroMotion.Plays(style, SystemMotion.AnimationsEnabled))
            {
                return;
            }

            try
            {
                _show = MotionShow.Start(
                    new MotionStage(Layer, _screen.Display.Width, _screen.Display.Height, _plan.Parts, DesignLook.CornerRadius(_on.Design.CornerRadiusPx)),
                    IntroMode.Transition,
                    style,
                    IntroMotion.MsFor(_on.Design, IntroMode.Transition),
                    _on.MountOverlay,
                    show =>
                    {
                        if (show.Overlay is { } overlay)
                        {
                            _on._root.Children.Remove(overlay.Element);
                        }

                        _show = null;
                    });
            }
            catch (Exception ex)
            {
                Log.Error(Scope, $"the preview's intro failed to start on {_on._monitor.GdiName}", ex);
                _show?.Stop();
                _show = null;
            }
        }

        private void BuildOne(WidgetInstance model)
        {
            try
            {
                var card = new WidgetCard(_host, model);
                _slice.Add(card);
                Layer.Children.Add(card);
                card.ApplyEditMode(false);
                var scale = _on.ContentScale(model);
                card.ApplyContentScale(scale);

                // As PositionCard: an icon a fence holds in the box the fence laid it, the rest fitted to their sizing.
                var limits = model.Config is IDesktopItemConfig { HeldLook: not null } ? null : card.Limits;
                var rect = FenceCells.Painted(model.Rect, limits, model.Config, _screen, scale);
                card.SetLiveRect(rect);
                var cell = GridGeometry.PaintedCell(rect, _screen, _on.RasterScale);
                Canvas.SetLeft(card, cell.X);
                Canvas.SetTop(card, cell.Y);
                Canvas.SetZIndex(card, _order.GetValueOrDefault(model.Id));
                (card.Width, card.Height) = (cell.Width, cell.Height);
            }
            catch (Exception ex)
            {
                // No exception leaves a frame's callback: the others get their cards.
                Log.Error(Scope, $"no preview card for a {model.Kind} on {_on._monitor.GdiName}", ex);
            }
        }

        private void OnSlice(IReadOnlyList<WidgetInstance> models, bool last)
        {
            var built = _slice.ToList();
            _slice.Clear();
            _cards.AddRange(built);
            try
            {
                WidgetCard.Join(_cards, _screen, _on.RasterScale, editMode: false, static _ => 0);
                _show?.Add([.. built.Where(c => _plan.Index.ContainsKey(c.Model.Id)).Select(c => (c, _plan.Index[c.Model.Id]))]);
                if (last)
                {
                    _show?.Complete();
                }
            }
            catch (Exception ex)
            {
                Log.Error(Scope, $"the preview's cards could not be joined on {_on._monitor.GdiName}", ex);
                _show?.Stop();
            }

            // The icons and what a fence holds are the desktop's own, never a sample.
            var sampled = built.Where(c => c.Model.Config is not (IDesktopItemConfig or IHoldsDesktopItems)).ToList();
            if (sampled.Count > 0)
            {
                _ = SampleCards.ShowAsync(sampled, () => _gone, Scope);
            }

            _on.RescueLayout();
#if DEBUG
            var ms = System.Diagnostics.Stopwatch.GetElapsedTime(Asked).TotalMilliseconds;
            TookMs = (TookMs.First > 0 ? TookMs.First : ms, ms);
#endif
            if (last && !_gone)
            {
                Stands = true;
                _built();
            }
        }

        /// <summary>The preview's cards' host: the display's own screen and wallpaper, nothing behind them.</summary>
        private sealed class Host(Ticker ticker, Backdrop? backdrop, ScreenMetrics metrics) : PreviewCardHost(ticker)
        {
            protected override ScreenMetrics? Screen => metrics;

            public override Backdrop? Backdrop => backdrop;
        }
    }
}
