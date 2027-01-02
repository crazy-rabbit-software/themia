#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-25100]..[S-25109] The icon grid through the real host: switched from the desktop's own menu, an icon dragged with its cell outlined, onto
/// another and beside one, moved by the arrow keys, other spaces and sizes and back, a new file, and the undo of it all.
/// </summary>
internal static partial class DeskFilesCheck
{
    private static async Task GridPartAsync(Desk desk, string outDir, string tag)
    {
        var report = desk.Report;
        var (host, surface) = (desk.Host, desk.Surfaces[0]);
        IconCells Cells() => IconCells.Of(surface.Layout, surface.Metrics)!.Value;
        CellBox Box(string name) => GridBoxes.Cells(desk.RectOf(name)!.Value, surface.Layout.Grid).Box;
        int? In(string name) => Cells().On(Box(name));
        Dictionary<string, FracRect> Places() => desk.Free().ToDictionary(n => n, n => desk.RectOf(n)!.Value, StringComparer.Ordinal);
        bool AllInCells() => desk.Free().Select(In).ToList() is var cells && !cells.Contains(null) && cells.Distinct().Count() == cells.Count;
        bool Same(Dictionary<string, FracRect> was) => Places() is var now && now.Count == was.Count && was.All(p => now.TryGetValue(p.Key, out var at) && Lattice.Same(at, p.Value));

        async Task Picture(string name)
        {
            await Desk.TurnsAsync().ConfigureAwait(true);
            await RenderHarness.SaveAsync(surface.DebugRoot, Path.Combine(outDir, $"icon-grid-{name}-{tag}.png"), Scope).ConfigureAwait(true);
        }

        async Task Choose(Str line)
        {
            desk.Background();
            report.Expect(await desk.ChooseAsync(0, Str.Desktop_Menu_View.Text(), line.Text()).ConfigureAwait(true), $"View holds \"{line.Text()}\"");
            await Desk.TurnsAsync().ConfigureAwait(true);
            Shut();
        }

        void Shut()
        {
            foreach (var popup in VisualTreeHelper.GetOpenPopupsForXamlRoot(surface.DebugRoot.XamlRoot))
            {
                popup.IsOpen = false;
            }
        }

        // The icon held so that its box stands at the middle of a cell's, a little off it.
        void Hold(string name, int cell, int off = 2)
        {
            var (from, to) = (Box(name), Cells().Box(cell));
            var metrics = surface.Metrics;
            surface.HoldForCheck(desk.Card(name), (to.X - from.X + off) * metrics.Width / surface.Layout.Grid.Cols, (to.Y - from.Y + off) * metrics.Height / surface.Layout.Grid.Rows);
        }

        // Scattered as a user leaves them, with the grid off.
        var tiles = surface.Layout.Grid;
        var names = desk.Free();
        host.Mutate(_ =>
        {
            var layout = host.State.Views[0].Arrangement;
            for (var i = 0; i < names.Count; i++)
            {
                var icon = layout.Find(desk.WidgetOf(names[i])!.Id)!;
                icon.Rect = GridBoxes.OnLines(icon.Rect with { X = 0.02 + (0.083 * (i % 5)) + (0.006 * (i % 3)), Y = 0.03 + (0.17 * (i / 5)) + (0.012 * (i % 4)) }, layout.Grid);
            }
        });
        await desk.ReadyAsync().ConfigureAwait(true);
        var free = Places();
        report.Expect(!desk.View.AlignIcons && IconCells.Of(surface.Layout, surface.Metrics) is null, "[S-25100] a view has no icon grid until it is switched on");
        await Picture("off").ConfigureAwait(true);

        await Choose(Str.Desktop_Icons_Align).ConfigureAwait(true);
        report.Expect(desk.View.AlignIcons && AllInCells(), $"[S-25105] switched on from the desktop's menu, every free icon is in a cell of its own ({string.Join(" ", desk.Free().Select(n => $"{n}:{In(n)}"))})");
        await Picture("on").ConfigureAwait(true);
        desk.Background();
        await Desk.TurnsAsync().ConfigureAwait(true);
        var view = VisualTreeHelper.GetOpenPopupsForXamlRoot(surface.DebugRoot.XamlRoot).Count;
        report.Expect(view > 0, "the desktop's menu opens again");
        Shut();

        host.Undo();
        report.Expect(!desk.View.AlignIcons && Same(free), "[S-25105] one undo takes the switch and every move back");
        host.Redo();
        report.Expect(desk.View.AlignIcons && AllInCells(), "[S-25105] the redo brings both again");

        // One let go over a free cell, then one over another icon.
        var cells = Cells();
        var target = cells.Cell(3, cells.Rows - 2);
        Hold("Notes.txt", target);
        await Picture("drag").ConfigureAwait(true);
        var shown = surface.IconCellsForCheck;
        report.Expect(shown is [var one] && GridBoxes.Cells(one, tiles).Box == cells.Box(target), $"[S-25109] the cell under the icon held is outlined ({string.Join(" ", shown.Select(r => GridBoxes.Cells(r, tiles).Box))})");
        surface.LetGoForCheck(desk.Card("Notes.txt"));
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(In("Notes.txt") == target && surface.IconCellsForCheck.Count == 0, $"[S-25103] let go it stands in it, and the outline is gone ({In("Notes.txt")})");

        Hold("README", target, 1);
        await Picture("drag-taken").ConfigureAwait(true);
        shown = surface.IconCellsForCheck;
        surface.LetGoForCheck(desk.Card("README"));
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(In("Notes.txt") == target && In("README") is { } beside && beside != target && shown is [var outlined] && GridBoxes.Cells(outlined, tiles).Box == Box("README"),
            $"[S-25103] let go over another it stands in the nearest free cell, the one outlined ({In("README")} by {target})");

        // The arrows in edit mode: a cell a press.
        host.SetEditMode(true);
        host.SelectMany(surface.CurrentViewId, [desk.WidgetOf("Notes.txt")!.Id]);
        await Desk.TurnsAsync().ConfigureAwait(true);
        report.Expect(surface.EditKeyForCheck(new EditKeyAction(EditCommand.Move, NudgeDirection.Up, NudgeStep.Cell)) && surface.EditKeyForCheck(new EditKeyAction(EditCommand.Move, NudgeDirection.Up, NudgeStep.Cell)), "the arrows move the icon selected");
        await Picture("keys").ConfigureAwait(true);
        surface.KeysUpForCheck();
        report.Expect(In("Notes.txt") == target - 2, $"[S-25109] two presses up are two cells ({target} to {In("Notes.txt")})");
        host.SetEditMode(false);
        surface.FinishChromeForCheck();
        await Desk.TurnsAsync().ConfigureAwait(true);

        // Other spaces and sizes, and back.
        var before = Places();
        foreach (var (line, what) in new[] { (Str.Desktop_Icons_SpacingWide, "wide"), (Str.Desktop_Icons_SpacingCompact, "compact"), (Str.Desktop_Icons_Large, "large-compact") })
        {
            await Choose(line).ConfigureAwait(true);
            report.Expect(AllInCells(), $"[S-25104] {what}: every icon is in a cell of its own");
            await desk.ReadyAsync().ConfigureAwait(true);
            await Picture(what).ConfigureAwait(true);
        }

        await Choose(Str.Desktop_Icons_Medium).ConfigureAwait(true);
        await Choose(Str.Desktop_Icons_SpacingNormal).ConfigureAwait(true);
        report.Expect(Same(before), "[S-25104] back at medium and normal, each icon is where it was");

        // A new file, and a fence's icon that stays the fence's.
        var held = surface.Layout.Find(desk.WidgetOf("Zebra")!.Id)!.Rect;
        await File.WriteAllTextAsync(desk.Key("New.txt"), "new").ConfigureAwait(true);
        report.Expect(await desk.UntilAsync(() => desk.WidgetOf("New.txt") is not null).ConfigureAwait(true), "a new file comes onto the desktop");
        var firstFree = Enumerable.Range(0, cells.Count).First(c => !before.Values.Any(r => cells.On(GridBoxes.Cells(r, tiles).Box) == c));
        report.Expect(In("New.txt") == firstFree, $"[S-25102] it takes the first free cell down the columns ({In("New.txt")}, {firstFree} is free)");
        report.Expect(Lattice.Same(surface.Layout.Find(desk.WidgetOf("Zebra")!.Id)!.Rect, held), "[S-25108] the icon in the fence stands as the fence has it");

        // Shown scaled the icons are scaled as any view's again; the view's own arrangement is what stays.
        var own = desk.View.Design;
        var stored = own.Widgets.ToDictionary(w => w.Id, w => w.Rect, StringComparer.Ordinal);
        await Choose(Str.Desktop_Icons_Align).ConfigureAwait(true);
        report.Expect(!desk.View.AlignIcons && ReferenceEquals(own, desk.View.Design) && own.Widgets.Count == stored.Count && own.Widgets.All(w => Lattice.Same(w.Rect, stored[w.Id])), "[S-25105] switched off, nothing moves");
    }
}
#endif
