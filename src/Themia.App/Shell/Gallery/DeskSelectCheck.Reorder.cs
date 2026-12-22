#if DEBUG
using Themia.App.Interop;
using Themia.App.Services;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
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
    /// <summary>
    /// [S-20221] <paramref name="key"/> down and up as Windows posts it, to the surface's own windows alone: WinUI's input window among
    /// them makes the key event of it, off the screen too. Nothing goes to another program and no real key is pressed.
    /// </summary>
    private static void PressKey(DesktopWindow surface, Windows.System.VirtualKey key)
    {
        const uint wmKeyDown = 0x0100, wmKeyUp = 0x0101;
        surface.DebugRoot.Focus(Microsoft.UI.Xaml.FocusState.Programmatic);
        var windows = new List<nint> { surface.Hwnd };
        for (var i = 0; i < windows.Count; i++)
        {
            for (var child = Win32.FindWindowEx(windows[i], 0, null, null); child != 0; child = Win32.FindWindowEx(windows[i], child, null, null))
            {
                windows.Add(child);
            }
        }

        foreach (var window in windows)
        {
            if (!Win32.PostMessage(window, wmKeyDown, (nint)key, 1) || !Win32.PostMessage(window, wmKeyUp, (nint)key, unchecked((nint)0xC0000001)))
            {
                throw new System.ComponentModel.Win32Exception();
            }
        }
    }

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

            // The key as Windows hands it to the surface, through the tree to its own handler; another key leaves the move held.
            PressKey(surface, Windows.System.VirtualKey.F24);
            await Task.Delay(300).ConfigureAwait(true);
            var stillHeld = surface.DebugMoving;
            PressKey(surface, Windows.System.VirtualKey.Escape);
            for (var waited = 0; surface.DebugMoving && waited < 60; waited++)
            {
                await Task.Delay(50).ConfigureAwait(true);
            }

            var gave = stillHeld && !surface.DebugMoving;
            await Task.Delay(500).ConfigureAwait(true);
            var back = Shown().Zip(home).All(p => Same(p.First, p.Second)) && held.Items.SequenceEqual(stored) && Side(0) == look.IconSide && gave;
            report.Expect(outside == desktop && closed && back, $"an item dragged out of the fence ({name}): icon {outside:0} off it (the desktop's {desktop:0}), its place closed up {closed}; given up with Escape, everything as it was {back}");

            // [S-20460] The empty room under its items is the fence's: held there it stands at their end, where the drop leaves it.
            var body = surface.Layout.Find(fence.Id)!.Rect;
            Hold(8);
            To(8, home[8], new FracRect(body.X + body.W - 0.02, body.Bottom - 0.02, 0.01, 0.01));
            var room = Card(8).LiveRect;
            surface.CommitMove(Card(8));
            var inRoom = held.Items.Contains(Key(8), DesktopItemKeys.Comparer) && Same(room, Card(8).LiveRect);
            report.Expect(inRoom, $"an icon let go in the empty room under the fence's items ({name}): in the fence, where it was shown {inRoom}");
            await Task.Delay(500).ConfigureAwait(true);

            // [S-20461] Rolled up, its title bar takes an icon at the end; [S-20462] with Open on hover it opens under it first.
            foreach (var (hover, place) in new[] { (false, HeadPlace.Top), (true, HeadPlace.Top), (false, HeadPlace.Bottom) })
            {
                held.Items.RemoveAll(key => DesktopItemKeys.Comparer.Equals(key, Key(6)));
                host.Mutate(_ => surface.Layout.Find(icons[6].Id)!.Rect = LayoutGrids.OnLines(icons[6].Rect, surface.Layout.Grid), undo: null);
                held.Head.HoverPeek = hover;
                held.Head.Place = place;
                host.RollUp(fence.Id, rolledUp: true);
                await stand.ReadyAsync($"the fence rolled up ({name})").ConfigureAwait(true);
                await Task.Delay(500).ConfigureAwait(true);
                stored = [.. held.Items];
                home = Shown();
                var bar = FenceCells.Standing(surface.Layout.Find(fence.Id)!, surface.Layout.Grid);
                var stands = Same(bar, surface.CardFor(fence.Id)!.LiveRect);
                Hold(6);
                To(6, home[6], bar);
                var worn = Side(6);
                var alone = DesktopLook.OnTitle(held);
                var box = Card(6).LiveRect;
                var (wide, high) = DesktopGrid.IconSize(alone.Cell, metrics);
                var fitted = Math.Abs(box.W - wide) < 1e-6 && Math.Abs(box.H - high) < 1e-6;
                var lit = string.Equals(surface.DebugLit, fence.Id, StringComparison.Ordinal);
                var open = !RollUps.IsUp(held);
                await Task.Delay(500).ConfigureAwait(true);
                await RenderHarness.SaveAsync(surface.DebugRoot, Path.ChangeExtension(outPath, $".rolled-{name}{(hover ? "-hover" : string.Empty)}{(place == HeadPlace.Bottom ? "-bottom" : string.Empty)}.png"), Scope).ConfigureAwait(true);
                var untouched = held.Items.SequenceEqual(stored);
                To(6, home[6], home[6]);
                var shut = RollUps.IsUp(held) && Side(6) == desktop && surface.DebugLit is null;
                To(6, home[6], bar);
                surface.CommitMove(Card(6));
                var taken = held.Items.SequenceEqual([.. stored, Key(6)]);
                report.Expect(worn == alone.IconSide && fitted && stands && lit && open == hover && untouched && shut && taken && !Card(6).IsFaulted,
                    $"an icon held on the rolled-up fence's title bar ({name}, {place}, open on hover {hover}): icon {worn:0} (icon only {alone.IconSide:0}), in an icon's box {fitted}, the bar where it is hit {stands}, its light {lit}, the fence open {open}, nothing stored {untouched}, off it again as before {shut}, let go in the fence at its end {taken}");
                held.Head.Place = HeadPlace.Top;
                host.RollUp(fence.Id, rolledUp: false);
                await Task.Delay(500).ConfigureAwait(true);
            }
        }

        void HostListing(IReadOnlyList<DesktopItem> items) => Services.Files.HostDesktopItems.Instance.AdoptForCheck(items);
    }
}
#endif
