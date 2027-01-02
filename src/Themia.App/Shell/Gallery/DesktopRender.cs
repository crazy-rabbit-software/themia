#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-5544] [S-5605] [S-6733] Debug only: a stand-in desktop of desktop icons, off-screen, to PNGs.
/// <c>Themia.exe --render desktop &lt;outDir&gt;</c> writes <c>desktop-&lt;theme&gt;-&lt;wallpaper&gt;.png</c>
/// for both themes over a dark, a light and a busy stand-in wallpaper: twenty icons of both sources
/// mixed (the preview states, so no user's desktop is read), three columns of desktop items and two of
/// own icons, showing the rest, the hover, the selection (active and inactive), the focus, a drop
/// target, a cut and a hidden item, a name on two lines and one cut short, the rename box, and the
/// desktop's band (<see cref="SelectionChrome.PaintBand"/>) half over them.
/// [S-5593] <c>--icon-size small|medium|large</c> draws them at that desktop icon size (medium without
/// it), the files named <c>desktop-&lt;size&gt;-…</c> for the other two. [S-13970] <c>--icon-layout
/// below|beside|icononly</c> draws them in that icon layout (text below without it), the files named
/// <c>desktop-&lt;layout&gt;-&lt;size&gt;-…</c> for the other two; icon only's names on hover, focus and rename stand
/// over the icons under them, on the overhang plate over every card ([S-13975]). [S-5610] Under the icons, the
/// tips some of them show, as boxes: a tip is a popup, which a render cannot catch.
/// </summary>
internal static class DesktopRender
{
    private const double Cell = 8;
    private const double TipsHeight = 270;

    private static readonly (int Column, int Row, string State)[] Items =
    [
        (0, 0, "thisPc"), (0, 1, "recycleBin"), (0, 2, "cut"), (0, 3, "hidden"),
        (1, 0, "selected"), (1, 1, "focus"), (1, 2, "twoWords"), (1, 3, "longName"),
        (2, 0, "hover"), (2, 1, "inactive"), (2, 2, "dropTarget"), (2, 3, "editing"),
        (3, 0, "app"), (3, 1, "ownSelected"), (3, 2, "ownTwoWords"), (3, 3, "layout"),
        (4, 0, "web"), (4, 1, "ownInactive"), (4, 2, "ownDropTarget"), (4, 3, "ownFocus"),
    ];

    /// <summary>[S-21770] <c>--things</c>: icons of drives, devices and networks in every state, beside two of files and own icons to compare.</summary>
    private static readonly (int Column, int Row, string State)[] Things =
    [
        (0, 0, "thisPc"), (0, 1, "driveSystem"), (0, 2, "driveFull"), (0, 3, "drive"),
        (1, 0, "app"), (1, 1, "driveAway"), (1, 2, "driveShare"), (1, 3, "driveShareAway"),
        (2, 0, "device"), (2, 1, "deviceMouse"), (2, 2, "deviceKeyboard"), (2, 3, "devicePen"),
        (3, 0, "deviceController"), (3, 1, "devicePhone"), (3, 2, "deviceWatch"), (3, 3, "deviceUnknown"),
        (4, 0, "driveSelected"), (4, 1, "deviceCharging"), (4, 2, "driveEditing"), (4, 3, "deviceWaiting"),
        (5, 0, "wifi"), (5, 1, "wifiAway"), (5, 2, "wifiConnecting"), (5, 3, "deviceLow"),
        (6, 0, "ethernet"), (6, 1, "ethernetAway"), (6, 2, "vpn"), (6, 3, "deviceNoReading"),
        (7, 0, "document"), (7, 1, "driveBusy"), (7, 2, "deviceUnread"), (7, 3, "deviceAway"),
    ];

    public static RenderCommand Command { get; } = new(
        RenderVerb.Render,
        "desktop",
        "<outDir> [--icon-size small|medium|large] [--icon-layout below|beside|icononly] [--things] [--tint #RRGGBB[@percent]]",
        """
        a stand-in desktop of icons of both sources, their states, the band and the tips, both themes over a dark, a light and
        a busy wallpaper (desktop-<theme>-<wall>.png), and a drag's ghost of 1, 2, 3 and 12 icons (desktop-ghost-*) [S-5605] [S-5564]
        --icon-size: the desktop's icon size [S-5593] (desktop-<size>-*); --icon-layout: its icon layout [S-13970] (desktop-<layout>-<size>-*)
        --tint: every icon in this tone [S-25015] (desktop-tint-*)
        --things: icons of drives and devices instead [S-21770] (desktop-things-*)
        """,
        RunAsync);

