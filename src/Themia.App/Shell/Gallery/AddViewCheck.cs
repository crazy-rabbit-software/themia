#if DEBUG
using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Interop;
using Themia.App.Services.Files;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Files;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24390]..[S-24399] Debug only: <c>Themia.exe --check add-view &lt;outDir&gt;</c>. Add-view mode through a real host and surfaces
/// off-screen, over a desktop folder of the check's own (<see cref="DesktopFolders.StandIn"/>, never the user's): entered from the Views
/// page's button, every view previewed (its widgets alone, [S-24440], every icon on it and clear of everything, how long it took), cancelled (the state byte for byte
/// as before), added (one view, one undo step, where the preview had it), and what may come between. A picture each and
/// <c>add-view.txt</c> (PASS or FAIL).
/// </summary>
internal static class AddViewCheck
{
    private const string Scope = "add-view-check";

    /// <summary>[S-24398] From the click to the preview's first cards, on a PC at rest.</summary>
    private const double WantedMs = 300;

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "add-view",
        "<outDir> [--theme light|dark] [--size WxH] [--at-100] [--items n] [--add id] [--wallpaper <image path>] [--times]",
        """
        add-view mode through a real host and surface over a stand-in desktop folder: entered, every view previewed and timed,
        cancelled, added, undone, and what may come between, PASS or FAIL [S-24390]
        --size WxH      the display in pixels (1920x1080), at the PC's scale; --at-100: at 100 %
        --items n       how many items are on the desktop (40)
        --add id        the prefilled view that is added (pc)
        --times         fail where a preview's first cards take longer than 300 ms (on a PC with nothing else to do)
        """,
        RunAsync);

    private static async Task<int> RunAsync(RenderRun run)
    {
        var outDir = run.PathArg(0);
        Directory.CreateDirectory(outDir);
        var light = run.Option("--theme") is "light";
        var size = (run.Option("--size") ?? "1920x1080").Split('x').Select(int.Parse).ToArray();
        var count = int.Parse(run.Option("--items") ?? "40", System.Globalization.CultureInfo.InvariantCulture);
        var tag = $"{size[0]}x{size[1]}{(run.Has("--at-100") ? "-100" : string.Empty)}-{count}-{(light ? "light" : "dark")}";
        var report = new CheckReport(Scope, Path.Combine(outDir, $"add-view-{tag}.txt"));
        Log.AddSink(static record =>
        {
            if (record.Level >= LogLevel.Warn)
            {
                Console.WriteLine(LogFormat.Record(record));
            }
        });

        var root = Path.Combine(outDir, $"desk-{Environment.ProcessId}");
        var folder = Path.Combine(root, "Desktop");
        StandInDesktop? desk = null;
        CheckNotifyWindow? window = null;
        var picture = run.Option("--wallpaper") ?? @"C:\Windows\Web\4K\Wallpaper\Windows\img0_1920x1200.jpg";
        using var wallpaper = File.Exists(picture) ? RenderWallpaper.Use(picture, new ScreenMetrics(size[0], size[1])) : null;
        try
        {
            Fill(folder, count);
            DesktopFolders.StandIn = folder;
            FileClipboard.StandIn = true;

            var state = AppState.CreateDefault();
            state.Design.Theme = light ? AppTheme.Light : AppTheme.Dark;
            DesignApplier.Apply(state.Design);
            if (RenderLanguage.Setting(Environment.GetCommandLineArgs()) is { } language)
            {
                state.Preferences.Language = language;
            }

            var display = Scope + "-1";
            state.ShowViewOn(display, state.Views[0].Id);
            state.ShowViewOn(Scope + "-2", state.Views[0].Id);
            desk = StandInDesktop.Create(Scope + Environment.ProcessId, state);
            var stand = desk;
            var host = desk.Host;
            desk.UseCheckButton(static () => false);
            var bounds = StandInDesktop.OffScreen(size[0], size[1]);
            var surface = run.Has("--at-100") ? desk.AddAtHundred(StandInDesktop.Display(display, bounds)) : desk.Add(StandInDesktop.Display(display, bounds));
            var other = desk.Add(StandInDesktop.Display(Scope + "-2", StandInDesktop.OffScreen(1280, 800, left: -1400)));
            desk.Show();
            window = new CheckNotifyWindow();
            await stand.ReadyAsync("the surfaces", looks: false).ConfigureAwait(true);
            host.FollowDesktopForCheck(window.Handle);
            await UntilAsync(() => HostDesktopItems.Instance.Items.Count == count).ConfigureAwait(true);
            await stand.ReadyAsync("the desktop's icons", looks: false).ConfigureAwait(true);
            var screen = (Panel)surface.DebugRoot;
            screen.Background = await GroundAsync(surface, light).ConfigureAwait(true);
            async Task Shot(string name) => await RenderHarness.SaveAsync(screen, Path.Combine(outDir, $"{name}-{tag}.png"), Scope).ConfigureAwait(true);
            Task Ready(string what) => stand.ReadyAsync(what, surface, looks: false);

            host.SetEditMode(true);
            await Ready("edit mode").ConfigureAwait(true);
            surface.OpenPage(SettingsPageId.Views, [ViewsMenu.Keys.Add]);
            await Ready("the Views page").ConfigureAwait(true);
            await Shot("page").ConfigureAwait(true);
            var before = Saved(host.State);
            var undo = host.UndoStepsForCheck;
            void Untouched(string when) => report.Expect(Saved(host.State) == before && host.UndoStepsForCheck == undo, $"{when}: the state byte for byte as before, no undo step");

            // In, by the page's own button.
            report.Expect(Press(surface.DebugRoot, ViewsMenu.Keys.Add), "the Views page has one button for it");
            report.Expect(surface.AddsView && !surface.BarMenuOpen, "it begins the mode and closes the page");
            await Ready("the first view").ConfigureAwait(true);
            if (surface.AddViewForCheck is not { } mode)
            {
                report.Fail("the mode shows nothing");
                return await report.FinishAsync().ConfigureAwait(true);
            }

            report.Expect(surface.ChromeForCheck.Look.Bar == 0 && mode.Bar.Opacity == 1, "the edit bar is away and the bar of views stands");
            report.Expect(mode.Mode.Tiles[^1].Id == AddViewMode.Empty && mode.Mode.Tiles.Count == ViewTemplates.Offered().Count + 1, $"{mode.Mode.Tiles.Count} views, the empty one last");
            Untouched("previewing");

            // Every view, each timed from its click.
            var slowest = 0.0;
            for (var i = 0; i < mode.Mode.Tiles.Count; i++)
            {
                if (i > 0)
                {
                    surface.ChooseViewForCheck(i);
                    await Ready(mode.Mode.Tiles[i].Name).ConfigureAwait(true);
                }

                var shown = surface.AddViewForCheck!.Value;
                var id = shown.Mode.Chosen.Id;
                slowest = Math.Max(slowest, i == 0 ? 0 : shown.TookMs.First);
                Preview(report, id, shown.View, shown.Cards, surface);
                var bar = shown.Bar.TransformToVisual(surface.DebugRoot).TransformPoint(default).Y;
                var under = shown.Cards.Count(c => c.LiveRect.Bottom * screen.ActualHeight > bar + 0.5);
                report.Expect(under == 0 || screen.ActualHeight < 768, $"{id}: every widget in sight over the bar ({under} under it)");
                report.Say($"     {id}: first cards {shown.TookMs.First:0} ms, all {shown.Cards.Count} {shown.TookMs.Last:0} ms");
                await stand.ReadyAsync(id, surface).ConfigureAwait(true);
                await Shot($"view-{id}").ConfigureAwait(true);
            }

            report.Say($"     the slowest preview's first cards: {slowest:0} ms");
            if (run.Has("--times"))
            {
                report.Expect(slowest < WantedMs, $"every preview shows its first cards within {WantedMs:0} ms");
            }

            var pictures = await UntilAsync(() => mode.Bar.DebugDrawn is { All: > 0 } drawn && drawn.Drawn == drawn.All).ConfigureAwait(true);
            report.Expect(pictures, $"every tile shows its picture ({mode.Bar.DebugDrawn.Drawn} of {mode.Bar.DebugDrawn.All})");
            surface.ChooseViewForCheck(1);
            await stand.ReadyAsync("the pictures", surface).ConfigureAwait(true);
            await Shot("pictures").ConfigureAwait(true);
            Untouched("after every preview");

            // Out again.
            surface.CancelAddView();
            report.Expect(!surface.AddsView, "Cancel ends it");
            await stand.ReadyAsync("cancelled", surface).ConfigureAwait(true);
            await Shot("cancelled").ConfigureAwait(true);
            report.Expect(surface.ChromeForCheck.Look == EditChromeLook.Whole && host.EditMode, "edit mode is back, whole");
            Untouched("cancelled");

            // One view after another, faster than they are built, and out in the middle of one; and Add in the middle of one.
            _ = surface.BeginAddView();
            for (var i = 0; i < 12; i++)
            {
                await Task.Delay(35).ConfigureAwait(true);
                surface.ChooseViewForCheck((i + 1) % mode.Mode.Tiles.Count);
            }

            surface.CancelAddView();
            await Ready("cancelled in the middle").ConfigureAwait(true);
            Untouched("clicked through and cancelled in the middle");
            _ = surface.BeginAddView();
            await Task.Delay(35).ConfigureAwait(true);
            surface.ChooseViewForCheck(3);
            await Task.Delay(35).ConfigureAwait(true);
            surface.AddShownViewForCheck();
            await Ready("added in the middle").ConfigureAwait(true);
            Icons(report, "added while it was built", host.State.FindView(surface.CurrentViewId)!, [.. surface.ShownCards], surface);
            host.Undo();
            await Ready("undone").ConfigureAwait(true);
            undo = host.UndoStepsForCheck;
            before = Saved(host.State);

            // An item comes and goes meanwhile; the preview follows. By the way in from outside (a deep link).
            report.Expect(surface.RequestSettings(ViewsMenu.Keys.Add), "a way in from outside begins it too");
            await Ready("again").ConfigureAwait(true);
            await File.WriteAllTextAsync(Path.Combine(folder, "Just arrived.txt"), "x").ConfigureAwait(true);
            HostDesktopItems.Instance.Refresh();
            await UntilAsync(() => HostDesktopItems.Instance.Items.Count == count + 1).ConfigureAwait(true);
            await Ready("the item that came").ConfigureAwait(true);
            Preview(report, "an item came", surface.AddViewForCheck!.Value.View, surface.AddViewForCheck!.Value.Cards, surface);
            File.Delete(Path.Combine(folder, "Just arrived.txt"));
            HostDesktopItems.Instance.Refresh();
            await UntilAsync(() => HostDesktopItems.Instance.Items.Count == count).ConfigureAwait(true);
            await Ready("the item that went").ConfigureAwait(true);
            Preview(report, "it went", surface.AddViewForCheck!.Value.View, surface.AddViewForCheck!.Value.Cards, surface);

            // One display at a time, and edit mode's end ends it.
            report.Expect(other.BeginAddView() && !surface.AddsView && other.AddsView, "the other display's button takes it over");
            host.SetEditMode(false);
            report.Expect(!other.AddsView, "leaving edit mode ends it");
            await stand.ReadyAsync("edit mode left", looks: false).ConfigureAwait(true);
            report.Expect(surface.CardCountForCheck > 0, "and the desktop is there");

            // Add.
            report.Expect(surface.BeginAddView() && host.EditMode, "it turns edit mode on where it was off");
            await Ready("the mode").ConfigureAwait(true);
            surface.ChooseViewForCheck(Math.Max(0, mode.Mode.Tiles.ToList().FindIndex(t => t.Id == (run.Option("--add") ?? ViewTemplates.Pc.Id))));
            await Ready("the one to add").ConfigureAwait(true);
            before = Saved(host.State);
            undo = host.UndoStepsForCheck;
            var views = host.State.Views.Count;
            var added = surface.AddViewForCheck!.Value;
            var (made, places) = (added.View, added.Cards.ToDictionary(c => c.Model.Id, c => c.LiveRect));
            surface.AddShownViewForCheck();
            await stand.ReadyAsync("the view added", surface).ConfigureAwait(true);
            await Shot(run.Option("--add") is { } one ? $"added-{one}" : "added").ConfigureAwait(true);
            report.Expect(host.State.Views.Count == views + 1 && surface.CurrentViewId == made.Id && host.EditMode && !surface.AddsView, "Add: one view more, shown here, edit mode goes on");
            report.Expect(surface.ChromeForCheck.Look == EditChromeLook.Whole, "with its bar");
            var moved = places.Where(p => surface.CardFor(p.Key)?.LiveRect != p.Value).Select(p => p.Key).ToList();
            report.Expect(moved.Count == 0, $"every widget where the preview had it, at its size ({moved.Count} are not)");
            Icons(report, "the view added", made, [.. surface.ShownCards], surface);
            report.Expect(count == 0 || surface.ShownCards.Any(c => c.Model.Config is IDesktopItemConfig), "[S-24440] and the desktop's icons are there now");
            report.Expect(host.UndoStepsForCheck == undo + 1, $"one undo step ({host.UndoStepsForCheck - undo})");
            host.Undo();
            await Ready("undone").ConfigureAwait(true);
            report.Expect(host.State.Views.Count == views && host.State.FindView(made.Id) is null, "which takes it away again");

            // The display goes while it is on.
            _ = surface.BeginAddView();
            stand.Remove(surface);
            report.Expect(!surface.AddsView, "a display that goes takes the mode with it");
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            desk?.Host.LeaveDesktopForCheck();
            window?.Dispose();
            desk?.Dispose();
            DesktopFolders.StandIn = null;
            FileClipboard.StandIn = false;
            try
            {
                Directory.Delete(root, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Warn(Scope, $"the check's folder stays ({ex.Message}): {root}");
            }
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>[S-24440] The widgets alone are shown, no icon and no fence; the view holds every item once all the same.</summary>
    private static void Preview(CheckReport report, string what, ViewState view, IReadOnlyList<WidgetCard> cards, DesktopWindow surface)
    {
        var widgets = view.Arrangement.Widgets.Where(w => w.Config is not (IDesktopItemConfig or IHoldsDesktopItems)).Select(w => w.Id).Order(StringComparer.Ordinal);
        report.Expect(widgets.SequenceEqual(cards.Select(c => c.Model.Id).Order(StringComparer.Ordinal)), $"{what}: its {cards.Count} widgets are shown and nothing else");
        Icons(report, what, view, cards, surface);
    }

    /// <summary>Every item once on the view, and every icon and widget drawn in the visible desktop with no two on one place.</summary>
    private static void Icons(CheckReport report, string what, ViewState view, IReadOnlyList<WidgetCard> cards, DesktopWindow surface)
    {
        var wanted = HostDesktopItems.Instance.Items.Select(i => i.Key).Order(StringComparer.OrdinalIgnoreCase).ToList();
        var placed = view.Arrangement.Widgets.Select(w => (w.Config as IDesktopItemConfig)?.Item).OfType<string>().Order(StringComparer.OrdinalIgnoreCase).ToList();
        report.Expect(wanted.SequenceEqual(placed, StringComparer.OrdinalIgnoreCase), $"{what}: every one of {wanted.Count} items is on it once ({placed.Count})");
        var fences = view.Arrangement.Widgets.Where(w => w.Config is IHoldsDesktopItems).ToDictionary(w => w.Id, w => (IHoldsDesktopItems)w.Config);
        var metrics = surface.OwnMetrics;
        var grid = ScaleScreen.Of(metrics).Grid;
        var boxes = cards.Select(c => (Card: c, GridBoxes.Cells(c.LiveRect, grid).Box)).ToList();
        var clash = 0;
        for (var i = 0; i < boxes.Count; i++)
        {
            for (var j = i + 1; j < boxes.Count; j++)
            {
                bool Holds(WidgetCard fence, WidgetCard icon) => fences.TryGetValue(fence.Model.Id, out var held)
                    && icon.Model.Config is IDesktopItemConfig { Item: { } key } && held.Items.Contains(key, StringComparer.OrdinalIgnoreCase);
                clash += boxes[i].Box.Overlaps(boxes[j].Box) && !Holds(boxes[i].Card, boxes[j].Card) && !Holds(boxes[j].Card, boxes[i].Card) ? 1 : 0;
            }
        }

        var area = ScaleScreen.Of(metrics).Area;
        var off = boxes.Count(b => b.Box.X < 0 || b.Box.Y < 0 || b.Box.Right > area.Cols || b.Box.Bottom > area.Rows);
        var free = cards.Count(c => c.Model.Config is IDesktopItemConfig);
        report.Expect(clash == 0 && off == 0 && (free == 0 || free == wanted.Count || fences.Count > 0), $"{what}: {free} icons drawn, clear of every widget and of each other ({clash} on another, {off} off the desktop)");
    }

    private static string Saved(AppState state) => JsonSerializer.Serialize(state, StateJson.AppState);

    /// <summary>Items as a desktop has them: shortcuts, papers, pictures and folders, none of them anyone's.</summary>
    private static void Fill(string folder, int count)
    {
        Directory.CreateDirectory(folder);
        string[] names = ["Budget.xlsx", "Holiday photos", "Meeting notes.docx", "Plan.pdf", "Recipes.txt", "Projects", "Music mix.mp3", "Site.url", "Beach.jpg", "Presentation.pptx"];
        for (var i = 0; i < count; i++)
        {
            var name = names[i % names.Length];
            var n = i / names.Length;
            var path = Path.Combine(folder, n == 0 ? name : $"{Path.GetFileNameWithoutExtension(name)} {n + 1}{Path.GetExtension(name)}");
            if (Path.GetExtension(name).Length == 0)
            {
                Directory.CreateDirectory(path);
            }
            else
            {
                File.WriteAllText(path, path.EndsWith(".url", StringComparison.Ordinal) ? "[InternetShortcut]\r\nURL=https://example.com/\r\n" : "sample");
            }
        }
    }

    private static async Task<Brush> GroundAsync(DesktopWindow surface, bool light)
        => surface.Backdrop is { } backdrop && await backdrop.PlainAsync(CancellationToken.None).ConfigureAwait(true) is { } plain
            ? new ImageBrush { ImageSource = plain, Stretch = Stretch.UniformToFill }
            : new SolidColorBrush(light ? Windows.UI.Color.FromArgb(255, 196, 212, 226) : Windows.UI.Color.FromArgb(255, 38, 58, 88));

    /// <summary>A click on the button of the page's row <paramref name="key"/>.</summary>
    private static bool Press(DependencyObject at, string key)
    {
        if (at is Button { Tag: string tag } button && (tag == key || tag == key + "#head"))
        {
            new Microsoft.UI.Xaml.Automation.Peers.ButtonAutomationPeer(button).Invoke();
            return true;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(at); i++)
        {
            if (Press(VisualTreeHelper.GetChild(at, i), key))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<bool> UntilAsync(Func<bool> met)
    {
        // A ceiling on a slow PC, never the wait itself: what is waited for says when it is there.
        for (var i = 0; i < 400 && !met(); i++)
        {
            await Task.Delay(50).ConfigureAwait(true);
        }

        return met();
    }
}
#endif
