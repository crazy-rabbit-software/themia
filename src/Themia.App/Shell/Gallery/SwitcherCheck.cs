#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24620] [S-24621] Debug only: <c>--check switch 1 &lt;out.txt&gt; --widget</c>. A view switcher on a real host and surface off-screen:
/// one put on a view stands on every view, switches the display by its own keys in every style, moves, sets and goes as one, is one
/// step to undo, and one let go stands on its view alone.
/// </summary>
internal static class SwitcherCheck
{
    private const string Scope = "switcher-check";
    private static readonly WidgetId Kind = new("viewSwitcher");

    public static async Task<int> RunAsync(string? outPath)
    {
        var report = new CheckReport(Scope, outPath);
        StandInDesktop? desk = null;
        try
        {
            // The last one arranged on a larger display's grid.
            var grid = GridBoxes.Of(new SizeDip(1920, 1080));
            List<ViewState> views = [ViewState.Create("Home", grid), ViewState.Create("Work", grid), ViewState.Create("Music", new GridSpace(256, 144))];
            var state = new AppState { Views = views, ActiveViewId = views[0].Id };
            var display = Scope + "-display";
            state.ShowViewOn(display, views[0].Id);
            desk = StandInDesktop.Create(Scope + Environment.ProcessId, state);
            var (stand, host) = (desk, desk.Host);
            _ = desk.AddAtHundred(StandInDesktop.Display(display, StandInDesktop.OffScreen(1920, 1080)));
            desk.Show();
            await stand.ReadyAsync("the surface", looks: false).ConfigureAwait(true);
            var surface = desk.Surfaces[0];
            host.StartHistoryForCheck();

            // Read from the host each time: an undo gives it views of its own.
            ViewState View(int i) => host.State.Views[i];
            List<ViewWidget> Everywhere() => [.. host.State.Views.SelectMany(v => v.Widgets.Where(w => w.Kind == Kind))];
            bool Each(int count) => host.State.Views.All(v => v.Widgets.Count(w => w.Kind == Kind) == count);
            FracRect Box(int i) => View(i).Design.Widgets.Single(w => w.Kind == Kind).Rect;
            CellBox Cells(int i) => GridBoxes.Cells(Box(i), View(i).Design.Grid).Box;
            bool Placed() => Box(0) == Box(1) && (Cells(2).W, Cells(2).H) == (Cells(0).W, Cells(0).H);
            string Where() => string.Join(", ", host.State.Views.Select((v, i) => v.Widgets.Count(w => w.Kind == Kind) == 1 ? $"{v.Name} {Cells(i)} of {v.Design.Grid}" : $"{v.Name} {v.Widgets.Count}"));
            string Shown() => host.State.ViewForMonitor(display).Name;

            host.Mutate(_ => View(0).Add(WidgetInstance.Create(new WidgetPick(Kind), grid.Frac(new CellBox(48, 27, 32, 4)))));
            await stand.ReadyAsync("the switcher", looks: false).ConfigureAwait(true);
            report.Expect(Each(1) && Placed(), $"put on one view, it stands on every view in one place: {Where()}");
            report.Expect(Everywhere().Select(w => ((IOnEveryView)w.Config).EveryViewId).Distinct().Count() == 1, "as one");

            foreach (var style in WidgetStyles.For(Kind))
            {
                host.Mutate(s =>
                {
                    var on = s.ViewForMonitor(display).Widgets.Single(w => w.Kind == Kind);
                    WidgetStyles.Set(on.Config, style.Value);
                });
                await stand.ReadyAsync(style.Name, looks: false).ConfigureAwait(true);
                report.Expect(Everywhere().All(w => ((IStyled)w.Config).StyleValue == style.Value), $"{style.Name}: set on one view, set on all");

                var before = Shown();
                var keys = Keys(surface);
                report.Expect(keys is not null, $"{style.Name}: its card is drawn");
                _ = keys?.HandleKey(WidgetKey.Right);
                if (ViewSwitchRules.HasChips((ViewBarType)style.Value))
                {
                    report.Expect(Shown() == before, $"{style.Name}: an arrow marks the next view, and switches nothing yet");
                    _ = keys?.HandleKey(WidgetKey.Enter);
                }

                var next = host.State.Views[(host.State.Views.FindIndex(v => v.Name == before) + 1) % host.State.Views.Count].Name;
                await stand.ReadyAsync("the next view", looks: false).ConfigureAwait(true);
                report.Expect(Shown() == next, $"{style.Name}: the surface shows {Shown()} after {before}");
                report.Expect(Marked(surface) is { } marked && (marked == Shown() || marked.Length == 0), $"{style.Name}: the switcher there marks it");
                report.Expect(surface.ShownCards.Count(c => c.Model.Kind == Kind) == 1, $"{style.Name}: one switcher is on it");

                // The next style from the first view again, so no step goes past the end.
                host.ShowView(display, View(0).Id);
                await stand.ReadyAsync("the first view", looks: false).ConfigureAwait(true);
            }

            var steps = host.UndoStepsForCheck;
            var stood = Box(0);
            host.Mutate(_ => View(1).Design.Widgets.Single(w => w.Kind == Kind).Rect = grid.Frac(new CellBox(96, 54, 32, 4)));
            report.Expect(Placed() && Box(0) != stood, $"moved on one view, moved on all: {Where()}");
            report.Expect(host.UndoStepsForCheck == steps + 1, $"in one step ({steps} before, {host.UndoStepsForCheck} now)");
            host.Undo();
            report.Expect(Placed() && Box(0) == stood, $"and one undo puts it back on all: {Where()}");

            host.Mutate(s => s.Views.Add(ViewState.Create("Games")));
            report.Expect(Each(1), "a new view has it");

            host.Mutate(_ => View(0).RemoveAll(w => w.Kind == Kind));
            report.Expect(Everywhere().Count == 0, "deleted on one view, gone from all");
            host.Undo();
            report.Expect(Each(1), $"and one undo brings all back: {Where()}");

            host.Mutate(_ => ((IOnEveryView)View(1).Widgets.Single(w => w.Kind == Kind).Config).EveryView = false);
            report.Expect(Everywhere().Count == 1 && View(1).Widgets.Any(w => w.Kind == Kind), $"let go, it stands on its view alone: {Where()}");
            host.Undo();
            report.Expect(Each(1) && Everywhere().All(w => ((IOnEveryView)w.Config).EveryView), "and one undo has it on every view again");
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            desk?.Dispose();
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    private static IWidgetKeys? Keys(DesktopWindow surface) => surface.ShownCards.FirstOrDefault(c => c.Model.Kind == Kind)?.View as IWidgetKeys;

    /// <summary>The view the switcher's own part says is shown; empty for a style whose parts name none.</summary>
    private static string? Marked(DesktopWindow surface)
    {
        if (surface.ShownCards.FirstOrDefault(c => c.Model.Kind == Kind)?.View is not { } view)
        {
            return null;
        }

        var showing = Str.Shell_ViewBar_Showing.Text();
        return Parts(view).FirstOrDefault(p => AutomationProperties.GetItemStatus(p) == showing) is { } part
            ? AutomationProperties.GetName(part)
            : string.Empty;
    }

    private static IEnumerable<FrameworkElement> Parts(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is FrameworkElement part)
            {
                yield return part;
            }

            foreach (var deeper in Parts(child))
            {
                yield return deeper;
            }
        }
    }
}
#endif