    private static async Task<int> RunAsync(RenderRun run)
    {
        var outDir = run.PathArg(0);

        // [S-5593] The desktop's icon size for this render: the cell, the icons and their pixels follow it.
        // [S-13970] The desktop's icon layout for this render: the cell and where the name stands follow it.
        var size = Choice(run, "--icon-size", DesktopIconSize.Medium, "small|medium|large");
        var layout = Choice(run, "--icon-layout", DesktopIconLayout.Below, "below|beside|icononly");
        var look = new DesktopLook(size, layout);
        var grid = look.Cell;

        // [S-13974] Room under the last row for icon only's names, which stand past their cells.
        var hangRoom = DesktopCell.NameOverhangs(layout) ? (DesktopCell.HoverLines * Themia.Sdk.Kit.FamilyType.CaptionLine) + Cell : 0;

        // [S-21770] A thing's facts are measured in the box its icon has on the widget grid, whole cells, as on the desktop.
        var things = run.Has("--things");
        var box = things ? new Size(Math.Ceiling(grid.Width / 10) * 10, Math.Ceiling(grid.Height / 10) * 10) : new Size(grid.Width, grid.Height);
        var ScreenWidth = (2 * Cell) + ((things ? 8 : 5) * box.Width);
        var ScreenHeight = (2 * Cell) + (4 * box.Height) + hangRoom + (things ? 0 : TipsHeight);
        var prefix = layout != DesktopIconLayout.Below
            ? $"desktop-{layout.ToString().ToLowerInvariant()}-{size.ToString().ToLowerInvariant()}"
            : size == DesktopIconSize.Medium ? "desktop" : $"desktop-{size.ToString().ToLowerInvariant()}";
        prefix = things ? prefix.Replace("desktop", "desktop-things", StringComparison.Ordinal) : prefix;

        var tint = DesignText.Fill(run.Option("--tint") ?? string.Empty) ?? new FillChoice();
        prefix = tint.Kind == FillKind.Colour ? prefix.Replace("desktop", "desktop-tint", StringComparison.Ordinal) : prefix;

        System.IO.Directory.CreateDirectory(outDir);
        var screen = new Grid { Width = ScreenWidth, Height = ScreenHeight, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        using var harness = RenderHarness.Open(run);
        harness.MakeWindow("Themia desktop render", new Grid { Children = { screen } }).Show(ScreenWidth, ScreenHeight);
        var scale = harness.Window.Scale;
        var kind = ModuleCatalog.Widgets.First(d => typeof(IDesktopItemConfig).IsAssignableFrom(d.ConfigType));
        foreach (var theme in new[] { AppTheme.Dark, AppTheme.Light })
        {
            var design = new DesignState { Theme = theme, IconTint = tint };
            var host = new NoticeRender.RenderCardHost(harness.Ticker) { Design = design };
            DesignApplier.Apply(design);
            screen.RequestedTheme = DesignApplier.Theme;
            foreach (var (wallName, wall) in Wallpapers())
            {
                screen.Children.Clear();
                screen.Background = wall;
                var layer = new Canvas { Width = ScreenWidth, Height = ScreenHeight };
                foreach (var (column, row, state) in things ? Things : Items)
                {
                    var x = Cell + (column * box.Width);
                    var y = Cell + (row * box.Height);
                    var rect = new FracRect(x / ScreenWidth, y / ScreenHeight, box.Width / ScreenWidth, box.Height / ScreenHeight);
                    var icon = WidgetInstance.Create(kind.Id, rect);
                    ((IDesktopItemConfig)icon.Config).ViewLook = look;
                    var card = new WidgetCard(host, icon) { Width = box.Width, Height = box.Height };
                    Canvas.SetLeft(card, x);
                    Canvas.SetTop(card, y);
                    layer.Children.Add(harness.Track(card));
                    if (card.View is IWidgetPreviewState preview)
                    {
                        await preview.ShowPreviewStateAsync(state).ConfigureAwait(true);
                    }
                }

                // [S-13975] What the icons draw past their cells, over every card, as the surface's plate.
                var hangs = new Canvas { Width = ScreenWidth, Height = ScreenHeight };
                foreach (var card in layer.Children.OfType<WidgetCard>().ToList())
                {
                    hangs.Children.Add(card.OverhangPlate);
                }

                layer.Children.Add(hangs);

                if (things)
                {
                    screen.Children.Add(layer);
                    var named = $"{prefix}-{(theme == AppTheme.Light ? "light" : "dark")}-{wallName}.png";
                    await RenderHarness.SettleAsync(screen, named).ConfigureAwait(true);
                    await RenderHarness.SaveAsync(screen, System.IO.Path.Combine(outDir, named), "desktop").ConfigureAwait(true);
                    continue;
                }

                // [S-5544] The band from empty desktop, half over the first columns' middle rows.
                var band = new Border { Width = 150, Height = 150, IsHitTestVisible = false };
                SelectionChrome.PaintBand(band);
                Canvas.SetLeft(band, Cell + 40);
                Canvas.SetTop(band, Cell + 60);
                layer.Children.Add(band);

                // [S-5610] The tips, as the rule words them (DesktopTip): a file's, a folder's, a
                // shortcut's and an own icon's on a Windows location; one whose name says it all has none.
                var tips = new StackPanel { Spacing = Cell, MaxWidth = ScreenWidth - (2 * Cell) };
                foreach (var tip in Tips())
                {
                    tips.Children.Add(new ToolTip { Content = tip, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left });
                }

                Canvas.SetLeft(tips, Cell);
                Canvas.SetTop(tips, Cell + (4 * grid.Height) + hangRoom + Cell);
                layer.Children.Add(tips);
                screen.Children.Add(layer);

                var tag = theme == AppTheme.Light ? "light" : "dark";
                await RenderHarness.SettleAsync(screen, $"{prefix}-{tag}-{wallName}.png").ConfigureAwait(true);
                await RenderHarness.SaveAsync(screen, System.IO.Path.Combine(outDir, $"{prefix}-{tag}-{wallName}.png"), "desktop").ConfigureAwait(true);

                if (wallName != "busywall")
                {
                    await RenderGhostsAsync(screen, layer, scale, System.IO.Path.Combine(outDir, $"{prefix}-ghost-{tag}-{wallName}.png")).ConfigureAwait(true);
                }
            }
        }

        return RenderCommandLine.Passed;
    }

    /// <summary>The value of the option <paramref name="name"/> (<paramref name="fallback"/> without it); a wrong one is a usage error naming <paramref name="values"/>.</summary>
    internal static T Choice<T>(RenderRun run, string name, T fallback, string values)
        where T : struct, Enum
    {
        if (!run.Has(name))
        {
            return fallback;
        }

        return run.Option(name) is { } text && Enum.TryParse<T>(text, ignoreCase: true, out var value) && Enum.IsDefined(value)
            ? value
            : throw run.Usage($"{name} {values}");
    }

    /// <summary>
    /// [S-5564] [S-5565] The ghost a drag shows, for 1, 2, 3 and 12 dragged icons, over the wallpaper:
    /// composed by the very call a drag makes (<see cref="ItemDrag.Ghost"/>) from the pictures the
    /// stand-in icons' views keep, each drawn at its own pixels with a small mark where the pointer holds
    /// it. Says how long composing the largest one took: the whole cost of the picture at a drag's start.
    /// The stack is a drag's that starts as the shell's (a folder's rows, a search fence's files); a move of the
    /// desktop's own icons shows the held one alone, the picture of 1 here ([S-13048]).
    /// </summary>
    private static async Task RenderGhostsAsync(Grid screen, Canvas desktop, double scale, string path)
    {
        var views = desktop.Children.OfType<WidgetCard>().Select(card => card.View).OfType<IDesktopIconView>().ToList();
        var icons = views.Select(view => view.DragIcon).OfType<Themia.Core.Files.GhostIcon>().ToList();
        if (icons.Count < Themia.Core.Files.DragGhost.MaxShown || views[0].DragIconBox is not { ActualWidth: > 0 } box)
        {
            Console.WriteLine($"desktop: only {icons.Count} of {views.Count} icons keep a picture for the ghost; none drawn");
            return;
        }

        var side = box.ActualWidth;
        var grab = new Point(side * 0.6, side * 0.55);
        var strip = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 * Cell, Margin = new Thickness(2 * Cell), VerticalAlignment = VerticalAlignment.Top };
        var held = desktop.Visibility;
        foreach (var count in new[] { 1, 2, 3, 12 })
        {
            var ghost = ItemDrag.Ghost([.. icons.Take(Math.Min(count, Themia.Core.Files.DragGhost.MaxShown))], count, side, grab, scale);
            if (ghost is null)
            {
                Console.WriteLine($"desktop: no ghost for {count}");
                continue;
            }

            var bitmap = new Microsoft.UI.Xaml.Media.Imaging.WriteableBitmap(ghost.Width, ghost.Height);
            System.Runtime.InteropServices.WindowsRuntime.WindowsRuntimeBufferExtensions.CopyTo(ghost.Bgra, bitmap.PixelBuffer);
            bitmap.Invalidate();
            var (hotX, hotY) = ghost.Anchor;
            var cell = new Grid { Width = ghost.Width / scale, Height = ghost.Height / scale, VerticalAlignment = VerticalAlignment.Top };
            cell.Children.Add(new Image { Source = bitmap, Stretch = Stretch.Fill });

            // The pointer's place: a render fixture, not design.
            cell.Children.Add(new Border
            {
                Width = 3, Height = 3, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(hotX - 1.5, hotY - 1.5, 0, 0), Background = new SolidColorBrush(Microsoft.UI.Colors.Red),
            });
            strip.Children.Add(cell);
        }

        var watch = System.Diagnostics.Stopwatch.StartNew();
        const int Runs = 200;
        for (var i = 0; i < Runs; i++)
        {
            _ = ItemDrag.Ghost([.. icons.Take(Themia.Core.Files.DragGhost.MaxShown)], 12, side, grab, scale);
        }

        Console.WriteLine($"desktop: a ghost of 12 at {scale:0.##}x composes in {watch.Elapsed.TotalMilliseconds / Runs:0.000} ms (mean of {Runs})");

        desktop.Visibility = Visibility.Collapsed;
        screen.Children.Add(strip);
        await RenderHarness.SettleAsync(screen, System.IO.Path.GetFileName(path)).ConfigureAwait(true);
        await RenderHarness.SaveAsync(screen, path, "desktop").ConfigureAwait(true);
        screen.Children.Remove(strip);
        desktop.Visibility = held;
    }

