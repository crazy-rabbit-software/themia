using System.Text.Json;
using Themia.Core.Geometry;
using Themia.Core.Storage;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-24620] Widgets that stand on every view as one (<see cref="IOnEveryView"/>). Each view has its own <see cref="ViewWidget"/> of
/// it, as it has of a desktop icon, and they share an <see cref="IOnEveryView.EveryViewId"/>; <see cref="Follow"/> makes them one
/// again after every change: what was done to it on one view (moved, sized, set, coloured, deleted, let go) is done to it on all.
/// <para>
/// What was done is what differs from the marks taken after the change before (<see cref="Of"/>), so no command has to know of it.
/// </para>
/// </summary>
public sealed class EveryView
{
    /// <summary>One view's own as a change left it.</summary>
    private sealed record Mark(string WidgetId, FracRect Box, GridSpace Grid, ViewWidget Look, string Config);

    /// <summary>Which views hold which, by the shared id and then the view's.</summary>
    private readonly Dictionary<string, Dictionary<string, Mark>> _held;

    private EveryView(Dictionary<string, Dictionary<string, Mark>> held) => _held = held;

    /// <summary>The state's marks now.</summary>
    public static EveryView Of(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var held = new Dictionary<string, Dictionary<string, Mark>>(StringComparer.Ordinal);
        foreach (var (view, widget, id) in Holders(state))
        {
            if (!held.TryGetValue(id, out var views))
            {
                held[id] = views = new(StringComparer.Ordinal);
            }

            views.TryAdd(view.Id, MarkOf(view, widget));
        }

        return new EveryView(held);
    }

    /// <summary>
    /// Make every widget that stands on every view one again, <paramref name="before"/> being the marks from before the change.
    /// In this order:
    /// <list type="bullet">
    /// <item>One switched off loses the shared id; one switched on without an id gets one, and a second of one id in a view (a copy
    /// pasted beside it) an id of its own.</item>
    /// <item>One that a view had before and has no longer (deleted there, cut, or let go to stand there alone) goes from every
    /// other view. A view that was deleted itself takes none with it.</item>
    /// <item>The rest take the box, look and settings of the one that changed, and a view without it gets it, last in the
    /// drawing order.</item>
    /// </list>
    /// Returns whether anything was written.
    /// </summary>
    public static bool Follow(AppState state, EveryView before)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(before);

        var wrote = Name(state);
        foreach (var held in Holders(state).GroupBy(h => h.Id, StringComparer.Ordinal).ToList())
        {
            var was = before._held.GetValueOrDefault(held.Key);
            var now = held.ToDictionary(h => h.View.Id, h => h, StringComparer.Ordinal);
            if (was is not null && was.Keys.Any(id => !now.ContainsKey(id) && state.FindView(id) is not null))
            {
                foreach (var (view, widget, _) in held)
                {
                    view.Remove(widget.Id);
                }

                wrote = true;
                continue;
            }

            wrote |= Spread(state, Source(held, was), now, was);
        }

