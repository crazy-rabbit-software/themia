using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.App.Interop;

namespace Themia.App.Services;

/// <summary>
/// The icon Explorer shows for a file, a folder, an executable or a Windows location
/// (<c>shell:RecycleBinFolder</c>, <c>shell:Downloads</c>), as something XAML can draw.
/// <para>
/// One extraction path for all of them: the shell item for the parsing name, asked through
/// <c>IShellItemImageFactory</c> for its icon (never a thumbnail) at the pixel size wanted. A
/// <c>shell:</c> name has no file-system path, so this is also the only way to get the Recycle Bin's
/// or This PC's real icon ([S-1383]); and asking at the drawn size keeps a 48 DIP tile sharp at 200%.
/// </para>
/// <para>
/// The extraction runs on a thread of its own (<see cref="StaWorker"/>, [S-24769]), because the first look at a binary is disk I/O. Only the
/// last step, wrapping the pixels in a bitmap, happens on the UI thread, where XAML objects must be
/// made. Each (path, size, variant) is extracted once per run and the bitmap shared by every widget
/// that shows it; one with no usable icon is remembered as such. A <c>variant</c> keeps two states of
/// one item apart (the Recycle Bin empty and full), so the one cached never stands for the other.
/// </para>
/// <para>
/// Every handle the extraction takes (the COM object, the bitmap, the memory DC) is released on
/// every path out, by the <c>finally</c> that owns it. Callers decide what may be probed at all
/// (<see cref="Themia.Core.Widgets.LaunchTargets.MayProbe"/>): looking at a UNC path connects to its
/// server.
/// </para>
/// </summary>
internal static partial class AppIcons
{
    private const string Scope = "app-icons";

    /// <summary>Pixels per side by default: crisp at 200% for an icon drawn at 20 DIPs, and still small in memory.</summary>
    public const int DefaultSize = 48;

    private static readonly Dictionary<string, ImageSource?> Ready = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Task<Pixels?>> Pending = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// [S-6600] The most icons held. Every program Top processes, the mixer or screen time ever met is a
    /// key, so a desktop left running would collect them for as long as it runs; past the cap the
    /// cache starts over (an icon on screen keeps its bitmap, the next ask extracts it again).
    /// </summary>
    private const int ReadyCap = 512;

    /// <summary>Icons held (diagnostics: the switch check).</summary>
    public static int Count => Ready.Count;

    /// <summary>
    /// One extraction at a time. The shell answers E_PENDING to concurrent first-time icon requests
    /// (its icon cache is still filling for the first one), so asking one by one is what makes the
    /// first answer the real one.
    /// </summary>
    private static readonly SemaphoreSlim OneAtATime = new(1, 1);

    /// <summary>[S-24769] The one thread every icon is asked on: a single-threaded one, or an internet shortcut's comes back as the blank page.</summary>
    private static readonly StaWorker IconThread = new("Themia icons");

    /// <summary>[S-24769] The same for the thumbnails, on a thread of their own ([S-23741]).</summary>
    private static readonly StaWorker PictureThread = new("Themia thumbnails");

    /// <param name="Mark">[S-25017] Where the shell drew a mark over the icon, one byte a pixel; null for none.</param>
    private sealed record Pixels(int Width, int Height, byte[] Bgra, byte[]? Mark = null);

    /// <summary>The icon for <paramref name="path"/> at the default size, or null when it has none.</summary>
    public static Task<ImageSource?> GetAsync(string path, LogoTheme theme) => GetAsync(path, DefaultSize, theme);

    /// <summary>[S-3965] The theme a packaged app's logo is chosen for: the element's own, as it is drawn now.</summary>
    public static LogoTheme ThemeOf(FrameworkElement element) => AppIconSource.ThemeOf(element);

