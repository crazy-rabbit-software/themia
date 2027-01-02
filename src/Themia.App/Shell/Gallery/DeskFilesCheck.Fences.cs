#if DEBUG
using Themia.App.Widgets;
using Themia.Core.Desktop;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Gallery;

/// <summary>[S-25075]..[S-25082] One fence on every view, through the real host on two displays with a view each: nothing it holds is ever lost or there twice.</summary>
internal static partial class DeskFilesCheck
{
    private static async Task EveryViewPartAsync(Desk desk, string outDir)
    {
        var report = desk.Report;
        var (host, left, right) = (desk.Host, desk.Surfaces[0], desk.Surfaces[1]);
        ViewState Home() => host.State.Views[0];
        ViewState Other() => host.State.FindView(Work)!;
        IHoldsDesktopItems? Fence(ViewState view) => view.Widgets.Select(w => w.Config).OfType<IHoldsDesktopItems>().FirstOrDefault();
        string Where(string name) => string.Join(", ", host.State.Views.Where(v => DesktopViews.ShowsItem(v, desk.Key(name))).Select(v => $"{v.Name}{(DesktopFences.Holding(v.Arrangement, desk.Key(name)) is null ? string.Empty : " in the fence")}"));
        const string Everywhere = "Home in the fence, Work in the fence, Office in the fence";
        void Whole(string when)
        {
            var wrong = DesktopHomes.Doubled(host.State)
                ? ["an icon in two places"]
                : Directory.GetFileSystemEntries(desk.Folder).Where(key => !host.State.Views.Exists(v => DesktopViews.ShowsItem(v, key))).Select(key => $"{Path.GetFileName(key)} nowhere").ToList();
            report.Expect(wrong.Count == 0, $"{when}: every icon in one place ({string.Join(", ", wrong)})");
        }

        async Task Picture(string name)
        {
            await Desk.TurnsAsync().ConfigureAwait(true);
            for (var i = 0; i < 2; i++)
            {
                await RenderHarness.SaveAsync(desk.Surfaces[i].DebugRoot, Path.Combine(outDir, $"{name}-{i + 1}.png"), Scope).ConfigureAwait(true);
            }
        }

        var steps = host.UndoStepsForCheck;
        ((IDesktopFences)host).ShowOnEveryView(desk.Fence, true);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Where("Zebra") == Everywhere && host.UndoStepsForCheck == steps + 1, $"[S-25075] switched on: Zebra is on {Where("Zebra")}, in one step");
        report.Expect(right.ShownCards.Any(c => c.Model.Config is IDesktopItemConfig i && DesktopItemKeys.Comparer.Equals(i.Item, desk.Key("Zebra"))), "[S-25075] and drawn on the second display");
        Whole("[S-25075] switched on");
        await Picture("every-view").ConfigureAwait(true);

        // Put in on the second display's view.
        host.Mutate(_ => DesktopFences.MoveIn(Other().Arrangement, Other().Widgets.First(w => w.Config is IHoldsDesktopItems).Id, [desk.Key("Notes.txt")], 0, key => DesktopViews.Take(host.State, key)), undo: UndoAction.Move);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Where("Notes.txt") == Everywhere && Fence(Home())!.Items[0] == desk.Key("Notes.txt"), $"[S-25077] put in on Office, first there: on {Where("Notes.txt")}, first on both");
        Whole("[S-25077] put in");

        // Dragged out of it on the first display, over to the second: it is free there alone.
        host.Mutate(state =>
        {
            var icon = Home().Arrangement.Widgets.First(w => w.Config is IDesktopItemConfig i && DesktopItemKeys.Comparer.Equals(i.Item, desk.Key("Zebra")));
            _ = DesktopFences.Carried(state, Home(), icon.Widget); // ignore: an icon carries nothing
            Home().Remove(icon.Id);
            Other().Add(new WidgetInstance(icon.Widget) { Rect = icon.Rect with { X = 0.5, Y = 0.7 } });
        }, undo: UndoAction.Move);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Where("Zebra") == "Office", $"[S-25077] dragged out to the other display: on {Where("Zebra")}");
        Whole("[S-25077] dragged out");
        await Picture("every-view-out").ConfigureAwait(true);
        host.Undo();
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Where("Zebra") == Everywhere, $"and undone: on {Where("Zebra")}");

        // [S-25079] It collects from both views.
        host.Mutate(_ => (Fence(Home())!.Source, Fence(Home())!.Rules.Everything) = (FenceSource.Desktop, true));
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Directory.GetFileSystemEntries(desk.Folder).All(key => Fence(Home())!.Items.Contains(key) && Fence(Other())!.Items.Contains(key)), $"[S-25079] of all items, it has every one on both views ({Fence(Home())!.Items.Count})");
        Whole("[S-25079] collecting");
        await File.WriteAllTextAsync(desk.Key("Fresh.txt"), "x").ConfigureAwait(true);
        await desk.UntilAsync(() => Where("Fresh.txt").Length > 0).ConfigureAwait(true);
        report.Expect(Where("Fresh.txt") == Everywhere, $"[S-25079] a new file is in it: on {Where("Fresh.txt")}");
        host.Mutate(_ => (Fence(Other())!.Source, Fence(Other())!.Rules.Everything) = (FenceSource.Held, false));

        // [S-25080] A view more, one less, and the switch off on Office.
        host.Mutate(s => s.Views.Add(ViewState.Create("Games")), undo: UndoAction.Change);
        report.Expect(Where("Zebra") == Everywhere + ", Games in the fence", $"[S-25080] a new view has it: {Where("Zebra")}");
        host.DeleteView(host.State.Views[^1].Id);
        report.Expect(Where("Zebra") == Everywhere, $"[S-25080] and a deleted one takes nothing along: {Where("Zebra")}");
        ((IDesktopFences)host).ShowOnEveryView(Other().Widgets.First(w => w.Config is IHoldsDesktopItems).Id, false);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Where("Zebra") == "Office in the fence" && Fence(Home()) is null, $"[S-25078] switched off on Office it stays there with its icons: {Where("Zebra")}");
        Whole("[S-25078] switched off");
        host.Undo();
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Where("Zebra") == Everywhere, $"and undone it is everywhere again: {Where("Zebra")}");

        // [S-25078] Removed on Home: its icons stay free there.
        ((IDesktopFences)host).Remove(Home().Widgets.First(w => w.Config is IHoldsDesktopItems).Id);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(Where("Zebra") == "Home" && Fence(Home()) is null && Fence(Other()) is null, $"[S-25078] removed on Home, its icons are free there: {Where("Zebra")}");
        Whole("[S-25078] removed");
        host.Undo();
        await Desk.TurnsAsync().ConfigureAwait(true);
        Whole("and undone");
        report.Expect(left.ShownCards.Any(c => c.Model.Config is IHoldsDesktopItems) && right.ShownCards.Any(c => c.Model.Config is IHoldsDesktopItems), "with the fence on both displays");
    }
}
#endif
