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
/// column comes, and names each text of an item both show that left, or that is cut and was not. PASS or FAIL.
/// </summary>
internal static class ListColumnsCheck
{
    private const string Scope = "list-columns", Sample = "sample";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        Scope,
        "<out.txt> [--kinds a,b]",
        "every list kind's items in one column and just after in two: no text of an item leaves or is cut, PASS or FAIL [S-21600]",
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

                // Where the second column comes, and where a sentence item's own column does ([S-21601]).
                foreach (var seam in new[] { 2 * least, ItemRows.WideFrom }.Distinct())
                {
                    var (before, _) = await SaysAsync(page, host, kind.Id, seam - GridGeometry.CellDip).ConfigureAwait(true);
                    var (after, _) = await SaysAsync(page, host, kind.Id, seam).ConfigureAwait(true);
                    if (before.Count == 0)
                    {
                        report.Say($"{kind.Id}: draws no list item at {seam:0} (not judged)");
                        continue;
                    }

                    var both = before.Keys.Where(after.ContainsKey).ToList();
                    var left = both.SelectMany(id => before[id].Except(after[id])).Distinct().ToList();
                    report.Expect(both.Count > 0 && left.Count == 0, $"{kind.Id}: its items say at {seam:0} wide all they said at {seam - GridGeometry.CellDip:0} ({both.Count} items, {both.Sum(id => before[id].Count)} texts{(left.Count == 0 ? string.Empty : "; left or cut: " + string.Join(" | ", left))})");
                }
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>A text without the dot that joins it to the one after it ("Contoso Chat ·"): a joiner is no fact.</summary>
    private static string Fact(string text) => text.EndsWith(" ·", StringComparison.Ordinal) ? text[..^2] : text;

    /// <summary>The texts that stand whole in each item a sample card <paramref name="width"/> wide draws, by the item's id, and the least width its kind gives a column.</summary>
    private static async Task<(Dictionary<string, List<string>> Texts, double Least)> SaysAsync(Canvas page, NoticeRender.RenderCardHost host, WidgetId kind, double width)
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
            var texts = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var view in ListDrawCheck.All<ItemView>(cards[0]).Where(v => v is { ActualWidth: > 0, Visibility: Microsoft.UI.Xaml.Visibility.Visible, Item: not null }))
            {
                texts[view.Item!.Id] = [.. ListDrawCheck.All<TextBlock>(view).Where(t => t is { ActualWidth: > 0, IsTextTrimmed: false, Visibility: Microsoft.UI.Xaml.Visibility.Visible } && t.Text.Length > 0).Select(t => Fact(t.Text))];
            }

            var list = ListDrawCheck.All<ItemList>(cards[0]).FirstOrDefault();
            return (texts, list?.ColumnLeast ?? ItemLayout.ColumnLeast);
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
