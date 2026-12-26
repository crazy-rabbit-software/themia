using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using Themia.Core.Desktop;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Windows.Graphics.Imaging;

namespace Themia.App.Shell;

/// <summary>
/// [S-2112] [S-2118] One display's blurred wallpaper, kept once and shared by every card on it. It is
/// built when first asked for and again only when the source says Windows changed (off the UI thread:
/// read, decode, place, blur), so it costs nothing while nothing changes; a card shows its part of it
/// by an offset ([S-2114]), never by blurring again.
/// </summary>
internal sealed class Backdrop
{
    private CancellationTokenSource? _loading;
    private int _cards;
    private readonly IWallpaperSource _source;
    private Task<IReadOnlyList<WallpaperStrip>>? _strips;

    internal Backdrop(IWallpaperSource source, DeviceRect display)
    {
        _source = source;
        Display = display;
    }

    /// <summary>The display's bounds in virtual screen pixels: what the source is asked about.</summary>
    public DeviceRect Display { get; }

    /// <summary>The blurred picture, or null for none ([S-2111]: the cards fall back to a firmer fill).</summary>
    public ImageSource? Picture { get; private set; }

    /// <summary>[S-2123] The picture's light as <see cref="Core.Widgets.LiquidGlass.Grid"/> keeps it; null with no picture.</summary>
    private float[]? _light;

    /// <summary>[S-2123] The mean light of the blurred picture under a box given as fractions of the display; null with no picture.</summary>
    public double? LightUnder(double left, double top, double right, double bottom)
        => _light is { } light ? Core.Widgets.LiquidGlass.Mean(light, Core.Widgets.LiquidGlass.GridColumns, Core.Widgets.LiquidGlass.GridRows, left, top, right, bottom) : null;

    /// <summary>The load in flight, or done: a render waits on it before its shot.</summary>
    public Task Loaded { get; private set; } = Task.CompletedTask;

    private event Action? ChangedCore;

    /// <summary>The picture changed (on the UI thread). Counted, so a backdrop no card watches is dropped.</summary>
    public event Action? Changed
    {
        add
        {
            ChangedCore += value;
            _cards++;
        }

        remove
        {
            ChangedCore -= value;
            _cards = Math.Max(0, _cards - 1);
        }
    }

    internal bool Watched => _cards > 0;

    internal void Load()
    {
        _loading?.Cancel();
        _loading?.Dispose();
        var cancel = new CancellationTokenSource();
        _loading = cancel;
        Loaded = LoadAsync(cancel.Token);
    }

    internal void Stop()
    {
        _loading?.Cancel();
        _loading?.Dispose();
        _loading = null;

        // [S-24300] Let go of, never disposed: a frame that draws one may still be under way.
        _strips = null;
    }

    private async Task LoadAsync(CancellationToken cancel)
    {
        try
        {
            // [S-2131] The frost the design asks for now: its blur, then its saturation and brightness.
            var frost = DesignApplier.Frost;
            var picture = await Task.Run(
                async () =>
                {
                    var placed = await _source.PictureAsync(Display, WallpaperLayout.Downscale, cancel).ConfigureAwait(false);
                    if (placed is not null)
                    {
                        BoxBlur.Apply(placed.Pixels, placed.Width, placed.Height, frost.BoxRadius, BoxBlur.BackdropPasses);
                        LookRules.Treat(placed.Pixels, frost);

                        // [S-2123] Its light, cell by cell: how clear glass may stay over it.
                        return (Placed: placed, Light: Core.Widgets.LiquidGlass.Grid(placed.Pixels, placed.Width, placed.Height, Core.Widgets.LiquidGlass.GridColumns, Core.Widgets.LiquidGlass.GridRows));
                    }

                    return (Placed: placed, Light: (float[]?)null);
                },
                cancel).ConfigureAwait(true);

            if (cancel.IsCancellationRequested)
            {
                return; // ignore: a newer load replaced this one.
            }

            Picture = picture.Placed is null ? null : ToBitmap(picture.Placed);
            _light = picture.Light;
            ChangedCore?.Invoke();
        }
        catch (OperationCanceledException)
        {
            // ignore: a newer load replaced this one.
        }
        catch (Exception ex)
        {
            Log.Error(Backdrops.Scope, "the blurred wallpaper could not be built; the cards draw without it", ex);
            Picture = null;
            _light = null;
            ChangedCore?.Invoke();
        }
    }

