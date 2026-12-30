using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-24050]..[S-24056] The state file of Themia 1.0.1, the version Store users have, loads with their desktop kept.
/// <para>
/// <c>Fixtures/state-1.0.1.json</c> is frozen: never edit or regenerate it. It was written on 2026-12-25 by the code of the tag
/// v1.0.1 itself, checked out and built, through its own <c>AppStateStore</c>, and read back by its own load without a repair.
/// What is in it: the two views 1.0.1 seeds (<c>AppState.CreateDefault</c>); one new widget of every kind it had
/// (<c>every-1..6</c>); the widgets of its own test fixtures <c>state-{account,files,local,online,rss,system}-configured.json</c>;
/// the settings that changed since and each reading of its Metric widget (<c>changed</c>); desktops with icons and an open and a
/// rolled-up fence (<c>desktop-0..2</c>); an empty view. Each view but the seeds is laid by 1.0.1's own grid and fence code for
/// the screen in <see cref="Screens"/>. All names, accounts and paths in it are made up.
/// </para>
/// </summary>
public sealed class StateUpgradeTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("themia-upgrade-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static string Fixture([CallerFilePath] string here = "")
        => Path.Combine(Path.GetDirectoryName(here)!, "Fixtures", "state-1.0.1.json");

    /// <summary>The kinds of 1.0.1 nothing stands for today: removed by the owner's word (WR-109).</summary>
    private static readonly string[] Gone = ["character", "divider"];

    /// <summary>The screen, in DIPs, each view of the file was laid on by 1.0.1.</summary>
    private static readonly Dictionary<string, (double W, double H)> Screens = new()
    {
        ["home"] = (2560, 1440), ["work"] = (2560, 1440),
        ["every-1"] = (1920, 1080), ["every-2"] = (1536, 864), ["every-3"] = (2560, 1440),
        ["every-4"] = (2560 / 1.5, 1600 / 1.5), ["every-5"] = (3440, 1440), ["every-6"] = (1080, 1920),
        ["account"] = (3440, 1440), ["files"] = (1536, 864), ["local"] = (1536, 864), ["online"] = (1536, 864),
        ["rss"] = (1080, 1920), ["system"] = (1920, 1080), ["changed"] = (1920, 1080),
        ["desktop-0"] = (1920, 1080), ["desktop-1"] = (1536, 864), ["desktop-2"] = (2560 / 1.5, 1600 / 1.5),
    };

    private static ParseResult Upgraded()
    {
        var parsed = StateDocument.Parse(File.ReadAllText(Fixture()));
        Assert.True(parsed.State is not null, parsed.Problem);
        return parsed;
    }

    private static IEnumerable<(string View, JsonObject Widget)> Old()
        => JsonNode.Parse(File.ReadAllText(Fixture()))!["views"]!.AsArray()
            .SelectMany(v => v!["widgets"]!.AsArray().Select(w => ((string)v["id"]!, w!.AsObject())));

    private static WidgetInstance Widget(AppState state, string id) => state.Views.SelectMany(v => v.Design.Widgets).Single(w => w.Id == id);

    private static JsonObject Config(AppState state, string id)
        => JsonNode.Parse(JsonSerializer.Serialize(Widget(state, id).Config, StateJson.WidgetConfig))!.AsObject();

    [Fact]
    public void S24050_the_file_of_1_0_1_loads()
    {
        var parsed = Upgraded();

        Assert.True(parsed.Upgraded);
        Assert.Equal(AppState.CurrentSchemaVersion, parsed.State!.SchemaVersion);
        Assert.Contains(parsed.Repairs, r => r.Contains("1.0.1", StringComparison.Ordinal));
    }

    [Fact]
    public void S24050_an_import_of_a_1_0_1_file_reads_it_the_same_way()
    {
        var read = SettingsTransfer.ReadFile(Fixture());

        Assert.Equal(Upgraded().State!.Views.Sum(v => v.Widgets.Count), read.State!.Views.Sum(v => v.Widgets.Count));
    }

    [Fact]
    public void S24050_the_views_the_design_and_the_preferences_are_kept()
    {
        var state = Upgraded().State!;

        Assert.Equal(19, state.Views.Count);
        Assert.Equal(["home", "work", "every-1"], state.Views.Take(3).Select(v => v.Id));
        Assert.Equal("work", state.ActiveViewId);
        Assert.Equal("desktop-0", state.MonitorViews["DISPLAY-A"]);
        Assert.Equal("work", state.MonitorViews["DISPLAY-B"]);
        Assert.Equal("home", state.DefaultViewForNewDisplays);
        Assert.Contains("DISPLAY-C", state.DisabledMonitors);
        Assert.Equal(1.25, state.MonitorScales["DISPLAY-B"]);
        Assert.Contains("DISPLAY-A", state.ViewBars.Keys);

        Assert.Equal(AppTheme.Dark, state.Design.Theme);
        Assert.Equal(1.1, state.Design.FontScale);
        Assert.Equal(12, state.Design.CornerRadiusPx);
        Assert.Equal("#00AA55", state.Design.AccentColours.Dark);
        Assert.Equal(WidgetBorderStyle.Dashed, state.Design.BorderStyle);
        Assert.Equal(("#203040", 0.7), (state.Design.Background.Colours.Dark, state.Design.Background.Opacity));
        Assert.Equal(1.6, state.Design.Tokens.FrostSaturation);

        Assert.True(state.Preferences.GameModeSuspend);
        Assert.True(state.Preferences.RunAtStartup);
        Assert.Equal(["#FF8800"], state.Preferences.RecentColours);
        Assert.Equal(9, state.Desktop.Known.Count);

        var desktop = state.Views.Single(v => v.Id == "desktop-0");
        Assert.Equal(("\uE80F", "#FF8800"), (desktop.Icon, desktop.Color));
        var looked = Widget(state, "fence-0-rolled");
        Assert.Equal(("#112233", 0.5, 1.25, "#ABCDEF", "D:\\Pictures\\ground.png"), (looked.Background.Colours.Dark, looked.Background.Opacity, looked.Scale, looked.ItemTextColours.Dark, looked.BackgroundImage));
    }

    /// <summary>[S-24346] One colour becomes the side of the mode it was made for; a style's own colours become that style, in the mode the user had.</summary>
    [Fact]
    public void S24346_a_colour_goes_to_the_side_it_was_made_for_and_a_style_stays_one()
    {
        var state = Upgraded().State!;
        Assert.Equal(new ColourPair(string.Empty, "#203040"), state.Design.Background.Colours);
        Assert.Equal(new ColourPair(string.Empty, "#ABCDEF"), Widget(state, "fence-0-rolled").ItemTextColours);

        // With Windows' mode the colour says: a pale card is a light one, a pale text a dark mode's.
        var windows = Loaded(design => (design["theme"], design["background"]!["colour"], design["itemTextColor"]) = ("System", "#F0E8D8", "#F0E8D8"));
        Assert.Equal(("#F0E8D8", string.Empty), (windows.Background.Colours.Light, windows.Background.Colours.Dark));
        Assert.Equal((string.Empty, "#F0E8D8"), (windows.ItemTextColours.Light, windows.ItemTextColours.Dark));

        // 1.0.1's Midnight.
        var midnight = Loaded(design =>
        {
            design["background"] = new JsonObject { ["kind"] = "Colour", ["colour"] = "#121214", ["opacity"] = 1 };
            (design["primaryColor"], design["borderColor"], design["borderStyle"]) = ("#A99BFF", "#FFFFFF", "Solid");
            (design["borderOpacity"], design["cornerRadiusPx"], design["blurBehind"]) = (0.12, 8, false);
            design.Remove("tokens");
        });
        Assert.Equal((AppTheme.Dark, DesignPresetId.Midnight), (midnight.Theme, DesignPresets.Match(midnight)));

        static DesignState Loaded(Action<JsonObject> change)
        {
            var file = JsonNode.Parse(File.ReadAllText(Fixture()))!;
            change(file["design"]!.AsObject());
            return StateDocument.Parse(file.ToJsonString()).State!.Design;
        }
    }

    [Fact]
    public void S24054_every_widget_is_there_but_those_of_the_two_kinds_nothing_stands_for()
    {
        var parsed = Upgraded();
        var kept = parsed.State!.Views.SelectMany(v => v.Widgets.Select(w => (v.Id, w.Id))).ToHashSet();

        var lost = Old().Where(o => !kept.Contains((o.View, (string)o.Widget["id"]!))).Select(o => (string)o.Widget["config"]!["kind"]!).ToList();

        Assert.Equal(Gone, lost.Order(StringComparer.Ordinal));
        Assert.All(Gone, kind => Assert.Contains(parsed.Repairs, r => r.Contains($"'{kind}'", StringComparison.Ordinal)));
    }

    /// <summary>What each kind of 1.0.1 that is gone became; a kind of the file that is neither here nor installed fails.</summary>
    [Theory]
    [InlineData("kind-batteryCharge", "battery")]
    [InlineData("kind-cpuLoad", "cpu")]
    [InlineData("kind-cpuCores", "cpu")]
    [InlineData("kind-gpuLoad", "gpu")]
    [InlineData("kind-gpuEngines", "gpu")]
    [InlineData("kind-memoryInUse", "memory")]
    [InlineData("kind-driveActivity", "disk")]
    [InlineData("kind-exchangeRate", "stock")]
    [InlineData("kind-exchangeHistory", "stock")]
    [InlineData("kind-stockHistory", "stock")]
    [InlineData("kind-screenTimeChart", "screenTime")]
    [InlineData("kind-screenTimeDonut", "screenTimeApps")]
    [InlineData("kind-weekPlanner", "calendarWeek")]
    [InlineData("kind-meetings", "calendarAgenda")]
    [InlineData("kind-metrics", "cpu")]
    [InlineData("kind-usbStick", "drive")]
    [InlineData("kind-networkDrive", "drive")]
    [InlineData("kind-usbSticks", "drives")]
    [InlineData("kind-networkDrives", "drives")]
    [InlineData("kind-shutdown", "power")]
    [InlineData("kind-restart", "power")]
    [InlineData("kind-sleep", "power")]
    [InlineData("kind-hibernate", "power")]
    [InlineData("kind-lock", "power")]
    [InlineData("kind-signOut", "power")]
    [InlineData("kind-screenOff", "power")]
    public void S24054_a_kind_that_went_becomes_the_one_that_shows_the_same(string id, string kind)
        => Assert.Equal(kind, Widget(Upgraded().State!, id).Kind.Value);

    [Fact]
    public void S24054_a_kind_that_is_still_there_stays_itself()
    {
        var state = Upgraded().State!;
        var installed = ModuleCatalog.Widgets.Select(w => w.Id.Value).ToHashSet();

        Assert.All(
            Old().Where(o => o.View.StartsWith("every", StringComparison.Ordinal) && installed.Contains((string)o.Widget["config"]!["kind"]!)),
            o => Assert.Equal((string)o.Widget["config"]!["kind"]!, Widget(state, (string)o.Widget["id"]!).Kind.Value));
    }

    [Theory]
    [InlineData("cpu", "cpu")]
    [InlineData("gpu", "gpu", "adapter", "1")]
    [InlineData("memory", "memory")]
    [InlineData("drive", "disk", "drive", "D:\\")]
    [InlineData("network", "network")]
    [InlineData("ping", "ping", "host", "example.com")]
    [InlineData("battery", "battery")]
    [InlineData("temperature", "weatherTemperature", "latitude", "47.36")]
    [InlineData("feelsLike", "weatherFeelsLike", "latitude", "47.36")]
    [InlineData("precipitation", "weatherPrecipitation", "latitude", "47.36")]
    [InlineData("snowfall", "weatherPrecipitation", "latitude", "47.36")]
    [InlineData("precipitationChance", "weatherPrecipitation", "latitude", "47.36")]
    [InlineData("wind", "weatherWind", "latitude", "47.36")]
    [InlineData("humidity", "weatherHumidity", "latitude", "47.36")]
    [InlineData("pressure", "weatherPressure", "latitude", "47.36")]
    [InlineData("uv", "weatherUv", "latitude", "47.36")]
    [InlineData("cloudCover", "weatherCloudCover", "latitude", "47.36")]
    [InlineData("sunshine", "daylight", "latitude", "47.36")]
    [InlineData("aqi", "airQuality", "scale", "European")]
    [InlineData("usAqi", "airQuality", "scale", "Us")]
    [InlineData("no2", "airQuality", "latitude", "47.36")]
    [InlineData("pm25", "airPm25", "latitude", "47.36")]
    [InlineData("pm10", "airPm10", "latitude", "47.36")]
    [InlineData("ozone", "airOzone", "latitude", "47.36")]
    [InlineData("pollen", "airPollen", "latitude", "47.36")]
    [InlineData("pollenAlder", "airAlder", "latitude", "47.36")]
    [InlineData("pollenBirch", "airBirch", "latitude", "47.36")]
    [InlineData("pollenGrass", "airGrass", "latitude", "47.36")]
    [InlineData("pollenMugwort", "airMugwort", "latitude", "47.36")]
    [InlineData("pollenOlive", "airOlive", "latitude", "47.36")]
    [InlineData("pollenRagweed", "airRagweed", "latitude", "47.36")]
    [InlineData("stock", "stock", "symbol", "AAPL")]
    [InlineData("exchangeRate", "stock", "quoteCurrency", "JPY")]
    public void S24054_a_metric_becomes_the_widget_of_its_reading(string metric, string kind, string? key = null, string? value = null)
    {
        var config = Config(Upgraded().State!, "metric-" + metric);

        Assert.Equal(kind, (string)config["kind"]!);
        if (key is not null)
        {
            Assert.Equal(value, config[key]!.ToString());
        }
    }

    [Fact]
    public void S24054_every_metric_of_the_file_is_in_that_table()
    {
        var state = Upgraded().State!;
        Assert.Equal(33, state.Views.SelectMany(v => v.Widgets).Count(w => w.Id.StartsWith("metric-", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("styled-calendar-day", "calendarDay", "accountIds", """["google:1234"]""")]
    [InlineData("styled-calendar-chips", "calendar", "style", "\"events\"")]
    [InlineData("styled-calendar-numbers", "calendarYear", "hiddenParts", "[]")]
    [InlineData("kind-clock", "clock", "hiddenParts", """["seconds"]""")]
    [InlineData("styled-clock-seconds", "clock", "hiddenParts", "[]")]
    [InlineData("styled-music", "music", "hiddenParts", """["cover","artist","album","elapsed","length","previous","playPause","next"]""")]
    [InlineData("styled-folder", "folder", "hiddenParts", """["date"]""")]
    [InlineData("styled-exchangeHistory", "stock", "shows", "\"exchangeRate\"")]
    [InlineData("styled-stockHistory", "stock", "range", "\"Year\"")]
    [InlineData("styled-tasks-today", "tasks", "lists", """{"google:1234":["__today__"]}""")]
    [InlineData("styled-power", "power", "action", "\"shutdown\"")]
    [InlineData("styled-toggle", "quickToggle", "style", "\"switch\"")]
    [InlineData("styled-gpuLoad", "gpu", "adapter", "1")]
    [InlineData("styled-gpuEngines", "gpu", "adapter", "1")]
    [InlineData("styled-driveActivity", "disk", "drive", "\"D:\\\\\"")]
    [InlineData("styled-networkDrive", "drive", "drive", "\"Z:\\\\\"")]
    public void S24055_a_choice_that_has_another_name_now_is_kept(string id, string kind, string key, string value)
    {
        var config = Config(Upgraded().State!, id);

        Assert.Equal(kind, (string)config["kind"]!);
        Assert.Equal(value, config[key]!.ToJsonString());
    }

    [Fact]
    public void S24055_the_choices_of_1_0_1s_own_fixtures_are_kept()
    {
        var state = Upgraded().State!;
        JsonObject Only(string kind, Func<JsonObject, bool> of)
            => state.Views.SelectMany(v => v.Widgets).Where(w => w.Kind.Value == kind).Select(w => Config(state, w.Id)).Single(of);

        var tasks = Only("tasks", c => (string?)c["listName"] == "Groceries");
        Assert.Equal("""{"work-graph-id":["AQMkAD-list"]}""", tasks["lists"]!.ToJsonString());
        Assert.Equal("""["work-graph-id"]""", tasks["accountIds"]!.ToJsonString());
        Assert.Equal("""["dueDate"]""", tasks["hiddenParts"]!.ToJsonString());
        Assert.Equal("milk", (string)tasks["textFilter"]!);
        Only("tasks", c => c["localListIds"]!.ToJsonString() == """["l-0001"]""");

        var agenda = Only("calendarAgenda", c => (int)c["agendaCount"]! == 40);
        Assert.Equal(7, (int)agenda["agendaDays"]!);
        Assert.Contains("team@group.calendar.example", agenda["calendars"]!.ToJsonString(), StringComparison.Ordinal);

        Assert.Equal("Weekly", (string)Only("habitHistory", c => (string?)c["listId"] == "list-weekly")["period"]!);
        Assert.Equal("list", (string)Only("habitTracker", c => (string?)c["listId"] == "list-morning")["style"]!);
        Only("notes", c => (string?)c["noteId"] == "1a2b3c4d5e6f708192a3b4c5d6e7f809");
        Only("stock", c => (string?)c["symbol"] == "bitcoin" && (double)c["sharesOwned"]! == 0.25);
        Only("rss", c => c["hiddenParts"]!.ToJsonString() == """["source","preview","date"]""" && c["feeds"]!.AsArray().Count == 3);
        Only("drive", c => (string?)c["drive"] == "E:\\" && (string?)c["style"] == "gauge");
    }

    [Fact]
    public void S24053_the_grid_each_view_was_laid_on_is_found()
    {
        var state = Upgraded().State!;

        Assert.All(state.Views.Where(v => Screens.ContainsKey(v.Id)), v =>
        {
            var (w, h) = Screens[v.Id];
            Assert.True(new GridSpace((int)Math.Round(w / 10), (int)Math.Round(h / 10)) == v.Design.Grid, $"{v.Id}: {v.Design.Grid}");
        });
    }

    [Fact]
    public void S24052_a_box_is_where_it_was_and_on_the_screen()
    {
        var state = Upgraded().State!;
        var areas = JsonNode.Parse(File.ReadAllText(Fixture()))!["views"]!.AsArray().ToDictionary(v => (string)v!["id"]!, v => v!["workArea"]);
        foreach (var (view, old) in Old().Where(o => !Gone.Contains((string)o.Widget["config"]!["kind"]!)))
        {
            var id = (string)old["id"]!;
            var (w, h) = Screens[view];
            var box = state.Views.Single(v => v.Id == view).Design.Widgets.Single(x => x.Id == id).Rect;
            var (left, top) = areas[view] is { } area ? ((double)area["x"]!, (double)area["y"]!) : (0, 0);
            var height = old["config"]!["rolledUp"] is { } up && (bool)up ? (double)old["config"]!["openHeight"]! : (double)old["h"]!;

            // In DIPs on that screen: each edge within half a cell.
            Near((double)old["x"]! * w, (box.X + left) * w);
            Near((double)old["y"]! * h, (box.Y + top) * h);
            Near(((double)old["x"]! + (double)old["w"]!) * w, (box.Right + left) * w);
            Near(((double)old["y"]! + height) * h, (box.Bottom + top) * h);
            Assert.True(box is { X: >= 0, Y: >= 0, Right: <= 1 + 1e-9, Bottom: <= 1 + 1e-9 }, $"{view} {id}: {box}");

            void Near(double was, double now) => Assert.True(Math.Abs(was - now) <= 5.1, $"{view} {id}: {was:0.#} is {now:0.#}");
        }
    }

    [Fact]
    public void S24052_the_visible_area_comes_from_the_view()
    {
        var views = Upgraded().State!.Views.ToDictionary(v => v.Id);

        Assert.Equal(new GridSpace(192, 103), views["every-1"].Design.KnownArea);
        Assert.Null(views["home"].Design.KnownArea);
    }

    [Fact]
    public void S24056_a_rolled_up_fence_keeps_its_open_box_its_items_and_its_icons_look()
    {
        var state = Upgraded().State!;
        var config = Config(state, "fence-0-rolled");

        Assert.True((bool)config["head"]!["rolledUp"]!);
        Assert.True((bool)config["head"]!["rollUp"]!);
        Assert.Equal(3, config["items"]!.AsArray().Count);
        Assert.Equal("Medium", (string)config["iconSize"]!);
        Assert.Equal(23, (int)Math.Round(Widget(state, "fence-0-rolled").Rect.H * 108));
        Assert.False((bool)Config(state, "fence-0-open")["head"]!["rolledUp"]!);
    }

    [Theory]
    [InlineData("state-1.0.1.json")]
    [InlineData("state-files-configured.json")]
    public void S24432_the_desktops_one_icon_look_goes_to_every_view_that_has_none(string file)
    {
        // The released file, and one of this schema as it was written until 2026-12-26.
        var document = JsonNode.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(Fixture())!, file)))!.AsObject();
        var preferences = document["preferences"]!.AsObject();
        (preferences["desktopIconSize"], preferences["desktopIconLayout"]) = ("Large", "Beside");
        document["views"]![0]!["iconSize"] = "Small";

        var parsed = StateDocument.Parse(document.ToJsonString());

        Assert.True(parsed.State is not null, parsed.Problem);
        Assert.Equal(new DesktopLook(DesktopIconSize.Small, DesktopIconLayout.Beside), parsed.State!.Views[0].IconLook);
        Assert.All(parsed.State.Views.Skip(1), v => Assert.Equal(new DesktopLook(DesktopIconSize.Large, DesktopIconLayout.Beside), v.IconLook));
        Assert.Contains(parsed.Repairs, r => r.Contains("each view's own now", StringComparison.Ordinal));
        Assert.DoesNotContain(parsed.Repairs, r => r.Contains("unknown key", StringComparison.Ordinal));

        // Once: what is written holds no such preference any more.
        var saved = JsonSerializer.Serialize(parsed.State, StateJson.AppState);
        Assert.DoesNotContain("desktopIconSize", saved, StringComparison.Ordinal);
        Assert.Empty(StateDocument.Parse(saved).Repairs);
    }

    /// <summary>A drawing as 1.0.1 and every build until 2026-12-26 wrote it into its widget.</summary>
    private const string Drawn = """[{"color":"#0078D4","width":3,"points":[0.1034,0.25,0.5,0.7071]},{"color":"#F43F5E","width":8,"points":[0.9,0.1]}]""";

    [Theory]
    [InlineData("state-1.0.1.json")]
    [InlineData("state-files-configured.json")]
    public void S24566_a_scratchpad_s_drawing_moves_to_the_drawings_stroke_for_stroke(string file)
    {
        var document = JsonNode.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(Fixture())!, file)))!.AsObject();
        var view = document["views"]![0]!.AsObject();
        void Add(string id, string more) => view["widgets"]!.AsArray().Add(JsonNode.Parse(
            $$$"""{"id":"{{{id}}}","x":0.1,"y":0.1,"w":0.2,"h":0.2,"config":{"kind":"scratchpad","penColor":"#10B981","penWidth":6{{{more}}}}}"""));
        Add("pad-drawn", $$""","strokes":{{Drawn}},"shape":1.83,"across":480""");
        Add("pad-named", $$""","strokes":{{Drawn}},"head":{"title":"Floor plan"}""");
        Add("pad-titled", ""","strokes":[],"head":{"title":"Garden"}""");
        Add("pad-empty", ""","strokes":[]""");

        var parsed = StateDocument.Parse(document.ToJsonString());

        Assert.True(parsed.State is not null, parsed.Problem);
        Assert.True(parsed.Upgraded); // the file with the drawings in it is kept
        Assert.Equal([null, "Floor plan", "Garden"], parsed.Drawings.Select(d => d.Title));
        Assert.Equal(["pad-drawn", "pad-named", "pad-titled"], parsed.Drawings.Select(d => parsed.State!.Views.SelectMany(v => v.Widgets).Single(w => w.Id.StartsWith("pad", StringComparison.Ordinal) && Id(w.Id) == d.Id).Id));
        Assert.Null(Id("pad-empty"));
        Assert.All(parsed.Drawings, d => Assert.True(Themia.Core.Notes.NoteStore.IsValidId(d.Id)));

        // Every number as it was written, and the pen still the widget's.
        Assert.Equal($$"""{"strokes":{{Drawn}},"shape":1.83,"across":480}""", parsed.Drawings[0].Content);
        var drawing = Themia.Widget.Scratchpad.PadDrawing.Read(parsed.Drawings[0].Content)!;
        Assert.Equal((2, 1.83, 480.0), (drawing.Strokes.Count, drawing.Shape, drawing.Across));
        Assert.Equal([0.1034, 0.25, 0.5, 0.7071], drawing.Strokes[0].Points);
        Assert.Equal((6, "#10B981"), ((int)Config(parsed.State!, "pad-drawn")["penWidth"]!, (string)Config(parsed.State!, "pad-drawn")["penColor"]!));
        Assert.DoesNotContain(parsed.Repairs, r => r.Contains("strokes", StringComparison.Ordinal) || r.Contains("scratchpad", StringComparison.OrdinalIgnoreCase));

        // The same file read again names the same drawings; what is saved holds none and is not upgraded.
        Assert.Equal(parsed.Drawings.Select(d => d.Id), StateDocument.Parse(document.ToJsonString()).Drawings.Select(d => d.Id));
        var again = StateDocument.Parse(JsonSerializer.Serialize(parsed.State!, StateJson.AppState));
        Assert.Equal((false, 0, 0), (again.Upgraded, again.Drawings.Count, again.Repairs.Count));

        string? Id(string widget) => (string?)Config(parsed.State!, widget)["drawingId"];
    }

    [Theory]
    [InlineData("7")]
    [InlineData("null")]
    [InlineData("{}")]
    public void S24566_a_scratchpad_whose_strokes_are_none_loads_as_a_new_one(string strokes)
    {
        var parsed = StateDocument.Parse($$$"""{"schemaVersion":{{{AppState.CurrentSchemaVersion}}},"views":[{"id":"a","name":"A","widgets":[{"id":"w","x":0,"y":0,"w":0.1,"h":0.1,"config":{"kind":"scratchpad","strokes":{{{strokes}}},"head":7}}]}]}""");

        Assert.Empty(parsed.Drawings);
    }

    [Fact]
    public async Task S24566_the_file_with_the_drawings_is_kept_at_the_first_save()
    {
        var path = Path.Combine(_folder, "state.json");
        var old = $$$"""{"schemaVersion":{{{AppState.CurrentSchemaVersion}}},"views":[{"id":"a","name":"A","widgets":[{"id":"w","x":0,"y":0,"w":0.1,"h":0.1,"config":{"kind":"scratchpad","strokes":{{{Drawn}}}}}]}]}""";
        File.WriteAllText(path, old);

        await using var store = new AppStateStore(path);
        var loaded = store.Load();
        Assert.Single(loaded.Drawings);
        store.SaveSoon(StateSnapshot.Take(loaded.State));
        await store.FlushAsync();

        Assert.Equal(old, File.ReadAllText(Assert.Single(Directory.GetFiles(_folder), f => f != path)));
        Assert.Empty(new AppStateStore(path).Load().Drawings);
    }

    [Fact]
    public void S24050_what_was_upgraded_saves_and_loads_unchanged()
    {
        var saved = JsonSerializer.Serialize(Upgraded().State!, StateJson.AppState);
        var again = StateDocument.Parse(saved);

        Assert.False(again.Upgraded);
        Assert.Empty(again.Repairs);
        Assert.Equal(saved, JsonSerializer.Serialize(again.State!, StateJson.AppState));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(0)]
    public void S1050_a_schema_no_release_wrote_is_refused(int schema)
    {
        var json = File.ReadAllText(Fixture()).Replace("\"schemaVersion\": 1,", $"\"schemaVersion\": {schema},", StringComparison.Ordinal);

        Assert.Equal(ParseRefusal.NotState, StateDocument.Parse(json).Refusal);
    }

    /// <summary>A file of schema 1 that is damaged is never half-built and never throws: it is refused, or what is broken in it is mended.</summary>
    [Theory]
    [InlineData("""{"schemaVersion":1}""")]
    [InlineData("""{"schemaVersion":1,"views":7}""")]
    [InlineData("""{"schemaVersion":1,"views":[null,3,{"id":"a","name":5,"widgets":{}}]}""")]
    [InlineData("""{"schemaVersion":1,"views":[{"id":"a","name":"A","workArea":{"x":0,"y":0,"w":0,"h":-1},"widgets":[null,{"id":"w","x":"no","config":{"kind":"clock"}},{"x":0,"y":0,"w":0.1,"h":0.1,"config":{"kind":"clock"}},{"id":"f","x":0.1,"y":0.1,"w":0.1,"h":0.1,"config":{"kind":"fence","rolledUp":3,"openHeight":"x"}}]}],"desktop":{"fallbacks":[1,{"view":"a","rect":5}]}}""")]
    [InlineData("""{"schemaVersion":1,"preferences":[],"views":[{"id":"a","name":"A","widgets":[{"id":"w","x":1e300,"y":0,"w":1e-300,"h":1,"config":{"kind":"desktopItem"}}]}]}""")]
    public void S24050_a_damaged_1_0_1_file_never_throws(string json)
    {
        var parsed = StateDocument.Parse(json);

        Assert.True(parsed.State is not null || parsed.Refusal != ParseRefusal.None);
    }

    [Fact]
    public async Task S24051_the_old_file_is_kept_beside_the_new_one_at_the_first_save()
    {
        var path = Path.Combine(_folder, "state.json");
        File.Copy(Fixture(), path);
        var old = File.ReadAllBytes(path);

        await using (var store = new AppStateStore(path))
        {
            var loaded = store.Load();
            Assert.Equal(LoadOutcome.Loaded, loaded.Outcome);
            Assert.Equal([path], Directory.GetFiles(_folder));

            store.SaveSoon(StateSnapshot.Take(loaded.State));
            await store.FlushAsync();
            store.SaveSoon(StateSnapshot.Take(loaded.State));
            await store.FlushAsync();
        }

        var backup = Assert.Single(Directory.GetFiles(_folder), f => f != path);
        Assert.StartsWith("state.before-upgrade-", Path.GetFileName(backup), StringComparison.Ordinal);
        Assert.Equal(old, File.ReadAllBytes(backup));
        Assert.False(StateDocument.Parse(File.ReadAllText(path)).Upgraded);
    }

    [Fact]
    public async Task S24051_a_file_that_cannot_be_kept_is_not_written_over()
    {
        var path = Path.Combine(_folder, "state.json");
        File.Copy(Fixture(), path);
        var old = File.ReadAllBytes(path);
        await using var store = new AppStateStore(path);
        var loaded = store.Load();

        // Somebody holds it so that it can be replaced and not read.
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Delete))
        {
            store.SaveSoon(StateSnapshot.Take(loaded.State));
            await store.FlushAsync();
        }

        Assert.Equal(old, File.ReadAllBytes(path));

        store.SaveSoon(StateSnapshot.Take(loaded.State));
        await store.FlushAsync();
        Assert.Contains(Directory.GetFiles(_folder), f => Path.GetFileName(f).StartsWith("state.before-upgrade-", StringComparison.Ordinal) && File.ReadAllBytes(f).SequenceEqual(old));
    }

    [Fact]
    public async Task S24051_a_store_that_only_looks_leaves_the_old_file_alone()
    {
        var path = Path.Combine(_folder, "state.json");
        File.Copy(Fixture(), path);
        await using var store = AppStateStore.Detached(path);

        store.SaveSoon(StateSnapshot.Take(store.Load().State));
        await store.FlushAsync();

        Assert.Equal([path], Directory.GetFiles(_folder));
    }

    /// <summary>
    /// [S-24805] <c>Fixtures/state-2.2.0.json</c> is frozen: never edit or regenerate it. Written on 2026-12-30 by the code of the tag
    /// v2.2.0 itself, checked out and built. Display 1 shows a view with a desktop icon, display 2 one with a clock alone that leaves
    /// new icons off, a third view is on no display, and one icon stands in for an unplugged display's.
    /// </summary>
    private static string Fixture220([CallerFilePath] string here = "")
        => File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "Fixtures", "state-2.2.0.json"));

    [Fact]
    public void S24805_a_display_whose_view_had_no_desktop_icon_starts_with_its_icons_off()
    {
        var parsed = StateDocument.Parse(Fixture220());

        Assert.Equal(["DISPLAY2"], parsed.State!.DisplaysWithoutIcons);
        Assert.Single(parsed.Repairs, r => r.Contains("switched off on 1 display", StringComparison.Ordinal));

        // Written by this version it says so itself: read again, nothing is done a second time, also with every icon switched on.
        parsed.State.DisplaysWithoutIcons.Clear();
        var again = StateDocument.Parse(JsonSerializer.Serialize(parsed.State, StateJson.AppState));
        Assert.Empty(again.State!.DisplaysWithoutIcons);
        Assert.Empty(again.Repairs);
    }

    [Fact]
    public void S24805_with_nothing_known_on_the_desktop_no_display_is_switched_off()
    {
        var file = JsonNode.Parse(Fixture220())!;
        file["desktop"]!["known"] = new JsonArray();

        Assert.Empty(StateDocument.Parse(file.ToJsonString()).State!.DisplaysWithoutIcons);
    }
}
