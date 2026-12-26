#if DEBUG
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.Json.Nodes;
using Themia.App.Interop;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24473] Debug only: the Text widget typed over where it stands moves nothing (owner, 2026-12-26: "there should not be any layout shift when clicking into it to
/// edit"). <c>Themia.exe --check typed-text &lt;out.txt&gt; [--pictures dir]</c> draws a card as it is read and the same card with the box open over its body or its header,
/// on a display of 100, 125, 150 and 200 %, at each alignment, one line, several, wrapped, over a header, in a low card and empty, and compares where the ink of each line
/// begins and ends. Then the box takes the keys, and no letter moves; and words typed in stand where a card that says them has them.
/// </summary>
internal static class TypedTextCheck
{
    private const string Name = "typed-text";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        Name,
        "<out.txt> [--pictures dir]",
        "the Text widget read and typed over, at 100, 125, 150 and 200 % and each alignment: every line stands where it stood, PASS or FAIL [S-24473]",
        run => RunAsync(run, run.PathArg(0)));

    /// <summary>What a card says and which of the two is typed over.</summary>
    /// <param name="Cut">More than the card holds: its last line ends in an ellipsis at rest, and goes on in the box.</param>
    private readonly record struct Case(string Name, string Header, string Body, double Width, double Height, bool OnHeader = false, bool Strong = false, bool Cut = false);

    private const string Two = "Lunch, then the dentist.\nAsk Sam for anything urgent.", Header = "Back at 14:00";

    private static readonly Case[] Cases =
    [
        new("one line", "", "The keys are in the drawer", 300, 130),
        new("two lines", "", Two, 300, 130),
        new("two lines large", "", Two, 640, 300),
        new("two lines semibold", "", Two, 300, 130, Strong: true),
        new("six lines", "", "Water the plants\nClose the window\n\nPost\nBins on Tuesday\nCall the plumber", 200, 160),
        new("wrapped", "", "Water the plants, close the window in the kitchen before you go and put the bins out on Tuesday morning.", 220, 130),
        new("low", "", Two, 300, 60),
        new("under a header", Header, Two, 300, 130),
        new("under a header line", Header, Two, 300, 70),
        new("empty", "", "", 300, 130),
        new("longer than the card", "", string.Join('\n', Enumerable.Range(1, 14).Select(i => $"Line {i} of a long text")), 200, 130, Cut: true),
        new("header", Header, Two, 300, 130, OnHeader: true),
        new("header line", Header, Two, 300, 70, OnHeader: true),
        new("header alone", Header, "", 300, 60, OnHeader: true),
    ];

    private static async Task<int> RunAsync(RenderRun run, string outPath)
    {
        var report = new CheckReport(Name, outPath);
        try
        {
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            var window = harness.MakeWindow("Themia typed text", new Grid());
            window.Show(1300, 1000);
            harness.UseServices(sampleMachine: true);
            var host = harness.CardHost();
            var pictures = run.Option("--pictures");
            foreach (var scale in new[] { 1, 1.25, 1.5, 2 })
            {
                using var island = new DesktopWindowXamlSource();
                var page = new Canvas();
                var root = new Grid { Children = { page } };
                island.Initialize(Microsoft.UI.Win32Interop.GetWindowIdFromWindow(window.Hwnd));
                island.SiteBridge.OverrideScale = (float)scale;
                island.SiteBridge.MoveAndResize(new Windows.Graphics.RectInt32(0, 0, 3000, 1600));
                island.Content = root;
                island.SiteBridge.Show();
                while (root.XamlRoot?.RasterizationScale != scale)
                {
                    await Task.Delay(16).ConfigureAwait(true);
                }

                UiLanguage.ApplyLanguageOnly(page);
                foreach (var one in Cases)
                {
                    foreach (var align in new[] { ContentAlign.Left, ContentAlign.Center, ContentAlign.Right })
                    {
                        await OneAsync(report, page, host, one, align, scale, pictures).ConfigureAwait(true);
                    }
                }

                await TypedAsync(report, page, host, scale).ConfigureAwait(true);
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>Until what stands is laid and drawn: words alone, nothing they wait for.</summary>
    private static async Task LaidAsync(Canvas page)
    {
        await RenderSettle.IdleAsync().ConfigureAwait(true);
        page.UpdateLayout();
        await RenderSettle.FramesAsync(2).ConfigureAwait(true);
        page.UpdateLayout();
    }

    private static WidgetCard Stand(Canvas page, IWidgetCardHost host, Case one, ContentAlign align, double top)
    {
        var model = WidgetInstance.Create(new WidgetId("text"), new FracRect(0, 0, 0.1, 0.1));
        model.Align = align;
        var said = new JsonObject { ["text"] = one.Body, ["weight"] = one.Strong ? "semibold" : "regular", ["head"] = new JsonObject { ["title"] = one.Header } };
        model.Config = StateJson.Merged(model.Config, said.ToJsonString());
        var card = new WidgetCard(host, model) { Width = one.Width, Height = one.Height };
        card.ApplyContentScale(1);
        Canvas.SetTop(card, top);
        page.Children.Add(card);
        return card;
    }

    private static async Task OneAsync(CheckReport report, Canvas page, IWidgetCardHost host, Case one, ContentAlign align, double scale, string? pictures)
    {
        var what = $"{scale:P0} {one.Name}, {align}";
        var (read, typed) = (Stand(page, host, one, align, 0), Stand(page, host, one, align, 400));
        try
        {
            await LaidAsync(page).ConfigureAwait(true);
            await ((IWidgetPreviewState)typed.View).ShowPreviewStateAsync(one.OnHeader ? "renameOwn" : "typeOwn").ConfigureAwait(true);
            await LaidAsync(page).ConfigureAwait(true);
            Control? box = one.OnHeader ? Find<InlineBox>(typed) : Find<WritingBox>(typed);
            if (box is null)
            {
                report.Fail($"{what}: no box opened");
                return;
            }

            (box as TextBox)?.Select(0, 0);
            typed.UpdateLayout();
            var before = await LinesAsync(read, pictures is null ? null : Path.Combine(pictures, $"{what} read.png")).ConfigureAwait(true);
            var after = await LinesAsync(typed, pictures is null ? null : Path.Combine(pictures, $"{what} typed.png")).ConfigureAwait(true);
            if (one.Cut)
            {
                // The lines that stand whole in both.
                (before, after) = (before[..^1], [.. after.Take(before.Count - 1)]);
            }

            var pairs = before.Zip(after).ToList();
            var (top, foot, across) = pairs.Count == 0 ? (0, 0, 0) : (pairs.Max(p => Math.Abs(p.First.Top - p.Second.Top)), pairs.Max(p => Math.Abs(p.First.Foot - p.Second.Foot)), pairs.Max(p => Math.Max(Math.Abs(p.First.Left - p.Second.Left), Math.Abs(p.First.Right - p.Second.Right))));
            report.Expect(before.Count == after.Count && before.Count > 0 && foot <= Off && top <= Math.Ceiling(Off * scale) && across <= Math.Ceiling(Math.Max(Across * scale, Cut * pairs.Select(p => p.First.Right - p.First.Left).DefaultIfEmpty(0).Max())), $"{what}: {before.Count} lines read, {after.Count} typed over; at most {foot} pixels off at a line's foot, {top} at its top and {across} across");

            if (box is WritingBox writing)
            {
                var stood = Places(writing);
                _ = writing.Focus(FocusState.Programmatic);
                writing.Document.Selection.SetRange(0, 0);
                await RenderSettle.IdleAsync().ConfigureAwait(true);
                report.Expect(stood.SequenceEqual(Places(writing)), $"{what}: with the keys in it no letter moves");
            }
        }
        finally
        {
            read.Detach();
            typed.Detach();
            page.Children.Clear();
        }
    }

    /// <summary>Words typed in, on the step their card takes for them, stand where a card that says them has them.</summary>
    private static async Task TypedAsync(CheckReport report, Canvas page, IWidgetCardHost host, double scale)
    {
        var bread = new Case("typed", "", "Bread", 300, 130);
        foreach (var (typed, body) in new[] { (" and milk", "Bread and milk"), ("\nMilk\nEggs", "Bread\nMilk\nEggs"), ("\nMilk\nEggs\nTea\nSugar\nApples", "Bread\nMilk\nEggs\nTea\nSugar\nApples") })
        {
            var what = $"{scale:P0} typed to {body.Split('\n').Length} lines";
            var (read, card) = (Stand(page, host, bread with { Body = body }, ContentAlign.Left, 0), Stand(page, host, bread, ContentAlign.Left, 400));
            try
            {
                await LaidAsync(page).ConfigureAwait(true);
                await ((IWidgetPreviewState)card.View).ShowPreviewStateAsync("typeOwn").ConfigureAwait(true);
                await LaidAsync(page).ConfigureAwait(true);
                if (Find<WritingBox>(card) is not { } box)
                {
                    report.Fail($"{what}: no box opened");
                    continue;
                }

                box.TakeKeys();
                foreach (var letter in typed)
                {
                    box.Document.Selection.TypeText(letter == '\n' ? "\r" : letter.ToString());
                    await RenderSettle.IdleAsync().ConfigureAwait(true);
                }

                await LaidAsync(page).ConfigureAwait(true);
                report.Expect(box.Held == body, $"{what}: it holds what was typed");

                // The caret is drawn too, where the last line ends: the lines' feet and right ends are not judged.
                var (before, after) = (await LinesAsync(read, null).ConfigureAwait(true), await LinesAsync(card, null).ConfigureAwait(true));
                var off = before.Zip(after).Select(p => Math.Max(Math.Abs(p.First.Top - p.Second.Top), Math.Abs(p.First.Left - p.Second.Left))).SkipLast(1).DefaultIfEmpty(0).Max();
                report.Expect(before.Count == after.Count && off <= Math.Ceiling(scale), $"{what}: {before.Count} lines read, {after.Count} typed; at most {off} pixels off");
            }
            finally
            {
                read.Detach();
                card.Detach();
                page.Children.Clear();
            }
        }
    }

    /// <summary>How many pixels a line's foot may stand off, and DIPs its letters' tops: one text engine smooths an edge a pixel further than the other, and draws small letters a little higher.</summary>
    private const int Off = 1;

    /// <summary>How many DIPs a line's end may stand off: the rich box sets its letters apart in twentieths of a point, a DIP over thirty of them.</summary>
    private const double Across = 1.5;

    /// <summary>And how much of its width: a line of 40 and up is another cut of the face in the box, brought to the words' width as near as those steps allow.</summary>
    private const double Cut = 0.0075;

    private readonly record struct Line(int Top, int Foot, int Left, int Right);

    /// <summary>Where the ink of each line of the card begins and ends, in device pixels.</summary>
    private static async Task<List<Line>> LinesAsync(WidgetCard card, string? picture)
    {
        var bitmap = new RenderTargetBitmap();
        await bitmap.RenderAsync(card);
        var (wide, high) = (bitmap.PixelWidth, bitmap.PixelHeight);
        var bgra = (await bitmap.GetPixelsAsync()).ToArray();
        if (picture is not null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(picture)!);
            await PngFile.EncodeAsync(picture, wide, high, bgra).ConfigureAwait(true);
        }

        int Shade(int x, int y) => bgra[(((y * wide) + x) * 4) + 1];

        // The card's border is no word.
        const int Border = 5, Step = 40;
        var ground = Shade(Border, high - Border);
        var lines = new List<Line>();
        Line? open = null;
        for (var y = Border; y < high - Border; y++)
        {
            var inked = Enumerable.Range(Border, wide - (2 * Border)).Where(x => Math.Abs(Shade(x, y) - ground) > Step).ToList();
            if (inked.Count > 0)
            {
                open = open is { } line ? new Line(line.Top, y, Math.Min(line.Left, inked[0]), Math.Max(line.Right, inked[^1])) : new Line(y, y, inked[0], inked[^1]);
            }
            else if (open is { } done)
            {
                lines.Add(done);
                open = null;
            }
        }

        if (open is { } last)
        {
            lines.Add(last);
        }

        return lines;
    }

    private static List<Windows.Foundation.Point> Places(RichEditBox box)
    {
        box.Document.GetText(TextGetOptions.None, out var text);
        return [.. Enumerable.Range(0, text.Length).Select(i =>
        {
            box.Document.GetRange(i, i).GetPoint(HorizontalCharacterAlignment.Left, VerticalCharacterAlignment.Baseline, PointOptions.ClientCoordinates, out var at);
            return at;
        })];
    }

    private static T? Find<T>(DependencyObject node)
        where T : DependencyObject => ListDrawCheck.All<T>(node).FirstOrDefault();
}
#endif
