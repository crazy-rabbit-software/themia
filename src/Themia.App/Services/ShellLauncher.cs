using System.Diagnostics;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;

namespace Themia.App.Services;

/// <summary>
/// The one place in this app that opens anything.
/// <para>
/// The launcher widgets — apps, shortcuts, search, and the clipboard's copy-back — all come through
/// here, and that is the entire security design. A widget layer that sits under every window and
/// opens whatever a config file names is a persistence and execution primitive; the only way that
/// is defensible is if there is exactly one function deciding what may be opened, one rule it
/// enforces, and no second path anywhere that skips it.
/// </para>
/// <para>
/// Two properties hold on every path out of this file:
/// </para>
/// <list type="bullet">
/// <item>
/// <b>Nothing is ever a command line.</b> The target goes into <see cref="ProcessStartInfo.FileName"/>
/// with <see cref="ProcessStartInfo.UseShellExecute"/> set. There is no string being concatenated, so there is
/// nothing for a quote, an ampersand or a caret in a config file to escape out of.
/// <see cref="ProcessStartInfo.Arguments"/> is set by one caller alone, <see cref="OpenProgram"/> ([S-24970]): for an
/// <c>.exe</c> only, which no shell reads, with what the user typed for it in the settings.
/// </item>
/// <item>
/// <b>Nothing is opened that was not classified.</b> <see cref="LaunchTargets.Classify"/> is a pure
/// allow list of four shapes — an http/https URL, a fully qualified local or UNC path, a
/// <c>shell:</c> name and a Windows Settings page (<c>ms-settings:</c>, [S-9514]) — and it runs on the literal string that is about to be launched, not on an
/// earlier version of it.
/// </item>
/// </list>
/// <para>
/// A local path is also checked for <i>existence</i> here, which the pure rule cannot do. That is
/// not security — a path that exists can still be anything — it is honesty: a broken shortcut says
/// so in the log instead of producing a shell error box over the desktop.
/// </para>
/// </summary>
internal static class ShellLauncher
{
    private const string Scope = "launcher";

    /// <summary>[S-25088] The shell took something to open, or an app was brought to the front. On whichever thread asked.</summary>
    public static event Action? Opened;

    /// <summary>[S-25088] <see cref="Opened"/>, from what opens an item by a way of its own.</summary>
    internal static void SayOpened() => Opened?.Invoke();

    /// <summary>ERROR_CANCELLED: the user said no to a prompt of Windows'.</summary>
    private const int ErrorCancelled = 1223;

    /// <summary>
    /// Open a target, or say why not. Never throws: this is called from a click handler on a
    /// surface that must stay up.
    /// </summary>
    public static LaunchOutcome Open(string? target) => Open(target, out _);

    /// <summary>
    /// [S-1407] <see cref="Open(string?)"/>, also saying which process the shell started — what an
    /// app layout needs to tell the window it opened from the rest. 0 when the shell handed none back
    /// (a URL opening in a running browser, a single-instance app passing the request on).
    /// </summary>
    public static LaunchOutcome Open(string? target, out int processId)
    {
        processId = 0;
        var classified = LaunchTargets.Classify(target);

        if (!classified.IsValid)
        {
            // Loud, because a refusal is either a typo the user needs to see or a config that has
            // been edited by something other than the user.
            Log.Warn(Scope, $"refused to open '{Excerpt(target)}': {classified.Refusal}");
            return LaunchOutcome.Refused;
        }

        if (classified.Kind == LaunchKind.LocalPath && !Exists(classified.Value))
        {
            Log.Warn(Scope, $"'{classified.Value}' is not there any more");
            return LaunchOutcome.Missing;
        }

        return Launch(classified.Value, out processId);
    }

