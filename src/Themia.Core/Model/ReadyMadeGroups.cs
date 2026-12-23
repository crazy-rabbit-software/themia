using System.Text.Json;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;

namespace Themia.Core.Model;

/// <summary>[S-2470] Where a widget of a ready-made group stands, in DIPs from the group's top-left corner.</summary>
public readonly record struct ReadyMadeBox(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;

    public double Bottom => Y + Height;
}

/// <summary>
/// [S-2470] One widget of a ready-made group: its kind (a widget id, or [S-16682] a kind's preset as <c>kind/preset</c>, as
/// the first-run seed names them),
/// its box, and what differs from its kind's defaults: a config fragment in the state file's own shape
/// (merged over the default, property by property) and a name.
/// </summary>
public sealed record ReadyMadeWidget(string Kind, ReadyMadeBox Box, string? Config = null)
{
    /// <summary>[S-16682] What it places: its kind, or the kind's preset; null for a name this build does not have.</summary>
    public WidgetPick? Pick => WidgetPick.TryParse(Kind, out var pick) ? pick : null;

    /// <summary>
    /// [S-12485] The group's Header widget ([S-9600]): its title, written in the language the group is
    /// placed in (the person's to change after). Null for every other widget.
    /// </summary>
    public Str? Heading { get; init; }

    /// <summary>
    /// The config fragment placing this widget merges over its kind's default: <see cref="Config"/>, or for
    /// the Header widget its title now ([S-12485]).
    /// </summary>
    public string? Fragment => Heading is { } title ? $$"""{ "text": "{{JsonEncodedText.Encode(title.Text()).Value}}" }""" : Config;
}

/// <summary>
/// [S-2470] A ready-made group: a recipe that places several widgets, touching (so they draw as one
/// panel, [S-2240]); once placed they are loose widgets like any others ([S-2475]). Pure data; its words go through
/// <see cref="Str"/>. <paramref name="Home"/> is the subject of the add menu it is about: a search result
/// shows it as the recipe's place ([S-2473]).
/// </summary>
public sealed record ReadyMadeGroup(string Id, Str Name, Str About, string Glyph, AddFolderId Home, IReadOnlyList<ReadyMadeWidget> Members)
{
    private IReadOnlyList<ReadyMadeWidget>? _widgets;

    /// <summary>[S-12485] What its Header widget says where that is shorter than its name ("Weather" over the weather station).</summary>
    public Str? Title { get; init; }

    /// <summary>[S-12485] What it places: its Header widget (<see cref="Header"/>) where it has one, and its members under it, in DIPs from its corner. Asked first when every module is known.</summary>
    public IReadOnlyList<ReadyMadeWidget> Widgets => _widgets ??= Header() is { } header
        ? [header, .. Members.Select(w => w with { Box = w.Box with { Y = w.Box.Y + header.Box.Height } })]
        : Members;

    /// <summary>
    /// [S-12485] [S-21303] The group's Header across its top (owner, 2026-11-16: "the groups should already include preplaced
    /// matching headers"), a name written once: none where a member's own title bar says the group's title; the heading, a step
    /// over their names, where members have bars of their own; else the lists' bar, the group's own.
    /// </summary>
    private ReadyMadeWidget? Header()
    {
        var title = Title ?? Name;
        var bars = Members.Select(BarTitle).OfType<string>().ToList();
        if (bars.Contains(Strings.Get(Locale.En, title), StringComparer.Ordinal))
        {
            return null;
        }

        var (left, right) = (Members.Min(w => w.Box.X), Members.Max(w => w.Box.Right));
        return new ReadyMadeWidget("header", new(left, Members.Min(w => w.Box.Y), right - left, bars.Count > 0 ? HeaderArrangement.Heading : HeaderArrangement.Bar)) { Heading = title };
    }

    /// <summary>[S-21303] What <paramref name="member"/>'s own title bar says, by its kind's name; null where it shows none.</summary>
    private static string? BarTitle(ReadyMadeWidget member)
    {
        if (member.Pick is not { } pick)
        {
            return null;
        }

        var config = pick.CreateConfig();
        config = member.Config is { } fragment ? StateJson.Merged(config, fragment) ?? config : config;
        return config is IHeaded { Head.Place: not HeadPlace.Hidden } ? pick.Descriptor.Label.Text(Locale.En) : null;
    }
    /// <summary>
    /// [S-11703] Its place among the starters the add page's Start tab shows first (1 first), or null
    /// when it is not one: a person's first desktop is a few of these.
    /// </summary>
    public int? Starter { get; init; }

