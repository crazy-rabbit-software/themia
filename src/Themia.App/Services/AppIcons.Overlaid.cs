using System.Runtime.InteropServices;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Diagnostics;
using Themia.Sdk;
using Themia.App.Interop;

namespace Themia.App.Services;

/// <summary>
/// [S-5512] A desktop item's icon as Explorer's desktop draws it: the system image list's image with
/// the item's overlay (a share, a sync engine's state) composed by the image list itself, never the
/// shortcut arrow (WR-104, <see cref="DesktopIconOverlay"/>). <c>IShellItemImageFactory</c> (the rest of
/// this class) draws no overlay, so the desktop's items come here. One extraction at a time with every
/// other icon ([S-1324]).
/// </summary>
internal static partial class AppIcons
{
    private const uint ShgfiIcon = 0x000000100;
    private const uint ShgfiSysIconIndex = 0x000004000;
    private const uint ShgfiPidl = 0x000000008;
    private const uint ShgfiUseFileAttributes = 0x000000010;
    private const uint ShgfiOverlayIndex = 0x000000040;
    private const uint FileAttributeDirectory = 0x10;
    private const uint FileAttributeNormal = 0x80;
    private const int ShilExtraLarge = 2;
    private const int ShilJumbo = 4;
    private const uint IldTransparent = 0x1;
    private const int IdoShgioiLink = 0x0FFFFFFE;
    private const int SlotGetIcon = 10; // IImageList: IUnknown (3) + Add .. Remove (7)
    private const int SlotGetOverlayImage = 30; // after GetItemFlags (29), the last but one

    /// <summary>[S-5512] The shortcut arrow's overlay number, asked of the system once (0: not asked yet); under <see cref="AppIcons.OneAtATime"/>.</summary>
    private static int _linkOverlay;

    /// <summary>IID_IImageList.</summary>
    private static readonly Guid ImageListIid = new("46EB5926-582E-4017-9FDF-E8998DAA0950");

