using Themia.App.Services;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Modules.Tests.Modules;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-11750]..[S-11757] The settings several kinds share, over every module of the build: who holds each,
/// each read and copied on a real config of every kind that holds it, each marked on its line, and the
/// selection page's model of a group.
/// </summary>
public sealed class SharedSettingsTests
{
    /// <summary>[S-11752] Which kinds carry each shared setting: the table the SPEC states, pinned.</summary>
    private static readonly Dictionary<string, string[]> Carriers = new(StringComparer.Ordinal)
    {
        ["place"] = ["airAlder", "airBirch", "airGrass", "airIndex", "airMugwort", "airOlive", "airOzone", "airPm10", "airPm25", "airPollen", "airQuality", "airRagweed", "airUv", "dawn", "daylight", "dusk", "header", "moon", "moonrise", "moonset", "nextFullMoon", "nextNewMoon", "rainNextHour", "solarNoon", "sun", "sunrise", "sunset", "weatherCloudCover", "weatherFeelsLike", "weatherForecast", "weatherGusts", "weatherHighLow", "weatherHumidity", "weatherNow", "weatherPrecipitation", "weatherPressure", "weatherSunrise", "weatherSunset", "weatherTemperature", "weatherUv", "weatherWind"],
        ["calendarAccounts"] = ["calendar", "calendarAgenda", "calendarDay", "calendarStrip", "calendarWeek", "calendarYear", "meeting", "meetings"],
        ["mailAccounts"] = ["email"],
        ["contactAccounts"] = ["contact", "contacts"],
        ["diskScope"] = ["disk", "diskRead", "diskWrite"],
        ["drive"] = ["drive", "driveCapacity", "driveFileSystem", "driveFree", "driveType", "driveUsed"],
        ["day"] = ["weatherHighLow", "weatherPrecipitation", "weatherSunrise", "weatherSunset", "weatherUv", "weatherWind"],
        ["networkAdapter"] = ["network", "networkDownload", "networkLinkSpeed", "networkLocalAddress", "networkReceived", "networkSent", "networkUpload"],
        ["pingHost"] = ["ping", "pingAnswered", "pingAverage", "pingJitter", "pingLoss", "pingMaximum", "pingMinimum"],
        ["gpuAdapter"] = ["gpu", "gpuClock", "gpuDedicatedMemory", "gpuFan", "gpuMemoryClock", "gpuSharedMemory", "gpuTemperature"],
        ["audioOutput"] = ["mixer", "volume"],
        ["exchangePair"] = ["stock"],
        ["stockSymbol"] = ["stock"],
        ["stockTimeframe"] = ["stock"],
        ["screenTimePeriod"] = ["screenTime", "screenTimeApps"],
        // [S-17330] The lists on the item base's one row.
        ["listDensity"] = ["bluetooth", "clipboard", "contacts", "deviceBatteries", "drives", "email", "fileQuery", "folder", "meetings", "networkAdapters", "notifications", "recentFiles", "rss", "tasks", "topProcesses"],
        // [S-18645] The single items on the item bases; [S-18686] the stock's is a choice of its Style picker, never this line.
        // [S-20293] Every kind with a head; how it rolls up is the fence's by default, the others hold it once it is on.
        ["headPlace"] = ["bluetooth", "calendar", "calendarAgenda", "calendarDay", "calendarStrip", "calendarWeek", "calendarYear", "clipboard", "contacts", "deviceBatteries", "drives", "email", "fence", "fileQuery", "folder", "habitTracker", "meetings", "mixer", "networkAdapters", "notes", "notifications", "recentFiles", "rss", "scratchpad", "screenTimeApps", "tasks", "topProcesses", "weatherForecast"],
        ["headRollUp"] = ["bluetooth", "calendar", "calendarAgenda", "calendarDay", "calendarStrip", "calendarWeek", "calendarYear", "clipboard", "contacts", "deviceBatteries", "drives", "email", "fence", "fileQuery", "folder", "habitTracker", "meetings", "mixer", "networkAdapters", "notes", "notifications", "recentFiles", "rss", "scratchpad", "screenTimeApps", "tasks", "topProcesses", "weatherForecast"],
        ["headPeek"] = ["fence"],
        ["itemBase"] = ["battery", "bluetoothDevice", "contact", "meeting", "recycleBin", "weatherNow"],
        ["hideWhenIdle"] = ["music"],
        // [S-20660] What each cadence feeds; contacts and exchange rates are asked at fixed intervals.
        ["refresh/weather"] = ["airAlder", "airBirch", "airGrass", "airIndex", "airMugwort", "airOlive", "airOzone", "airPm10", "airPm25", "airPollen", "airQuality", "airRagweed", "airUv", "rainNextHour", "weatherCloudCover", "weatherFeelsLike", "weatherForecast", "weatherGusts", "weatherHighLow", "weatherHumidity", "weatherNow", "weatherPrecipitation", "weatherPressure", "weatherSunrise", "weatherSunset", "weatherTemperature", "weatherUv", "weatherWind"],
        ["refresh/markets"] = ["stock"],
        ["refresh/feeds"] = ["rss"],
        ["refresh/accounts"] = ["calendar", "calendarAgenda", "calendarDay", "calendarStrip", "calendarWeek", "calendarYear", "email", "meeting", "meetings", "tasks"],
        ["metricTrend"] = ["airAlder", "airBirch", "airGrass", "airIndex", "airMugwort", "airOlive", "airOzone", "airPm10", "airPm25", "airRagweed", "airUv", "batteryRate", "batteryTemperature", "batteryTime", "batteryVoltage", "cpuHandles", "cpuProcesses", "cpuSpeed", "cpuTemperature", "cpuThreads", "driveFree", "driveUsed", "gpuClock", "gpuDedicatedMemory", "gpuFan", "gpuMemoryClock", "gpuSharedMemory", "gpuTemperature", "memoryAvailable", "memoryCached", "memoryCommitted", "memoryNonPagedPool", "memoryPageFile", "memoryPagedPool", "pingAverage", "pingJitter", "pingLoss", "pingMaximum", "pingMinimum", "rainNextHour", "weatherCloudCover", "weatherFeelsLike", "weatherGusts", "weatherHumidity", "weatherPrecipitation", "weatherPressure", "weatherTemperature", "weatherUv", "weatherWind"],
        // [S-14711] Every single metric whose graph offers a choice of span.
        ["metricSpan"] = ["airIndex", "airOzone", "airPm10", "airPm25", "pingAverage", "pingJitter", "pingLoss", "pingMaximum", "pingMinimum", "weatherFeelsLike", "weatherGusts", "weatherHumidity", "weatherPrecipitation", "weatherPressure", "weatherTemperature", "weatherUv", "weatherWind"],
        // [S-14703] And every single metric with a series: its trend graph's look.
        ["chartType"] = ["airIndex", "airOzone", "airPm10", "airPm25", "pingAverage", "pingJitter", "pingLoss", "pingMaximum", "pingMinimum", "rainNextHour", "weatherFeelsLike", "weatherGusts", "weatherHumidity", "weatherPrecipitation", "weatherPressure", "weatherTemperature", "weatherUv", "weatherWind"],
        // [S-14703] And every single metric with a series: its trend graph's look.
    };

