#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell.Motion;
using Themia.Core.Shell;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Graphics;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-6334] Debug only: <c>Themia.exe --check smooth-graph &lt;outDir&gt;</c>. One real chart, off-screen, with Smooth
/// graphs on, shown a live history as its readings arrive: the first move is drawn settled (no pace yet), the next ones
/// glide with the slot that left drawn before the line, the same slot drawn again keeps its glide and is at rest once
/// that is over, a resize and the switch off draw settled. The steps go to <c>steps.txt</c>, the last face to
/// <c>last.png</c>, PASS or FAIL. It proves the glide's path runs on a real compositor; the motion itself is not judged.
/// </summary>
internal static class SmoothGraphRender
{
    private const string Scope = "smooth-graph-check";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "smooth-graph",
        "<outDir>",
        """
        one chart with Smooth graphs on, shown a live history reading by reading: which draws glide, which are settled
        (the first move, the same slot after its glide, a resize, the switch off), PASS or FAIL [S-6334]
        writes steps.txt and the last face, last.png
        """,
        run => RunAsync(run, run.PathArg(0)));

    private static async Task<int> RunAsync(RenderRun run, string outDir)
    {
        var report = new CheckReport(Scope, Path.Combine(outDir, "steps.txt"));
        try
        {
            Directory.CreateDirectory(outDir);
            var chart = new Chart { Width = 300, Height = 80, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            var screen = new Grid { Width = 400, Height = 160, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Children = { chart } };
            using var harness = RenderHarness.Open(run);
            harness.MakeWindow("Themia smooth graph check", new Grid { Children = { screen } }).Show(new SizeInt32(500, 300));
            await RenderHarness.SettleAsync(screen, "the chart").ConfigureAwait(true);

            var values = Enumerable.Range(0, 80).Select(i => 0.5 + (0.4 * Math.Sin(i / 3d))).ToArray();
            async Task ShowAsync(long added, int waitMs)
            {
                if (waitMs > 0)
                {
                    await Task.Delay(waitMs).ConfigureAwait(true);
                }

                var graph = new ItemGraph([.. values.Skip((int)(added % 20)).Take(60)], Slots: 60, Added: added);
                chart.Show(size => ItemGraphs.Model(graph, size.Width));
                await RenderSettle.FramesAsync(1).ConfigureAwait(true);
            }

            var moves = SystemMotion.AnimationsEnabled;
            report.Say(moves ? "Windows' animation effects are on" : "Windows' animation effects are off: nothing may glide");
            FamilyMotion.Set(true);

            await ShowAsync(500, 0).ConfigureAwait(true);
            report.Expect(!chart.Gliding, "the first draw is settled");
            await ShowAsync(501, 300).ConfigureAwait(true);
            report.Expect(!chart.Gliding, "the first move is settled: there is no pace yet");
            await ShowAsync(502, 300).ConfigureAwait(true);
            report.Expect(chart.Gliding == moves, "the second move glides");
            report.Expect(chart.GlideLead == (moves ? 2 : 0), $"the slot that left is drawn before the line, held out one more ({chart.GlideLead} samples)");
            await ShowAsync(502, 0).ConfigureAwait(true);
            report.Expect(chart.Gliding == moves, "the same slot drawn again keeps its glide");
            await ShowAsync(502, 500).ConfigureAwait(true);
            report.Expect(!chart.Gliding, "the same slot drawn after its glide is at rest");
            await ShowAsync(503, 200).ConfigureAwait(true);
            report.Expect(chart.Gliding == moves, "the next move glides");
            chart.Width = 260;
            await RenderSettle.FramesAsync(2).ConfigureAwait(true);
            report.Expect(!chart.Gliding, "a resize is drawn settled");
            await ShowAsync(504, 300).ConfigureAwait(true);
            await ShowAsync(505, 300).ConfigureAwait(true);
            report.Expect(chart.Gliding == moves, "it glides again at the new width");
            FamilyMotion.Set(false);
            await ShowAsync(506, 300).ConfigureAwait(true);
            report.Expect(!chart.Gliding, "the switch off: the next reading is drawn settled");

            await RenderHarness.SaveAsync(screen, Path.Combine(outDir, "last.png"), Scope).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            FamilyMotion.Set(false);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }
}
#endif
