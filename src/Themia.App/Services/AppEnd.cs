using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Themia.Core.Diagnostics;

namespace Themia.App.Services;

/// <summary>
/// [S-25167] The one way the process ends from its UI thread. WinUI waits on its way out for its own work in the background, and one that began as the
/// last widgets went may never end: Themia stood in Task Manager with no window then, held its folder from an update and ended no check. Everything is
/// saved by now, so the process ends by itself where WinUI does not.
/// </summary>
internal static partial class AppEnd
{
    private const string Scope = "exit";

    /// <summary>Many times what WinUI takes where it ends.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>End <paramref name="app"/> with <see cref="Environment.ExitCode"/>.</summary>
    public static void Exit(Application app)
    {
        // A thread of its own, in the background: it holds nobody up where all goes well.
        new Thread(static () =>
        {
            Thread.Sleep(Patience);
            Log.Warn(Scope, $"WinUI had not ended after {Patience.TotalSeconds:0} s: the process ends itself");

            // Not Environment.Exit, which waits for the same thread. What it would have done on its way is done here ([S-5504]).
            Interop.DesktopIcons.RestoreIfHidden();
            _ = TerminateProcess(-1, (uint)Environment.ExitCode); // ignore: this process has every right to itself, and nothing follows
        })
        { IsBackground = true, Name = "Themia exit" }.Start();
        app.Exit();
    }

    /// <summary><c>-1</c> is the calling process.</summary>
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool TerminateProcess(nint process, uint exitCode);
}
