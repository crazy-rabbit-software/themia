using System.Buffers.Binary;
using System.Text;
using Themia.Core.Widgets;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-5597] One item in the Recycle Bin as the bin itself records it: where it was deleted from (its whole original
/// path) and when. <paramref name="Id"/> is how the host finds it again (the recycled copy's path, <c>$R…</c>). [S-21690] Its
/// size as recorded, and whether it is a folder.
/// </summary>
public sealed record RecycledItem(string Id, string OriginalPath, DateTimeOffset DeletedAt, long Size = 0, bool IsFolder = false)
{
    /// <summary>[S-21690] The item as a widget shows it: its name and the name of the folder it was in, a drive's root as its letter.</summary>
    public RecycleBinItem Shown()
    {
        var path = Path.TrimEndingDirectorySeparator(OriginalPath);
        var parent = Path.GetDirectoryName(path) ?? string.Empty;
        var folder = Path.GetFileName(parent);
        return new RecycleBinItem(Id, Path.GetFileName(path), folder.Length > 0 ? folder : Path.TrimEndingDirectorySeparator(parent).TrimEnd('\\'), Size, DeletedAt, IsFolder);
    }
}

/// <summary>
/// [S-21690] How long the bin is left alone after it was listed, while it keeps changing: four times what the listing took, so a
/// large bin under a long delete is read a fifth of the time at most, and never sooner than a second nor later than half a minute.
/// </summary>
public static class RecycleBinPace
{
    public static readonly TimeSpan Least = TimeSpan.FromSeconds(1);

    public static readonly TimeSpan Most = TimeSpan.FromSeconds(30);

    public static TimeSpan Pause(TimeSpan took) => took * 4 is var pause && pause < Least ? Least : pause > Most ? Most : pause;
}

/// <summary>
/// [S-5597] The Recycle Bin's own record of a recycled item: the <c>$I…</c> file beside its <c>$R…</c> copy in
/// <c>$Recycle.Bin\&lt;SID&gt;</c>. Version 1 (Windows Vista to 8.1): the version, the size, the deletion time (a
/// FILETIME) and the original path in 260 UTF-16 characters; version 2 (Windows 10 and later): the same, the path's
/// length in characters (its null included) before the path. Read at a trust boundary: anything else is refused (null).
/// </summary>
public static class RecycleBinInfo
{
    /// <summary>[S-5597] The <c>$I</c> name for a recycled copy's <c>$R</c> path, or null where it is not one.</summary>
    public static string? InfoPathOf(string recycledPath)
    {
        ArgumentNullException.ThrowIfNull(recycledPath);
        var name = Path.GetFileName(recycledPath);
        if (name.Length < 3 || !name.StartsWith("$R", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var folder = Path.GetDirectoryName(recycledPath);
        return folder is null ? null : Path.Combine(folder, "$I" + name[2..]);
    }

    /// <summary>[S-5597] [S-21690] The original path, the deletion time and the size a <c>$I</c> file holds; null where it is not one. A size below zero is none.</summary>
    public static (string OriginalPath, DateTimeOffset DeletedAt, long Size)? Parse(ReadOnlySpan<byte> info)
    {
        const int Header = 24;
        if (info.Length < Header)
        {
            return null;
        }

        var version = BinaryPrimitives.ReadInt64LittleEndian(info);
        var size = Math.Max(0, BinaryPrimitives.ReadInt64LittleEndian(info[8..]));
        var fileTime = BinaryPrimitives.ReadInt64LittleEndian(info[16..]);
        if (fileTime <= 0 || fileTime > DateTime.MaxValue.ToFileTimeUtc())
        {
            return null;
        }

        ReadOnlySpan<byte> path;
        switch (version)
        {
            case 1:
                if (info.Length < Header + 520)
                {
                    return null;
                }

                path = info.Slice(Header, 520);
                break;
            case 2:
                if (info.Length < Header + 4)
                {
                    return null;
                }

                var chars = BinaryPrimitives.ReadInt32LittleEndian(info[Header..]);
                if (chars <= 1 || chars > 32_768 || info.Length < Header + 4 + (chars * 2))
                {
                    return null;
                }

                path = info.Slice(Header + 4, chars * 2);
                break;
            default:
                return null;
        }

        var text = Encoding.Unicode.GetString(path);
        var end = text.IndexOf('\0', StringComparison.Ordinal);
        var original = end >= 0 ? text[..end] : text;
        if (original.Length < 3 || !Path.IsPathFullyQualified(original) || original.Any(char.IsControl))
        {
            return null;
        }

        return (original, new DateTimeOffset(DateTime.FromFileTimeUtc(fileTime), TimeSpan.Zero), size);
    }
}
