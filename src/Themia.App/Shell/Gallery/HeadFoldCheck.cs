#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24471] Debug only: when a widget gives its title bar up. <c>Themia.exe --check head-fold &lt;out.txt&gt; [--kinds a,b]</c> draws every kind with a title
/// bar, a list in each of its styles, at its natural and its least width and every height of whole cells up to its natural one. The bar never comes, goes
/// and comes again as the card grows, and a list has it, over its items, wherever it and one whole item fit. Says from what height each has it. PASS or FAIL.
/// </summary>
internal static class HeadFoldCheck
{
    private const string Scope = "head-fold", Sample = "sample";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        Scope,
        "<out.txt> [--kinds a,b]",
        "every kind's title bar, one grid cell of height at a time: a list keeps it and its style down to one whole item, PASS or FAIL [S-24471]",
        run => RunAsync(run, run.PathArg(0)));

    private static async Task<int> RunAsync(RenderRun run, string outPath)
    {
        var report = new CheckReport(Scope, outPath);
        try
        {
            const double Width = 1300, Height = 500;
            var page = new Canvas { Width = Width, Height = Height };
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            var window = harness.MakeWindow("Themia head fold check", new Grid { Children = { page } });
            UiLanguage.ApplyLanguageOnly(page);
            window.Show(Width, Height);
            harness.UseServices(sampleMachine: true);
            var host = harness.CardHost();
            var chosen = run.Option("--kinds")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var kind in ModuleCatalog.Widgets.Where(d => typeof(IHeaded).IsAssignableFrom(d.ConfigType)))
            {
                if (chosen is not null && !chosen.Contains(kind.Id.ToString(), StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                var styles = typeof(IListLayout).IsAssignableFrom(kind.ConfigType) || typeof(IItemList).IsAssignableFrom(kind.ConfigType) ? WidgetStyles.For(kind.Id).Select(s => ((int?)s.Value, s.Name)).ToList() : [];
                foreach (var (style, name) in styles.Count == 0 ? [(null, string.Empty)] : styles)
                {
                    var tiers = SizeFit.CheckedAt(SizeFit.Of(kind.Id, style));
                    var natural = tiers.FirstOrDefault(t => t.Name == "natural") is { Width: > 0 } picked ? picked : tiers[0];
                    foreach (var width in new[] { natural.Width, 160.0 }.Distinct())
                    {
                        await WalkAsync(report, page, host, kind, style, $"{kind.Id} {name}".Trim(), width, Math.Min(260, Math.Ceiling(natural.Height / 10) * 10)).ConfigureAwait(true);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    private static async Task WalkAsync(CheckReport report, Canvas page, IWidgetCardHost host, WidgetDescriptor kind, int? style, string what, double width, double tallest)
    {
        var cards = new List<WidgetCard>();
        var step = GridGeometry.CellDip;
        try
        {
            var sizes = Enumerable.Range(3, Math.Max(1, (int)(tallest / step) - 2)).Select(n => new CheckedSize($"h{n}", width, n * step)).ToList();
            WidgetRender.Place(page, host, kind.Id, style, sizes, cards);
            await RenderHarness.SettleAsync(page, $"{Scope} {what}").ConfigureAwait(true);
            foreach (var card in cards)
            {
                if (card.ShowsSetup)
                {
                    card.RunForPreview();
                }

                if (card.View is IWidgetPreviewState preview && preview.PreviewStates.Contains(Sample))
                {
                    await preview.ShowPreviewStateAsync(Sample).ConfigureAwait(true);
                }
            }

            await RenderHarness.SettleAsync(page, $"{Scope} {what}").ConfigureAwait(true);
            var stands = new List<bool>();
            var least = double.PositiveInfinity;
            foreach (var card in cards)
            {
                card.UpdateLayout();
                var frame = ListDrawCheck.All<HeadFrame>(card).FirstOrDefault();
                least = frame is { OfList: true } ? frame.ListLeast : double.PositiveInfinity;
                stands.Add(frame is not null && frame.Head.Visibility == Visibility.Visible && frame.Head.ActualHeight > 0);
            }

            if (!stands.Contains(true))
            {
                report.Say($"{Scope}: {what} {width:0} wide: no title bar up to {tallest:0} high");
                return;
            }

            var from = stands.IndexOf(true);
            var gone = Enumerable.Range(from, stands.Count - from).Where(i => !stands[i]).ToList();
            report.Say($"{Scope}: {what} {width:0} wide: its title bar from {sizes[from].Height:0} high{(double.IsFinite(least) ? $", itself and one item {least:0.#}" : string.Empty)}");
            report.Expect(gone.Count == 0, $"{what} {width:0} wide: once its title bar stands it stands in every higher card{(gone.Count > 0 ? $", not at {sizes[gone[0]].Height:0}" : string.Empty)}");
            if (double.IsFinite(least) && width >= 160)
            {
                var early = sizes.Zip(stands).Where(s => s.First.Height >= Math.Min(100, least) - 0.01 && !s.Second).Select(s => s.First.Height).ToList();
                report.Expect(early.Count == 0, $"{what} {width:0} wide: its title bar stands wherever it and one item do{(early.Count > 0 ? $", not at {string.Join(", ", early)}" : string.Empty)}");
            }
        }
        finally
        {
            foreach (var card in cards)
            {
                card.Detach();
            }

            page.Children.Clear();
        }
    }
}
#endif
