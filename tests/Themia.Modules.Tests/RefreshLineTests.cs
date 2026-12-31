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
/// [S-20660]..[S-20662] The Refresh line over every module of the build: on the page of every widget whose data has a shared
/// cadence and on no other, what it says it follows being what the sync really asks its source at.
/// </summary>
public sealed class RefreshLineTests
{
    /// <summary>Every kind as added and as each preset, set up far enough to ask for its data.</summary>
    private static IEnumerable<(string Name, WidgetConfig Config)> Widgets()
    {
        foreach (var module in ModuleRegistry.Widgets)
        {
            var id = module.Descriptor.Id;
            foreach (var pick in module.Descriptor.Presets.Select(p => new WidgetPick(id, p.Key)).Prepend(new WidgetPick(id)))
            {
                var config = pick.CreateConfig();
                if (config is IPlaced placed)
                {
                    (placed.Latitude, placed.Longitude, placed.PlaceName, placed.UseDeviceLocation) = (-33.87, 151.21, "Sydney", false);
                }

                switch (config)
                {
                    case StockQuoteConfig stock:
                        stock.Symbol = "MSFT";
                        break;
                    case RssConfig feeds:
                        feeds.Feeds = [new RssFeed { Url = "https://a.example/feed" }];
                        break;
                }

                yield return (pick.Preset is { } preset ? $"{id} ({preset})" : id.Value, config);
            }
        }
    }

    private static SyncInterests Asked(WidgetConfig config, CadenceRow row, int minutes)
    {
        var view = ViewState.Create("v");
        var widget = WidgetInstance.Create(new WidgetId("clock"), new FracRect(0, 0, 0.1, 0.1));
        widget.Config = config;
        view.AddRange([widget]);
        var state = new AppState { Views = [view] };
        UpdateCadence.Set(state.Preferences.Refresh, row, minutes);
        return SyncInterests.From(state);
    }

    /// <summary>Whether <paramref name="row"/> changes how often this widget's data is asked, read off the sync itself.</summary>
    private static bool Follows(WidgetConfig config, CadenceRow row)
    {
        var (often, daily) = (Asked(config, row, 60), Asked(config, row, 24 * 60));

        // The accounts' interval is one for all of them, whatever widgets there are: it is this widget's where it asks them.
        return row == HostCadences.Accounts
            ? often.Mail.Count + often.Calendar.Count + often.Tasks.Count > 0
            : often.Key() != daily.Key();
    }

    [Fact]
    public void S20660_a_widgets_cadence_is_the_one_the_sync_asks_its_data_at()
    {
        var wrong = new List<string>();
        foreach (var (name, config) in Widgets())
        {
            var said = CadenceUse.Of(config)?.Row;
            wrong.AddRange(UpdateCadence.Rows.Where(row => row != HostCadences.System).Where(row => Follows(config, row) != (said == row)).Select(row => $"{name}: {row.Id}, says {said?.Id.Value ?? "none"}"));
        }

        Assert.True(wrong.Count == 0, "a widget's cadence is not the one its data is asked at: " + string.Join("; ", wrong));
    }

    [Fact]
    public void S20660_a_page_has_one_refresh_line_where_its_data_has_a_cadence_and_none_elsewhere()
    {
        foreach (var (name, config) in Widgets())
        {
            var menu = new WidgetMenuLines(() => { });
            HostLines.Add(menu, config);
            var lines = menu.Lines.Concat(menu.StyleLines).OfType<SettingsSteps>().Where(l => l.Key == "refresh" || l.Text == "Refresh").ToList();
            if (CadenceUse.Of(config) is not { } use)
            {
                Assert.True(lines.Count == 0, $"{name} has a Refresh line for data with no cadence");
                continue;
            }

            var line = Assert.Single(lines);
            Assert.Contains(line, menu.Lines);
            Assert.Equal(("Refresh", use.Row.Everyone.Text()), (line.Text, line.ForAll));
            Assert.True(SharedSettings.Find(line.Shares)?.OneForAll, name);
            Assert.Equal(use.Choices.Select(amount => UpdateCadence.Every(use.Row, amount)), line.Stops.Select(s => s.Text));
        }
    }

    [Fact]
    public void S24830_every_widget_of_this_pcs_figures_follows_the_one_system_cadence()
    {
        foreach (var (name, config) in Widgets())
        {
            var reads = (config as Themia.Core.SystemData.IReadsSystem)?.SystemWants(@"C:\").Feeds.Any(f => Themia.Core.SystemData.SystemCadence.Follows(f.Source)) ?? false;
            Assert.True(reads == (CadenceUse.Of(config)?.Row == HostCadences.System), name);
        }

        // A prober asks nobody more often than every five seconds, and its line does not say it does.
        var ping = CadenceUse.Of(new WidgetPick(new WidgetId("ping")).CreateConfig())!;
        Assert.Equal((5, 5, 30), (ping.Choices[0], ping.Amount(new RefreshPreferences()), ping.Amount(new RefreshPreferences { ["system"] = 30 })));
    }

    [Fact]
    public void S20661_every_cadence_can_be_shown_once_for_several_widgets()
        => Assert.All(UpdateCadence.Rows, row => Assert.NotNull(SharedSettings.Find(SharedSettings.RefreshKey(row))));

    [Fact]
    public void S20661_several_widgets_never_disagree_on_one_value_and_there_is_none_to_copy()
    {
        var weather = SharedSettings.Find(SharedSettings.RefreshKey(HostCadences.Weather))!;
        WidgetConfig[] configs = [new WeatherNowConfig(), new RssConfig(), new WeatherForecastConfig(), new AirQualityConfig()];

        Assert.Equal(new SharedReading(3, Mixed: false), SharedSettings.Read(weather, configs));
        Assert.Contains(weather, SharedSettings.Among(configs));
        Assert.Equal(0, SharedSettings.Spread(weather, configs[0], configs));
    }
}
