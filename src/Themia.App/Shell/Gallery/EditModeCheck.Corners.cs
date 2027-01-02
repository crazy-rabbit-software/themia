#if DEBUG
using Themia.App.Interop;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.App.Services;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24580] What is dragged shows its four corners whatever went before it: drags that follow one another at once, a move given up,
/// a page closed, a display gone and back, a pause, a view switched, each measured on the picture, never on a flag alone.
/// </summary>
internal static partial class EditModeCheck
{
    /// <summary>How far a corner's bar may be from its ink, a channel's mean: what a picture's edges and rounding do.</summary>
    private const double InkOff = 24;

    /// <summary>The same for an icon, whose corners are as faint as its ghost ([S-13046]): drawn they are 43 to 53 off, not drawn 100 and more.</summary>
    private const double GhostInkOff = 60;

    private static async Task Corners(StandInDesktop stand, DesktopWindow first, DesktopWindow second, CheckReport report, Func<string, Task> shot)
    {
        var host = stand.Host;
        var (surface, other) = (first, second);

        // What is as faint as an icon's ghost is measured over what it stands on: the second display has the first one's wallpaper, each
        // time it comes, or its corners are read over nothing (in dark 69 off where the same corners are 53 over the wallpaper).
        ((Microsoft.UI.Xaml.Controls.Panel)other.DebugRoot).Background = ((Microsoft.UI.Xaml.Controls.Panel)surface.DebugRoot).Background;
        DesktopWindow Back(MonitorTarget display)
        {
            var back = stand.Add(display);
            stand.Show(back);
            ((Microsoft.UI.Xaml.Controls.Panel)back.DebugRoot).Background = ((Microsoft.UI.Xaml.Controls.Panel)surface.DebugRoot).Background;
            return back;
        }

        // [S-24950] Every icon's view and place.
        string Icons() => string.Join("; ", host.State.Views.SelectMany(v => v.Design.Widgets.Where(w => w.Config is IDesktopItemConfig).Select(w => $"{v.Id} {((IDesktopItemConfig)w.Config).Item} {w.Rect}")));
        WidgetInstance Clock(double x, double y) => WidgetInstance.Create(new WidgetId("clock"), new FracRect(x, y, 0.14, 0.16));
        WidgetInstance Icon(double x, int n)
        {
            var icon = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(x, 0.8, 0.05, 0.08));
            ((IDesktopItemConfig)icon.Config).Item = $@"C:\Users\sample\Desktop\Corner {n}.txt";
            return icon;
        }

        var (a, b, far) = (Clock(0.15, 0.2), Clock(0.45, 0.2), Clock(0.75, 0.2));
        var (icon, icon2) = (Icon(0.2, 1), Icon(0.4, 2));
        var (there, thereIcon) = (Clock(0.4, 0.4), Icon(0.3, 3));
        host.Mutate(
            s =>
            {
                s.Views[0].RemoveAll(static _ => true);
                s.Views[1].RemoveAll(static _ => true);
                foreach (var it in new[] { a, b, far, icon, icon2 })
                {
                    ScratchViews.Place(s.Views[0], it);
                }

                foreach (var it in new[] { there, thereIcon })
                {
                    ScratchViews.Place(s.Views[1], it);
                }
            },
            undo: null);
        host.SetEditMode(true);
        await stand.ReadyAsync("the corners' widgets").ConfigureAwait(true);

        WidgetCard Card(WidgetInstance it) => surface.CardFor(it.Id) ?? other.CardFor(it.Id) ?? throw new InvalidOperationException("a widget has no card");
        DesktopWindow On(WidgetInstance it) => surface.CardFor(it.Id) is not null ? surface : other;

        // The widget pressed and dragged, its corners measured while it is held, let go.
        async Task Drag(string after, WidgetInstance it, double dx = 40, bool letGo = true)
        {
            On(it).HoldForCheck(Card(it), dx, 30);
            report.Expect(On(it).DebugMoving, $"[S-24580] {after}: it moves");
            await Held(after, it).ConfigureAwait(true);
            if (letGo)
            {
                On(it).LetGoForCheck(Card(it));
            }
        }

        async Task Held(string after, WidgetInstance it)
        {
            await stand.ReadyAsync(after).ConfigureAwait(true);
            var off = await InkOffAsync(On(it), Card(it).Cell, selected: On(it).IsSelected(Card(it))).ConfigureAwait(true);
            var faint = Card(it).Opacity < 1;
            if (!report.Expect(off <= (faint ? GhostInkOff : InkOff), $"[S-24580] {after}: the held widget's corners are drawn (off by {off:0})"))
            {
                await shot($"corners-{report.Failures}").ConfigureAwait(true);
            }
        }

