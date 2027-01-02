#if DEBUG
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>[S-25050]..[S-25065] Several fences in one frame, through the real host and the cards' own presses: nothing they hold is ever lost or there twice.</summary>
internal static partial class DeskFilesCheck
{
    private static async Task TabsPartAsync(Desk desk, string outDir)
    {
        var report = desk.Report;
        var (host, surface, fences) = (desk.Host, desk.Surfaces[0], (IDesktopFences)desk.Host);
        var first = desk.Fence;
        WidgetCard Card(string id) => surface.CardFor(id) ?? throw new InvalidOperationException("no card for a fence");
        IReadOnlyList<IHoldsDesktopItems> Tabs(string id) => FenceTabs.Of((IHoldsDesktopItems)desk.View.Widgets.First(w => w.Id == id).Config);
        string Names(string id) => string.Join(", ", Tabs(id).Select(t => $"{(t.Name.Length == 0 ? "-" : t.Name)}{(t.Tabs.Count > 0 || Tabs(id).Count == 1 ? "*" : string.Empty)}:{t.Items.Count}"));
        bool Drawn(string name) => desk.WidgetOf(name) is { } w && surface.ShownCards.Any(c => c.Model.Id == w.Id);
        void Whole(string when)
        {
            var wrong = DesktopHomes.Doubled(host.State)
                ? ["an icon in two places"]
                : Directory.GetFileSystemEntries(desk.Folder).Where(key => !host.State.Views.Exists(v => DesktopViews.ShowsItem(v, key))).Select(key => $"{Path.GetFileName(key)} nowhere").ToList();
            var twice = host.State.Views.SelectMany(v => v.Widgets).Select(w => w.Config).OfType<IHoldsDesktopItems>().SelectMany(DesktopFences.AllOf).GroupBy(k => k, DesktopItemKeys.Comparer).Where(g => g.Count() > 1).Select(g => $"{g.Key} in two tabs");
            wrong = [.. wrong, .. twice];
            report.Expect(wrong.Count == 0, $"{when}: every icon in one place ({string.Join(", ", wrong)})");
        }

        async Task Picture(string name)
        {
            await Desk.TurnsAsync().ConfigureAwait(true);
            await RenderHarness.SaveAsync(surface.DebugRoot, Path.Combine(outDir, $"{name}.png"), Scope).ConfigureAwait(true);
        }

        // Two more fences, each with an icon, named.
        string Make(string name, FracRect box, string holds)
        {
            var made = WidgetInstance.Create(new WidgetId("fence"), box);
            ((IHoldsDesktopItems)made.Config).Name = name;
            host.Mutate(_ => desk.View.Add(made));
            report.Expect(host.PlaceInFence(made.Id, [desk.Key(holds)]), $"{name} holds {holds}");
            return made.Id;
        }

        host.Mutate(_ => ((IHoldsDesktopItems)desk.View.Widgets.First(w => w.Id == first).Config).Name = "Work");
        var second = Make("Photos", new FracRect(0.30, 0.62, 0.20, 0.30), "Notes.txt");
        var third = Make("Games", new FracRect(0.04, 0.62, 0.20, 0.30), "Letter.txt");
        await Desk.TurnsAsync().ConfigureAwait(true);
        host.SetEditMode(true);
        await Desk.TurnsAsync().ConfigureAwait(true);

        // [S-25052] Dragged onto the title bar: shown before it is let go, then one frame, in one step.
        var steps = host.UndoStepsForCheck;
        HoldTo(surface, Card(second), null, BarPoint(surface, Card(first), 0.5));
        await Picture("tabs-join").ConfigureAwait(true);
        report.Expect(Tabs(first).Count == 1, "[S-25052] held over the title bar nothing has changed yet");
        surface.LetGoForCheck(Card(second));
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Tabs(first).Count == 2 && desk.View.Widgets.All(w => w.Id != second) && host.UndoStepsForCheck == steps + 1, $"[S-25052] let go there it is a tab, in one step: {Names(first)}");
        report.Expect(Tabs(first).Single(t => t.Tabs.Count > 0).Name == "Photos" && Drawn("Notes.txt") && !Drawn("Zebra"), "[S-25052] the joined one is shown, the other's icons are not drawn");
        Whole("[S-25052] joined");
        await Picture("tabs-joined").ConfigureAwait(true);
        host.Undo();
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Tabs(first).Count == 1 && Tabs(second).Count == 1 && Drawn("Notes.txt") && Drawn("Zebra"), "and undone they are two fences again");
        Whole("and undone");

        // [S-25052] Combine as tabs, of three selected.
        host.Select(first);
        host.Selection.Toggle(desk.View.Id, second);
        host.Selection.Toggle(desk.View.Id, third);
        report.Expect(host.SelectedFences(surface).Count == 3, $"three fences are selected ({host.SelectedFences(surface).Count})");
        host.CombineSelected(surface, surface.Layout.Find(first)!);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Names(first) == "Work*:1, Photos:1, Games:1", $"[S-25052] combined, the one of the menu shown: {Names(first)}");
        Whole("[S-25052] combined");

        // [S-25051] A click on a tab, in edit mode the card's.
        Click(surface, Card(first), "Games");
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Names(first) == "Work:1, Photos:1, Games*:1" && Drawn("Letter.txt") && !Drawn("Zebra"), $"[S-25051] a click shows a tab: {Names(first)}");

        // [S-25054] Dragged along the bar, before the first.
        HoldTo(surface, Card(first), "Games", TabPoint(surface, Card(first), "Work", 0.1));
        await Picture("tabs-move").ConfigureAwait(true);
        surface.LetGoForCheck(Card(first));
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Names(first) == "Games*:1, Work:1, Photos:1", $"[S-25054] moved along the bar: {Names(first)}");

        // Given up with Escape: nothing.
        var box = surface.Layout.Find(first)!.Rect;
        HoldTo(surface, Card(first), "Photos", new Point(300, 300));
        await Picture("tabs-out").ConfigureAwait(true);
        report.Expect(Card(first).GiveUpTab(), "a held tab can be given up");
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Names(first) == "Games*:1, Work:1, Photos:1" && surface.Layout.Find(first)!.Rect == box, $"[S-25055] given up, all is as it was: {Names(first)}");

        // [S-25055] Out onto the desktop.
        HoldTo(surface, Card(first), "Photos", new Point(300, 300));
        surface.LetGoForCheck(Card(first));
        await Desk.TurnsAsync().ConfigureAwait(true);
        var single = desk.View.Widgets.Where(w => w.Config is IHoldsDesktopItems { Name: "Photos" }).ToList();
        report.Expect(single.Count == 1 && Names(first) == "Games*:1, Work:1" && ((IHoldsDesktopItems)single[0].Config).Items.Count == 1 && Drawn("Notes.txt"), $"[S-25055] dragged out it is a fence with its icon: {Names(first)}");
        Whole("[S-25055] dragged out");
        host.Undo();
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Names(first) == "Games*:1, Work:1, Photos:1", $"and undone a tab again: {Names(first)}");
        host.SetEditMode(false);
        await Desk.TurnsAsync().ConfigureAwait(true);

        // [S-25060] The keys, round the end.
        report.Expect(host.Key(WidgetKey.PreviousTab, false, first) && Names(first) == "Games:1, Work:1, Photos*:1", $"[S-25060] the tab before, round the end: {Names(first)}");
        report.Expect(host.Key(WidgetKey.NextTab, false, first) && Names(first) == "Games*:1, Work:1, Photos:1", $"[S-25060] and the next: {Names(first)}");

        // [S-25058] Icons held over a tab: let go on it they are its; held a while it opens.
        await Desk.TurnsAsync().ConfigureAwait(true);
        surface.HoldForCheck(desk.Card("README"), TabPoint(surface, Card(first), "Work", 0.5));
        report.Expect(Names(first).StartsWith("Games*", StringComparison.Ordinal) && surface.DebugLit == first, "[S-25058] passing over a tab lights it and does not open it");
        surface.LetGoForCheck(desk.Card("README"));
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Names(first) == "Games*:1, Work:2, Photos:1" && !Drawn("README"), $"[S-25058] let go on a tab it is in that one: {Names(first)}");
        Whole("[S-25058] into a tab");
        host.Undo();
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Names(first) == "Games*:1, Work:1, Photos:1" && Drawn("README"), $"and undone it is free again: {Names(first)}");
        surface.HoldForCheck(desk.Card("README"), TabPoint(surface, Card(first), "Work", 0.5));
        report.Expect(await desk.UntilAsync(() => Names(first).Contains("Work*", StringComparison.Ordinal)).ConfigureAwait(true), $"[S-25058] held a moment the tab opens: {Names(first)}");
        await Picture("tabs-icon").ConfigureAwait(true);
        report.Expect(surface.DebugLit == first, "[S-25058] and is lit still, the pointer not moved");
        surface.LetGoForCheck(desk.Card("README"));
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Names(first) == "Games:1, Work*:2, Photos:1", $"and let go it is in the opened one: {Names(first)}");
        Whole("[S-25058] into the opened one");

        // [S-25059] Find icon opens the tab.
        host.GoToIcon(surface, desk.View.Id, desk.Key("Notes.txt"));
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Names(first) == "Games:1, Work:2, Photos*:1" && desk.Selected() == "Notes.txt" && surface.ShownCards.Any(c => c.Model.Id == desk.WidgetOf("Notes.txt")!.Id), $"[S-25059] Find icon opens the tab that holds it: {Names(first)}, selected {desk.Selected()}");

        // [S-25053] [S-25056] A new one, collecting while it is not shown, then removed.
        fences.AddTab(first);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Tabs(first).Count == 4 && Tabs(first)[3].Tabs.Count == 3, $"[S-25053] a new tab after the shown one, shown: {Names(first)}");
        host.Mutate(_ => (Tabs(first)[3].Source, Tabs(first)[3].Rules.Extensions, Tabs(first)[3].Name) = (FenceSource.Desktop, new List<string> { ".log" }, "Logs"));
        fences.ShowTab(FenceTabs.Key(first, Tabs(first)[0].TabId));
        await File.WriteAllTextAsync(desk.Key("Fresh.log"), "x").ConfigureAwait(true);
        report.Expect(await desk.UntilAsync(() => Tabs(first)[3].Items.Count == 1).ConfigureAwait(true) && !Drawn("Fresh.log"), $"[S-25050] a tab that is not shown collects: {Names(first)}");
        Whole("[S-25050] collected");
        fences.RemoveTab(FenceTabs.Key(first, Tabs(first)[1].TabId));
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Picture("tabs-removed").ConfigureAwait(true);
        report.Expect(Apart(desk.RectOf("Zebra")!.Value, surface.Layout.Find(first)!.Rect) && Apart(desk.RectOf("README")!.Value, surface.Layout.Find(first)!.Rect), $"[S-25056] the icons of a removed tab stand beside the frame ({desk.RectOf("Zebra")}, {desk.RectOf("README")}, {surface.Layout.Find(first)!.Rect})");
        report.Expect(Names(first) == "Games*:1, Photos:1, Logs:1" && Drawn("Zebra") && Drawn("README"), $"[S-25056] removed, its icons are free: {Names(first)}");
        Whole("[S-25056] removed");

        // [S-25055] Separate, from the menu: beside the frame.
        fences.SeparateTab(FenceTabs.Key(first, Tabs(first)[1].TabId));
        await Desk.TurnsAsync().ConfigureAwait(true);
        await Picture("tabs-separated").ConfigureAwait(true);
        var beside = desk.View.Widgets.Where(w => w.Config is IHoldsDesktopItems { Name: "Photos" }).ToList();
        report.Expect(beside.Count == 1 && Names(first) == "Games*:1, Logs:1" && surface.Layout.Find(beside[0].Id)!.Rect is var own && own != surface.Layout.Find(first)!.Rect, $"[S-25055] separated it is a fence of its own, off the frame: {Names(first)}");
        Whole("[S-25055] separated");

        // [S-25056] The whole frame.
        var files = Directory.GetFileSystemEntries(desk.Folder).Length;
        fences.Remove(first);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(desk.View.Widgets.All(w => w.Id != first) && Drawn("Letter.txt") && Drawn("Fresh.log") && Directory.GetFileSystemEntries(desk.Folder).Length == files, "[S-25056] the frame removed, the icons of all its tabs are free, and no file went");
        Whole("[S-25056] the frame removed");
        host.Undo();
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Names(first) == "Games*:1, Logs:1", $"and undone it is back with its tabs: {Names(first)}");
        Whole("and undone");
    }

    private static bool Apart(FracRect a, FracRect b)
        => a.Right <= b.X + 0.001 || b.Right <= a.X + 0.001 || a.Bottom <= b.Y + 0.001 || b.Bottom <= a.Y + 0.001;

    /// <summary>A point of <paramref name="card"/>'s title bar, <paramref name="across"/> of it, in the root's DIPs.</summary>
    private static Point BarPoint(DesktopWindow surface, WidgetCard card, double across)
    {
        for (var y = 1.0; y < card.View.ActualHeight; y += 2)
        {
            var at = new Point(card.View.ActualWidth * across, y + 6);
            if (((IWidgetTabs)card.View).OnTitleBar(at))
            {
                return card.View.TransformToVisual(surface.DebugRoot).TransformPoint(at);
            }
        }

        throw new InvalidOperationException("a fence without a title bar");
    }

    /// <summary>A point of the tab <paramref name="title"/>, <paramref name="across"/> of it, in the root's DIPs.</summary>
    private static Point TabPoint(DesktopWindow surface, WidgetCard card, string title, double across)
    {
        var tabs = (IWidgetTabs)card.View;
        var y = card.View.TransformToVisual(surface.DebugRoot).Inverse.TransformPoint(BarPoint(surface, card, 0.5)).Y;
        var on = Enumerable.Range(0, (int)card.View.ActualWidth).Where(x => tabs.TabAt(new Point(x, y)) is { } tab && tab.Title == title).ToList();
        return on.Count == 0
            ? throw new InvalidOperationException($"no tab {title} in the bar")
            : card.View.TransformToVisual(surface.DebugRoot).TransformPoint(new Point(on[(int)((on.Count - 1) * across)], y));
    }

    /// <summary>The card, or its tab <paramref name="tab"/>, pressed and held at <paramref name="to"/>.</summary>
    private static void HoldTo(DesktopWindow surface, WidgetCard card, string? tab, Point to)
        => surface.HoldForCheck(card, to, tab is null ? null : TabPoint(surface, card, tab, 0.5));

    private static void Click(DesktopWindow surface, WidgetCard card, string tab)
    {
        card.CheckEditPress(TabPoint(surface, card, tab, 0.5), handle: null);
        surface.LetGoForCheck(card);
    }
}
#endif
