using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Modules.Tests.Modules;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-23849] Whose data a widget shows, over every module of the build (WR-231). What a widget says it shows is what it really asks for, so one that
/// reads the web cannot leave its source out, and About lists it.
/// </summary>
public sealed partial class DataSourceTests
{
    /// <summary>Every kind as added and as each preset, set up far enough to ask for its data; a stock as a coin and a gallery as Bing's photo too.</summary>
    private static IEnumerable<(WidgetDescriptor Widget, WidgetConfig Config)> Widgets()
    {
        foreach (var module in ModuleRegistry.Widgets)
        {
            var widget = module.Descriptor;
            foreach (var pick in widget.Presets.Select(p => new WidgetPick(widget.Id, p.Key)).Prepend(new WidgetPick(widget.Id)))
            {
                var config = pick.CreateConfig();
                if (config is IPlaced placed)
                {
                    (placed.Latitude, placed.Longitude, placed.PlaceName, placed.UseDeviceLocation) = (-33.87, 151.21, "Sydney", false);
                }

                if (config is StockQuoteConfig stock)
                {
                    stock.Symbol = "MSFT";
                }

                yield return (widget, config);
            }

            switch (widget.CreateDefault())
            {
                case StockQuoteConfig coin:
                    (coin.Symbol, coin.Market) = ("bitcoin", QuoteMarket.Crypto);
                    yield return (widget, coin);
                    break;
                case GalleryConfig gallery:
                    gallery.Source = GallerySource.Bing;
                    yield return (widget, gallery);
                    break;
            }
        }
    }

    private static SyncInterests Asked(WidgetConfig config)
    {
        var view = ViewState.Create("v");
        var widget = WidgetInstance.Create(new WidgetId("clock"), new FracRect(0, 0, 0.1, 0.1));
        widget.Config = config;
        view.AddRange([widget]);
        return SyncInterests.From(new AppState { Views = [view] });
    }

    private static HashSet<DataSource> Wanted(WidgetConfig config)
    {
        var asked = Asked(config);
        var wanted = new HashSet<DataSource>();
        if (asked.Weather.Count + asked.Rain.Count + asked.Hours.Count > 0)
        {
            wanted.Add(DataSources.OpenMeteo);
        }

        if (asked.Air.Count + asked.AirHours.Count > 0)
        {
            wanted.UnionWith(DataSources.Air);
        }

        wanted.UnionWith(asked.Quotes.Select(q => q.Market == QuoteMarket.Crypto ? DataSources.CoinGecko : DataSources.YahooFinance));
        if (asked.Rates is not null)
        {
            wanted.Add(DataSources.EuropeanCentralBank);
        }

        // The two asked by the card itself, not by the sync.
        if (config is GalleryConfig { Source: GallerySource.Bing })
        {
            wanted.Add(DataSources.Bing);
        }

        if (config is Themia.Widget.NetworkFacts.NetworkMetricConfig { ShowsPublicAddress: true })
        {
            wanted.Add(DataSources.Ipify);
        }

        return wanted;
    }

