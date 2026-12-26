#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24180] Debug only: <c>Themia.exe --check type-tokens &lt;out.txt&gt; [--kinds a,b]</c> changes the design's type tokens under live cards,
/// one of every kind at its natural size on its sample, as the Appearance page does: figures of one width on, off, on and off again, each
/// change applied and laid out with nothing thrown, every text's figures as the design has them; then the number weight at its ends ([S-24184]). Turned off, it ended Themia until 2026-12-26.
/// PASS or FAIL.
/// </summary>
internal static class TypeTokensCheck
{
    private const string Scope = "type-tokens";

    /// <summary>How many cards stand on the page at once.</summary>
    private const int AtOnce = 12;

    /// <summary>The page the cards stand on.</summary>
    private const double PageWidth = 2400, PageHeight = 1600;

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "type-tokens",
        "<out.txt> [--kinds a,b]",
        "a live card of every kind while the type settings change: figures of one width on and off twice, nothing thrown, every text as the design has it, PASS or FAIL [S-24180]",
        run => RunAsync(run, run.PathArg(0)));

    private static async Task<int> RunAsync(RenderRun run, string outPath)
    {
        var report = new CheckReport(Scope, outPath);
        Log.AddSink(static record =>
        {
            if (record.Level >= LogLevel.Error)
            {
                Console.WriteLine(LogFormat.Record(record));
            }
        });

        try
        {
            var page = new Canvas { Width = PageWidth, Height = PageHeight };
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            var window = harness.MakeWindow("Themia type tokens check", new Grid { Children = { page } });
            UiLanguage.ApplyLanguageOnly(page);
            window.Show(page.Width, page.Height);
            harness.UseServices(sampleMachine: true);
            var only = run.Option("--kinds")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.Ordinal);
            var kinds = ModuleCatalog.Widgets.Select(d => d.Id).Where(k => only is null || only.Contains(k.Value)).ToList();
            var most = 0;
            foreach (var some in kinds.Chunk(AtOnce))
            {
                page.Children.Clear();

                // [S-24184] Drawn with the numbers in a weight of their own: a text written after its step was set has it too.
                var apart = harness.Design.Clone();
                (apart.Tokens.ReadoutWeight, apart.Tokens.HeaderWeight) = (TypeWeight.Bold, TypeWeight.Medium);
                DesignApplier.Apply(apart);
                var cards = new List<WidgetCard>();
                foreach (var kind in some)
                {
                    cards.Add(await SampleAsync(page, harness, kind).ConfigureAwait(true));
                }

                await RenderHarness.SettleAsync(page, string.Join(", ", some), looks: false).ConfigureAwait(true);
                for (var i = 0; i < cards.Count; i++)
                {
                    var wrong = ListDrawCheck.All<TextBlock>(cards[i]).Where(t => t.FontWeight.Weight != Family.WeightOf(t).Weight).Select(t => t.Text).ToList();
                    report.Expect(wrong.Count == 0, $"{some[i]}: drawn with bold numbers, {wrong.Count} texts in another weight{string.Concat(wrong.Take(3).Select(t => $" (\"{t}\")"))}");
                }

                DesignApplier.Apply(harness.Design);
                page.UpdateLayout();
                Figures(report, harness.Design, page, some, cards);
                Numbers(report, harness.Design, page, some, cards);
                foreach (var card in cards)
                {
                    card.Detach();
                }

                most = Math.Max(most, Family.OnSteps);
            }

            // Taken down, they are let go.
            page.Children.Clear();
            for (var i = 0; i < 10; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                await Task.Delay(50).ConfigureAwait(true);
            }

            var left = Family.OnSteps;
            report.Expect(left < most / 2, $"{most} texts and runs on a step at most, {left} once every card was gone");

            report.Expect(kinds.Count > 0, $"{kinds.Count} kinds");
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>A card of <paramref name="kind"/> at its natural size on its sample.</summary>
    private static async Task<WidgetCard> SampleAsync(Canvas page, RenderHarness harness, WidgetId kind)
    {
        var tiers = SizeFit.CheckedAt(SizeFit.Of(kind, null));
        var placed = new List<WidgetCard>();
        WidgetRender.Place(page, harness.CardHost(), kind, null, [tiers.FirstOrDefault(t => t.Name == "natural") is { Width: > 0 } natural ? natural : tiers[0]], placed);
        page.UpdateLayout();
        var card = placed[0];
        if (card.ShowsSetup)
        {
            card.RunForPreview();
        }

        if (card.View is IWidgetPreviewState preview && preview.PreviewStates.Contains("sample"))
        {
            await preview.ShowPreviewStateAsync("sample").ConfigureAwait(true);
        }

        return card;
    }

    /// <summary>
    /// [S-24184] The number weight at its ends, the titles' at the other: every text in the weight of what it says, numbers at every size in the
    /// numbers', and none cut that was whole.
    /// </summary>
    private static void Numbers(CheckReport report, DesignState design, Canvas page, IReadOnlyList<WidgetId> kinds, List<WidgetCard> cards)
    {
        List<TextBlock> Texts(WidgetCard card) => [.. ListDrawCheck.All<TextBlock>(card).Where(t => Family.OnStep(t) && t.Text.Length > 0)];
        var cut = cards.SelectMany(Texts).Where(t => t.IsTextTrimmed).ToHashSet();
        foreach (var (number, name) in new[] { (TypeWeight.Bold, TypeWeight.Medium), (TypeWeight.Light, TypeWeight.Semibold), (TypeWeight.Semibold, TypeWeight.Semibold) })
        {
            var next = design.Clone();
            next.Tokens.ReadoutWeight = number;
            next.Tokens.HeaderWeight = name;
            DesignApplier.Apply(next);
            page.UpdateLayout();
            for (var i = 0; i < cards.Count; i++)
            {
                var texts = Texts(cards[i]);
                var wrong = texts.Where(t => t.FontWeight.Weight != Family.WeightOf(t).Weight).ToList();
                var lost = texts.Where(t => t.IsTextTrimmed && !cut.Contains(t) && FigureText.Is(t.Text)).ToList();
                var runs = texts.SelectMany(t => t.Inlines.OfType<Run>()).Count(r => FigureText.Is(r.Text) && r.FontWeight.Weight == (int)number);
                report.Expect(wrong.Count == 0 && lost.Count == 0, $"{kinds[i]}: numbers {number}: {runs} in it, {wrong.Count} texts in another weight, {lost.Count} cut{string.Concat(wrong.Concat(lost).Take(3).Select(t => $" (\"{t.Text}\")"))}");
            }
        }
    }

    private static void Figures(CheckReport report, DesignState design, Canvas page, IReadOnlyList<WidgetId> kinds, List<WidgetCard> cards)
    {
        int[] Counted() => [.. cards.Select(c => ListDrawCheck.All<TextBlock>(c).Count(Family.OnStep))];
        var before = Counted();
        for (var i = 0; i < 3; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        var after = Counted();
        for (var i = 0; i < cards.Count; i++)
        {
            report.Expect(after[i] == before[i], $"{kinds[i]}: {before[i]} texts on a step, {after[i]} once the memory was tidied");
        }

        foreach (var on in new[] { true, false, true, false })
        {
            var next = design.Clone();
            next.Tokens.TabularNumerals = on;
            try
            {
                // Applied as the page applies it (which logs what it cannot), then once more for what it threw.
                DesignApplier.Apply(next);
                Family.Restyle();
                page.UpdateLayout();
            }
            catch (Exception ex)
            {
                Log.Error(Scope, "a change of the type threw", ex);
                report.Fail($"figures of one width {(on ? "on" : "off")}: {ex.GetType().Name} 0x{ex.HResult:X8} ({string.Join(", ", kinds)})");
                continue;
            }

            for (var i = 0; i < cards.Count; i++)
            {
                var texts = ListDrawCheck.All<TextBlock>(cards[i]).Where(Family.OnStep).ToList();
                var wrong = texts.Where(t => Typography.GetNumeralAlignment(t) != (Family.Tabular(t) ? FontNumeralAlignment.Tabular : FontNumeralAlignment.Normal)).ToList();
                report.Expect(wrong.Count == 0, $"{kinds[i]}: figures of one width {(on ? "on" : "off")}: {texts.Count} texts, {wrong.Count} other than the design's{(wrong.Count > 0 ? $" (\"{wrong[0].Text}\")" : string.Empty)}");
            }
        }
    }
}
#endif
