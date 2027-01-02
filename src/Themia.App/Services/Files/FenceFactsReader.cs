using System.Runtime.InteropServices;
using Themia.Core.Diagnostics;
using Themia.Core.Files;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Services.Files;

/// <summary>
/// [S-25001] [S-25002] The sizes, days and shortcut targets the fences' rules ask for, read from the desktop's own folder: never from a
/// network path, never by asking a target, and no file in the cloud alone is opened. What can't be read stays unknown.
/// One read at a time.
/// </summary>
internal sealed class FenceFactsReader
{
    /// <summary>The targets read, each for as long as its shortcut file is the same.</summary>
    private Dictionary<string, (DateTime Changed, long Size, string Target)> _targets = new(StringComparer.OrdinalIgnoreCase);

    /// <summary><paramref name="items"/>, each with what is known of it.</summary>
    public IReadOnlyList<DesktopItem> Read(IReadOnlyList<DesktopItem> items)
    {
        var (now, zone) = (DateTime.UtcNow, TimeZoneInfo.Local);
        var kept = new Dictionary<string, (DateTime, long, string)>(StringComparer.OrdinalIgnoreCase);
        IReadOnlyList<DesktopItem> read = [.. items.Select(item => item with { Facts = Of(item, now, zone, kept) })];
        _targets = kept;
        return read;
    }

    /// <summary>What is known of one file that is not on the desktop yet (a drag's).</summary>
    public static DesktopItem Read(DesktopItem item) => item with { Facts = new FenceFactsReader().Of(item, DateTime.UtcNow, TimeZoneInfo.Local, []) };

    private FenceFacts? Of(DesktopItem item, DateTime now, TimeZoneInfo zone, Dictionary<string, (DateTime, long, string)> kept)
    {
        var place = LaunchTargets.Classify(item.Key);
        if (item.Kind == DesktopItemKind.ShellItem || place.Kind != LaunchKind.LocalPath || !LaunchTargets.MayProbe(place))
        {
            return null;
        }

        try
        {
            FileSystemInfo info = item.Kind == DesktopItemKind.Folder ? new DirectoryInfo(item.Key) : new FileInfo(item.Key);
            if (!info.Exists)
            {
                return null;
            }

            var size = info is FileInfo file ? file.Length : 0;
            return new FenceFacts(
                item.Kind == DesktopItemKind.File ? size : FenceFacts.None,
                FenceRules.DaysAgo(info.CreationTimeUtc, now, zone),
                FenceRules.DaysAgo(info.LastWriteTimeUtc, now, zone),
                item.Kind == DesktopItemKind.Shortcut ? Target(info, size, kept) : string.Empty);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.Security.SecurityException)
        {
            Log.Debug("desktop-items", $"a desktop item could not be read for a fence's rules ({ex.GetType().Name})");
            return null;
        }
    }

    /// <summary>[S-25002] Where a shortcut points; null where its file can't be read now.</summary>
    private string? Target(FileSystemInfo link, long size, Dictionary<string, (DateTime, long, string)> kept)
    {
        if (_targets.TryGetValue(link.FullName, out var known) && known.Changed == link.LastWriteTimeUtc && known.Size == size)
        {
            kept[link.FullName] = known;
            return known.Target;
        }

        if (CloudBadges.WouldDownload((int)link.Attributes))
        {
            return null;
        }

        var target = string.Empty;
        if (size <= ShortcutTargets.MostBytes)
        {
            try
            {
                using var stream = new FileStream(link.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                var bytes = new byte[size];
                var length = stream.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
                target = link.Extension.Equals(".url", StringComparison.OrdinalIgnoreCase)
                    ? ShortcutTargets.Url(bytes.AsSpan(0, length))
                    : Environment.ExpandEnvironmentVariables(ShortcutTargets.Link(bytes.AsSpan(0, length), Ansi));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Debug("desktop-items", $"a desktop shortcut could not be read for a fence's rules ({ex.GetType().Name})");
                return null;
            }
        }

        kept[link.FullName] = (link.LastWriteTimeUtc, size, target);
        return target;
    }

    /// <summary>Text in Windows' own code page.</summary>
    private static string Ansi(byte[] text)
    {
        var held = GCHandle.Alloc(text, GCHandleType.Pinned);
        try
        {
            return Marshal.PtrToStringAnsi(held.AddrOfPinnedObject(), text.Length);
        }
        finally
        {
            held.Free();
        }
    }
}
