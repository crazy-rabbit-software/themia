using System.Runtime.InteropServices;
using Themia.Core.Diagnostics;
using Themia.Core.Settings;
using Themia.Core.Storage;

namespace Themia.App.Services;

/// <summary>
/// [S-1552]..[S-1555] [S-20681] Themia taking itself off the PC: settings › General › Data › Uninstall Themia asks in
/// Windows' one dialog, and only its answer does anything (<see cref="UninstallPlan.Steps"/>): the goodbye survey opens (as
/// the original's installer opened it on an interactive uninstall), Themia closes and saves, and only after that, so the
/// final save cannot write the folders back, the data goes (when asked) and the app itself: a
/// Store/MSIX install removes its own package, a loose build opens Windows' Installed apps for the
/// user to finish.
/// </summary>
internal static partial class Uninstaller
{
    private const string Scope = "uninstall";

    /// <summary>APPMODEL_ERROR_NO_PACKAGE: the process has no package identity.</summary>
    private const int NoPackage = 15700;

    /// <summary>ERROR_INSUFFICIENT_BUFFER: the call that sizes the buffer.</summary>
    private const int InsufficientBuffer = 122;

    /// <summary>This process's package full name, read once: null when it runs without package identity.</summary>
    private static readonly Lazy<string?> Package = new(PackageFullName);

    /// <summary>[S-20670] Whether this process runs from a package (the Store's build).</summary>
    public static bool Packaged => Package.Value is not null;

    /// <summary>Whether the dialog is up: every display's page has the button, and there is one question. UI thread only.</summary>
    private static bool _asking;

    /// <summary>
    /// [S-20681] Ask, over <paramref name="owner"/> (the page's window), and do what is answered. Cancel, a closed dialog and
    /// one that could not be shown leave everything as it was. An async void: nothing may escape it.
    /// </summary>
    public static async void Ask(AppHost host, nint owner)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (_asking)
        {
            return;
        }

        _asking = true;
        try
        {
            var plan = UninstallPlan.Create(
                Packaged,
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                AppStateStore.FolderName,
                AppInfo.Version);
            var dialog = plan.Dialog();
            var pressed = await Interop.TaskDialog.AskAsync(owner, dialog.Title, dialog.Question, dialog.Detail, [.. dialog.Buttons.Select(b => b.Text)]).ConfigureAwait(true);
            Run(host, plan, pressed is { } at ? dialog.Buttons[at].Answer : UninstallAnswer.Cancel);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "the uninstall stopped before Themia closed", ex);
        }
        finally
        {
            _asking = false;
        }
    }

    /// <summary>The answer's steps: those before the app closes now, the rest once it has closed and saved. None (Cancel): nothing.</summary>
    private static void Run(AppHost host, UninstallPlan plan, UninstallAnswer answer)
    {
        var steps = plan.Steps(answer);
        if (steps.Count == 0)
        {
            return;
        }

        Log.Info(Scope, $"uninstalling ({plan.Route}, {answer})");
        if (steps.Contains(UninstallStep.OpenSurvey))
        {
            Open(plan.Survey);
        }

        var packageName = Package.Value;
        UninstallStep[] after = [.. steps.SkipWhile(s => s != UninstallStep.Close).Skip(1)];
        host.RequestExit(() => FinishAsync(plan, after, packageName));
    }

    /// <summary>
    /// [S-1071] After the app has closed and saved: the rest of <see cref="UninstallPlan.Steps"/>, in order —
    /// autostart off, then the data, then the app itself. A failing step is logged and the next one
    /// still runs, except that a failed package removal falls back to the app's page in Settings.
    /// </summary>
    private static async Task FinishAsync(UninstallPlan plan, IReadOnlyList<UninstallStep> steps, string? packageName)
    {
        foreach (var step in steps)
        {
            switch (step)
            {
                case UninstallStep.RemoveAutostart:
                    // Never throws; a refusal comes back as a status with a problem.
                    var autostart = await Autostart.SetAsync(false).ConfigureAwait(true);
                    if (autostart.Problem != Themia.Core.Shell.AutostartProblem.None)
                    {
                        Log.Warn(Scope, $"could not switch autostart off while uninstalling ({autostart.Problem})");
                    }

                    break;

                case UninstallStep.DeleteDataNow:
                    // Packaged: removing the package ends this process, so the data goes first, from here.
                    foreach (var folder in plan.FoldersToDelete)
                    {
                        DataPurge.Delete(folder);
                    }

                    break;

                case UninstallStep.RemovePackage:
                    await RemoveOwnPackageAsync(plan, packageName).ConfigureAwait(true);
                    break;

                case UninstallStep.StartDataPurge:
                    // Loose build: the folders go once this process (and its browser) has exited.
                    if (!DataPurge.Start())
                    {
                        Log.Warn(Scope, "could not start the data cleanup; the data folders were left in place");
                    }

                    break;

                case UninstallStep.OpenInstalledApps:
                    Open(plan.Fallback);
                    break;
            }
        }
    }

    /// <summary>
    /// [S-1552] <c>PackageManager.RemovePackageAsync</c> on this process's own package (per user, the
    /// way the Store installed it). No capability: a full-trust app runs at medium integrity and
    /// may manage its own user's packages. Windows ends this process while it removes the package.
    /// </summary>
    private static async Task RemoveOwnPackageAsync(UninstallPlan plan, string? packageName)
    {
        if (packageName is null)
        {
            Log.Error(Scope, "packaged uninstall without a package name; opening the app's page in Settings");
            Open(plan.Fallback);
            return;
        }

        try
        {
            var result = await new Windows.Management.Deployment.PackageManager().RemovePackageAsync(packageName);
            if (result.ExtendedErrorCode is { } error)
            {
                throw error;
            }
        }
        catch (Exception ex)
        {
            // Removal refused (policy, a pending update): Settings' page for the app has the
            // same Uninstall button.
            Log.Error(Scope, "could not remove the package; opening its page in Settings", ex);
            Open(plan.Fallback);
        }
    }

    /// <summary>The survey through the launcher's web rule, Windows' Installed apps through its settings rule.</summary>
    private static void Open(Uri uri)
    {
        var outcome = uri.Scheme == "ms-settings" ? ShellLauncher.OpenWindowsSettings(uri) : ShellLauncher.Open(uri.AbsoluteUri);
        if (outcome != LaunchOutcome.Opened)
        {
            Log.Warn(Scope, $"could not open {uri} ({outcome})");
        }
    }

    /// <summary>This process's package full name, or null when it runs without package identity.</summary>
    private static unsafe string? PackageFullName()
    {
        uint length = 0;
        var status = GetCurrentPackageFullName(ref length, null);

        if (status == NoPackage)
        {
            return null;
        }

        if (status != InsufficientBuffer || length == 0)
        {
            Log.Warn(Scope, $"could not tell whether Themia is packaged (error {status}); treating it as not");
            return null;
        }

        var buffer = new char[length];
        fixed (char* chars = buffer)
        {
            status = GetCurrentPackageFullName(ref length, chars);
        }

        return status == 0 ? new string(buffer, 0, (int)Math.Max(0, length - 1)) : null;
    }

    [LibraryImport("kernel32.dll")]
    private static unsafe partial int GetCurrentPackageFullName(ref uint length, char* name);
}
