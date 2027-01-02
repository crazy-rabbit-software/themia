using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Habits;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-24711]..[S-24717] A settings file Themia 1 exported comes in with its views, layouts, widgets, look and local data.
/// <para>
/// <c>Fixtures/themia-1-settings.json</c> is frozen: never edit or regenerate it. It was written on 2026-12-29 by the code of the tag
/// themia-1 itself (its own <c>exportSettings</c>, over its own registry's default settings), for a screen of 2560 x 1440 with a taskbar of 48.
/// What is in it: the two views Themia 1 seeds (<c>default</c>, <c>work</c>); one widget of each of its 52 types as its picker places it
/// (<c>v-all</c>); widgets with every setting that carries over changed (<c>v-chosen</c>); a group, a stack and tabs (<c>v-boxes</c>); a layout
/// in the cells it had before fractions (<c>v-old</c>). All names and paths in it are made up.
/// </para>
/// </summary>
public sealed class ThemiaOneImportTests : IDisposable
{
    private const string Dell = @"\\?\display#del4098#5&1a2b3c&0&uid4353#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";
    private const string Samsung = @"\\?\display#sam1015#5&1a2b3c&0&uid4354#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";

    private readonly string _folder = Directory.CreateTempSubdirectory("themia-one-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static string Fixture([CallerFilePath] string here = "")
        => Path.Combine(Path.GetDirectoryName(here)!, "Fixtures", "themia-1-settings.json");

    private ThemiaOnePlaces Places(string? old = null) => new(Path.Combine(_folder, "pictures"), @"C:\Users\Me\Desktop", @"C:\Users\Me\OneDrive", old);

    private ParseResult Imported(string? old = null)
    {
        var read = SettingsTransfer.ReadFile(Fixture(), Places(old));
        Assert.True(read.State is not null, read.Problem);
        return read;
    }

    private static ParseResult Import(string json, ThemiaOnePlaces? places = null) => SettingsTransfer.Read(json, "test", places);

    /// <summary>A file with one view of <paramref name="widgets"/>.</summary>
    private static string File1(string widgets, string more = "", int version = 3)
        => $$$"""{"version":{{{version}}},"screens":[{"id":"default","name":"Home"}],"globalDesign":{},"layouts":{"widget-layout":{"widgets":[{{{widgets}}}]}} {{{more}}} }""";

    private static ViewState View(ParseResult read, string id) => read.State!.Views.Single(v => v.Id == id);

    private static JsonObject Config(WidgetInstance widget) => JsonNode.Parse(JsonSerializer.Serialize(widget.Config, StateJson.WidgetConfig))!.AsObject();

    private static List<JsonObject> Configs(ParseResult read, string view, string kind)
        => [.. View(read, view).Design.Widgets.Select(Config).Where(c => (string?)c["kind"] == kind)];

    [Fact]
    public void S24711_every_view_of_a_Themia_1_file_comes_over()
    {
        var read = Imported();

        Assert.Equal(["Home", "Work", "Everything", "Mine", "Boxes", "Old"], read.State!.Views.Select(v => v.Name));
        Assert.Equal(["\uE80F", "\uE821", "\uEAB7", null, "\uE707", null], read.State.Views.Select(v => v.Icon));
        Assert.Equal("default", read.State.ActiveViewId);
        Assert.NotNull(read.FromThemiaOne);
    }

    /// <summary>What the importer writes is what this build reads: the gate after it has nothing to drop, to replace or to mend.</summary>
    [Fact]
    public void S24711_the_gate_has_nothing_to_repair_in_what_the_import_makes()
    {
        var said = Imported().Repairs.Where(r => !r.Contains("has no counterpart", StringComparison.Ordinal) && !r.Contains("natural size", StringComparison.Ordinal)
            && !r.Contains("taken over", StringComparison.Ordinal) && !r.Contains("demo view", StringComparison.Ordinal));

        Assert.Empty(said);
    }

    [Fact]
    public void S24711_what_was_imported_is_read_again_as_it_is()
    {
        var once = SettingsTransfer.Serialize(Imported().State!);
        var again = StateDocument.Parse(once);

        Assert.Empty(again.Repairs);
        Assert.Equal(once, SettingsTransfer.Serialize(again.State!));
    }

    [Theory]
    [InlineData("""{"version":4,"screens":[{"id":"default","name":"Home"}],"globalDesign":{},"layouts":{}}""")]
    [InlineData("""{"version":3,"screens":[],"globalDesign":{},"layouts":{}}""")]
    [InlineData("""{"version":3,"screens":[{"name":"no id"}],"globalDesign":{},"layouts":{}}""")]
    [InlineData("""{"version":3,"screens":"x","globalDesign":{},"layouts":{}}""")]
    [InlineData("""{"version":3,"name":"another app"}""")]
    public void S24711_a_file_that_is_no_settings_of_Themia_1_is_refused(string json)
    {
        var read = Import(json);

        Assert.Null(read.State);
        Assert.Equal(ParseRefusal.NotState, read.Refusal);
    }

    [Fact]
    public void S24711_malformed_entries_do_not_cost_the_rest()
    {
        var read = Import("""
            {"version":3,"screens":[5,{"id":"default","name":7},{"id":"default","name":"twice"},{"id":"b","name":"B"}],"globalDesign":[],"monitorScreenMap":4,"todoLocalLists":"x",
             "layouts":{"widget-layout":{"widgets":[null,"x",{"type":3},{"id":"a","type":"clock","x":"left","config":[]},{"id":"b","type":"cpu","x":0.1,"y":0.1,"w":-1,"h":0.2},
               {"id":"b","type":"folder","x":0.1,"y":0.1,"w":0.2,"h":0.2,"config":{"path":5,"detailsColumns":"x","viewMode":[]}},{"id":"g","type":"gpu","config":{"gpuIndexes":["x",1.5,-3]}},
               {"id":"c","type":"countdown","config":{"timers":[{"target":"never"}]}},{"id":"h","type":"habitTracker","config":{"habits":[4,{"id":"x"}],"log":7}}]},"widget-layout-b":9}}
            """);

        Assert.NotNull(read.State);
        Assert.Equal(["default", "b"], read.State!.Views.Select(v => v.Id));
        Assert.Equal(["clock", "countdown", "cpu", "folder", "gpu", "habitTracker"], View(read, "default").Design.Widgets.Select(w => (string)Config(w)["kind"]!).Order());
    }

    [Fact]
    public void S24712_boxes_stand_on_the_very_cells_they_stood_on()
    {
        var read = Imported();
        var chosen = View(read, "v-chosen");

        Assert.Equal((256, 144), (chosen.Design.Grid.Cols, chosen.Design.Grid.Rows));
        var folder = chosen.Design.Widgets.Single(w => w.Id.StartsWith("folder-", StringComparison.Ordinal));
        Assert.Equal((24, 0, 40, 40), Cells(chosen, folder));
        var mixer = chosen.Design.Widgets.Single(w => w.Id.StartsWith("mixer-", StringComparison.Ordinal));
        Assert.Equal((40, 104, 40, 35), Cells(chosen, mixer));
    }

    [Fact]
    public void S24712_a_layout_from_before_fractions_keeps_its_places()
    {
        var old = View(Imported(), "v-old");
        var (cols, rows) = (old.Design.Grid.Cols, old.Design.Grid.Rows);

        var clock = Cells(old, old.Design.Widgets.Single(w => w.Id == "o1"));
        Assert.Equal((0, 0), (clock.X, clock.Y));
        Assert.InRange(clock.W, (cols / 4) - 1, (cols / 4) + 1);
        Assert.InRange(clock.H, (rows / 4) - 3, (rows / 4) + 1);
        var cpu = Cells(old, old.Design.Widgets.Single(w => w.Id == "o2"));
        Assert.Equal(cols, cpu.X + cpu.W);
    }

    [Theory]
    [InlineData(1920, 1080, 48)]
    [InlineData(1536, 864, 48)]
    [InlineData(3440, 1440, 48)]
    [InlineData(1920, 1200, 40)]
    public void S24712_the_screen_is_found_from_the_lines_boxes_stand_on(int width, int height, int taskbar)
    {
        var (cols, rows) = (Math.Round(width / 10.0), Math.Round((height - taskbar) / 10.0));
        var boxes = ((int X, int Y, int W, int H)[])[(1, 1, 31, 23), (37, 5, 19, 41), (61, 29, 43, 17), (7, 53, 29, 13)];
        var widgets = string.Join(',', boxes.Select((b, i) => FormattableString.Invariant($$"""{"id":"w{{i}}","type":"cpu","x":{{b.X / cols:R}},"y":{{b.Y / rows:R}},"w":{{b.W / cols:R}},"h":{{b.H / rows:R}}}""")));

        var view = View(Import(File1(widgets)), "default");

        Assert.Equal((int)cols, view.Design.Grid.Cols);
        Assert.Equal(boxes.Select(b => (b.X, b.W)), view.Design.Widgets.Select(w => Cells(view, w)).Select(c => (c.X, c.W)));
    }

    [Fact]
    public void S24713_every_type_becomes_a_widget_or_is_named_as_missing()
    {
        var read = Imported();
        var all = View(read, "v-all").Design.Widgets;
        var types = JsonNode.Parse(File.ReadAllText(Fixture()))!["layouts"]!["widget-layout-v-all"]!["widgets"]!.AsArray().Select(w => (string)w!["type"]!).ToList();
        string[] gone = ["github", "githubNotifications", "githubReviewRequested", "githubAssignedIssues", "webElement", "claudeUsage", "calculator", "help", "themia", "colorSwatch", "webSearch", "moodTracker", "stack", "tabs", "group"];

        Assert.Equal(52, types.Count);
        Assert.All(types.Except(gone), t => Assert.Contains(all, w => w.Id == $"all-{t}"));
        Assert.All(gone, t => Assert.DoesNotContain(all, w => w.Id == $"all-{t}"));
        Assert.Equal(
            [ThemiaOneMissing.GitHub, ThemiaOneMissing.ClaudeUsage, ThemiaOneMissing.WebElement, ThemiaOneMissing.Calculator, ThemiaOneMissing.ColorSwatch, ThemiaOneMissing.MoodTracker, ThemiaOneMissing.WebSearch],
            read.FromThemiaOne!.Missing);
    }

    /// <summary>One line a kind: what the user had chosen, under the names of today.</summary>
    [Theory]
    [InlineData("clock", """{"style":"analog","timeZoneId":"Asia/Tokyo","offsetMode":"Local","hiddenParts":["seconds"]}""")]
    [InlineData("folder", """{"path":"D:\\Projects","style":"details","showHidden":true,"showExtensions":true,"navigation":"Navigate","clickMode":"Single","columns":["Size","Modified","Git","Cloud"]}""")]
    [InlineData("email", """{"folder":"sentitems","style":"table","accountIds":[],"hiddenDetails":["preview"]}""")]
    [InlineData("calendarWeek", """{"showBirthdays":false,"accountIds":[]}""")]
    [InlineData("rss", """{"feeds":[{"url":"https://news.example/rss"},{"url":"https://blog.example/feed.xml"}],"hiddenParts":["preview","date"]}""")]
    [InlineData("videoStream", """{"url":"http://192.168.1.50:8080/stream","fit":"Cover","rotation":"Quarter","paused":true,"refreshSeconds":10}""")]
    [InlineData("weatherNow", """{"latitude":-33.8688,"longitude":151.2093,"locationName":"Sydney"}""")]
    [InlineData("weatherForecast", """{"latitude":47.3769,"longitude":8.5417,"locationName":"Zurich"}""")]
    [InlineData("habitTracker", """{"period":"Custom","customMinutes":90}""")]
    [InlineData("music", """{"hideWhenIdle":"notPlaying","hiddenParts":["cover"]}""")]
    [InlineData("pomodoro", """{"sound":"Gong","volume":40}""")]
    [InlineData("drive", """{"drive":"C:\\"}""")]
    [InlineData("ping", """{"host":"9.9.9.9","timeSpanSeconds":300}""")]
    [InlineData("sun", """{"latitude":46.95,"longitude":7.45,"place":"Bern"}""")]
    [InlineData("moon", """{"latitude":46.95,"longitude":7.45,"place":"Bern"}""")]
    [InlineData("screenTime", """{"style":"month"}""")]
    [InlineData("mixer", """{"groupByApp":false,"showSystemSounds":true,"onlyActive":true}""")]
    [InlineData("clipboard", """{"capacity":120}""")]
    [InlineData("viewSwitcher", """{"labels":"IconOnly","everyView":false}""")]
    public void S24713_the_settings_of_a_widget_carry_over(string kind, string expected)
    {
        var config = Assert.Single(Configs(Imported(), "v-chosen", kind));

        foreach (var (key, value) in JsonNode.Parse(expected)!.AsObject())
        {
            Assert.Equal(value!.ToJsonString().ToLowerInvariant(), config[key]?.ToJsonString().ToLowerInvariant());
        }
    }

    /// <summary>[S-25144] A clock's label is its name here, unless it only said the city.</summary>
    [Theory]
    [InlineData("Mum", "Mum")]
    [InlineData("Tokyo", null)]
    [InlineData(" ", null)]
    public void S25144_the_label_of_a_clock_is_its_name(string label, string? name)
    {
        var read = Import(File1($$$"""{"id":"a","type":"clock","x":0,"y":0,"w":0.2,"h":0.3,"config":{"timezone":"Asia/Tokyo","customLabel":"{{{label}}}"}}"""));
        Assert.Equal(name, (string?)Assert.Single(Configs(read, "default", "clock"))["name"]);
    }

    /// <summary>[S-24894] The apps of Themia 1 are the apps of this one, in its style and without those that were hidden.</summary>
    [Fact]
    public void S24894_the_apps_widget_keeps_its_style_and_its_hidden_apps()
    {
        var read = Import(File1("""{"id":"a","type":"apps","x":0,"y":0,"w":0.2,"h":0.3,"config":{"viewMode":"compact","hiddenCategories":["Games"],"hiddenApps":["C:\\Start\\Paint.NET.lnk"]}}"""));
        var config = Assert.Single(Configs(read, "default", "apps"));
        Assert.Equal("list", (string)config["style"]!);
        Assert.Equal((@"C:\Start\Paint.NET.lnk", "Paint.NET"), ((string)config["hidden"]![0]!["target"]!, (string)config["hidden"]![0]!["name"]!));
        Assert.Empty(read.FromThemiaOne!.Missing);
    }

    [Fact]
    public void S24713_a_widget_of_several_things_is_one_each_in_its_place()
    {
        var read = Imported();
        var chosen = View(read, "v-chosen");

        Assert.Equal(["Holiday", "Launch"], Configs(read, "v-chosen", "countdown").Select(c => (string)c["label"]!));
        Assert.Equal(["lock", "shutdown"], Configs(read, "v-chosen", "power").Select(c => (string)c["action"]!));
        Assert.Equal([0, 1], Configs(read, "v-chosen", "gpu").Select(c => (int)c["adapter"]!));
        Assert.Equal(["Listed Year AAPL", "Crypto Month bitcoin"], Configs(read, "v-chosen", "stock").Select(c => $"{c["market"]} {c["range"]} {c["symbol"]}"));
        foreach (var kind in (string[])["countdown", "power", "gpu"])
        {
            var pair = chosen.Design.Widgets.Where(w => (string?)Config(w)["kind"] == kind).Select(w => Cells(chosen, w)).ToList();
            Assert.Equal(30 * (kind == "countdown" ? 30 : 24), pair.Sum(c => c.W * c.H));
        }
    }

    [Fact]
    public void S24713_shortcuts_are_icons_under_their_title()
    {
        var read = Imported();
        var chosen = View(read, "v-chosen");
        var icons = Configs(read, "v-chosen", "desktopItem");

        Assert.Equal(["Notepad", "Example", "Recycle Bin", "Morning"], icons.Select(i => (string)i["label"]!));
        Assert.Equal([@"C:\Windows\notepad.exe", "https://example.com", "shell:RecycleBinFolder", ""], icons.Select(i => (string)i["target"]!));
        Assert.All(icons, i => Assert.Equal("Single", (string)i["clickMode"]!));
        Assert.Equal("Split", (string)icons[3]["layout"]!["kind"]!);
        Assert.Equal(("App", "Folder"), ((string)icons[3]["layout"]!["a"]!["assignment"]!["source"]!, (string)icons[3]["layout"]!["b"]!["assignment"]!["source"]!));
        Assert.Contains(Configs(read, "v-chosen", "header"), h => (string)h["text"]! == "Tools");

        var boxes = chosen.Design.Widgets.Where(w => (string?)Config(w)["kind"] == "desktopItem").Select(w => Cells(chosen, w)).ToList();
        Assert.Equal(4, boxes.Distinct().Count());
        Assert.Equal((64, 63), (boxes[0].X, boxes[0].Y));
    }

    [Fact]
    public void S24713_what_a_group_a_stack_or_tabs_held_stands_on_its_own()
    {
        var read = Imported();
        var view = View(read, "v-boxes");

        Assert.Equal(["Office"], Configs(read, "v-boxes", "header").Select(h => (string)h["text"]!));
        var at = view.Design.Widgets.ToDictionary(w => (string)Config(w)["kind"]!, w => Cells(view, w));
        Assert.Equal((1, 5, 38, 25), at["clock"]);
        Assert.Equal((80, 0, 40, 40), at["cpu"]);
        Assert.Equal((80, 40, 40, 40), at["memory"]);
        Assert.Equal((120, 0, 40, 40), at["network"]);
        Assert.Equal((160, 0, 40, 40), at["volume"]);
    }

    [Fact]
    public void S24713_a_title_and_a_hidden_title_bar_and_no_card_stay()
    {
        var read = Imported();

        Assert.Equal("Projects", (string)Configs(read, "v-chosen", "folder").Single()["head"]!["title"]!);
        Assert.Equal("Hidden", (string)Configs(read, "v-chosen", "calendarWeek").Single()["head"]!["place"]!);
        Assert.Contains(View(read, "v-chosen").Design.Widgets, w => (string?)Config(w)["kind"] == "gallery" && w.Background?.Kind == FillKind.Transparent);
    }

    [Fact]
    public void S24713_a_folder_without_a_path_shows_the_desktop_as_it_did()
        => Assert.Equal(@"C:\Users\Me\Desktop", (string)Configs(Imported(), "default", "folder").Single()["path"]!);

    [Fact]
    public void S24714_task_lists_come_with_their_tasks()
    {
        var read = Imported();
        var lists = read.FromThemiaOne!.TaskLists;

        Assert.Equal(["Shopping", "Old list"], lists.Select(l => l.Name));
        Assert.Equal([("Milk", false), ("Bread", true)], lists[0].Tasks.Select(t => (t.Title, t.Done)));
        Assert.Equal(["Old task"], lists[1].Tasks.Select(t => t.Title));
        Assert.Equal(lists.Select(l => l.Id), Configs(read, "v-chosen", "tasks").Select(c => (string)c["localListIds"]![0]!));
    }

    [Fact]
    public void S24714_habits_in_a_widget_come_with_their_ticks()
    {
        var read = Imported();
        var list = read.FromThemiaOne!.HabitLists.Single(l => l.Habits.Count == 2);

        Assert.Equal(["Read", "Walk"], list.Habits.Select(h => h.Name));
        Assert.Equal(["2026-11-30", "2026-12-01"], list.Habits[0].Log);
        Assert.Equal(list.Id, (string)Configs(read, "v-chosen", "habitTracker").Single()["listId"]!);
        Assert.False(read.FromThemiaOne.HabitsLost);
        Assert.True(Import(File1("""{"id":"h","type":"habitTracker","config":{"localListId":"habit-list-1"}}""")).FromThemiaOne!.HabitsLost);
    }

    [Fact]
    public void S24714_notes_come_from_the_widget_and_from_Themia_1_s_own_folder()
    {
        var old = Path.Combine(_folder, "old");
        Directory.CreateDirectory(Path.Combine(old, "notes"));
        File.WriteAllText(Path.Combine(old, "notes", "index.json"), """
            {"schema_version":1,"notes":[{"id":"0a1b2c3d-4e5f-4061-8293-a4b5c6d7e8f9","title":"Plans","updated_at":5},{"id":"..\\..\\secret","title":"No","updated_at":5},
              {"id":"11111111-2222-4333-8444-555555555555","title":"No file","updated_at":5}]}
            """);
        File.WriteAllText(Path.Combine(old, "notes", "0a1b2c3d-4e5f-4061-8293-a4b5c6d7e8f9.md"), "# Plans\n\ngo");

        var read = Imported(old);
        var notes = read.FromThemiaOne!.Notes;

        Assert.Contains(notes, n => n is { Id: "0a1b2c3d4e5f40618293a4b5c6d7e8f9", Title: "Plans", Content: "# Plans\n\ngo" });
        Assert.Contains(notes, n => n.Title == "Ideas" && n.Content.StartsWith("## Written inside the widget", StringComparison.Ordinal));
        Assert.DoesNotContain(notes, n => n.Title is "No" or "No file");
        Assert.All(Configs(read, "v-chosen", "notes"), c => Assert.Contains(notes, n => n.Id == (string)c["noteId"]!));
        Assert.False(read.FromThemiaOne.NotesLost);
    }

    [Fact]
    public void S24714_a_note_whose_text_is_nowhere_is_said_and_not_named()
    {
        var read = Imported();

        Assert.True(read.FromThemiaOne!.NotesLost);
        Assert.Single(Configs(read, "v-chosen", "notes"), c => c["noteId"] is null);
    }

    [Fact]
    public void S24714_a_drawing_becomes_a_picture_in_its_place()
    {
        var read = Imported();
        var picture = Assert.Single(read.FromThemiaOne!.Pictures);

        Assert.Equal([0x89, (byte)'P', (byte)'N', (byte)'G'], picture.Content[..4]);
        Assert.StartsWith(Path.Combine(_folder, "pictures"), picture.Path, StringComparison.Ordinal);
        Assert.Contains(Configs(read, "v-chosen", "gallery"), g => (string)g["source"]! == "File" && (string)g["filePath"]! == picture.Path);
        Assert.False(Directory.Exists(Path.Combine(_folder, "pictures")), "reading a file writes nothing");
    }

    [Fact]
    public void S24714_a_picture_is_written_once()
    {
        var picture = Imported().FromThemiaOne!.Pictures.Single();

        picture.Save();
        picture.Save();

        Assert.Equal(picture.Content, File.ReadAllBytes(picture.Path));
        Assert.Single(Directory.GetFiles(Path.Combine(_folder, "pictures")));
    }

    [Fact]
    public void S24714_lists_there_are_stay_and_the_same_file_twice_adds_nothing_twice()
    {
        IReadOnlyList<LocalTaskList> have = [new("list-shop", "Mine", []), new("x", "Old list", [])];
        var file = Imported().FromThemiaOne!;

        var once = LocalTaskLists.Taken(have, file.TaskLists);
        Assert.Equal(["Mine", "Old list", "Old list 2"], once.Select(l => l.Name));
        Assert.Same(once, LocalTaskLists.Taken(once, file.TaskLists));

        var habits = HabitLists.Taken([], file.HabitLists);
        Assert.Equal(file.HabitLists.Count, habits.Select(h => h.Name).Distinct().Count());
        Assert.Same(habits, HabitLists.Taken(habits, file.HabitLists));
    }

    [Fact]
    public void S24714_the_screen_time_of_Themia_1_is_read()
    {
        File.WriteAllText(Path.Combine(_folder, "usage_stats.json"), """{"schema_version":1,"days":{"2026-12-01":{"code":120}},"names":{"code":"Code"},"paths":{},"switches":{"2026-12-01":4}}""");

        var history = Imported(_folder).FromThemiaOne!.ScreenTime;

        Assert.Equal(120, history!.Days["2026-12-01"]["code"]);
        Assert.Equal("Code", history.Names["code"]);
    }

    [Fact]
    public void S24714_older_days_are_taken_once_and_days_there_are_stay()
    {
        var (now, old) = (new ScreenTimeTracker(), new ScreenTimeTracker());
        now.Add("2026-12-02", "code", 10);
        old.Add("2026-12-01", "code", 120);
        old.Add("2026-12-02", "code", 500);

        now.TakeOlder(old);
        now.TakeOlder(old);

        Assert.Equal((120, 10), (now.Days["2026-12-01"]["code"], now.Days["2026-12-02"]["code"]));
        Assert.True(now.Dirty);
    }

    [Fact]
    public void S24715_the_look_comes_over()
    {
        var design = Imported().State!.Design;

        Assert.Equal((AppTheme.Dark, "Georgia", 1.1, 16.0, false), (design.Theme, design.FontFamily, design.FontScale, design.CornerRadiusPx, design.BlurBehind));
        Assert.Equal((FillKind.Colour, "#102030", 0.7), (design.Background.Kind, design.Background.Colours.Dark, design.Background.Opacity));
        Assert.Equal("#FF8800", design.AccentColours.Dark);
        Assert.Equal((WidgetBorderStyle.Dashed, 2.0, "#334455", 0.5), (design.BorderStyle, design.BorderWidthPx, design.BorderColours.Dark, design.BorderOpacity));
        Assert.Equal((IntroAnimation.Hyperspace, 900.0, IntroAnimation.Sides, 300.0, IntroAnimation.None), (design.IntroAnimation, design.IntroAnimationMs, design.TransitionAnimation, design.TransitionAnimationMs, design.UnlockAnimation));
    }

    [Fact]
    public void S24715_what_nobody_changed_in_Themia_1_keeps_the_look_of_today()
    {
        var plain = Import(File1("", ""","globalDesign":{"theme":"light","widgetBgColor":"","widgetBgOpacity":0.9,"cornerRadius":8,"widgetBorderWidth":0,"fontFamily":"system"}""").Replace("\"globalDesign\":{},", string.Empty, StringComparison.Ordinal)).State!.Design;
        var fresh = new DesignState();

        Assert.Equal(AppTheme.Light, plain.Theme);
        Assert.Equal((fresh.Background.Kind, fresh.CornerRadiusPx, fresh.BorderWidthPx, fresh.FontFamily), (plain.Background.Kind, plain.CornerRadiusPx, plain.BorderWidthPx, plain.FontFamily));
    }

    [Fact]
    public void S24715_a_version_2_file_has_its_first_view_s_look()
    {
        var design = Import(File1("", ""","screenDesigns":{"default":{"primaryColor":"#112233","cornerRadius":20}}""", version: 2)).State!.Design;

        Assert.Equal(("#112233", 20.0), (design.AccentColours.Dark, design.CornerRadiusPx));
    }

    [Fact]
    public void S24715_language_and_region_are_the_app_s_now()
    {
        var preferences = Imported().State!.Preferences;

        Assert.Equal(AppLanguage.German, preferences.Language);
        Assert.Equal((ClockHours.TwentyFour, FirstWeekday.Monday, TemperatureScale.Fahrenheit), (preferences.Region.Clock, preferences.Region.WeekStart, preferences.Region.Temperature));
    }

    [Fact]
    public void S24716_displays_keep_their_view_their_bar_and_their_size()
    {
        var state = Imported().State!;

        Assert.Equal([(Dell, "v-chosen"), (Samsung, "work")], state.MonitorViews.OrderBy(m => m.Key, StringComparer.Ordinal).Select(m => (m.Key, m.Value)));
        Assert.Equal(["default", "v-chosen"], state.ViewBars[Dell].VisibleViews);
        Assert.Equal((1.25, 1.25), (state.MonitorScales[Dell], state.MonitorScales[Samsung]));
        Assert.Equal("work", state.DefaultViewForNewDisplays);
    }

    [Fact]
    public void S24713_a_place_too_small_to_share_out_is_none()
    {
        Assert.All(ThemiaOneWidgets.Split(new CellBox(0, 0, 8, 6), 6), b => Assert.Null(b));
        Assert.Equal([new CellBox(3, 4, 5, 6)], ThemiaOneWidgets.Split(new CellBox(3, 4, 5, 6), 1));
        Assert.Empty(ThemiaOneWidgets.Split(new CellBox(0, 0, 40, 40), 0));
    }

    private static (int X, int Y, int W, int H) Cells(ViewState view, WidgetInstance widget)
    {
        var box = Themia.Core.Geometry.GridBoxes.Cells(widget.Rect, view.Design.Grid).Box;
        return (box.X, box.Y, box.W, box.H);
    }
}