    [Fact]
    public void S23849_a_widget_names_the_services_it_asks_and_no_other()
    {
        var wrong = Widgets()
            .Where(w => !Wanted(w.Config).SetEquals(w.Widget.Sources(w.Config)))
            .Select(w => $"{w.Widget.Id}: asks {string.Join(", ", Wanted(w.Config).Select(s => s.Name))}, says {string.Join(", ", w.Widget.Sources(w.Config).Select(s => s.Name))}")
            .ToList();
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));

        // Every service there is, is somebody's.
        var said = Widgets().SelectMany(w => w.Widget.Sources(w.Config)).ToHashSet();
        Assert.Equal([], All().Except(said));
    }

    /// <summary>A new kind of thing asked of the web has to be given its source in <see cref="Wanted"/>, or be the user's own here.</summary>
    [Fact]
    public void S23849_everything_the_sync_asks_for_is_a_services_or_the_users_own()
    {
        string[] own = ["Mail", "Calendar", "Contacts", "Tasks", "Feeds", "Services", "AccountInterval", "None"];
        string[] services = ["Weather", "Quotes", "Air", "Rain", "Hours", "AirHours", "Rates"];
        Assert.Equal(
            own.Concat(services).Order(StringComparer.Ordinal),
            typeof(SyncInterests).GetProperties().Select(p => p.Name).Where(n => n != "EqualityContract").Order(StringComparer.Ordinal));
    }

    /// <summary>A widget that asks from its card alone (a graph's hours, a picture) is caught by its code: what it reads of the host.</summary>
    [Fact]
    public void S23849_a_module_that_reads_a_web_answer_says_whose_it_is()
    {
        var widgets = Path.Combine(Path.GetDirectoryName(Here())!, "..", "..", "src", "Widgets");
        var silent = new List<string>();
        var reading = 0;
        foreach (var folder in Directory.EnumerateDirectories(widgets, "Themia.Widget.*"))
        {
            var code = string.Concat(Directory.EnumerateFiles(folder, "*.cs").Select(File.ReadAllText));
            if (Reads().IsMatch(code))
            {
                reading++;
                if (!code.Contains("DataSources.", StringComparison.Ordinal))
                {
                    silent.Add(Path.GetFileName(folder));
                }
            }
        }

        Assert.Empty(silent);
        Assert.True(reading >= 8, $"only {reading} modules read the web");
    }

    /// <summary>[S-23849] "the sources in the individual widgets should not be shown there anymore, all the sources should be listed under an own section in about."</summary>
    [Fact]
    public void S23849_no_widgets_settings_name_a_source_or_link_to_one()
    {
        foreach (var (widget, config) in Widgets().Where(w => w.Widget.Sources(w.Config).Count > 0))
        {
            var menu = new WidgetMenuLines(() => { });
            ModuleRegistry.Widgets.Single(m => m.Descriptor == widget).MenuLines(menu, config);
            HostLines.Add(menu, config);
            foreach (var source in widget.Sources(config))
            {
                Assert.DoesNotContain(menu.Lines.OfType<SettingsCommand>(), l => l.Text.Contains(source.Name, StringComparison.Ordinal) || l.Value == source.Site.Host);
            }
        }
    }

    /// <summary>[S-23849] What About lists is every source there is, each once, so also every one a module names.</summary>
    [Fact]
    public void S23849_every_source_a_module_names_is_on_abouts_list()
    {
        Assert.Equal(All().OrderBy(s => s.Name, StringComparer.Ordinal), DataSources.All.OrderBy(s => s.Name, StringComparer.Ordinal));
        Assert.Equal([], Widgets().SelectMany(w => w.Widget.Sources(w.Config)).Distinct().Except(DataSources.All));
    }

    [Fact]
    public void S23849_every_source_is_a_secure_address_with_a_name_of_its_own()
    {
        var all = All();
        Assert.Equal(all.Count, all.Select(s => s.Name).Distinct(StringComparer.Ordinal).Count());
        Assert.All(all, s => Assert.Equal(Uri.UriSchemeHttps, s.Site.Scheme));
        Assert.All(all, s => Assert.True(s.Licence is null || s.Licence.Value.Text.Scheme == Uri.UriSchemeHttps));
    }

    private static List<DataSource> All()
        => [.. typeof(DataSources).GetProperties().Select(p => p.GetValue(null)).OfType<DataSource>()];

    [GeneratedRegex(@"\bhost\.(Weather|Quotes|Rates)\b|\bBingPhoto\b|\bGallerySource\.Bing\b|\bSources\.PublicAddress\b|\bPublicAddressLifetime\b|\bHttpClient\b")]
    private static partial Regex Reads();

    private static string Here([CallerFilePath] string here = "") => here;
}