    /// <summary>
    /// The icon for <paramref name="path"/> (a file-system path or a <c>shell:</c> name) at
    /// <paramref name="size"/> pixels, or null when it has none. <paramref name="theme"/> is the card's
    /// ([S-3965]): it picks a packaged app's logo and is part of only such an icon's cache key. UI
    /// thread only: it builds the bitmap there, and the two caches are only ever touched from it.
    /// </summary>
    public static async Task<ImageSource?> GetAsync(string path, int size, LogoTheme theme, string? variant = null)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        size = Math.Clamp(size, 16, 256);
        var packaged = PackagedApps.PackageOf(path) is not null;
        var key = string.Concat(
            size.ToString(System.Globalization.CultureInfo.InvariantCulture),
            "|",
            variant,
            "|",
            packaged ? (theme == LogoTheme.Light ? "light" : "dark") : null,
            "|",
            path);

        if (Ready.TryGetValue(key, out var known))
        {
            return known;
        }

        if (!Pending.TryGetValue(key, out var task))
        {
            task = packaged ? PackagedSerialisedAsync(path, size, theme)
                : variant is BinEmpty or BinFull ? BinSerialisedAsync(path, variant, size)
                : ExtractSerialisedAsync(path, size, IconOnly);
            Pending[key] = task;
        }

