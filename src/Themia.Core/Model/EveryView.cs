using System.Text.Json;
using Themia.Core.Desktop;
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
/// <para>
/// [S-25075] [S-25077] A fence among them holds the same icons on every view: each view has its own widget of each, under one key, and
/// they are one icon in one place, the fence (<see cref="DesktopHome.Place"/>).
/// </para>
/// </summary>
public sealed class EveryView
{
    /// <summary>One view's own as a change left it; a fence's items, [S-25064] those of each of its tabs, and their icons on that view beside its other settings.</summary>
    private sealed record Mark(string WidgetId, FracRect Box, GridSpace Grid, ViewWidget Look, string Config, IReadOnlyDictionary<string, IReadOnlyList<string>> Items, IReadOnlyDictionary<string, IconMark> Icons)
    {
        /// <summary>[S-25064] What the tab <paramref name="tab"/> held; nothing where there was no such tab.</summary>
        public IReadOnlyList<string> Held(string tab) => Items.GetValueOrDefault(tab) ?? [];
    }

    /// <summary>An icon a fence held on one view.</summary>
    private sealed record IconMark(string WidgetId, ViewWidget Look, string Config);

    /// <summary>One view's own now.</summary>
    private sealed record Holder(ViewState View, ViewWidget Widget, string Id)
    {
        public IHoldsDesktopItems? Fence => Widget.Config as IHoldsDesktopItems;
    }

    /// <summary>Which views hold which, by the shared id and then the view's.</summary>
    private readonly Dictionary<string, Dictionary<string, Mark>> _held;

    private EveryView(Dictionary<string, Dictionary<string, Mark>> held) => _held = held;

    /// <summary>The state's marks now.</summary>
    public static EveryView Of(AppState state) => Of(state, null);

    /// <summary>The state's marks now, the boxes and looks as <paramref name="before"/> has them: what <see cref="Agree"/> left to <see cref="Follow"/>.</summary>
    private static EveryView Of(AppState state, EveryView? before)
    {
        ArgumentNullException.ThrowIfNull(state);
        var held = new Dictionary<string, Dictionary<string, Mark>>(StringComparer.Ordinal);
        foreach (var holder in Holders(state))
        {
            var was = before?._held.GetValueOrDefault(holder.Id)?.GetValueOrDefault(holder.View.Id);
            if (before is not null && was is null)
            {
                continue;
            }

            if (!held.TryGetValue(holder.Id, out var views))
            {
                held[holder.Id] = views = new(StringComparer.Ordinal);
            }

            var mark = MarkOf(holder, was);
            views.TryAdd(holder.View.Id, was is null ? mark : was with { Config = mark.Config, Items = mark.Items, Icons = mark.Icons });
        }

        return new EveryView(held);
    }

    /// <summary>
    /// Make every widget that stands on every view one again, <paramref name="before"/> being the marks from before the change.
    /// In this order:
    /// <list type="bullet">
    /// <item>What is no longer on every view goes from the others (<see cref="LetGo"/>).</item>
    /// <item>The rest take the box, look and settings of the one that changed, and a view without it gets it, last in the
    /// drawing order.</item>
    /// <item>[S-25077] A fence's icons are the same on each: one put in or taken out on a view is in it or out of it on all.</item>
    /// </list>
    /// Returns whether anything was written; <paramref name="placed"/> gets each fence put or moved on a view the change was not made on.
    /// </summary>
    public static bool Follow(AppState state, EveryView before, ICollection<(ViewState View, string WidgetId)>? placed = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(before);

        var wrote = LetGo(state, before);
        foreach (var group in Holders(state).GroupBy(h => h.Id, StringComparer.Ordinal).ToList())
        {
            wrote |= Spread(state, [.. group], before._held.GetValueOrDefault(group.Key), placed);
        }

        return wrote;
    }

    /// <summary>
    /// The first half of <see cref="Follow"/>, before anything looks at which view an icon is on.
    /// <list type="bullet">
    /// <item>One switched off loses the shared id; one switched on without an id gets one, and a second of one id in a view (a copy
    /// pasted beside it) an id of its own.</item>
    /// <item>One that a view had before and has no longer (deleted there, cut, or let go to stand there alone) goes from every
    /// other view, [S-25078] a fence with the icons it held there. A view that was deleted itself takes none with it.</item>
    /// </list>
    /// </summary>
    public static bool LetGo(AppState state, EveryView before)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(before);

