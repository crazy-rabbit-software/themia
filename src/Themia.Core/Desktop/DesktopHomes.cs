using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>[S-24950] Where a desktop item's icon stood: its view, its widget there, its box, and the fence that held it with its place in it.</summary>
public sealed record DesktopHome(string ViewId, ViewWidget? Widget, FracRect Rect, string? Fence, int Index)
{
    /// <summary>[S-25077] The one place the icon is in: its view, or the fence that holds it where that stands on every view (<see cref="EveryView"/>).</summary>
    public string Place { get; init; } = ViewId;
}

/// <summary>
/// [S-24950] [S-24951] One desktop item, one view: which view has each item's icon, as the last change left it, and the two rules
/// that keep it at one. <see cref="Follow"/>: an icon that joined another view leaves the one it was on. <see cref="Of(string)"/>:
/// where an item that no view has any more goes. Like <see cref="EveryView"/>, it compares with the marks from before the change, so
/// no command has to say what it did. Own icons ([S-5600]) are widgets of the one view they were placed on and not in here.
/// </summary>
public sealed class DesktopHomes
{
    private readonly Dictionary<string, DesktopHome> _homes;
    private readonly Dictionary<string, string> _shown;

    private DesktopHomes(Dictionary<string, DesktopHome> homes, Dictionary<string, string> shown) => (_homes, _shown) = (homes, shown);

    /// <summary>The state's icons now.</summary>
    public static DesktopHomes Of(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var homes = new Dictionary<string, DesktopHome>(DesktopItemKeys.Comparer);
        foreach (var view in state.Views)
        {
            foreach (var (key, home) in On(view))
            {
                homes.TryAdd(key, home);
            }
        }

        return new DesktopHomes(homes, new Dictionary<string, string>(state.MonitorViews, StringComparer.Ordinal));
    }

    /// <summary>Every desktop item <paramref name="view"/> has, and where there.</summary>
    internal static IEnumerable<KeyValuePair<string, DesktopHome>> On(ViewState view)
    {
        ArgumentNullException.ThrowIfNull(view);
        var held = new Dictionary<string, (string Fence, int Index, string Place)>(DesktopItemKeys.Comparer);
        foreach (var on in DesktopFences.On(view.Arrangement))
        {
            for (var i = 0; i < on.Fence.Items.Count; i++)
            {
                held.TryAdd(on.Fence.Items[i], (on.Key, i, EveryView.IdOf(on.Widget.Config) ?? view.Id));
            }
        }

        foreach (var widget in view.Arrangement.Widgets)
        {
            if (widget.Config is IDesktopItemConfig { Item: { Length: > 0 } key })
            {
                var at = held.Remove(key, out var fence) ? fence : ((string, int, string)?)null;
                yield return new(key, new DesktopHome(view.Id, widget.Widget, widget.Rect, at?.Item1, at?.Item2 ?? 0) { Place = at?.Item3 ?? view.Id });
            }
        }

        // Held with no icon yet: the fence is laid later in the same change.
        foreach (var (key, (fence, index, place)) in held.Where(h => !DesktopItemKeys.IsOwn(h.Key)))
        {
            yield return new(key, new DesktopHome(view.Id, null, default, fence, index) { Place = place });
        }
    }

    /// <summary>[S-24957] Whether an item has an icon in more than one place: a layout from before an icon had one view.</summary>
    public static bool Doubled(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var seen = new Dictionary<string, string>(DesktopItemKeys.Comparer);
        return state.Views.SelectMany(On).Any(at => !seen.TryAdd(at.Key, at.Value.Place) && seen[at.Key] != at.Value.Place);
    }

    /// <summary>
    /// [S-24951] Every item one icon again. One more than one view has stays on the view it joined in this change
    /// (<paramref name="before"/>: the icons from before it) and leaves the others. [S-24957] With nothing known from before (a layout
    /// that had every icon on every view) it stays in its fence, the one of the view <paramref name="main"/> first and then of the
    /// first view that has one; in no fence, on <paramref name="main"/>, else on the first view that has it. Returns how many
    /// icons left a view. [S-25077] A fence that stands on every view is one place: its icon is on each of them.
    /// </summary>
    public static int Follow(AppState state, DesktopHomes? before, string? main)
    {
        ArgumentNullException.ThrowIfNull(state);
        var holders = new Dictionary<string, List<DesktopHome>>(DesktopItemKeys.Comparer);
        foreach (var (key, home) in state.Views.OrderByDescending(v => string.Equals(v.Id, main, StringComparison.Ordinal)).SelectMany(On))
        {
            if (!holders.TryGetValue(key, out var at))
            {
                holders[key] = at = [];
            }

            at.Add(home);
        }

        var left = 0;
        foreach (var (key, at) in holders.Where(h => h.Value.Exists(home => home.Place != h.Value[0].Place)))
        {
            var was = before?._homes.GetValueOrDefault(key)?.Place;
            var stays = (was is null ? null : at.Find(home => home.Place != was)) ?? at.Find(home => home.Fence is not null) ?? at[0];
            foreach (var home in at.Where(home => home.Place != stays.Place))
            {
                DesktopViews.Leave(state.FindView(home.ViewId)!, key);
                left++;
            }
        }

        return left;
    }

    /// <summary>
    /// [S-24954] Where the icon of <paramref name="key"/> goes when no view has it any more: back where it stood while that view is
    /// there (an undone step took it away), and with the view gone to the view that took its place on the first of
    /// <paramref name="displays"/> that showed it (the main one first), at the same spot or the free one nearest it, or in the fence there
    /// that takes it by its rules. Null where nothing is known of it, or the view was shown nowhere: the view new items appear in.
    /// </summary>
    public DesktopLandingSpot? Of(AppState state, string key, IReadOnlyList<string> displays)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(displays);
        if (!_homes.TryGetValue(key, out var home))
        {
            return null;
        }

        if (state.FindView(home.ViewId) is not null)
        {
            return Back(home);
        }

        return displays.FirstOrDefault(id => _shown.GetValueOrDefault(id) == home.ViewId) is { } display
            ? Spot(home, state.ViewForMonitor(display).Id) with { Fence = null, Routed = true }
            : null;
    }

    /// <summary>[S-24956] The spot an icon goes back to: its very widget, in the fence that held it at its place there, else where it stood.</summary>
    internal static DesktopLandingSpot Back(DesktopHome home) => Spot(home, home.ViewId) with { Fence = home.Fence, Index = home.Index };

    /// <summary>A free icon's middle on <paramref name="view"/>; one a fence held had no place of its own.</summary>
    private static DesktopLandingSpot Spot(DesktopHome home, string view)
        => new(view, home.Fence is null ? home.Rect.X + (home.Rect.W / 2) : null, home.Fence is null ? home.Rect.Y + (home.Rect.H / 2) : null) { Widget = home.Widget };
}