    /// <summary>The box round every widget, in DIPs from the group's corner.</summary>
    public ReadyMadeBox Bounds
    {
        get
        {
            var left = Widgets.Min(w => w.Box.X);
            var top = Widgets.Min(w => w.Box.Y);
            return new ReadyMadeBox(left, top, Widgets.Max(w => w.Box.Right) - left, Widgets.Max(w => w.Box.Bottom) - top);
        }
    }
}

/// <summary>
/// [S-2470]..[S-2475] The ready-made groups the add menu offers above the widgets, so a first desktop
/// is a few clicks. Adding one is adding an entry to <see cref="All"/> (and its two strings to the
/// <c>groups</c> locale area): nothing else names a recipe. <c>ReadyMadeGroupsTests</c> hold every entry
/// to the rules: each kind installed and its config read, no two boxes overlapping, every widget touching
/// another, and the whole fitting a 1280 × 720 work area.
/// </summary>
public static class ReadyMadeGroups
{
    private const string Scope = "ready-made";

    /// <summary>
    /// [S-2474] [S-11090] [S-14713] This PC: the four readings in one column of one width, each with its history under its
    /// item (owner, 2026-11-15: "the this pc group should be one column not multiple"; the old single metrics that drew the
    /// histories gone, WR-58); the network's graph is the Download widget's under the network reading ([S-1194]).
    /// </summary>
    public static ReadyMadeGroup ThisPc { get; } = new("thisPc", Str.Groups_Recipe_ThisPc, Str.Groups_Recipe_ThisPcAbout, Glyphs.Display, AddFolderId.System,
    [
        new("cpu", new(0, 0, 344, 120)),
        new("memory", new(0, 120, 344, 120)),
        new("disk", new(0, 240, 344, 120)),
        new("network", new(0, 360, 344, 60)),
        new("networkDownload", new(0, 420, 344, 120)),
    ]) { Starter = 2 };

    /// <summary>[S-2474] My day: the clock on top, the date joined under it ([S-12805]), the next meeting and the tasks under them.</summary>
    public static ReadyMadeGroup MyDay { get; } = new("myDay", Str.Groups_Recipe_MyDay, Str.Groups_Recipe_MyDayAbout, Glyphs.Calendar, AddFolderId.CalendarMail,
    [
        // The clock as tall as its face at the column's width (a taller one stood room over and under it).
        new("clock", new(0, 0, 320, 84)),
        new("date", new(0, 84, 320, 52)),
        new("meeting", new(0, 136, 320, 60)),
        new("meetings", new(0, 196, 320, HeadLayout.NaturalBand + 120), Config: AfterNext),
        new("tasks", new(0, 346, 320, 210)),
    ]) { Starter = 1 };

    /// <summary>
    /// [S-2474] [S-11172] [S-13900] Weather station: the reading, today's high and low, the wind, the days ahead and the rain
    /// in the next hour, stacked as one panel.
    /// </summary>
    public static ReadyMadeGroup WeatherStation { get; } = new("weatherStation", Str.Groups_Recipe_WeatherStation, Str.Groups_Recipe_WeatherStationAbout, Glyphs.Weather, AddFolderId.Weather,
    [
        new("weatherNow", new(0, 0, 330, 60)),
        .. Metrics(60, 330, "weatherHighLow", "weatherWind"),
        new("weatherForecast", new(0, 60 + (2 * Row), 330, HeadLayout.NaturalBand + 150)),
        new("rainNextHour", new(0, 240 + (2 * Row), 330, 120)),
    ]) { Starter = 3, Title = Str.Groups_Recipe_Weather };

    /// <summary>
    /// [S-11209] My files: the Documents folder as a list on the left; beside it the files opened last,
    /// as many as its box holds. The two are as tall as one another, so they join into one panel.
    /// </summary>
    public static ReadyMadeGroup MyFiles { get; } = new("myFiles", Str.Groups_Recipe_MyFiles, Str.Groups_Recipe_MyFilesAbout, Glyphs.Folder, AddFolderId.Files,
    [
        new("folder", new(0, 0, 300, 270), Config: """{ "style": "list", "path": "%USERPROFILE%\\Documents" }"""),
        new("recentFiles", new(300, 0, 316, 270)),
    ]) { Starter = 5 };

