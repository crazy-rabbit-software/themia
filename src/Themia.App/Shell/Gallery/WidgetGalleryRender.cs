#if DEBUG
using Microsoft.UI.Xaml;
using Themia.App.Services;
using Themia.App.Services.Files;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Windows.Foundation;
using G = Themia.Sdk.Kit.ShellMetrics.WidgetGallery;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-14917] [S-16564] Debug only: the widget gallery through the app's own wiring, a real <see cref="AppHost"/> over a
/// detached store and a real <see cref="DesktopWindow"/> on a stand-in display (1920 × 1080 pixels unless sized, its taskbar
/// 48 at the foot), off-screen, in edit mode with the gallery opened from the bar's path.
/// <c>Themia.exe --render gallery &lt;outDir&gt; [--theme light|dark] [--category Id]</c> draws every category's bento (or the
/// one's; one taller than the well again at its foot), two searches, a widget clicked (picked, nothing else), the icon
/// gallery (-icons, -icons-picked, -icons-search, -icons-not-on, both tabs in the other icon layouts, one carried off), several picked and a drag under way (<c>gallery-&lt;theme&gt;-…png</c>); each of <c>--displays WxH,..</c> after it
/// (small monitors, [S-16561]) its Time, System and Quick settings tabs and a search.
/// <c>--wallpaper &lt;picture&gt;</c> stands the display over that wallpaper ([S-16563]).
/// <c>Themia.exe --check gallery &lt;out.txt&gt;</c> checks the window under the bar and its beak, the head (tabs, hint, search
/// always open), every bento's columns (no hole, how even their feet) and titles, a search (its first finds, a keystroke's
/// time), a click (it picks and does nothing else), the keys, Quick settings' sections, no ready-made group, the icon
/// gallery, and drives the drag as its pointer does: one widget and then three picked, dragged and dropped, a drag given up and a
/// toggle's style dragged; on each of <c>--displays</c> the window, head and bentos again; PASS or FAIL.
/// </summary>
internal static partial class WidgetGalleryRender
{
    private const string DisplayId = "gallery-render-display";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Render,
        "gallery",
        "<outDir> [--theme light|dark] [--category Id] [--edit] [--width w --height h] [--displays WxH,..] [--wallpaper <picture>] [--raster 100]",
        """
        the widget gallery through a real host and surface in edit mode: every tab (or --category's), searches, a widget
        clicked, the icon gallery, several picked, a drag under way (gallery-<theme>-<w>x<h>-*.png) [S-14917] [S-16410]
        [S-16722] [S-16727]; --width/--height the stand-in display's pixels (1920 × 1080), --displays more displays after it
        (their Time, System and Quick settings tabs, a search) [S-16561], --wallpaper its wallpaper [S-16563], --raster 100 at 100 %;
        --edit: the owner's editor on --category's tab (Time), then a widget picked in it (-edit, -edit-picked) [S-16745], its
        second widget of the first column dragged up mid-move (-edit-drag) and let go touching the first, the tab then shown
        with that group picked (-group) [S-17221] [S-17223]
        """,
        run => DrawAsync(run, run.PathArg(0), run.App.RequestedTheme != ApplicationTheme.Light, Category(run), Displays(run)));

    public static RenderCommand Check { get; } = new(
        RenderVerb.Check,
        "gallery",
        "<out.txt> [--width w --height h] [--displays WxH,..] [--wallpaper <picture>] [--raster 100] [--times]",
        """
        the widget gallery under Add widget (its beak), its head (tabs, hint, search), its column bentos (no hole, even feet,
        titles), a search (its first finds, a keystroke's time), a click (picks, nothing else), the keys, Quick settings'
        sections, no group, the icon gallery, and its drag driven as its pointer does: one widget and three dragged (no jump,
        whole cells) and dropped (selected, their settings page open, the gallery closed), a drag given up, a toggle's style
        dragged; --displays the window and bentos on more displays; PASS or FAIL [S-14917] [S-16410] [S-16564] [S-16720]..
        --times: instead, how long both galleries and each tab take to open: first frame, all in sight, every card, UI held [S-23864]
        """,
        run => run.Has("--times") ? GalleryTimes.RunAsync(run.PathArg(0), Displays(run)[0]) : CheckAsync(run, run.PathArg(0), Displays(run)));

    /// <summary>--category's screens only, or every one (a name it does not know is said and ignored).</summary>
    private static AddFolderId? Category(RenderRun run)
    {
        if (run.Option("--category") is not { } name)
        {
            return null;
        }

        if (Enum.TryParse<AddFolderId>(name, ignoreCase: true, out var id) && Enum.IsDefined(id))
        {
            return id;
        }

        Console.WriteLine($"gallery: no category '{name}' (has: {string.Join(", ", Enum.GetNames<AddFolderId>())})");
        return null;
    }

    /// <summary>The stand-in displays' pixels: 1920 × 1080 unless --width/--height, then each of --displays.</summary>
    private static List<(int Width, int Height)> Displays(RenderRun run)
    {
        List<(int Width, int Height)> displays = [(Pixels(run.Option("--width")) ?? 1920, Pixels(run.Option("--height")) ?? 1080)];
        foreach (var size in (run.Option("--displays") ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = size.Split('x', 'X');
            if (parts.Length == 2 && Pixels(parts[0]) is { } w && Pixels(parts[1]) is { } h)
            {
                displays.Add((w, h));
            }
            else
            {
                throw run.Usage($"--displays takes WxH,.. of 640 or more each, not '{size}'");
            }
        }

        return displays;
    }

    /// <summary>The gallery's and the surface's log lines, and every warning, said on stdout with the render's.</summary>
    private static void Listen() => Log.AddSink(static record =>
    {
        if (record.Level >= LogLevel.Warn || record.Scope is "widget-gallery" or "surface")
        {
            Console.WriteLine($"gallery: {record.Level} {record.Scope}: {record.Message} {record.Detail}");
        }
    });

    private static int? Pixels(string? value)
        => int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var pixels) && pixels >= 640 ? pixels : null;

    /// <summary>[S-16563] --wallpaper: the stand-in displays' wallpaper, until disposed; null without one.</summary>
    private static IDisposable? Wallpaper(RenderRun run, (int Width, int Height) display)
        => run.Option("--wallpaper") is { } picture ? RenderWallpaper.Use(picture, new ScreenMetrics(display.Width, display.Height)) : null;

    /// <summary>
    /// The stand-in display (at the display's scale or 100 %, --raster 100), its host and surface in edit mode, the
    /// gallery open.
    /// </summary>
    private static async Task<(StandInDesktop Desk, DesktopWindow Surface, WidgetGalleryView Gallery)> StandAsync(RenderRun run, bool dark, string tag, (int Width, int Height) display)
    {
        var state = AppState.CreateDefault();
        var view = state.Views[0];
        view.RemoveAll(_ => true);
        state.Design.Theme = dark ? AppTheme.Dark : AppTheme.Light;
        DesignApplier.Apply(state.Design);
        state.ShowViewOn(DisplayId, view.Id);

        var desk = StandInDesktop.Create(tag, state);
        var surface = RenderRaster.Made(run, () => desk.Add(StandInDesktop.Display(DisplayId, StandInDesktop.OffScreen(display.Width, display.Height))));
        desk.UseCheckButton(static () => false);
        desk.Show();

        // The surface laid out and its intro ended, edit mode drawn, the gallery open with its cards drawn: each settled.
        await desk.ReadyAsync($"{tag}: the surface").ConfigureAwait(true);
        desk.Host.SetEditMode(true);
        await desk.ReadyAsync($"{tag}: edit mode").ConfigureAwait(true);
        surface.OpenWidgetGallery();
        var gallery = surface.DebugGallery ?? throw new InvalidOperationException("the gallery did not open");
        await desk.ReadyAsync($"{tag}: the gallery open").ConfigureAwait(true);
        return (desk, surface, gallery);
    }

    private static async Task<int> DrawAsync(RenderRun run, string outDir, bool dark, AddFolderId? category, List<(int Width, int Height)> displays)
    {
        Listen();
        Directory.CreateDirectory(outDir);
        for (var d = 0; d < displays.Count; d++)
        {
            await DrawOneAsync(run, outDir, dark, category, displays[d], brief: d > 0).ConfigureAwait(true);
        }

        return RenderCommandLine.Passed;
    }

    /// <summary>One display's pictures: all of them, or (<paramref name="brief"/>, a small display) three tabs and a search.</summary>
    private static async Task DrawOneAsync(RenderRun run, string outDir, bool dark, AddFolderId? category, (int Width, int Height) display, bool brief)
    {
        StandInDesktop? desk = null;
        var theme = dark ? "dark" : "light";
        using var wallpaper = Wallpaper(run, display);
        try
        {
            (desk, var surface, var gallery) = await StandAsync(run, dark, "gallery-render", display).ConfigureAwait(true);
            StandInDesktop stand = desk;
            var host = desk.Host;
            var size = $"{surface.Metrics.Width:0}x{surface.Metrics.Height:0}";
            async Task Shot(string name)
            {
                var file = $"gallery-{theme}-{size}-{name}.png";
                await stand.ReadyAsync(file).ConfigureAwait(true);
                await RenderHarness.SaveAsync(surface.DebugRoot, Path.Combine(outDir, file), "gallery").ConfigureAwait(true);
            }

            // [S-16745] --edit: the editor on the tab, then a widget picked (its grip and x); nothing else.
            if (run.Has("--edit"))
            {
                gallery.ShowCategory(category ?? AddFolderId.Time);
                gallery.FinishBuild();
                gallery.ToggleEditing();
                await Shot("edit").ConfigureAwait(true);
                gallery.ClickForCheck(gallery.Screen.Widgets[0].Id);
                await Shot("edit-picked").ConfigureAwait(true);

                // [S-17221] The first column's second widget dragged up, mid-move: the local grid where it lands; let go there,
                // touching the first, [S-17223] the two a group: one title, picked as one.
                if (Touching(gallery) is { } pair)
                {
                    gallery.EditDragForCheck(pair.Lower, 0, pair.Rows);
                    await Shot("edit-drag").ConfigureAwait(true);
                    gallery.EditDropForCheck();
                    gallery.ToggleEditing();
                    var lower = gallery.Screen.Widgets.First(w => gallery.PieceOf(w.Id).Count > 1);
                    gallery.Pick([lower.Id]);
                    await Shot("group").ConfigureAwait(true);
                }

                return;
            }

            // Every category's bento from its top; one taller than the well again at its foot. A small display: three.
            AddFolderId[] few = [AddFolderId.Time, AddFolderId.System, AddFolderId.QuickSettings];
            for (var i = 0; i < gallery.Categories.Count; i++)
            {
                var shown = gallery.Categories[i];
                if ((category is { } only && shown.Id != only) || (brief && !few.Contains(shown.Id)))
                {
                    continue;
                }

                gallery.Show(i);
                gallery.FinishBuild();
                await Shot($"{i:00}-{shown.Id}").ConfigureAwait(true);

                // [S-16725] A category in sections: each later section from its heading.
                if (shown.Sections is not null && !brief)
                {
                    var headings = gallery.Sheet!.Headings;
                    for (var h = 1; h < headings.Count; h++)
                    {
                        gallery.ScrollTo(headings[h].Box.Y);
                        await Shot($"{i:00}-{shown.Id}-section{h}").ConfigureAwait(true);
                    }

                    gallery.ScrollTo(0);
                }
                if (gallery.MostScroll > 0 && !brief)
                {
                    gallery.ScrollTo(gallery.MostScroll);
                    await Shot($"{i:00}-{shown.Id}-end").ConfigureAwait(true);
                }

                // [S-17161] A tab wider than the well, scrolled across to its last column.
                if (gallery.MostScrollAcross > 0)
                {
                    gallery.ScrollTo(0);
                    gallery.ScrollAcross(gallery.MostScrollAcross);
                    await Shot($"{i:00}-{shown.Id}-across").ConfigureAwait(true);
                    gallery.ScrollAcross(0);
                }
            }

            // [S-23470] The same tabs transparent.
            var groundBefore = WidgetGalleryView.Ground;
            gallery.ShowOn(WidgetGround.Transparent);
            gallery.FinishBuild();
            for (var i = 0; i < gallery.Categories.Count; i++)
            {
                var shown = gallery.Categories[i];
                if ((category is null || shown.Id == category) && (!brief || few.Contains(shown.Id)))
                {
                    gallery.Show(i);
                    gallery.FinishBuild();
                    await Shot($"{i:00}-{shown.Id}-transparent").ConfigureAwait(true);
                }
            }

            gallery.ShowOn(groundBefore);
            gallery.FinishBuild();

            // [S-16402] [S-16557] A search: its first finds as a bento, no tab chosen.
            foreach (var query in brief ? new[] { "weather" } : new[] { "weather", "clock", "e" })
            {
                gallery.Search(query);
                gallery.FinishBuild();
                await Shot($"search-{query}").ConfigureAwait(true);
            }

            gallery.Search(string.Empty);
            gallery.FinishBuild();

            if (brief)
            {
                return;
            }

            // [S-24140] A widget clicked: the gallery steps aside, its ghost follows the pointer, the hint says a click places it.
            gallery.ShowCategory(category ?? AddFolderId.Time);
            gallery.FinishBuild();
            var clickedAt = gallery.ClickForCheck(gallery.Screen.Widgets[0].Id);
            await stand.ReadyAsync("a widget clicked").ConfigureAwait(true);
            _ = surface.MovePlacementForCheck(new Point(clickedAt.X + 300, clickedAt.Y + 200));
            await Shot("click").ConfigureAwait(true);
            host.CancelPlacement();
            await stand.ReadyAsync("the click given up").ConfigureAwait(true);

            // [S-23460] The icon gallery under Add icon: one drive on the view already, two icons picked, a search; [S-24145] six files not on the view.
            HostDesktopItems.Instance.AdoptForCheck([.. new[] { "Budget.xlsx", "Holiday plan.docx", "Readme.txt", "Invoice.pdf", "Garden.jpg", "Song.mp3" }
                .Select(name => new DesktopItem(@"C:\Users\Public\Desktop\" + name, name, DesktopItemKind.File))]);
            surface.OpenIconGallery();
            await stand.ReadyAsync("the icon gallery").ConfigureAwait(true);
            _ = surface.DebugIconPlace([surface.DebugGallery!.IconPage!.KeysOf(IconGroup.Drives)[1]], 0.03, 0.06);
            await Shot("icons").ConfigureAwait(true);
            surface.DebugGallery!.IconPage!.DebugSelect([.. surface.DebugGallery.IconPage.KeysOf(IconGroup.Devices).Take(2)]);
            await Shot("icons-picked").ConfigureAwait(true);
            surface.DebugGallery.Search("wi-fi");
            await Shot("icons-search").ConfigureAwait(true);
            surface.DebugGallery.Search(string.Empty);

            // [S-24040] In the other icon layouts; [S-24043] in icon only the name of the icon the keyboard is on.
            var layoutBefore = surface.DebugGallery!.IconLayout;
            foreach (var layout in new[] { DesktopIconLayout.Beside, DesktopIconLayout.IconOnly })
            {
                var named = layout.ToString().ToLowerInvariant();
                surface.DebugGallery!.ShowIconsIn(layout);
                await stand.ReadyAsync("the icons " + named).ConfigureAwait(true);
                surface.DebugGallery.IconPage!.DebugSelect([surface.DebugGallery.IconPage.KeysOf(IconGroup.Devices)[1]]);
                _ = surface.DebugGallery.IconPage.DebugKey(WidgetKey.Right);
                await Shot("icons-" + named).ConfigureAwait(true);
            }

            // [S-24041] Carried from there an icon is as it lands: in the desktop's layout.
            surface.DebugIconDrag([surface.DebugGallery!.IconPage!.KeysOf(IconGroup.Drives)[0]]);
            surface.ShowGhosts(stand.Host.Placing?.Outlines(0.5, 0.5, surface.Metrics, surface.SizesNow) ?? []);
            await Shot("icons-icononly-carried").ConfigureAwait(true);
            stand.Host.CancelPlacement();
            surface.DebugGallery!.ShowIconsIn(layoutBefore);
            surface.OpenWidgetGallery();
            gallery = surface.DebugGallery!;
            gallery.FinishBuild();
            await stand.ReadyAsync("the widget gallery again").ConfigureAwait(true);

            // Several picked: the frame round them.
            gallery.ShowCategory(category ?? AddFolderId.Time);
            gallery.FinishBuild();
            gallery.Pick([.. gallery.Screen.Widgets.Take(3).Select(w => w.Id)]);
            await Shot("select-several").ConfigureAwait(true);

            gallery.ShowCategory(category ?? AddFolderId.Time);
            gallery.FinishBuild();
            gallery.Pick([gallery.Screen.Widgets[0].Id]);

            // A drag under way: the gallery stepped aside, the picked cards on the ghost, thirty cells on.
            var metrics = surface.Metrics;
            var held = Centre(gallery.Screen.Widgets[0].Rect, metrics);
            surface.BeginGalleryDragForCheck(gallery.Screen, gallery.Picked, held);
            var (cols, rows) = GridGeometry.GridDims(metrics);
            surface.MovePlacementForCheck(new Point(held.X + (30 * metrics.Width / cols), held.Y + (12 * metrics.Height / rows)));
            await Shot("drag").ConfigureAwait(true);
            host.CancelPlacement();
        }
        finally
        {
            desk?.Dispose();
        }
    }

    /// <summary>
    /// [S-17221] The first column's first section's second widget (by its card's top) and the rows it moves up to touch the one
    /// over it (its card's top on that one's foot), in the tab shown; null where the column has no two.
    /// </summary>
    private static (string Lower, int Rows)? Touching(WidgetGalleryView gallery)
    {
        var sheet = gallery.Sheet!;
        var tiles = Enumerable.Range(0, sheet.Tiles.Count).Where(t => sheet.Tiles[t].Slot is { Column: 0, Section: 0 }).OrderBy(t => sheet.CardOf(sheet.Tiles[t]).Y).ToList();
        if (tiles.Count < 2)
        {
            return null;
        }

        var (upper, lower) = (sheet.CardOf(sheet.Tiles[tiles[0]]), sheet.CardOf(sheet.Tiles[tiles[1]]));
        var id = gallery.Screen.Widgets.FirstOrDefault(w => gallery.SheetTileOf(w.Id) == tiles[1])?.Id;
        return id is null ? null : (id, upper.Bottom - lower.Y);
    }

    private static Point Centre(FracRect rect, ScreenMetrics metrics)
        => new((rect.X + (rect.W / 2)) * metrics.Width, (rect.Y + (rect.H * 0.4)) * metrics.Height);

    private static Point Corner(UIElement card) => new(Microsoft.UI.Xaml.Controls.Canvas.GetLeft(card), Microsoft.UI.Xaml.Controls.Canvas.GetTop(card));

    private static async Task<int> CheckAsync(RenderRun run, string outPath, List<(int Width, int Height)> displays)
    {
        Listen();
        var report = new CheckReport("gallery-check", outPath);
        for (var d = 0; d < displays.Count; d++)
        {
            await CheckOneAsync(run, report, outPath, displays[d], brief: d > 0).ConfigureAwait(true);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>One display's checks: all of them, or (<paramref name="brief"/>, a small display) its window, head and bentos.</summary>
    private static async Task CheckOneAsync(RenderRun run, CheckReport report, string outPath, (int Width, int Height) display, bool brief)
    {
        void Say(string line) => report.Say(line);
        void Expect(bool ok, string what) => report.Expect(ok, what);
        StandInDesktop? desk = null;
        using var wallpaper = Wallpaper(run, display);

        static bool Same(FracRect a, FracRect b) => Lattice.Same(a, b);

        try
        {
            (desk, var surface, var gallery) = await StandAsync(run, dark: true, "gallery-check", display).ConfigureAwait(true);
            StandInDesktop stand = desk;
            var host = desk.Host;
            var metrics = surface.Metrics;
            var (cols, rows) = GridGeometry.GridDims(metrics);
            var work = metrics.Allowed;
            var at = $"{metrics.Width:0}x{metrics.Height:0}";
            Say($"gallery-check: {gallery.Categories.Count} categories over {at} DIPs at {(surface.DebugRoot.XamlRoot?.RasterizationScale ?? 1) * 100:0} %, grid {cols}x{rows}, view {gallery.Frame!.View.W} cells wide");
            Say("     pieces per category: " + string.Join(", ", gallery.Categories.Select(c => $"{c.Id} {c.Pieces.Count} ({c.Pieces.Count(p => p.Group is not null)} groups)")));

            // [S-16400] Flush under the bar, as the add page hangs; [S-16558] its beak pointing at the gallery's button.
            var window = gallery.Frame!.Window;
            var area = surface.WorkAreaForCheck;
            Expect(Math.Abs(window.Y - (surface.BarBottomForCheck + ShellMetrics.Flyout.Gap)) < 0.5,
                $"{at}: the gallery hangs flush under the edit bar (its top {window.Y:0.#}, the bar's foot {surface.BarBottomForCheck:0.#} + {ShellMetrics.Flyout.Gap:0})");
            Expect(window.X >= area.X && window.Y >= area.Y && window.X + window.Width <= area.X + area.Width + 1e-6 && window.Y + window.Height <= area.Y + area.Height + 1e-6
                && window.Width < area.Width && window.Height < area.Height,
                $"{at}: the gallery is a window inside the work area ({window.Width:0}x{window.Height:0} of {area.Width:0}x{area.Height:0}), not all of it");
            if (surface.GalleryButtonForCheck is { } button)
            {
                var middle = button.X + (button.Width / 2);
                Expect(Math.Abs(gallery.Tip - middle) < 1 || (middle < window.X + ShellMetrics.OverlayRadius + ShellMetrics.Flyout.BeakWidth) || (middle > window.X + window.Width - ShellMetrics.OverlayRadius - ShellMetrics.Flyout.BeakWidth),
                    $"{at}: [S-16558] the window's beak points at the gallery's button (its tip {gallery.Tip:0.#}, the button's middle {middle:0.#})");
            }
            else
            {
                Report(false, $"{at}: [S-16558] the gallery's button is laid out on the bar");
            }

            // [S-16559] [S-16560] [S-16557] [S-16561] The head: the tabs, the hint and the search box always open, all inside the window, none over another.
            var head = gallery.Frame!.Head;
            var (search, hint, tabs) = (gallery.SearchBoxShown, gallery.HintBox, gallery.TabsShown);
            Say($"     head {head.Width:0}x{head.Height:0} at {head.Y - window.Y:0} under the window's top, the well {gallery.Frame!.Well.Y - (head.Y + head.Height):0} under it; tabs {tabs?.Width:0}, hint {hint?.Width:0}, search {search?.Width:0} wide");
            Expect(Math.Abs(head.Height - ShellMetrics.Page.Tabs) < 0.5 && Math.Abs(head.Y - window.Y - G.HeadInset) < 0.5,
                $"{at}: [S-16559] the tabs' line is a tab tall, {G.HeadInset:0} under the window's top and {G.HeadGap:0} over the well");
            bool Inside(DipRect? box) => box is { } b && b.X >= window.X - 0.5 && b.X + b.Width <= window.X + window.Width + 0.5 && b.Y >= window.Y - 0.5 && b.Y + b.Height <= window.Y + window.Height + 0.5;
            Expect(Inside(search) && search!.Value.Width >= 120, $"{at}: [S-16557] the search box is open at the line's end, inside the window");
            Say($"     the hint: {gallery.HintShown}; every tab in sight: {gallery.AllTabsShown}");
            Expect(gallery.HintShown == GalleryHint.None ? hint is null : Inside(hint) && hint!.Value.X + hint.Value.Width <= search!.Value.X + 0.5,
                $"{at}: [S-16560] the hint ({gallery.HintShown}) stands before the search box, inside the window, or is not shown");
            Expect(Inside(tabs) && (hint is not { } shownHint || tabs!.Value.X + tabs.Value.Width <= shownHint.X + 0.5), $"{at}: [S-16561] the tabs keep to their room, clear of the hint");
            Expect(gallery.AllTabsShown || gallery.HintShown == GalleryHint.None, $"{at}: [S-16566] the hint never takes the tabs' room: shown only while every tab is in sight");
            if (metrics.Width >= 1920 - 0.5)
            {
                // The Debug build's Edit button takes some of the line: judged without them, as users have it.
                Expect(gallery.TabsFitAsShipped, $"{at}: [S-16566] every tab in sight on a full-size display");
            }
            if (run.Has("--wallpaper"))
            {
                Expect(gallery.WallpaperShown, $"{at}: [S-16563] the well shows the desktop's own wallpaper");
            }

            // [S-16550]..[S-16553] Every category, at its top and scrolled to its foot: whole cells of the display's grid, inside
            // the view, no two cards sharing a cell, every card where its widget is; its columns: no hole, how even the feet.
            var offered = AddPage.Of([.. ModuleCatalog.Widgets.Select(d => d.Id)], ReadyMadeGroups.Offered());
            var parts = offered.Rail.SelectMany(r => offered.Sections(r.Id)).Where(s => s.Kind == AddSectionKind.Family && !WidgetGallery.InQuickSettings.Contains(s.Family!.Id))
                .SelectMany(s => s.Tiles.OfType<AddWidgetTile>()).Select(t => t.Kind).ToHashSet();
            var tidy = true;
            var whole = true;
            var reached = true;
            var columns = new List<string>();
            var holed = 0;
            var titled = true;
            var curated = new List<string>();
            var kept = true;
            var across = new List<string>();
            var acrossKept = true;
            string? untidy = null;
            var sampled = new List<string>();
            for (var i = 0; i < gallery.Categories.Count; i++)
            {
                gallery.Show(i);
                gallery.FinishBuild();
                if (gallery.Categories[i].Id == AddFolderId.Weather)
                {
                    // [S-23981] A sample stands from the first frame on: the card's first box never drops it for a feed that has nothing.
                    await stand.ReadyAsync("gallery check: the Weather tab's samples").ConfigureAwait(true);
                    sampled.AddRange(gallery.Screen.Widgets.Where(w => parts.Contains(w.Kind)
                        && !(gallery.CardOf(w.Id)?.View is DependencyObject face && ListDrawCheck.All<Microsoft.UI.Xaml.Controls.TextBlock>(face).Any(t => t.Text.Any(char.IsAsciiDigit) || t.Inlines.OfType<Microsoft.UI.Xaml.Documents.Run>().Any(r => r.Text.Any(char.IsAsciiDigit))))).Select(w => w.Kind.Value));
                }

                var view = gallery.Frame!.View;
                var sheet = gallery.Sheet!;
                // [S-16743] A curated tab is judged by its own rules (every widget in its column, from its layout); the
                // automatic bento by the column bento's (no hole).
                var h = gallery.ShowsCurated || gallery.Categories[i].Sections is not null ? 0 : WidgetGallery.Holes(sheet);
                if (gallery.ShowsCurated)
                {
                    curated.Add(gallery.Categories[i].Id.ToString());
                    kept &= sheet.Tiles.Count > 0 && sheet.Tiles.All(t => t.Slot is { } slot && sheet.Columns[slot.Column].Holds(t.Box));
                }

                // [S-16721] A title over every card where the tab has them (no shipped one, [S-23983]: its sections' headings alone, where it has any), each over its own
                // card's top; [S-17223] a group of touching cards stands under one title across it.
                titled &= sheet.Title > 0
                    ? gallery.Labels.Count == sheet.Tiles.Count(t => t.Group is null) + sheet.Groups.Count + sheet.Headings.Count
                    : sheet.Title == 0 && gallery.Labels.Count == sheet.Headings.Count;
                columns.Add($"{gallery.Categories[i].Id} {sheet.Columns.Count} ({string.Join("+", sheet.Columns.Select(c => c.W))}) ragged {WidgetGallery.Ragged(sheet)}");
                holed += h;
                foreach (var scrolled in new[] { 0, gallery.MostScroll })
                {
                    gallery.ScrollTo(scrolled);
                    tidy &= Tidy(gallery.Screen.Widgets.Select(w => w.Rect).ToList(), view, gallery.ScrolledAcross, sheet.Cols);
                    var drawn = gallery.Screen.Widgets.All(w => gallery.CardOf(w.Id) is { } card && Same(card.LiveRect, w.Rect));
                    if (!drawn && untidy is null && gallery.Screen.Widgets.FirstOrDefault(w => gallery.CardOf(w.Id) is not { } card || !Same(card.LiveRect, w.Rect)) is { } off)
                    {
                        untidy = $"{gallery.Categories[i].Id}: {off.Kind} drawn off its rect";
                    }

                    tidy &= drawn;
                    if (scrolled == gallery.MostScroll && gallery.Screen.Widgets.Count > 0)
                    {
                        reached &= gallery.Screen.Widgets.Max(w => w.Rect.Bottom) * rows <= view.Bottom + 1e-6;
                    }
                }

                // [S-17161] A curated tab wider than the view scrolls across by whole cells, its columns as wide as ever, until
                // its last column's right edge is the view's.
                if (gallery.MostScrollAcross > 0)
                {
                    across.Add(gallery.Categories[i].Id.ToString());
                    gallery.ScrollTo(0);
                    var left = gallery.Screen.Widgets.Count > 0 ? gallery.Screen.Widgets[0].Rect : default;
                    gallery.ScrollAcross(gallery.MostScrollAcross);
                    acrossKept &= gallery.ScrolledAcross == sheet.Cols - view.W && gallery.Screen.Widgets.Count > 0
                        && Math.Abs(((left.X - gallery.Screen.Widgets[0].Rect.X) * cols) - gallery.ScrolledAcross) < 1e-6
                        && gallery.Screen.Widgets.Max(w => w.Rect.Right) * cols <= view.Right + 1e-6
                        && Tidy(gallery.Screen.Widgets.Select(w => w.Rect).ToList(), view, gallery.ScrolledAcross, sheet.Cols);
                    gallery.ScrollAcross(0);
                }

                // At its top its first card stands on the view's first row under its title ([S-16721]) or its section's heading.
                gallery.ScrollTo(0);
                var top = sheet.Tiles.Count == 0 ? 0 : sheet.Tiles.Min(t => sheet.CardOf(t).Y);
                reached &= gallery.Screen.Widgets.Count == 0 || Math.Abs((gallery.Screen.Widgets.Min(w => w.Rect.Y) * rows) - (view.Y + top)) < 1e-6;
                whole &= gallery.Categories[i].Pieces.All(p => p.Group is not null || (p.Kind is { } kind && !parts.Contains(kind)));
            }

            // Inside the view across, or, a sheet wider than it ([S-17161]), inside the sheet as it stands scrolled.
            bool Tidy(List<FracRect> rects, CellBox view, int scrolled = 0, int sheetCols = 0)
            {
                bool Whole(double v, int n) => Math.Abs((v * n) - Math.Round(v * n)) < 1e-6;
                var wide = sheetCols > view.W;
                var (from, to) = wide ? (view.X - scrolled, view.X - scrolled + sheetCols) : (view.X, view.Right);
                bool Fine(FracRect r) => Whole(r.X, cols) && Whole(r.Y, rows) && Whole(r.W, cols) && Whole(r.H, rows)
                    && r.X * cols >= from - 1e-6 && r.Right * cols <= to + 1e-6 && (wide || (r.X >= work.X && r.Right <= work.Right));
                var ok = rects.TrueForAll(Fine);
                if (!ok && untidy is null && rects.Find(r => !Fine(r)) is var bad)
                {
                    untidy = $"a card at {bad.X * cols:0.##},{bad.Y * rows:0.##} {bad.W * cols:0.##}x{bad.H * rows:0.##} cells (view {from}..{to})";
                }
                for (var a = 0; a < rects.Count; a++)
                {
                    for (var b = a + 1; b < rects.Count; b++)
                    {
                        var overlaps = Math.Min(rects[a].Right, rects[b].Right) - Math.Max(rects[a].X, rects[b].X) > 1e-6 && Math.Min(rects[a].Bottom, rects[b].Bottom) - Math.Max(rects[a].Y, rects[b].Y) > 1e-6;
                        if (overlaps && untidy is null)
                        {
                            untidy = $"cards {a} and {b} overlap ({rects[a].X * cols:0.##},{rects[a].Y * rows:0.##} {rects[a].W * cols:0.##}x{rects[a].H * rows:0.##}; {rects[b].X * cols:0.##},{rects[b].Y * rows:0.##} {rects[b].W * cols:0.##}x{rects[b].H * rows:0.##})";
                        }

                        ok &= !overlaps;
                    }
                }

                return ok;
            }

            Say("     columns per category: " + string.Join(", ", columns));
            if (untidy is not null)
            {
                Say($"     first untidy: {untidy}");
            }

            Expect(tidy && gallery.Categories.Count > 0, $"{at}: every category's cards on whole cells of the display's grid, inside the view, apart, at its top and scrolled to its foot");
            Expect(reached, $"{at}: every category starts on the view's top row and scrolls until its last card is inside the view");
            Expect(whole, $"{at}: whole widgets and ready-made groups only: no family's small part");
            Expect(holed == 0, $"{at}: [S-16552] every category a column bento: no cell of a column empty between its cards ({holed})");
            Expect(sampled.Count == 0, $"{at}: [S-23981] every one-reading card of the Weather tab says its sample's reading ({string.Join(", ", sampled)})");
            Expect(titled, $"{at}: [S-16721] [S-16725] [S-17223] a small title over every card, one across a group of touching cards; a tab in sections its headings alone, or none");
            Expect(acrossKept, $"{at}: [S-17161] the tabs wider than the view ({(across.Count == 0 ? "none" : string.Join(", ", across))}) scroll across by whole cells to their last column, nothing narrowed");
            Expect(curated.Count > 0 && kept, $"{at}: [S-16740] [S-16743] the curated tabs ({string.Join(", ", curated)}) draw their layouts: every widget a slot of its file, inside its column");
            Expect(gallery.Categories.SelectMany(c => c.Pieces).All(p => p.Group is null), $"{at}: [S-16723] no ready-made group in the gallery");

            // [S-16562] [S-16724]..[S-16726] Quick settings: the toggles by style, then the power buttons; the first style and the
            // power buttons each at its size and right after it at its least, smaller; the tiles square.
            var quick = gallery.Categories.ToList().FindIndex(c => c.Id == AddFolderId.QuickSettings);
            if (quick >= 0)
            {
                gallery.Show(quick);
                gallery.FinishBuild();
            }

            if (quick >= 0 && gallery.ShowsCurated)
            {
                // [S-16740] Curated: the owner's sections, under their headings, no title over a card.
                Expect(gallery.Sheet!.Headings.Count >= 2 && gallery.Sheet.Title == 0, $"{at}: [S-16725] [S-16742] Quick settings in {gallery.Sheet.Headings.Count} curated sections under headings, no title over a card");
            }
            else if (quick >= 0)
            {
                gallery.Show(quick);
                gallery.FinishBuild();
                var sections = gallery.Categories[quick].Sections!;
                var least = gallery.Screen.Widgets.Where(w => gallery.PieceAt(w.Id)?.Least == true).ToList();
                var twice = gallery.Screen.Widgets.Where(w => gallery.PieceAt(w.Id) is { Least: false, Style: null, Kind: not null }).ToList();
                Expect(least.Count > 0 && least.Count == twice.Count && least.TrueForAll(w => twice.Exists(f => gallery.PieceAt(f.Id)?.Pick == gallery.PieceAt(w.Id)?.Pick && f.Rect.W * f.Rect.H > (w.Rect.W * w.Rect.H) + 1e-9)),
                    $"{at}: [S-16562] the quick settings show {twice.Count} toggles and power buttons at their size and {least.Count} at their least, smaller");
                var square = gallery.Screen.Widgets.Where(w => gallery.PieceAt(w.Id) is { Square: true } piece && piece.Style is not 2).ToList();
                var (pw, ph) = (surface.Metrics.Width / cols, surface.Metrics.Height / rows);
                Expect(square.Count > 0 && square.TrueForAll(w => Math.Abs((w.Rect.W * surface.Metrics.Width) - (w.Rect.H * surface.Metrics.Height)) <= Math.Max(pw, ph) + 1e-6),
                    $"{at}: [S-16724] {square.Count} tiles and power buttons square to a cell");
                Expect(sections.Count >= 2 && sections[^1].Pieces.All(p => WidgetGallery.PowerOrder.Contains(p.Preset ?? p.Kind!.Value.Value)) && sections.SkipLast(1).All(s => s.Pieces.All(p => !WidgetGallery.PowerOrder.Contains(p.Preset ?? p.Kind!.Value.Value))),
                    $"{at}: [S-16725] {sections.Count} sections ({string.Join(", ", sections.Select(s => s.Heading.Text()))}): the power buttons apart, last");
            }

            if (brief)
            {
                // A small display: a search besides.
                gallery.Search("weather");
                gallery.FinishBuild();
                Expect(gallery.Sheet!.Tiles.Count is > 0 and <= WidgetGallery.MostFound && WidgetGallery.Holes(gallery.Sheet!) == 0 && Tidy([.. gallery.Screen.Widgets.Select(w => w.Rect)], gallery.Frame!.View),
                    $"{at}: a search shows its first {gallery.Sheet!.Tiles.Count} finds as a column bento");
                gallery.Search(string.Empty);
                gallery.FinishBuild();
                return;
            }

            // [S-14913] The wheel's step scrolls the sheet by whole cells and never changes the category.
            var tall = Enumerable.Range(0, gallery.Categories.Count).FirstOrDefault(i =>
            {
                gallery.Show(i);
                gallery.FinishBuild();
                return gallery.MostScroll > 0;
            }, -1);
            if (tall >= 0)
            {
                gallery.Show(tall);
                gallery.FinishBuild();
                var before = gallery.Screen.Widgets[0].Rect;
                gallery.ScrollTo(WidgetGallery.Step);
                var after = gallery.Screen.Widgets[0].Rect;
                Expect(gallery.Category.Id == gallery.Categories[tall].Id && gallery.Scrolled == Math.Min(WidgetGallery.Step, gallery.MostScroll)
                    && Math.Abs(((before.Y - after.Y) * rows) - gallery.Scrolled) < 1e-6,
                    $"{gallery.Category.Id}: a scroll step moves its cards {gallery.Scrolled} whole cells up and keeps the category");
            }
            else
            {
                Say("     no category is taller than the well at this size: scrolling not driven");
            }

            // [S-16402] [S-16557] A search: its first finds as a bento of whole pieces, the category back when it is emptied.
            gallery.ShowCategory(AddFolderId.Time);
            gallery.FinishBuild();
            gallery.Search("e");
            gallery.FinishBuild();
            var found = gallery.Sheet!;
            var wholeKeys = gallery.Categories.SelectMany(c => c.Pieces).Select(p => p.Key).ToHashSet(StringComparer.Ordinal);
            Expect(gallery.Searching && found.Tiles.Count == WidgetGallery.MostFound && found.Tiles.All(t => wholeKeys.Contains(t.Piece.Key)) && Tidy([.. gallery.Screen.Widgets.Select(w => w.Rect)], gallery.Frame!.View) && WidgetGallery.Holes(found) == 0,
                $"a search for \"e\" shows its first {found.Tiles.Count} of more finds, whole pieces, as a column bento");
            gallery.Search(string.Empty);
            gallery.FinishBuild();
            Expect(!gallery.Searching && gallery.Category.Id == AddFolderId.Time && gallery.Sheet!.Tiles.Count > 0 && gallery.ShowsCurated, "the search emptied: the category back");

            // [S-16557] What a keystroke costs: "weather" typed a letter at a time, each search's own work on the UI thread
            // (finding, laying, building its cards), the cards' samples drawn after it.
            var typed = new List<(double All, double Lay, int Found)>();
            foreach (var prefix in Enumerable.Range(1, "weather".Length).Select(n => "weather"[..n]).Concat(Enumerable.Range(1, "weather".Length).Select(n => "weather"[..n])))
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                gallery.Search(prefix);
                gallery.FinishBuild();
                typed.Add((clock.Elapsed.TotalMilliseconds, gallery.LastLay.TotalMilliseconds, gallery.Sheet!.Tiles.Count));
                await stand.ReadyAsync($"searched \"{prefix}\"").ConfigureAwait(true);
            }

            static string Ms(double ms) => ms.ToString("0", System.Globalization.CultureInfo.InvariantCulture);
            Say($"     a keystroke's search (\"weather\" letter by letter, twice: ms in all, ms laying, pieces): {string.Join("; ", typed.Select(t => $"{Ms(t.All)} {Ms(t.Lay)} {t.Found}"))}; the second time's middle {Ms(typed.Skip(7).Select(t => t.All).Order().ElementAt(3))} ms, its most {Ms(typed.Skip(7).Max(t => t.All))} ms");
            gallery.Search(string.Empty);
            gallery.FinishBuild();

            // [S-14914] A ready-made group is picked whole by any one of its widgets.
            var grouped = Enumerable.Range(0, gallery.Categories.Count).FirstOrDefault(i => gallery.Categories[i].Pieces.Any(p => p.Group is not null), -1);
            if (grouped >= 0)
            {
                gallery.Show(grouped);
                gallery.FinishBuild();
                var member = gallery.Screen.Widgets.First(w => gallery.PieceOf(w.Id).Count > 1);
                gallery.Pick([member.Id]);
                Expect(gallery.Picked.Count == gallery.PieceOf(member.Id).Count && gallery.PieceOf(member.Id).All(gallery.Picked.Contains),
                    $"{gallery.Category.Id}: a group picked by one widget is picked whole ({gallery.Picked.Count} widgets)");
            }

            // [S-24140] A click takes the card as a drag does, no button holding it: its ghost where it stood, the next click places it.
            gallery.ShowCategory(AddFolderId.Time);
            gallery.FinishBuild();
            await stand.ReadyAsync("the Time tab for a click").ConfigureAwait(true);
            var clicked = gallery.Screen.Widgets.First(w => WidgetStyles.Offers(w.Kind));
            var (stood, count) = (clicked.Rect, host.State.Views[0].Widgets.Count);
            var pointer = gallery.ClickForCheck(clicked.Id);
            await stand.ReadyAsync("a card clicked").ConfigureAwait(true);
            Expect(host.Placing is { Count: 1 } && gallery.Following && !surface.DragsPlacement, "[S-24140] a click on a card starts placing it, no button holding it; the gallery steps aside");
            var ghost = surface.MovePlacementForCheck(pointer);
            Expect(ghost.Count == 1 && Same(ghost[0].Rect, stood) && gallery.CardOf(clicked.Id)!.Opacity == 1, "[S-24140] its ghost stands where the card stood, drawn by the card itself");
            surface.HideGhost();
            Expect(gallery.CardOf(clicked.Id)!.Opacity == 0, "[S-24140] the pointer on another display: the ghost is gone here");
            ghost = surface.MovePlacementForCheck(new Point(pointer.X + (4 * metrics.Width / cols), pointer.Y + (3 * metrics.Height / rows)));
            var enter = host.LandAimed();
            await stand.ReadyAsync("the card placed").ConfigureAwait(true);
            Expect(enter && surface.DebugGallery is null && surface.SelectionPageOpen && host.State.Views[0].Widgets.Count == count + 1
                && Same(ScratchViews.Layout(host.State.Views[0]).Widgets[^1].Rect, ghost[0].Rect),
                "[S-24141] Enter places it where its ghost stands, as the next click does; its settings open");
            gallery = Open();
            gallery.ShowCategory(AddFolderId.Time);
            gallery.FinishBuild();
            await stand.ReadyAsync("the Time tab for a click on several").ConfigureAwait(true);
            gallery.Pick([gallery.Screen.Widgets[0].Id, gallery.Screen.Widgets[1].Id]);
            var several = gallery.Picked.Count;
            _ = gallery.ClickForCheck(gallery.Screen.Widgets[1].Id);
            await stand.ReadyAsync("one of several clicked").ConfigureAwait(true);
            var takes2 = host.Placing?.Count;
            host.CancelPlacement();
            await stand.ReadyAsync("several given up").ConfigureAwait(true);
            Expect(several >= 2 && takes2 == several && !gallery.Following && ReferenceEquals(surface.DebugGallery, gallery) && gallery.Picked.Count == several,
                $"[S-24140] a click on one of {several} picked takes all ({takes2}); given up, the gallery is back, all still picked");

            // [S-16747] A lasso over two cards picks both; its rectangle drawn over the cards, inside the well.
            var (first, second) = (gallery.Screen.Widgets[0], gallery.Screen.Widgets[1]);
            var (mw, mh) = (surface.Metrics.Width, surface.Metrics.Height);
            var lasso = gallery.LassoForCheck(
                new Point((Math.Min(first.Rect.X, second.Rect.X) * mw) + 4, (Math.Min(first.Rect.Y, second.Rect.Y) * mh) + 4),
                new Point((Math.Max(first.Rect.Right, second.Rect.Right) * mw) - 4, (Math.Max(first.Rect.Bottom, second.Rect.Bottom) * mh) - 4));
            await stand.ReadyAsync("a lasso drawn").ConfigureAwait(true);
            await RenderHarness.SaveAsync(surface.DebugRoot, Path.ChangeExtension(outPath, ".lasso.png"), "gallery-check").ConfigureAwait(true);
            var well = gallery.Frame!.Well;
            Expect(lasso is { } band && band.Width > 0 && band.Height > 0 && band.X >= well.X && band.Y >= well.Y && band.X + band.Width <= well.X + well.Width + 1e-6
                && band.Y + band.Height <= well.Y + well.Height + 1e-6 && gallery.Picked.Contains(first.Id) && gallery.Picked.Contains(second.Id),
                $"[S-16747] a lasso over two cards picks both ({gallery.Picked.Count} picked), its rectangle drawn inside the well ({lasso})");
            gallery.EndLassoForCheck();

            // [S-16745] The owner's editor (this Debug build's): on, every section its title line and the same widgets; off, the
            // tab as users see it.
            gallery.ShowCategory(AddFolderId.Time);
            gallery.FinishBuild();
            var plain = gallery.Sheet!.Tiles.Count;
            gallery.ToggleEditing();
            await stand.ReadyAsync("the editor on").ConfigureAwait(true);
            var editing = gallery.EditingForCheck && gallery.Sheet!.Headings.Count == gallery.Sheet.Areas.Count && gallery.Sheet.Tiles.Count == plain;
            gallery.ToggleEditing();
            Expect(editing && !gallery.EditingForCheck && gallery.Sheet!.Tiles.Count == plain, "[S-16745] Edit gallery: on, every section its title line and the same widgets; off again, the tab as users see it");

            // The arrows move the pick from card to card.
            var pickedBefore = gallery.Picked.ToList();
            var moved = false;
            foreach (var arrow in new[] { Windows.System.VirtualKey.Down, Windows.System.VirtualKey.Up, Windows.System.VirtualKey.Right, Windows.System.VirtualKey.Left })
            {
                if (!moved && gallery.HandleKey(arrow, false) && !gallery.Picked.SequenceEqual(pickedBefore))
                {
                    moved = true;
                }
            }

            Expect(moved && gallery.Picked.Count > 0, $"an arrow moves the pick (the search box {(gallery.SearchHasKeys ? "has" : "has not")} the keys)");

            // [S-23460] [S-24145] The icon gallery in its place, under Add icon, one page: the desktop's icons not on the view first, counted,
            // then this PC's; icons let go anywhere on it leave the view; Add widget swaps back.
            HostDesktopItems.Instance.AdoptForCheck([.. new[] { "Budget.xlsx", "Readme.txt", "Song.mp3" }.Select(name => new DesktopItem(@"C:\Users\Public\Desktop\" + name, name, DesktopItemKind.File))]);
            surface.OpenIconGallery();
            await stand.ReadyAsync("the icon gallery").ConfigureAwait(true);
            var icons = surface.DebugGallery!;
            var iconsDrawn = icons.IconPage?.KeysForCheck.Count ?? 0;
            icons.Search("photos");
            var matched = icons.IconPage?.KeysForCheck.Count ?? 0;
            icons.Search(string.Empty);
            var takes = icons.IconRoom is { } room && surface.OverIconPage(new Point(room.X + (room.Width / 2), room.Y + (room.Height / 2)));
            Expect(icons.ForIcons && takes && icons.TabsShown is null or { Width: 0 }, $"[S-23460] [S-24145] the icon gallery: one page, no tabs; icons let go on it leave the view {takes}");
            Expect(iconsDrawn > 10 && matched == 1, $"[S-23460] [S-13702] it draws {iconsDrawn} icons, a search for one drive's name {matched}");
            var waiting = icons.IconPage!.KeysOf(IconGroup.Desktop);
            Expect(waiting.Count == 3 && icons.IconPage.KeysForCheck.Take(3).SequenceEqual(waiting) && icons.IconPage.HeadingOf(IconGroup.Desktop) == (UnplacedItems.Title(host.State.Views[0].Name), "3"),
                $"[S-24145] the desktop's icons not on the view stand first under {icons.IconPage.HeadingOf(IconGroup.Desktop)}");
            var tookFile = surface.DebugIconPlace([waiting[0]], 0.3, 0.8);
            await stand.ReadyAsync("a file placed").ConfigureAwait(true);
            Expect(tookFile && icons.IconPage.KeysOf(IconGroup.Desktop).SequenceEqual(waiting.Skip(1)) && icons.IconPage.HeadingOf(IconGroup.Desktop)?.Count == "2", "[S-24145] one placed: it leaves the group, two are counted");
            _ = surface.DebugIconPlace([.. waiting.Skip(1)], 0.6, 0.8);
            await stand.ReadyAsync("the rest placed").ConfigureAwait(true);
            Expect(icons.IconPage.HeadingOf(IconGroup.Desktop) is null && icons.IconPage.HeadingOf(IconGroup.Drives) is not null, "[S-24145] with every icon on the view the group is gone");
            HostDesktopItems.Instance.AdoptForCheck([]);
            await stand.ReadyAsync("no files").ConfigureAwait(true);
            var standing = surface.Layout.Widgets.Count;
            var tookIcons = surface.DebugIconPlace([.. icons.IconPage!.KeysOf(IconGroup.Drives).Take(2)]);
            await stand.ReadyAsync("two things placed").ConfigureAwait(true);
            Expect(tookIcons && surface.Layout.Widgets.Count == standing + 2 && surface.DebugGallery is { ForIcons: true } still && still.IconPage!.PlacedForCheck == 2,
                $"[S-23461] [S-24140] two drives taken by a click and placed by the next: {surface.Layout.Widgets.Count - standing} icons more on the view, {surface.DebugGallery?.IconPage?.PlacedForCheck} marked as on it, the gallery still open");
            await IconLayoutsAsync(stand, surface, (ok, line) => Expect(ok, line)).ConfigureAwait(true);
            surface.OpenWidgetGallery();
            await stand.ReadyAsync("the widget gallery again").ConfigureAwait(true);
            gallery = surface.DebugGallery!;
            Expect(!gallery.ForIcons && gallery.Screen.Widgets.Count > 0 && surface.OpenIconPage is null, "[S-23460] Add widget: the cards back");

            // [S-23470] Transparent: every widget shown so, on the cells of its place, none over another.
            gallery.ShowCategory(AddFolderId.Time);
            gallery.FinishBuild();
            var carded = gallery.Screen.Widgets.Count;
            gallery.ShowOn(WidgetGround.Transparent);
            gallery.FinishBuild();
            await stand.ReadyAsync("the gallery transparent").ConfigureAwait(true);
            Expect(gallery.Screen.Widgets.Count == carded && gallery.Screen.Widgets.All(w => WidgetGrounds.Of(host.State.Design.Background, w) == WidgetGround.Transparent),
                $"[S-23470] Transparent: the same {carded} widgets, each transparent");
            gallery.ShowOn(WidgetGround.Card);
            gallery.FinishBuild();
            await stand.ReadyAsync("the gallery on cards again").ConfigureAwait(true);
            Expect(gallery.Screen.Widgets.All(w => WidgetGrounds.Of(host.State.Design.Background, w) == WidgetGround.Card && w.Background.SameAs(FillChoice.Default())),
                "[S-23470] Cards: each widget on the card new widgets get, following Appearance");

            // [S-16407] [S-16408] Enter places the pick: the placement session starts.
            gallery.ShowCategory(AddFolderId.Time);
            gallery.FinishBuild();
            gallery.Pick([gallery.Screen.Widgets[0].Id]);
            gallery.HandleKey(Windows.System.VirtualKey.Enter, false);
            await stand.ReadyAsync("gallery check: Enter").ConfigureAwait(true);
            Expect(host.Placing is not null && gallery.Following, "Enter places the pick: the placement session starts, the gallery steps aside");
            host.CancelPlacement();
            await stand.ReadyAsync("gallery check: Enter given up").ConfigureAwait(true);

            WidgetGalleryView Open()
            {
                if (surface.DebugGallery is null)
                {
                    surface.OpenWidgetGallery();
                }

                return surface.DebugGallery ?? throw new InvalidOperationException("the gallery did not open again");
            }

            async Task<IReadOnlyList<WidgetInstance>> DragAndDrop(string what, IReadOnlyList<string> ids, double cellsX, double cellsY)
            {
                var screen = gallery.Screen;
                var picked = ids.Select(id => screen.Find(id)!).ToList();
                var held = Centre(picked[^1].Rect, metrics);

                // The move stays on the display (a ghost is held to it): the other way where it would leave it.
                var block = BlockGeometry.Bounds([.. picked.Select(w => w.Rect)]);
                cellsX = (block.Right + (cellsX / cols) > work.Right || block.X + (cellsX / cols) < work.X) ? -cellsX : cellsX;
                cellsY = (block.Bottom + (cellsY / rows) > work.Bottom || block.Y + (cellsY / rows) < work.Y) ? -cellsY : cellsY;
                var before = host.State.Views[0].Widgets.Select(w => w.Id).ToHashSet(StringComparer.Ordinal);
                gallery.Pick(ids);
                surface.BeginGalleryDragForCheck(screen, gallery.Picked, held);
                Expect(host.Placing is not null && gallery.Following, $"{what}: the drag starts the placement session, the gallery steps aside");

                // No jump: with the pointer where it held them the ghost stands on their cells, and the cards picked up with it.
                var start = surface.MovePlacementForCheck(held);
                var still = start.Count == picked.Count && picked.Select((w, i) => Same(start[i].Rect, w.Rect)).All(x => x);
                var drawn = picked.TrueForAll(w => gallery.CardOf(w.Id) is { } card
                    && Math.Abs(Microsoft.UI.Xaml.Controls.Canvas.GetLeft(card) - GridGeometry.PaintedCell(w.Rect, metrics, card.XamlRoot?.RasterizationScale ?? 1).X) < 0.01);
                if (!(still && drawn))
                {
                    Say($"     {what}: stood {string.Join(" ", picked.Select(w => w.Rect))}; ghost {string.Join(" ", start.Select(o => o.Rect))}; "
                        + $"cards at {string.Join(" ", picked.Select(w => gallery.CardOf(w.Id) is { } c ? $"{Corner(c).X:0.#},{Corner(c).Y:0.#}" : "none"))}");
                }

                Expect(still && drawn, $"{what}: held where it stood, the ghost is the cells they stood on and the cards stay put (no jump)");

                // Moved: whole cells, every one by the same, as the pointer went (rounded to the nearest line).
                var to = new Point(held.X + (cellsX * metrics.Width / cols), held.Y + (cellsY * metrics.Height / rows));
                var moved = surface.MovePlacementForCheck(to);
                var (dx, dy) = (Math.Round(cellsX) / cols, Math.Round(cellsY) / rows);
                Expect(moved.Count == picked.Count && picked.Select((w, i) => Same(moved[i].Rect, w.Rect with { X = w.Rect.X + dx, Y = w.Rect.Y + dy })).All(x => x),
                    $"{what}: moved {cellsX:0.#},{cellsY:0.#} cells, the ghost went {Math.Round(cellsX)},{Math.Round(cellsY)} whole cells, offsets kept");

                var landed = surface.ReleasePlacementForCheck(to);
                await stand.ReadyAsync($"{what}: dropped").ConfigureAwait(true);
                var added = ScratchViews.Layout(host.State.Views[0]).Widgets.Where(w => !before.Contains(w.Id)).ToList();
                var placedRight = landed && added.Count == picked.Count
                    && picked.Select((w, i) => added[i].Kind == w.Kind && Same(added[i].Rect, moved[i].Rect)).All(x => x);
                Expect(placedRight, $"{what}: dropped, {added.Count} new widget(s) where the ghost was");
                Expect(added.TrueForAll(w => host.Selection.Contains(w.Id)) && host.Selection.Count == added.Count, $"{what}: what landed is selected");

                // [S-16408] Landed: the gallery closed, the placed widgets' settings page open (for several, the page of several).
                Expect(surface.DebugGallery is null && host.Placing is null && surface.SelectionPageOpen,
                    $"{what}: the gallery closed and the settings page of what landed opened");
                return added;
            }

            // One widget, then three, from the Time tab; the gallery opened again for each.
            gallery.ShowCategory(AddFolderId.Time);
            gallery.FinishBuild();
            await stand.ReadyAsync("the Time screen").ConfigureAwait(true);
            await DragAndDrop("one", [gallery.Screen.Widgets[0].Id], 37.4, 12.6).ConfigureAwait(true);
            await RenderHarness.SaveAsync(surface.DebugRoot, Path.ChangeExtension(outPath, ".dropped.png"), "gallery-check").ConfigureAwait(true);
            gallery = Open();
            await stand.ReadyAsync("gallery check: open again").ConfigureAwait(true);
            gallery.ShowCategory(AddFolderId.Time);
            gallery.FinishBuild();

            // Three standing whole in the view: a card under the well's foot is cut by it, and dragged its ghost is held to the display.
            await DragAndDrop("three", [.. gallery.Screen.Widgets.Where(w => w.Rect.Bottom * rows <= gallery.Frame!.View.Bottom + 1e-6 && w.Rect.Right <= work.Right + 1e-9).Take(3).Select(w => w.Id)], 3.3, 2.7).ConfigureAwait(true);

            // [S-23470] Added from Transparent, a widget is transparent; the gallery opened again is still so.
            gallery = Open();
            gallery.ShowOn(WidgetGround.Transparent);
            gallery.FinishBuild();
            gallery.ShowCategory(AddFolderId.Time);
            gallery.FinishBuild();
            await stand.ReadyAsync("gallery check: transparent, to drag").ConfigureAwait(true);
            var bare = await DragAndDrop("a transparent one", [gallery.Screen.Widgets[0].Id], 9.2, 7.3).ConfigureAwait(true);
            gallery = Open();
            await stand.ReadyAsync("gallery check: transparent again").ConfigureAwait(true);
            Expect(bare.Count == 1 && WidgetGrounds.Of(host.State.Design.Background, bare[0]) == WidgetGround.Transparent && WidgetGalleryView.Ground == WidgetGround.Transparent,
                "[S-23470] a widget dragged off Transparent lands transparent, and the gallery opens transparent again");
            gallery.ShowOn(WidgetGround.Card);
            gallery.FinishBuild();

            // Given up: Escape's path, nothing placed, the gallery back.
            gallery = Open();
            await stand.ReadyAsync("gallery check: open for giving up").ConfigureAwait(true);
            gallery.ShowCategory(AddFolderId.Time);
            gallery.FinishBuild();
            var widgets = host.State.Views[0].Widgets.Count;
            gallery.Pick([gallery.Screen.Widgets[0].Id]);
            surface.BeginGalleryDragForCheck(gallery.Screen, gallery.Picked, Centre(gallery.Screen.Widgets[0].Rect, metrics));
            host.CancelPlacement();
            await stand.ReadyAsync("given up").ConfigureAwait(true);
            Expect(host.State.Views[0].Widgets.Count == widgets && !gallery.Following && ReferenceEquals(surface.DebugGallery, gallery) && !surface.SelectionPageOpen,
                "given up: nothing placed, the gallery back as it stood");

            // [S-23426] Copy (twice) and Cut on the page say so in place, the button its size, the page and the widget staying;
            // then the button is itself again.
            async Task DoneMarks(string id)
            {
                _ = PressByTag.Press(surface.DebugRoot, "selection");
                await stand.ReadyAsync("gallery check: the settings open for Copy and Cut").ConfigureAwait(true);
                foreach (var (tag, presses) in new[] { ("header#copy", 2), ("header#cut", 1) })
                {
                    var button = PressByTag.Find(surface.DebugRoot, tag);
                    var (own, width) = (button?.Content, button?.ActualWidth);
                    var pressed = true;
                    for (var i = 0; i < presses; i++)
                    {
                        pressed &= PressByTag.Press(surface.DebugRoot, tag);
                    }

                    button?.UpdateLayout();
                    var said = button is not null && !ReferenceEquals(button.Content, own) && button.ActualWidth == width;
                    await Task.Delay(TimeSpan.FromSeconds(3)).ConfigureAwait(true);
                    Expect(pressed && said && ReferenceEquals(button!.Content, own) && surface.SelectionPageOpen && host.Selection.Contains(id),
                        $"[S-23426] {tag} pressed {presses} time(s): the check on the button at its width ({width}), the page and the widget there, then its own picture again");
                }
            }

            // [S-23425] A selected widget's entry, and every page's, opens its page at once while the gallery is open.
            foreach (var kind in new[] { "fence", "clock", "header" })
            {
                var chosen = WidgetInstance.Create(new WidgetId(kind), new FracRect(0.1, 0.5, 0.2, 0.2));
                host.Mutate(state => ScratchViews.Place(state.Views[0], chosen));
                host.Select(chosen.Id);
                foreach (var tag in Core.Settings.SettingsPages.Entries.Select(p => "page:" + p).Prepend("selection"))
                {
                    _ = Open();
                    await stand.ReadyAsync("gallery check: open for the bar's entries").ConfigureAwait(true);
                    var quiet = !surface.BarMenuOpenOtherThanGallery;
                    var pressed = PressByTag.Press(surface.DebugRoot, tag);
                    await stand.ReadyAsync("gallery check: a bar entry pressed").ConfigureAwait(true);
                    Expect(quiet && pressed && surface.DebugGallery is null && surface.OpenPageForCheck == tag,
                        $"[S-23425] {kind} selected, the gallery open: {tag} pressed on the bar opens that page at once, the gallery closed (open: {surface.OpenPageForCheck ?? "nothing"})");
                }

                await DoneMarks(chosen.Id).ConfigureAwait(true);
                host.Mutate(state => state.Views[0].RemoveAll(w => w.Id == chosen.Id));
            }

            gallery = Open();
            await stand.ReadyAsync("gallery check: open again after the bar's entries").ConfigureAwait(true);

            // [S-16726] A toggle in another style (Quick settings' Round section), picked and dragged out, lands in that style.
            gallery.ShowCategory(AddFolderId.QuickSettings);
            gallery.FinishBuild();
            var styledTile = gallery.Sheet!.Tiles.First(t => t.Piece.Style is not null);
            gallery.ScrollTo(WidgetGallery.Reveal(gallery.Scrolled, styledTile.Box, gallery.Frame!.View.H, gallery.MostScroll));
            await stand.ReadyAsync("gallery check: a toggle's style").ConfigureAwait(true);
            // One standing whole in the view (a card under the well's foot is cut by it; dragged, the ghost is held to the display).
            var styleCard = gallery.Screen.Widgets.Where(w => gallery.PieceAt(w.Id)?.Style is not null)
                .OrderBy(w => w.Rect.Bottom * rows > gallery.Frame!.View.Bottom + 1e-6 || w.Rect.Bottom > work.Bottom + 1e-9 ? 1 : 0).First();
            var style = gallery.PieceAt(styleCard.Id)!.Style;
            gallery.Pick([styleCard.Id]);
            var placed = await DragAndDrop($"{styleCard.Kind} in style {style}", [styleCard.Id], 5, -8).ConfigureAwait(true);
            Expect(placed.Count == 1 && WidgetStyles.Current(placed[0].Config) == style, $"the style shown ({style}) is the placed widget's");
            await RenderHarness.SaveAsync(surface.DebugRoot, Path.ChangeExtension(outPath, ".png"), "gallery-check").ConfigureAwait(true);

            // [S-17221] In the editor the Time tab's first column's second widget is dragged up until its card touches the one
            // over it: it lands where it was let go, its place in the file that; [S-17223] the two are then a group (one title,
            // picked whole by either) and dragged out land as one block, touching, both selected.
            gallery = Open();
            await stand.ReadyAsync("gallery check: open for a group").ConfigureAwait(true);
            gallery.ShowCategory(AddFolderId.Time);
            gallery.FinishBuild();
            gallery.ToggleEditing();
            await stand.ReadyAsync("gallery check: the editor on the Time tab").ConfigureAwait(true);
            if (Touching(gallery) is not { } pair)
            {
                Report(false, "[S-17221] the Time tab's first column has two widgets to set touching");
                return;
            }

            var slot = gallery.Sheet!.Tiles[gallery.SheetTileOf(pair.Lower)].Slot!.Value;
            var was = gallery.LayoutForCheck!.Columns[slot.Column].Sections[slot.Section].Widgets[slot.Widget];
            var draggedOk = gallery.EditDragForCheck(pair.Lower, 0.3, pair.Rows - 0.3);
            gallery.EditDropForCheck();
            await stand.ReadyAsync("gallery check: a widget moved in the editor").ConfigureAwait(true);
            var now = gallery.LayoutForCheck!.Columns[slot.Column].Sections[slot.Section].Widgets.Single(w => w.Pick == was.Pick && w.Style == was.Style);
            Expect(draggedOk && now.X == was.X && now.Y == was.Y + pair.Rows,
                $"[S-17221] a widget dragged {pair.Rows} rows in the editor lands where it was let go, on whole cells: its place {was.X},{was.Y} -> {now.X},{now.Y}");
            gallery.ToggleEditing();
            await stand.ReadyAsync("gallery check: the editor off").ConfigureAwait(true);
            var group = gallery.Sheet!.Groups.Count == 1 ? gallery.Sheet.Groups[0] : null;
            var lower = gallery.Screen.Widgets.FirstOrDefault(w => gallery.PieceOf(w.Id).Count == 2);
            Expect(group is not null && lower is not null && gallery.Labels.Count == gallery.Sheet.Headings.Count + (gallery.Sheet.Title > 0 ? gallery.Sheet.Tiles.Count - 1 : 0),
                $"[S-17223] the two touching widgets are a group, under one title where the tab has titles ({gallery.Sheet.Groups.Count} groups, {gallery.Labels.Count} titles for {gallery.Sheet.Tiles.Count} widgets)");
            if (lower is not null)
            {
                gallery.Pick([lower.Id]);
                var both = gallery.Picked.ToList();

                // The group stood where it is whole on the display: one reaching under its foot has its ghost held to the display.
                var foot = BlockGeometry.Bounds([.. both.Select(id => gallery.Screen.Find(id)!.Rect)]).Bottom;
                if (foot > work.Bottom)
                {
                    gallery.ScrollTo(gallery.Scrolled + (int)Math.Ceiling(((foot - work.Bottom) * rows) - 1e-6));
                    await stand.ReadyAsync("gallery check: the group in sight").ConfigureAwait(true);
                }

                Expect(both.Count == 2, $"[S-17223] one widget of a group picked picks the group ({both.Count} picked)");
                var landedGroup = await DragAndDrop("a group of two", both, 6.4, 3.6).ConfigureAwait(true);
                Expect(landedGroup.Count == 2 && Lattice.Touches(landedGroup[0].Rect, landedGroup[1].Rect),
                    "[S-17223] the group lands as one block: its two widgets touching, as they stood");
                await RenderHarness.SaveAsync(surface.DebugRoot, Path.ChangeExtension(outPath, ".group.png"), "gallery-check").ConfigureAwait(true);
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            desk?.Dispose();
        }

        void Report(bool ok, string what) => report.Expect(ok, what);
    }
}
#endif
