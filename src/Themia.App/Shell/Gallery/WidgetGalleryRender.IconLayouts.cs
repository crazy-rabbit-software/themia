#if DEBUG
using Themia.App.Services.Files;
using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>[S-24040]..[S-24043] The gallery check's part on the icon gallery's switch of icon layouts.</summary>
internal static partial class WidgetGalleryRender
{
    /// <summary>
    /// The three layouts in both tabs: each icon in that layout's box, none over another or a heading, the selection, the checks and
    /// the scroll kept, the arrows by place, a search, an icon placed in the desktop's own layout, and the choice kept over a closing.
    /// </summary>
    private static async Task IconLayoutsAsync(StandInDesktop stand, DesktopWindow surface, Action<bool, string> expect)
    {
        var host = stand.Host;
        var metrics = surface.Metrics;
        var desktops = DesktopCell.CurrentLayout;
        surface.OpenIconGallery();
        await stand.ReadyAsync("the icon layouts").ConfigureAwait(true);
        var gallery = surface.DebugGallery!;
        expect(WidgetGalleryView.IconLayout == desktops, $"[S-24040] the icons start in the desktop's layout ({WidgetGalleryView.IconLayout})");

        var page = gallery.IconPage!;
        var keys = page.KeysForCheck.ToList();
        var marked = page.PlacedForCheck;
        foreach (var layout in new[] { DesktopIconLayout.Beside, DesktopIconLayout.IconOnly, DesktopIconLayout.Below })
        {
            page.DebugSelect([keys[1], keys[4]]);
            var picked = page.SelectedForCheck.ToList();
            gallery.ShowIconsIn(layout);
            await stand.ReadyAsync("the icons " + layout).ConfigureAwait(true);
            var box = UnplacedItems.Box(new DesktopLook(DesktopCell.Current, layout), metrics);
            var sheet = page.SheetForCheck;
            List<DipRect> parts = [.. sheet.Cells, .. sheet.Headings.Select(h => h.Box)];
            var apart = !parts.Where((a, i) => parts.Skip(i + 1).Any(b => a.X < b.X + b.Width - 0.01 && b.X < a.X + a.Width - 0.01 && a.Y < b.Y + b.Height - 0.01 && b.Y < a.Y + a.Height - 0.01)).Any();
            expect(sheet.Cells.Count == keys.Count && sheet.Cells.All(c => Math.Abs(c.Width - box.Width) < 0.01 && Math.Abs(c.Height - box.Height) < 0.01 && c.X + c.Width <= gallery.IconRoom!.Value.Width) && apart,
                $"[S-24040] {layout}: {sheet.Cells.Count} icons in boxes of {box.Width:0}x{box.Height:0}, none over another or a heading");
            expect(page.KeysForCheck.SequenceEqual(keys) && picked.Count > 0 && page.SelectedForCheck.SequenceEqual(picked) && page.PlacedForCheck == marked, $"[S-24040] {layout}: the same icons, {picked.Count} still selected, {marked} still checked");

            // The arrows by where the icons stand now.
            var from = keys.IndexOf(page.FocusForCheck!);
            _ = page.DebugKey(WidgetKey.Down);
            var to = keys.IndexOf(page.FocusForCheck!);
            var under = sheet.Cells.Any(c => c.Y > sheet.Cells[from].Y + 0.01);
            expect(to == sheet.Beside(from, down: true) && (to != from) == under, $"[S-24040] {layout}: Down goes from icon {from} to {(under ? "the one under it" : "itself, the page's last row")}, {to}");

            gallery.Search("photos");
            var found = page.KeysForCheck.Count;
            gallery.Search(string.Empty);
            expect(found == 1 && page.KeysForCheck.SequenceEqual(keys), $"[S-24040] {layout}: a search finds {found}, emptied it shows all again");
        }

        expect(DesktopCell.CurrentLayout == desktops && host.State.Preferences.DesktopIconLayout == desktops, "[S-24040] the desktop's own layout is as it was");

        // [S-24041] Shown in another layout, an icon carried to the desktop is drawn and lands in the desktop's.
        gallery.ShowIconsIn(DesktopIconLayout.IconOnly);
        await stand.ReadyAsync("an icon to drag").ConfigureAwait(true);
        var before = surface.Layout.Widgets.Select(w => w.Id).ToHashSet(StringComparer.Ordinal);
        surface.DebugThingDrag([keys[1]]);
        var outlines = host.Placing?.Outlines(0.5, 0.5, metrics, surface.SizesNow) ?? [];
        surface.ShowGhosts(outlines);
        await stand.ReadyAsync("an icon carried").ConfigureAwait(true);
        var land = UnplacedItems.Box(DesktopLook.Desktop, metrics);
        bool Desktops(FracRect rect) => Math.Abs((rect.W * metrics.Width) - land.Width) < 1 && Math.Abs((rect.H * metrics.Height) - land.Height) < 1;
        expect(outlines is [var held] && Desktops(held.Rect) && surface.IconGhostsShown == 1, $"[S-24041] under the pointer it is drawn in the desktop's box, {land.Width:0}x{land.Height:0}");
        _ = host.CompletePlacement(surface, 0.5, 0.5);
        await stand.ReadyAsync("an icon landed").ConfigureAwait(true);
        var landed = surface.Layout.Widgets.Where(w => !before.Contains(w.Id)).ToList();
        expect(landed is [var one] && Desktops(one.Rect), "[S-24041] it lands in the desktop's box");

        // [S-24041] The choice stays over a closing.
        surface.OpenWidgetGallery();
        await stand.ReadyAsync("the widget gallery between").ConfigureAwait(true);

        // [S-24042] A page taller than the well keeps its top row over a switch, and is where it was after switching back.
        HostDesktopItems.Instance.AdoptForCheck([.. Enumerable.Range(0, 900).Select(i => $"File {i:000}.txt").Select(name => new DesktopItem(@"C:\Users\Public\Desktop\" + name, name, DesktopItemKind.File))]);
        surface.OpenIconGallery(DesktopWindow.NotOnViewTab);
        await stand.ReadyAsync("many icons").ConfigureAwait(true);
        gallery = surface.DebugGallery!;
        expect(WidgetGalleryView.IconLayout == DesktopIconLayout.IconOnly && gallery.IconPage!.SheetForCheck.Cells[0].Height < land.Height, "[S-24041] opened again, the gallery still shows icons only");
        gallery.ShowIconsIn(DesktopIconLayout.Below);
        await stand.ReadyAsync("many icons below").ConfigureAwait(true);
        page = gallery.IconPage!;
        gallery.ScrollIcons(page.SheetForCheck.Cells[page.KeysForCheck.Count / 2].Y);
        await stand.ReadyAsync("many icons scrolled").ConfigureAwait(true);
        var top = page.TopAt(gallery.IconsScrolled + 1);
        foreach (var layout in new[] { DesktopIconLayout.Beside, DesktopIconLayout.IconOnly, DesktopIconLayout.Below })
        {
            gallery.ShowIconsIn(layout);
            await stand.ReadyAsync("many icons " + layout).ConfigureAwait(true);
            expect(top is not null && gallery.IconsScrolled > 0 && Math.Abs(page.PlaceOf(top) - gallery.IconsScrolled) < 1,
                $"[S-24042] {layout}: scrolled to {gallery.IconsScrolled:0}, the row of the icon that stood at the top ({page.PlaceOf(top):0})");
        }

        gallery.ShowIconsIn(desktops);
        HostDesktopItems.Instance.AdoptForCheck([]);
        await stand.ReadyAsync("the icon layouts done").ConfigureAwait(true);
    }
}
#endif