    /// <summary>A value of each setting no kind starts with: written on one config, it differs from every default.</summary>
    private static readonly Dictionary<string, Action<WidgetConfig>> Other = new(StringComparer.Ordinal)
    {
        ["place"] = c =>
        {
            var placed = (IPlaced)c;
            (placed.Latitude, placed.Longitude, placed.PlaceName, placed.UseDeviceLocation) = (-33.87, 151.21, "Sydney", false);
        },
        ["calendarAccounts"] = c => ((CalendarConfig)c).AccountIds = ["account-1"],
        ["mailAccounts"] = c => ((IChoosesAccounts)c).ChosenAccounts = ["account-1"],
        ["contactAccounts"] = c => ((IChoosesAccounts)c).ChosenAccounts = ["account-1"],
        ["diskScope"] = c => ((IDiskScope)c).Scope = DiskScope.AllDrives,
        ["drive"] = c => ((IDriveChoice)c).Drive = "Q:\\",
        ["day"] = c => ((IDayChoice)c).Day = 5,
        ["networkAdapter"] = c => (((IHoldsAdapter)c).Adapter, ((IHoldsAdapter)c).AdapterName) = ("{11111111-2222-3333-4444-555555555555}", "Ethernet"),
        ["pingHost"] = c => ((IPingHost)c).Host = "example.org",
        ["gpuAdapter"] = c => ((IGpuAdapter)c).Adapter = 3,
        ["audioOutput"] = c => (((IAudioOutput)c).DeviceId, ((IAudioOutput)c).DeviceName) = ("device-1", "Headphones"),
        ["exchangePair"] = c => (((IExchangePair)c).BaseCurrency, ((IExchangePair)c).QuoteCurrency) = ("JPY", "GBP"),
        ["stockSymbol"] = c => (((StockQuoteConfig)c).Symbol, ((StockQuoteConfig)c).DisplayName) = ("MSFT", "Microsoft"),
        ["stockTimeframe"] = c => (((StockQuoteConfig)c).Range, ((StockQuoteConfig)c).ShowExtendedHours) = (QuoteRange.FiveYears, true),
        ["screenTimePeriod"] = c => ((IScreenTimePeriod)c).Period = ScreenTimePeriod.Month,
        ["listLines"] = c => ((IKitRows)c).Lines = 3,
        ["listDensity"] = c => ((Themia.Sdk.Items.IListDensity)c).Density = ((Themia.Sdk.Items.IListDensity)c).Density == Themia.Sdk.Items.ItemDensity.Regular ? Themia.Sdk.Items.ItemDensity.Compact : Themia.Sdk.Items.ItemDensity.Regular,
        ["itemBase"] = c => ((Themia.Sdk.Bases.IItemBase)c).Base = Themia.Sdk.Bases.ItemBase.Tile,
        ["headPlace"] = c => ((IHeaded)c).Head.Place = HeadPlace.Bottom,
        ["headPeek"] = c => ((IHeaded)c).Head.HoverPeek = false,
        ["hideWhenIdle"] = c =>((IHidesWhenIdle)c).HideWhenIdle = MusicHideWhenIdle.NotPlaying,
        ["metricTrend"] = c => ((Themia.Core.Widgets.IMetricTrend)c).Trend = Themia.Core.Widgets.MetricTrend.Arrow,
        ["metricSpan"] = c => ((Themia.Core.Widgets.IMetricGraph)c).Span = ((Themia.Core.Widgets.IMetricGraph)c).Graph!.Spans[^1],
    };