    /// <summary>
    /// [S-24970] Open what a double-click on the empty desktop opens: <paramref name="target"/> as <see cref="Open(string?)"/> does,
    /// and a program (<see cref="LaunchTargets.IsProgram"/>) with <paramref name="arguments"/>. For anything else they are left out.
    /// </summary>
    public static LaunchOutcome OpenProgram(string? target, string? arguments)
    {
        if (string.IsNullOrWhiteSpace(arguments) || !LaunchTargets.IsProgram(target))
        {
            return Open(target);
        }

        if (LaunchTargets.ArgumentsRefusal(arguments) is var refusal and not LaunchRefusal.None)
        {
            Log.Warn(Scope, $"refused the arguments of '{Excerpt(target)}': {refusal}");
            return LaunchOutcome.Refused;
        }

        var program = LaunchTargets.Classify(target).Value;
        if (!Exists(program))
        {
            Log.Warn(Scope, $"'{program}' is not there any more");
            return LaunchOutcome.Missing;
        }

        return Launch(program, out _, arguments.Trim());
    }

    /// <summary>
    /// Open the folder a file lives in, for the "show me where this is" action. Goes through the
    /// same classification as everything else — the parent of a validated path is still a path from
    /// a config file.
    /// </summary>
    public static LaunchOutcome OpenContainingFolder(string? target)
    {
        var classified = LaunchTargets.Classify(target);

        if (!classified.IsValid || classified.Kind != LaunchKind.LocalPath)
        {
            Log.Warn(Scope, $"refused to reveal '{Excerpt(target)}': {classified.Refusal}");
            return LaunchOutcome.Refused;
        }

        string? parent;

        try
        {
            parent = Directory.Exists(classified.Value)
                ? classified.Value
                : Path.GetDirectoryName(classified.Value);
        }
        catch (Exception ex) when (ex is ArgumentException or PathTooLongException)
        {
            Log.Warn(Scope, $"could not work out the folder holding '{classified.Value}'", ex);
            return LaunchOutcome.Refused;
        }

        // Re-classified rather than trusted: GetDirectoryName is string surgery, and its result has
        // not been through the rule.
        return Open(parent);
    }

    /// <summary>
    /// [S-547] Open a mail link: a provider's https web link, an <c>ms-outlook://emails/…</c> deep
    /// link or a <c>mailto:</c>. A second allow list beside <see cref="LaunchTargets"/> rather than a
    /// widening of it: these two schemes are right for a message and wrong for a shortcut, so they
    /// are accepted here and nowhere else. <see cref="Themia.Core.Mail.MailLinks.IsLaunchable"/> is
    /// checked on the literal string about to be launched.
    /// </summary>
    public static LaunchOutcome OpenMailLink(string? link)
    {
        if (!Themia.Core.Mail.MailLinks.IsLaunchable(link))
        {
            Log.Warn(Scope, $"refused to open mail link '{Excerpt(link)}'");
            return LaunchOutcome.Refused;
        }

        return Launch(link!);
    }

    /// <summary>
    /// [S-1268] Open a calendar event: a provider's https page or an <c>ms-outlook://events/…</c>
    /// deep link, both made by <see cref="Themia.Core.Office.CalendarLinks"/>, which is also the gate
    /// re-applied to the literal string here. Its own allow list, like mail links.
    /// </summary>
    public static LaunchOutcome OpenCalendarLink(string? link)
    {
        if (!Themia.Core.Office.CalendarLinks.IsLaunchable(link))
        {
            Log.Warn(Scope, $"refused to open calendar link '{Excerpt(link)}'");
            return LaunchOutcome.Refused;
        }

        return Launch(link!);
    }

    /// <summary>
    /// [S-4822] Join an online meeting: an http(s), <c>msteams:</c> or <c>zoommtg:</c> link made by
    /// <see cref="Themia.Core.Office.MeetingLinks"/>, whose gate is re-applied to the literal string.
    /// The default handler opens it (Teams or Zoom when installed, else the browser). Its own allow
    /// list, like mail and calendar links.
    /// </summary>
    public static LaunchOutcome OpenMeetingLink(string? link)
    {
        if (!Themia.Core.Office.MeetingLinks.IsLaunchable(link))
        {
            Log.Warn(Scope, $"refused to open meeting link '{Excerpt(link)}'");
            return LaunchOutcome.Refused;
        }

        return Launch(link!);
    }

    /// <summary>
    /// [S-547] / [S-1268] Whether Outlook for Windows' <c>ms-outlook:</c> protocol is registered, so
    /// mail and calendar items can hand off to it. Read once per run: installing Outlook mid-session
    /// is rare, and the registry is not worth asking on every click.
    /// </summary>
    public static bool OutlookInstalled => OutlookProtocol.Value;

