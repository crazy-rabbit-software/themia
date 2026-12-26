#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.App.Services;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24020] Debug only: every picture a live icon's tile can be (<see cref="DeskTile"/>), made up, at the three icon sizes beside Windows' own
/// file icons, both themes on black and white and, with <c>--wallpaper</c>, on a picture: <c>tiles-&lt;theme&gt;-&lt;wall&gt;.png</c>.
/// </summary>
internal static class TileRender
{
    private const int Columns = 16;
    private const double Pitch = 116, Name = 22;

    public static RenderCommand Command { get; } = new(
        RenderVerb.Render,
        "tiles",
        "<outDir> [--wallpaper <picture>] [--raster 100]",
        "every picture a live desktop icon's tile can be, at the three icon sizes beside Windows' own icons, both themes (tiles-<theme>-<wall>.png) [S-24020]",
        RunAsync);

    private static double[] Wave(double low, double high, double pace, int points = 30)
        => [.. Enumerable.Range(0, points).Select(i => low + ((high - low) * (0.5 + (0.32 * Math.Sin(i * pace)) + (0.18 * Math.Sin((i * pace * 2.7) + 1)))))];

    private static DeskThingFace Face(DeskTile tile, DeskThingState state = DeskThingState.Here, bool dim = false)
        => new(state, string.Empty, new DeskThingPicture(tile.Glyph), [], [], Shows: tile, Dim: dim);

    private static LevelTile Level(string glyph, double share, string number, ColourRole role = ColourRole.Accent, bool reading = false, string? mark = null, bool busy = false)
        => new(glyph, share, role) { Number = TileNumber.Of(number), Reading = reading, Mark = mark, Busy = busy };

    private static IReadOnlyList<(string Name, DeskThingFace Face)> Set { get; } =
    [
        ("Drive", Face(Level(Glyphs.Disk, 0.5, "512 GB"))),
        ("Nearly full", Face(Level(Glyphs.Disk, 0.94, "38 GB", ColourRole.Critical))),
        ("Filling", Face(Level(Glyphs.Disk, 0.78, "211 GB", ColourRole.Caution, busy: true))),
        ("Stick", Face(Level(Glyphs.Usb, 0.67, "20 GB", mark: Glyphs.Eject))),
        ("Share", Face(Level(Glyphs.NetworkDrive, 0.33, "2.8 TB"))),
        ("Disc", Face(Level(Glyphs.Disc, 1, "0 GB", mark: Glyphs.Eject))),
        ("Stick away", Face(new PlainTile(Glyphs.Usb), DeskThingState.Away)),
        ("Headphones", Face(Level(Glyphs.Headphone, 0.8, "80%"))),
        ("Mouse low", Face(Level(Glyphs.Mouse, 0.12, "12%", ColourRole.Critical))),
        ("Keyboard", Face(Level(Glyphs.Keyboard, 0.46, "46%"))),
        ("Pen, old", Face(Level(Glyphs.Pen, 0.36, "36%"), dim: true)),
        ("Pad charges", Face(Level(Glyphs.Game, 0.63, "63%", mark: Glyphs.ChargingBolt))),
        ("Phone", Face(new PlainTile(Glyphs.Phone))),
        ("Watch", Face(Level(Glyphs.Watch, 0.25, "25%"))),
        ("Other", Face(new PlainTile(Glyphs.Devices))),
        ("Full", Face(Level(Glyphs.Headphone, 1, "100%"))),
        ("Wi-Fi 5", Face(new StepsTile(Glyphs.Wifi, 5, 5))),
        ("Wi-Fi 2", Face(new StepsTile(Glyphs.Wifi, 2, 5))),
        ("Wi-Fi off", Face(new PlainTile(Glyphs.Wifi), DeskThingState.Away)),
        ("Ethernet", Face(new GraphTile(Glyphs.Ethernet, new ItemGraph(Wave(0.1, 1, 0.5), Wave(0, 0.2, 0.7))))),
        ("Cellular", Face(new GraphTile(Glyphs.Signal, new ItemGraph(Wave(0, 0.6, 0.35))))),
        ("VPN", Face(new GraphTile(Glyphs.Network, new ItemGraph(Wave(0, 0.3, 0.9))))),
        ("CPU", Face(new GraphTile(Glyphs.Cpu, new ItemGraph(Wave(0.1, 0.8, 0.4))) { Number = TileNumber.Of("34%", "100%"), Reading = true })),
        ("Ping", Face(new GraphTile(Glyphs.Globe, new ItemGraph(Wave(0.3, 0.9, 1.3, 14), Type: ChartType.Bars) { Flush = true }) { Number = TileNumber.Of("18 ms"), Reading = true })),
        ("Memory", Face(Level(Glyphs.Memory, 0.62, "62%", reading: true))),
        ("Volume", Face(Level(Glyphs.Volume2, 0.45, "45%", reading: true))),
        ("Battery", Face(Level(Glyphs.Battery, 0.09, "9%", ColourRole.Critical, reading: true))),
        ("Timer", Face(new LevelTile(Glyphs.Timer, 0.3) { Number = new TileNumber("1:02:40"), Reading = true })),
        ("Clock", Face(new LinesTile(Glyphs.Clock, "10", "42"))),
        ("Date", Face(new LeafTile(Glyphs.Calendar, "Dec", "26"))),
        ("On", Face(new LitTile(Glyphs.NightLight, On: true))),
        ("Off", Face(new LitTile(Glyphs.Bluetooth, On: false))),
        ("Person", Face(new PictureTile(Glyphs.Contact, "a") { Initials = "AS" })),
        ("Person, gone", Face(new PictureTile(Glyphs.Contact, "m") { Initials = "MW" }, DeskThingState.Away)),
        .. new[]
        {
            (WeatherLook.Clear, false, "18\u00B0"), (WeatherLook.Clear, true, "7\u00B0"), (WeatherLook.PartlyCloudy, false, "21\u00B0"), (WeatherLook.PartlyCloudy, true, "9\u00B0"),
            (WeatherLook.Overcast, false, "12\u00B0"), (WeatherLook.Fog, false, "3\u00B0"), (WeatherLook.Drizzle, false, "11\u00B0"), (WeatherLook.Rain, false, "10\u00B0"),
            (WeatherLook.Snow, false, "-12\u00B0"), (WeatherLook.Thunderstorm, false, "24\u00B0"), (WeatherLook.Unknown, false, "5\u00B0"),
        }.Select(w => (w.Item1 + (w.Item2 ? " night" : string.Empty), Face(new SkyTile(Glyphs.Weather, w.Item1, w.Item2) { Number = new TileNumber(w.Item3) }))),
    ];

