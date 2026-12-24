#if DEBUG
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-21600] Debug only: a list stands in columns only where each column still holds everything the row said in one column just before.
/// <c>Themia.exe --check list-columns &lt;out.txt&gt; [--kinds a,b]</c> draws every list kind's sample one step under and at the width its second
/// column comes, and names each text of its first item that left. PASS or FAIL.
/// </summary>
internal static class ListColumnsCheck
{
    private const string Scope = "list-columns", Sample = "sample";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        Scope,
        "<out.txt> [--kinds a,b]",
        "every list kind's first item in one column and just after in two: no text of it leaves, PASS or FAIL [S-21600]",
        run => RunAsync(run, run.PathArg(0)));

    private static async Task<int> RunAsync(RenderRun run, string outPath)
    {
        var report = new CheckReport(Scope, outPath);
        try
        {
            const double Width = 1400, Height = 400;
            var page = new Canvas { Width = Width, Height = Height };
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            var window = harness.MakeWindow("Themia list columns check", new Grid { Children = { page } });
            UiLanguage.ApplyLanguageOnly(page);
            window.Show(Width, Height);
            harness.UseServices(sampleMachine: true);
            var host = harness.CardHost();
            var chosen = run.Option("--kinds")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var kind in ModuleCatalog.Widgets.Where(d => typeof(IListLayout).IsAssignableFrom(d.ConfigType) || typeof(Themia.Sdk.Kit.IKitRows).IsAssignableFrom(d.ConfigType)))
            {
                if (chosen is not null && !chosen.Contains(kind.Id.ToString(), StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                var (_, least) = await SaysAsync(page, host, kind.Id, 2 * ItemLayout.ColumnLeast).ConfigureAwait(true);
                var two = 2 * least;
                var (before, _) = await SaysAsync(page, host, kind.Id, two - GridGeometry.CellDip).ConfigureAwait(true);
                var (after, _) = await SaysAsync(page, host, kind.Id, two).ConfigureAwait(true);
                if (before.Count == 0)
                {
                    report.Say($"{kind.Id}: draws no list item at {two:0} (not judged)");
                    continue;
                }

                var left = before.Except(after).ToList();
                report.Expect(left.Count == 0, $"{kind.Id}: its first item says at {two:0} wide all it said at {two - GridGeometry.CellDip:0} ({before.Count} texts{(left.Count == 0 ? string.Empty : "; left: " + string.Join(" | ", left))})");
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>The texts of the first item a sample card <paramref name="width"/> wide draws, and the least width its kind gives a column.</summary>
    private static async Task<(List<string> Texts, double Least)> SaysAsync(Canvas page, NoticeRender.RenderCardHost host, WidgetId kind, double width)
    {
        var cards = new List<WidgetCard>();
        try
        {
            host.FixtureState = Sample;
            WidgetRender.Place(page, host, kind, null, [new CheckedSize(Sample, width, 250)], cards);
            await RenderHarness.SettleAsync(page, $"{Scope} {kind}").ConfigureAwait(true);
            if (cards[0].View is IWidgetPreviewState preview && preview.PreviewStates.Contains(Sample))
            {
                await preview.ShowPreviewStateAsync(Sample).ConfigureAwait(true);
                await RenderHarness.SettleAsync(page, $"{Scope} {kind}").ConfigureAwait(true);
            }

            cards[0].UpdateLayout();
            var first = ListDrawCheck.All<ItemView>(cards[0]).FirstOrDefault(v => v is { ActualWidth: > 0, Visibility: Microsoft.UI.Xaml.Visibility.Visible } && ListDrawCheck.Texts(v).Any());
            var list = ListDrawCheck.All<ItemList>(cards[0]).FirstOrDefault();
            return (first is null ? [] : [.. ListDrawCheck.Texts(first).Where(t => t.Length > 0)], list?.ColumnLeast ?? ItemLayout.ColumnLeast);
        }
        finally
        {
            foreach (var card in cards)
            {
                card.Detach();
                page.Children.Remove(card);
            }

            page.Children.Clear();
        }
    }
}
#endif
