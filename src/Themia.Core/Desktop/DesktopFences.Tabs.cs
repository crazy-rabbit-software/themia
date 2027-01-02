using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-25050]..[S-25064] Several fences in one frame, each a tab of its title bar (owner, 2027-01-02, over [S-1902]: tabs of fences
/// come back). One widget, and every tab a fence config of its own: the widget's config is the tab shown, which carries the others
/// (<see cref="IHoldsDesktopItems.Tabs"/>). A fence without tabs is the frame of one.
/// <para>
/// So no widget has a parent and none is laid by another: the tabs are a list, and what is the frame's (the box, the title bar, its
/// background, standing on every view) is there once. What a fence holds and takes is asked of every tab (<see cref="On"/>); where an
/// icon stands, and what a point is over, of the one shown (<see cref="FenceOn.Shown"/>).
/// </para>
/// </summary>
public static partial class DesktopFences
{
    /// <summary>[S-25050] Every desktop item and own icon the frame <paramref name="shown"/> stands for holds, in any of its tabs.</summary>
    public static IEnumerable<string> AllOf(IHoldsDesktopItems shown) => FenceTabs.Of(shown).SelectMany(tab => tab.Items);

    /// <summary>[S-25050] The fence <paramref name="id"/> of <paramref name="layout"/>: a widget's id is its shown tab's, a tab's own (<see cref="FenceOn.Key"/>) that tab's, shown or not.</summary>
    public static FenceOn? At(Arrangement layout, string id)
    {
        foreach (var on in On(layout))
        {
            if (on.Is(id))
            {
                return on;
            }
        }

        return null;
    }

    /// <summary>
    /// [S-25050] <paramref name="tabs"/> are the frame's from now on, <paramref name="shown"/> the one it shows. What is the frame's goes with the
    /// shown one: the title bar (its icon is the tab's own) and standing on every view.
    /// </summary>
    internal static void Frame(ViewWidget widget, IReadOnlyList<IHoldsDesktopItems> tabs, IHoldsDesktopItems shown)
    {
        var was = (IHoldsDesktopItems)widget.Config;
        if (!ReferenceEquals(was, shown))
        {
            var head = was.Head;
            was.Head = OwnHead(head);
            (head.Title, head.Icon) = (shown.Head.Title, shown.Head.Icon);
            shown.Head = head;
            if (was is IOnEveryView before && shown is IOnEveryView now)
            {
                (now.EveryView, now.EveryViewId) = (before.EveryView, before.EveryViewId);
                (before.EveryView, before.EveryViewId) = (false, null);
            }

            widget.Config = (WidgetConfig)shown;
        }

        was.SetTabs([], 0);
        foreach (var tab in tabs)
        {
            tab.SetTabs([], 0);
        }

        shown.SetTabs([.. tabs.Where(tab => !ReferenceEquals(tab, shown))], Math.Max(0, tabs.ToList().IndexOf(shown)));
    }

    /// <summary>What a tab that is not shown keeps of a title bar: its own icon and title.</summary>
    private static HeadConfig OwnHead(HeadConfig head) => new() { Title = head.Title, Icon = head.Icon };

    private static string NewTabId() => Guid.NewGuid().ToString("n");

    /// <summary>[S-25051] Show the tab <paramref name="id"/> of its frame. A look: what is held and where stays. False where it is shown already, or gone.</summary>
    public static bool ShowTab(Arrangement layout, string id)
    {
        if (At(layout, id) is not { Shown: false } on)
        {
            return false;
        }

        Frame(on.Widget.Widget, FenceTabs.Of((IHoldsDesktopItems)on.Widget.Config), on.Fence);
        return true;
    }

    /// <summary>
    /// [S-25052] The fences <paramref name="ids"/> of <paramref name="layout"/> join the frame of the fence <paramref name="into"/> as tabs, each with its
    /// icons, rules and sorting (one that has tabs with all of them), before the tab at <paramref name="at"/> (past the last: at the end). Their own
    /// boxes and title bars go. <paramref name="show"/>: the first that joined is shown, else the one that was. Returns how many tabs joined.
    /// <para>[S-25064] One that stood on every view stands on this one alone first; where <paramref name="into"/> does, the joined tabs follow it.</para>
    /// </summary>
    public static int Combine(AppState state, Arrangement layout, string into, IReadOnlyList<string> ids, bool show, int at = int.MaxValue)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(ids);
        if (layout.Find(into) is not { Config: IHoldsDesktopItems shown } frame)
        {
            return 0;
        }

        var tabs = FenceTabs.Of(shown).ToList();
        var joined = new List<IHoldsDesktopItems>();
        foreach (var id in ids.Distinct(StringComparer.Ordinal).Where(id => !string.Equals(id, into, StringComparison.Ordinal)))
        {
            if (layout.Find(id) is not { Config: IHoldsDesktopItems other } widget)
            {
                continue;
            }

            EveryView.Uproot(state, layout.View, widget.Widget);
            if (other is IOnEveryView every)
            {
                (every.EveryView, every.EveryViewId) = (false, null);
            }

            joined.AddRange(FenceTabs.Of(other));
            layout.View.Remove(id);
            other.SetTabs([], 0);
            other.Head = OwnHead(other.Head);
        }

        if (joined.Count == 0)
        {
            return 0;
        }

        foreach (var tab in joined)
        {
            tab.TabId = NewTabId();
        }

        tabs.InsertRange(Math.Clamp(at, 0, tabs.Count), joined);
        Frame(frame.Widget, tabs, show ? joined[0] : shown);
        return joined.Count;
    }

    /// <summary>[S-25053] An empty fence <paramref name="made"/> joins the frame <paramref name="fenceId"/> right after the tab it shows, its items drawn as that one's, and is shown.</summary>
    public static bool AddTab(Arrangement layout, string fenceId, IHoldsDesktopItems made)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(made);
        if (layout.Find(fenceId) is not { Config: IHoldsDesktopItems shown } frame)
        {
            return false;
        }

        (made.IconLayout, made.IconSize, made.Style, made.Density) = (shown.IconLayout, shown.IconSize, shown.Style, shown.Density);
        made.TabId = NewTabId();
        var tabs = FenceTabs.Of(shown).ToList();
        tabs.Insert(tabs.IndexOf(shown) + 1, made);
        Frame(frame.Widget, tabs, made);
        return true;
    }

    /// <summary>[S-25054] The tab <paramref name="id"/> stands at <paramref name="to"/> among its frame's. The one shown stays. False where nothing moved.</summary>
    public static bool MoveTab(Arrangement layout, string id, int to)
    {
        if (At(layout, id) is not { } on)
        {
            return false;
        }

        var shown = (IHoldsDesktopItems)on.Widget.Config;
        var tabs = FenceTabs.Of(shown).ToList();
        var from = tabs.IndexOf(on.Fence);
        to = Math.Clamp(to, 0, tabs.Count - 1);
        if (from == to)
        {
            return false;
        }

        tabs.RemoveAt(from);
        tabs.Insert(to, on.Fence);
        Frame(on.Widget.Widget, tabs, shown);
        return true;
    }

    /// <summary>
    /// [S-25055] The tab <paramref name="id"/> is a fence on its own again: a widget like its frame at <paramref name="box"/>, with its icons, rules and
    /// sorting. [S-25064] Out of a frame on every view it stands on this view alone. Null where the frame has no other tab.
    /// </summary>
    public static WidgetInstance? Separate(Arrangement layout, string id, FracRect box)
    {
        if (TakeTab(layout, id) is not { } out_)
        {
            return null;
        }

        var (frame, tab) = out_;
        var head = ((IHoldsDesktopItems)frame.Config).Head.Clone();
        (head.Title, head.Icon) = (tab.Head.Title, tab.Head.Icon);
        (tab.Head, tab.TabId) = (head, null);
        var widget = new ViewWidget { Id = Guid.NewGuid().ToString("n"), Config = (WidgetConfig)tab };
        widget.CopyLookFrom(frame.Widget);
        var made = new WidgetInstance(widget) { Rect = box };
        layout.View.Add(made);
        return made;
    }

    /// <summary>[S-25055] Where a tab taken out of <paramref name="frame"/> stands: as large, right beside it or the free place nearest to there; with none, a step off it.</summary>
    public static FracRect Beside(Arrangement layout, WidgetInstance frame, ScreenMetrics screen)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(frame);
        var box = frame.Rect;
        if (!screen.IsUsable)
        {
            return box;
        }

        var right = box.Right + box.W <= 1 + Lattice.Epsilon;
        var held = Members(layout).Keys.ToHashSet(StringComparer.Ordinal);
        return DesktopGrid.NearestFree((box.W, box.H), right ? box.Right : Math.Max(0, box.X - box.W), box.Y, Occupancy.Of(DesktopGrid.Occupied(layout, held), screen), screen)
            ?? Snap(box with { X = Math.Min(1 - box.W, box.X + (box.W / 8)), Y = Math.Min(1 - box.H, box.Y + (box.H / 8)) }, screen);
    }

    /// <summary>The tab <paramref name="id"/> leaves its frame, which shows the next one where it was shown; null where it is the only one.</summary>
    private static (WidgetInstance Frame, IHoldsDesktopItems Tab)? TakeTab(Arrangement layout, string id)
    {
        if (At(layout, id) is not { } on)
        {
            return null;
        }

        var shown = (IHoldsDesktopItems)on.Widget.Config;
        var tabs = FenceTabs.Of(shown).ToList();
        if (tabs.Count < 2)
        {
            return null;
        }

        var at = tabs.IndexOf(on.Fence);
        tabs.RemoveAt(at);
        Frame(on.Widget.Widget, tabs, on.Shown ? tabs[Math.Min(at, tabs.Count - 1)] : shown);
        return (on.Widget, on.Fence);
    }

    /// <summary>
    /// [S-25056] The tab <paramref name="id"/> goes from <paramref name="view"/>, its icons back on the free desktop round its frame, as
    /// <see cref="PutBack"/> does for a whole one. Returns how many icons found no free spot; 0 where the frame has no other tab.
    /// </summary>
    public static int PutBackTab(ViewState view, string id, ScreenMetrics screen, SizeDip cellDip)
    {
        ArgumentNullException.ThrowIfNull(view);
        var layout = view.Arrangement;
        if (TakeTab(layout, id) is not { } gone)
        {
            return 0;
        }

        var icons = IconsByKey(layout);
        return StandFree(layout, Round(gone.Frame.Rect, gone.Tab.Items, icons, DesktopGrid.IconSize(cellDip, screen)), DesktopGrid.IconSize(cellDip, screen), screen);
    }

    /// <summary>The icons of <paramref name="keys"/>, each to the free spot nearest the corner of <paramref name="fence"/>.</summary>
    private static List<(WidgetInstance Icon, double? X, double? Y)> Round(FracRect fence, IEnumerable<string> keys, Dictionary<string, WidgetInstance> icons, (double W, double H) size)
        => [.. keys.Where(icons.ContainsKey).Select(key => (icons[key], (double?)(fence.X + (size.W / 2)), (double?)(fence.Y + (size.H / 2))))];

    /// <summary>[S-25063] The tabs of a loaded state made whole: none within a tab, each with an id of its own, the place of the one shown among them. Each repair is said.</summary>
    private static IEnumerable<string> RepairTabs(ViewWidget widget)
    {
        if (widget.Config is not IHoldsDesktopItems shown || (shown.Tabs.Count == 0 && shown.TabAt == 0))
        {
            yield break;
        }

        var tabs = new List<IHoldsDesktopItems>();
        void Flat(IHoldsDesktopItems tab)
        {
            foreach (var one in FenceTabs.Of(tab))
            {
                if (ReferenceEquals(one, tab))
                {
                    tabs.Add(one);
                }
                else
                {
                    Flat(one);
                }
            }
        }

        Flat(shown);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var renamed = 0;
        foreach (var tab in tabs)
        {
            if (!ids.Add(tab.TabId ?? string.Empty))
            {
                tab.TabId = NewTabId();
                renamed++;
            }
        }

        if (tabs.Count != shown.Tabs.Count + 1 || renamed > 0 || shown.TabAt != tabs.IndexOf(shown))
        {
            Frame(widget, tabs, shown);
            yield return $"fence '{widget.Id}' had tabs within a tab, {renamed} without an id of their own or its place among them wrong; put right";
        }
    }
}