    /// <summary>Icons of Windows' own beside them: nothing of a user's.</summary>
    private static IReadOnlyList<string> Files { get; } = ["shell:RecycleBinFolder", @"C:\Windows\Web", @"C:\Windows\System32\notepad.exe", @"C:\Windows\explorer.exe", @"C:\Windows\System32\license.rtf"];

    private static async Task<int> RunAsync(RenderRun run)
    {
        var outDir = run.PathArg(0);
        var photo = run.Option("--wallpaper");
        System.IO.Directory.CreateDirectory(outDir);
        using var harness = RenderHarness.Open(run);
        var screen = new Grid { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        RenderRaster.Show(RenderRaster.MakeWindow(harness, "Themia tiles", new Grid { Children = { screen } }), Columns * Pitch, 1100);
        foreach (var theme in new[] { AppTheme.Dark, AppTheme.Light })
        {
            DesignApplier.Apply(new DesignState { Theme = theme });
            screen.RequestedTheme = DesignApplier.Theme;
            foreach (var wall in new[] { "black", "white", "photo" })
            {
                if (wall == "photo" && photo is null)
                {
                    continue;
                }

                screen.Background = wall switch
                {
                    "photo" => new ImageBrush { ImageSource = await PhotoAsync(photo!).ConfigureAwait(true), Stretch = Stretch.UniformToFill },
                    "black" => new SolidColorBrush(Microsoft.UI.Colors.Black),
                    _ => new SolidColorBrush(Microsoft.UI.Colors.White),
                };
                screen.Children.Clear();
                screen.Children.Add(await SheetAsync().ConfigureAwait(true));
                var name = $"tiles-{(theme == AppTheme.Light ? "light" : "dark")}-{wall}";
                await RenderHarness.SettleAsync(screen, name).ConfigureAwait(true);
                await RenderHarness.SaveAsync(screen, System.IO.Path.Combine(outDir, name + ".png"), "tiles").ConfigureAwait(true);
            }
        }

        return RenderCommandLine.Passed;
    }

    private static async Task<BitmapImage> PhotoAsync(string path)
    {
        using var stream = new Windows.Storage.Streams.InMemoryRandomAccessStream();
        await stream.WriteAsync(System.Runtime.InteropServices.WindowsRuntime.WindowsRuntimeBufferExtensions.AsBuffer(await System.IO.File.ReadAllBytesAsync(path).ConfigureAwait(true)));
        stream.Seek(0);
        var bitmap = new BitmapImage { DecodePixelWidth = 1920 };
        await bitmap.SetSourceAsync(stream);
        return bitmap;
    }

    private static async Task<Canvas> SheetAsync()
    {
        var canvas = new Canvas { Width = Columns * Pitch };
        var y = 12.0;
        foreach (var side in new[] { 96.0, 48, 32 })
        {
            var per = side == 96 ? Columns : (int)(Columns * Pitch / (side + 28));
            var pitch = Columns * Pitch / per;
            var row = side + (side == 96 ? Name : 10);
            for (var i = 0; i < Set.Count + Files.Count; i++)
            {
                FrameworkElement icon;
                if (i < Set.Count)
                {
                    var tile = new ThingTile(side);
                    _ = tile.Show(Set[i].Face);
                    icon = tile;
                }
                else
                {
                    icon = new Image { Width = side, Height = side, Source = await AppIconSource.GetAsync(Files[i - Set.Count], (int)(side * 2), LogoTheme.Dark).ConfigureAwait(true) };
                }

                Canvas.SetLeft(icon, (i % per * pitch) + ((pitch - side) / 2));
                Canvas.SetTop(icon, y + (i / per * row));
                canvas.Children.Add(icon);
                if (side == 96 && i < Set.Count)
                {
                    var name = new WallpaperLabel(FamilyType.Caption) { Text = Set[i].Name, MaxLines = 1, Wraps = false, Width = Pitch };
                    Canvas.SetLeft(name, i % per * pitch);
                    Canvas.SetTop(name, y + (i / per * row) + side + 1);
                    canvas.Children.Add(name);
                }
            }

            y += (Math.Ceiling((Set.Count + Files.Count) / (double)per) * row) + 12;
        }

        canvas.Height = y;
        return canvas;
    }
}
#endif
