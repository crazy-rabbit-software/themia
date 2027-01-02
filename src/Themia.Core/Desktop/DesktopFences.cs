using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>[S-13000] One fence of a view: its widget and the config that holds its items; [S-25050] of a frame with tabs, one of its tabs.</summary>
public readonly record struct FenceOn(WidgetInstance Widget, IHoldsDesktopItems Fence)
{
    /// <summary>[S-25050] Whether it is the tab its frame shows; a fence without tabs is.</summary>
    public bool Shown => ReferenceEquals(Widget.Config, Fence);

    /// <summary>[S-25050] What it is asked by while the same tab is shown: its widget's id, a tab that is not shown its <see cref="Key"/>.</summary>
    public string Id => Shown ? Widget.Id : FenceTabs.Key(Widget.Id, Fence.TabId);

    /// <summary>[S-25050] What names it whichever tab is shown: its widget's id where that has no other.</summary>
    public string Key => Shown && Fence.Tabs.Count == 0 ? Widget.Id : FenceTabs.Key(Widget.Id, Fence.TabId);

    /// <summary>Whether <paramref name="id"/> is this fence's, as either says it.</summary>
    public bool Is(string id) => (Shown && string.Equals(id, Widget.Id, StringComparison.Ordinal)) || string.Equals(id, FenceTabs.Key(Widget.Id, Fence.TabId), StringComparison.Ordinal);
}

/// <summary>
/// [S-13000]..[S-13014] [S-13040]..[S-13044] The fences' rules, pure (the owner, 2026-11-19: "a group of icons with a
/// header … build as a widget that can be created like fences does it"; and "the fence should basically just be a helper
/// to align the icon on the underlying engine without this transition in between"). A fence is a widget whose config holds
/// desktop icons by their keys (<see cref="IHoldsDesktopItems"/>): [S-21750] a desktop item's or an own icon's
/// (<see cref="DesktopItemKeys.Of"/>), by the same rules; it lives on one view. On that view each item it
/// holds is a desktop icon like any other (its item widget, [S-13015]) that the fence lays on a cell of its own item size
/// in its body ([S-19950], <see cref="Lay"/>, <see cref="FenceCells"/>): the fence groups and constrains those cells, it draws no
/// item of its own. Nothing here touches a file.
/// </summary>
public static partial class DesktopFences
{
    /// <summary>
    /// The fences of <paramref name="layout"/>, in its drawing order (the order a rule is looked for in), each its placement
    /// in the layout; [S-25050] of a frame every tab, in their order.
    /// </summary>
    public static IEnumerable<FenceOn> On(Arrangement layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        foreach (var widget in layout.Widgets)
        {
            if (widget.Config is IHoldsDesktopItems fence)
            {
                foreach (var tab in FenceTabs.Of(fence))
                {
                    yield return new FenceOn(widget, tab);
                }
            }
        }
    }

    /// <summary>
    /// The fences of <paramref name="view"/> as what holds items, their widget ids and configs in the view's order: what a
    /// rule of membership alone reads, the same on every screen that shows the view (a fence's items are its config, shared). The
    /// order is the view's own, the order its widgets joined it ([S-19610]): never one layout's drawing order, so the first
    /// fence a rule matches ([S-13022]) is the same whichever layout comes first.
    /// </summary>
    private static IEnumerable<(string Id, IHoldsDesktopItems Fence, ViewWidget Widget)> Holders(ViewState view)
    {
        foreach (var widget in view.Widgets)
        {
            if (widget.Config is IHoldsDesktopItems fence)
            {
                foreach (var tab in FenceTabs.Of(fence))
                {
                    yield return (ReferenceEquals(tab, fence) ? widget.Id : FenceTabs.Key(widget.Id, tab.TabId), tab, widget);
                }
            }
        }
    }

    /// <summary>
    /// [S-19951] Every desktop icon of <paramref name="view"/> given the look it is drawn and sized in: an icon a
    /// fence holds the fence's own (<see cref="DesktopLook.Of(IHoldsDesktopItems)"/>), a free one the view's
    /// ([S-24430], <see cref="ViewState.IconLook"/>; <see cref="IDesktopItemConfig.HeldLook"/>, <see cref="IDesktopItemConfig.ViewLook"/>). Never stored, so the host runs it whenever membership, a fence's item size
    /// or style, the view's, or the state's own objects may have changed: at start, in every change and after an undo step. Returns
    /// whether an icon's look is another now (the icons are drawn again then).
    /// </summary>
    public static bool Dress(ViewState view)
    {
        ArgumentNullException.ThrowIfNull(view);
        var looks = new Dictionary<string, DesktopLook>(DesktopItemKeys.Comparer);
        foreach (var (_, fence, _) in Holders(view))
        {
            var look = DesktopLook.Of(fence);
            foreach (var key in fence.Items)
            {
                looks.TryAdd(key, look);
            }
        }

        // [S-24431] A view seen first is as it was made: its boxes came with its look.
        if (view.LaidIn is null)
        {
            view.Laid();
        }

        var changed = false;
        foreach (var icon in view.Widgets.Select(w => w.Config).OfType<IDesktopItemConfig>())
        {
            DesktopLook? look = looks.TryGetValue(DesktopItemKeys.Of(icon), out var held) ? held : null;
            var before = DesktopLook.Of(icon);
            (icon.HeldLook, icon.ViewLook) = (look, view.IconLook);
            changed |= DesktopLook.Of(icon) != before;
        }

        return changed;
    }
}
