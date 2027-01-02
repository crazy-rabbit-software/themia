#if DEBUG
using System.Diagnostics;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24598] Debug only: a menu opened as the app opens it (in windows of its own) and looked at picture by picture from the request on: when
/// something of it is first drawn, and when it looks as it stays. Every popup of it is one part (a bar of icons, a list).
/// </summary>
internal static class MenuFrames
{
    /// <summary>How long nothing may change before the last picture counts as the final one.</summary>
    private static readonly TimeSpan Rest = TimeSpan.FromMilliseconds(500);

    /// <summary>What was seen: milliseconds from the request to the first picture with anything in it and to the first that is the final one, the most
    /// popups at once, and how much of the final picture (0..1) the first one lacked. Where they differ both are written, <c>&lt;pictures&gt;-n-first|last.png</c>.</summary>
    internal readonly record struct Seen(double First, double Whole, int Popups, double Lacked, IReadOnlyList<string> Steps);

    public static async Task<Seen> OpenAsync(UIElement root, FlyoutBase menu, FlyoutShowOptions options, string pictures)
    {
        var watch = Stopwatch.StartNew();
        var drawn = 0;
        void Drawing(object? sender, object args) => drawn += Open(root).Any() ? 1 : 0;
        CompositionTarget.Rendering += Drawing;
        menu.ShowAt(root, options);
        var frames = new List<(double At, List<Part> Parts)>();

        // The bar's window and the list's are made one frame after the other, and the picture of the first takes longer than that frame: the first
        // picture is of what stands a frame after the first window. What comes later than that is not in it.
        while (watch.Elapsed < TimeSpan.FromSeconds(6) && drawn < 2)
        {
            await NextFrameAsync().ConfigureAwait(true);
        }

        var changed = watch.Elapsed;
        while (frames.Count < 400 && (frames.Count == 0 || watch.Elapsed - changed < Rest || frames[^1].Parts.Count == 0) && watch.Elapsed < TimeSpan.FromSeconds(6))
        {
            var parts = new List<Part>();
            var at = watch.Elapsed;
            foreach (var popup in Open(root))
            {
                var bitmap = new RenderTargetBitmap();
                await bitmap.RenderAsync(popup.Child);
                var pixels = (await bitmap.GetPixelsAsync()).ToArray();
                if (pixels.Any(static b => b != 0))
                {
                    parts.Add(new Part(bitmap.PixelWidth, pixels));
                }
            }

            if (frames.Count == 0 || !Same(frames[^1].Parts, parts))
            {
                changed = watch.Elapsed;
            }

            frames.Add((at.TotalMilliseconds, parts));
            if (parts.Count == 0)
            {
                await NextFrameAsync().ConfigureAwait(true);
            }
        }

        CompositionTarget.Rendering -= Drawing;
        var last = frames[^1].Parts;
        var first = frames.FindIndex(static f => f.Parts.Count > 0);
        var whole = frames.FindIndex(f => Same(f.Parts, last));
        if (whole > first && first >= 0)
        {
            for (var part = 0; part < last.Count; part++)
            {
                await SaveAsync(last[part], $"{pictures}-{part}-last.png").ConfigureAwait(true);
                if (part < frames[first].Parts.Count)
                {
                    await SaveAsync(frames[first].Parts[part], $"{pictures}-{part}-first.png").ConfigureAwait(true);
                }
            }
        }

        var steps = frames.Skip(Math.Max(0, first)).Take(Math.Max(1, whole - first + 1)).Select(f => $"{f.At:0} ms: {f.Parts.Count} parts, {Lacks(f.Parts, last):0.0%} missing").ToList();
        return new Seen(frames[Math.Max(0, first)].At, frames[whole].At, frames.Max(static f => f.Parts.Count), Lacks(frames[Math.Max(0, first)].Parts, last), steps);
    }

    private static IEnumerable<Popup> Open(UIElement root)
        => VisualTreeHelper.GetOpenPopupsForXamlRoot(root.XamlRoot).Where(static p => p.Child is FrameworkElement { ActualWidth: >= 1, ActualHeight: >= 1 });

    /// <summary>One popup's picture, BGRA.</summary>
    private readonly record struct Part(int Width, byte[] Pixels);

    private static bool Same(List<Part> a, List<Part> b) => a.Count == b.Count && Lacks(a, b) == 0;

    /// <summary>How many of the pixels of <paramref name="last"/> are not in <paramref name="now"/>, of all.</summary>
    private static double Lacks(List<Part> now, List<Part> last)
    {
        long all = 0, off = 0;
        foreach (var part in last)
        {
            var size = part.Pixels.Length / 4;
            all += size;
            if (now.FirstOrDefault(p => p.Width == part.Width && p.Pixels.Length == part.Pixels.Length) is not { Pixels: { } then })
            {
                off += size;
                continue;
            }

            for (var i = 0; i < size; i++)
            {
                off += Shown(then, part.Pixels, i, part.Width) ? 0 : 1;
            }
        }

        return all == 0 ? 0 : (double)off / all;
    }

    /// <summary>
    /// Whether pixel <paramref name="at"/> of the final picture is in the earlier one, give or take a pixel: Windows draws a menu's words a second
    /// time on whole pixels, which is no part that came late. A line of one pixel that was not there still counts.
    /// </summary>
    private static bool Shown(byte[] then, byte[] last, int at, int width)
    {
        const int Rounding = 6;
        if (then.AsSpan(at * 4, 4).SequenceEqual(last.AsSpan(at * 4, 4)))
        {
            return true;
        }

        var (column, row, rows) = (at % width, at / width, then.Length / 4 / width);
        for (var channel = 0; channel < 4; channel++)
        {
            var (low, high) = (255, 0);
            for (var y = Math.Max(0, row - 1); y <= Math.Min(rows - 1, row + 1); y++)
            {
                for (var x = Math.Max(0, column - 1); x <= Math.Min(width - 1, column + 1); x++)
                {
                    int value = then[(((y * width) + x) * 4) + channel];
                    (low, high) = (Math.Min(low, value), Math.Max(high, value));
                }
            }

            var seen = last[(at * 4) + channel];
            if (seen < low - Rounding || seen > high + Rounding)
            {
                return false;
            }
        }

        return true;
    }

    private static async Task SaveAsync(Part part, string path)
    {
        using var file = new Windows.Storage.Streams.InMemoryRandomAccessStream();
        var encoder = await Windows.Graphics.Imaging.BitmapEncoder.CreateAsync(Windows.Graphics.Imaging.BitmapEncoder.PngEncoderId, file);
        encoder.SetPixelData(Windows.Graphics.Imaging.BitmapPixelFormat.Bgra8, Windows.Graphics.Imaging.BitmapAlphaMode.Premultiplied, (uint)part.Width, (uint)(part.Pixels.Length / 4 / part.Width), 96, 96, part.Pixels);
        await encoder.FlushAsync();
        await using var to = System.IO.File.Create(path);
        file.Seek(0);
        await file.AsStreamForRead().CopyToAsync(to).ConfigureAwait(true);
    }

    private static Task NextFrameAsync()
    {
        var done = new TaskCompletionSource();
        void OnRendering(object? sender, object args)
        {
            CompositionTarget.Rendering -= OnRendering;
            done.TrySetResult();
        }

        CompositionTarget.Rendering += OnRendering;
        return done.Task;
    }
}
#endif