        Pixels? pixels;
        try
        {
            pixels = await task.ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, $"could not extract the icon of {path}", ex);
            pixels = null;
        }

        Pending.Remove(key);

        if (Ready.TryGetValue(key, out known))
        {
            return known;
        }

        if (pixels is null)
        {
            // [S-5175] Not kept: one failure (a drive still waking, the shell busy at sign-in) would hide the icon until Themia ends.
            return null;
        }

        var image = ToBitmap(pixels);

        if (Ready.Count >= ReadyCap)
        {
            Ready.Clear();
        }

        Ready[key] = image;
        return image;
    }

    /// <summary>
    /// [S-1324] The icon, or with <paramref name="thumbnail"/> the thumbnail of the item's contents (a
    /// photo's picture), at <paramref name="size"/> pixels — <b>not cached</b>: for the folder widget,
    /// whose items come and go with every folder it shows and which keeps its own bounded cache. Null
    /// when the item has none (a thumbnail of a text file). UI thread, like <see cref="GetAsync(string, int, string?)"/>.
    /// </summary>
    public static async Task<ImageSource?> LoadAsync(string path, int size, bool thumbnail)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            var pixels = await ExtractSerialisedAsync(path, Math.Clamp(size, 16, 256), thumbnail ? ThumbnailOnly : IconOnly)
                .ConfigureAwait(true);
            return pixels is null ? null : thumbnail ? Contents(pixels) : ToBitmap(pixels);
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, $"could not extract the image of {path}", ex);
            return null;
        }
    }

    /// <summary>[S-23741] One thumbnail at a time, beside the icons: a long video's must not hold up every icon after it.</summary>
    private static readonly SemaphoreSlim OnePictureAtATime = new(1, 1);

    private static async Task<Pixels?> ExtractSerialisedAsync(string path, int size, int flags)
    {
        var gate = flags == ThumbnailOnly ? OnePictureAtATime : OneAtATime;
        await gate.WaitAsync().ConfigureAwait(false);

        try
        {
            return await (flags == ThumbnailOnly ? PictureThread : IconThread).RunAsync(() => Extract(path, size, flags)).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>[S-24771] The Recycle Bin's icon of <paramref name="variant"/>, else what the shell gives <paramref name="path"/>.</summary>
    private static async Task<Pixels?> BinSerialisedAsync(string path, string variant, int size)
    {
        await OneAtATime.WaitAsync().ConfigureAwait(false);

        try
        {
            return await IconThread.RunAsync(() => ExtractBin(variant, size) ?? Extract(path, size, IconOnly)).ConfigureAwait(false);
        }
        finally
        {
            OneAtATime.Release();
        }
    }

    /// <summary>
    /// [S-3965] A packaged app's icon: the package's logo asset for the card's theme, decoded at
    /// <paramref name="size"/>; when the package has none that fits (or it will not decode, logged),
    /// the Apps-folder item's icon as the shell draws it ([S-3960]).
    /// </summary>
    private static async Task<Pixels?> PackagedSerialisedAsync(string path, int size, LogoTheme theme)
    {
        await OneAtATime.WaitAsync().ConfigureAwait(false);

        try
        {
            var logo = await Task.Run(() => PackagedApps.Logo(path, ReadManifest, ListFiles, theme, size)).ConfigureAwait(false);

            if (logo is not null && await DecodeLogoAsync(logo, size).ConfigureAwait(false) is { } pixels)
            {
                return pixels;
            }

            return await IconThread.RunAsync(() => Extract(path, size, IconOnly)).ConfigureAwait(false);
        }
        finally
        {
            OneAtATime.Release();
        }
    }

    /// <summary>A logo file is a few kilobytes; one past this is not decoded.</summary>
    private const long MaxLogoBytes = 4 << 20;

    /// <summary>
    /// The logo file as premultiplied BGRA at <paramref name="size"/> per side (aspect kept, centred),
    /// laid on its plate when it has one. Null, logged, when it cannot be read or decoded.
    /// </summary>
    private static async Task<Pixels?> DecodeLogoAsync(PackagedLogo logo, int size)
    {
        try
        {
            var info = new FileInfo(logo.File);
            if (!info.Exists || info.Length == 0 || info.Length > MaxLogoBytes)
            {
                Log.Warn(Scope, $"the package logo {logo.File} is missing or {info.Length} bytes; not decoded");
                return null;
            }

            var bytes = await File.ReadAllBytesAsync(logo.File).ConfigureAwait(false);

            using var stream = new Windows.Storage.Streams.InMemoryRandomAccessStream();
            await stream.WriteAsync(bytes.AsBuffer());
            stream.Seek(0);

            var decoder = await Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(stream);
            if (decoder.PixelWidth == 0 || decoder.PixelHeight == 0)
            {
                return null;
            }

            var fit = Math.Min((double)size / decoder.PixelWidth, (double)size / decoder.PixelHeight);
            var width = (int)Math.Clamp(Math.Round(decoder.PixelWidth * fit), 1, size);
            var height = (int)Math.Clamp(Math.Round(decoder.PixelHeight * fit), 1, size);

            var data = await decoder.GetPixelDataAsync(
                Windows.Graphics.Imaging.BitmapPixelFormat.Bgra8,
                Windows.Graphics.Imaging.BitmapAlphaMode.Premultiplied,
                new Windows.Graphics.Imaging.BitmapTransform
                {
                    ScaledWidth = (uint)width,
                    ScaledHeight = (uint)height,
                    InterpolationMode = Windows.Graphics.Imaging.BitmapInterpolationMode.Fant,
                },
                Windows.Graphics.Imaging.ExifOrientationMode.IgnoreExifOrientation,
                Windows.Graphics.Imaging.ColorManagementMode.DoNotColorManage);

            var source = data.DetachPixelData();
            if (source.Length != width * height * 4)
            {
                return null;
            }

            // Centred on a square, so a logo that is not one keeps its shape.
            var square = new byte[size * size * 4];
            var left = (size - width) / 2;
            var top = (size - height) / 2;

            for (var y = 0; y < height; y++)
            {
                Buffer.BlockCopy(source, y * width * 4, square, (((top + y) * size) + left) * 4, width * 4);
            }

            if (logo.Plate is { } plate)
            {
                // The plated logo stands on its background colour, as Start draws it.
                var r = Convert.ToByte(plate[1..3], 16);
                var g = Convert.ToByte(plate[3..5], 16);
                var b = Convert.ToByte(plate[5..7], 16);

                for (var i = 0; i < square.Length; i += 4)
                {
                    var rest = 255 - square[i + 3];
                    square[i] = (byte)(square[i] + (b * rest / 255));
                    square[i + 1] = (byte)(square[i + 1] + (g * rest / 255));
                    square[i + 2] = (byte)(square[i + 2] + (r * rest / 255));
                    square[i + 3] = 255;
                }
            }

            return new Pixels(size, size, square);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or COMException or ArgumentException or InvalidOperationException)
        {
            Log.Warn(Scope, $"could not decode the package logo {logo.File}", ex);
            return null;
        }
    }

    /// <summary>The names of the files in a package's asset folder; null when it cannot be listed (logged).</summary>
    private static IReadOnlyList<string>? ListFiles(string folder)
    {
        try
        {
            if (!Directory.Exists(folder))
            {
                return null;
            }

            return Directory.EnumerateFiles(folder).Select(Path.GetFileName).OfType<string>().ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            Log.Warn(Scope, $"could not list the package assets in {folder}", ex);
            return null;
        }
    }

    /// <summary>[S-21750] A picture an icon's view keeps, as an image.</summary>
    internal static WriteableBitmap ToBitmap(Themia.Core.Files.GhostIcon picture)
    {
        var bitmap = new WriteableBitmap(picture.Width, picture.Height);
        picture.Bgra.CopyTo(bitmap.PixelBuffer);
        bitmap.Invalidate();
        return bitmap;
    }

    /// <summary>[S-25017] A picture of what is in a file: no icon, so never tinted.</summary>
    private static WriteableBitmap Contents(Pixels pixels)
    {
        var bitmap = ToBitmap(pixels);
        TintedIcons.KeepColours(bitmap);
        return bitmap;
    }

    private static WriteableBitmap ToBitmap(Pixels pixels)
    {
        var bitmap = new WriteableBitmap(pixels.Width, pixels.Height);
        pixels.Bgra.CopyTo(bitmap.PixelBuffer);
        bitmap.Invalidate();
        if (pixels.Mark is { } mark)
        {
            TintedIcons.HasMark(bitmap, mark);
        }

        return bitmap;
    }

    private static unsafe Pixels? Extract(string path, int size, int flags)
    {
        var iid = ImageFactoryIid;
        nint made = 0;
        var hr = SHCreateItemFromParsingName(ShellNameFor(path), 0, &iid, &made);
        using var factory = new ComPtr(made);
        if (hr < 0 || factory.IsNull)
        {
            return null;
        }

        // IShellItemImageFactory::GetImage is slot 3, after IUnknown's three.
        var getImage = (delegate* unmanaged[Stdcall]<nint, IconSize, int, nint*, int>)ComApi.Slot(factory.Pointer, 3);

        nint drawn = 0;
        var hrImage = getImage(factory.Pointer, new IconSize(size, size), flags, &drawn);

        // E_PENDING: the shell is still extracting this icon for an earlier caller. Asked once
        // more, at once (no wait); a second E_PENDING is an icon this run does without.
        if (hrImage == EPending)
        {
            hrImage = getImage(factory.Pointer, new IconSize(size, size), flags, &drawn);
        }

        using var bitmap = drawn == 0 ? null : Gdi.GdiObject.Own(drawn, Scope, "icon bitmap");
        if (hrImage < 0 || bitmap is null)
        {
            return null;
        }

        return Read(bitmap.DangerousGetHandle());
    }

    /// <summary>
    /// [S-3960] The shell name whose icon stands for <paramref name="path"/>: a packaged app's
    /// executable is asked for as its Apps-folder item (<c>shell:AppsFolder\&lt;AUMID&gt;</c>, from the
    /// package's manifest), which draws the package's logo; the file itself often has no icon
    /// (WhatsApp.Root.exe) and drew the blank program icon. Everything else is asked for as it is.
    /// Runs inside the extraction, so the manifest is read once per cached (path, size).
    /// </summary>
    private static string ShellNameFor(string path)
        => PackagedApps.PackageOf(path) is null ? path : PackagedApps.AppsFolderTarget(path, ReadManifest) ?? path;

    /// <summary>A package's manifest text; null when there is none (quietly) or it cannot be read (logged).</summary>
    private static string? ReadManifest(string file)
    {
        try
        {
            var info = new FileInfo(file);
            if (!info.Exists)
            {
                return null;
            }

            if (info.Length > PackagedApps.MaxManifestCharacters * 4L)
            {
                Log.Warn(Scope, $"the package manifest {file} is {info.Length} bytes; not read");
                return null;
            }

            return File.ReadAllText(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            Log.Warn(Scope, $"could not read the package manifest {file}", ex);
            return null;
        }
    }

    /// <summary>A 32-bit bitmap's pixels as premultiplied BGRA, or null for one that cannot be read.</summary>
    private static unsafe Pixels? Read(nint bitmap)
    {
        BitmapHeader bm;
        if (Gdi.GetObject(bitmap, sizeof(BitmapHeader), &bm) == 0 || bm.Width <= 0 || bm.Height <= 0 || bm.Width > 256 || bm.Height > 256)
        {
            return null;
        }

        using var memory = Gdi.MemoryDc.Create(0, Scope, "icon reader's device context");
        if (memory is null)
        {
            return null;
        }

        var width = bm.Width;
        var height = bm.Height;
        var color = new byte[width * height * 4];

        if (!Bits(memory.DangerousGetHandle(), bitmap, width, height, color))
        {
            return null;
        }

        var hasAlpha = false;
        var straight = false;

        for (var i = 0; i < color.Length; i += 4)
        {
            var alpha = color[i + 3];
            hasAlpha |= alpha != 0;

            // A channel brighter than its alpha cannot be premultiplied: the shell handed over
            // straight alpha (it does for some icons and not others), so it is converted below.
            straight |= color[i] > alpha || color[i + 1] > alpha || color[i + 2] > alpha;
        }

        if (!hasAlpha)
        {
            // No alpha channel at all: an opaque bitmap.
            for (var i = 3; i < color.Length; i += 4)
            {
                color[i] = 255;
            }

            return new Pixels(width, height, color);
        }

        if (straight)
        {
            // XAML wants premultiplied alpha.
            for (var i = 0; i < color.Length; i += 4)
            {
                var alpha = color[i + 3];
                if (alpha == 255)
                {
                    continue;
                }

                color[i] = (byte)(color[i] * alpha / 255);
                color[i + 1] = (byte)(color[i + 1] * alpha / 255);
                color[i + 2] = (byte)(color[i + 2] * alpha / 255);
            }
        }

        return new Pixels(width, height, color);
    }

    private static unsafe bool Bits(nint dc, nint bitmap, int width, int height, byte[] target)
    {
        // Top-down rows, the order the bitmap wants them in.
        var info = Gdi.BitmapInfo.TopDown32(width, height);

        fixed (byte* bits = target)
        {
            return Gdi.GetDIBits(dc, bitmap, 0, (uint)height, bits, &info, 0) == height;
        }
    }

    /// <summary>IShellItemImageFactory's SIIGBF_ICONONLY: the item's icon, never a thumbnail of its contents.</summary>
    private const int IconOnly = 0x4;

    /// <summary>SIIGBF_THUMBNAILONLY: the contents' thumbnail, or failure — never the icon in its place.</summary>
    private const int ThumbnailOnly = 0x8;

    private const int EPending = unchecked((int)0x8000000A);

    /// <summary>IID_IShellItemImageFactory.</summary>
    private static readonly Guid ImageFactoryIid = new("bcc18b79-ba16-442f-80c4-8a59c30c463b");

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct IconSize(int Width, int Height);

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapHeader
    {
        public int Type;
        public int Width;
        public int Height;
        public int WidthBytes;
        public ushort Planes;
        public ushort BitsPixel;
        public nint Bits;
    }

    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static unsafe partial int SHCreateItemFromParsingName(string path, nint bindContext, Guid* iid, nint* item);
}
