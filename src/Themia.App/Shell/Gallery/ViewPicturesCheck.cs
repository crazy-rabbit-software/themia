#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Shell;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24105] <c>Themia.exe --check view-pictures &lt;out.txt&gt;</c>: Views opened at Add a view in the real flyout of a real surface off-screen, as the user
/// opens it: every prefilled view gets its picture, the state changed and the page opened again meanwhile.
/// </summary>
internal static class ViewPicturesCheck
{
    private const string Scope = "view-pictures-check";

    /// <summary>The most all pictures may take, on a PC busy with other builds.</summary>
    private static readonly TimeSpan Most = TimeSpan.FromSeconds(25);

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "view-pictures",
        "<out.txt>",
        "Add a view opened in the real flyout: every prefilled view shows its picture, not its glyph, PASS or FAIL [S-24105]",
        run => RunAsync(run, run.PathArg(0)));

    private static async Task<int> RunAsync(RenderRun run, string outPath)
    {
        var report = new CheckReport(Scope, outPath);
        try
        {
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            harness.UseServices(sampleMachine: true);
            const string display = "view-pictures-display";
            var state = AppState.CreateDefault();
            state.Views[0].RemoveAll(_ => true);
            state.ShowViewOn(display, state.Views[0].Id);
            using var desk = StandInDesktop.Create(Scope, state);
            var surface = desk.Add(StandInDesktop.Display(display, StandInDesktop.OffScreen(1920, 1080)));
            desk.UseCheckButton(static () => false);
            desk.Show();
            await desk.ReadyAsync("the surface", looks: false).ConfigureAwait(true);
            desk.Host.SetEditMode(true);
            await desk.ReadyAsync("edit mode", looks: false).ConfigureAwait(true);

            string[] path = [ViewsMenu.Keys.Add];
            surface.OpenPage(SettingsPageId.Views, path);
            await PicturesAsync(report, surface, "opened").ConfigureAwait(true);

            // The state changes while it is open, as a live desktop's does: the page is drawn again.
            desk.Host.Mutate(s => s.Views[0].Name = "Renamed");
            await PicturesAsync(report, surface, "after a change").ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    private static async Task PicturesAsync(CheckReport report, DesktopWindow surface, string when)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        (int Drawn, int All) seen = default;
        do
        {
            await Task.Delay(100).ConfigureAwait(true);
            seen = Tiles(surface.DebugRoot) is { } tiles ? tiles.DebugDrawn : default;
        }
        while ((seen.All == 0 || seen.Drawn < seen.All) && clock.Elapsed < Most);
        report.Expect(seen.All > 3 && seen.Drawn == seen.All, $"{when}: {seen.Drawn} of {seen.All} views show their picture after {clock.Elapsed.TotalSeconds:0.0} s");
    }

    private static PictureTiles? Tiles(DependencyObject at)
    {
        if (at is PictureTiles tiles)
        {
            return tiles;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(at); i++)
        {
            if (Tiles(VisualTreeHelper.GetChild(at, i)) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
#endif
