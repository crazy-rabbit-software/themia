#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Interop;
using Themia.App.Services.Files;
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Files;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;
using Windows.System;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24950]..[S-24960] One icon, one view, on two displays: a layout of before brought over, icons dragged and sent to another view, a new
/// file, and the search that goes to an icon wherever it is.
/// </summary>
internal static partial class DeskFilesCheck
{
    private const string Work = "office";

    /// <summary>Two views with every icon on each, as 2.5.0 left them, the second on the second display.</summary>
    private static void Before(AppState state, string folder)
    {
        var work = new ViewState { Id = Work, Name = "Office" };
        ScratchViews.Place(work, WidgetInstance.Create(new WidgetId("clock"), GridBoxes.OnLines(new FracRect(0.55, 0.1, 0.2, 0.2), ScratchViews.Layout(work).Grid)));
        state.Views.Add(work);
        state.Views[0].Name = "Home";
        state.ShowViewOn(Scope + "-2", Work);
        foreach (var view in state.Views)
        {
            var i = 0;
            foreach (var key in Directory.GetFileSystemEntries(folder).Order(StringComparer.Ordinal))
            {
                var icon = WidgetInstance.Create(new WidgetId("desktopItem"), GridBoxes.OnLines(new FracRect(0.02 + (0.08 * (i % 4)), 0.05 + (0.17 * (i / 4)), 0.06, 0.13), ScratchViews.Layout(view).Grid));
                ((IDesktopItemConfig)icon.Config).Item = key;
                ScratchViews.Place(view, icon);
                i++;
            }
        }

        state.Desktop.Known = [.. Directory.GetFileSystemEntries(folder)];
    }

    private static async Task ViewsPartAsync(Desk desk, string outDir)
    {
        var report = desk.Report;
        var (host, left, right) = (desk.Host, desk.Surfaces[0], desk.Surfaces[1]);
        var home = desk.View.Id;
        ViewState Other() => host.State.FindView(Work)!;
        bool On(ViewState view, string name) => DesktopViews.ShowsItem(view, desk.Key(name));
        IReadOnlyList<string> Twice() => [.. HostDesktopItems.Instance.Items.Where(i => host.State.Views.Count(v => DesktopViews.ShowsItem(v, i.Key)) != 1).Select(i => i.Name)];
        async Task Picture(string name)
        {
            await Desk.TurnsAsync().ConfigureAwait(true);
            for (var i = 0; i < 2; i++)
            {
                await RenderHarness.SaveAsync(desk.Surfaces[i].DebugRoot, Path.Combine(outDir, $"{name}-{i + 1}.png"), Scope).ConfigureAwait(true);
            }
        }

        async Task PopupPicture(DesktopWindow on, string name)
        {
            await Desk.TurnsAsync().ConfigureAwait(true);
            var n = 0;
            foreach (var popup in VisualTreeHelper.GetOpenPopupsForXamlRoot(on.DebugRoot.XamlRoot))
            {
                if (popup.Child is UIElement { ActualSize: { X: >= 1, Y: >= 1 } } content)
                {
                    await RenderPng.SaveAsync(content, Path.Combine(outDir, $"{name}{(n++ == 0 ? string.Empty : $"-{n}")}.png")).ConfigureAwait(true);
                }
            }
        }

        // The box of the search open on a surface, and the lines it shows.
        static IEnumerable<T> Parts<T>(DependencyObject? at) where T : DependencyObject
            => at is null ? [] : (at is T found ? [found] : Enumerable.Empty<T>()).Concat(Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(at)).SelectMany(i => Parts<T>(VisualTreeHelper.GetChild(at, i))));
        IEnumerable<T> Open<T>(DesktopWindow on) where T : DependencyObject => VisualTreeHelper.GetOpenPopupsForXamlRoot(on.DebugRoot.XamlRoot).SelectMany(p => Parts<T>(p.Child));
        IReadOnlyList<string> Found(DesktopWindow on) => [.. Open<AppBarButton>(on).Where(b => b.Visibility == Visibility.Visible).Select(b => b.Label).Distinct()];