        async Task Stands(string after)
        {
            await stand.ReadyAsync(after).ConfigureAwait(true);
            foreach (var at in new[] { surface, other })
            {
                report.Expect(at.ChromeForCheck.Look == (host.EditMode ? EditChromeLook.Whole : EditChromeLook.None), $"[S-24580] {after}: {at.Monitor.Id} shows all it should ({at.ChromeForCheck.Look})");
            }
        }

        // One after the other, faster than the marks fade.
        await Drag("a drag", a).ConfigureAwait(true);
        await Drag("a second drag at once", b).ConfigureAwait(true);
        await Drag("the same widget again at once", b, dx: -40).ConfigureAwait(true);
        surface.HoldForCheck(Card(a), 40, 0);
        Card(a).GiveUpMove();
        await Drag("a drag right after one given up", a).ConfigureAwait(true);
        await Stands("dropped").ConfigureAwait(true);

        // Beside each other: the one that was near is dragged next.
        surface.HoldForCheck(Card(a), Card(b).Cell.X - Card(a).Cell.X - Card(a).Cell.Width, Card(b).Cell.Y - Card(a).Cell.Y);
        await stand.ReadyAsync("beside each other").ConfigureAwait(true);
        surface.LetGoForCheck(Card(a));
        surface.HoldForCheck(Card(b), 0, 20);
        await Held("the neighbour dragged at once", b).ConfigureAwait(true);
        report.Expect(Card(b).CornersAloneForCheck, "[S-24580] the neighbour dragged at once shows its corners alone, no edge bars");
        surface.LetGoForCheck(Card(b));
        await Stands("beside each other, dropped").ConfigureAwait(true);

        // An Appearance page open, closed by a click away, by the drag itself, on the other display.
        surface.OpenPage(Core.Settings.SettingsPageId.Appearance, []);
        await stand.ReadyAsync("the Appearance page").ConfigureAwait(true);
        surface.PressEmptyForCheck();
        await Drag("the Appearance page closed by a click away", a).ConfigureAwait(true);
        surface.OpenPage(Core.Settings.SettingsPageId.Appearance, []);
        await stand.ReadyAsync("the Appearance page again").ConfigureAwait(true);
        await Drag("a drag with the Appearance page open", b).ConfigureAwait(true);
        surface.PressEmptyForCheck();
        other.OpenPage(Core.Settings.SettingsPageId.Appearance, []);
        await stand.ReadyAsync("the Appearance page there").ConfigureAwait(true);
        await Drag("a drag with it open on the other display", a).ConfigureAwait(true);
        host.PressedOn(surface);
        await Stands("the Appearance page closed").ConfigureAwait(true);
        surface.OpenPage(Core.Settings.SettingsPageId.Appearance, []);
        await stand.ReadyAsync("and left with it").ConfigureAwait(true);
        host.SetEditMode(false);
        host.SetEditMode(true);
        await Stands("edit mode left with the page open, entered again").ConfigureAwait(true);
        await Drag("edit mode entered again", a).ConfigureAwait(true);

        // Something placed, then a widget dragged.
        host.BeginPlacement(new WidgetPick(new WidgetId("clock")));
        host.CancelPlacement();
        await Drag("a placement given up", b).ConfigureAwait(true);

        // Several, then one of them.
        host.SelectMany(host.State.Views[0].Id, [a.Id, b.Id]);
        surface.HoldForCheck(Card(a), 0, 40);
        await stand.ReadyAsync("two held").ConfigureAwait(true);
        var round = await InkOffAsync(surface, surface.DebugFrame.Box, selected: true).ConfigureAwait(true);
        report.Expect(round <= InkOff, $"[S-24580] two held: their frame's corners are drawn (off by {round:0})");
        surface.LetGoForCheck(Card(a));
        host.Select(null);
        await Drag("one of them alone", b).ConfigureAwait(true);

        // A view being added, given up.
        _ = surface.BeginAddView(); // ignore: read off the marks
        surface.CancelAddView();
        await Drag("a view not added after all", a).ConfigureAwait(true);
        await Stands("before the displays").ConfigureAwait(true);

