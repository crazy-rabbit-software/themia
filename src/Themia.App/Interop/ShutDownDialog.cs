using System.Runtime.InteropServices;
using Themia.Core.Diagnostics;

namespace Themia.App.Interop;

/// <summary>
/// [S-23742] Windows' own "Shut Down Windows" dialog, which Alt+F4 opens on Explorer's desktop: <c>Shell.Application</c>'s
/// <c>ShutdownWindows</c>, called by its name (<c>IDispatch</c>), since its neighbour in the vtable suspends the PC. Windows shows the
/// dialog and does what is chosen there; nothing happens before that.
/// </summary>
internal static unsafe class ShutDownDialog
{
    private const string Scope = "desktop";
    private const string Method = "ShutdownWindows";
    private const ushort DispatchMethod = 1;

    private static readonly Guid ShellApplication = new("13709620-C279-11CE-A49E-444553540000");
    private static readonly Guid IidDispatch = new("00020400-0000-0000-C000-000000000046");

#if DEBUG
    /// <summary>[S-23200] A check's own in place of the dialog.</summary>
    public static Action? StandIn { get; set; }
#endif

    /// <summary>Open the dialog. UI thread; it is Explorer's and returns at once.</summary>
    public static void Show()
    {
#if DEBUG
        if (StandIn is { } standIn)
        {
            standIn();
            return;
        }
#endif
        using var shell = Create(out var id);
        if (shell.IsNull)
        {
            return;
        }

        var none = Guid.Empty;
        var arguments = default(Parameters);
        var invoke = (delegate* unmanaged[Stdcall]<nint, int, Guid*, uint, ushort, Parameters*, nint, nint, nint, int>)ComApi.Slot(shell.Pointer, 6);
        var hr = invoke(shell.Pointer, id, &none, 0, DispatchMethod, &arguments, 0, 0, 0);
        if (hr < 0)
        {
            Log.Warn(Scope, $"Windows' shut-down dialog did not open (0x{hr:X8})");
        }
    }

    /// <summary>Whether Windows has the dialog to open (asked, not opened).</summary>
    public static bool Available
    {
        get
        {
            using var shell = Create(out _);
            return !shell.IsNull;
        }
    }

    private static ComPtr Create(out int id)
    {
        id = 0;
        var hr = ComApi.Create(ShellApplication, IidDispatch, ComApi.ClsCtxInprocServer, out var made);
        if (hr < 0 || made == 0)
        {
            Log.Warn(Scope, $"no Shell.Application for the shut-down dialog (0x{hr:X8})");
            return default;
        }

        var shell = new ComPtr(made);
        var none = Guid.Empty;
        int found;
        fixed (char* name = Method)
        {
            var at = name;
            var ask = (delegate* unmanaged[Stdcall]<nint, Guid*, char**, uint, uint, int*, int>)ComApi.Slot(made, 5);
            hr = ask(made, &none, &at, 1, 0, &found);
        }

        if (hr < 0)
        {
            Log.Warn(Scope, $"Shell.Application has no {Method} (0x{hr:X8})");
            shell.Dispose();
            return default;
        }

        id = found;
        return shell;
    }

    /// <summary>DISPPARAMS: no argument.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct Parameters
    {
        public nint Arguments;
        public nint Names;
        public uint Count;
        public uint NamedCount;
    }
}
