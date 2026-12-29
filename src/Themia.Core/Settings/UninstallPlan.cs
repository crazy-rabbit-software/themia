using Themia.Core.Localization;

namespace Themia.Core.Settings;

/// <summary>How Themia takes itself off the PC. [S-1552]</summary>
public enum UninstallRoute
{
    /// <summary>
    /// Installed as an MSIX package (the Store build): the package removes itself through
    /// <c>PackageManager.RemovePackageAsync</c>. No capability is needed — a full-trust desktop app
    /// runs at medium integrity, and the caller's publisher is the package's own.
    /// </summary>
    RemovePackage,

    /// <summary>
    /// Not packaged (a development build, or a copy run from a folder): Windows' "Installed apps" page
    /// is opened for the user to finish, and Themia quits.
    /// </summary>
    OpenInstalledApps,
}

/// <summary>[S-20681] What the uninstall's one dialog was answered.</summary>
public enum UninstallAnswer
{
    /// <summary>Cancel, Escape or the dialog closed: nothing happens.</summary>
    Cancel,

    /// <summary>Uninstall, the widgets, settings and accounts left on this PC (loose builds).</summary>
    KeepData,

    /// <summary>Uninstall, the widgets, settings and accounts too (packaged: the only way).</summary>
    DeleteData,
}

/// <summary>[S-20681] A button of the uninstall's dialog that uninstalls: its words, and the answer it gives.</summary>
public sealed record UninstallButton(UninstallAnswer Answer, string Text);

/// <summary>
/// [S-20681] The one question before an uninstall, as Windows' dialog asks it: its title, the question, what happens and the
/// buttons that uninstall. Cancel stands after them, Windows' own button and the default: Enter, Escape or closing the dialog
/// never uninstalls.
/// </summary>
public sealed record UninstallDialog(string Title, string Question, string Detail, IReadOnlyList<UninstallButton> Buttons);

/// <summary>One thing the uninstall does once its dialog is answered, in the plan's order. [S-1071]</summary>
public enum UninstallStep
{
    /// <summary>[S-1554] Open <see cref="UninstallPlan.Survey"/>, while there is still a process to open it.</summary>
    OpenSurvey,

    /// <summary>Close every surface and save; what follows runs after the last write.</summary>
    Close,

    /// <summary>Switch "start with Windows" off (Run value or StartupTask).</summary>
    RemoveAutostart,

    /// <summary>Delete <see cref="UninstallPlan.FoldersToDelete"/> from this process (packaged).</summary>
    DeleteDataNow,

    /// <summary><c>PackageManager.RemovePackageAsync</c> on this package; on failure, open <see cref="UninstallPlan.Fallback"/>.</summary>
    RemovePackage,

    /// <summary>Start <c>Themia.exe --purge-data &lt;pid&gt;</c>, which deletes the folders once this process has exited (loose).</summary>
    StartDataPurge,

    /// <summary>Open Installed apps for the user to finish (loose).</summary>
    OpenInstalledApps,
}

