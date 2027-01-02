using Themia.App.Services.Files;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Services;

/// <summary>[S-24959] Find icon: a search over the icons of every view that goes to the one chosen. The rules are Core's (<see cref="DesktopFind"/>).</summary>
internal sealed partial class AppHost
{
    /// <summary>Every icon of every view, by name; one that is on several ([S-25082]) on the view <paramref name="on"/> shows.</summary>
    private IReadOnlyList<DesktopFound> AllIcons(DesktopWindow? on = null)
        => DesktopFind.All(
            State,
            static config => config.Item.Length == 0 ? config.OwnName : HostDesktopItems.Instance.Find(config.Item)?.Name,
            [.. _windows.Where(w => w.IsAlive).OrderByDescending(w => ReferenceEquals(w, on)).Select(w => w.CurrentViewId).OfType<string>()]);

    /// <summary>[S-24959] The search opens on <paramref name="surface"/> at <paramref name="dip"/> (none: in the middle of its upper part), with what <paramref name="typed"/> gives in its box.</summary>
    internal void FindIcon(DesktopWindow surface, Point? dip, Func<string>? typed = null)
    {
        var icons = AllIcons(surface);
        List<ItemMenuEntry> entries =
        [
            .. icons.Select(icon => new ItemMenuEntry(
                Glyphs.File,
                icon.Name,
                () => GoToIcon(surface, icon.View.Id, icon.Key),
                IconFile: icon.Config.Item.Length > 0 ? DesktopItemKeys.LaunchTarget(icon.Key) : icon.Config.Target.Length > 0 ? icon.Config.Target : null,
                Detail: icon.View.Name) { IconTint = HostDesktopItems.Instance.TintOf(icon.WidgetId, State.Design) }),
            new ItemMenuEntry(null, Str.Desktop_Find_None.Text(), static () => { }, Disabled: true),
        ];
        if (!surface.OpenSearchedMenu(dip, entries, query => DesktopFind.Kept(icons, query), query => DesktopFind.First(icons, query), Str.Desktop_Find_Prompt.Text(), typed))
        {
            Log.Warn(Scope, "the search for an icon did not open");
        }
    }

    /// <summary>[S-24959] Ctrl+F on the desktop.</summary>
    private void FindIconFromKeys()
    {
        if ((_deskSurface is { IsAlive: true } last ? last : KeyboardSurface ?? DesktopKeysSurface) is { } surface)
        {
            FindIcon(surface, null);
        }
    }

    /// <summary>[S-5542] [S-24959] Letters no icon in sight starts with open the search with them where an icon of another view does.</summary>
    private bool FindTypedElsewhere()
    {
        var shown = _windows.Where(w => w.IsAlive).Select(w => w.CurrentViewId).ToHashSet(StringComparer.Ordinal);
        if ((KeyboardSurface ?? DesktopKeysSurface) is not { MenuOpen: false } surface || shown.Count >= State.Views.Count
            || !DesktopFind.Elsewhere(AllIcons(), _desk.Typed, shown))
        {
            return false;
        }

        FindIcon(surface, null, () => _desk.Typed);
        return true;
    }

    /// <summary>
    /// [S-24959] Go to the icon <paramref name="key"/> of the view <paramref name="viewId"/>: on a display that shows the view (this one
    /// first), else the view comes up on <paramref name="surface"/>; icons switched off there are on again, a rolled-up
    /// fence opens, a fence scrolls to it, and it is selected with the keys on the desktop.
    /// </summary>
    internal void GoToIcon(DesktopWindow surface, string viewId, string key)
    {
        var at = surface.CurrentViewId == viewId ? surface : _windows.FirstOrDefault(w => w.IsAlive && w.CurrentViewId == viewId) ?? surface;

        // [S-24969] What is looked for is seen.
        ShowHiddenView(viewId);
        Mutate(state =>
        {
            if (at.CurrentViewId != viewId)
            {
                state.ShowViewOn(at.Monitor.Id, viewId);
            }

            if (!DesktopViews.IconsOn(state, at.Monitor.Id))
            {
                DesktopViews.ShowIcons(state, at.Monitor.Id, on: true);
            }
        });
        if (State.FindView(viewId) is not { } view)
        {
            return;
        }

        // [S-25059] In a tab that is not shown: that tab first.
        if (DesktopFences.Holding(at.Layout, key) is { Shown: false } tab)
        {
            ShowTab(tab.Id);
        }

        if (DesktopFences.Holding(at.Layout, key) is { } fence)
        {
            if (RollUps.IsUp(fence.Fence))
            {
                RollUp(fence.Widget.Id, rolledUp: false);
            }

            if (at.Layout.Find(fence.Widget.Id) is { } shown && at.Metrics is { IsUsable: true } screen)
            {
                var body = FenceCells.Of(shown, fence.Fence, screen).Clamped(fence.Fence.Items.Count);
                var index = fence.Fence.Items.FindIndex(k => DesktopItemKeys.Comparer.Equals(k, key));
                Scroll(fence.Widget.Id, body.Reveal(index) - body.Scroll, at);
            }
        }

        GestureOn(at);
        _desk.SelectWhenShown(key);
        LayoutDesk();
        DesktopTakeKeys(at);
        _deskActive = true;
        RepaintDesk();
        Log.Info(Scope, $"went to a desktop icon on view '{view.Name}'");
    }
}