        return wrote;
    }

    /// <summary>The shared ids put right: none on one switched off, one on every one switched on, one of each in a view.</summary>
    private static bool Name(AppState state)
    {
        var wrote = false;
        foreach (var view in state.Views)
        {
            var here = new HashSet<string>(StringComparer.Ordinal);
            foreach (var config in view.Widgets.Select(w => w.Config).OfType<IOnEveryView>())
            {
                if (!config.EveryView)
                {
                    wrote |= config.EveryViewId is not null;
                    config.EveryViewId = null;
                }
                else if (string.IsNullOrEmpty(config.EveryViewId) || !here.Add(config.EveryViewId))
                {
                    config.EveryViewId = Guid.NewGuid().ToString("n");
                    here.Add(config.EveryViewId);
                    wrote = true;
                }
            }
        }

        return wrote;
    }

    /// <summary>The one the change was made to: the first that is no longer as it was, else a new one's only one, else the first.</summary>
    private static (ViewState View, ViewWidget Widget, string Id) Source(IEnumerable<(ViewState View, ViewWidget Widget, string Id)> held, Dictionary<string, Mark>? was)
    {
        var all = held.ToList();
        if (was is null)
        {
            return all[0];
        }

        foreach (var holder in all)
        {
            if (was.TryGetValue(holder.View.Id, out var mark) && !Same(mark, MarkOf(holder.View, holder.Widget)))
            {
                return holder;
            }
        }

        var old = all.FindIndex(h => was.ContainsKey(h.View.Id));
        return all[Math.Max(0, old)];
    }

    private static bool Spread(AppState state, (ViewState View, ViewWidget Widget, string Id) source, Dictionary<string, (ViewState View, ViewWidget Widget, string Id)> now, Dictionary<string, Mark>? was)
    {
        var mark = MarkOf(source.View, source.Widget);
        var moved = was is null || !was.TryGetValue(source.View.Id, out var old) || old.Box != mark.Box || old.Grid != mark.Grid;
        var wrote = false;
        foreach (var view in state.Views.Where(v => !ReferenceEquals(v, source.View)))
        {
            var box = On(mark.Box, mark.Grid, view.Design.Grid);
            if (!now.TryGetValue(view.Id, out var held))
            {
                var added = new WidgetInstance(source.Widget.Clone()) { Rect = box };
                view.Add(added);
                wrote = true;
                continue;
            }

            if (!held.Widget.SameLook(source.Widget))
            {
                held.Widget.CopyLookFrom(source.Widget);
                wrote = true;
            }

            if (Json(held.Widget) != mark.Config)
            {
                held.Widget.Config = source.Widget.Config.Clone();
                wrote = true;
            }

            if (moved && view.Design.Find(held.Widget.Id) is { } placed && placed.Rect != box)
            {
                placed.Rect = box;
                wrote = true;
            }
        }

        return wrote;
    }

    /// <summary>
    /// The box <paramref name="box"/> of a view arranged on <paramref name="from"/> as one arranged on <paramref name="to"/> has it:
    /// the same cells across and down, the same part of the free room before it, so one at an edge or in the middle stays there.
    /// </summary>
    internal static FracRect On(FracRect box, GridSpace from, GridSpace to)
    {
        if (from == to)
        {
            return box;
        }

        var cells = GridBoxes.Cells(box, from).Box;
        var (w, h) = (Math.Min(cells.W, to.Cols), Math.Min(cells.H, to.Rows));
        return to.Frac(new(Along(cells.X, from.Cols - cells.W, to.Cols - w), Along(cells.Y, from.Rows - cells.H, to.Rows - h), w, h));
    }

    private static int Along(int at, int free, int room) => free <= 0 ? Math.Min(at, room) : GridSpace.Nearest(at * (double)room / free);

    private static List<(ViewState View, ViewWidget Widget, string Id)> Holders(AppState state)
        =>
        [
            .. from view in state.Views
               from widget in view.Widgets
               where widget.Config is IOnEveryView { EveryView: true, EveryViewId.Length: > 0 }
               select (view, widget, ((IOnEveryView)widget.Config).EveryViewId!),
        ];

    private static Mark MarkOf(ViewState view, ViewWidget widget)
    {
        var look = new ViewWidget { Id = widget.Id, Config = widget.Config };
        look.CopyLookFrom(widget);
        return new Mark(widget.Id, view.Design.Find(widget.Id)?.Rect ?? default, view.Design.Grid, look, Json(widget));
    }

    private static bool Same(Mark was, Mark now)
        => was.WidgetId == now.WidgetId && was.Box == now.Box && was.Grid == now.Grid && was.Config == now.Config && was.Look.SameLook(now.Look);

    private static string Json(ViewWidget widget) => JsonSerializer.Serialize(widget.Config, StateJson.WidgetConfig);
}
