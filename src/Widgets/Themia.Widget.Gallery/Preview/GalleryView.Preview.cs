using Themia.App.Shell.Gallery;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-2056]): pictures without a configured folder: <c>sample</c> is the gallery's
/// sample (<see cref="ShowSampleAsync"/>), the other picture states the same sample pictures in a fixed style.
/// </summary>
internal sealed partial class GalleryView : IWidgetPreviewState
{
    /// <summary>Where the empty, missing and failed states say they looked: a name only, never a folder of this PC.</summary>
    private const string PreviewFolder = @"C:\Users\Robin\Pictures";

    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "slideshow", "grid", "file", "photoOfTheDay", "sticker", "nofolder", "empty", "missing", "failed"];

    /// <summary>The state without a folder draws the card's Set up line, as the desktop does.</summary>
    WidgetConfig? IWidgetPreviewState.DrawnConfig => _drawn;

    private GalleryConfig? _drawn;

    public async Task ShowPreviewStateAsync(string state)
    {
        _drawn = null;
        if (state == "nofolder")
        {
            _watch?.Dispose();
            _watch = null;
            _config = _drawn = new GalleryConfig { Head = _config.Head, Source = GallerySource.Folder };
            _scan = GalleryScan.Of(GalleryStatus.NoFolder);
            _pictures = [];
            Lay();
            return;
        }

        // [S-6714] A scan with nothing to draw, as the Status row says it: plain, a problem, a problem with Retry.
        if (state is "empty" or "missing" or "failed")
        {
            _watch?.Dispose();
            _watch = null;
            _config = new GalleryConfig { Head = _config.Head, Source = GallerySource.Folder, Path = PreviewFolder };
            _resolved = FolderPath.Validate(PreviewFolder);
            _scan = GalleryScan.Of(state switch { "empty" => GalleryStatus.NoImages, "missing" => GalleryStatus.NotFound, _ => GalleryStatus.Failed });
            _pictures = [];
            Lay();
            return;
        }

        if (state == "sticker")
        {
            // [S-774] [S-775] A cut-out PNG (the app's own logo), turned and outlined.
            var logo = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "themia-logo.png");
            _watch?.Dispose();
            _watch = null;
            _config = new GalleryConfig { Head = _config.Head, Source = GallerySource.File, FilePath = logo, Rotation = -15, Outline = true, OutlineColor = StickerRules.DefaultOutlineColor, OutlineWidth = 6 };
            _scan = new GalleryScan(GalleryStatus.Ok, [logo]);
            Select(keepPath: null, index: 0);
            _slideTimer?.Stop();
            Lay();
            await Task.Delay(2500).ConfigureAwait(true);
            return;
        }

        // [S-6006] "sample": the gallery's sample, in whatever style the render chose (--style).
        if (state == "sample")
        {
            await ShowSampleAsync().ConfigureAwait(true);
            return;
        }

        // [S-24240] The photo of the day as it stands once read: a sample picture in its place, its credit and its page.
        if (state == "photoOfTheDay")
        {
            await ShowSamplePicturesAsync(GallerySource.File, GalleryStyle.Slideshow).ConfigureAwait(true);
            _config = new GalleryConfig { Head = _config.Head, Source = GallerySource.Bing };
            _scan = new GalleryScan(GalleryStatus.Ok, _scan.Paths, new BingCredit("© Robin Sample"), BingPhoto.Home);
            Lay();
            return;
        }

        var (source, layout) = state switch
        {
            "slideshow" => (GallerySource.Folder, GalleryStyle.Slideshow),
            "grid" => (GallerySource.Folder, GalleryStyle.Grid),
            "file" => (GallerySource.File, GalleryStyle.Slideshow),
            _ => ((GallerySource?)null, GalleryStyle.Slideshow),
        };

        if (source is not { } chosen)
        {
            return;
        }

        // [S-2056] The sample day's pictures, never a picture of this PC.
        await ShowSamplePicturesAsync(chosen, layout).ConfigureAwait(true);
    }
}