    // ---- [S-11090] The system readings' groups: each old card's look, made of its atoms ----------------

    /// <summary>[S-11090] [S-14713] CPU: the reading with its history under its item (WR-58).</summary>
    public static ReadyMadeGroup Cpu { get; } = new("cpu", Str.Groups_Recipe_Cpu, Str.Groups_Recipe_CpuAbout, Glyphs.Cpu, AddFolderId.System,
    [
        new("cpu", new(0, 0, 240, 120)),
    ]);

    /// <summary>[S-11090] [S-14607] CPU details: the reading over the processor's facts, a single metric each (the old card's four).</summary>
    public static ReadyMadeGroup CpuDetails { get; } = new("cpuDetails", Str.Groups_Recipe_CpuDetails, Str.Groups_Recipe_CpuDetailsAbout, Glyphs.Cpu, AddFolderId.System,
    [
        new("cpu", new(0, 0, 310, 60)),
        .. Metrics(60, 310, "cpuSpeed", "cpuBaseSpeed", "cpuCoreCount", "cpuLogical"),
    ]) { Title = Str.Groups_Recipe_Cpu };

    /// <summary>[S-11090] [S-14713] Memory: the reading with its history under its item (WR-58).</summary>
    public static ReadyMadeGroup Memory { get; } = new("memory", Str.Groups_Recipe_Memory, Str.Groups_Recipe_MemoryAbout, Glyphs.Memory, AddFolderId.System,
    [
        new("memory", new(0, 0, 240, 120)),
    ]);

    /// <summary>[S-11090] [S-14607] Memory details: the reading over its facts, a single metric each.</summary>
    public static ReadyMadeGroup MemoryDetails { get; } = new("memoryDetails", Str.Groups_Recipe_MemoryDetails, Str.Groups_Recipe_MemoryDetailsAbout, Glyphs.Memory, AddFolderId.System,
    [
        new("memory", new(0, 0, 310, 60)),
        .. Metrics(60, 310, "memoryAvailable", "memoryCommitted", "memoryCached"),
    ]) { Title = Str.Groups_Recipe_Memory };

    /// <summary>[S-11090] [S-14713] GPU: the reading with its history under its item (WR-58).</summary>
    public static ReadyMadeGroup Gpu { get; } = new("gpu", Str.Groups_Recipe_Gpu, Str.Groups_Recipe_GpuAbout, Glyphs.Gpu, AddFolderId.System,
    [
        new("gpu", new(0, 0, 240, 120)),
    ]);

    /// <summary>[S-11090] [S-14607] GPU details: the reading over its facts, a single metric each.</summary>
    public static ReadyMadeGroup GpuDetails { get; } = new("gpuDetails", Str.Groups_Recipe_GpuDetails, Str.Groups_Recipe_GpuDetailsAbout, Glyphs.Gpu, AddFolderId.System,
    [
        new("gpu", new(0, 0, 370, 60)),
        .. Metrics(60, 370, "gpuDedicatedMemory", "gpuSharedMemory", "gpuTemperature", "gpuFan"),
    ]) { Title = Str.Groups_Recipe_Gpu };

    /// <summary>[S-11090] Disk: the reads and the writes, each over its history.</summary>
    public static ReadyMadeGroup Disk { get; } = new("disk", Str.Groups_Recipe_Disk, Str.Groups_Recipe_DiskAbout, Glyphs.Disk, AddFolderId.System,
    [
        new("disk", new(0, 0, 300, 120)),
    ]);

    /// <summary>[S-11090] Network: download and upload together (one item, [S-1193]), over the download's own graph ([S-1194]).</summary>
    public static ReadyMadeGroup Network { get; } = new("network", Str.Groups_Recipe_Network, Str.Groups_Recipe_NetworkAbout, Glyphs.Network, AddFolderId.System,
    [
        new("network", new(0, 0, 344, 60)),
        new("networkDownload", new(0, 60, 344, 120)),
    ]);

