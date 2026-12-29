#if DEBUG
using System.Text.Json;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Windows.Graphics;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-14342] Debug only: every widget kind this build has, for the checks and the widget audit, from the catalog itself
/// (never a folder name or a regex over the sources, which missed the families' own ids).
/// <c>Themia.exe --render catalog &lt;out.json&gt;</c> writes <c>{"kinds": [{"id", "project", "traits", "metric", "styles",
/// "resizes", "naturals", "states"}]}</c>: the kind's id, the module project that declares it (a family declares several), its traits, whether it is a
/// single metric, its styles, whether it resizes, each look's natural size by style name ("" its default config's: <c>"300x60"</c>) and the states its renders offer (<c>--state</c>): each kind's card is built at its natural size with its
/// default config on a preview host, as a render builds it, and asked once it has loaded (a card that shows its Set up
/// is run for the preview first, as a render does). [S-69] <c>Themia.exe --render states &lt;Kind&gt;</c> prints one
/// kind's entry the same way, on stdout: never scrape a render's error text for them.
/// </summary>
internal static class CatalogDump
{
    public static RenderCommand Command { get; } = new(
        RenderVerb.Render,
        "catalog",
        "<out.json>",
        "every kind of the build: id, project, traits, styles, states [S-14342]",
        async run =>
        {
            var outPath = run.PathArg(0);
            var count = await WriteAsync(run, [.. ModuleCatalog.Widgets.Select(w => w.Id)], outPath).ConfigureAwait(true);
            Console.WriteLine($"catalog: wrote {count} kinds to {outPath}");
            return RenderCommandLine.Passed;
        });

    public static RenderCommand States { get; } = new(
        RenderVerb.Render,
        "states",
        "<Kind>",
        "one kind's catalog entry (id, project, traits, styles, states) as JSON on stdout [S-69]",
        async run =>
        {
            if (!ModuleCatalog.TryFind(run.Arg(0), out var picked))
            {
                throw run.Usage($"no kind '{run.Arg(0)}'");
            }

            await WriteAsync(run, [picked.Id], null).ConfigureAwait(true);
            return RenderCommandLine.Passed;
        });

    /// <summary>
    /// [S-24707] <c>--render library &lt;out.json&gt;</c>: the add page's tree in every language, for the website's widget
    /// library: <c>{"subjects": [{"id", "title": {"en", ..}, "widgets": [{"key", "kind", "preset", "natural", "label",
    /// "description"}]}]}</c>, a family's widgets in their subject, in the page's order, only those a tab of the gallery
    /// shows. themia.app reads it (its scripts/import-library.mjs), so the site never names a widget the app does not have.
    /// </summary>
    public static RenderCommand Library { get; } = new(
        RenderVerb.Render,
        "library",
        "<out.json>",
        "the add page's subjects and widgets, names and descriptions in every language, for the website [S-24707]",
        run =>
        {
            using var stream = CreateFile(run.PathArg(0));
            using var json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
            json.WriteStartObject();
            json.WriteStartArray("subjects");
            var shown = CuratedLayouts.Shown();
            foreach (var subject in AddTree.Browse.Rows.OfType<AddShelf>())
            {
                json.WriteStartObject();
                json.WriteString("id", subject.Id.ToString());
                WriteTexts(json, "title", subject.Title.Text);
                json.WriteStartArray("widgets");
                foreach (var pick in Picks(subject).Where(p => shown.Contains(p.Key)))
                {
                    json.WriteStartObject();
                    json.WriteString("key", pick.Key);
                    json.WriteString("kind", pick.Kind.Value);
                    json.WriteString("preset", pick.Preset);
                    json.WriteString("natural", Natural(SizeFit.Of(pick.CreateConfig())));
                    WriteTexts(json, "label", pick.Label.Text);
                    WriteTexts(json, "description", pick.Describe);
                    json.WriteEndObject();
                }

                json.WriteEndArray();
                json.WriteEndObject();
            }

            json.WriteEndArray();
            json.WriteEndObject();
            return Task.FromResult(RenderCommandLine.Passed);
        });

    /// <summary>What is at home in a folder and the folders inside it, in order.</summary>
    private static IEnumerable<WidgetPick> Picks(AddShelf shelf)
        => shelf.Rows.SelectMany(row => row switch
        {
            AddLeaf { Again: false } leaf => [leaf.Pick],
            AddShelf family => Picks(family),
            _ => Enumerable.Empty<WidgetPick>(),
        });

