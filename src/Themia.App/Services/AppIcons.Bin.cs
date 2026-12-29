using System.Runtime.InteropServices;
using Microsoft.Win32;
using Themia.Core.Diagnostics;
using Themia.Sdk;

namespace Themia.App.Services;

/// <summary>
/// [S-24771] The Recycle Bin's icon by how full Themia knows it to be. The shell's own answer follows a note Explorer keeps, and
/// brings up to date some time after the bin was emptied: asked at the change, it is still the full one.
/// </summary>
internal static partial class AppIcons
{
    /// <summary>The variants of the bin's icon: the names of its two icons in the registry.</summary>
    public const string BinEmpty = "empty";

    /// <inheritdoc cref="BinEmpty"/>
    public const string BinFull = "full";

    private const string BinIcons = @"CLSID\{645FF040-5081-101B-9F08-00AA002F954E}\DefaultIcon";

    /// <summary>The bin's icon of <paramref name="variant"/>, the user's own choice first (Windows' desktop icon settings); null when neither is there. On <see cref="IconThread"/>.</summary>
    private static unsafe Pixels? ExtractBin(string variant, int size)
    {
        if (BinIconAt(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\" + BinIcons, variant)
            is not { } at && (at = BinIconAt(Registry.ClassesRoot, BinIcons, variant).GetValueOrDefault()).File is null)
        {
            Log.Warn(Scope, $"Windows names no icon for the {variant} Recycle Bin; the shell's is taken");
            return null;
        }

        nint icon = 0;
        try
        {
            var hr = SHDefExtractIconW(Environment.ExpandEnvironmentVariables(at.File), at.Index, 0, &icon, null, (uint)size);
            if (hr != 0 || icon == 0)
            {
                Log.Warn(Scope, $"the {variant} Recycle Bin's icon could not be read (0x{hr:X8}); the shell's is taken");
                return null;
            }

            return ReadIcon(icon);
        }
        finally
        {
            if (icon != 0)
            {
                DestroyIcon(icon);
            }
        }
    }

    private static IconLocation? BinIconAt(RegistryKey root, string path, string variant)
    {
        try
        {
            using var key = root.OpenSubKey(path, writable: false);
            return IconLocation.Parse(key?.GetValue(variant) as string);
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            Log.Warn(Scope, "where the Recycle Bin's icons are could not be read", ex);
            return null;
        }
    }

    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static unsafe partial int SHDefExtractIconW(string file, int index, uint flags, nint* large, nint* small, uint size);
}