    /// <summary>[S-11090] Network details: the reading over the connection's facts and its adapters.</summary>
    public static ReadyMadeGroup NetworkDetails { get; } = new("networkDetails", Str.Groups_Recipe_NetworkDetails, Str.Groups_Recipe_NetworkDetailsAbout, Glyphs.Network, AddFolderId.System,
    [
        new("network", new(0, 0, 500, 60)),
        .. Metrics(60, 500, "networkLocalAddress", "networkReceived", "networkSent", "networkLinkSpeed"),
        new("networkAdapters", new(0, 60 + (4 * Row), 500, HeadLayout.NaturalBand + 120)),
    ]) { Title = Str.Groups_Recipe_Network };

    /// <summary>[S-11090] [S-14713] Ping: the latency, and its average with what stands behind it.</summary>
    public static ReadyMadeGroup Ping { get; } = new("ping", Str.Groups_Recipe_Ping, Str.Groups_Recipe_PingAbout, Glyphs.Network, AddFolderId.System,
    [
        new("ping", new(0, 0, 260, 60)),
        new("pingAverage", new(0, 60, 260, 130)),
    ]);

    /// <summary>[S-11090] [S-14607] Ping details: the latency over its statistics, a single metric each.</summary>
    public static ReadyMadeGroup PingDetails { get; } = new("pingDetails", Str.Groups_Recipe_PingDetails, Str.Groups_Recipe_PingDetailsAbout, Glyphs.Network, AddFolderId.System,
    [
        new("ping", new(0, 0, 260, 60)),
        .. Metrics(60, 260, "pingAverage", "pingMinimum", "pingMaximum", "pingJitter"),
    ]) { Title = Str.Groups_Recipe_Ping };

    /// <summary>
    /// [S-11090] Battery: the charge (the battery widget has no graph of its own; the old charge metric that drew one is
    /// gone, WR-58).
    /// </summary>
    public static ReadyMadeGroup Battery { get; } = new("battery", Str.Groups_Recipe_Battery, Str.Groups_Recipe_BatteryAbout, Glyphs.Battery, AddFolderId.Devices,
    [
        new("battery", new(0, 0, 280, 60)),
    ]);

    /// <summary>[S-11090] [S-14607] Battery details: the charge over the battery's facts, a single metric each.</summary>
    public static ReadyMadeGroup BatteryDetails { get; } = new("batteryDetails", Str.Groups_Recipe_BatteryDetails, Str.Groups_Recipe_BatteryDetailsAbout, Glyphs.Battery, AddFolderId.Devices,
    [
        new("battery", new(0, 0, 320, 60)),
        .. Metrics(60, 320, "batteryStatus", "batteryTime", "batteryHealth", "batteryFullCapacity"),
    ]) { Title = Str.Groups_Recipe_Battery };

    /// <summary>[S-11090] [S-14607] Drive: the used share over the drive's facts, a single metric each.</summary>
    public static ReadyMadeGroup Drive { get; } = new("drive", Str.Groups_Recipe_Drive, Str.Groups_Recipe_DriveAbout, Glyphs.Disk, AddFolderId.Devices,
    [
        new("drive/drive", new(0, 0, 280, 60)),
        .. Metrics(60, 280, "driveUsed", "driveFree", "driveCapacity", "driveFileSystem"),
    ]);

    /// <summary>[S-11172] [S-13900] Weather: the reading over its facts, the old weather card as atoms (a widget a fact).</summary>
    public static ReadyMadeGroup Weather { get; } = new("weather", Str.Groups_Recipe_Weather, Str.Groups_Recipe_WeatherAbout, Glyphs.Weather, AddFolderId.Weather,
    [
        new("weatherNow", new(0, 0, 280, 60)),
        .. Metrics(60, 280, "weatherHighLow", "weatherFeelsLike", "weatherHumidity", "weatherWind"),
    ]);

    /// <summary>
    /// [S-14607] Weather facts: every one of the weather's readings where you are, a single metric each, in the facts'
    /// order (owner, 2026-11-20: "add premade groups for the air facts and weather facts").
    /// </summary>
    public static ReadyMadeGroup WeatherFacts { get; } = new("weatherFacts", Str.Groups_Recipe_WeatherFacts, Str.Groups_Recipe_WeatherFactsAbout, Glyphs.Thermometer, AddFolderId.WeatherFacts,
    [
        .. Metrics(0, 310, "weatherTemperature", "weatherHighLow", "weatherFeelsLike", "weatherHumidity", "weatherWind", "weatherPrecipitation", "weatherPressure",
            "weatherUv", "weatherCloudCover", "weatherGusts", "weatherSunrise", "weatherSunset"),
    ]);

