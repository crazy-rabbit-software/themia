#if DEBUG
using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Themia.App.Services;
using Themia.App.Widgets.Meters;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-22623] Debug only: <c>Themia.exe --check meter-draw &lt;out.txt&gt;</c> hands a processor card in each of its layouts thirty readings, off-screen, and
/// judges that a reading writes the elements standing there: none is made, none is taken down, the title bar's figure keeps its runs. A card that
/// built itself again each second was most of the app's garbage, and every collection stopped the desktop for about 60 ms.
/// It also says what a reading costs (said, not judged: a Debug build). PASS or FAIL.
/// </summary>
internal static class MeterDrawCheck
{
    private const string Scope = "meter-draw";
    private const int Readings = 30;

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "meter-draw",
        "<out.txt>",
        "a processor card in each layout, handed thirty readings: every one written into the elements standing there, none made anew, PASS or FAIL [S-22623]",
        run => RunAsync(run, run.PathArg(0)));

    private static async Task<int> RunAsync(RenderRun run, string outPath)
    {
        var report = new CheckReport(Scope, outPath);
        var cards = new List<WidgetCard>();
        try
        {
            const double Width = 700, Height = 700;
            var page = new Canvas { Width = Width, Height = Height };
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            var window = harness.MakeWindow("Themia meter draw check", new Grid { Children = { page } });
            UiLanguage.ApplyLanguageOnly(page);
            window.Show(Width, Height);
            harness.UseServices(sampleMachine: true);
            var host = harness.CardHost();
            if (!ModuleCatalog.TryFind("cpu", out var picked))
            {
                report.Fail("cpu: no such kind");
                return await report.FinishAsync().ConfigureAwait(true);
            }

            foreach (var style in Enum.GetValues<MeterStyle>())
            {
                // Placed one at a time: the page lays the cards of one call.
                page.Children.Clear();
                var placed = new List<WidgetCard>();
                WidgetRender.Place(page, host, picked.Id, (int)style, [new(style.ToString(), 300, 130)], placed);
                cards.AddRange(placed);
                var card = placed[0];
                await RenderHarness.SettleAsync(page, $"cpu {style}").ConfigureAwait(true);
                if (card.View is not IMeterFace face)
                {
                    report.Fail($"{style}: its view takes no readings");
                    continue;
                }

                // The first ones may still make what the layout needs (a second stretch of the band).
                Read(card, face, 30);
                Read(card, face, 31);
                var before = Standing(card);
                var bytes = GC.GetAllocatedBytesForCurrentThread();
                var began = Stopwatch.GetTimestamp();
                for (var i = 0; i < Readings; i++)
                {
                    Read(card, face, 32 + i);
                }

                var ms = Stopwatch.GetElapsedTime(began).TotalMilliseconds / Readings;
                bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
                var after = Standing(card);
                var made = after.Except(before, ReferenceEqualityComparer.Instance).Count();
                var gone = before.Except(after, ReferenceEqualityComparer.Instance).Count();
                report.Expect(made == 0 && gone == 0, $"{style}: {Readings} readings are written into what stands ({before.Count} elements and runs; {made} made, {gone} taken down)");
                report.Expect(card.View is DependencyObject view && ListDrawCheck.All<TextBlock>(view).Any(t => Said(t).Contains("61", StringComparison.Ordinal)), $"{style}: the title bar says the last reading");
                report.Say($"{Scope}: {style}: a reading costs {ms:0.00} ms and {bytes / Readings / 1024.0:0.0} KB on the UI thread");
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            foreach (var card in cards)
            {
                card.Detach();
            }
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    private static void Read(WidgetCard card, IMeterFace face, int percent)
    {
        face.Show(new MeterReading(percent / 100.0, Formatting.Percent(percent / 100.0), true), ColourRole.TextPrimary);
        card.UpdateLayout();
    }

    /// <summary>Every element of the card, and every run of its texts.</summary>
    private static List<object> Standing(WidgetCard card)
    {
        var all = ListDrawCheck.All<DependencyObject>(card).ToList();
        return [.. all, .. all.OfType<TextBlock>().SelectMany(t => t.Inlines).OfType<Run>()];
    }

    private static string Said(TextBlock text) => string.Concat(text.Inlines.OfType<Run>().Select(r => r.Text));
}
#endif
