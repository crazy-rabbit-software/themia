using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Themia.Modules.Tests.Modules;
using Themia.Sdk.WinUI;
using Themia.Tests;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-14706] [S-21960] [S-21970]..[S-21973] Every single metric's kind: its class, its styles, its natural size, its hours; and what a click
/// on it opens (owner: "they should open the datasource when clicked / page that shows that metric"), declared on every kind but those with
/// no source.
/// </summary>
public sealed class MetricFitTests
{
    /// <summary>[S-14706] The kinds with no source to open: the sun's and the moon's times (their own widgets open nothing either).</summary>
    private static readonly HashSet<string> OpenNothing = new(StringComparer.Ordinal)
    {
        "sunrise", "sunset", "daylight", "solarNoon", "dawn", "dusk", "moonrise", "moonset", "nextFullMoon", "nextNewMoon",
    };

    /// <summary>The one-fact kinds; the rain of the next hours is the weather's own widget (a sentence, not a figure).</summary>
    private static IReadOnlyList<MetricModule> Metrics() => [.. ModuleRegistry.Widgets.OfType<MetricModule>().Where(m => m.Kind.Id != "rainNextHour")];

    private static WidgetMenuLines Menu() => new(() => { });

    [Fact]
    public void S14706_every_metric_kind_opens_its_source_or_is_one_with_none()
    {
        Assert.NotEmpty(Metrics());
        foreach (var module in Metrics())
        {
            var kind = module.Kind;
            Assert.Equal(!OpenNothing.Contains(kind.Id), kind.Opens is not null);
        }

        // Every name listed is a metric kind: the list never outlives the kinds it names.
        Assert.Subset(Metrics().Select(m => m.Kind.Id).ToHashSet(StringComparer.Ordinal), OpenNothing);
    }

    [Fact]
    public void S14706_a_system_metric_opens_what_its_family_s_meter_opens_and_a_place_s_metric_its_place_s_forecast()
    {
        var taskManager = System.IO.Path.Combine(Environment.SystemDirectory, "Taskmgr.exe");
        foreach (var module in Metrics().Where(m => m.Kind.Opens is not null))
        {
            var kind = module.Kind;
            var config = kind.Create();
            var target = kind.Opens!.Target(config)?.Value;
            var id = kind.Id;
            if (id.StartsWith("cpu", StringComparison.Ordinal) || id.StartsWith("gpu", StringComparison.Ordinal) || id.StartsWith("memory", StringComparison.Ordinal))
            {
                Assert.Equal(taskManager, target);
            }
            else if (id.StartsWith("network", StringComparison.Ordinal) || id.StartsWith("ping", StringComparison.Ordinal))
            {
                Assert.Equal("ms-settings:network-status", target);
            }
            else if (id.StartsWith("battery", StringComparison.Ordinal))
            {
                Assert.Equal("ms-settings:batterysaver", target);
            }
            else if (config is WeatherConfig weather)
            {
                // No place, no page; with one, the place's forecast, as the weather and air graphs open.
                Assert.Null(target);
                weather.Latitude = 47.3769;
                weather.Longitude = 8.5417;
                weather.LocationName = "Zurich, Switzerland";
                Assert.Contains("/weather/forecast/in-Zurich?loc=", kind.Opens.Target(config)!.Value, StringComparison.Ordinal);
            }
            else
            {
                // A drive's facts: the drive (the system drive while none is chosen), as the Drive widget opens it.
                Assert.IsAssignableFrom<IDriveChoice>(config);
                Assert.Equal(SystemDrive.Root, target);
            }

            Assert.False(string.IsNullOrWhiteSpace(kind.Opens.Label.Text()));
        }
    }

    [Fact]
    public void S20393_every_weather_kinds_page_credits_its_data_once_and_last()
    {
        var weather = ModuleRegistry.Widgets.Where(m => m.Descriptor.CreateDefault() is WeatherConfig).ToList();
        Assert.Contains(weather, m => m.Descriptor.Id.Value == "weatherNow");
        foreach (var module in weather)
        {
            var menu = Menu();
            var config = (WeatherConfig)module.Descriptor.CreateDefault();
            module.MenuLines(menu, config);

            Assert.Equal(Str.Online_Source.Format(("name", config.DataSource)), Assert.IsType<SettingsNote>(menu.Lines[^1]).Text);
            Assert.Single(menu.Lines, l => l is SettingsNote);
        }
    }

    // ---- [S-21960]..[S-21973] the one card ------------------------------------------------------------------------

    private static readonly HashSet<string> Constants = new(StringComparer.Ordinal)
    {
        "cpuBaseSpeed", "cpuCoreCount", "cpuLogical", "cpuProcesses", "cpuThreads", "cpuHandles", "gpuMemoryClock", "memoryPagedPool", "memoryNonPagedPool",
        "batteryDesignCapacity", "batteryVoltage", "batteryChemistry", "batteryManufacturer", "driveCapacity", "driveFileSystem", "driveType",
    };

    private static readonly HashSet<string> Moments = new(StringComparer.Ordinal)
    {
        "weatherSunrise", "weatherSunset", "sunrise", "sunset", "dawn", "dusk", "solarNoon", "daylight", "moonrise", "moonset", "nextFullMoon", "nextNewMoon",
        "airAlder", "airBirch", "airGrass", "airMugwort", "airOlive", "airRagweed",
    };