    /// <summary>
    /// [S-6752] A chart type set apart from <paramref name="to"/>'s: one both kinds offer (a history draws no candles),
    /// which the kinds' own types (Area, Line, Bars) do not let one value be for every pair.
    /// </summary>
    private static void OtherChart(WidgetConfig from, WidgetConfig to)
    {
        var (a, b) = ((IChartLooks)from, (IChartLooks)to);
        a.Chart = a.ChartTypes.Intersect(b.ChartTypes).First(t => t != ChartLooks.Effective(b));
    }

    private static bool SpanJoins(IMetricGraph from, IMetricGraph to)
        => from.Graph!.Series == to.Graph!.Series && to.Graph.Spans.Contains(MetricGraphs.EffectiveSpan(from)) && MetricGraphs.EffectiveSpan(from) != MetricGraphs.EffectiveSpan(to);

    /// <summary>[S-17705] Every kind new and every preset of it new (the Stocks widget holds a pair only as its Exchange rate).</summary>
    private static IEnumerable<(string Kind, Func<WidgetConfig> Make)> Picks()
        => ModuleRegistry.Widgets
            .SelectMany(m => m.Descriptor.Presets.Select(p => new WidgetPick(m.Descriptor.Id, p.Key)).Prepend(new WidgetPick(m.Descriptor.Id)))
            .Select(p => (p.Kind.Value, (Func<WidgetConfig>)p.CreateConfig));

    private static IEnumerable<(string Kind, WidgetConfig Config)> Defaults()
        => Picks().Select(p => (p.Kind, p.Make()));

    private static string[] HeldBy(SharedSetting setting)
        => [.. Defaults().Where(d => setting.Holds(d.Config)).Select(d => d.Kind).Distinct().Order(StringComparer.Ordinal)];

    [Fact]
    public void S11752_each_shared_setting_is_carried_by_the_kinds_the_spec_names()
    {
        foreach (var setting in SharedSettings.All)
        {
            var kinds = HeldBy(setting);
            Assert.True(kinds.Length > 0, $"no kind of the build holds {setting}");
            if (Carriers.TryGetValue(setting.Key, out var expected))
            {
                Assert.Equal(expected, kinds);
            }
        }

        Assert.Equal(SharedSettings.All.Count, SharedSettings.All.Select(s => s.Key).Distinct().Count());
        Assert.All(SharedSettings.All, s => Assert.Same(s, SharedSettings.Find(s.Key)));
    }