    /// <summary>[S-24872] Whether a mail app takes <c>mid:</c> links (Thunderbird does), read once per run as <see cref="OutlookInstalled"/> is.</summary>
    public static bool MailAppFinds => MessageProtocol.Value;

    private static readonly Lazy<bool> OutlookProtocol = new(() => Registered(Themia.Core.Mail.MailLinks.OutlookScheme));

    private static readonly Lazy<bool> MessageProtocol = new(() => Registered(Themia.Core.Mail.MailLinks.MessageScheme));

    private static bool Registered(string scheme)
    {
        try
        {
            using var key = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(scheme);
            return key is not null;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            Log.Warn(Scope, $"could not tell whether a program takes {scheme}: links; doing without", ex);
            return false;
        }
    }

    /// <summary>
    /// [S-587] Write to, call or message a contact: a <c>mailto:</c>, <c>tel:</c> or <c>sms:</c> built
    /// by <see cref="Themia.Core.Office.ContactLinks"/> from the contact's own address or number, which
    /// refuses anything but a plain one. Like mail links, a separate allow list rather than a widening
    /// of <see cref="LaunchTargets"/>: right for a person, wrong for a shortcut.
    /// </summary>
    public static LaunchOutcome OpenContactLink(Themia.Core.Office.ContactLinkKind kind, string? value)
    {
        if (Themia.Core.Office.ContactLinks.Build(kind, value) is not { } link)
        {
            Log.Warn(Scope, $"refused to open a {kind} link for '{Excerpt(value)}'");
            return LaunchOutcome.Refused;
        }

        return Launch(link);
    }

    /// <summary>
    /// Open a page of Windows Settings (<c>ms-settings:</c>). Its own allow list, like mail
    /// links: the pages are fixed URIs in code, and the scheme is checked on the literal string.
    /// </summary>
    public static LaunchOutcome OpenWindowsSettings(Uri page)
    {
        ArgumentNullException.ThrowIfNull(page);

        if (!string.Equals(page.Scheme, "ms-settings", StringComparison.OrdinalIgnoreCase))
        {
            Log.Warn(Scope, $"refused to open '{Excerpt(page.OriginalString)}' as a Settings page");
            return LaunchOutcome.Refused;
        }

        return Launch(page.OriginalString);
    }

    /// <summary>Open a page of the Microsoft Store app: Themia's rating ([S-24709]) or its start ([S-24776]), no other.</summary>
    public static LaunchOutcome OpenStore(Uri page)
    {
        if (page != Themia.Core.Settings.AboutLinks.Rate && page != Themia.Core.Settings.AboutLinks.Store)
        {
            Log.Warn(Scope, $"refused to open '{Excerpt(page.OriginalString)}' in the Microsoft Store");
            return LaunchOutcome.Refused;
        }

        return Launch(page.OriginalString);
    }

    /// <summary>
    /// [S-4406] Start an app by its AppUserModelID, as its Apps-folder item: a packaged app and a Start
    /// menu desktop app alike. Its own allow list (<see cref="NotificationRules.AppTarget"/>), checked on
    /// the literal string, because an AUMID is not a shell name (it carries <c>!</c> and <c>\</c>).
    /// </summary>
    public static LaunchOutcome OpenApp(string? appUserModelId)
    {
        if (NotificationRules.AppTarget(appUserModelId) is not { } target)
        {
            Log.Warn(Scope, $"refused to open '{Excerpt(appUserModelId)}' as an app");
            return LaunchOutcome.Refused;
        }

        return Launch(target);
    }

