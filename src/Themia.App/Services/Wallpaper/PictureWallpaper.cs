using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Widgets;

namespace Themia.App.Services.Wallpaper;

/// <summary>
/// [S-24433] One picture file as a display's wallpaper, placed as Windows' Fill places one: a view's own background image, and a
/// debug render's stand-in ([S-2119]). It never changes; a file that cannot be read or decoded is no picture, logged.
/// </summary>
internal sealed class PictureWallpaper(string path) : IWallpaperSource
{
    public event Action? Changed
    {
        add { }
        remove { }
    }

    public Task<WallpaperPicture?> PictureAsync(DeviceRect display, int downscale, CancellationToken cancel)
        => WallpaperFile.PlaceAsync(path, WallpaperFit.Fill, new RgbColor(0, 0, 0), display, display, downscale, cancel);
}
