#if DEBUG
using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-6731] Debug only: the family's render walk. <c>Themia.exe --check family &lt;out.json&gt;
/// [--theme light|dark] [--kinds a,b]</c> draws every kind (or those named) at its min, natural and max
/// ([S-2448], each box fitted into its sizing), in its
/// default state, each of its preview states (not the interaction ones: a hover, a press, a lasso)
/// and each of its styles (at its first data state), off-screen as <c>--render widget</c> does, walks
/// what each card's header, view and Set up row draw (<see cref="FamilyWalk"/>) and judges every
/// element by <see cref="FamilyCheck"/>. Writes the findings per kind (each with its count and the
/// first variant it was seen in) and prints one line per kind; <c>scripts/family-check.ps1</c> runs
/// it for both themes and holds the result to its baseline: the walk itself passes once the findings are written (a kind
/// this build does not have is a usage error). The theme, as for every render, is chosen before the resources load.
/// </summary>
internal static class FamilyCheckRender
{
    private const string Scope = "family-check";

    /// <summary>Interaction states: they say nothing about the family's look.</summary>
    private static readonly HashSet<string> Skip = new(StringComparer.Ordinal)
    {
        "hover", "pressed", "focus", "hovered", "selected", "lasso", "inactive", "fullname", "packaged", "unknown",
        "confirm", "editing", "open", "linked", "sticker", "file", "dropTarget",

        // [S-13950] An inline box open: the platform's text box, what the inline check measures.
        "adding", "typing", "renaming", "search", "searching", "searchClosed", "opened", "openedTyping", "openedClosed", "editingLong",
    };

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "family",
        "<out.json> [--theme light|dark] [--kinds a,b]",
        """
        every kind (or those named) at its min, natural and max, in its default state, each preview state and each style,
        its header, view and Set up row walked and every element judged by the family's rules [S-6731]: the findings per kind
        to out.json (exit 0 once written; a kind this build does not have: 64); scripts/family-check.ps1 runs both themes
        and holds the findings to its baseline
        """,
        RunAsync,