    /// <summary>
    /// [S-2000] Open what a click on a widget's card opens. Each kind keeps its own gate, applied
    /// again to the literal value: a target is <see cref="LaunchTargets"/>'s ([S-2002]), a Settings
    /// page must still be a plain page name, an app id must still pass <see cref="CardOpen.App"/>.
    /// [S-2003] A desktop app that is running already (the player whose session it is) is brought
    /// to the front, window and all: its Start entry would open a second window, or nothing.
    /// </summary>
    public static LaunchOutcome OpenCard(CardOpen open)
    {
        ArgumentNullException.ThrowIfNull(open);

        switch (open.Kind)
        {
            case CardOpenKind.Target:
                return Open(open.Value);

            case CardOpenKind.Settings:
                if (!open.Value.StartsWith(CardOpen.SettingsScheme, StringComparison.Ordinal)
                    || CardOpen.Settings(open.Value[CardOpen.SettingsScheme.Length..]) is null
                    || !Uri.TryCreate(open.Value, UriKind.Absolute, out var page))
                {
                    Log.Warn(Scope, $"refused to open '{Excerpt(open.Value)}' as a Settings page");
                    return LaunchOutcome.Refused;
                }

                return OpenWindowsSettings(page);

            case CardOpenKind.App:
                if (CardOpen.App(open.Value) is not { Kind: CardOpenKind.App } app)
                {
                    Log.Warn(Scope, $"refused to open '{Excerpt(open.Value)}' as an app");
                    return LaunchOutcome.Refused;
                }

                return BringForward(ProcessName(app.Value)) ? LaunchOutcome.Opened : OpenApp(app.Value);

            default:
                Log.Warn(Scope, $"refused a card target of unknown kind {open.Kind}");
                return LaunchOutcome.Refused;
        }
    }

    /// <summary>The process a desktop app's id names (<c>Spotify.exe</c> → <c>Spotify</c>).</summary>
    private static string ProcessName(string appId)
        => appId.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && appId.Length > 4 ? appId[..^4] : appId;

    /// <summary>
    /// Bring the visible main window of a running process of this name to the front. False when
    /// there is none, so the caller opens the app instead.
    /// </summary>
    private static bool BringForward(string processName)
    {
        Process[] processes;

        try
        {
            processes = Process.GetProcessesByName(processName);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            Log.Warn(Scope, $"could not list processes named '{processName}'", ex);
            return false;
        }

        try
        {
            foreach (var process in processes)
            {
                nint window;

                try
                {
                    window = process.MainWindowHandle;
                }
                catch (InvalidOperationException)
                {
                    continue; // ignore: the process exited while the list was walked
                }

                if (window == 0 || !Themia.App.Interop.Win32.IsWindowVisible(window))
                {
                    continue;
                }

                if (Themia.App.Interop.Win32.IsIconic(window))
                {
                    _ = Themia.App.Interop.Win32.ShowWindow(window, SwRestore);
                }

                // The click that asked for this is input this process received, which is what lets
                // it hand the foreground on.
                if (Themia.App.Interop.Win32.SetForegroundWindow(window))
                {
                    SayOpened();
                    return true;
                }

                Log.Warn(Scope, $"Windows would not bring '{processName}' to the front");
                return false;
            }

            return false;
        }
        finally
        {
            foreach (var process in processes)
            {
                process.Dispose();
            }
        }
    }

    private const int SwRestore = 9;

