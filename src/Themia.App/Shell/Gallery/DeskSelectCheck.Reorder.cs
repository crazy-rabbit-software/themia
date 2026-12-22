#if DEBUG
using Themia.App.Services;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-20220]..[S-20224] An item dragged in a fence, on its Card and Transparent, in the kind of list asked for: the other items
/// stand where a drop there puts them while it is still held, nothing is stored before the drop and a move given up leaves no
/// trace; an icon held over a fence wears the fence's look, and the desktop's again off it. Drawn mid-move.
/// </summary>
internal static partial class DeskSelectCheck
{
    private static async Task CheckReorderAsync(AppHost host, DesktopWindow surface, StandInDesktop stand, WidgetInstance fence, CheckReport report, string outPath)
    {
        var folder = Path.Combine(Path.GetTempPath(), "themia-desk-select-check");
        string Key(int i) => Path.Combine(folder, $"Sample {(char)('A' + i)}.txt");
        const int Count = 9;
        HostListing([.. Enumerable.Range(0, Count).Select(i => new DesktopItem(Key(i), $"Sample {(char)('A' + i)}", DesktopItemKind.File))]);
        var held = (IHoldsDesktopItems)fence.Config;
        var metrics = surface.Metrics;
        var icons = Enumerable.Range(0, Count).Select(i =>
        {
            var icon = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0.04, 0.04 + (0.10 * i), 0.05, 0.09));
            ((IDesktopItemConfig)icon.Config).Item = Key(i);
            return icon;
        }).ToList();

        WidgetCard Card(int i) => surface.CardFor(icons[i].Id)!;
        FracRect[] Shown() => [.. Enumerable.Range(0, Count).Select(i => Card(i).LiveRect)];
        double Side(int i) => ((IDesktopIconView)Card(i).View).DragIconBox.Width;
        static bool Same(FracRect a, FracRect b) => Lattice.Same(a, b);
        FracRect Cell(int slot) => FenceCells.Cell(FenceCells.Of(surface.Layout.Find(fence.Id)!, held, metrics).Clamped(held.Items.Count), slot);
        void Hold(int i) => surface.BeginMove(Card(i), new Point((Card(i).LiveRect.X + (Card(i).LiveRect.W / 2)) * metrics.Width, (Card(i).LiveRect.Y + (Card(i).LiveRect.H / 2)) * metrics.Height));
        void To(int i, FracRect from, FracRect to)
        {
            surface.PreviewMove(Card(i), to.X + (to.W / 2) - from.X - (from.W / 2), to.Y + (to.H / 2) - from.Y - (from.H / 2));
            surface.FlushMove();
        }

        foreach (var ground in new[] { FillChoice.Default(), FillChoice.Transparent() })
        {
            var name = $"{(held.Style == ItemStyle.RowList ? "horizontal" : held.Style.ToString().ToLowerInvariant())}-{(ground.Kind == FillKind.Transparent ? "transparent" : "card")}";
            host.Mutate(state =>
            {
                var view = state.Views[0];
                view.RemoveAll(w => w.Id != fence.Id);
                held.Items.Clear();
                (held.IconSize, held.Scroll, held.Name) = (DesktopIconSize.Large, 0, "Work");
                (fence.Background, fence.ItemBackground, fence.ItemTextColor) = (ground, FillChoice.Of("#2D6A4F", 1), "#FFD166");
                surface.Layout.Find(fence.Id)!.Rect = LayoutGrids.OnLines(new FracRect(0.25, 0.10, 0.45, 0.62), surface.Layout.Grid);
                foreach (var icon in icons)
                {
                    ScratchViews.Place(view, new WidgetInstance(icon.Widget) { Rect = LayoutGrids.OnLines(icon.Rect, ScratchViews.Layout(view).Grid) });
                }

                held.Items.AddRange(Enumerable.Range(0, 6).Select(Key));
            }, undo: null);
            await stand.ReadyAsync($"the fence to reorder ({name})").ConfigureAwait(true);

            var look = DesktopLook.Of(held);
            var stored = held.Items.ToList();
            var home = Shown();

            // Inside the fence: the item last shown held over the second place.
            var last = Math.Min(5, FenceCells.Of(surface.Layout.Find(fence.Id)!, held, metrics).Shown - 1);
            Hold(last);
            To(last, home[last], Cell(1));

            // On their way (drawn alone: where they are at a moment is the glide's, not checked), then there.
            await RenderHarness.SaveAsync(surface.DebugRoot, Path.ChangeExtension(outPath, $".glide-{name}.png"), Scope).ConfigureAwait(true);
            await Task.Delay(500).ConfigureAwait(true);
            var made = Shown();
            await RenderHarness.SaveAsync(surface.DebugRoot, Path.ChangeExtension(outPath, $".reorder-{name}.png"), Scope).ConfigureAwait(true);
            var kept = held.Items.SequenceEqual(stored);
            surface.CommitMove(Card(last));
            var landed = Shown();
            var jumps = Enumerable.Range(0, Count).Where(i => Card(i).Visibility == Microsoft.UI.Xaml.Visibility.Visible && !Same(made[i], landed[i])).ToList();
            var moved = Enumerable.Range(1, last).All(i => !Same(home[i], made[i]));
            report.Expect(moved && kept && jumps.Count == 0, $"reorder in the fence ({name}): the others made room while held {moved}, nothing stored before the drop {kept}, items that jumped at the drop [{string.Join(",", jumps)}]");

            // An icon from the free desktop: the fence's look over it, the desktop's off it, the fence's at once after the drop.
            stored = [.. held.Items];
            home = Shown();
            var free = home[7];
            Hold(7);
            var before = Side(7);
            To(7, free, Cell(2));
            var over = Side(7);
            var overBox = Card(7).LiveRect;
            await Task.Delay(500).ConfigureAwait(true);
            await RenderHarness.SaveAsync(surface.DebugRoot, Path.ChangeExtension(outPath, $".style-{name}.png"), Scope).ConfigureAwait(true);
            To(7, free, new FracRect(0.80, 0.55, free.W, free.H));
            var off = Side(7);
            await Task.Delay(500).ConfigureAwait(true);
            var restored = Enumerable.Range(0, Count).Where(i => i != 7).All(i => Same(home[i], Card(i).LiveRect));
            To(7, free, Cell(2));
            surface.CommitMove(Card(7));
            var after = Side(7);
            var fits = Same(overBox, Card(7).LiveRect);
            var desktop = DesktopLook.Desktop.IconSide;
            report.Expect(before == desktop && over == look.IconSide && off == desktop && after == look.IconSide && fits && restored && !Card(7).IsFaulted,
                $"a free icon held over the fence ({name}): icon {before:0} free, {over:0} over it (the fence's {look.IconSide:0}), {off:0} off it again, {after:0} after the drop; in the box it lands in {fits}; the fence's items back while it is off {restored}");

            // Taken out of the fence, then given up: no trace.
            await Task.Delay(500).ConfigureAwait(true);
            stored = [.. held.Items];
            home = Shown();
            var next = icons.FindIndex(icon => ((IDesktopItemConfig)icon.Config).Item == stored[1]);
            Hold(0);
            To(0, home[0], new FracRect(0.80, 0.55, free.W, free.H));
            var outside = Side(0);
            await Task.Delay(500).ConfigureAwait(true);
            var closed = Same(home[0], Card(next).LiveRect);
            surface.CancelMove(Card(0));
            await Task.Delay(500).ConfigureAwait(true);
            var back = Shown().Zip(home).All(p => Same(p.First, p.Second)) && held.Items.SequenceEqual(stored) && Side(0) == look.IconSide;
            report.Expect(outside == desktop && closed && back, $"an item dragged out of the fence ({name}): icon {outside:0} off it (the desktop's {desktop:0}), its place closed up {closed}; given up, everything as it was {back}");
        }

        void HostListing(IReadOnlyList<DesktopItem> items) => Services.Files.HostDesktopItems.Instance.AdoptForCheck(items);
    }
}
#endif
