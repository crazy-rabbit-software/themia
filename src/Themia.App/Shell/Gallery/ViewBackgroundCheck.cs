#if DEBUG
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using Themia.App.Services;
using Themia.App.Services.Files;
using Themia.Core.Diagnostics;
using Themia.App.Interop;
using Themia.App.Widgets;
using Themia.Core.Files;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24433]..[S-24436] Debug only: <c>Themia.exe --check view-background &lt;outDir&gt;</c>. A view's own background image through a real
/// host and two surfaces off-screen: drawn over the whole display and under everything, shared by both, gone with the last view that has
/// it, away in add-view mode, a file that is gone and comes back. A picture each and <c>view-background.txt</c> (PASS or FAIL).
/// </summary>
internal static class ViewBackgroundCheck
{
    private const string Scope = "view-background-check";
    private const string Windows0 = @"C:\Windows\Web\Wallpaper\Windows\img0.jpg";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "view-background",
        "<outDir> [--theme light|dark] [--size WxH] [--at-100] [--picture <image path>]",
        """
        a view's own background image on two stand-in displays: drawn, shared, let go, away in add-view mode, its file gone and
        back, PASS or FAIL [S-24433]
        --picture <path>  the view's image (Windows' own); --size, --at-100: the displays
        """,
        RunAsync);

    private static async Task<int> RunAsync(RenderRun run)
    {
        var outDir = run.PathArg(0);
        Directory.CreateDirectory(outDir);
        var light = run.Option("--theme") is "light";
        var size = (run.Option("--size") ?? "1920x1080").Split('x').Select(int.Parse).ToArray();
        var picture = run.Option("--picture") ?? Windows0;
        var tag = $"{(run.Has("--at-100") ? "100-" : string.Empty)}{(light ? "light" : "dark")}";
        var report = new CheckReport(Scope, Path.Combine(outDir, $"view-background-{tag}.txt"));
        var root = Path.Combine(outDir, $"desk-{Environment.ProcessId}");
        var folder = Path.Combine(root, "Desktop");
        var late = Path.Combine(root, "Late.jpg");
        StandInDesktop? desk = null;
        CheckNotifyWindow? window = null;
        using var wallpaper = RenderWallpaper.Use(@"C:\Windows\Web\Wallpaper\ThemeA\img20.jpg", new ScreenMetrics(size[0], size[1]));
        try
        {
            Directory.CreateDirectory(folder);
            foreach (var name in (string[])["Budget.xlsx", "Meeting notes.docx", "Plan.pdf", "Recipes.txt", "Beach.jpg"])
            {
                await File.WriteAllTextAsync(Path.Combine(folder, name), "sample").ConfigureAwait(true);
            }

            DesktopFolders.StandIn = folder;
            FileClipboard.StandIn = true;
            var state = AppState.CreateDefault();
            state.Design.Theme = light ? AppTheme.Light : AppTheme.Dark;
            DesignApplier.Apply(state.Design);
            var (plain, own) = (state.Views[0], ViewState.Create("Picture"));
            state.Views.Add(own);
            string[] ids = [Scope + "-1", Scope + "-2"];
            foreach (var id in ids)
            {
                state.ShowViewOn(id, plain.Id);
            }

            desk = StandInDesktop.Create(Scope + Environment.ProcessId, state);
            var (stand, host) = (desk, desk.Host);
            desk.UseCheckButton(static () => false);
            foreach (var (id, left) in ids.Select((id, i) => (id, i * (size[0] + 100))))
            {
                var display = StandInDesktop.Display(id, StandInDesktop.OffScreen(size[0], size[1], left: -left));
                _ = run.Has("--at-100") ? desk.AddAtHundred(display) : desk.Add(display);
            }

            desk.Show();
            window = new CheckNotifyWindow();
            await stand.ReadyAsync("the surfaces", looks: false).ConfigureAwait(true);
            host.FollowDesktopForCheck(window.Handle);
            var (first, second) = (desk.Surfaces[0], desk.Surfaces[1]);
            Task Ready(string what) => stand.ReadyAsync(what, looks: false);
            async Task Shot(string name) => await RenderHarness.SaveAsync((Panel)first.DebugRoot, Path.Combine(outDir, $"{name}-{tag}.png"), Scope).ConfigureAwait(true);
            Task<bool> Drawn(DesktopWindow on, bool picture) => UntilAsync(() => on.GroundForCheck is var (layers, held) && (picture ? layers == 1 && held is not null : layers == 0 && held is null));
            var backdrops = AppServices.Backdrops!;

            // Widgets of a premade view on the view with the picture, and the desktop's icons.
            var template = ViewTemplates.Offered()[0];
            var made = NewViews.Make(template, new NewViewDesk(ScaleScreen.Of(first.OwnMetrics), 1, HostDesktopItems.Instance.Items, DesktopLook.Default));
            host.Mutate(s =>
            {
                var at = s.Views.FindIndex(v => v.Id == own.Id);
                s.Views[at] = made;
            });
            var id2 = made.Id;

            report.Expect(await Drawn(first, false).ConfigureAwait(true) && await AlphaAsync(first).ConfigureAwait(true) == 0, "a view with no picture draws nothing: the desktop shows through");

            host.ShowView(ids[0], id2);
            await Ready("the view").ConfigureAwait(true);
            var steps = host.UndoStepsForCheck;
            host.Mutate(s => ViewOps.SetBackgroundImage(s, id2, picture));
            report.Expect(await Drawn(first, true).ConfigureAwait(true), "its picture chosen, it is drawn");
            await stand.ReadyAsync("the picture", first).ConfigureAwait(true);
            await Shot("picture").ConfigureAwait(true);
            report.Expect(await AlphaAsync(first).ConfigureAwait(true) == 255, "over the whole display");
            report.Expect(((Panel)first.DebugRoot).Children[0] is Grid { IsHitTestVisible: false, Children.Count: 1 }, "under everything, taking no press");
            report.Expect(first.ShownCards.All(c => ReferenceEquals(c.BackdropForCheck, first.GroundForCheck.Own)), "every card frosts over it");
            report.Expect(host.UndoStepsForCheck == steps + 1, "one undo step");

            host.ShowView(ids[1], id2);
            report.Expect(await Drawn(second, true).ConfigureAwait(true) && ReferenceEquals(first.GroundForCheck.Own, second.GroundForCheck.Own) && backdrops.PicturesForCheck.Count == 1,
                "a second display of the size shows it too, from the one copy");

            host.SetEditMode(true);
            first.OpenPage(SettingsPageId.Views, [ViewsMenu.Keys.View(id2)]);
            await stand.ReadyAsync("the Views page", first).ConfigureAwait(true);
            await Shot("views-page").ConfigureAwait(true);
            first.OpenPage(SettingsPageId.Appearance, []);
            await stand.ReadyAsync("the Appearance page", first).ConfigureAwait(true);
            await Shot("appearance").ConfigureAwait(true);

            report.Expect(first.BeginAddView() && await Drawn(first, false).ConfigureAwait(true), "away in add-view mode");
            first.CancelAddView();
            report.Expect(await Drawn(first, true).ConfigureAwait(true), "and back when it is cancelled");
            host.SetEditMode(false);

            host.ShowView(ids[0], plain.Id);
            report.Expect(await Drawn(first, false).ConfigureAwait(true) && backdrops.PicturesForCheck.Count == 1 && first.ShownCards.All(c => !ReferenceEquals(c.BackdropForCheck, second.GroundForCheck.Own)),
                "another view here: gone, the other display keeps it");
            report.Expect(await AlphaAsync(first).ConfigureAwait(true) == 0, "nothing black is left");
            host.ShowView(ids[1], plain.Id);
            report.Expect(await Drawn(second, false).ConfigureAwait(true) && backdrops.PicturesForCheck.Count == 0, "no display shows it: gone from memory");

            // Faster than it is read, there and back.
            for (var i = 0; i < 9; i++)
            {
                host.ShowView(ids[0], i % 2 == 0 ? id2 : plain.Id);
                await Task.Delay(30).ConfigureAwait(true);
            }

            report.Expect(await Drawn(first, true).ConfigureAwait(true), "switched there and back quickly, the last one counts");

            // A file that is not there, comes and goes.
            host.Mutate(s => ViewOps.SetBackgroundImage(s, id2, late));
            report.Expect(await Drawn(first, false).ConfigureAwait(true) && await UntilAsync(() => AppServices.PictureFiles.Unusable(late)).ConfigureAwait(true), "a file that is gone: the desktop as Windows has it, and said");
            report.Expect(host.State.FindView(id2)!.BackgroundImage == late, "the choice is kept");
            File.Copy(picture, late);
            report.Expect(await UntilAsync(() => !AppServices.PictureFiles.Unusable(late)).ConfigureAwait(true) && await Drawn(first, true).ConfigureAwait(true), "it comes back: drawn");
            File.Delete(late);
            report.Expect(await UntilAsync(() => AppServices.PictureFiles.Unusable(late)).ConfigureAwait(true) && await Drawn(first, false).ConfigureAwait(true), "it goes: away again");
            await File.WriteAllTextAsync(late, "no picture").ConfigureAwait(true);
            _ = AppServices.PictureFiles.Unusable(late);
            await Task.Delay(500).ConfigureAwait(true);
            report.Expect(await UntilAsync(() => AppServices.PictureFiles.Unusable(late)).ConfigureAwait(true) && await Drawn(first, false).ConfigureAwait(true), "one that is no picture: the same");

            host.Undo();
            report.Expect(host.State.FindView(id2)!.BackgroundImage == picture && await Drawn(first, true).ConfigureAwait(true), "undo brings the picture before back");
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

    /// <summary>How opaque the surface is where no widget and no icon stands: its foot's middle, where a taskbar is.</summary>
    private static async Task<int> AlphaAsync(DesktopWindow surface)
    {
        var drawn = new RenderTargetBitmap();
        await drawn.RenderAsync(surface.DebugRoot);
        var pixels = (await drawn.GetPixelsAsync()).ToArray();
        return pixels[((((drawn.PixelHeight - 6) * drawn.PixelWidth) + (drawn.PixelWidth / 2)) * 4) + 3];
    }

    private static async Task<bool> UntilAsync(Func<bool> holds)
    {
        for (var i = 0; i < 100; i++)
        {
            if (holds())
            {
                return true;
            }

            await Task.Delay(50).ConfigureAwait(true);
        }

        return holds();
    }
}
#endif