    /// <summary>[S-5610] The tips of four stand-in icons, worded by the rule; fixed facts, no disk read.</summary>
    private static IEnumerable<string> Tips()
    {
        var locale = Themia.Core.Localization.Strings.Current;
        var written = new DateTime(2026, 11, 14, 10, 42, 0);
        string?[] tips =
        [
            DesktopTip.Item(locale, new DesktopItem(@"C:\Users\Sample\Desktop\Budget.xlsx", "Budget", DesktopItemKind.File),
                new DesktopItemFacts("Microsoft Excel Worksheet", 48_640, written, written), nameCut: false),
            DesktopTip.Item(locale, new DesktopItem(@"C:\Users\Sample\Desktop\Projects", "Projects", DesktopItemKind.Folder),
                new DesktopItemFacts(null, null, written, written), nameCut: false),
            DesktopTip.Item(locale, new DesktopItem(@"C:\Users\Sample\Desktop\Mission Planner.lnk", "Mission Planner for the long weekend", DesktopItemKind.Shortcut),
                new DesktopItemFacts("Shortcut", 1_204, written, written, @"C:\Program Files\Mission Planner\MissionPlanner.exe"), nameCut: true),
            DesktopTip.Own(locale, "Papers", Themia.Core.Widgets.LaunchTargets.Classify("shell:Personal"), nameCut: false),
        ];
        return tips.OfType<string>();
    }