    [Fact]
    public void S11752_each_shared_setting_reads_and_writes_on_a_real_config_of_every_kind_that_holds_it()
    {
        // One value for all has no copy on a config to write ([S-20661]; RefreshLineTests).
        foreach (var setting in SharedSettings.All.Where(s => !s.OneForAll))
        {
            var holders = Picks().Where(p => setting.Holds(p.Make())).ToList();
            foreach (var (kind, make) in holders)
            {
                foreach (var (otherKind, makeOther) in holders)
                {
                    var from = make();
                    var to = makeOther();
                    if (setting == SharedSettings.ChartType)
                    {
                        OtherChart(from, to);
                    }
                    else if (setting == SharedSettings.ListDensity)
                    {
                        // [S-17330] The kinds' defaults differ (Regular, Compact): set apart from what the other holds.
                        var held = ((Themia.Sdk.Items.IListDensity)to).Density;
                        ((Themia.Sdk.Items.IListDensity)from).Density = held == Themia.Sdk.Items.ItemDensity.Regular ? Themia.Sdk.Items.ItemDensity.Compact : Themia.Sdk.Items.ItemDensity.Regular;
                    }
                    else if (setting == SharedSettings.HeadRollUp)
                    {
                        // [S-20161] A fence starts with it on, every other list off.
                        ((IHeaded)from).Head.RollUp = !((IHeaded)to).Head.RollUp;
                    }
                    else
                    {
                        Other[setting.Key](from);
                    }

                    // [S-14711] A span is written only onto a graph of the same series that offers it (an hour of the hub's is
                    // no window of a place's hours): a pair that does not is no pair for it.
                    if (setting == SharedSettings.MetricSpan && !SpanJoins((IMetricGraph)from, (IMetricGraph)to))
                    {
                        continue;
                    }

                    Assert.True(SharedSettings.Read(setting, [from, to]) is { Holders: 2, Mixed: true }, $"{setting}: {kind} set apart still reads as {otherKind}'s");
                    Assert.True(setting.Copy(from, to), $"{setting}: {kind} onto {otherKind} changed nothing");
                    Assert.True(SharedSettings.Read(setting, [from, to]) is { Holders: 2, Mixed: false }, $"{setting}: {kind} onto {otherKind} still differs");
                    Assert.False(setting.Copy(from, to), $"{setting}: copying what {otherKind} holds again changed it");
                }
            }
        }
    }

    [Fact]
    public void S11751_a_setting_spread_from_one_value_reaches_every_holder_and_no_one_else()
    {
        var now = ModuleCatalog.Of(new WidgetId("weatherNow")).CreateDefault();
        var sun = ModuleCatalog.Of(new WidgetId("sun")).CreateDefault();
        var clock = ModuleCatalog.Of(new WidgetId("clock")).CreateDefault();
        WidgetConfig[] configs = [now, sun, clock];
        Assert.Equal([SharedSettings.Place], SharedSettings.Among(configs).Where(s => s == SharedSettings.Place));
        Assert.True(SharedSettings.Read(SharedSettings.Place, configs).Mixed); // the weather starts with no place, the sun at Zurich

        var scratch = now.Clone();
        Other["place"](scratch);
        Assert.Equal(2, SharedSettings.Spread(SharedSettings.Place, scratch, configs));
        Assert.False(SharedSettings.Read(SharedSettings.Place, configs).Mixed);
        Assert.Equal("Sydney", ((SkyPlaceConfig)sun).Place);
        Assert.Equal("Sydney", ((WeatherConfig)now).LocationName);
        Assert.Equal(0, SharedSettings.Spread(SharedSettings.Place, scratch, configs));
    }

