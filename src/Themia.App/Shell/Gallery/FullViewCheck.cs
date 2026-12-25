#if DEBUG
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-23717] Debug only: a note and a scratchpad gone full screen by their menu's line, over a stand-in screen and wallpaper, in several looks:
/// the ground under it measured against the card's own at the same place of the screen, each drawn to a PNG. Then a note's text there
/// and back: one control, its text, its caret and the line at its top.
/// </summary>
internal static class FullViewCheck
{
    private const double Width = 1600, Height = 900;
    private static double _width, _height;

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "full-view",
        "<outDir> --wallpaper <picture>",
        "a note and a scratchpad full screen: their ground measured against the card's in several looks, drawn to PNGs, and a note's text there and back, PASS or FAIL [S-23717]",
        run => RunAsync(run, run.PathArg(0)));

    /// <param name="Exact">The card is opaque, or its wallpaper is blurred: full screen is the same colour, not only near it.</param>
    private readonly record struct Look(string Name, string Design, AppTheme Theme, bool Exact = true, bool Wallpaper = true);

    private static readonly Look[] Looks =
    [
        new("dark", string.Empty, AppTheme.Dark),
        new("light", string.Empty, AppTheme.Light),
        new("solid-dark", "blur=off,background=#1C1C1C@100", AppTheme.Dark),
        new("solid-light", "blur=off,background=#F9F9F9@100", AppTheme.Light),
        new("preset-blueprint", "preset=Blueprint", AppTheme.Dark),
        new("coloured", "background=#5B2A86@100", AppTheme.Dark),
        new("glass-dark", "material=LiquidGlass", AppTheme.Dark),
        new("glass-light", "material=LiquidGlass", AppTheme.Light),
        new("no-blur", "blur=off", AppTheme.Dark, Exact: false),
        new("no-wallpaper", string.Empty, AppTheme.Dark, Exact: false, Wallpaper: false),
        new("transparent", "background=transparent", AppTheme.Dark, Exact: false),
    ];

    private static async Task<int> RunAsync(RenderRun run, string outDir)
    {
        Directory.CreateDirectory(outDir);
        var report = new CheckReport("full-view", Path.Combine(outDir, "full-view.txt"));
        try
        {
            var picture = RenderCommandLine.Option([.. run.Args], "--wallpaper") ?? throw run.Usage("--wallpaper <picture>");
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            var ground = new ImageBrush { ImageSource = new BitmapImage(new Uri(Path.GetFullPath(picture))), Stretch = Stretch.UniformToFill };
            var page = new Canvas { Width = Width, Height = Height };
            var window = RenderRaster.MakeWindow(harness, "Themia full view", new Grid { Children = { page } });
            UiLanguage.ApplyLanguageOnly(page);
            RenderRaster.Show(window, Width, Height);
            harness.UseServices(sampleMachine: true);
            await RenderHarness.SettleAsync(page, "screen").ConfigureAwait(true);

            // The window is the screen: its frame leaves it a little larger than asked.
            (_width, _height) = (page.XamlRoot.Size.Width, page.XamlRoot.Size.Height);
            foreach (var look in Looks)
            {
                using var wallpaper = look.Wallpaper ? RenderWallpaper.Use(picture, new ScreenMetrics(_width, _height)) : null;
                await RenderWallpaper.WhenLoaded().ConfigureAwait(true);
                page.Background = look.Wallpaper ? ground : new SolidColorBrush(Microsoft.UI.Colors.SteelBlue);
                foreach (var (kind, state) in new[] { ("scratchpad", "drawing"), ("notes", "marks") })
                {
                    await GroundAsync(report, page, harness, look, kind, state, outDir).ConfigureAwait(true);
                }
            }

            DesignApplier.Apply(harness.Design);
            foreach (var (size, scrolled) in new[] { ((300.0, 230.0), false), ((300.0, 230.0), true), ((110.0, 100.0), true), ((200.0, 60.0), false) })
            {
                await ThereAndBackAsync(report, page, harness, size, scrolled).ConfigureAwait(true);
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    private static async Task<WidgetCard> StandAsync(Canvas page, RenderHarness harness, DesignState design, string kind, string state, double width, double height)
    {
        DesignApplier.Apply(design);
        WidgetGrounds.Apply(design.Background);
        var host = new NoticeRender.RenderCardHost(harness.Ticker) { Design = design, FixtureState = state };
        var made = new List<WidgetCard>();
        var labels = WidgetRender.Place(page, host, new WidgetId(kind), null, [new CheckedSize(state, width, height)], made);
        var card = made[0];
        foreach (var label in labels)
        {
            page.Children.Remove(label);
        }

        // On the screen it stands on, not a page of its own size.
        (page.Width, page.Height) = (_width, _height);
        Canvas.SetLeft(card, 640);
        Canvas.SetTop(card, 420);
        await RenderHarness.SettleAsync(page, state).ConfigureAwait(true);
        await ((IWidgetPreviewState)card.View).ShowPreviewStateAsync(state).ConfigureAwait(true);
        await RenderHarness.SettleAsync(page, state).ConfigureAwait(true);
        return card;
    }

    /// <summary>As the user does it: the line on the widget's menu.</summary>
    private static async Task<Popup?> EnterAsync(CheckReport report, WidgetCard card, string label)
    {
        var line = ((IWidgetContextActions)card.View).ContextActions.Where(a => a.Glyph == Glyphs.FullScreen).ToList();
        if (!report.Expect(line.Count == 1, $"{label}: one line on the menu"))
        {
            return null;
        }

        line[0].Invoke();
        await RenderSettle.IdleAsync().ConfigureAwait(true);
        await RenderSettle.IdleAsync().ConfigureAwait(true);
        var popup = VisualTreeHelper.GetOpenPopupsForXamlRoot(card.XamlRoot).FirstOrDefault(p => ReferenceEquals(p.Child, card.FullScreenLayer));
        return report.Expect(popup is not null && card.IsFullScreen, $"{label}: full screen") ? popup : null;
    }

    private static async Task GroundAsync(CheckReport report, Canvas page, RenderHarness harness, Look look, string kind, string state, string outDir)
    {
        var design = harness.Design.Clone();
        foreach (var refused in DesignText.Apply(design, look.Design))
        {
            report.Fail($"{look.Name}: the design has no '{refused}'");
        }

        design.Theme = look.Theme;
        var label = $"{kind} {look.Name}";
        var card = await StandAsync(page, harness, design, kind, state, 300, 230).ConfigureAwait(true);
        try
        {
            // The card's ground alone, at the same place of the screen.
            card.View.Opacity = 0;
            var small = await PatchAsync(page, 790, 540).ConfigureAwait(true);
            card.View.Opacity = 1;
            await RenderPng.SaveAsync(page, Path.Combine(outDir, $"{kind}-{look.Name}-card.png")).ConfigureAwait(true);
            if (await EnterAsync(report, card, label).ConfigureAwait(true) is null)
            {
                return;
            }

            var layer = (Panel)card.FullScreenLayer!;
            await RenderPng.SaveAsync(layer, Path.Combine(outDir, $"{kind}-{look.Name}-full.png")).ConfigureAwait(true);
            layer.Children[^1].Opacity = 0;
            var large = await PatchAsync(layer, 790, 540).ConfigureAwait(true);
            var apart = new[] { small.R - large.R, small.G - large.G, small.B - large.B }.Max(Math.Abs);
            report.Expect(large.A == 255 && (!look.Exact || apart <= 2), $"{label}: the card's ground {small}, full screen {large}, {apart} apart{(look.Exact ? string.Empty : " (the card is see-through)")}");
        }
        finally
        {
            card.LeaveFullScreen();
            report.Expect(!card.IsFullScreen, $"{label}: left");
            card.Detach();
            page.Children.Clear();
        }
    }

    private static async Task ThereAndBackAsync(CheckReport report, Canvas page, RenderHarness harness, (double Width, double Height) size, bool scrolled)
    {
        var label = $"a note of {size.Width:0} x {size.Height:0}{(scrolled ? ", scrolled" : string.Empty)}";
        var card = await StandAsync(page, harness, harness.Design, "notes", "long", size.Width, size.Height).ConfigureAwait(true);
        try
        {
            var before = Text(card);
            var caret = 0;
            if (before is { } stood)
            {
                stood.Focus(FocusState.Programmatic);
                if (scrolled)
                {
                    stood.Document.Selection.SetRange(int.MaxValue, int.MaxValue);
                    stood.Document.Selection.TypeText(string.Concat(Enumerable.Range(1, 120).Select(i => $"\rLine {i} of a note long enough to scroll over a whole display, and to go on to another line on a card")));
                    await RenderSettle.IdleAsync().ConfigureAwait(true);
                    stood.Document.Selection.SetRange(0, 0);
                    await RenderSettle.IdleAsync().ConfigureAwait(true);
                    Scroll(stood).ChangeView(null, 900, null, disableAnimation: true);
                    await RenderSettle.IdleAsync().ConfigureAwait(true);
                }

                caret = stood.Document.GetRangeFromPoint(new Windows.Foundation.Point(60, Scroll(stood).VerticalOffset + 40), PointOptions.ClientCoordinates).StartPosition;
                stood.Document.Selection.SetRange(caret, caret);
                await RenderSettle.IdleAsync().ConfigureAwait(true);
            }

            var offset = before is null ? 0 : Scroll(before).VerticalOffset;
            var top = before is null ? 0 : Top(before);
            if (await EnterAsync(report, card, label).ConfigureAwait(true) is not { } popup)
            {
                return;
            }

            var full = Text(popup.Child);
            if (!report.Expect(full is not null && Text(card) is null && (before is null || ReferenceEquals(before, full)), $"{label}: the one text control is full screen, the card has none"))
            {
                return;
            }

            report.Expect(full!.Document.Selection.StartPosition == caret, $"{label}: the caret at {caret} there, {full.Document.Selection.StartPosition}");
            report.Expect(Scroll(full).ScrollableHeight < 1 || Math.Abs(Top(full) - top) < 80, $"{label}: character {top} at the top there too, {Top(full)}, scrolled {offset:0.#} and there {Scroll(full).VerticalOffset:0.#} of {Scroll(full).ScrollableHeight:0.#}");
            report.Expect(Within(popup.Child, FocusOf(card)), $"{label}: the keys are in it");
            full.Document.Selection.TypeText("typed ");
            await RenderSettle.IdleAsync().ConfigureAwait(true);
            full.Document.GetText(TextGetOptions.None, out var text);
            caret = full.Document.Selection.StartPosition;
            card.LeaveFullScreen();
            await RenderSettle.IdleAsync().ConfigureAwait(true);
            await RenderSettle.IdleAsync().ConfigureAwait(true);
            var after = Text(card);
            report.Expect((after is null) == (before is null), $"{label}: the card shows what it did");
            if (after is not null)
            {
                after.Document.GetText(TextGetOptions.None, out var back);
                report.Expect(back == text && after.Document.Selection.StartPosition == caret && Math.Abs(Scroll(after).VerticalOffset - offset) < 0.5,
                    $"{label}: back with its text, the caret at {caret} ({after.Document.Selection.StartPosition}), scrolled {offset:0.#} ({Scroll(after).VerticalOffset:0.#})");
            }
        }
        finally
        {
            card.LeaveFullScreen();
            card.Detach();
            page.Children.Clear();
        }
    }

    private static int Top(RichEditBox box) => box.Document.GetRangeFromPoint(new Windows.Foundation.Point(0, Scroll(box).VerticalOffset + 1), PointOptions.ClientCoordinates).StartPosition;

    private static DependencyObject? FocusOf(FrameworkElement of) => Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement(of.XamlRoot) as DependencyObject;

    private static bool Within(DependencyObject container, DependencyObject? at)
    {
        while (at is not null && !ReferenceEquals(at, container))
        {
            at = VisualTreeHelper.GetParent(at);
        }

        return at is not null;
    }

    private static ScrollViewer Scroll(RichEditBox box) => Find<ScrollViewer>(box) ?? throw new InvalidOperationException("the text has no scroller");

    private static RichEditBox? Text(DependencyObject of) => Find<RichEditBox>(of);

    private static T? Find<T>(DependencyObject node)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            var child = VisualTreeHelper.GetChild(node, i);
            if (child is UIElement { Visibility: Visibility.Visible } && (child as T ?? Find<T>(child)) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>The mean colour of the 9 by 9 pixels round a point of <paramref name="element"/>, in DIPs.</summary>
    private static async Task<Windows.UI.Color> PatchAsync(FrameworkElement element, double x, double y)
    {
        await RenderSettle.IdleAsync().ConfigureAwait(true);
        var bitmap = new RenderTargetBitmap();
        await bitmap.RenderAsync(element);
        var pixels = (await bitmap.GetPixelsAsync()).ToArray();
        var scale = bitmap.PixelWidth / element.ActualWidth;
        if (pixels.Length < bitmap.PixelWidth * (y * scale + 5) * 4)
        {
            throw new InvalidOperationException($"{element.GetType().Name} of {element.ActualWidth:0} x {element.ActualHeight:0} came out {bitmap.PixelWidth} x {bitmap.PixelHeight} pixels");
        }

        var sum = new int[4];
        for (var row = -4; row <= 4; row++)
        {
            for (var column = -4; column <= 4; column++)
            {
                var at = ((((int)(y * scale) + row) * bitmap.PixelWidth) + (int)(x * scale) + column) * 4;
                for (var i = 0; i < 4; i++)
                {
                    sum[i] += pixels[at + i];
                }
            }
        }

        byte Mean(int i) => (byte)Math.Round(sum[i] / 81.0);
        return Windows.UI.Color.FromArgb(Mean(3), Mean(2), Mean(1), Mean(0));
    }
}
#endif
