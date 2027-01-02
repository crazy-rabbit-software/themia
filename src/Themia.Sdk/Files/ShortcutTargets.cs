using System.Buffers.Binary;
using System.Text;

namespace Themia.Sdk;

/// <summary>
/// [S-25002] What a shortcut points to, read from the bytes of its own file ([MS-SHLLINK], and the <c>.url</c> text). Nothing is asked of
/// the shell and the target is never looked at, so one on a server that is gone costs nothing. Pure.
/// </summary>
public static class ShortcutTargets
{
    /// <summary>A shortcut file larger than this is none.</summary>
    public const int MostBytes = 1024 * 1024;

    private const int HeaderSize = 0x4C;

    private static readonly byte[] ClassId = [0x01, 0x14, 0x02, 0, 0, 0, 0, 0, 0xC0, 0, 0, 0, 0, 0, 0, 0x46];

    /// <summary>
    /// The path a <c>.lnk</c> names: the one it was made with, else its path with variables (<c>%windir%\…</c>, left as it is). Empty where it
    /// names none (a Store app, a Windows folder) or is damaged.
    /// </summary>
    /// <param name="file">The file's bytes.</param>
    /// <param name="ansi">Reads text in Windows' own code page; null: as Latin 1.</param>
    public static string Link(ReadOnlySpan<byte> file, Func<byte[], string>? ansi = null)
    {
        if (file.Length < HeaderSize || U32(file, 0) != HeaderSize || !file.Slice(4, 16).SequenceEqual(ClassId))
        {
            return string.Empty;
        }

        ansi ??= Encoding.Latin1.GetString;
        var flags = U32(file, 0x14);
        long at = HeaderSize;
        if ((flags & 0x01) != 0)
        {
            at += 2 + U16(file, at);
        }

        if ((flags & 0x02) != 0)
        {
            var size = U32(file, at);
            if (size >= 0x1C && at + size <= file.Length && (flags & 0x100) == 0 && Place(file.Slice((int)at, (int)size), ansi) is { Length: > 0 } path)
            {
                return path;
            }

            at += size;
        }

        // The name, the relative path, the folder it starts in, the arguments and the icon: each its length and its letters.
        for (var bit = 0x04u; bit <= 0x40; bit <<= 1)
        {
            if ((flags & bit) != 0)
            {
                at += 2 + (U16(file, at) * ((flags & 0x80) != 0 ? 2L : 1));
            }
        }

        // The blocks after them: the path with variables is one.
        while (U32(file, at) is var size and >= 8 && at + size <= file.Length)
        {
            if (U32(file, at + 4) == 0xA0000001 && size >= 0x314)
            {
                var block = file.Slice((int)at, (int)size);
                return Wide(block, 268) is { Length: > 0 } wide ? wide : ansi(Until0(block[8..268]));
            }

            at += size;
        }

        return string.Empty;
    }

    /// <summary>The address a <c>.url</c> opens (<c>https://…</c>, <c>steam://rungameid/…</c>), a file's as its path; empty where it names none.</summary>
    public static string Url(ReadOnlySpan<byte> file)
    {
        var text = file.StartsWith((byte[])[0xFF, 0xFE]) ? Encoding.Unicode.GetString(file[2..]) : Encoding.UTF8.GetString(file);
        var inside = false;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim().TrimStart('\uFEFF');
            if (line.StartsWith('['))
            {
                inside = line.Equals("[InternetShortcut]", StringComparison.OrdinalIgnoreCase);
            }
            else if (inside && line.StartsWith("URL=", StringComparison.OrdinalIgnoreCase))
            {
                var address = line[4..].Trim();
                return address.StartsWith("file:", StringComparison.OrdinalIgnoreCase) && Uri.TryCreate(address, UriKind.Absolute, out var uri) ? uri.LocalPath : address;
            }
        }

        return string.Empty;
    }

    /// <summary>The path a link's LinkInfo names: on a drive, or on a share.</summary>
    private static string Place(ReadOnlySpan<byte> info, Func<byte[], string> ansi)
    {
        var (header, flags) = (U32(info, 4), U32(info, 8));
        var wide = header >= 0x24;
        var suffix = wide && U32(info, 0x20) is var at and > 0 ? Wide(info, at) : Narrow(info, U32(info, 0x18), ansi);
        if ((flags & 1) != 0)
        {
            var start = wide && U32(info, 0x1C) is var from and > 0 ? Wide(info, from) : Narrow(info, U32(info, 0x10), ansi);
            return start.Length == 0 ? string.Empty : start + suffix;
        }

        if ((flags & 2) == 0 || U32(info, 0x14) is not (var net and > 0) || net >= info.Length)
        {
            return string.Empty;
        }

        var share = info[(int)net..];
        var named = U32(share, 8);
        var name = named > 0x14 && U32(share, 0x14) is var wideName and > 0 ? Wide(share, wideName) : Narrow(share, named, ansi);
        return name.Length == 0 ? string.Empty : suffix.Length == 0 ? name : name.TrimEnd('\\') + "\\" + suffix.TrimStart('\\');
    }

    private static string Wide(ReadOnlySpan<byte> from, long at)
    {
        if (at < 0 || at >= from.Length)
        {
            return string.Empty;
        }

        var text = new StringBuilder();
        for (var i = at; i + 1 < from.Length && U16(from, i) is var letter and not 0; i += 2)
        {
            text.Append((char)letter);
        }

        return text.ToString();
    }

    private static string Narrow(ReadOnlySpan<byte> from, long at, Func<byte[], string> ansi)
        => at <= 0 || at >= from.Length ? string.Empty : ansi(Until0(from[(int)at..]));

    private static byte[] Until0(ReadOnlySpan<byte> from) => (from.IndexOf((byte)0) is var end and >= 0 ? from[..end] : from).ToArray();

    /// <summary>A number of the file; 0 past its end.</summary>
    private static uint U32(ReadOnlySpan<byte> from, long at) => at >= 0 && at + 4 <= from.Length ? BinaryPrimitives.ReadUInt32LittleEndian(from[(int)at..]) : 0;

    private static ushort U16(ReadOnlySpan<byte> from, long at) => at >= 0 && at + 2 <= from.Length ? BinaryPrimitives.ReadUInt16LittleEndian(from[(int)at..]) : (ushort)0;
}