    /// <summary>[S-11172] [S-14607] Sun: the sun's path across the sky and its times, a single metric each.</summary>
    public static ReadyMadeGroup Sun { get; } = new("sun", Str.Groups_Recipe_Sun, Str.Groups_Recipe_SunAbout, Glyphs.Sun, AddFolderId.Weather,
    [
        new("sun", new(0, 0, 280, 120)),
        .. Metrics(120, 280, "sunrise", "sunset", "daylight"),
    ]);

    /// <summary>[S-11172] [S-14607] Moon: how much of the moon is lit, its rise, set and next full moon, a single metric each.</summary>
    public static ReadyMadeGroup Moon { get; } = new("moon", Str.Groups_Recipe_Moon, Str.Groups_Recipe_MoonAbout, Glyphs.Moon, AddFolderId.Weather,
    [
        new("moon", new(0, 0, 280, 60)),
        .. Metrics(60, 280, "moonrise", "moonset", "nextFullMoon"),
    ]);

    /// <summary>
    /// [S-11172] [S-14607] Air quality: the air quality index over its readings, a single metric each: UV, fine and coarse
    /// dust, ozone and the worst pollen (owner, 2026-11-20: "add premade groups for the air facts and weather facts").
    /// </summary>
    public static ReadyMadeGroup AirQuality { get; } = new("airQuality", Str.Groups_Recipe_AirQuality, Str.Groups_Recipe_AirQualityAbout, Glyphs.EnergySaver, AddFolderId.Weather,
    [
        new("airQuality", new(0, 0, 330, 60)),
        .. Metrics(60, 330, "airUv", "airPm25", "airPm10", "airOzone", "airPollen"),
    ]);

    /// <summary>
    /// [S-12709] [S-14713] Weather graphs: the next day's temperature, rain and UV, hour by hour, stacked as one panel: each
    /// the weather metric in a box that has its graph ([S-21967]).
    /// </summary>
    public static ReadyMadeGroup WeatherGraphs { get; } = new("weatherGraphs", Str.Groups_Recipe_WeatherGraphs, Str.Groups_Recipe_WeatherGraphsAbout, Glyphs.Thermometer, AddFolderId.Weather,
    [
        new("weatherTemperature", new(0, 0, 320, 180)),
        new("weatherPrecipitation", new(0, 180, 320, 180)),
        new("weatherUv", new(0, 360, 320, 180)),
    ]);

    /// <summary>[S-11172] [S-17705] Exchange rates: a currency pair's rate today and its last 90 days under it (Graph below).</summary>
    public static ReadyMadeGroup ExchangeRates { get; } = new("exchangeRates", Str.Groups_Recipe_ExchangeRates, Str.Groups_Recipe_ExchangeRatesAbout, Glyphs.Stocks, AddFolderId.Markets,
    [
        new("stock/exchangeRate", new(0, 0, 300, 130)),
    ]);

    /// <summary>[S-11172] [S-17705] Stocks: a stock's or a coin's price and its period.</summary>
    public static ReadyMadeGroup Stocks { get; } = new("stocks", Str.Groups_Recipe_Stocks, Str.Groups_Recipe_StocksAbout, Glyphs.Stocks, AddFolderId.Markets,
    [
        new("stock/stock", new(0, 0, 300, 130)),
    ]);

    /// <summary>[S-11340] [S-16512] Now playing: the one widget in Side, every element shown, under its header.</summary>
    public static ReadyMadeGroup NowPlaying { get; } = new("nowPlaying", Str.Groups_Recipe_NowPlaying, Str.Groups_Recipe_NowPlayingAbout, Glyphs.Music, AddFolderId.Media,
    [
        new("music", new(0, 0, 400, 60)),
    ]) { Starter = 4 };

    /// <summary>[S-11340] [S-16512] Now playing, large: the one widget as its cover over the track, its progress and its buttons.</summary>
    public static ReadyMadeGroup NowPlayingLarge { get; } = new("nowPlayingLarge", Str.Groups_Recipe_NowPlayingLarge, Str.Groups_Recipe_NowPlayingLargeAbout, Glyphs.Music, AddFolderId.Media,
    [
        new("music", new(0, 0, 300, 380), Config: """{"style":"cover"}"""),
    ]) { Title = Str.Groups_Recipe_NowPlaying };