        // A display gone while one of its widgets is held; then back, in edit mode.
        var display = other.Monitor;
        var icons = Icons();
        other.HoldForCheck(Card(there), 40, 40);
        report.Expect(host.HoldsWidgets, "[S-24581] held on the display that goes");
        stand.Remove(other);
        report.Expect(!host.HoldsWidgets, "[S-24581] the display gone: nothing is held any more");
        other = Back(display);
        await Drag("a drag first thing on a display that came back", there).ConfigureAwait(true);
        await Stands("a display gone while a widget was held there, and back").ConfigureAwait(true);
        await Drag("a drag here after it", a).ConfigureAwait(true);
        await Drag("a drag there after it", there).ConfigureAwait(true);

        // The same with a grip held.
        other.HoldGripForCheck(Card(there), ResizeHandle.BottomRight, 90, 60);
        stand.Remove(other);
        report.Expect(!host.HoldsWidgets, "[S-24581] the display gone with a grip held: nothing is held any more");
        other = Back(display);
        await Stands("a display back in edit mode").ConfigureAwait(true);
        report.Expect(Icons() == icons, $"[S-24950] a display gone twice and back: every icon on its view, where it was ({Icons()})");

        // Edit mode left there: the locked desktop's icons.
        host.SetEditMode(false);
        await Stands("edit mode left").ConfigureAwait(true);
        await Drag("an icon on the display that came back", thereIcon).ConfigureAwait(true);
        await Drag("an icon here", icon).ConfigureAwait(true);
        host.SetEditMode(true);
        await stand.ReadyAsync("edit mode").ConfigureAwait(true);
        host.SetEditMode(false);
        await Drag("an icon while edit mode still fades", icon2).ConfigureAwait(true);
        surface.HoldForCheck(Card(icon), 60, 0);
        Card(icon).GiveUpMove();
        await Drag("an icon right after a move given up", icon).ConfigureAwait(true);

        // Paused while held.
        host.SetEditMode(true);
        await stand.ReadyAsync("edit mode again").ConfigureAwait(true);
        surface.HoldForCheck(Card(a), 40, 40);
        host.SetEditMode(false);
        surface.Suspend("a check", PauseSign.None);
        report.Expect(!host.HoldsWidgets && !surface.DebugMoving, "[S-24581] paused: nothing is held any more");
        surface.Resume("a check");
        host.SetEditMode(true);
        await Stands("paused while a widget was held, and back").ConfigureAwait(true);
        await Drag("a drag after the pause", b).ConfigureAwait(true);

        // Its view switched away while it is held.
        surface.HoldForCheck(Card(a), 40, 40);
        host.Mutate(s => s.Views[0].RemoveAll(w => w.Id == a.Id), undo: null);
        report.Expect(!host.HoldsWidgets && !surface.DebugMoving, "[S-24581] the held widget gone: nothing is held any more");
        await Stands("the held widget gone").ConfigureAwait(true);
        await Drag("a drag after it", b).ConfigureAwait(true);
        await Stands("the end").ConfigureAwait(true);
    }

    /// <summary>How far the pixels at the middle of the eight corner bars round <paramref name="cell"/> (the surface's DIPs) are from the marks' ink, the worst bar's mean of a channel.</summary>
    internal static async Task<double> InkOffAsync(DesktopWindow surface, DipRect cell, bool selected)
    {
        var root = surface.DebugRoot;
        var bitmap = new RenderTargetBitmap();
        await bitmap.RenderAsync(root);
        var pixels = (await bitmap.GetPixelsAsync()).ToArray();
        var scale = bitmap.PixelWidth / root.ActualWidth;

        // The bar slid out over the surface's top edge makes the picture that much taller, and every place in it lower.
        var above = surface.BarAboveForCheck * scale;
        var ink = ((SolidColorBrush)(selected ? WidgetCard.SelectedInk() : WidgetCard.NeutralInk())).Color;
        var worst = 0.0;
        foreach (var marker in EditMarkers.For(cell.Width, cell.Height, root.XamlRoot.RasterizationScale).Where(m => WidgetCard.IsCorner(m.Handle)))
        {
            foreach (var bar in marker.Bars)
            {
                var x = (int)((cell.X + marker.Hit.X + bar.X + (bar.Width / 2)) * scale);
                var y = (int)(((cell.Y + marker.Hit.Y + bar.Y + (bar.Height / 2)) * scale) + above);
                if (x < 0 || y < 0 || x >= bitmap.PixelWidth || y >= bitmap.PixelHeight)
                {
                    continue;
                }

                var i = ((y * bitmap.PixelWidth) + x) * 4;
                worst = Math.Max(worst, (Math.Abs(pixels[i] - ink.B) + Math.Abs(pixels[i + 1] - ink.G) + Math.Abs(pixels[i + 2] - ink.R)) / 3.0);
            }
        }

        return worst;
    }
}
#endif
