using Microsoft.UI.Xaml.Media;
using Themia.Sdk.Devices;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-21775] The drawn pictures of the kinds of device, files beside the app (<c>Assets\devices</c>), and those already
/// drawn, by kind and pixels, so an icon drawn again never blinks. UI thread.
/// </summary>
internal static class DevicePictures
{
    private static readonly Dictionary<(DeviceKind, int), ImageSource> Drawn = [];

    /// <summary>The kinds that have a picture, in the order the page offers them.</summary>
    public static IReadOnlyList<DeviceKind> Kinds { get; } =
        [DeviceKind.Audio, DeviceKind.Mouse, DeviceKind.Keyboard, DeviceKind.Pen, DeviceKind.Gamepad, DeviceKind.Phone, DeviceKind.Watch];

    /// <summary>The picture's file; one of no known kind has a plain device's, an object among objects.</summary>
    private static string File(DeviceKind kind) => kind switch
    {
        DeviceKind.Audio => At("headphones"),
        DeviceKind.Mouse => At("mouse"),
        DeviceKind.Keyboard => At("keyboard"),
        DeviceKind.Pen => At("pen"),
        DeviceKind.Gamepad => At("controller"),
        DeviceKind.Phone => At("phone"),
        DeviceKind.Watch => At("watch"),
        _ => At("device"),
    };

    /// <summary>The picture of <paramref name="kind"/> where it was drawn at <paramref name="pixels"/> before.</summary>
    public static ImageSource? Known(DeviceKind kind, int pixels) => Drawn.GetValueOrDefault((kind, pixels));

    /// <summary>The picture of <paramref name="kind"/>, read by <paramref name="load"/> the first time.</summary>
    public static async Task<ImageSource?> GetAsync(DeviceKind kind, int pixels, Func<string, int, Task<ImageSource?>> load)
    {
        if (Known(kind, pixels) is { } known)
        {
            return known;
        }

        if (await load(File(kind), pixels).ConfigureAwait(true) is not { } drawn)
        {
            return null;
        }

        return Drawn[(kind, pixels)] = drawn;
    }

    private static string At(string name) => Path.Combine(AppContext.BaseDirectory, "Assets", "devices", name + ".svg");
}
