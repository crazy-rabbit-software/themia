using Themia.App.Interop;
using Themia.App.Services.Files;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;

namespace Themia.App.Services;

/// <summary>
/// [S-21091] The display name of the app that owns a media session: its item in the Apps folder, which holds a packaged app and a
/// desktop app whose Start shortcut carries the id alike. An app Windows has no such item for has no name here. Asked once per
/// app: a player's name does not change while it plays. Safe on any thread.
/// </summary>
internal static class MediaPlayerNames
{
    private const string Scope = "music";

    private static readonly Lock Gate = new();
    private static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The name of the app with <paramref name="appId"/> (untrusted: <see cref="CardOpen.App"/> checks it), or empty.</summary>
    public static string Of(string appId)
    {
        if (CardOpen.App(appId) is null)
        {
            return string.Empty;
        }

        lock (Gate)
        {
            if (Names.TryGetValue(appId, out var known))
            {
                return known;
            }
        }

        var name = Read(appId);
        lock (Gate)
        {
            return Names[appId] = name;
        }
    }

    private static unsafe string Read(string appId)
    {
        using var apartment = ComApi.Apartment.Enter(ComApi.MultiThreaded);
        var iid = DragDropInterop.IidShellItem;
        nint item = 0;
        var hr = DragDropInterop.SHCreateItemFromParsingName(LaunchTargets.ShellPrefix + LaunchTargets.AppsFolderName + @"\" + appId.Trim(), 0, &iid, &item);
        if (hr < 0 || item == 0)
        {
            Log.Debug(Scope, $"the player has no item in the Apps folder (0x{hr:X8})");
            return string.Empty;
        }

        using var owned = new ComPtr(item);
        return AppNames.Sanitize(DragDropInterop.NameOf(item)) ?? string.Empty;
    }
}