    /// <summary>
    /// [S-5512] The icon of the desktop item <paramref name="key"/> at <paramref name="size"/> (physical)
    /// pixels, its overlay included unless that is the shortcut arrow; null when there is none (logged). A key
    /// the shell cannot parse gets its type's icon from <paramref name="name"/> (a folder's when
    /// <paramref name="kind"/> is one), with no overlay. [S-24771] <paramref name="bin"/>: the Recycle Bin's, empty or full, as Themia knows it.
    /// </summary>
    public static async Task<ImageSource?> LoadOverlaidAsync(string key, string name, DesktopItemKind kind, int size, string? bin = null)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        try
        {
            // Back on the caller's (UI) thread for the bitmap.
            var pixels = await ExtractOverlaidSerialisedAsync(key, name, kind, Math.Clamp(size, 16, 256), bin).ConfigureAwait(true);
            return pixels is null ? null : ToBitmap(pixels);
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "could not extract a desktop item's icon", ex);
            return null;
        }
    }

    /// <summary>
    /// [S-23741] The thumbnail of the file <paramref name="path"/> as Explorer's desktop shows it at <paramref name="size"/> (physical)
    /// pixels, the item's overlay (a sync engine's state, never the shortcut arrow) over it; null when it has none. Not cached. UI thread.
    /// </summary>
    public static async Task<ImageSource?> LoadPictureAsync(string path, int size)
    {
        try
        {
            if (await ExtractSerialisedAsync(path, Math.Clamp(size, 16, 256), ThumbnailOnly).ConfigureAwait(true) is not { } picture)
            {
                return null;
            }

            await OneAtATime.WaitAsync().ConfigureAwait(true);
            Pixels? overlay;
            try
            {
                overlay = await IconThread.RunAsync(() => ExtractOverlay(path)).ConfigureAwait(true);
            }
            finally
            {
                OneAtATime.Release();
            }

            if (overlay is not null && overlay.Width == overlay.Height)
            {
                var side = Math.Max(picture.Width, picture.Height);
                picture = new Pixels(side, side, DesktopIconOverlay.OnThumbnail(picture.Bgra, picture.Width, picture.Height, overlay.Bgra, overlay.Width));
            }

            return Contents(picture);
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "could not load a desktop item's thumbnail", ex);
            return null;
        }
    }

    /// <summary>[S-23741] The picture of the overlay the shell gives the file, alone; null when it has none or only the shortcut arrow.</summary>
    private static unsafe Pixels? ExtractOverlay(string path)
    {
        var list = default(ComPtr);
        nint icon = 0;
        try
        {
            var info = default(OverlaidFileInfo);
            fixed (char* at = path)
            {
                if (SHGetFileInfoW(at, 0, &info, (uint)sizeof(OverlaidFileInfo), ShgfiIcon | ShgfiSysIconIndex | ShgfiOverlayIndex) == 0)
                {
                    return null;
                }
            }

            if (info.Icon != 0)
            {
                DestroyIcon(info.Icon);
            }

            var overlay = DesktopIconOverlay.Drawn((info.IconIndex >> 24) & 0xFF, LinkOverlay());
            var iid = ImageListIid;
            nint got;
            if (overlay == 0 || SHGetImageList(ShilExtraLarge, &iid, &got) < 0 || got == 0)
            {
                return null;
            }

            using var overlays = new ComPtr(got);
            int image;
            var find = (delegate* unmanaged[Stdcall]<nint, int, int*, int>)ComApi.Slot(got, SlotGetOverlayImage);
            return find(got, overlay, &image) < 0 ? null : FromList(ShilExtraLarge, image, 0, ref list, ref icon);
        }
        finally
        {
            if (icon != 0)
            {
                DestroyIcon(icon);
            }

            list.Dispose();
        }
    }

    private static async Task<Pixels?> ExtractOverlaidSerialisedAsync(string key, string name, DesktopItemKind kind, int size, string? bin)
    {
        await OneAtATime.WaitAsync().ConfigureAwait(false);
        try
        {
            return await IconThread.RunAsync(() => (bin is null ? null : ExtractBin(bin, size)) ?? ExtractOverlaid(key, name, kind, size)).ConfigureAwait(false);
        }
        finally
        {
            OneAtATime.Release();
        }
    }

    private static unsafe Pixels? ExtractOverlaid(string key, string name, DesktopItemKind kind, int size)
    {
        var list = default(ComPtr);
        nint icon = 0;
        nint pidl = 0;

        try
        {
            var info = default(OverlaidFileInfo);
            uint attributesOut = 0;

            // The icon handle is only there because the overlay index needs it; it is destroyed below.
            var found = SHParseDisplayName(key, 0, &pidl, 0, &attributesOut) >= 0 && pidl != 0
                && SHGetFileInfoW((char*)pidl, 0, &info, (uint)sizeof(OverlaidFileInfo), ShgfiPidl | ShgfiIcon | ShgfiSysIconIndex | ShgfiOverlayIndex) != 0;

            if (!found)
            {
                // Not (or no longer) there: its type's icon, from the key's own file name (a shortcut keeps its .lnk).
                info = default;
                var typed = DesktopItemKeys.IsShellItem(key) ? name : Path.GetFileName(key.TrimEnd(Path.DirectorySeparatorChar));
                fixed (char* path = typed)
                {
                    var attributes = kind == DesktopItemKind.Folder ? FileAttributeDirectory : FileAttributeNormal;
                    if (SHGetFileInfoW(path, attributes, &info, (uint)sizeof(OverlaidFileInfo), ShgfiUseFileAttributes | ShgfiSysIconIndex) == 0)
                    {
                        return null;
                    }
                }
            }

            if (info.Icon != 0)
            {
                DestroyIcon(info.Icon);
            }

            var index = info.IconIndex & 0x00FFFFFF;
            // [S-5512] The shell's overlay, unless it is the shortcut arrow (WR-104).
            var overlay = DesktopIconOverlay.Drawn((info.IconIndex >> 24) & 0xFF, LinkOverlay());

            // [S-5563] [S-13016] The list that has the pixels: extra-large up to its side, jumbo above. The side is the
            // one the shell gave this process (48 at 100 %, 72 in a per-monitor aware process at 150 %), so it is measured.
            var extraLarge = Marked(ShilExtraLarge, index, overlay, ref list, ref icon);
            var side = extraLarge?.Width ?? DesktopIconPixels.ExtraLarge;
            if (extraLarge is not null && DesktopIconPixels.ListFor(size, side) == DesktopIconList.ExtraLarge)
            {
                return extraLarge;
            }

            var jumbo = Marked(ShilJumbo, index, overlay, ref list, ref icon);

            // An item with no large image comes back from the jumbo list as its extra-large image in a
            // corner of an empty square: the extra-large image, drawn up, is the icon then.
            return jumbo is null || DesktopIconPixels.HoldsOnlySmallImage(jumbo.Bgra, jumbo.Width, jumbo.Height, side)
                ? extraLarge ?? jumbo
                : jumbo;
        }
        finally
        {
            if (icon != 0)
            {
                DestroyIcon(icon);
            }

            list.Dispose();
            ComApi.Free(pidl);
        }
    }

    /// <summary>[S-25017] One image with its overlay, and where the overlay is: what the same image without it has otherwise.</summary>
    private static Pixels? Marked(int which, int index, int overlay, ref ComPtr list, ref nint icon)
    {
        var whole = FromList(which, index, overlay, ref list, ref icon);
        return whole is null || overlay == 0 || FromList(which, index, 0, ref list, ref icon) is not { } bare || (bare.Width, bare.Height) != (whole.Width, whole.Height)
            ? whole
            : whole with { Mark = Themia.Core.Widgets.IconTint.MarkOf(whole.Bgra, bare.Bgra) };
    }

    private const int ShilLarge = 0;
    private const int ShilSmall = 1;

    /// <summary>
    /// [S-5559] The icon of a kind of file that need not exist: the registered type's, asked of the shell
    /// by <paramref name="name"/> alone (an extension, ".docx"; any name for a folder), touching no file
    /// (<c>SHGFI_USEFILEATTRIBUTES</c>). At <paramref name="size"/> (physical) pixels from the system
    /// image list that holds them: the small list up to 20, the large up to 40, then the extra-large.
    /// Null when the shell has none (logged). UI thread: the bitmap is made there.
    /// </summary>
    public static async Task<ImageSource?> LoadTypeAsync(string name, bool folder, int size)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        try
        {
            await OneAtATime.WaitAsync().ConfigureAwait(true);
            Pixels? pixels;
            try
            {
                pixels = await IconThread.RunAsync(() => ExtractType(name, folder, size)).ConfigureAwait(true);
            }
            finally
            {
                OneAtATime.Release();
            }

            return pixels is null ? null : ToBitmap(pixels);
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, $"could not extract the icon of the type {name}", ex);
            return null;
        }
    }

    private static unsafe Pixels? ExtractType(string name, bool folder, int size)
    {
        var list = default(ComPtr);
        nint icon = 0;

        try
        {
            var info = default(OverlaidFileInfo);
            fixed (char* path = name)
            {
                if (SHGetFileInfoW(path, folder ? FileAttributeDirectory : FileAttributeNormal, &info, (uint)sizeof(OverlaidFileInfo), ShgfiUseFileAttributes | ShgfiSysIconIndex) == 0)
                {
                    return null;
                }
            }

            var which = size <= 20 ? ShilSmall : size <= 40 ? ShilLarge : ShilExtraLarge;
            // A shortcut that points at nothing yet is its type's page under the shell's arrow, as Explorer's New › draws it.
            var overlay = !folder && string.Equals(name, ".lnk", StringComparison.OrdinalIgnoreCase) ? LinkOverlay() : 0;
            return FromList(which, info.IconIndex & 0x00FFFFFF, overlay, ref list, ref icon);
        }
        finally
        {
            if (icon != 0)
            {
                DestroyIcon(icon);
            }

            list.Dispose();
        }
    }

    /// <summary>
    /// [S-5512] The shortcut arrow's overlay number: the system's (<c>SHGetIconOverlayIndex</c> with
    /// <c>IDO_SHGIOI_LINK</c>), asked once; the shell's own 2 if it does not answer.
    /// Under <see cref="OneAtATime"/>.
    /// </summary>
    private static int LinkOverlay()
    {
        if (_linkOverlay == 0)
        {
            var asked = SHGetIconOverlayIndexW(null, IdoShgioiLink);
            _linkOverlay = DesktopIconOverlay.Link(asked);
            if (asked != _linkOverlay)
            {
                Log.Warn(Scope, $"the system gave no link overlay ({asked}); the shell's own {_linkOverlay} is taken");
            }
        }

        return _linkOverlay;
    }

    /// <summary>
    /// [S-5512] One image of a system image list with the overlay composed by the list. The list and
    /// icon handles of an earlier call are released first; the caller releases the last ones.
    /// </summary>
    private static unsafe Pixels? FromList(int which, int index, int overlay, ref ComPtr list, ref nint icon)
    {
        if (icon != 0)
        {
            DestroyIcon(icon);
            icon = 0;
        }

        list.Dispose();

        var iid = ImageListIid;
        nint got;
        if (SHGetImageList(which, &iid, &got) < 0 || got == 0)
        {
            return null;
        }

        list = new ComPtr(got);

        // INDEXTOOVERLAYMASK: the overlay's one-based number in the flags' second byte.
        nint drawn;
        var getIcon = (delegate* unmanaged[Stdcall]<nint, int, uint, nint*, int>)ComApi.Slot(got, SlotGetIcon);
        if (getIcon(got, index, IldTransparent | (uint)(overlay << 8), &drawn) < 0 || drawn == 0)
        {
            return null;
        }

        icon = drawn;
        return ReadIcon(drawn);
    }

    /// <summary>An icon's pixels, premultiplied: its own alpha when it has one, else its mask.</summary>
    private static unsafe Pixels? ReadIcon(nint icon)
    {
        if (!GetIconInfo(icon, out var parts))
        {
            return null;
        }

        // GetIconInfo hands over both bitmaps: owned here, deleted on every path.
        using var color = parts.Color == 0 ? null : Gdi.GdiObject.Own(parts.Color, Scope, "icon colour bitmap");
        using var maskBitmap = parts.Mask == 0 ? null : Gdi.GdiObject.Own(parts.Mask, Scope, "icon mask bitmap");
        if (color is null)
        {
            return null;
        }

        var pixels = Read(parts.Color);
        if (pixels is null || maskBitmap is null || !Opaque(pixels))
        {
            return pixels;
        }

        // No alpha channel: Read made it opaque; the mask says what is transparent.
        using var memory = Gdi.MemoryDc.Create(0, Scope, "icon mask's device context");
        if (memory is null)
        {
            return pixels;
        }

        var mask = new byte[pixels.Width * pixels.Height * 4];
        if (!Bits(memory.DangerousGetHandle(), parts.Mask, pixels.Width, pixels.Height, mask))
        {
            return pixels;
        }

        for (var i = 0; i < mask.Length; i += 4)
        {
            if (mask[i] != 0 || mask[i + 1] != 0 || mask[i + 2] != 0)
            {
                pixels.Bgra[i] = pixels.Bgra[i + 1] = pixels.Bgra[i + 2] = pixels.Bgra[i + 3] = 0;
            }
        }

        return pixels;
    }

    private static bool Opaque(Pixels pixels)
    {
        for (var i = 3; i < pixels.Bgra.Length; i += 4)
        {
            if (pixels.Bgra[i] != 255)
            {
                return false;
            }
        }

        return true;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private unsafe struct OverlaidFileInfo
    {
        public nint Icon;
        public int IconIndex;
        public uint Attributes;
        public fixed char DisplayName[260];
        public fixed char TypeName[80];
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IconParts
    {
        public int IsIcon;
        public uint HotspotX;
        public uint HotspotY;
        public nint Mask;
        public nint Color;
    }

    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static unsafe partial int SHParseDisplayName(string name, nint bindContext, nint* pidl, uint attributesIn, uint* attributesOut);

    [LibraryImport("shell32.dll")]
    private static unsafe partial nuint SHGetFileInfoW(char* path, uint attributes, OverlaidFileInfo* info, uint size, uint flags);

    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int SHGetIconOverlayIndexW(string? iconPath, int iconIndex);

    [LibraryImport("shell32.dll")]
    private static unsafe partial int SHGetImageList(int list, Guid* iid, nint* imageList);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyIcon(nint icon);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetIconInfo(nint icon, out IconParts parts);
}
