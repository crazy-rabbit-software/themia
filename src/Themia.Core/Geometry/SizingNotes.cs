using System.Runtime.CompilerServices;
using Themia.Core.Diagnostics;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Geometry;

/// <summary>
/// [S-2447] The sizing each widget had when it was last noted, by instance (a placement: one a layout): what a config
/// change is compared with. A widget whose sizing changed since (its config changed: a style, a density, what it stands on,
/// [S-20060]) keeps its size where the new sizing holds it, and goes to the nearest it holds where not ([S-20068], [S-20069], <see cref="SizeFit.Refit"/>), on every layout of its view, each on its own metrics ([S-19605], <see cref="LayoutScreens.Of"/>:
/// a layout a display shows on that display's, one no display shows on its own grid's screen); a widget first seen (loaded, brought back by an undo) is noted as it is: being
/// shown never rewrites a rect ([S-2446]). [S-854] While the surface showing a layout has not settled, that layout's refit
/// waits (the old sizing stays noted there) and runs at the first refit on settled metrics; a layout no display shows is
/// always settled. [S-14104] Every refit moves the cards of its layout joined to the edge it moved with it
/// (<see cref="RefitJoins"/>), so joins hold on every layout.
/// </summary>
public sealed class SizingNotes
{
    private const string Scope = "sizing";

    private readonly ConditionalWeakTable<WidgetInstance, WidgetSizing> _noted = [];

    /// <summary>Note every widget's sizing as it is, refitting nothing.</summary>
    public void NoteAll(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        foreach (var widget in Placed(state))
        {
            _noted.AddOrUpdate(widget, SizeFit.Of(widget));
        }
    }

    /// <summary>
    /// [S-2447] [S-854] [S-19605] Refit every placement whose sizing changed since it was noted, on its layout's metrics
    /// among <paramref name="surfaces"/> (<see cref="LayoutScreens.Of"/>), and note every sizing. One whose layout's
    /// surface has not settled is left noted as it was, so it refits once that surface has. Returns how many rects changed.
    /// </summary>
    public int Refit(AppState state, IReadOnlyList<SurfaceMetrics> surfaces)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(surfaces);
        var changed = 0;
        foreach (var layout in state.Views.SelectMany(v => v.Layouts))
        {
            var on = LayoutScreens.Of(layout, surfaces);
            foreach (var widget in layout.Widgets)
            {
                var now = SizeFit.Of(widget);

                // [S-11887] A desktop icon's box is the desktop grid's (DesktopGrid: the icon size's two-line
                // cell, laid with the others), never refitted one by one at its own corner: that let icons of
                // a column grow into each other.
                if (_noted.TryGetValue(widget, out var was) && was != now && widget.Config is not IDesktopItemConfig)
                {
                    if (!on.Writable)
                    {
                        continue;
                    }

                    var stored = widget.Rect;
                    if (SizeFit.Refit(widget, on.Screen, WidgetScale.For(widget, on.Scale)))
                    {
                        changed++;

                        // [S-14104] The cards it touched on the edge that moved move with it: what was joined stays joined.
                        changed += Follow(layout.Widgets, widget, stored, on.Screen);
                    }
                }

                _noted.AddOrUpdate(widget, now);
            }
        }

        return changed;
    }

    /// <summary>[S-14104] Move the cards joined to <paramref name="refit"/>'s moved edge with it; one log line a group. Returns how many moved.</summary>
    private static int Follow(IReadOnlyList<WidgetInstance> widgets, WidgetInstance refit, FracRect before, ScreenMetrics screen)
    {
        var moved = 0;
        foreach (var shift in RefitJoins.Follow(widgets, refit, before, screen.GridArea))
        {
            var dip = shift.Delta * (shift.Vertical ? screen.Height : screen.Width);
            var edge = shift.Vertical ? "bottom" : "right";
            if (shift.Kept is { } why)
            {
                Log.Info(Scope, $"the cards joined to {refit.Config.Kind} {refit.Id}'s {edge} edge stay: moving them {dip:0.#} DIP would take them {why}");
                continue;
            }

            moved += shift.Moved.Count;
            Log.Info(Scope, $"{shift.Moved.Count} card(s) joined to {refit.Config.Kind} {refit.Id}'s {edge} edge moved {dip:0.#} DIP with it: {string.Join(", ", shift.Moved.Select(w => w.Id))}");
        }

        return moved;
    }

    /// <summary>[S-854] Whether a widget's refit is waiting: its sizing is not the one noted.</summary>
    public bool Waits(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return Placed(state).Any(w => w.Config is not IDesktopItemConfig
            && _noted.TryGetValue(w, out var was) && was != SizeFit.Of(w));
    }

    /// <summary>Every placement of every widget: each layout's boxes are refitted on their own.</summary>
    private static IEnumerable<WidgetInstance> Placed(AppState state)
        => state.Views.SelectMany(v => v.Layouts).SelectMany(l => l.Widgets);
}