    /// <summary>
    /// [S-16563] The display's wallpaper as the desktop shows it (its fit and position, Windows' colour round it), never blurred:
    /// read when asked (off the UI thread) and kept by the asker alone. Null for none. [S-23465] One pixel in <paramref name="downscale"/>.
    /// </summary>
    public async Task<ImageSource?> PlainAsync(CancellationToken cancel, int downscale = 1)
    {
        var placed = await PlacedAsync(downscale, cancel).ConfigureAwait(true);
        return placed is null || cancel.IsCancellationRequested ? null : await ShownAsync(placed, 0, placed.Height).ConfigureAwait(true);
    }

    /// <summary>[S-24300] How many rows of pixels one strip of <see cref="PlainStripsAsync"/> has: 4 MB on a 4K display.</summary>
    private const int StripRows = 256;

    /// <summary>
    /// [S-16563] The same at the display's own pixels, what the widget gallery's well shows. [S-24300] In strips from the top: a
    /// picture goes to the graphics card through memory of its own size that the driver keeps for the next one, 33 MB for a
    /// 4K display after the gallery is long closed. Each strip but the last holds the first row of the next too, so nothing
    /// shines through between them. Empty for none.
    /// </summary>
    public async Task<IReadOnlyList<WallpaperStrip>> PlainStripsAsync(CancellationToken cancel)
    {
        // [S-24436] The surface draws them already: no second copy.
        if (_strips is { } kept)
        {
            return await kept.ConfigureAwait(true);
        }

        var strips = new List<WallpaperStrip>();
        if (await PlacedAsync(1, cancel).ConfigureAwait(true) is { } placed)
        {
            for (var top = 0; top < placed.Height; top += StripRows)
            {
                cancel.ThrowIfCancellationRequested();
                var rows = Math.Min(StripRows + 1, placed.Height - top);
                strips.Add(new WallpaperStrip(await ShownAsync(placed, top, rows).ConfigureAwait(true), (double)top / placed.Height, (double)rows / placed.Height));
            }
        }

        return strips;
    }

    /// <summary>[S-24436] <see cref="PlainStripsAsync"/> read once and kept while this backdrop is: what every display with this picture draws.</summary>
    internal Task<IReadOnlyList<WallpaperStrip>> StripsAsync() => _strips ??= PlainStripsAsync(CancellationToken.None);

    private Task<WallpaperPicture?> PlacedAsync(int downscale, CancellationToken cancel)
        => Task.Run(() => _source.PictureAsync(Display, downscale, cancel), cancel);

    /// <summary>[S-23909] Not a WriteableBitmap: that keeps its pixels in memory beside the graphics card's for as long as it is shown.</summary>
    private static async Task<SoftwareBitmapSource> ShownAsync(WallpaperPicture picture, int top, int rows)
    {
        var stride = picture.Width * 4;
        using var pixels = SoftwareBitmap.CreateCopyFromBuffer(picture.Pixels.AsBuffer(top * stride, rows * stride), BitmapPixelFormat.Bgra8, picture.Width, rows, BitmapAlphaMode.Premultiplied);
        var source = new SoftwareBitmapSource();
        await source.SetBitmapAsync(pixels).AsTask().ConfigureAwait(true);
        return source;
    }

    private static WriteableBitmap ToBitmap(WallpaperPicture picture)
    {
        var bitmap = new WriteableBitmap(picture.Width, picture.Height);
        picture.Pixels.CopyTo(bitmap.PixelBuffer);
        bitmap.Invalidate();
        return bitmap;
    }
}

/// <summary>[S-24300] A strip of a display's wallpaper: where it begins and how tall it is, as fractions of the picture's height.</summary>
internal readonly record struct WallpaperStrip(ImageSource Picture, double Top, double Height);