    [Fact]
    public void S11753_every_kind_that_holds_a_shared_setting_marks_the_line_that_sets_it()
    {
        // The kinds whose lines read a list only the running host installs: their helpers are checked below.
        string[] hosted = ["brightness", "desktopItem", "disk", "diskRead", "diskWrite", "drive", "driveCapacity", "driveFileSystem", "driveFree", "driveType", "driveUsed", "drives", "gpu", "gpuClock", "gpuDedicatedMemory", "gpuFan", "gpuMemoryClock", "gpuSharedMemory", "gpuTemperature"];

        // A line offered only when it changes something (one output device): these offer none by default.
        (string Kind, string Key)[] conditional =
        [
            ("mixer", "audioOutput"), ("volume", "audioOutput"),
        ];

        // [S-14703] A single metric's chart look stands under its Trend line only while the trend is Line (MetricFitTests
        // checks those lines marked then): its default, None, offers none.
        static bool TrendGraph(IWidgetModule module, SharedSetting setting)
            => module is Themia.Sdk.WinUI.MetricModule && (setting == SharedSettings.ChartType || setting == SharedSettings.MetricSpan);

        var missing = new List<string>();
        foreach (var module in ModuleRegistry.Widgets)
        {
            var kind = module.Descriptor.Id.Value;
            if (hosted.Contains(kind))
            {
                continue;
            }

            var config = module.Descriptor.CreateDefault();
            var menu = new WidgetMenuLines(() => { }) { OpenSetting = _ => { } };
            module.MenuLines(menu, config);
            HostLines.Add(menu, config);

            var marked = menu.StyleLines.Concat(menu.Lines).Select(l => l.Shares).OfType<string>().ToHashSet(StringComparer.Ordinal);
            foreach (var setting in SharedSettings.All.Where(s => s.Holds(config)))
            {
                if (!marked.Contains(setting.Key) && !conditional.Contains((kind, setting.Key)) && !TrendGraph(module, setting))
                {
                    missing.Add($"{kind}: {setting}");
                }
            }

            // A mark names a setting the config holds: never a line of something else.
            Assert.All(marked, key => Assert.True(SharedSettings.Find(key) is { } s && s.Holds(config), $"{kind} marks a line '{key}' its config does not hold"));
        }

        Assert.True(missing.Count == 0, "a shared setting's line is not marked: " + string.Join("; ", missing));

        var menuOf = new WidgetMenuLines(() => { });
        Assert.Equal(SharedSettings.DiskScope.Key, DiskMenuLines.Drive(menuOf, new DiskConfig(), []).Shares);
        Assert.Equal(SharedSettings.Drive.Key, DriveMenuLines.Drive(menuOf, string.Empty, _ => { }, []).Shares);
        Assert.Equal(SharedSettings.GpuAdapter.Key, GpuAdapterLine.Line(menuOf, 0, _ => { }, [new GpuAdapter(0, "One", "1", 0, 0), new GpuAdapter(1, "Two", "2", 0, 0)])?.Shares);
    }

    private static WidgetInstance Widget(string kind, string id)
    {
        var widget = WidgetInstance.Create(new WidgetId(kind), new FracRect(0, 0, 0.1, 0.1));
        widget.Id = id;
        return widget;
    }

    /// <summary>A weather station placed: four loose widgets ([S-2475]) and a clock.</summary>
    private static (AppState State, ViewState View) Station()
    {
        var view = ViewState.Create("v");
        view.AddRange([Widget("weatherNow", "now"), Widget("weatherHumidity", "facts"), Widget("weatherForecast", "days"), Widget("rainNextHour", "rain"), Widget("clock", "clock")]);
        return (new AppState { Views = [view] }, view);
    }

    private static WidgetSelection Selecting(ViewState view, params string[] ids)
    {
        var selection = new WidgetSelection();
        selection.Replace(view.Id, ids);
        return selection;
    }

    [Fact]
    public void S11755_several_widgets_selected_are_their_shared_settings_and_their_look_never_one_alone()
    {
        var (state, view) = Station();
        var model = SelectionPage.Of(state, Selecting(view, "now", "facts", "days", "rain"), view.OnlyLayout())!;

        Assert.Equal(SelectionKind.Several, model.Kind);
        Assert.Equal([SelectionSection.Shared, SelectionSection.Style, SelectionSection.Appearance], SelectionPage.Sections(model, ownLines: true));

        var place = Assert.Single(model.Shared, r => r.Setting == SharedSettings.Place);
        Assert.Equal(["now", "facts", "days", "rain"], place.Holders);
        Assert.False(place.Mixed);
        Assert.Equal("4 widgets", SelectionPage.Words(model, k => ModuleCatalog.Of(k).Name));
        Assert.Equal(Themia.App.Shell.Glyphs.Apps, SelectionPage.Glyph(model));
    }

