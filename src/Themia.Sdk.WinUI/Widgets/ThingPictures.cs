using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Windows.Storage.Streams;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-21762] [S-21775] The picture of a thing a desktop icon stands for, for its icon and for the rolled-up fence that holds
/// it: a drive's from the shell, a device's drawn for its kind, a file beside the app (<c>Assets\devices</c>). Those already
/// drawn are kept by kind and pixels, so an icon drawn again never blinks. UI thread.
/// </summary>
public static class ThingPictures
{
    private const string Scope = "icon";

    private static readonly Dictionary<(DeviceKind, int), ImageSource> Drawn = [];

    /// <summary>The kinds of device that have a picture of their own, in the order the icon's page offers them.</summary>
    public static IReadOnlyList<DeviceKind> Kinds { get; } =
        [DeviceKind.Audio, DeviceKind.Mouse, DeviceKind.Keyboard, DeviceKind.Pen, DeviceKind.Gamepad, DeviceKind.Phone, DeviceKind.Watch];

    /// <summary>The picture of <paramref name="kind"/> where it was drawn at <paramref name="pixels"/> before.</summary>
    public static ImageSource? Known(DeviceKind kind, int pixels) => Drawn.GetValueOrDefault((kind, pixels));

    /// <summary>
    /// The picture of <paramref name="picture"/>, or null where its glyph is all there is: the shell's own icon of a local drive
    /// that is there, as every drive list draws it, else its kind's stock icon (a share is never asked for one); a device's drawn one.
    /// </summary>
    /// <param name="shell">Whether a drive may be asked for its own icon; a preview shows none of this PC's.</param>
    public static async Task<ImageSource?> GetAsync(DeskThingPicture picture, int pixels, LogoTheme theme, bool shell, IFileIcons icons)
    {
        ArgumentNullException.ThrowIfNull(picture);
        ArgumentNullException.ThrowIfNull(icons);
        if (picture.Device is { } device)
        {
            return await DeviceAsync(device, pixels).ConfigureAwait(true);
        }

        if (picture.Drive is not { } drive)
        {
            return null;
        }

        if (shell && drive is { State: DriveState.Ready, Kind: not VolumeKind.Network })
        {
            return await AppIconSource.GetAsync(drive.Root, pixels, theme, $"{drive.Label}|{drive.Total}").ConfigureAwait(true);
        }

        return DriveRules.StockIcon(drive) is { } stock ? await icons.DriveIconAsync(stock, pixels).ConfigureAwait(true) : null;
    }

    private static async Task<ImageSource?> DeviceAsync(DeviceKind kind, int pixels)
    {
        if (Known(kind, pixels) is { } known)
        {
            return known;
        }

        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "devices", Name(kind) + ".svg");
        try
        {
            var bytes = await File.ReadAllBytesAsync(path).ConfigureAwait(true);
            using var stream = new InMemoryRandomAccessStream();
            await stream.WriteAsync(bytes.AsBuffer());
            stream.Seek(0);
            var svg = new SvgImageSource { RasterizePixelWidth = pixels, RasterizePixelHeight = pixels };
            var status = await svg.SetSourceAsync(stream);
            if (status != SvgImageSourceLoadStatus.Success)
            {
                Log.Warn(Scope, $"a device's picture would not draw ({Name(kind)}: {status}); its glyph is drawn");
                return null;
            }

            return Drawn[(kind, pixels)] = svg;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or COMException or ArgumentException or InvalidOperationException)
        {
            Log.Warn(Scope, $"a device's picture would not load ({Name(kind)}); its glyph is drawn", ex);
            return null;
        }
    }

    /// <summary>The picture's file; one of no known kind has a plain device's, an object among objects.</summary>
    private static string Name(DeviceKind kind) => kind switch
    {
        DeviceKind.Audio => "headphones",
        DeviceKind.Mouse => "mouse",
        DeviceKind.Keyboard => "keyboard",
        DeviceKind.Pen => "pen",
        DeviceKind.Gamepad => "controller",
        DeviceKind.Phone => "phone",
        DeviceKind.Watch => "watch",
        _ => "device",
    };
}