    /// <summary>[S-11341] [S-19750] Sound: the volume's thin row over the mixer's, one header (the volume's).</summary>
    public static ReadyMadeGroup Sound { get; } = new("sound", Str.Groups_Recipe_Sound, Str.Groups_Recipe_SoundAbout, Glyphs.Volume3, AddFolderId.Media,
    [
        new("volume", new(0, 0, 300, 30)),
        new("mixer", new(0, 30, 300, HeadLayout.NaturalBand + 120)),
    ]);

    /// <summary>[S-11342] Quick settings: Wi-Fi, Bluetooth, Do not disturb and Night light in a row.</summary>
    public static ReadyMadeGroup QuickSettings { get; } = new("quickSettings", Str.Groups_Recipe_QuickSettings, Str.Groups_Recipe_QuickSettingsAbout, Glyphs.Settings, AddFolderId.QuickSettings,
    [
        new("quickToggle/wifi", new(0, 0, 116, 116)),
        new("quickToggle/bluetooth", new(116, 0, 116, 116)),
        new("quickToggle/doNotDisturb", new(232, 0, 116, 116)),
        new("quickToggle/nightLight", new(348, 0, 116, 116)),
    ]);

    /// <summary>[S-11343] Power: Lock, Sleep, Restart and Shut down in a row.</summary>
    public static ReadyMadeGroup Power { get; } = new("power", Str.Groups_Recipe_Power, Str.Groups_Recipe_PowerAbout, Glyphs.Power, AddFolderId.PowerButtons,
    [
        new("power/lock", new(0, 0, 100, 100)),
        new("power/sleep", new(100, 0, 100, 100)),
        new("power/restart", new(200, 0, 100, 100)),
        new("power/shutdown", new(300, 0, 100, 100)),
    ]);

    /// <summary>[S-11409] The meeting block over the meetings after it: what the Next meeting card was.</summary>
    public static ReadyMadeGroup NextMeetings { get; } = new("nextMeetings", Str.Groups_Recipe_NextMeeting, Str.Groups_Recipe_NextMeetingAbout, Glyphs.Meeting, AddFolderId.CalendarMail,
    [
        new("meeting", new(0, 0, 320, 60)),
        new("meetings", new(0, 60, 320, HeadLayout.NaturalBand + 120), Config: AfterNext),
    ]);

    /// <summary>[S-11409] The inbox beside the task list.</summary>
    public static ReadyMadeGroup InboxAndTasks { get; } = new("inboxAndTasks", Str.Groups_Recipe_InboxAndTasks, Str.Groups_Recipe_InboxAndTasksAbout, Glyphs.Mail, AddFolderId.CalendarMail,
    [
        new("email", new(0, 0, 300, 270)),
        new("tasks", new(300, 0, 300, 270)),
    ]) { Starter = 7 };

    /// <summary>[S-11520] Screen time: the day against what is usual, over the week's apps (their own kind, WR-85), one panel.</summary>
    public static ReadyMadeGroup ScreenTime { get; } = new("screenTime", Str.Groups_Recipe_ScreenTime, Str.Groups_Recipe_ScreenTimeAbout, Glyphs.ScreenTime, AddFolderId.System,
    [
        new("screenTime", new(0, 0, 300, 130)),
        new("screenTimeApps", new(0, 130, 300, HeadLayout.NaturalBand + 300), Config: """{ "period": "Week" }"""),
    ]) { Starter = 6 };

    /// <summary>[S-21960] A single metric's height in a group: the one line, a fact that does not move and one that does alike.</summary>
    private static double Row => FactCardPlan.Natural(FactClass.Moment).Height;

    /// <summary>[S-16964] A Meetings list under a Meeting: the next meeting left out (it stands over it), compact rows.</summary>
    private const string AfterNext = """{ "afterNext": true, "style": "list", "density": "Compact" }""";

    /// <summary>[S-14607] Single metrics stacked from <paramref name="top"/>, <paramref name="width"/> wide, one thin row each, touching.</summary>
    private static IEnumerable<ReadyMadeWidget> Metrics(double top, double width, params string[] kinds)
        => kinds.Select((kind, i) => new ReadyMadeWidget(kind, new(0, top + (i * Row), width, Row)));