    [Fact]
    public void S21960_every_kind_has_its_class_and_its_class_s_natural_size()
    {
        Assert.Equal(82, Metrics().Count);
        Assert.Subset(Metrics().Select(m => m.Kind.Id).ToHashSet(StringComparer.Ordinal), Constants.Union(Moments).ToHashSet(StringComparer.Ordinal));
        foreach (var module in Metrics())
        {
            var kind = module.Kind;
            Assert.Equal((kind.Id, Constants.Contains(kind.Id) ? FactClass.Constant : Moments.Contains(kind.Id) ? FactClass.Moment : FactClass.Live), (kind.Id, kind.Class));
            var natural = module.Descriptor.Sizing(module.Descriptor.CreateDefault()).Natural;
            Assert.Equal((kind.Id, 300d, kind.Class == FactClass.Live ? 60d : 30d), (kind.Id, natural.Width, natural.Height));
        }
    }

    [Fact]
    public void S21970_the_gauge_is_offered_on_the_three_shares_of_a_fixed_whole_only_and_every_other_kind_has_no_style()
    {
        foreach (var module in Metrics())
        {
            var gauge = module.Kind.Id is "driveFree" or "driveUsed" or "batteryHealth";
            var styled = module.Descriptor.CreateDefault() as IStyled;
            Assert.Equal((module.Kind.Id, gauge, gauge), (module.Kind.Id, module.Kind.Gauge, styled is not null));
            Assert.Equal(gauge ? ["card", "gauge"] : [], styled?.Styles.Select(s => s.Name) ?? []);
        }
    }

    [Fact]
    public void S21973_the_hours_are_offered_where_the_service_sends_them_and_nowhere_else()
    {
        foreach (var module in Metrics())
        {
            var config = module.Descriptor.CreateDefault();
            var menu = Menu();
            MetricMenuLines.Add(menu, config);
            var offered = menu.Lines.Concat(menu.StyleLines).Count(l => l.Shares == SharedSettings.MetricSpan.Key);
            Assert.Equal((module.Kind.Id, module.Kind.Hours is null ? 0 : 1), (module.Kind.Id, offered));
        }
    }

    [Fact]
    public void S21974_every_kind_holds_in_every_box_with_a_long_figure_and_without_a_reading()
    {
        foreach (var kind in Metrics().Select(m => m.Kind))
        {
            FactPlans.Hold(MetricRules.Plain(kind, kind.Class == FactClass.Constant ? "Local Disk" : "1,024.5 MB/s"), kind.Gauge, turns: true);
            FactPlans.Hold(MetricRules.Unread(kind, "No connection"), turns: true);
        }
    }

    [Fact]
    public void S21960_a_single_metric_s_view_is_the_one_base_view_and_lays_nothing_out_of_its_own()
    {
        // The families' views map their data only: none measures, arranges or sizes itself (the base view and its item face do).
        const System.Reflection.BindingFlags Own = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
            | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
        var views = Metrics().Select(m => m.GetType().Assembly).Append(typeof(Themia.App.Widgets.MetricView).Assembly).Distinct()
            .SelectMany(a => a.GetTypes()).Where(t => t != typeof(Themia.App.Widgets.MetricView) && typeof(Themia.App.Widgets.MetricView).IsAssignableFrom(t)).ToList();
        Assert.True(views.Count > 0, string.Join(", ", views));
        Assert.All(views, t => Assert.DoesNotContain(t.GetMethods(Own), m => m.Name is "ApplySize" or "MeasureOverride" or "ArrangeOverride"));
    }

    private static string Fixture([CallerFilePath] string here = "")
        => File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "Fixtures", "state-every-kind.json"));

    [Theory]
    [InlineData("thinRow", "card")]
    [InlineData("row", "card")]
    [InlineData("tile", "card")]
    [InlineData("graphBehind", "card")]
    [InlineData("graphBelow", "card")]
    [InlineData("gauge", "gauge")]
    public void S21972_a_drive_s_free_space_saved_in_a_style_it_had_is_the_card_and_as_the_gauge_stays_one(string saved, string style)
    {
        var root = JsonNode.Parse(Fixture())!.AsObject();
        var widget = root["views"]![0]!["widgets"]!.AsArray().Single(w => (string?)w!["id"] == "w00")!;
        widget["config"] = JsonNode.Parse($$"""{ "kind": "driveFree", "style": "{{saved}}" }""");
        var result = StateDocument.Parse(root.ToJsonString());

        var config = Assert.Single(result.State!.Views[0].Widgets, w => w.Id == "w00").Config;
        Assert.Equal(style, ((IStyled)config).Styles.Single(s => s.Value == ((IStyled)config).StyleValue).Name);
        Assert.Equal(saved == style ? 0 : 1, result.Repairs.Count(r => r.Contains("driveFree style retired; card", StringComparison.Ordinal)));
    }

    [Fact]
    public void S21972_a_card_saved_in_a_style_that_is_gone_loads_as_the_card_loudly_its_old_settings_dropped()
    {
        var root = JsonNode.Parse(Fixture())!.AsObject();
        var widget = root["views"]![0]!["widgets"]!.AsArray().Single(w => (string?)w!["id"] == "w00")!;
        widget["config"] = JsonNode.Parse("""{ "kind": "weatherCloudCover", "trend": "Line", "style": "graphBelow", "detail": "Detailed" }""");
        var result = StateDocument.Parse(root.ToJsonString());

        Assert.Equal(ParseRefusal.None, result.Refusal);
        var config = Assert.Single(result.State!.Views[0].Widgets, w => w.Id == "w00").Config;
        Assert.False(config is IStyled);
        foreach (var gone in new[] { "style", "trend", "detail" })
        {
            Assert.Contains(result.Repairs, r => r.Contains(gone, StringComparison.Ordinal));
        }
    }
}
