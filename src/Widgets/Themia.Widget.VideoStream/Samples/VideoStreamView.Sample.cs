using System.Runtime.InteropServices.WindowsRuntime;
using Themia.App.Services.Web;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Windows.Graphics.Imaging;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11850] [S-1314] The stream's sample: no camera is ever opened, so it is a still: a made-up picture (a front garden drawn
/// here, no file, no address reached), live, under its name. The address is a placeholder nothing connects to.
/// </summary>
internal sealed partial class VideoStreamView : IWidgetSample
{
    private const string PreviewAddress = "http://camera.local:8080/video";

    public Task ShowSampleAsync() => ShowStillAsync(StreamPhase.Live, TimeSpan.Zero);

    /// <summary>
    /// Stop any session and stand still at <paramref name="phase"/>, over a picture <paramref name="age"/> old (null: none came). The
    /// title bar and the size stay the card's own.
    /// </summary>
    private async Task ShowStillAsync(StreamPhase phase, TimeSpan? age, bool paused = false)
    {
        _still = true;
        StopSession();
        _config.Url = PreviewAddress;
        _config.Paused = paused;
        _phase = phase;
        _detail = null;
        _cameFrom = PreviewAddress;
        _size = age is null ? default : (1280, 720);
        _cameAt = _clock.Elapsed - age;
        if (age is not null && _pictureSource is { } source)
        {
            await source.SetBitmapAsync(Frame(1280, 720));
        }

        Render();
    }

    /// <summary>A still that reads as a camera's picture: a house, its door and its path under an evening sky, all flat shapes.</summary>
    private static SoftwareBitmap Frame(int width, int height)
    {
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var (r, g, b) = Colour(x / (double)width, y / (double)height);
                var at = ((y * width) + x) * 4;
                pixels[at] = b;
                pixels[at + 1] = g;
                pixels[at + 2] = r;
                pixels[at + 3] = 0xFF;
            }
        }

        var bitmap = new SoftwareBitmap(BitmapPixelFormat.Bgra8, width, height, BitmapAlphaMode.Premultiplied);
        bitmap.CopyFromBuffer(pixels.AsBuffer());
        return bitmap;
    }

    private static (byte R, byte G, byte B) Colour(double x, double y)
    {
        const double Ground = 0.62;
        if (y < Ground)
        {
            if (x is > 0.68 and < 0.78 && y > 0.32)
            {
                return (0x5A, 0x3A, 0x2C);
            }

            if (x is > 0.84 and < 0.94 && y is > 0.28 and < 0.44)
            {
                return (0xF2, 0xD0, 0x7E);
            }

            if (x > 0.56 && y > 0.14)
            {
                return (0xB9, 0xA8, 0x95);
            }

            var tree = Math.Pow((x - 0.2) / 0.13, 2) + Math.Pow((y - 0.38) / 0.24, 2);
            return tree < 1
                ? ((byte)0x3E, (byte)0x5F, (byte)0x3C)
                : (Mix(0x6F, 0xC8, y / Ground), Mix(0x9F, 0xD0, y / Ground), Mix(0xD0, 0xD8, y / Ground));
        }

        var down = (y - Ground) / (1 - Ground);
        return Math.Abs(x - (0.73 - (0.25 * down))) < 0.05 + (0.12 * down)
            ? (Mix(0xA8, 0x8A, down), Mix(0xA2, 0x84, down), Mix(0x98, 0x7A, down))
            : (Mix(0x62, 0x3C, down), Mix(0x86, 0x5A, down), Mix(0x4E, 0x32, down));
    }

    private static byte Mix(int from, int to, double t) => (byte)Math.Round(from + ((to - from) * Math.Clamp(t, 0, 1)));
}
