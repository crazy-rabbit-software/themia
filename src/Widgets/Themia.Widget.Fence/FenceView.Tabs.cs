using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Windows.Foundation;

namespace Themia.Widget.Fence;

/// <summary>
/// [S-25050]..[S-25061] The tabs in the title bar of a frame that holds several fences: the view draws the shown one as it draws any fence, and
/// hands what is asked of a tab to the host. A fence alone has no tab and its bar is the title's.
/// </summary>
internal sealed partial class FenceView : IWidgetTabs
{
    private HeadTabs? _tabs;

    /// <summary>[S-25052] What is about to join, held over the title bar, and where.</summary>
    private (string Names, int Gap)? _joining;

    /// <summary>The id of the tab that stands for what is about to join.</summary>
    private const string Joining = "+";

    private string TabId(IHoldsDesktopItems tab) => FenceTabs.Key(WidgetId ?? string.Empty, tab.TabId);

    /// <summary>The bar's tabs as the config has them, with how many each holds of what the search looks for.</summary>
    private void ShowTabs()
    {
        var all = FenceTabs.Of(_config);
        if (all.Count < 2 && _joining is null)
        {
            Head.Tabs = null;
            return;
        }

        _tabs ??= new HeadTabs(static () => FenceStr.Fence_Tab_All.Text())
        {
            Acts = () => Acts,
            Picked = PickTab,
            Moved = (id, to) => Fences.MoveTab(id, to),
            Menu = OpenTabMenu,
        };
        List<HeadTab> tabs = [.. all.Select(tab => new HeadTab(
            TabId(tab), HeadLayout.Title(tab.Name, FenceStr.Fence_Label.Text()), tab.Head.Icon, tab.TabColour, ReferenceEquals(tab, _config), FoundIn(tab)))];
        if (_joining is var (names, gap))
        {
            tabs.Insert(Math.Clamp(gap, 0, tabs.Count), new HeadTab(Joining, names, string.Empty, null, false));
        }

        _tabs.Show(tabs);
        _tabs.Light(_joining is null ? null : Joining);
        Head.Tabs = _tabs;
    }

    /// <summary>[S-25059] How many of a tab's items the search finds; null while nothing is typed, and for a tab of found files that is not shown: those are looked for when it is.</summary>
    private int? FoundIn(IHoldsDesktopItems tab)
        => Head.Query.Length == 0 ? null
            : ReferenceEquals(tab, _config) && (Searches || _fixture.On) ? HeadSearch.Filter(ShownItems(), Head.Query, item => [item.Name]).Count
            : tab.Source == FenceSource.Search ? null
            : tab.Items.Count(key => HeadSearch.Matches(Head.Query, Fences.ItemOf(key).Name));

    /// <summary>[S-25051] Show a tab; a rolled-up frame opens for it.</summary>
    private void PickTab(string id)
    {
        if (!Acts)
        {
            return;
        }

        if (RollUps.IsUp(_config))
        {
            _surface?.RollUp(false);
        }

        Fences.ShowTab(id);
    }

    /// <summary>[S-25059] Enter in the search: where the shown tab holds nothing found, the first one that does.</summary>
    private void PickFound()
    {
        if (_tabs is { } tabs && Head.Tabs is not null && tabs.Tabs.FirstOrDefault(t => t.Shown)?.Found is null or 0 && tabs.Tabs.FirstOrDefault(t => t.Found > 0) is { } first)
        {
            PickTab(first.Id);
        }
    }

    // ---- the menus ([S-25053]..[S-25056]) ----------------------------------------------------------

    /// <summary>[S-25053] What the fence's own menu has of tabs: another one, and with several the shown one taken out or away.</summary>
    private WidgetAction[] TabActions(string id) => FenceTabs.Of(_config).Count < 2
        ? [new(Glyphs.Add, FenceStr.Fence_Tab_Add.Text(), () => Fences.AddTab(id))]
        :
        [
            new(Glyphs.Add, FenceStr.Fence_Tab_Add.Text(), () => Fences.AddTab(id)),
            new(Glyphs.NewWindow, FenceStr.Fence_Tab_Separate.Text(), () => Fences.SeparateTab(TabId(_config))),
            new(Glyphs.Clear, FenceStr.Fence_Tab_Remove.Text(), () => _ = RemoveTabAsync(TabId(_config)), MenuSection.Remove),
        ];