        void Shut()
        {
            foreach (var popup in VisualTreeHelper.GetOpenPopupsForXamlRoot(left.DebugRoot.XamlRoot))
            {
                popup.IsOpen = false;
            }
        }

        // [S-24957] Brought over as it started.
        report.Expect(Twice().Count == 0 && DesktopViews.Shown(Other()).Count == 0, $"[S-24957] every icon is on one view, the main display's (not so: [{string.Join(", ", Twice())}])");
        await Picture("views-start").ConfigureAwait(true);

        // [S-24951] Dragged to the other display, which shows another view.
        await DragAsync(desk, 0, "Notes.txt", 0.45, 0.8).ConfigureAwait(true);
        var notes = desk.Card("Notes.txt");
        host.RightDragOver(right, Screen(desk, 1, 0.4, 0.6), SurfaceDrops.KeyRightButton);
        await Desk.TurnsAsync().ConfigureAwait(true);
        notes.CheckRightRelease();
        await desk.ChooseAsync(1, Str.Desktop_Drop_Move.Text()).ConfigureAwait(true);
        await desk.UntilAsync(() => On(Other(), "Notes.txt")).ConfigureAwait(true);
        report.Expect(On(Other(), "Notes.txt") && !On(desk.View, "Notes.txt") && File.Exists(desk.Key("Notes.txt")), "[S-24951] an icon dragged to the display with another view is on that view alone, its file where it was");
        host.Undo();
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(!On(Other(), "Notes.txt") && On(desk.View, "Notes.txt") && Twice().Count == 0, "[S-24951] undo puts it back");
        host.Redo();
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(On(Other(), "Notes.txt") && !On(desk.View, "Notes.txt") && Twice().Count == 0, "[S-24951] and redo moves it again");

        // [S-24958] Several, by the menu.
        desk.Click("Letter.txt");
        desk.Click("README", ctrl: true);
        desk.Context("README");
        report.Expect(await desk.ChooseAsync(0, Str.Desktop_MoveToView.Text(), "Office").ConfigureAwait(true), "[S-24958] the menu of two icons has Move to view, and Office in it");
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(On(Other(), "Letter.txt") && On(Other(), "README") && Twice().Count == 0, "[S-24958] both are on Office");
        await Picture("views-moved").ConfigureAwait(true);

        // [S-24952] A new file.
        await File.WriteAllTextAsync(desk.Key("Fresh.txt"), "x").ConfigureAwait(true);
        await desk.UntilAsync(() => On(desk.View, "Fresh.txt")).ConfigureAwait(true);
        report.Expect(On(desk.View, "Fresh.txt") && Twice().Count == 0, "[S-24952] a new file is on the first display's view");

        // [S-24954] Its view deleted: on the one that takes its place. And back.
        host.DeleteView(Work);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(On(desk.View, "Letter.txt") && On(desk.View, "README") && On(desk.View, "Notes.txt") && Twice().Count == 0, "[S-24954] Office deleted, its three icons are on Home");
        host.Undo();
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(On(Other(), "Letter.txt") && On(Other(), "README") && On(Other(), "Notes.txt") && Twice().Count == 0, "[S-24954] undo brings Office back with them");

