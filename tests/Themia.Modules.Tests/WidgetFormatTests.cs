using System.Reflection;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Themia.Modules.Tests.Modules;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Themia.Widget.DesktopItem;
using Themia.Widget.HabitHistory;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-24370]..[S-24373] The shared formats' lines over every module of the build: on the page of every widget that writes the format
/// and on no other, what a widget says it writes (<see cref="IShowsFormats"/>) held against what its code can reach.
/// </summary>
public sealed class WidgetFormatTests
{
    private static readonly WidgetFormats[] Each = [WidgetFormats.Clock, WidgetFormats.WeekStart, WidgetFormats.Temperature];

    /// <summary>
    /// Every kind as added, as each preset, in each style, and set up in each way that decides what it writes: the habits' periods,
    /// an account's tasks of the week, what a desktop icon shows.
    /// </summary>
    private static IEnumerable<(IWidgetModule Module, string Name, WidgetConfig Config)> Widgets()
    {
        foreach (var module in ModuleRegistry.Widgets)
        {
            var id = module.Descriptor.Id;
            foreach (var preset in module.Descriptor.Presets.Select(p => (string?)p.Key).Prepend(null))
            {
                WidgetConfig New() => new WidgetPick(id, preset).CreateConfig();
                yield return (module, id.Value + (preset is null ? "" : $" ({preset})"), New());
                foreach (var style in WidgetStyles.For(id))
                {
                    var styled = New();
                    WidgetStyles.Set(styled, style.Value);
                    yield return (module, $"{id} in {style.Name}", styled);
                }
            }

            foreach (var (how, set) in Ways(module.Descriptor.CreateDefault()))
            {
                var config = module.Descriptor.CreateDefault();
                set(config);
                yield return (module, $"{id} {how}", config);
            }
        }
    }

    private static IEnumerable<(string How, Action<WidgetConfig> Set)> Ways(WidgetConfig config) => config switch
    {
        HabitTrackerConfig => Enum.GetValues<HabitPeriod>().Select(p => (p.ToString(), (Action<WidgetConfig>)(c => ((HabitTrackerConfig)c).Period = p))),
        HabitHistoryConfig => Enum.GetValues<HabitPeriod>().Select(p => (p.ToString(), (Action<WidgetConfig>)(c => ((HabitHistoryConfig)c).Period = p))),
        TasksConfig => Enum.GetValues<TaskDueFilter>().Select(f => (f.ToString(), (Action<WidgetConfig>)(c => ((TasksConfig)c).DueFilter = f))),
        DesktopItemConfig => DeskThingRules.All.Select(r => (r.Kind.ToString(), (Action<WidgetConfig>)(c => ((DesktopItemConfig)c).Thing = new DeskThing { Kind = r.Kind, Id = "one" }))),
        _ => [],
    };

    /// <summary>
    /// Where a format is read and nothing of it is shown on a widget in normal use: a source's last answer while it fails
    /// (<c>KitFreshness</c>), a desktop file's tip, in Windows' own words (<c>DesktopTip</c>), a graph's moment (the meters' spans are an hour
    /// at most, said in minutes), the web page a widget opens, and what puts the formats in force.
    /// </summary>
    private static bool Unseen(MethodBase method) => (method.DeclaringType!.Name, method.Name) is ("KitFreshness" or "DesktopTip", _) or ("MeterFeed", "OnInstant") or (_, "get_Opens") or (nameof(RegionFormat), nameof(RegionFormat.For));

    /// <summary>What a module's code reaches and none of its widgets shows, each with why.</summary>
    private static readonly Dictionary<(string Module, WidgetFormats Format), string> NotShown = new()
    {
        [("AirFacts", WidgetFormats.Temperature)] = "the weather it asks for its UV index comes with a temperature, which it leaves out",
        [("AirQuality", WidgetFormats.Clock)] = "when the last answer came, while the source fails",
        [("Clipboard", WidgetFormats.Clock)] = "the lists' shared words of a time; it writes ages alone",
        [("DriveFacts", WidgetFormats.Clock)] = "when the last answer came, while the source fails",
        [("RainNextHour", WidgetFormats.Clock)] = "when the last answer came, while the source fails",
        [("Rss", WidgetFormats.Clock)] = "the lists' shared words of a time; it writes ages alone",
        [("WeatherForecast", WidgetFormats.Clock)] = "when the last answer came, while the source fails",
        [("WeatherNow", WidgetFormats.Clock)] = "when the last answer came, while the source fails",
    };

    [Fact]
    public void S24371_a_module_says_exactly_the_formats_its_code_writes()
    {
        var wrong = new List<string>();
        var used = new HashSet<(string, WidgetFormats)>();
        foreach (var kinds in Widgets().GroupBy(w => w.Module.GetType().Assembly))
        {
            var name = kinds.Key.GetName().Name!["Themia.Widget.".Length..];
            var says = kinds.Aggregate(WidgetFormats.None, (all, w) => all | ((w.Config as IShowsFormats)?.Formats ?? WidgetFormats.None));
            var reach = FormatReach.Of(kinds.Key, Unseen);
            foreach (var format in Each)
            {
                if (reach.TryGetValue(format, out var way) == says.HasFlag(format))
                {
                    continue;
                }

                if (way is not null && NotShown.ContainsKey((name, format)))
                {
                    used.Add((name, format));
                }
                else
                {
                    wrong.Add(way is null ? $"{name} says {format} and never reads it" : $"{name} reads {format} and no kind of it says so: {way}");
                }
            }
        }

        Assert.True(wrong.Count == 0, "a widget's formats ([S-24370]) are not what it writes: " + string.Join("; ", wrong));
        Assert.Equal(NotShown.Keys.Order(), used.Order());
    }

    [Fact]
    public void S24372_a_page_has_one_marked_line_for_each_format_its_widget_writes_and_none_elsewhere()
    {
        var shown = WidgetFormats.None;
        foreach (var (_, name, config) in Widgets())
        {
            var menu = new WidgetMenuLines(() => { });
            HostLines.Add(menu, config);
            var formats = (config as IShowsFormats)?.Formats ?? WidgetFormats.None;
            shown |= formats;
            var lines = menu.StyleLines.Concat(menu.Lines).Where(l => l.Shares?.StartsWith("format/", StringComparison.Ordinal) == true).ToList();

            Assert.True(lines.Select(l => l.Shares).SequenceEqual(Each.Where(f => formats.HasFlag(f)).Select(SharedSettings.FormatKey)), $"{name}: {string.Join(", ", lines.Select(l => l.Text))}");
            Assert.All(lines, l => Assert.Equal("All widgets", l.ForAll));
        }

        // Every format is some widget's: none is left without a place to set it.
        Assert.Equal(WidgetFormats.Clock | WidgetFormats.WeekStart | WidgetFormats.Temperature, shown);
    }

    [Fact]
    public void S24372_several_widgets_share_a_formats_one_line_and_there_is_nothing_to_copy()
    {
        var clock = SharedSettings.Find(SharedSettings.FormatKey(WidgetFormats.Clock))!;
        WidgetConfig[] configs = [new ClockConfig(), new AlarmConfig(), new WeatherNowConfig(), new ClockConfig { Style = ClockStyle.Analog }];

        Assert.True(clock.OneForAll);
        Assert.Equal(new SharedReading(2, Mixed: false), SharedSettings.Read(clock, configs));
        Assert.Contains(clock, SharedSettings.Among(configs));
        Assert.Equal(0, SharedSettings.Spread(clock, configs[0], configs));
    }
}