    /// <summary>[S-2470] Every ready-made group, in the add menu's order.</summary>
    public static IReadOnlyList<ReadyMadeGroup> All { get; } = [ThisPc, MyDay, WeatherStation, MyFiles, Cpu, CpuDetails, Memory, MemoryDetails, Gpu, GpuDetails, Disk, Network, NetworkDetails, Ping, PingDetails, Battery, BatteryDetails, Drive, Weather, WeatherFacts, Sun, Moon, AirQuality, WeatherGraphs, ExchangeRates, Stocks, NextMeetings, InboxAndTasks, NowPlaying, NowPlayingLarge, Sound, QuickSettings, Power, ScreenTime];

    /// <summary>The ready-made group named <paramref name="id"/>, or null.</summary>
    public static ReadyMadeGroup? Find(string? id) => All.FirstOrDefault(r => string.Equals(r.Id, id, StringComparison.Ordinal));

    /// <summary>
    /// [S-2472] The groups this build can place: every kind of each one installed. One whose widget a
    /// build lacks is left out of the menu whole, never placed in part.
    /// </summary>
    public static IReadOnlyList<ReadyMadeGroup> Offered()
        => [.. All.Where(r => r.Widgets.All(w => WidgetPick.TryParse(w.Kind, out _)))];

    /// <summary>[S-2471] A recipe box on <paramref name="screen"/>, its group's corner at (<paramref name="xDip"/>, <paramref name="yDip"/>) DIPs.</summary>
    public static FracRect Rect(ReadyMadeBox box, ScreenMetrics screen, double xDip = 0, double yDip = 0)
        => FracRect.FromDips((xDip + box.X) / screen.Width, (yDip + box.Y) / screen.Height, box.Width, box.Height, screen);

    /// <summary>
    /// [S-11809] The recipe's boxes on <paramref name="screen"/> (its corner at the origin) as the
    /// desktop places and paints them with <paramref name="sizes"/>: one block (<see cref="GridFit.Layout"/>)
    /// in which each box asks for its card's DIPs at the content scale, held to its kind's
    /// sizing there (on the grid in whole cells), every edge the recipe shares still shared.
    /// </summary>
    public static IReadOnlyList<FracRect> Laid(ReadyMadeGroup recipe, ScreenMetrics screen, PlacementSizes sizes)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        var boxes = recipe.Widgets.Select(w => Rect(w.Box, screen)).ToList();
        if (!screen.IsUsable)
        {
            return boxes;
        }

        var scale = double.IsFinite(sizes.Scale) && sizes.Scale > 0 ? sizes.Scale : 1;
        IReadOnlyList<SizeLimits?> limits = Build(recipe, screen) is { } widgets
            ? [.. widgets.Select(w => SizeFit.Limits(w, screen, scale))]
            : [.. boxes.Select(_ => (SizeLimits?)null)];
        var asked = recipe.Widgets.Select(w => (w.Box.Width * scale / screen.Width, w.Box.Height * scale / screen.Height)).ToList();
        return GridFit.Layout(boxes, limits, screen, asked);
    }

    /// <summary>
    /// [S-2471] The widgets of <paramref name="recipe"/> on <paramref name="screen"/>, its corner at
    /// (<paramref name="xDip"/>, <paramref name="yDip"/>) DIPs, every id new, each the kind's default config
    /// with the fragment over it (as the first-run seed builds them): loose widgets, in no group of any
    /// kind ([S-2475]). Null, logged, when this build lacks one of its kinds.
    /// </summary>
    public static List<WidgetInstance>? Build(ReadyMadeGroup recipe, ScreenMetrics screen, double xDip = 0, double yDip = 0)
    {
        ArgumentNullException.ThrowIfNull(recipe);

        var widgets = new List<WidgetInstance>(recipe.Widgets.Count);
        foreach (var part in recipe.Widgets)
        {
            var rect = Rect(part.Box, screen, xDip, yDip);
            if (FirstRunDesktop.Build(new FirstRunDesktop.Seed(part.Kind, rect, Config: part.Fragment)) is not { } widget)
            {
                Log.Warn(Scope, $"'{recipe.Id}' names a widget this build does not have ('{part.Kind}'); it is not placed");
                return null;
            }

            widgets.Add(widget);
        }

        return widgets;
    }
}
