using System.Runtime.InteropServices.WindowsRuntime;
using Themia.Sdk.Samples;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace Themia.Sdk.WinUI;

/// <summary>
/// The sample day ([S-11850], [S-2056]): the sample day's pictures (<see cref="SamplePictures"/>, the embedded
/// illustrations) as PNG bytes of the size asked, each filling it ("cover": scaled to fill, its middle kept; the album
/// cover its square round the moon, <see cref="SamplePictures.CoverCrop"/>), decoded and encoded off the UI thread,
/// for a preview that takes a picture as a file or as bytes (the music art, the gallery, the folder widget's pictures folder).
/// </summary>
public static class SamplePictureFiles
{
    /// <summary>Picture <paramref name="index"/> (cycled) as a PNG of <paramref name="width"/> × <paramref name="height"/>.</summary>
    public static Task<byte[]> PngAsync(int index, int width, int height) =>
        FilledAsync(SamplePictures.At(index), PictureCrop.Whole, width, height);

    /// <summary>The sample track's album cover (<see cref="SamplePictures.Cover"/> cut to <see cref="SamplePictures.CoverCrop"/>) as a PNG of <paramref name="size"/> square.</summary>
    public static Task<byte[]> CoverPngAsync(int size) =>
        FilledAsync(SamplePictures.Cover, SamplePictures.CoverCrop, size, size);

    /// <summary>[S-24162] The sample contact's photo (<see cref="SamplePictures.Portrait"/> cut to <see cref="SamplePictures.PortraitCrop"/>) as a PNG of <paramref name="size"/> square.</summary>
    public static Task<byte[]> PortraitPngAsync(int size) =>
        FilledAsync(SamplePictures.Portrait, SamplePictures.PortraitCrop, size, size);

    /// <summary>
    /// [S-2210] The sample picture named <paramref name="slug"/> (<see cref="SamplePictures.Slugs"/>) filling
    /// <paramref name="width"/> × <paramref name="height"/>, as a PNG; null for a name there is not.
    /// </summary>
    public static async Task<byte[]?> WallpaperPngAsync(string slug, int width, int height) =>
        SamplePictures.Find(slug) is { } picture
            ? await FilledAsync(picture, PictureCrop.Whole, width, height).ConfigureAwait(true)
            : null;

    private static Task<byte[]> FilledAsync(SamplePicture picture, PictureCrop crop, int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        return Task.Run(async () =>
        {
            using var source = new InMemoryRandomAccessStream();
            await source.WriteAsync(picture.Bytes().AsBuffer());
            source.Seek(0);

            var decoder = await BitmapDecoder.CreateAsync(source);
            var fit = PictureFit.Cover((int)decoder.PixelWidth, (int)decoder.PixelHeight, crop, width, height);
            var data = await decoder.GetPixelDataAsync(
                BitmapPixelFormat.Bgra8,
                BitmapAlphaMode.Premultiplied,
                new BitmapTransform
                {
                    ScaledWidth = (uint)fit.ScaledWidth,
                    ScaledHeight = (uint)fit.ScaledHeight,
                    Bounds = new BitmapBounds { X = (uint)fit.X, Y = (uint)fit.Y, Width = (uint)width, Height = (uint)height },
                    InterpolationMode = BitmapInterpolationMode.Fant,
                },
                ExifOrientationMode.IgnoreExifOrientation,
                ColorManagementMode.DoNotColorManage);
            return await EncodeAsync(data.DetachPixelData(), width, height);
        });
    }

    private static async Task<byte[]> EncodeAsync(byte[] pixels, int width, int height)
    {
        using var stream = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, (uint)width, (uint)height, 96, 96, pixels);
        await encoder.FlushAsync();

        var bytes = new byte[stream.Size];
        stream.Seek(0);
        await stream.ReadAsync(bytes.AsBuffer(), (uint)bytes.Length, InputStreamOptions.None);
        return bytes;
    }

    /// <summary>
    /// One picture per name written as <c>%TEMP%\themia-sample\<paramref name="folder"/></c> under that name
    /// (picture <c>i</c> for name <c>i</c>, cycled), 1280 × 800 unless asked otherwise; the folder's path, or null (logged).
    /// </summary>
    public static async Task<string?> WriteAsync(string folder, IReadOnlyList<string> names, int width = 1280, int height = 800)
    {
        ArgumentNullException.ThrowIfNull(names);
        var files = new List<SampleFile>();
        for (var i = 0; i < names.Count; i++)
        {
            var bytes = await PngAsync(i, width, height).ConfigureAwait(true);
            files.Add(new SampleFile(names[i], bytes.Length, 24 * (i + 1) * 3.5, Bytes: bytes));
        }

        return SampleFiles.Write(folder, files);
    }
}