    [Fact]
    public void S2379_the_item_base_is_the_style_tabs_for_one_kind_and_shared_for_several_kinds()
    {
        var view = ViewState.Create("v");
        view.AddRange([Widget("battery", "b1"), Widget("battery", "b2"), Widget("recycleBin", "bin"), Widget("clock", "c1"), Widget("clock", "c2")]);
        ((Themia.Sdk.Bases.IItemBase)view.Find("b2")!.Config).Base = Themia.Sdk.Bases.ItemBase.Tile;
        var state = new AppState { Views = [view] };

        // One widget whose item base is its look: the Layout tab holds it, read as the widget holds it.
        var one = SelectionPage.Of(state, Selecting(view, "b1"), view.OnlyLayout())!;
        Assert.Equal(new WidgetId("battery"), one.Offer.BaseKind);
        Assert.Equal(Themia.Sdk.Bases.ItemBase.Row, one.Offer.Base);
        Assert.Contains(SelectionSection.Style, SelectionPage.Sections(one, ownLines: true));

        // Several of that kind: the base on the Layout tab (Mixed while they differ), not under For all of them.
        var two = SelectionPage.Of(state, Selecting(view, "b1", "b2"), view.OnlyLayout())!;
        Assert.Null(two.Offer.Base);
        Assert.Equal(SharedSettings.ItemBase, two.BaseRow?.Setting);
        Assert.True(two.BaseRow!.Mixed);
        Assert.DoesNotContain(two.Shared, r => r.Setting == SharedSettings.ItemBase);
        Assert.Contains(SelectionSection.Style, SelectionPage.Sections(two, ownLines: true));

        // Several kinds that share it: the base one of what they share, never a look on the Layout tab.
        var kinds = SelectionPage.Of(state, Selecting(view, "b1", "bin"), view.OnlyLayout())!;
        Assert.Null(kinds.Offer.BaseKind);
        Assert.Null(kinds.BaseRow);
        Assert.Contains(kinds.Shared, r => r.Setting == SharedSettings.ItemBase);
        Assert.False(kinds.Offer.HasLooks);

        // A styled kind's style is its look; a style and a base are never both offered.
        var clocks = SelectionPage.Of(state, Selecting(view, "c1", "c2"), view.OnlyLayout())!;
        Assert.True(clocks.Offer.HasStyle);
        Assert.Null(clocks.Offer.BaseKind);
        Assert.Contains(SelectionSection.Style, SelectionPage.Sections(clocks, ownLines: false));
    }

    [Fact]
    public void S11751_a_place_the_members_disagree_on_is_mixed_and_one_write_makes_them_agree()
    {
        var (state, view) = Station();
        Other["place"](view.Find("facts")!.Config);
        var ids = new[] { "now", "facts", "days", "rain" };

        Assert.True(SelectionPage.Of(state, Selecting(view, ids), view.OnlyLayout())!.Shared.Single(r => r.Setting == SharedSettings.Place).Mixed);

        // The group's line writes a scratch copy; one write sets it on every member that holds it.
        var scratch = view.Find("now")!.Config.Clone();
        Other["place"](scratch);
        Assert.Equal(3, QuickSet.SetShared(view, ids, SharedSettings.Place, scratch));
        Assert.False(SelectionPage.Of(state, Selecting(view, ids), view.OnlyLayout())!.Shared.Single(r => r.Setting == SharedSettings.Place).Mixed);
        Assert.All(ids, id => Assert.Equal(-33.87, ((IPlaced)view.Find(id)!.Config).Latitude));
        Assert.False(SharedSettings.Place.Holds(view.Find("clock")!.Config)); // the clock holds no place: nothing to reach
    }

    [Fact]
    public void S11751_a_shared_write_is_one_change_of_the_state_and_takes_no_undo_step_of_its_own()
    {
        // [S-886] A config is the widget's content, never the arrangement: a shared write, like any line of a widget, is one mutation and no step.
        var (state, view) = Station();
        var history = new LayoutHistory(state);
        var scratch = view.Find("now")!.Config.Clone();
        Other["place"](scratch);

        QuickSet.SetShared(view, ["now", "facts", "days", "rain"], SharedSettings.Place, scratch);

        Assert.False(history.Commit(state, UndoAction.Change));
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void S11754_several_widgets_share_the_section_and_one_widget_is_its_own_page()
    {
        var (state, view) = Station();
        var a = Widget("sun", "sun");
        var b = Widget("moonrise", "moon");
        view.AddRange([a, b]);

        var several = SelectionPage.Of(state, Selecting(view, "sun", "moon"), view.OnlyLayout())!;
        Assert.Equal(SelectionKind.Several, several.Kind);
        Assert.Contains(several.Shared, r => r.Setting == SharedSettings.Place && !r.Mixed);
        Assert.Equal(SelectionKind.Several, SelectionPage.Of(state, Selecting(view, "now", "facts", "days", "rain", "clock"), view.OnlyLayout())!.Kind);

        var one = SelectionPage.Of(state, Selecting(view, "clock"), view.OnlyLayout())!;
        Assert.Equal(SelectionKind.One, one.Kind);
        Assert.Empty(one.Shared);
    }
}