    /// <summary>Stand-in wallpapers, a dark wash, a light one and a busy one: render fixtures, not design colours.</summary>
    private static IEnumerable<(string Name, Brush Wall)> Wallpapers()
    {
        yield return ("darkwall", Wash((0, Windows.UI.Color.FromArgb(255, 30, 52, 84)), (1, Windows.UI.Color.FromArgb(255, 92, 58, 80))));
        yield return ("lightwall", Wash((0, Windows.UI.Color.FromArgb(255, 236, 240, 246)), (1, Windows.UI.Color.FromArgb(255, 250, 238, 226))));
        yield return ("busywall", Wash(
            (0.00, Windows.UI.Color.FromArgb(255, 250, 250, 245)), (0.12, Windows.UI.Color.FromArgb(255, 40, 120, 60)),
            (0.25, Windows.UI.Color.FromArgb(255, 255, 220, 120)), (0.40, Windows.UI.Color.FromArgb(255, 120, 180, 230)),
            (0.55, Windows.UI.Color.FromArgb(255, 245, 245, 245)), (0.70, Windows.UI.Color.FromArgb(255, 200, 80, 60)),
            (0.85, Windows.UI.Color.FromArgb(255, 230, 230, 200)), (1.00, Windows.UI.Color.FromArgb(255, 60, 60, 70))));
    }

    private static LinearGradientBrush Wash(params (double Offset, Windows.UI.Color Color)[] stops)
    {
        var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
        foreach (var (offset, color) in stops)
        {
            brush.GradientStops.Add(new GradientStop { Color = color, Offset = offset });
        }

        return brush;
    }
}
#endif