        // [S-24959] Ctrl+F with Office on no display: what is found comes up where the keys are.
        host.ShowView(right.Monitor.Id, home);
        await Desk.TurnsAsync().ConfigureAwait(true);
        desk.ClickEmpty();
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Desk.PressAsync(VirtualKey.F, ctrl: true).ConfigureAwait(true);
        TextBox? box = null;
        report.Expect(await desk.UntilAsync(() => (box = Open<TextBox>(left).FirstOrDefault()) is not null).ConfigureAwait(true), "[S-24959] Ctrl+F opens the search");
        if (box is not null)
        {
            report.Expect(Found(left).Count >= 9 && !Found(left).Contains(Str.Desktop_Find_None.Text()), $"[S-24959] with every icon of both views ({string.Join(", ", Found(left))})");
            await PopupPicture(left, "find-all").ConfigureAwait(true);
            box.Text = "zzz";
            await Desk.TurnsAsync().ConfigureAwait(true);
            report.Expect(Found(left) is [var none] && none == Str.Desktop_Find_None.Text(), "[S-24959] words no icon has say so");
            box.Text = "read";
            await Desk.TurnsAsync().ConfigureAwait(true);
            report.Expect(Found(left) is ["README"], $"[S-24959] \"read\" finds README ({string.Join(", ", Found(left))})");
            await PopupPicture(left, "find-read").ConfigureAwait(true);
            ((IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(Open<AppBarButton>(left).First(b => b.Label == "README")).GetPattern(PatternInterface.Invoke)).Invoke();
            await desk.UntilAsync(() => left.CurrentViewId == Work && host.IsSelected(desk.Key("README"))).ConfigureAwait(true);
            report.Expect(left.CurrentViewId == Work && host.IsSelected(desk.Key("README")), "[S-24959] chosen, Office comes up on that display and README is selected");
            await Picture("find-went").ConfigureAwait(true);
        }

        // In a fence rolled up, on a display with its icons off.
        host.ShowView(left.Monitor.Id, Work);
        host.Mutate(_ => ((IHeaded)desk.View.Widgets.First(w => w.Id == desk.Fence).Config).Head.RollUp = true);
        host.RollUp(desk.Fence, rolledUp: true);
        host.ShowDesktopIcons(right.Monitor.Id, false);
        await Desk.TurnsAsync().ConfigureAwait(true);
        host.GoToIcon(left, home, desk.Key("Zebra"));
        await desk.UntilAsync(() => host.IsSelected(desk.Key("Zebra"))).ConfigureAwait(true);
        report.Expect(left.CurrentViewId == Work && host.IsSelected(desk.Key("Zebra")) && desk.Card("Zebra", 1).Visibility == Visibility.Visible, "[S-24959] one in a rolled-up fence, its view on the other display with the icons off: seen there and selected");

        // [S-5542] Letters no icon in sight starts with.
        host.ShowView(left.Monitor.Id, home);
        await Desk.TurnsAsync().ConfigureAwait(true);
        desk.ClickEmpty();
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(host.Type('r') && await desk.UntilAsync(() => Open<TextBox>(left).FirstOrDefault()?.Text == "r").ConfigureAwait(true), "[S-24959] a letter only an icon of a hidden view starts with opens the search with it");
        Shut();

        // [S-24960] What a collecting fence takes back is not moved.
        host.Mutate(_ =>
        {
            var fence = (IHoldsDesktopItems)desk.View.Widgets.First(w => w.Id == desk.Fence).Config;
            (fence.Name, fence.Source) = ("Folders", FenceSource.Desktop);
            fence.Rules.Types.Add(FenceFileType.Folders);
        });
        await Desk.TurnsAsync().ConfigureAwait(true);
        host.MoveToView(Work, [desk.Key("Folder A")]);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(desk.Held().Contains("Folder A") && !On(Other(), "Folder A"), "[S-24960] an icon a collecting fence would take back stays in it");
        report.Expect(host.TakenBack(Other().Arrangement, [desk.Key("Folder A")]) is not null && host.TakenBack(Other().Arrangement, [desk.Key("Site.url")]) is null, "[S-24960] nor can it be let go on the other display; one no fence wants can");
        await Picture("fence-keeps").ConfigureAwait(true);
        report.Expect(Twice().Count == 0, "and every icon is still on one view");

        // A full desktop: every icon is in the search.
        for (var i = 0; i < 200; i++)
        {
            await File.WriteAllTextAsync(desk.Key($"Item {i:000}.txt"), "x").ConfigureAwait(true);
        }

        await desk.UntilAsync(() => On(desk.View, "Item 199.txt")).ConfigureAwait(true);
        desk.ClickEmpty();
        await Desk.TurnsAsync().ConfigureAwait(true);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        host.FindIcon(left, null);
        var opened = await desk.UntilAsync(() => Open<TextBox>(left).Any()).ConfigureAwait(true);
        report.Expect(opened && Found(left).Count > 200, $"[S-24959] {Found(left).Count} icons in the search, open after {clock.ElapsedMilliseconds} ms");
        Shut();
        await desk.ReadyAsync().ConfigureAwait(true);
    }
}
#endif