/// <summary>
/// What uninstalling asks and does on this install, worked out before anything happens so the tests can pin it:
/// <see cref="Dialog"/>, then the <see cref="Steps"/> of its answer, and nothing before it. [S-1552]..[S-1555] [S-20681]
/// </summary>
/// <param name="Route">How the app itself goes.</param>
/// <param name="FoldersToDelete">
/// The user's own data: <c>%APPDATA%\Themia 2</c> and <c>%LOCALAPPDATA%\Themia 2</c>, never anything
/// else — see <see cref="DataFolders"/>. Loose builds: they go only when the answer is
/// <see cref="UninstallAnswer.DeleteData"/>. Packaged: always ([S-1070]), see <see cref="DataGoesWithPackage"/>.
/// </param>
/// <param name="Survey">The goodbye survey, as the original installer opened it on an interactive uninstall.</param>
/// <param name="Fallback">Where to send the user when removing the package itself fails.</param>
public sealed record UninstallPlan(
    UninstallRoute Route,
    IReadOnlyList<string> FoldersToDelete,
    Uri Survey,
    Uri Fallback)
{
    /// <summary>
    /// [S-1070] Packaged, the data cannot be kept, so there is no choice to offer. A packaged
    /// full-trust app's new files under <c>AppData</c> are redirected to its private per-package
    /// location, which Windows deletes with the package ("Understanding how packaged desktop apps
    /// run on Windows", MSIX docs). Deleting the folders first, from the app, also takes any data a
    /// developer build left in the real location that the package went on using.
    /// </summary>
    public bool DataGoesWithPackage => Route == UninstallRoute.RemovePackage;

    /// <summary>
    /// [S-20681] The one question. Packaged, Uninstall alone (the data goes with it); loose, keep the data or delete it, a
    /// choice only where there are folders to delete.
    /// </summary>
    public UninstallDialog Dialog()
    {
        UninstallButton[] buttons = (DataGoesWithPackage, FoldersToDelete.Count > 0) switch
        {
            (true, _) => [new(UninstallAnswer.DeleteData, Str.Shell_Uninstall_Action.Text())],
            (false, true) =>
            [
                new(UninstallAnswer.KeepData, Str.Shell_Uninstall_KeepData.Text()),
                new(UninstallAnswer.DeleteData, Str.Shell_Uninstall_DeleteData.Text()),
            ],
            (false, false) => [new(UninstallAnswer.KeepData, Str.Shell_Uninstall_Action.Text())],
        };
        return new UninstallDialog(
            Str.Shell_Uninstall_Title.Text(),
            Str.Shell_Uninstall_Confirm.Text(),
            DataGoesWithPackage ? Str.Shell_Uninstall_Package.Text() : Str.Shell_Uninstall_InstalledApps.Text(),
            buttons);
    }

    /// <summary>
    /// [S-1071] Everything that happens after <paramref name="answer"/>, in order; nothing at all after Cancel. The survey
    /// opens, the app closes and saves; then autostart is cleared
    /// first, whatever else fails: a loose build would otherwise leave a Run entry pointing at a
    /// removed exe (a packaged StartupTask goes with the package anyway; clearing it is harmless).
    /// Packaged, the data goes before the package because removing the package ends this process.
    /// </summary>
    public IReadOnlyList<UninstallStep> Steps(UninstallAnswer answer)
    {
        if (answer == UninstallAnswer.Cancel)
        {
            return [];
        }

        UninstallStep[] rest = DataGoesWithPackage
            ? [UninstallStep.DeleteDataNow, UninstallStep.RemovePackage]
            : answer == UninstallAnswer.DeleteData && FoldersToDelete.Count > 0
                ? [UninstallStep.StartDataPurge, UninstallStep.OpenInstalledApps]
                : [UninstallStep.OpenInstalledApps];
        return [UninstallStep.OpenSurvey, UninstallStep.Close, UninstallStep.RemoveAutostart, .. rest];
    }

    /// <summary>Windows Settings › Apps › Installed apps.</summary>
    public static readonly Uri InstalledApps = new("ms-settings:appsfeatures");

    /// <summary>The calling package's own page in Installed apps, with its Uninstall button.</summary>
    public static readonly Uri OwnAppPage = new("ms-settings:appsfeatures-app");

    /// <summary>
    /// The plan for this install.
    /// </summary>
    /// <param name="packaged">Whether the process runs with package identity.</param>
    /// <param name="roamingRoot"><c>%APPDATA%</c>.</param>
    /// <param name="localRoot"><c>%LOCALAPPDATA%</c>.</param>
    /// <param name="folderName">The app's folder name in both (<c>AppStateStore.FolderName</c>).</param>
    /// <param name="version">The running version, for the survey.</param>
    public static UninstallPlan Create(
        bool packaged,
        string? roamingRoot,
        string? localRoot,
        string folderName,
        string? version)
        => new(
            packaged ? UninstallRoute.RemovePackage : UninstallRoute.OpenInstalledApps,
            [.. DataFolders(roamingRoot, localRoot, folderName), .. Storage.DataFolders.Leftovers(roamingRoot, localRoot)],
            SurveyUrl(version),
            packaged ? OwnAppPage : InstalledApps);

    /// <summary>
    /// <c>https://themia.app/goodbye?v=&lt;version&gt;</c>, the version escaped. A missing version is
    /// still a survey worth opening, so it is sent as "unknown" rather than dropped.
    /// </summary>
    public static Uri SurveyUrl(string? version)
    {
        var v = string.IsNullOrWhiteSpace(version) ? "unknown" : version.Trim();
        return new Uri($"https://themia.app/goodbye?v={Uri.EscapeDataString(v)}");
    }

    /// <summary>
    /// The folders that hold the user's data, and nothing that is not provably one of them.
    /// <para>
    /// This list feeds a recursive delete, so it is built defensively: a root that is missing or
    /// not absolute (an environment with no profile), and a folder name that is empty, has a
    /// separator in it, or climbs out with "..", produce no entry at all. Deleting nothing is
    /// recoverable; deleting the wrong folder is not.
    /// </para>
    /// </summary>
    public static IReadOnlyList<string> DataFolders(string? roamingRoot, string? localRoot, string folderName)
    {
        if (string.IsNullOrWhiteSpace(folderName)
            || folderName.Trim() != folderName
            || folderName is "." or ".."
            || folderName.IndexOfAny(['\\', '/', ':']) >= 0
            || folderName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return [];
        }

        var folders = new List<string>();

        foreach (var root in new[] { roamingRoot, localRoot })
        {
            if (string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root))
            {
                continue;
            }

            var folder = Path.GetFullPath(Path.Combine(root, folderName));

            // The folder must sit directly in its root: anything else means the name was not what
            // it looked like.
            if (!string.Equals(Path.GetDirectoryName(folder), Path.GetFullPath(root).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!folders.Contains(folder, StringComparer.OrdinalIgnoreCase))
            {
                folders.Add(folder);
            }
        }

        return folders;
    }
}
