using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Themia.App.Shell.Motion;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Motion;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Shell;

/// <summary>
/// [S-1000..S-1013] The surface's intros: the startup intro on its first real layout, the view-change
/// intro when the display switches views, and the replays (the settings preview, the session unlock).
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>[S-1001] Which layout passes are armed. Per surface: each display plays its own.</summary>
    private readonly IntroArming _arming = new();

    /// <summary>The intro playing on this surface, or null.</summary>
    private MotionShow? _show;

    /// <summary>
    /// [S-1001] Which intro this layout pass plays, asked as it starts. Spends the arm only on a pass the user can see
    /// — the surface is loaded and has a size — so the startup intro is not played to nobody.
    /// </summary>
    private IntroMode? ArmedIntro(ViewState view)
    {
        if (!_root.IsLoaded || !Metrics.IsUsable)
        {
            return null;
        }

        var intro = _arming.OnLayout(view.Id);
        if (intro is not null)
        {
            // Kept for the passes that come while the view is still being built: they go on with the same wave.
            _waveFrom = intro == IntroMode.Transition && _switchAt is { } at ? at : IntroWave.Fixed;
            _switchAt = null;
        }

        return intro;
    }

    /// <summary>[S-23510] The last press on this surface; null once a key was pressed after it.</summary>
    private DipPoint? _pressAt;

    /// <summary>[S-23510] The press that led to the view change under way; null for none (a shortcut).</summary>
    private DipPoint? _switchAt;

    /// <summary>[S-23510] Where the wave of the view shown started.</summary>
    private DipPoint _waveFrom = IntroWave.Fixed;

    /// <summary>[S-23510] Run what changes the view shown here, its wave from the press that asked for it.</summary>
    private void SwitchFromPress(Action change)
    {
        _switchAt = _pressAt;
        change();
    }

    /// <summary>[S-23510] A press on the surface, whatever took it.</summary>
    private void NotePress(PointerRoutedEventArgs e)
    {
        var at = e.GetCurrentPoint(_root).Position;
        _pressAt = new DipPoint(at.X, at.Y);
        _switchAt = null;
    }

    /// <summary>[S-23510] The keyboard or a shortcut leads from here: no place on the screen does.</summary>
    private void ForgetPress() => _pressAt = _switchAt = null;

    /// <summary>
    /// [S-1011]/[S-1014] Replay <paramref name="mode"/>'s intro on the cards already here — the settings
    /// preview, or the session unlock. [S-1012] Refused while an intro is still playing, so a burst of
    /// slider changes does not restart the show on every step.
    /// </summary>
    public bool ReplayIntro(IntroMode mode)
    {
        if (_closed || _suspended || !_root.IsLoaded || !Metrics.IsUsable)
        {
            return false;
        }

        if (_show is not null)
        {
            Log.Debug(Scope, $"{mode} replay ignored on {_monitor.GdiName}: an intro is still playing");
            return false;
        }

        WakeFaded();
        var layout = Layout;
        var plan = PlanIntro(layout, IntroWave.Fixed);
        if (!Play(mode, plan))
        {
            return false;
        }

        JoinShow(plan, _cards, last: !CardBuild.Busy);
        return true;
    }

    /// <summary>
    /// [S-1017] First in every layout pass: a show still running ends now with every card at rest. The
    /// pass may rebuild, move or resize the cards it animates, and a show whose compositor never reported
    /// its end must not hold them hidden; the pass that starts a show starts it last, so this never ends it.
    /// </summary>
    private void EndRunningIntro()
    {
        if (_arming.BeginPass() && _show is { } show)
        {
            Log.Debug(Scope, $"{show.Mode} intro on {_monitor.GdiName} ended by a layout pass; every card at rest");
            show.Stop();
        }
    }

    private bool Play(IntroMode mode, IntroPlan plan)
    {
        var style = IntroMotion.StyleFor(Design, mode);
        if (!IntroMotion.Plays(style, SystemMotion.AnimationsEnabled))
        {
            return false;
        }

        // [S-1012] A view change replaces whatever was still playing: the old cards are gone already.
        _show?.Stop();

        try
        {
            _show = MotionShow.Start(
                new MotionStage(_widgetLayer, Metrics.Display.Width, Metrics.Display.Height, plan.Parts,
                    DesignLook.CornerRadius(Design.CornerRadiusPx)),
                mode,
                style,
                IntroMotion.MsFor(Design, mode),
                MountOverlay,
                OnShowEnded);
            _arming.ShowStarted();
        }
        catch (Exception ex)
        {
            // Cosmetic: a failed intro leaves the widgets at rest, which is where they belong anyway.
            Log.Error(Scope, $"the {mode} intro failed to start on {_monitor.GdiName}", ex);
            _show?.Stop();
            _show = null;
            return false;
        }

        return true;
    }

    /// <summary>[S-23510] The widgets of a layout as an intro meets them, by id, each at its place in the wave.</summary>
    private sealed record IntroPlan(IReadOnlyList<MotionPart> Parts, IReadOnlyDictionary<string, int> Index)
    {
        public double StartOf(WidgetInstance model) => Index.TryGetValue(model.Id, out var at) ? Parts[at].Wave.Start : 0;
    }

    /// <summary>[S-1002] [S-23510] The wave over the layout's widgets that draw something, before any card of it is built.</summary>
    private IntroPlan PlanIntro(Arrangement layout, DipPoint from) => PlanIntro(layout, from, Metrics, UndrawnIcons(layout));

    private IntroPlan PlanIntro(Arrangement layout, DipPoint from, ScreenMetrics screen, HashSet<string> hidden)
    {
        var scale = RasterScale;
        var shown = layout.Widgets.Where(w => !hidden.Contains(w.Id)).ToList();
        var index = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var widget in shown)
        {
            index.TryAdd(widget.Id, index.Count);
        }

        var members = _host.FencesOf(layout).Members;
        DipRect[] cells = [.. shown.Select(w => GridGeometry.PaintedCell(FenceCells.Painted(w.Rect, null, w.Config, screen, ContentScale(w)), screen, scale))];
        var wave = IntroWave.Of(
            cells,
            [.. shown.Select(w => CardJoins.Joins(ModuleCatalog.Of(w.Kind).Traits, WidgetGrounds.Of(Design.Background, w) == WidgetGround.Card))],
            [.. shown.Select(w => members.TryGetValue(w.Id, out var held) && index.TryGetValue(held.Fence.Widget.Id, out var fence) ? fence : -1)],
            screen.Display.Width,
            screen.Display.Height,
            scale,
            from);
        return new IntroPlan([.. shown.Select((w, i) => new MotionPart(w.Rect, cells[i], wave[i]))], index);
    }

    /// <summary>
    /// [S-23502] <paramref name="cards"/>, built and placed, take their places in the show that plays, if one does;
    /// <paramref name="last"/> when no card of the view is still to come. Cosmetic: a failure leaves every card at rest.
    /// </summary>
    private void JoinShow(IntroPlan plan, IEnumerable<WidgetCard> cards, bool last)
    {
        if (_show is not { } show)
        {
            return;
        }

        try
        {
            show.Add([.. cards.Where(c => c.Visibility == Visibility.Visible && plan.Index.ContainsKey(c.Model.Id)).Select(c => (c, plan.Index[c.Model.Id]))]);
            if (last)
            {
                show.Complete();
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"cards could not join the {show.Mode} intro on {_monitor.GdiName}", ex);
            show.Stop();
        }
    }

    /// <summary>[S-1005] The overlay goes under the widgets: they crash into the black, not behind it. [S-24435] Over the view's picture.</summary>
    private void MountOverlay(FrameworkElement overlay) => _root.Children.Insert(_root.Children.IndexOf(_ground) + 1, overlay);

    private void OnShowEnded(MotionShow show)
    {
        if (show.Overlay is { } overlay)
        {
            _root.Children.Remove(overlay.Element);
        }

        if (!ReferenceEquals(_show, show))
        {
            return;
        }

        _show = null;
        _arming.ShowEnded();
        PassFade();
    }
}