        var wrote = Name(state);
        foreach (var group in Holders(state).GroupBy(h => h.Id, StringComparer.Ordinal).ToList())
        {
            var now = group.Select(h => h.View.Id).ToHashSet(StringComparer.Ordinal);
            if (before._held.GetValueOrDefault(group.Key) is { } was && was.Keys.Any(id => !now.Contains(id) && state.FindView(id) is not null))
            {
                foreach (var holder in group)
                {
                    TakeAway(holder.View, holder.Widget);
                }

                wrote = true;
            }
        }

        return wrote;
    }

    /// <summary>
    /// [S-25077] [S-25079] The fences that stand on every view hold the same icons by the same rules on each, in the middle of a change:
    /// what collects next (<see cref="DesktopFences.Collect"/>) finds one fence and not several that differ. Boxes, looks and the views
    /// that have none yet are <see cref="Follow"/>'s, which compares with the marks returned.
    /// </summary>
    public static EveryView Agree(AppState state, EveryView before)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(before);
        foreach (var group in Holders(state).Where(h => h.Fence is not null).GroupBy(h => h.Id, StringComparer.Ordinal).ToList())
        {
            var was = before._held.GetValueOrDefault(group.Key);
            _ = ShareConfig([.. group], was); // ignore: the marks say what is left to do
            _ = ShareItems([.. group], was);
        }

        return Of(state, before);
    }

    /// <summary>
    /// [S-25081] <paramref name="widget"/> of <paramref name="view"/> is about to move to another view: the others' own of it go first, so
    /// it lands as the only one, and is put on every view from there as a new one.
    /// </summary>
    public static void Uproot(AppState state, ViewState view, ViewWidget widget)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(widget);
        if (widget.Config is not IOnEveryView { EveryView: true, EveryViewId: { Length: > 0 } id } every)
        {
            return;
        }

        foreach (var holder in Holders(state).Where(h => !ReferenceEquals(h.View, view) && h.Id == id))
        {
            TakeAway(holder.View, holder.Widget);
        }

        every.EveryViewId = null;
    }

    /// <summary>
    /// [S-24620] [S-25062] An undo put the views' own ones of a widget that stands on every view back, each as it was when it went. The ones
    /// beside one that never went (<paramref name="stayed"/>) have its settings, and a fence's icons theirs: what the user set since is no part of the undo.
    /// </summary>
    internal static void CameBack(AppState state, IReadOnlySet<ViewWidget> stayed)
    {
        foreach (var group in Holders(state).GroupBy(h => h.Id, StringComparer.Ordinal).ToList())
        {
            var was = group.Where(h => stayed.Contains(h.Widget)).GroupBy(h => h.View.Id, StringComparer.Ordinal).ToDictionary(h => h.Key, h => MarkOf(h.First(), null), StringComparer.Ordinal);
            if (was.Count > 0 && group.Any(h => !stayed.Contains(h.Widget)))
            {
                _ = ShareConfig([.. group], was); // ignore: whether there was anything to tell
                _ = ShareIcons([.. group], was);
            }
        }
    }

    /// <summary>The widget leaves the view, a fence with the icons it holds there.</summary>
    private static void TakeAway(ViewState view, ViewWidget widget)
    {
        view.Remove(widget.Id);
        if (widget.Config is IHoldsDesktopItems fence)
        {
            TakeIcons(view, DesktopFences.AllOf(fence));
        }
    }

    /// <summary>The icons of <paramref name="keys"/> leave the view, but those a fence of it still holds.</summary>
    private static void TakeIcons(ViewState view, IEnumerable<string> keys)
    {
        var gone = new HashSet<string>(keys, DesktopItemKeys.Comparer);
        gone.ExceptWith(DesktopFences.Held(view));
        if (gone.Count > 0)
        {
            _ = view.RemoveAll(w => w.Config is IDesktopItemConfig icon && gone.Contains(DesktopItemKeys.Of(icon))); // ignore: how many there were
        }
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

    /// <summary>
    /// The one the change was made to: the first that is another widget than it was or differs by <paramref name="changed"/>, else one that
    /// was there before, else the first. One put on a view in this change says nothing.
    /// </summary>
    private static Holder Source(IReadOnlyList<Holder> held, Dictionary<string, Mark>? was, Func<Holder, Mark, bool> changed)
    {
        Holder? old = null;
        foreach (var holder in held)
        {
            if (was?.GetValueOrDefault(holder.View.Id) is not { } mark)
            {
                continue;
            }

            if (mark.WidgetId != holder.Widget.Id || changed(holder, mark))
            {
                return holder;
            }

            old ??= holder;
        }

        return old ?? held[0];
    }

    private static bool Spread(AppState state, IReadOnlyList<Holder> held, Dictionary<string, Mark>? was, ICollection<(ViewState View, string WidgetId)>? placed)
    {
        var wrote = ShareConfig(held, was) | ShareLook(held, was);
        var source = Source(held, was, static (h, mark) => mark.Box != BoxOf(h) || mark.Grid != h.View.Design.Grid);
        var (from, grid) = (BoxOf(source), source.View.Design.Grid);
        var moved = was is null || !was.TryGetValue(source.View.Id, out var old) || old.Box != from || old.Grid != grid;
        var all = new List<Holder>(held);
        foreach (var view in state.Views.Where(v => !ReferenceEquals(v, source.View)))
        {
            var box = On(from, grid, view.Design.Grid);
            if (held.FirstOrDefault(h => ReferenceEquals(h.View, view)) is not { } there)
            {
                var added = new WidgetInstance(source.Widget.Clone()) { Rect = box };
                if (added.Config is IHoldsDesktopItems fence)
                {
                    Empty(fence);
                    placed?.Add((view, added.Id));
                }

                view.Add(added);
                all.Add(new Holder(view, added.Widget, source.Id));
                wrote = true;
            }
            else if (moved && view.Design.Find(there.Widget.Id) is { } stands && stands.Rect != box)
            {
                stands.Rect = box;
                if (there.Fence is not null)
                {
                    placed?.Add((view, there.Widget.Id));
                }

                wrote = true;
            }
        }

        return wrote | ShareItems(all, was) | ShareIcons(all, was);
    }

    /// <summary>The settings of the one that changed on all of them, a fence's items aside.</summary>
    private static bool ShareConfig(IReadOnlyList<Holder> held, Dictionary<string, Mark>? was)
    {
        var source = Source(held, was, static (h, mark) => mark.Config != Json(h.Widget.Config));
        var json = Json(source.Widget.Config);
        var wrote = false;
        foreach (var other in held.Where(h => !ReferenceEquals(h, source) && Json(h.Widget.Config) != json))
        {
            var config = source.Widget.Config.Clone();
            var gone = new List<string>();
            if (other.Fence is { } own && config is IHoldsDesktopItems made)
            {
                // [S-25064] Each tab keeps what it holds here; with a tab that is no more, its icons go from this view: they are where it went.
                Empty(made);
                var tabs = FenceTabs.Of(made).ToDictionary(TabOf);
                foreach (var tab in FenceTabs.Of(own))
                {
                    if (tabs.TryGetValue(TabOf(tab), out var same))
                    {
                        same.Items = tab.Items;
                    }
                    else
                    {
                        gone.AddRange(tab.Items);
                    }
                }
            }

            other.Widget.Config = config;
            TakeIcons(other.View, gone);
            wrote = true;
        }

        return wrote;
    }

    private static bool ShareLook(IReadOnlyList<Holder> held, Dictionary<string, Mark>? was)
    {
        var source = Source(held, was, static (h, mark) => !mark.Look.SameLook(h.Widget));
        var wrote = false;
        foreach (var other in held.Where(h => !h.Widget.SameLook(source.Widget)))
        {
            other.Widget.CopyLookFrom(source.Widget);
            wrote = true;
        }

        return wrote;
    }

    /// <summary>
    /// [S-25077] One list of items on all of them, from what the change did to each: what it put in on one view is in on every view, what it
    /// took out on one is out on every view. An icon it moved into the fence of one view from that of another was put in there, for its icon on
    /// that view is another widget than before. Nothing is dropped because two of them changed at once.
    /// </summary>
    private static bool ShareItems(IReadOnlyList<Holder> held, Dictionary<string, Mark>? was)
    {
        if (held[0].Fence is null)
        {
            return false;
        }

        Mark? MarkOn(Holder holder) => was?.GetValueOrDefault(holder.View.Id);
        var icons = held.ToDictionary(h => h, h => IconsOf(h.View), (IEqualityComparer<Holder>)ReferenceEqualityComparer.Instance);
        var wrote = false;
        foreach (var holder in held)
        {
            // Its icon was taken off the view, and with it its place in the fence.
            if (MarkOn(holder) is { } mark)
            {
                foreach (var tab in FenceTabs.Of(holder.Fence!))
                {
                    wrote |= tab.Items.RemoveAll(key => mark.Icons.ContainsKey(key) && !icons[holder].ContainsKey(key)) > 0;
                }
            }
        }

        // [S-25064] Tab by tab, and the icons of all of them after: one that went from a tab to another stays the widget it is.
        var gone = held.ToDictionary(h => h, _ => new List<string>(), (IEqualityComparer<Holder>)ReferenceEqualityComparer.Instance);
        var tabs = held.ToDictionary(h => h, h => FenceTabs.Of(h.Fence!).ToDictionary(TabOf), (IEqualityComparer<Holder>)ReferenceEqualityComparer.Instance);
        foreach (var tab in tabs[held[0]].Keys)
        {
            wrote |= ShareTab([.. held.Where(h => tabs[h].ContainsKey(tab)).Select(h => (h, tabs[h][tab]))], tab, was, icons, gone);
        }

        foreach (var holder in held)
        {
            TakeIcons(holder.View, gone[holder]);
            foreach (var key in DesktopFences.AllOf(holder.Fence!).Where(key => !icons[holder].ContainsKey(key)).ToList())
            {
                if (held.Select(h => icons[h].GetValueOrDefault(key)).FirstOrDefault(icon => icon is not null) is not { } icon)
                {
                    continue;
                }

                // In the fence's corner until the fence is laid.
                var at = holder.View.Arrangement.Find(holder.Widget.Id)?.Rect ?? default;
                var added = new WidgetInstance(CopyOf(icon)) { Rect = new FracRect(at.X, at.Y, icon.Rect.W, icon.Rect.H) };
                holder.View.Add(added);
                icons[holder][key] = added;
                wrote = true;
            }
        }

        return wrote;
    }

    /// <summary><see cref="ShareItems"/> for the tab <paramref name="tab"/>, each holder's own beside it; what leaves it is added to <paramref name="gone"/>.</summary>
    private static bool ShareTab(IReadOnlyList<(Holder Holder, IHoldsDesktopItems Fence)> held, string tab, Dictionary<string, Mark>? was,
        Dictionary<Holder, Dictionary<string, WidgetInstance>> icons, Dictionary<Holder, List<string>> gone)
    {
        Mark? MarkOn(Holder holder) => was?.GetValueOrDefault(holder.View.Id);
        var known = new HashSet<string>(was?.Values.SelectMany(m => m.Held(tab)) ?? [], DesktopItemKeys.Comparer);
        bool Joined(Holder holder, string key) => MarkOn(holder) is { } mark
            ? !mark.Held(tab).Contains(key, DesktopItemKeys.Comparer) || (icons[holder].TryGetValue(key, out var icon) && mark.Icons.TryGetValue(key, out var old) && old.WidgetId != icon.Id)
            : !known.Contains(key);
        var joined = held.Select(h => h.Fence.Items.Where(key => Joined(h.Holder, key)).ToList()).ToList();
        var left = new HashSet<string>(held.SelectMany(h => MarkOn(h.Holder)?.Held(tab).Except(h.Fence.Items, DesktopItemKeys.Comparer) ?? []), DesktopItemKeys.Comparer);
        left.ExceptWith(joined.SelectMany(keys => keys));

        // The order of the one something was put in, else of the one that changed.
        var lead = Enumerable.Range(0, held.Count).Where(i => was is not null && MarkOn(held[i].Holder) is not null && joined[i].Count > 0).DefaultIfEmpty(-1).First();
        if (lead < 0)
        {
            var source = Source([.. held.Select(h => h.Holder)], was, (h, mark) => !mark.Held(tab).SequenceEqual(held.First(o => ReferenceEquals(o.Holder, h)).Fence.Items, DesktopItemKeys.Comparer));
            lead = Enumerable.Range(0, held.Count).First(i => ReferenceEquals(held[i].Holder, source));
        }

        var items = held[lead].Fence.Items.Where(key => !left.Contains(key)).ToList();
        foreach (var key in Enumerable.Range(0, held.Count).Where(i => i != lead).SelectMany(i => was is null ? held[i].Fence.Items : joined[i]))
        {
            if (!items.Contains(key, DesktopItemKeys.Comparer))
            {
                items.Add(key);
            }
        }

        var wrote = false;
        foreach (var (holder, fence) in held.Where(h => !h.Fence.Items.SequenceEqual(items, StringComparer.Ordinal)))
        {
            gone[holder].AddRange(fence.Items.Except(items, DesktopItemKeys.Comparer));
            fence.Items = [.. items];
            wrote = true;
        }

        return wrote;
    }

    /// <summary>[S-25077] The settings and the look of each icon the fence holds, from the view they were changed on.</summary>
    private static bool ShareIcons(IReadOnlyList<Holder> held, Dictionary<string, Mark>? was)
    {
        if (held[0].Fence is not { } fence || held.Count < 2)
        {
            return false;
        }

        var wrote = false;
        var icons = held.Select(h => (Icons: IconsOf(h.View), was?.GetValueOrDefault(h.View.Id)?.Icons)).ToList();
        foreach (var key in DesktopFences.AllOf(fence))
        {
            var all = icons.Where(i => i.Icons.ContainsKey(key)).Select(i => (Icon: i.Icons[key].Widget, Mark: i.Item2?.GetValueOrDefault(key))).ToList();
            if (all.Count < 2)
            {
                continue;
            }

            var json = all.ConvertAll(i => Json(i.Icon.Config));
            var from = Enumerable.Range(0, all.Count).Where(i => all[i].Mark is { } mark && (mark.WidgetId != all[i].Icon.Id || mark.Config != json[i] || !mark.Look.SameLook(all[i].Icon)))
                .DefaultIfEmpty(Math.Max(0, all.FindIndex(i => i.Mark is not null))).First();
            for (var i = 0; i < all.Count; i++)
            {
                if (json[i] != json[from])
                {
                    all[i].Icon.Config = CopyOf(all[from].Icon.Config);
                    wrote = true;
                }

                if (!all[i].Icon.SameLook(all[from].Icon))
                {
                    all[i].Icon.CopyLookFrom(all[from].Icon);
                    wrote = true;
                }
            }
        }

        return wrote;
    }

    /// <summary>Another view's widget of the same icon: a new widget under the one key, an own icon's too.</summary>
    private static ViewWidget CopyOf(WidgetInstance icon)
    {
        var copy = icon.Widget.Clone();
        copy.Config = CopyOf(icon.Config);
        return copy;
    }

    private static WidgetConfig CopyOf(WidgetConfig icon)
    {
        var copy = icon.Clone();
        ((IDesktopItemConfig)copy).ItemId = ((IDesktopItemConfig)icon).ItemId;
        return copy;
    }

    private static Dictionary<string, WidgetInstance> IconsOf(ViewState view)
    {
        var icons = new Dictionary<string, WidgetInstance>(DesktopItemKeys.Comparer);
        foreach (var widget in view.Arrangement.Widgets)
        {
            if (widget.Config is IDesktopItemConfig icon)
            {
                icons.TryAdd(DesktopItemKeys.Of(icon), widget);
            }
        }

        return icons;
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

    private static List<Holder> Holders(AppState state)
        =>
        [
            .. from view in state.Views
               from widget in view.Widgets
               where IdOf(widget.Config) is not null
               select new Holder(view, widget, IdOf(widget.Config)!),
        ];

    /// <summary>What the views' own ones of a widget that stands on every view share; null for one that stands on one view.</summary>
    internal static string? IdOf(object config) => config is IOnEveryView { EveryView: true, EveryViewId: { Length: > 0 } id } ? id : null;

    private static FracRect BoxOf(Holder holder) => holder.View.Design.Find(holder.Widget.Id)?.Rect ?? default;

    private static Mark MarkOf(Holder holder, Mark? was)
    {
        var icons = new Dictionary<string, IconMark>(DesktopItemKeys.Comparer);
        if (holder.Fence is { } fence && DesktopFences.AllOf(fence).Any())
        {
            var here = IconsOf(holder.View);
            foreach (var key in DesktopFences.AllOf(fence))
            {
                if (here.TryGetValue(key, out var icon))
                {
                    icons[key] = was?.Icons.GetValueOrDefault(key) is { } kept && kept.WidgetId == icon.Id ? kept : new IconMark(icon.Id, LookOf(icon.Widget), Json(icon.Config));
                }
            }
        }

        return new Mark(holder.Widget.Id, BoxOf(holder), holder.View.Design.Grid, LookOf(holder.Widget), Json(holder.Widget.Config),
            holder.Fence is { } held ? FenceTabs.Of(held).ToDictionary(TabOf, tab => (IReadOnlyList<string>)[.. tab.Items]) : [], icons);
    }

    /// <summary>[S-25064] What tells a tab from the others of its frame, the same on every view.</summary>
    private static string TabOf(IHoldsDesktopItems tab) => tab.TabId ?? string.Empty;

    private static void Empty(IHoldsDesktopItems fence)
    {
        foreach (var tab in FenceTabs.Of(fence))
        {
            tab.Items = [];
        }
    }

    private static ViewWidget LookOf(ViewWidget widget)
    {
        var look = new ViewWidget { Id = widget.Id, Config = widget.Config };
        look.CopyLookFrom(widget);
        return look;
    }

    /// <summary>A widget's settings as the file has them, a fence's without its items, which have a rule of their own.</summary>
    private static string Json(WidgetConfig config)
    {
        if (config is IHoldsDesktopItems fence && DesktopFences.AllOf(fence).Any())
        {
            config = config.Clone();
            Empty((IHoldsDesktopItems)config);
        }

        return JsonSerializer.Serialize(config, StateJson.WidgetConfig);
    }
}
