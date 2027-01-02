using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-25003] [S-25005] [S-25006] Which fence comes first where several match, what a fence would take of the loose icons, and a
/// fence for new items filled once with what is on the desktop already.
/// </summary>
public static partial class DesktopFences
{
    /// <summary>[S-25005] Where a fence stands among its view's: where the user put it, and after those one he never placed.</summary>
    private static int Turn(IHoldsDesktopItems fence) => fence.Rules is { Place: > 0 } rules ? rules.Place : int.MaxValue;

    /// <summary>[S-25005] <see cref="Holders"/> in the order an item is offered to them: the user's, else the view's own.</summary>
    private static IEnumerable<(string Id, IHoldsDesktopItems Fence)> InTurn(ViewState view) => Holders(view).OrderBy(on => Turn(on.Fence));

    private static IEnumerable<FenceOn> InTurn(IEnumerable<FenceOn> fences) => fences.OrderBy(on => Turn(on.Fence));

    /// <summary>[S-25005] The fences of <paramref name="view"/> an item is offered to, the first first: every one with a rule but a search's.</summary>
    public static IReadOnlyList<IHoldsDesktopItems> Sorting(ViewState view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return [.. InTurn(view).Select(on => on.Fence).Where(f => f.Source != FenceSource.Search && f.Rules is { Any: true })];
    }

    /// <summary>[S-25005] The fence at <paramref name="from"/> of <see cref="Sorting"/> put at <paramref name="to"/>. False where nothing moved.</summary>
    public static bool Reorder(ViewState view, int from, int to)
    {
        var fences = Sorting(view).ToList();
        if (from == to || from < 0 || to < 0 || from >= fences.Count || to >= fences.Count)
        {
            return false;
        }

        var moved = fences[from];
        fences.RemoveAt(from);
        fences.Insert(to, moved);
        for (var i = 0; i < fences.Count; i++)
        {
            fences[i].Rules.Place = i + 1;
        }

        return true;
    }

    /// <summary>[S-25001] Whether a fence's rules ask for more of the desktop's items than their names and kinds.</summary>
    public static bool AskFacts(AppState state) => Asks(state, FenceRules.AskFacts, held: true);

    /// <summary>[S-25003] Whether a new day may change what a collecting fence shows.</summary>
    public static bool AskDays(AppState state) => Asks(state, FenceRules.AskDays, held: false);

    private static bool Asks(AppState state, Func<FenceRuleSet?, bool> asks, bool held)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Views.SelectMany(Holders).Any(on => (on.Fence.Source == FenceSource.Desktop || (held && on.Fence.Source == FenceSource.Held)) && asks(on.Fence.Rules));
    }

    private static Dictionary<string, DesktopItem> ByKey(IReadOnlyList<DesktopItem> listing)
    {
        var listed = new Dictionary<string, DesktopItem>(DesktopItemKeys.Comparer);
        foreach (var item in listing)
        {
            listed.TryAdd(item.Key, item);
        }

        return listed;
    }

    /// <summary>[S-13022] What <paramref name="fence"/> holds and shows no more: its rules do not match it. [S-25001] One they can't tell about stays.</summary>
    private static List<string> Stale(IHoldsDesktopItems fence, Dictionary<string, DesktopItem> listed, Func<string, DesktopItem>? own)
    {
        DesktopItem? Known(string key) => listed.TryGetValue(key, out var item) ? item : DesktopItemKeys.IsOwn(key) ? own?.Invoke(key) : null;
        return fence.Source switch
        {
            FenceSource.Search => [.. fence.Items],
            FenceSource.Desktop => [.. fence.Items.Where(key => Known(key) is { } item && !FenceRules.Takes(fence.Source, fence.Rules, item))],
            _ => [],
        };
    }

    /// <summary>
    /// [S-25126] [S-24953] The items of <paramref name="listed"/> that <paramref name="fence"/> of <paramref name="view"/> takes by its rules, in
    /// the desktop's order: free ones alone, for what a fence holds, on this view or another, is that fence's; from another view what its rules name.
    /// </summary>
    private static IReadOnlyList<DesktopItem> Loose(AppState state, ViewState view, IHoldsDesktopItems fence, IEnumerable<DesktopItem> listed)
    {
        var here = DesktopViews.Shown(view);
        var held = new HashSet<string>(AllHeld(state), DesktopItemKeys.Comparer);
        return DesktopItemOrder.Sort(listed.Where(item => !held.Contains(item.Key)
            && (here.Contains(item.Key) ? FenceRules.Matches(fence.Rules, item) : Names(fence, item))));
    }

    /// <summary>[S-25003] Whether <see cref="Collect"/> would move an icon: the desktop was read again and something is larger, older or points elsewhere now.</summary>
    public static bool WouldCollect(AppState state, IReadOnlyList<DesktopItem> listing, Func<string, DesktopItem>? own = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(listing);
        var listed = ByKey(listing);
        return state.Views.Exists(view => Holders(view).Any(on => on.Fence.Source == FenceSource.Desktop
            && (Stale(on.Fence, listed, own).Count > 0 || Loose(state, view, on.Fence, listed.Values).Count > 0)));
    }

    /// <summary>[S-25007] How many items of <paramref name="listing"/> the rules of the fence <paramref name="fenceId"/> match, and how many of them stand loose.</summary>
    public static (int Matching, int Loose) Counted(AppState state, string fenceId, IReadOnlyList<DesktopItem> listing)
    {
        ArgumentNullException.ThrowIfNull(listing);
        return Find(state, fenceId) is { } at
            ? (listing.Count(item => FenceRules.Matches(at.Fence.Fence.Rules, item)), Loose(state, at.Layout.View, at.Fence.Fence, listing).Count)
            : default;
    }

    /// <summary>
    /// [S-25006] The fence <paramref name="fenceId"/> of <paramref name="layout"/> takes, this once, every loose icon its rules match, at its
    /// end. Returns how many came from which view, the views in their order; empty for a fence that shows by itself what matches, or a search's.
    /// </summary>
    public static IReadOnlyList<(ViewState From, int Count)> SortNow(AppState state, Arrangement layout, string fenceId, IReadOnlyList<DesktopItem> listing, Func<string, WidgetInstance?>? icon = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(listing);
        if (On(layout).FirstOrDefault(on => string.Equals(on.Widget.Id, fenceId, StringComparison.Ordinal)) is not { Fence: { Source: FenceSource.Held } fence }
            || Loose(state, layout.View, fence, listing) is not { Count: > 0 } loose)
        {
            return [];
        }

        var stood = state.Views.Select(view => (View: view, Keys: loose.Select(i => i.Key).Where(DesktopViews.Shown(view).Contains).ToList())).ToList();
        MoveIn(layout, fenceId, [.. loose.Select(i => i.Key)], fence.Items.Count, icon);
        var now = new HashSet<string>(fence.Items, DesktopItemKeys.Comparer);
        return [.. stood.Select(s => (s.View, s.Keys.Count(now.Contains))).Where(s => s.Item2 > 0)];
    }
}
