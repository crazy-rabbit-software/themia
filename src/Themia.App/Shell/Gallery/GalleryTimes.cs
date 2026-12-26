#if DEBUG
using System.Diagnostics;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services.Devices;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-23864] Debug only: <c>Themia.exe --check gallery &lt;out.txt&gt; --times</c>. How long Add widget and Add icon take to open, on a
/// real host and surface off-screen: from the press to the first frame shown after it, to the frame everything in sight
/// stands in, to the last card, and the longest the UI thread was held; the first opening (which compiles and loads) and later ones, and a
/// change of tab. The icon gallery is measured over this PC's own drives, devices and networks too, whose lists take their time: only how
/// long is said of them.
/// </summary>
internal static class GalleryTimes
{
    private const string Scope = "gallery-times";
    private const string DisplayId = "gallery-times-display";

    private sealed record Timed(double Returned, double FirstFrame, double InSight, double All, double Held, int Cards);

    public static async Task<int> RunAsync(string outPath, (int Width, int Height) display)
    {
        var report = new CheckReport(Scope, outPath);
        StandInDesktop? desk = null;
        try
        {
            var state = AppState.CreateDefault();
            state.Views[0].RemoveAll(_ => true);
            state.ShowViewOn(DisplayId, state.Views[0].Id);
            desk = StandInDesktop.Create(Scope, state);
            desk.Host.Things = ThingFeeds.Host;
            var surface = desk.Add(StandInDesktop.Display(DisplayId, StandInDesktop.OffScreen(display.Width, display.Height)));
            desk.UseCheckButton(static () => false);
            desk.Show();
            await desk.ReadyAsync("the surface").ConfigureAwait(true);
            desk.Host.SetEditMode(true);
            await desk.ReadyAsync("edit mode").ConfigureAwait(true);

            async Task<List<Timed>> Several(string what, Action open, Action? close, int times = 4)
            {
                List<Timed> all = [];
                for (var i = 0; i < times; i++)
                {
                    var timed = await OpenAsync(surface, open).ConfigureAwait(true);
                    report.Say($"{what,-14} {(i == 0 ? "first" : "again"),-6} returned {timed.Returned,6:0} ms  first frame {timed.FirstFrame,6:0} ms  all in sight {timed.InSight,6:0} ms  every card {timed.All,6:0} ms  UI held {timed.Held,6:0} ms  ({timed.Cards} cards)");
                    all.Add(timed);
                    close?.Invoke();

                    // a timing, not a wait: the user looks before the next opening.
                    await Task.Delay(400).ConfigureAwait(true);
                }

                return all;
            }

            var widgets = await Several("add widget", surface.OpenWidgetGallery, Close).ConfigureAwait(true);
            var icons = await Several("add icon", () => surface.OpenIconGallery(), Close).ConfigureAwait(true);
            surface.OpenWidgetGallery();
            await Task.Delay(400).ConfigureAwait(true);
            foreach (var category in surface.DebugGallery!.Categories)
            {
                _ = await Several($"tab {category.Id}", () => surface.DebugGallery!.ShowCategory(category.Id), null, times: 1).ConfigureAwait(true);
            }

            double Private()
            {
                using var me = Process.GetCurrentProcess();
                return me.PrivateMemorySize64 / 1048576.0;
            }

            // [S-23865] Closed it is out of the layout and draws nothing; let go, nothing of it stays.
            var gallery = new WeakReference(surface.DebugGallery);
            var card = new WeakReference(surface.DebugGallery!.CardOf(surface.DebugGallery.Screen.Widgets[0].Id));
            var (kept, open) = (surface.DebugGallery.KeptCards, Private());
            Close();
            await Task.Delay(400).ConfigureAwait(true);
            var frames = 0;
            void OnRendered(object? sender, RenderedEventArgs args) => frames++;
            CompositionTarget.Rendered += OnRendered;
            await Task.Delay(1500).ConfigureAwait(true);
            CompositionTarget.Rendered -= OnRendered;
            surface.OpenWidgetGallery();
            report.Expect(ReferenceEquals(surface.DebugGallery, gallery.Target) && surface.DebugGallery!.Category == surface.DebugGallery.Categories[0]
                && surface.DebugGallery is { Searching: false, Scrolled: 0, Picked.Count: 0 }, "[S-23865] opened again it is the same window on its first tab, nothing picked, nothing searched");
            Close();
            var closed = Private();
            surface.DropRestingGalleriesForCheck();
            for (var i = 0; i < 20 && (gallery.IsAlive || card.IsAlive); i++)
            {
                await Task.Delay(100).ConfigureAwait(true);
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            report.Say($"private memory: {open:0} MB open with every tab shown once and {kept} cards kept, {closed:0} MB closed, {Private():0} MB let go; {frames} frames in 1.5 s while closed");
            report.Expect(kept <= WidgetGalleryView.MostKept, $"[S-23865] at most {WidgetGalleryView.MostKept} cards are kept of tabs not shown ({kept})");
            report.Expect(frames <= 3, $"[S-23865] a closed gallery draws nothing ({frames} frames)");
            report.Expect(surface.RestingGalleriesForCheck == 0 && !gallery.IsAlive && !card.IsAlive, $"[S-23865] let go, nothing of it stays (the window {(gallery.IsAlive ? "alive" : "gone")}, a card {(card.IsAlive ? "alive" : "gone")})");
            report.Expect(widgets.TrueForAll(t => t.Cards > 0) && icons.TrueForAll(t => t.Cards > 0), "both galleries show what they offer");
            report.Expect(widgets[0].FirstFrame < widgets[0].InSight, "[S-23864] the window is shown before the last of what is in sight is built");
            report.Expect(widgets.Skip(1).All(t => t.InSight < widgets[0].InSight / 2), "[S-23865] a later opening shows what was built");

            void Close() => surface.CloseWidgetGalleryForCheck();
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            desk?.Dispose();
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    private static async Task<Timed> OpenAsync(DesktopWindow surface, Action open)
    {
        double first = 0, sight = 0, all = 0, held = 0;
        var from = Stopwatch.GetTimestamp();
        var last = from;
        double Ms() => Stopwatch.GetElapsedTime(from).TotalMilliseconds;
        void OnRendered(object? sender, RenderedEventArgs args)
        {
            first = first > 0 ? first : Ms();
            var (seen, every) = Missing(surface.DebugGallery);
            sight = sight > 0 || seen > 0 ? sight : Ms();
            all = all > 0 || every > 0 ? all : Ms();
        }

        // Every frame asks for the next, so each is seen: a frame that comes late is the UI thread held.
        void OnRendering(object? sender, object args)
        {
            held = Math.Max(held, Stopwatch.GetElapsedTime(last).TotalMilliseconds);
            last = Stopwatch.GetTimestamp();
        }

        CompositionTarget.Rendering += OnRendering;
        await Task.Delay(100).ConfigureAwait(true);
        CompositionTarget.Rendered += OnRendered;
        held = first = sight = all = 0;
        from = last = Stopwatch.GetTimestamp();
        open();
        var returned = Ms();
        var end = 0.0;
        while (end <= 0 || Ms() < end)
        {
            await Task.Delay(1).ConfigureAwait(true);

            // What the last card's samples and fade still ask for is part of it.
            end = end <= 0 && all > 0 ? Ms() + 250 : end;
            if (Ms() > 30_000)
            {
                throw new TimeoutException("the gallery did not finish");
            }
        }

        CompositionTarget.Rendering -= OnRendering;
        CompositionTarget.Rendered -= OnRendered;
        return new Timed(returned, first, sight, all, held, surface.DebugGallery?.IconPage?.DrawnForCheck ?? surface.DebugGallery?.Screen.Widgets.Count ?? 0);
    }

    /// <summary>How many of the gallery's widgets have no card yet: of those in sight, and of all.</summary>
    private static (int Sight, int All) Missing(WidgetGalleryView? gallery)
    {
        if (gallery?.Frame is not { } frame)
        {
            return (1, 1);
        }

        if (gallery.ForIcons)
        {
            var left = gallery.IconPage is { KeysForCheck.Count: > 0 } page ? page.KeysForCheck.Count - page.DrawnForCheck : 1;
            return (left, left);
        }

        var missing = gallery.Screen.Widgets.Where(w => gallery.CardOf(w.Id) is null).ToList();
        var foot = (frame.Well.Y + frame.Well.Height) / Math.Max(1, gallery.Height);
        return (missing.Count(w => w.Rect.Y < foot), missing.Count);
    }
}
#endif
