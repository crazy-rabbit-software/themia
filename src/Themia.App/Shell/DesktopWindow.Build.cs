using System.Diagnostics;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Diagnostics;
using Themia.Core.Model;

namespace Themia.App.Shell;

/// <summary>
/// [S-23502] A view's cards built in slices. Building a full view, laying it out and drawing it took most of half a second of the UI
/// thread, and the press showed nothing until all of it was done. So the pass that changes the view takes the old cards off and lights
/// the view bar's chip, and every frame after it builds as many of the new cards as its <see cref="SliceMs"/> holds, in the order the
/// intro's wave reaches them ([S-23510]); each joins the wave as it comes. Any other layout pass meanwhile starts from the state as it
/// is then and goes on with what is left, and a move or a resize under way has it all built at once (<see cref="Relayout()"/>).
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>What one frame gives to building: with the cards' layout and drawing after it the frame stays near the display's pace.</summary>
    private const double SliceMs = 10;

    /// <summary>The widgets of the view shown whose cards are still to be built, the next one first; null when none are.</summary>
    private Queue<WidgetInstance>? _toBuild;

    private Arrangement? _buildLayout;
    private IntroPlan? _buildPlan;
    private bool _sweepAfterBuild;

    /// <summary>Build the cards of <paramref name="models"/> from the next frame on; <paramref name="sweep"/>: cards were released for them.</summary>
    private void BuildInSlices(Arrangement layout, IntroPlan plan, List<WidgetInstance> models, bool sweep)
    {
        _toBuild = new Queue<WidgetInstance>(models.OrderBy(plan.StartOf));
        _buildLayout = layout;
        _buildPlan = plan;
        _sweepAfterBuild |= sweep;
        CompositionTarget.Rendering += OnBuildFrame;
    }

    /// <summary>Build no further: the surface's cards go, or a layout pass takes over what is left.</summary>
    private void DropBuild()
    {
        if (_toBuild is null)
        {
            return;
        }

        CompositionTarget.Rendering -= OnBuildFrame;
        _toBuild = null;
        _buildLayout = null;
        _buildPlan = null;
    }

    private void OnBuildFrame(object? sender, object args)
    {
        if (_toBuild is not { } left || _buildLayout is not { } layout || _buildPlan is not { } plan)
        {
            return;
        }

        if (_move is not null || _blockResize is not null)
        {
            // The gesture reads every card of the view: the rest is built now.
            Relayout(Themia.Core.Storage.StateChange.None);
            return;
        }

        SwitchProfile.Lap("between slices");
        var from = Stopwatch.GetTimestamp();
        var built = new List<WidgetCard>();
        do
        {
            var model = left.Dequeue();
            try
            {
                built.Add(BuildCard(model));
            }
            catch (Exception ex)
            {
                // No exception leaves a frame's callback: this widget has no card until the next pass, the others get theirs.
                Log.Error(Scope, $"no card for a {model.Kind} on {_monitor.GdiName}", ex);
            }
        }
        while (left.Count > 0 && Stopwatch.GetElapsedTime(from).TotalMilliseconds < SliceMs);

        var last = left.Count == 0;
        _cards.AddRange(built);
        if (last)
        {
            // In the layout's order again, as a pass that builds them at once leaves them.
            var order = layout.Widgets.Select((w, i) => (w.Id, i)).DistinctBy(p => p.Id).ToDictionary(p => p.Id, p => p.i, StringComparer.Ordinal);
            _cards.Sort((a, b) => order.GetValueOrDefault(a.Model.Id).CompareTo(order.GetValueOrDefault(b.Model.Id)));
        }

        ApplyPaintOrder(layout);
        var fenced = HiddenByFences(layout);
        foreach (var card in built)
        {
            StandCard(card, fenced);
        }

        JoinCards();
        SwitchProfile.Lap("cards placed");
        JoinShow(plan, built, last);
        SwitchProfile.Lap("cards in the wave");
        RescueLayout();
        if (!last)
        {
            return;
        }

        DropBuild();
        FadeLeaving();
        PlaceFlyout();
        if (_sweepAfterBuild)
        {
            _sweepAfterBuild = false;
            SweepReleased();
        }
    }
}