/// <summary>
/// [S-2118] Every display's <see cref="Backdrop"/>, keyed by its bounds, over one <see cref="IWallpaperSource"/>, and [S-24436] every
/// view's own picture in sight, keyed by its file and size (two displays of one size share it).
/// A change the source raises rebuilds those cards watch and drops the rest (a display gone, or moved).
/// UI thread only; the source's change is brought onto it.
/// </summary>
internal sealed class Backdrops : IDisposable
{
    internal const string Scope = "backdrop";

    private readonly Dictionary<(DeviceRect Display, string Picture), Backdrop> _byDisplay = [];
    private readonly DispatcherQueue _dispatcher;

    public Backdrops(IWallpaperSource source, DispatcherQueue dispatcher)
    {
        Source = source;
        _dispatcher = dispatcher;
        Source.Changed += OnSourceChanged;
        DesignApplier.FrostChanged += ReloadAll;
    }

    internal IWallpaperSource Source { get; }

    /// <summary>The display's backdrop, built on first ask.</summary>
    public Backdrop For(DeviceRect display) => For((display, string.Empty), Source);

    /// <summary>[S-24435] The backdrop of a display that shows the picture at <paramref name="path"/> filling it.</summary>
    public Backdrop For(DeviceRect display, string path)
        => For((new DeviceRect(0, 0, display.Width, display.Height), path), new Services.Wallpaper.PictureWallpaper(path));

    private Backdrop For((DeviceRect Display, string Picture) key, IWallpaperSource source)
    {
        if (!_byDisplay.TryGetValue(key, out var backdrop))
        {
            backdrop = new Backdrop(source, key.Display);
            _byDisplay[key] = backdrop;
            backdrop.Load();
        }

        return backdrop;
    }

    /// <summary>[S-24434] The file at <paramref name="path"/> is not what it was: the next ask reads it again.</summary>
    public void Forget(string path)
    {
        foreach (var key in _byDisplay.Keys.Where(k => string.Equals(k.Picture, path, StringComparison.OrdinalIgnoreCase)).ToList())
        {
            _ = _byDisplay.Remove(key);
        }
    }

    /// <summary>[S-24436] Every backdrop nothing on a display watches goes from memory; asked for again it is read again.</summary>
    public void LetGo()
    {
        foreach (var (key, backdrop) in _byDisplay.Where(p => !p.Value.Watched).ToList())
        {
            backdrop.Stop();
            _ = _byDisplay.Remove(key);
        }
    }

#if DEBUG
    /// <summary>The views' pictures held now: for the checks.</summary>
    internal IReadOnlyList<string> PicturesForCheck => [.. _byDisplay.Keys.Select(k => k.Picture).Where(p => p.Length > 0)];
#endif

    /// <summary>Every load in flight, done: for a render's shot.</summary>
    public Task WhenLoaded() => Task.WhenAll(_byDisplay.Values.Select(b => b.Loaded));

    public void Dispose()
    {
        Source.Changed -= OnSourceChanged;
        DesignApplier.FrostChanged -= ReloadAll;

        foreach (var backdrop in _byDisplay.Values)
        {
            backdrop.Stop();
        }

        _byDisplay.Clear();
    }

    private void OnSourceChanged()
    {
        if (!_dispatcher.TryEnqueue(() => Reload(pictures: false)))
        {
            Log.Warn(Scope, "a wallpaper change could not be queued; the backdrops follow on the next change");
        }
    }

    /// <summary>[S-2131] The frost the design asks for changed.</summary>
    private void ReloadAll() => Reload(pictures: true);

    /// <summary><paramref name="pictures"/>: the views' own too, which a change of Windows' wallpaper leaves as they are.</summary>
    private void Reload(bool pictures)
    {
        LetGo();
        foreach (var backdrop in _byDisplay.Where(p => pictures || p.Key.Picture.Length == 0).Select(p => p.Value).ToList())
        {
            backdrop.Load();
        }
    }
}