    private static void WriteTexts(Utf8JsonWriter json, string name, Func<Locale, string> text)
    {
        json.WriteStartObject(name);
        foreach (var locale in LanguageResolver.All)
        {
            json.WriteString(LanguageResolver.Code(locale), text(locale));
        }

        json.WriteEndObject();
    }

    /// <summary>The entries of <paramref name="kinds"/>: to <paramref name="outPath"/> as the catalog, or one kind's entry on stdout.</summary>
    private static async Task<int> WriteAsync(RenderRun run, IReadOnlyList<WidgetId> kinds, string? outPath)
    {
        var page = new StackPanel();
        using var harness = RenderHarness.Open(run);
        harness.MakeWindow("Themia catalog", new ScrollViewer { Content = page }).Show(new SizeInt32(800, 600));
        harness.UseServices(sampleMachine: false);
        var host = harness.CardHost();

        // Every kind's card, as a render places it: its default config at its natural size.
        var cards = new List<WidgetCard>();
        var loaded = new List<Task>();
        foreach (var kind in kinds)
        {
            var model = WidgetInstance.Create(kind, new FracRect(0, 0, 0.1, 0.1));
            var natural = SizeFit.Of(model.Config).Natural;
            var card = harness.Track(new WidgetCard(host, model) { Width = natural.Width, Height = natural.Height });
            var shown = new TaskCompletionSource();
            card.Loaded += (_, _) => shown.TrySetResult();
            loaded.Add(shown.Task);
            page.Children.Add(card);
            cards.Add(card);
        }

        await RenderSettle.SignalAsync(Task.WhenAll(loaded), "every card loaded", TimeSpan.FromSeconds(60)).ConfigureAwait(true);
        foreach (var card in cards.Where(c => c.ShowsSetup))
        {
            card.RunForPreview();
        }

        using var stream = outPath is null ? Console.OpenStandardOutput() : CreateFile(outPath);
        using var json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
        if (outPath is not null)
        {
            json.WriteStartObject();
            json.WriteStartArray("kinds");
        }

        foreach (var card in cards)
        {
            var kind = card.Model.Kind;
            json.WriteStartObject();
            json.WriteString("id", kind.Value);
            json.WriteString("project", ModuleHost.Module(kind).GetType().Assembly.GetName().Name);
            json.WriteString("traits", ModuleCatalog.Of(kind).Traits.ToString());
            json.WriteBoolean("metric", ModuleHost.Module(kind) is MetricModule);
            json.WriteStartArray("styles");
            foreach (var style in WidgetStyles.For(kind))
            {
                json.WriteStringValue(style.Name);
            }

            json.WriteEndArray();

            // [S-20607] The size a new card of each look gets, in DIPs ("" the kind's default config), and whether a user
            // resizes it: every kind but the desktop icon, on both axes ([S-20600]).
            json.WriteBoolean("resizes", SizeFit.Of(WidgetConfig.CreateDefault(kind)).Resizes);
            json.WriteStartObject("naturals");
            json.WriteString(string.Empty, Natural(SizeFit.Of(WidgetConfig.CreateDefault(kind))));
            foreach (var style in WidgetStyles.For(kind))
            {
                var config = WidgetConfig.CreateDefault(kind);
                WidgetStyles.Set(config, style.Value);
                json.WriteString(style.Name, Natural(SizeFit.Of(config)));
            }

            json.WriteEndObject();
            json.WriteStartArray("states");
            foreach (var state in card.View is IWidgetPreviewState preview ? preview.PreviewStates : [])
            {
                json.WriteStringValue(state);
            }

            json.WriteEndArray();
            json.WriteEndObject();
        }

        if (outPath is not null)
        {
            json.WriteEndArray();
            json.WriteEndObject();
        }

        await json.FlushAsync().ConfigureAwait(true);
        return cards.Count;
    }

    private static FileStream CreateFile(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return File.Create(path);
    }

    /// <summary>[S-20607] A sizing's natural as the catalog writes it: "300x30".</summary>
    private static string Natural(WidgetSizing sizing)
        => FormattableString.Invariant($"{sizing.Natural.Width:0.##}x{sizing.Natural.Height:0.##}");
}
#endif
