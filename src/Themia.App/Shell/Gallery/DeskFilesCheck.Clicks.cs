#if DEBUG
using Themia.App.Services;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>[S-24965] What a click and the icons' menu make on the desktop: a fence of the selection, through the real host.</summary>
internal static partial class DeskFilesCheck
{
    private static async Task ClicksAsync(Desk desk)
    {
        await FenceOfSelectionAsync(desk).ConfigureAwait(true);
    }

    /// <summary>[S-24965] [S-24966] "Create fence from selection" for icons apart, side by side, in a fence and at the edge.</summary>
    private static async Task FenceOfSelectionAsync(Desk desk)
    {
        var report = desk.Report;
        var line = Str.Desktop_Fence_FromSelection.Text();

        desk.Context("Folder A");
        report.Expect(!(await desk.MenuAsync().ConfigureAwait(true)).Contains(line), "one folder alone offers no fence of a selection");

        await FenceAsync("neighbours", "Folder A", "Folder B").ConfigureAwait(true);
        await FenceAsync("neighbours of a column", "Letter.txt", "Notes.txt", "README").ConfigureAwait(true);

        Put("Folder A", 0.02, 0.05);
        Put("README", 0.75, 0.85);
        await FenceAsync("icons far apart", "Folder A", "README").ConfigureAwait(true);

        Put("Folder A", 0.96, 0.92);
        Put("Folder B", 0.92, 0.92);
        await FenceAsync("icons in the corner", "Folder A", "Folder B").ConfigureAwait(true);

        desk.Host.PlaceInFence(desk.Fence, [desk.Key("Letter.txt"), desk.Key("Notes.txt")]);
        await Desk.TurnsAsync().ConfigureAwait(true);
        await FenceAsync("icons of another fence", "Letter.txt", "Notes.txt").ConfigureAwait(true);
        await FenceAsync("one in a fence, one free", "Letter.txt", "README").ConfigureAwait(true);

        void Put(string name, double x, double y)
        {
            var widget = desk.WidgetOf(name)!;
            var rect = GridBoxes.OnLines(desk.RectOf(name)!.Value with { X = x, Y = y }, desk.Surfaces[0].Layout.Grid);
            desk.Host.Land(desk.Surfaces[0], [new Landing(widget.Id, rect)], UndoAction.Move, widget.Id);
        }

        async Task FenceAsync(string what, params string[] names)
        {
            var on = desk.Surfaces.Count - 1;
            await Desk.TurnsAsync().ConfigureAwait(true);
            var before = desk.Surfaces[on].Layout.Widgets.ToDictionary(w => w.Id, w => w.Rect);
            var files = Directory.GetFileSystemEntries(desk.Folder).Order().ToList();
            desk.Click(names[0], on);
            foreach (var name in names.Skip(1))
            {
                desk.Click(name, on, ctrl: true);
            }

            desk.Context(names[0], on);
            if (!await desk.ChooseAsync(on, line).ConfigureAwait(true))
            {
                report.Expect(false, $"{what}: the menu has the line");
                return;
            }

            await desk.UntilAsync(() => desk.Surfaces[on].Layout.Widgets.Any(w => !before.ContainsKey(w.Id))).ConfigureAwait(true);
            await Desk.TurnsAsync().ConfigureAwait(true);
            var made = desk.Surfaces[on].Layout.Widgets.FirstOrDefault(w => !before.ContainsKey(w.Id));
            if (made?.Config is not IHoldsDesktopItems fence)
            {
                report.Expect(false, $"{what}: a fence is made");
                return;
            }

            var held = fence.Items.Select(k => Path.GetFileName(k)!).ToList();
            report.Expect(held.Order().SequenceEqual(names.Order()), $"{what}: it holds them and nothing else ([{string.Join(", ", held)}])");
            var mine = desk.Surfaces[on].Layout.Widgets.Where(w => w.Config is IDesktopItemConfig icon && fence.Items.Contains(DesktopItemKeys.Of(icon))).Select(w => w.Id).ToHashSet();
            var inOther = DesktopFences.Members(desk.Surfaces[on].Layout).Keys.ToHashSet();
            var covered = desk.Surfaces[on].Layout.Widgets.Where(w => w.Id != made.Id && !mine.Contains(w.Id) && !inOther.Contains(w.Id) && Lattice.Overlaps(w.Rect, made.Rect))
                .Select(w => w.Config is IDesktopItemConfig icon ? Path.GetFileName(icon.Item) : w.Id).ToList();
            report.Expect(covered.Count == 0, $"{what}: it covers nothing ({string.Join(", ", covered)}; at {At(made.Rect)})");
            var cells = FenceCells.Of(made.Rect, fence, desk.Surfaces[on].Metrics, FenceCells.GroundOf(made));
            report.Expect(cells.MaxScroll(held.Count) == 0, $"{what}: it shows them all ({cells.Columns} x {cells.Rows})");
            desk.Host.Undo();
            await Desk.TurnsAsync().ConfigureAwait(true);
            var moved = desk.Surfaces[on].Layout.Widgets.Where(w => !before.TryGetValue(w.Id, out var was) || !Lattice.Same(was.X, w.Rect.X) || !Lattice.Same(was.Y, w.Rect.Y)).ToList();
            report.Expect(moved.Count == 0 && desk.Surfaces[on].Layout.Widgets.Count == before.Count, $"{what}: one undo puts everything back ({moved.Count} elsewhere)");
            report.Expect(Directory.GetFileSystemEntries(desk.Folder).Order().SequenceEqual(files), $"{what}: no file moved");
        }

        static string At(FracRect r) => FormattableString.Invariant($"{r.X:0.###},{r.Y:0.###} {r.W:0.###}x{r.H:0.###}");
    }
}
#endif
