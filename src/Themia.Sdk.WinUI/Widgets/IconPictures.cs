using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace Themia.Sdk.WinUI;

/// <summary>[S-9503] [S-21778] A desktop icon's own icon drawn: a picture file or one emoji, for the icon and for the fence that draws it small. UI thread.</summary>
public static class IconPictures
{
    private const string Scope = "icon";

    /// <summary>
    /// The picture file at <paramref name="pixels"/>, or null when it cannot be drawn: a file that is gone, too big or will not
    /// decode (logged without its name; the automatic icon is drawn instead, no notice: a moved picture is not an error the user
    /// must act on). An <c>.ico</c> goes through the shell, which picks its best size; an <c>.svg</c> is rasterised at the size;
    /// the rest are decoded.
    /// </summary>
    public static async Task<ImageSource?> LoadAsync(string path, int pixels, LogoTheme theme)
    {
        if (!PictureFiles.IsPicture(path))
        {
            return null; // repair refuses these on load; a picture set since is checked as it is set.
        }

        try
        {
            var bytes = await Task.Run(() =>
            {
                var file = new FileInfo(path);
                if (!file.Exists)
                {
                    Log.Info(Scope, "a desktop icon's picture is missing; its automatic icon is drawn");
                    return null;
                }

                if (file.Length > PictureFiles.MaxPictureBytes)
                {
                    Log.Warn(Scope, $"a desktop icon's picture is too big to draw ({file.Length} bytes); its automatic icon is drawn");
                    return null;
                }

                return PictureFiles.IsIconFile(path) ? [] : File.ReadAllBytes(path);
            }).ConfigureAwait(true);

            if (bytes is null)
            {
                return null;
            }

            if (PictureFiles.IsIconFile(path))
            {
                return await AppIconSource.GetAsync(path, pixels, theme).ConfigureAwait(true);
            }

            using var stream = new InMemoryRandomAccessStream();
            await stream.WriteAsync(bytes.AsBuffer());
            stream.Seek(0);

            if (PictureFiles.IsSvg(path))
            {
                var svg = new SvgImageSource { RasterizePixelWidth = pixels, RasterizePixelHeight = pixels };
                var status = await svg.SetSourceAsync(stream);
                if (status != SvgImageSourceLoadStatus.Success)
                {
                    Log.Warn(Scope, $"a desktop icon's picture would not draw ({status}); its automatic icon is drawn");
                    return null;
                }

                return svg;
            }

            // An animated GIF holds still: a desktop icon that moves is a distraction and a cost.
            var bitmap = new BitmapImage { DecodePixelWidth = pixels, AutoPlay = false };
            await bitmap.SetSourceAsync(stream);
            return bitmap;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or COMException or ArgumentException or InvalidOperationException)
        {
            Log.Warn(Scope, $"a desktop icon's picture would not load ({ex.GetType().Name}); its automatic icon is drawn");
            return null;
        }
    }

    /// <summary>
    /// [S-25017] An icon's file (a site's) as a bitmap whose pixels can be read, so it is tinted and dragged as the shell's icons are: its
    /// largest picture, no side over <paramref name="most"/>. Throws what the decoder does for bytes that are no picture.
    /// </summary>
    public static async Task<WriteableBitmap> DecodeAsync(byte[] bytes, int most)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        using var stream = new InMemoryRandomAccessStream();
        await stream.WriteAsync(bytes.AsBuffer());
        stream.Seek(0);

        var decoder = await BitmapDecoder.CreateAsync(stream);
        var frame = await decoder.GetFrameAsync(0);
        for (uint i = 1; i < decoder.FrameCount && decoder.DecoderInformation.CodecId == BitmapDecoder.IcoDecoderId; i++)
        {
            var other = await decoder.GetFrameAsync(i);
            frame = other.PixelWidth > frame.PixelWidth ? other : frame;
        }

        var fit = Math.Min(1, (double)most / Math.Max(frame.PixelWidth, frame.PixelHeight));
        var (width, height) = ((int)Math.Max(1, Math.Round(frame.PixelWidth * fit)), (int)Math.Max(1, Math.Round(frame.PixelHeight * fit)));
        var data = await frame.GetPixelDataAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            new BitmapTransform { ScaledWidth = (uint)width, ScaledHeight = (uint)height, InterpolationMode = BitmapInterpolationMode.Fant },
            ExifOrientationMode.IgnoreExifOrientation,
            ColorManagementMode.DoNotColorManage);

        var bitmap = new WriteableBitmap(width, height);
        data.DetachPixelData().CopyTo(bitmap.PixelBuffer);
        bitmap.Invalidate();
        return bitmap;
    }

    /// <summary>One emoji as an icon <paramref name="side"/> square; a colour glyph draws its own colours, a monochrome fallback <paramref name="role"/>.</summary>
    public static FrameworkElement Emoji(string emoji, double side, ColourRole role) => new Viewbox
    {
        Width = side,
        Height = side,
        Stretch = Stretch.Uniform,
        Child = new TextBlock
        {
            Text = emoji,
            Foreground = Family.Brush(role),
            IsColorFontEnabled = true,
            TextLineBounds = TextLineBounds.Tight,
            IsTextScaleFactorEnabled = false,
        },
    };
}