        // Dark unless --theme light: the walk is always of one theme, chosen before the resources load.
        Theme: args => string.Equals(RenderCommandLine.Option(args, "--theme"), "light", StringComparison.OrdinalIgnoreCase) ? AppTheme.Light : AppTheme.Dark);

    private static async Task<int> RunAsync(RenderRun run)
    {
        var outPath = run.PathArg(0);
        var only = run.Option("--kinds")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.Ordinal);
        var kinds = ModuleCatalog.Widgets.Select(d => d.Id).Where(id => only is null || only.Contains(id.Value)).ToList();

        // [S-14342] A kind this build does not have is named and fails the walk: never "no finding" over nothing.
        if (only?.Except(kinds.Select(k => k.Value), StringComparer.Ordinal).ToList() is { Count: > 0 } unknown)
        {
            throw run.Usage($"no such kind in this build: {string.Join(", ", unknown)}");
        }

        var results = new SortedDictionary<string, SortedDictionary<string, (int Count, string First)>>(StringComparer.Ordinal);
        var walkedByKind = new Dictionary<string, int>(StringComparer.Ordinal);

        // [S-2448] A kind is walked at its range (min, natural, max): the page holds the largest of them.
        var (width, height) = (0.0, 0.0);
        foreach (var kind in kinds)
        {
            foreach (var style in (IEnumerable<int?>)[null, .. WidgetStyles.For(kind).Select(s => (int?)s.Value)])
            {
                var (w, h) = WidgetRender.PageSize([.. SizeFit.CheckedAt(SizeFit.Of(kind, style))]);
                (width, height) = (Math.Max(width, w), Math.Max(height, h));
            }
        }

        var page = new Canvas { Width = width, Height = height };
        using var harness = RenderHarness.Open(run);
        harness.PutDesignInForce();
        var window = harness.MakeWindow("Themia family check", new Grid { Children = { page } });
        UiLanguage.ApplyLanguageOnly(page);
        window.Show(width, height);
        ConfirmFlyout.RenderInWindow = true;
        harness.UseServices(sampleMachine: false);
        var host = harness.CardHost();

        foreach (var kind in kinds)
        {
            var found = new SortedDictionary<string, (int Count, string First)>(StringComparer.Ordinal);
            results[kind.Value] = found;
            var walked = 0;
            foreach (var (state, style) in await VariantsAsync(page, host, kind).ConfigureAwait(true))
            {
                var name = (state ?? "default") + (style is null ? string.Empty : "/" + style.Value.Name);
                walked += await CheckAsync(page, host, kind, state, style?.Value, [.. SizeFit.CheckedAt(SizeFit.Of(kind, style?.Value))], name, found).ConfigureAwait(true);
            }

            // A kind whose cards drew nothing was not checked: that is a finding of its own.
            if (walked == 0)
            {
                found["nothing drawn"] = (1, "default");
            }

            walkedByKind[kind.Value] = walked;
            Console.WriteLine($"family-check: {kind.Value} {found.Count} findings ({found.Values.Sum(f => f.Count)} offending) over {walked} elements");
        }

        Write(outPath, harness.Design.Theme == AppTheme.Light ? AppTheme.Light : AppTheme.Dark, results, walkedByKind);
        Console.WriteLine($"family-check: wrote {outPath}");
        return RenderCommandLine.Passed;
    }

    /// <summary>A kind's variants: its default, its preview states and its styles at its first data state.</summary>
    private static async Task<List<(string? State, (int Value, string Name)? Style)>> VariantsAsync(Canvas page, IWidgetCardHost host, WidgetId kind)
    {
        // One card tells the kind's states.
        var probe = new List<WidgetCard>();
        WidgetRender.Place(page, host, kind, null, [SizeFit.CheckedAt(SizeFit.Of(kind))[1]], probe);
        await RenderHarness.SettleAsync(page, $"{kind.Value}'s states").ConfigureAwait(true);
        var states = probe[0].View is IWidgetPreviewState preview ? preview.PreviewStates.Where(s => !Skip.Contains(s)).ToList() : [];
        Clear(page, probe);

        var variants = new List<(string?, (int, string)?)> { (null, null) };
        variants.AddRange(states.Select(s => ((string?)s, ((int, string)?)null)));
        var data = states.FirstOrDefault(s => s is not ("armed" or "failed" or "unavailable"));
        variants.AddRange(WidgetStyles.For(kind).Skip(1).Select(s => (data, ((int, string)?)(s.Value, s.Name))));
        return variants;
    }

    /// <summary>Check one variant at <paramref name="tiers"/>: the number of elements walked, 0 when nothing was drawn.</summary>
    private static async Task<int> CheckAsync(Canvas page, NoticeRender.RenderCardHost host, WidgetId kind, string? state, int? style, List<CheckedSize> tiers, string variant, SortedDictionary<string, (int Count, string First)> found)
    {
        var cards = new List<WidgetCard>();
        var walked = 0;
        host.FixtureState = state;
        try
        {
            var labels = WidgetRender.Place(page, host, kind, style, tiers, cards);
            await RenderHarness.SettleAsync(page, variant).ConfigureAwait(true);

            if (state is not null)
            {
                foreach (var card in cards)
                {
                    if (card.ShowsSetup)
                    {
                        card.RunForPreview();
                    }

                    if (card.View is IWidgetPreviewState preview)
                    {
                        await preview.ShowPreviewStateAsync(state).ConfigureAwait(true);
                    }
                }

                // [S-11603] A state that holds its own items is judged at their size.
                tiers = WidgetRender.Refit(page, cards, labels, tiers);
                await RenderHarness.SettleAsync(page, variant).ConfigureAwait(true);
            }

            // [S-6737] The one-readout widgets, the only ones a Hero step is allowed in, by their module's trait.
            var oneReadout = ReadoutRules.OneReadout(ModuleCatalog.Of(kind).Traits);
            var palette = FamilyWalk.Palette(cards[0]);
            var accent = FamilyWalk.Accent();
            for (var i = 0; i < cards.Count; i++)
            {
                // [S-21481] A clock on no card fits its time to its box.
                var stands = new FamilyCard(cards[i].ActualWidth, cards[i].ActualHeight, kind.Value == "clock" && !cards[i].DrawsSurface);
                foreach (var root in cards[i].FamilyRoots())
                {
                    FamilyWalk.Visit(root, fe =>
                    {
                        walked++;
                        foreach (var fact in FamilyWalk.Facts(fe))
                        {
                            foreach (var finding in FamilyCheck.Findings(fact, oneReadout, palette, accent, stands))
                            {
                                var key = $"{fact.Type} {finding}";
                                found[key] = found.TryGetValue(key, out var seen) ? (seen.Count + 1, seen.First) : (1, $"{variant} {tiers[i].Name}");
                            }
                        }
                    });
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"{kind.Value} {variant} could not be checked", ex);
            found[$"render failed: {ex.GetType().Name}"] = (1, variant);
        }
        finally
        {
            Clear(page, cards);
        }

        return walked;
    }

    private static void Clear(Canvas page, List<WidgetCard> cards)
    {
        foreach (var card in cards)
        {
            card.Detach();
        }

        page.Children.Clear();
    }

    private static void Write(string path, AppTheme theme, SortedDictionary<string, SortedDictionary<string, (int Count, string First)>> results, Dictionary<string, int> walked)
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        using var stream = File.Create(path);
        using var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
        w.WriteStartObject();
        w.WriteString("theme", theme == AppTheme.Light ? "light" : "dark");
        w.WriteStartObject("kinds");
        foreach (var (kind, found) in results)
        {
            w.WriteStartArray(kind);
            foreach (var (finding, (count, first)) in found)
            {
                w.WriteStartObject();
                w.WriteString("finding", finding);
                w.WriteString("rule", FamilyCheck.Rule(finding));
                w.WriteNumber("count", count);
                w.WriteString("first", first);
                w.WriteEndObject();
            }

            w.WriteEndArray();
        }

        w.WriteEndObject();

        // How many elements each kind's cards drew and were judged: a check over nothing is no check.
        w.WriteStartObject("walked");
        foreach (var (kind, count) in walked.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            w.WriteNumber(kind, count);
        }

        w.WriteEndObject();
        w.WriteEndObject();
    }
}
#endif
