#if DEBUG
using Themia.App.Services;
using Themia.Core.Shell;
using Themia.Core.Widgets;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24893] Debug only: <c>Themia.exe --check installed-apps &lt;out.txt&gt;</c>. The apps of this PC are read as the apps widget reads them: some from the
/// Start menu, some from the Store, Windows' own Settings among them, and each may be started. It says how many, never which.
/// </summary>
internal static class InstalledAppsCheck
{
    private const string Scope = "installed-apps";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        Scope,
        "<out.txt>",
        "this PC's apps are read as the apps widget reads them, the Store's too, and each may be started; counts alone; PASS or FAIL [S-24893]",
        RunAsync);

    private static async Task<int> RunAsync(RenderRun run)
    {
        var report = new CheckReport(Scope, run.PathArg(0));
        try
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var apps = await Task.Run(static () => InstalledApps.Read(InstalledAppRules.MaxEntries, CancellationToken.None)).ConfigureAwait(true);
            var store = apps.Count(static a => PackagedApps.InAppsFolder(a.Target));
            report.Expect(apps.Count > store, $"{apps.Count - store} apps from the Start menu's folders");
            report.Expect(store > 0, $"{store} apps from the Store, read with the others in {watch.ElapsedMilliseconds} ms");
            report.Expect(apps.Any(static a => a.Target.Contains("immersivecontrolpanel", StringComparison.OrdinalIgnoreCase)), "Windows' own Settings is among them");
            report.Expect(apps.All(static a => LaunchTargets.Classify(a.Target).Refusal == LaunchRefusal.None), "each may be started");
            report.Expect(apps.Select(static a => a.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() == apps.Count, "none is there twice");
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }
}
#endif