    /// <summary>
    /// [S-4661] Eject a drive with the shell's own verb on its root — what Explorer's "Eject" runs (and
    /// Karpo's): Windows flushes the volume, tells whatever still has it open, and says how it went
    /// in its own notice, so nothing here claims an outcome. Only a drive root is accepted
    /// (<see cref="DiskRules.Root"/>). Runs on the pool: the verb flushes before it returns.
    /// </summary>
    public static void Eject(string? root)
    {
        if (DiskRules.Root(root) is not { } drive)
        {
            Log.Warn(Scope, $"refused to eject '{Excerpt(root)}': not a drive");
            return;
        }

        _ = Task.Run(() =>
        {
            try
            {
                using var process = Process.Start(new ProcessStartInfo { FileName = drive, Verb = "eject", UseShellExecute = true });
                Log.Info(Scope, $"asked the shell to eject {drive}");
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
            {
                Log.Warn(Scope, $"the shell would not eject {drive}", ex);
            }
            catch (Exception ex)
            {
                // A pool thread: nothing may escape it.
                Log.Error(Scope, $"ejecting {drive} threw", ex);
            }
        });
    }

    /// <summary>
    /// The shell call itself, and the only one in the app.
    /// </summary>
    private static LaunchOutcome Launch(string value) => Launch(value, out _);

    /// <inheritdoc cref="Launch(string)"/>
    private static LaunchOutcome Launch(string value, out int processId, string arguments = "")
    {
        processId = 0;

        try
        {
            // using: ShellExecute hands back a process handle even when nothing waits on it, and a
            // surface that lives for weeks leaks one per click without this.
            //
            // Arguments for a program of the user's alone (OpenProgram): a string of their own beside the
            // file's, never one with it. Everything else is ShellExecuteW's "open" verb on one string.
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = value,
                Arguments = arguments,
                WorkingDirectory = LaunchTargets.StartFolder(value),
                UseShellExecute = true,
            });

            processId = ProcessIdOf(process);
            SayOpened();
            return LaunchOutcome.Opened;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception
            or InvalidOperationException
            or IOException
            or ObjectDisposedException)
        {
            // No association, a cancelled elevation prompt, an unreachable share. The desktop stays
            // up and the log says why nothing opened.
            Log.Warn(Scope, $"the shell would not open '{value}'", ex);
            return ex is System.ComponentModel.Win32Exception { NativeErrorCode: ErrorCancelled } ? LaunchOutcome.Cancelled : LaunchOutcome.Failed;
        }
    }

    /// <summary>The started process's id, or 0 when there is none (or it already ended).</summary>
    private static int ProcessIdOf(Process? process)
    {
        if (process is null)
        {
            return 0;
        }

        try
        {
            return process.Id;
        }
        catch (InvalidOperationException)
        {
            // ignore: the shell handed back a handle to a process that has already exited (a
            // launcher stub); the layout then finds the window by its exe.
            return 0;
        }
    }

    /// <summary>
    /// Whether a validated path names something that is there. Answers false rather than throwing:
    /// an unreachable network share throws from both of these.
    /// </summary>
    private static bool Exists(string path)
    {
        try
        {
            return File.Exists(path) || Directory.Exists(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Debug(Scope, $"could not tell whether '{path}' exists: {ex.Message}");

            // Unknown, not absent. Let the shell be the one to fail, rather than refusing something
            // that is merely slow to answer.
            return true;
        }
    }

    /// <summary>
    /// A refused target, short enough to log. The whole of a rejected string is exactly the thing
    /// not worth pasting into a log file at full length.
    /// </summary>
    private static string Excerpt(string? raw)
    {
        var value = (raw ?? string.Empty).Trim();

        if (value.Length <= 120)
        {
            return value.ReplaceLineEndings(" ");
        }

        return string.Concat(value.AsSpan(0, 120).ToString().ReplaceLineEndings(" "), "…");
    }
}

/// <summary>The launcher as a widget asks for it (<see cref="IWidgetHost.Launcher"/>): every call is <see cref="ShellLauncher"/>'s.</summary>
internal sealed class HostLauncher : IShellLauncher
{
    public static HostLauncher Instance { get; } = new();

    private HostLauncher()
    {
    }

    public bool OutlookInstalled => ShellLauncher.OutlookInstalled;

    public LaunchOutcome Open(string? target) => ShellLauncher.Open(target);

    public LaunchOutcome OpenContainingFolder(string? target) => ShellLauncher.OpenContainingFolder(target);

    public LaunchOutcome OpenMailLink(string? link) => ShellLauncher.OpenMailLink(link);

    public LaunchOutcome OpenCalendarLink(string? link) => ShellLauncher.OpenCalendarLink(link);

    public LaunchOutcome OpenMeetingLink(string? link) => ShellLauncher.OpenMeetingLink(link);

    public LaunchOutcome OpenContactLink(Themia.Core.Office.ContactLinkKind kind, string? value) => ShellLauncher.OpenContactLink(kind, value);

    public LaunchOutcome OpenWindowsSettings(Uri page) => ShellLauncher.OpenWindowsSettings(page);

    public LaunchOutcome OpenApp(string? appUserModelId) => ShellLauncher.OpenApp(appUserModelId);

    public LaunchOutcome OpenCard(CardOpen open) => ShellLauncher.OpenCard(open);

    public void Eject(string? root) => ShellLauncher.Eject(root);
}
