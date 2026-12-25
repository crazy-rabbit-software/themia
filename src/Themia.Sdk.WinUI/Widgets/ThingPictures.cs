using Microsoft.UI.Xaml.Media;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-21762] [S-21775] The picture of a thing a desktop icon stands for, for its icon and for the rolled-up fence that holds
/// it: a drive's from the shell, a device's or a network's drawn for its kind, a file beside the app (<c>Assets\devices</c>). Those already
/// drawn are kept by picture and pixels, so an icon drawn again never blinks. UI thread.
/// </summary>
public static class ThingPictures
{
    private static readonly Dictionary<(string Art, int Pixels), ImageSource> Drawn = [];

    /// <summary>The kinds of device that have a picture of their own, in the order the icon's page offers them.</summary>
    public static IReadOnlyList<DeviceKind> Kinds { get; } =
        [DeviceKind.Audio, DeviceKind.Mouse, DeviceKind.Keyboard, DeviceKind.Pen, DeviceKind.Gamepad, DeviceKind.Phone, DeviceKind.Watch];

    /// <summary>[S-21775] [S-23224] Whether <paramref name="picture"/> is one of the drawn ones: a device's, a network's.</summary>
    public static bool IsDrawn(DeskThingPicture picture)
    {
        ArgumentNullException.ThrowIfNull(picture);
        return Art(picture) is not null;
    }

    /// <summary>The drawn picture of <paramref name="picture"/> where it was drawn at <paramref name="pixels"/> before.</summary>
    public static ImageSource? Known(DeskThingPicture picture, int pixels)
    {
        ArgumentNullException.ThrowIfNull(picture);
        return Art(picture) is { } art ? Drawn.GetValueOrDefault((art, pixels)) : null;
    }

    /// <summary>
    /// The picture of <paramref name="picture"/>, or null where its glyph is all there is: the shell's own icon of a local drive
    /// that is there, as every drive list draws it, else its kind's stock icon (a share is never asked for one); a device's or a network's drawn one.
    /// </summary>
    /// <param name="shell">Whether a drive may be asked for its own icon; a preview shows none of this PC's.</param>
    public static async Task<ImageSource?> GetAsync(DeskThingPicture picture, int pixels, LogoTheme theme, bool shell, IFileIcons icons)
    {
        ArgumentNullException.ThrowIfNull(picture);
        ArgumentNullException.ThrowIfNull(icons);
        if (Art(picture) is { } art)
        {
            return await DrawnAsync(art, pixels).ConfigureAwait(true);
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

    private static async Task<ImageSource?> DrawnAsync(string art, int pixels)
    {
        if (Drawn.TryGetValue((art, pixels), out var known))
        {
            return known;
        }

        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "devices", art + ".svg");
        return await IconPictures.LoadAsync(path, pixels, LogoTheme.Dark).ConfigureAwait(true) is { } drawn ? Drawn[(art, pixels)] = drawn : null;
    }

    /// <summary>The drawn picture's file, or null for a thing that has none (a drive, an icon that waits).</summary>
    private static string? Art(DeskThingPicture picture)
        => picture.Device is { } device ? Name(device) : picture.Medium is { } medium ? Name(medium) : null;

    /// <summary>[S-23224] A network's: a router, a cable's plug, a SIM card, a globe for any other (a VPN's).</summary>
    private static string Name(AdapterMedium medium) => medium switch
    {
        AdapterMedium.Wireless => "wifi",
        AdapterMedium.Ethernet => "ethernet",
        AdapterMedium.Cellular => "sim",
        _ => "network",
    };

    /// <summary>A device's; one of no known kind has a plain device's, an object among objects.</summary>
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