    /// <summary>A right-click on a tab: what is done to that one, shown or not.</summary>
    private void OpenTabMenu(string id, Point at)
    {
        if (!Acts || _tabs is not { } line || WidgetId is not { } fence)
        {
            return;
        }

        var all = FenceTabs.Of(_config);
        var place = all.ToList().FindIndex(tab => string.Equals(TabId(tab), id, StringComparison.Ordinal));
        if (place < 0)
        {
            return;
        }

        _ = ItemMenu.ShowAt(line, at,
        [
            new(Glyphs.Rename, Str.Common_Rename.Text(), () =>
            {
                // Renamed where its name is read: in the bar, shown.
                PickTab(id);
                OpenTitleBox();
            }),
            new(null, FenceStr.Fence_Tab_Earlier.Text(), () => Fences.MoveTab(id, place - 1), Disabled: place == 0),
            new(null, FenceStr.Fence_Tab_Later.Text(), () => Fences.MoveTab(id, place + 1), Disabled: place == all.Count - 1),
            new(Glyphs.NewWindow, FenceStr.Fence_Tab_Separate.Text(), () => Fences.SeparateTab(id)),
            ItemMenuEntry.Separator,
            new(Glyphs.Add, FenceStr.Fence_Tab_Add.Text(), () => Fences.AddTab(fence)),
            ItemMenuEntry.Separator,
            new(Glyphs.Delete, FenceStr.Fence_Tab_Remove.Text(), () => _ = RemoveTabAsync(id), Danger: true),
        ]);
    }

    /// <summary>[S-25056] Remove a tab: as <see cref="RemoveAsync"/>, its items alone go back to the desktop.</summary>
    private async Task RemoveTabAsync(string id)
    {
        try
        {
            if (FenceTabs.Of(_config).FirstOrDefault(tab => string.Equals(TabId(tab), id, StringComparison.Ordinal)) is not { } tab)
            {
                return;
            }

            var count = tab.Items.Count;
            if (count == 0 || await ConfirmDialog.AskAsync(this, FenceStr.Fence_PutBack.Plural(count), FenceStr.Fence_PutBack_Action.Text()).ConfigureAwait(true))
            {
                Fences.RemoveTab(id);
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "removing a tab failed", ex);
        }
    }

    // ---- what the host asks while the pointer is its own -----------------------------------------------

    private bool TabsStand => _tabs is { Visibility: Visibility.Visible } && Head.Tabs is not null;

    public WidgetTab? TabAt(Point at)
        => TabsStand && OnTitleBar(at) && _tabs!.At(InTabs(at)) is { Id: not Joining } tab ? new WidgetTab(tab.Id, tab.Title, tab.Shown) : null;

    public bool OnTitleBar(Point at)
        => HasBar && at.X >= 0 && at.X < ActualWidth && at.Y >= (_config.Head.Place == HeadPlace.Bottom ? ActualHeight - Bar : 0)
            && at.Y < (_config.Head.Place == HeadPlace.Bottom ? ActualHeight : Bar);

    public int TabGap(Point at)
    {
        if (!TabsStand)
        {
            return 1;
        }

        // Counted without the tab that only stands for what is held.
        var gap = _tabs!.Gap(InTabs(at));
        return _joining is var (_, mine) && gap > mine ? gap - 1 : gap;
    }

    private Point InTabs(Point at) => TransformToVisual(_tabs).TransformPoint(at);

    public void PreviewJoin(string? names, int gap)
    {
        (string, int)? joining = names is null ? null : (names, gap);
        if (_joining != joining)
        {
            _joining = joining;
            ShowTabs();
            PreviewTaken(joining is not null);
        }
    }

    public int PreviewTab(string id, int? gap)
    {
        if (!TabsStand)
        {
            return 0;
        }

        _tabs!.MarkGap(gap);
        return _tabs.Place(id, gap ?? 0);
    }

    public void LightTab(string? id) => _tabs?.Light(id);

    public string? NextTab(bool back)
    {
        var all = FenceTabs.Of(_config);
        var at = all.ToList().IndexOf(_config);
        return all.Count < 2 ? null : TabId(all[(at + (back ? all.Count - 1 : 1)) % all.Count]);
    }
}
