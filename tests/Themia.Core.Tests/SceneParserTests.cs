using Themia.Core.Model;
using Themia.Core.Scenes;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-1075] The store scenes file: read whole or refused at the first problem, by its JSON path.</summary>
public sealed class SceneParserTests
{
    private const string Day = """
        {
          "screen": { "width": 1920, "height": 1080 },
          "scenes": [
            {
              "name": "day",
              "theme": "light",
              "design": "preset=LiquidGlass,radius=8",
              "wallpaper": "wallpapers/dusk.jpg",
              "widgets": [
                { "kind": "clock", "at": [40, 40, 480, 240], "state": "sample", "style": "flip",
                  "background": "transparent", "items": "#2A3248@60%", "itemText": "#ffffff",
                  "scale": 1.5, "align": "center", "bare": true,
                  "config": { "showDate": false }, "selected": true },
                { "kind": "weatherNow", "at": [520, 40, 300, 200] }
              ],
              "edit": { "open": "appearance" }
            },
            { "name": "day-paper", "like": "day", "design": "preset=Paper" }
          ]
        }
        """;

    private static SceneFile Parsed(string json)
    {
        var file = SceneParser.Parse(json, out var refusal);
        Assert.True(file is not null, refusal?.ToString());
        return file!;
    }

    private static SceneRefusal Refused(string json)
    {
        var file = SceneParser.Parse(json, out var refusal);
        Assert.Null(file);
        Assert.NotNull(refusal);
        return refusal!;
    }

    /// <summary>One scene of <paramref name="widget"/>, in edit mode when <paramref name="edit"/>.</summary>
    private static string One(string widget, bool edit = false)
        => $$"""{ "scenes": [ { "name": "a", "widgets": [ {{widget}} ]{{(edit ? ", \"edit\": {}" : string.Empty)}} } ] }""";

    [Fact]
    public void S1075_reads_every_property_of_a_scene_and_its_widgets()
    {
        var file = Parsed(Day);

        Assert.Equal(new SceneScreen(1920, 1080), file.Screen);
        var day = file.Find("day")!;
        Assert.Equal(AppTheme.Light, day.Theme);
        Assert.Equal("preset=LiquidGlass,radius=8", day.Design);
        Assert.Equal("wallpapers/dusk.jpg", day.Wallpaper);
        Assert.Equal(new SceneEdit(Bar: true, Open: "appearance", Add: false), day.Edit);

        var clock = day.Widgets[0];
        Assert.Equal(new WidgetId("clock"), clock.Kind);
        Assert.Equal(new SceneRect(40, 40, 480, 240), clock.At);
        Assert.Equal("sample", clock.State);
        Assert.Equal("flip", clock.Style);
        Assert.Equal(FillKind.Transparent, clock.Background!.Kind);
        Assert.Equal("#2A3248", clock.Items!.Colour);
        Assert.Equal(0.6, clock.Items.Opacity, 3);
        Assert.Equal("#FFFFFF", clock.ItemText);
        Assert.Equal(1.5, clock.Scale);
        Assert.Equal(ContentAlign.Center, clock.Align);
        Assert.True(clock.Bare);
        Assert.True(clock.Selected);
        Assert.Contains("showDate", clock.Config, StringComparison.Ordinal);
        Assert.Equal("$.scenes[0].widgets[0]", clock.Path);

        var weather = day.Widgets[1];
        Assert.Null(weather.State);
        Assert.False(weather.Bare);
        Assert.False(weather.Selected);
    }

    [Fact]
    public void S1075_a_scene_without_a_screen_theme_or_design_is_full_hd_dark_and_default()
    {
        var file = Parsed(One("""{ "kind": "clock", "at": [0, 0, 1920, 1080] }"""));

        Assert.Equal(SceneScreen.Default, file.Screen);
        var scene = file.Scenes[0];
        Assert.Equal(AppTheme.Dark, scene.Theme);
        Assert.Equal(string.Empty, scene.Design);
        Assert.Null(scene.Wallpaper);
        Assert.Null(scene.Edit);
    }

    [Fact]
    public void S1075_a_like_scene_starts_from_the_other_and_replaces_what_it_sets()
    {
        var file = Parsed(Day);
        var day = file.Find("day")!;
        var paper = file.Find("day-paper")!;

        Assert.Equal("preset=Paper", paper.Design);
        Assert.Equal(day.Theme, paper.Theme);
        Assert.Equal(day.Wallpaper, paper.Wallpaper);
        Assert.Same(day.Widgets, paper.Widgets);
        Assert.Equal(day.Edit, paper.Edit);
    }

    [Fact]
    public void S1075_a_like_scene_may_follow_one_written_after_it_and_a_chain()
    {
        var file = Parsed("""
            { "scenes": [
              { "name": "c", "like": "b", "theme": "light" },
              { "name": "b", "like": "a", "design": "radius=2" },
              { "name": "a", "widgets": [], "wallpaper": "w.png" }
            ] }
            """);

        var c = file.Find("c")!;
        Assert.Equal(AppTheme.Light, c.Theme);
        Assert.Equal("radius=2", c.Design);
        Assert.Equal("w.png", c.Wallpaper);
        Assert.Equal(["c", "b", "a"], file.Scenes.Select(s => s.Name));
    }

    [Fact]
    public void S1075_a_like_scene_drops_the_wallpaper_or_edit_it_would_take_with_null()
    {
        var file = Parsed("""
            { "scenes": [
              { "name": "a", "widgets": [], "wallpaper": "w.png", "edit": { "add": true } },
              { "name": "b", "like": "a", "wallpaper": null, "edit": null }
            ] }
            """);

        Assert.Null(file.Find("b")!.Wallpaper);
        Assert.Null(file.Find("b")!.Edit);
    }

    [Fact]
    public void S1075_like_in_a_circle_or_to_no_scene_is_refused()
    {
        var circle = Refused("""
            { "scenes": [ { "name": "a", "like": "b" }, { "name": "b", "like": "a" } ] }
            """);
        Assert.Equal("$.scenes[0].like", circle.Path);
        Assert.Contains("a > b > a", circle.Problem, StringComparison.Ordinal);
        Assert.Contains("circle", circle.Problem, StringComparison.Ordinal);

        var self = Refused("""{ "scenes": [ { "name": "a", "like": "a" } ] }""");
        Assert.Contains("circle", self.Problem, StringComparison.Ordinal);

        var missing = Refused("""{ "scenes": [ { "name": "a", "like": "nope" } ] }""");
        Assert.Equal("$.scenes[0].like", missing.Path);
        Assert.Contains("nope", missing.Problem, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{ "scenes": [ { "name": "a", "widgets": [] } ], "screens": {} }""", "$.screens")]
    [InlineData("""{ "scenes": [ { "name": "a", "widgets": [], "wallpapr": "x.png" } ] }""", "$.scenes[0].wallpapr")]
    [InlineData("""{ "scenes": [ { "name": "a", "widgets": [ { "kind": "clock", "at": [0, 0, 10, 10], "stlye": "flip" } ] } ] }""", "$.scenes[0].widgets[0].stlye")]
    [InlineData("""{ "scenes": [ { "name": "a", "widgets": [], "edit": { "opne": "x" } } ] }""", "$.scenes[0].edit.opne")]
    [InlineData("""{ "screen": { "width": 800, "heigth": 600 }, "scenes": [ { "name": "a", "widgets": [] } ] }""", "$.screen.heigth")]
    public void S1075_an_unknown_property_is_refused_not_ignored(string json, string path)
    {
        var refusal = Refused(json);

        Assert.Equal(path, refusal.Path);
        Assert.Contains("unknown property", refusal.Problem, StringComparison.Ordinal);
    }

    [Fact]
    public void S1075_a_property_written_twice_is_refused()
    {
        var refusal = Refused("""{ "scenes": [ { "name": "a", "name": "b", "widgets": [] } ] }""");

        Assert.Equal("$.scenes[0].name", refusal.Path);
        Assert.Contains("twice", refusal.Problem, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Day")]
    [InlineData("day one")]
    [InlineData("day_one")]
    [InlineData("")]
    public void S1075_a_name_is_lower_case_letters_digits_and_dashes(string name)
    {
        var refusal = Refused($$"""{ "scenes": [ { "name": "{{name}}", "widgets": [] } ] }""");

        Assert.Equal("$.scenes[0].name", refusal.Path);
    }

    [Fact]
    public void S1079_a_widget_is_named_by_its_id_or_its_kind()
    {
        var scene = Parsed("""{ "scenes": [ { "name": "a", "widgets": [ { "kind": "clock", "at": [0, 0, 100, 100] }, { "id": "second-clock", "kind": "clock", "at": [100, 0, 100, 100] } ] } ] }""").Scenes[0];

        Assert.Equal(["clock", "second-clock"], scene.Widgets.Select(w => w.Id));
    }

    [Fact]
    public void S1079_two_widgets_of_one_name_are_refused()
    {
        var refusal = Refused("""{ "scenes": [ { "name": "a", "widgets": [ { "kind": "clock", "at": [0, 0, 100, 100] }, { "kind": "clock", "at": [100, 0, 100, 100] } ] } ] }""");

        Assert.Equal("$.scenes[0].widgets[1]", refusal.Path);
    }

    [Theory]
    [InlineData("")]
    [InlineData("two words")]
    [InlineData("dot.ted")]
    public void S1079_an_id_is_letters_digits_and_dashes(string id)
    {
        var refusal = Refused($$"""{ "scenes": [ { "name": "a", "widgets": [ { "id": "{{id}}", "kind": "clock", "at": [0, 0, 100, 100] } ] } ] }""");

        Assert.Equal("$.scenes[0].widgets[0].id", refusal.Path);
    }

    [Fact]
    public void S1080_a_scene_has_its_displays_content_scale_and_a_like_scene_takes_it()
    {
        var file = Parsed("""{ "scenes": [ { "name": "a", "scale": 1.25, "widgets": [] }, { "name": "b", "like": "a" }, { "name": "c", "widgets": [] } ] }""");

        Assert.Equal([1.25, 1.25, 1.0], file.Scenes.Select(s => s.Scale));
    }

    [Fact]
    public void S1080_a_scale_out_of_range_is_refused()
    {
        var refusal = Refused("""{ "scenes": [ { "name": "a", "scale": 9, "widgets": [] } ] }""");

        Assert.Equal("$.scenes[0].scale", refusal.Path);
    }

    [Fact]
    public void S2200_a_scene_has_a_taskbar_only_when_it_says_so_and_a_like_scene_takes_it()
    {
        var file = Parsed("""
            { "scenes": [
              { "name": "a", "taskbar": true, "widgets": [] },
              { "name": "b", "like": "a" },
              { "name": "c", "like": "a", "taskbar": false },
              { "name": "d", "widgets": [] }
            ] }
            """);

        Assert.Equal([true, true, false, false], file.Scenes.Select(s => s.Taskbar));
        Assert.Equal([48.0, 48.0, 0.0, 0.0], file.Scenes.Select(s => s.TaskbarHeight));
    }

    [Fact]
    public void S2200_a_taskbar_is_true_or_false()
    {
        var refusal = Refused("""{ "scenes": [ { "name": "a", "taskbar": "yes", "widgets": [] } ] }""");

        Assert.Equal("$.scenes[0].taskbar", refusal.Path);
    }

    [Theory]
    [InlineData(1.0, "[0, 1000, 10, 32]", true)]
    [InlineData(1.0, "[0, 1000, 10, 33]", false)]
    [InlineData(1.25, "[0, 980, 10, 40]", true)]
    [InlineData(1.25, "[0, 980, 10, 41]", false)]
    [InlineData(2.0, "[0, 900, 10, 84]", true)]
    [InlineData(2.0, "[0, 900, 10, 85]", false)]
    public void S2202_with_a_taskbar_a_widget_stays_above_it_at_the_scenes_scale(double scale, string at, bool fits)
    {
        var json = $$"""{ "scenes": [ { "name": "a", "scale": {{scale.ToString(System.Globalization.CultureInfo.InvariantCulture)}}, "taskbar": true, "widgets": [ { "kind": "clock", "at": {{at}} } ] } ] }""";

        if (fits)
        {
            Assert.True(Parsed(json).Scenes[0].Taskbar);
            return;
        }

        var refusal = Refused(json);
        Assert.Equal("$.scenes[0].widgets[0].at", refusal.Path);
        Assert.Contains($"above y = {(1080 - (48 * scale)).ToString(System.Globalization.CultureInfo.InvariantCulture)}", refusal.Problem, StringComparison.Ordinal);
    }

    [Fact]
    public void S2202_without_a_taskbar_a_widget_may_reach_the_bottom_and_a_like_scene_that_adds_one_is_checked()
    {
        var refusal = Refused("""
            { "scenes": [
              { "name": "a", "widgets": [ { "kind": "clock", "at": [0, 880, 400, 200] } ] },
              { "name": "b", "like": "a", "taskbar": true }
            ] }
            """);

        Assert.Equal("$.scenes[0].widgets[0].at", refusal.Path);
        Assert.Contains("taskbar", refusal.Problem, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("sample:warm-mountains", "warm-mountains", null)]
    [InlineData("sample:night-trees", "night-trees", null)]
    [InlineData("walls/dusk.jpg", null, "walls/dusk.jpg")]
    [InlineData("samples/a.png", null, "samples/a.png")]
    public void S2210_a_wallpaper_is_a_file_or_a_sample_picture_by_name(string wallpaper, string? sample, string? file)
    {
        var scene = Parsed($$"""{ "scenes": [ { "name": "a", "wallpaper": "{{wallpaper}}", "widgets": [] } ] }""").Scenes[0];

        Assert.Equal(wallpaper, scene.Wallpaper);
        Assert.Equal(sample, scene.SampleWallpaper);
        Assert.Equal(file, scene.WallpaperFile);
    }

    [Theory]
    [InlineData("sample:")]
    [InlineData("sample:Warm mountains")]
    [InlineData("sample:warm_mountains")]
    [InlineData("sample:../mountains.png")]
    public void S2210_a_sample_wallpaper_is_refused_when_its_name_is_not_in_form(string wallpaper)
    {
        var refusal = Refused($$"""{ "scenes": [ { "name": "a", "wallpaper": "{{wallpaper}}", "widgets": [] } ] }""");

        Assert.Equal("$.scenes[0].wallpaper", refusal.Path);
    }

    [Fact]
    public void S1075_names_are_unique()
    {
        var refusal = Refused("""{ "scenes": [ { "name": "a", "widgets": [] }, { "name": "a", "widgets": [] } ] }""");

        Assert.Equal("$.scenes[1].name", refusal.Path);
    }

    [Theory]
    [InlineData("[0, 0, 10]", "$.scenes[0].widgets[0].at")]
    [InlineData("[0, 0, 10, \"10\"]", "$.scenes[0].widgets[0].at[3]")]
    [InlineData("[0, 0, 0, 10]", "$.scenes[0].widgets[0].at")]
    [InlineData("[-1, 0, 10, 10]", "$.scenes[0].widgets[0].at")]
    [InlineData("[1900, 0, 21, 10]", "$.scenes[0].widgets[0].at")]
    [InlineData("[0, 1000, 10, 81]", "$.scenes[0].widgets[0].at")]
    [InlineData("[0, 0, 1e999, 10]", "$.scenes[0].widgets[0].at[2]")]
    public void S1075_a_rectangle_is_four_finite_numbers_inside_the_display(string at, string path)
    {
        var refusal = Refused(One($$"""{ "kind": "clock", "at": {{at}} }"""));

        Assert.Equal(path, refusal.Path);
    }

    [Fact]
    public void S1075_a_rectangle_may_touch_the_display_edges()
    {
        var file = Parsed(One("""{ "kind": "clock", "at": [1520, 880, 400, 200] }"""));

        Assert.Equal(new SceneRect(1520, 880, 400, 200), file.Scenes[0].Widgets[0].At);
    }

    [Theory]
    [InlineData("""{ "screen": { "width": 100 }, "scenes": [ { "name": "a", "widgets": [] } ] }""", "$.screen.width")]
    [InlineData("""{ "screen": { "height": 1080.5 }, "scenes": [ { "name": "a", "widgets": [] } ] }""", "$.screen.height")]
    [InlineData("""{ "screen": { "width": 99999 }, "scenes": [ { "name": "a", "widgets": [] } ] }""", "$.screen.width")]
    [InlineData("""{ "screen": [1920, 1080], "scenes": [ { "name": "a", "widgets": [] } ] }""", "$.screen")]
    public void S1075_the_display_is_a_whole_sane_size(string json, string path)
    {
        Assert.Equal(path, Refused(json).Path);
    }

    [Theory]
    [InlineData("\"align\": \"justify\"", "$.scenes[0].widgets[0].align")]
    [InlineData("\"background\": \"blue\"", "$.scenes[0].widgets[0].background")]
    [InlineData("\"items\": \"#12345\"", "$.scenes[0].widgets[0].items")]
    [InlineData("\"itemText\": \"white\"", "$.scenes[0].widgets[0].itemText")]
    [InlineData("\"scale\": 3", "$.scenes[0].widgets[0].scale")]
    [InlineData("\"scale\": \"1.5\"", "$.scenes[0].widgets[0].scale")]
    [InlineData("\"bare\": \"yes\"", "$.scenes[0].widgets[0].bare")]
    [InlineData("\"config\": \"showDate=false\"", "$.scenes[0].widgets[0].config")]
    [InlineData("\"state\": \"\"", "$.scenes[0].widgets[0].state")]
    [InlineData("\"label\": 4", "$.scenes[0].widgets[0].label")]
    public void S1075_a_bad_widget_value_is_refused_by_its_path(string property, string path)
    {
        var json = One($$"""{ "kind": "clock", "at": [0, 0, 10, 10], {{property}} }""");

        Assert.Equal(path, Refused(json).Path);
    }

    [Theory]
    [InlineData("\"theme\": \"system\"", "$.scenes[0].theme")]
    [InlineData("\"design\": \"preset=Neon\"", "$.scenes[0].design")]
    [InlineData("\"design\": \"radius=round\"", "$.scenes[0].design")]
    [InlineData("\"design\": \"accent=red\"", "$.scenes[0].design")]
    [InlineData("\"wallpaper\": \"C:\\\\walls\\\\a.jpg\"", "$.scenes[0].wallpaper")]
    [InlineData("\"edit\": { \"bar\": 1 }", "$.scenes[0].edit.bar")]
    [InlineData("\"edit\": { \"open\": \"\" }", "$.scenes[0].edit.open")]
    public void S1075_a_bad_scene_value_is_refused_by_its_path(string property, string path)
    {
        var refusal = Refused($$"""{ "scenes": [ { "name": "a", "widgets": [], {{property}} } ] }""");

        Assert.Equal(path, refusal.Path);
    }

    [Fact]
    public void S1075_a_kind_is_a_widget_id_in_form_and_a_widget_needs_one()
    {
        Assert.Equal("$.scenes[0].widgets[0].kind", Refused(One("""{ "kind": "Clock Face", "at": [0, 0, 10, 10] }""")).Path);
        Assert.Equal("$.scenes[0].widgets[0]", Refused(One("""{ "at": [0, 0, 10, 10] }""")).Path);
        Assert.Equal("$.scenes[0].widgets[0]", Refused(One("""{ "kind": "clock" }""")).Path);
    }

    [Fact]
    public void S1075_a_scene_with_neither_widgets_nor_like_is_refused()
    {
        Assert.Equal("$.scenes[0]", Refused("""{ "scenes": [ { "name": "a" } ] }""").Path);
        Assert.Equal("$.scenes", Refused("""{ "scenes": [] }""").Path);
        Assert.Equal("$", Refused("""{ }""").Path);
    }

    [Fact]
    public void S1075_a_selection_needs_edit_mode_and_an_open_submenu_a_selection()
    {
        var selected = Refused(One("""{ "kind": "clock", "at": [0, 0, 10, 10], "selected": true }"""));
        Assert.Equal("$.scenes[0]", selected.Path);
        Assert.Contains("$.scenes[0].widgets[0]", selected.Problem, StringComparison.Ordinal);

        var open = Refused("""{ "scenes": [ { "name": "a", "widgets": [ { "kind": "clock", "at": [0, 0, 10, 10] } ], "edit": { "open": "appearance" } } ] }""");
        Assert.Equal("$.scenes[0]", open.Path);

        Assert.True(Parsed(One("""{ "kind": "clock", "at": [0, 0, 10, 10], "selected": true }""", edit: true)).Scenes[0].Widgets[0].Selected);
    }

    [Fact]
    public void S1075_a_like_scene_that_drops_edit_from_a_selection_is_refused()
    {
        var refusal = Refused("""
            { "scenes": [
              { "name": "a", "widgets": [ { "kind": "clock", "at": [0, 0, 10, 10], "selected": true } ], "edit": {} },
              { "name": "b", "like": "a", "edit": null }
            ] }
            """);

        Assert.Equal("$.scenes[1]", refusal.Path);
    }

    [Fact]
    public void S1075_text_that_is_not_json_is_refused_at_the_root()
    {
        var refusal = Refused("{ \"scenes\": [ ");

        Assert.Equal("$", refusal.Path);
        Assert.Contains("not JSON", refusal.Problem, StringComparison.Ordinal);
    }

    [Fact]
    public void S1075_edit_defaults_to_the_bar_alone()
    {
        var scene = Parsed(One("""{ "kind": "clock", "at": [0, 0, 10, 10] }""", edit: true)).Scenes[0];

        Assert.Equal(new SceneEdit(Bar: true, Open: null, Add: false), scene.Edit);
    }

    [Fact]
    public void S6480_design_text_applies_in_order_and_names_what_it_could_not_read()
    {
        var design = new DesignState();

        var refused = DesignText.Apply(design, "preset=Paper,radius=3,gap=12,accent=#00aaff,itemText=,border=wavy,shade=1,accent=blue");

        Assert.Equal(3, design.CornerRadiusPx);
        Assert.Equal("#00AAFF", design.PrimaryColor);
        Assert.Equal(string.Empty, design.ItemTextColor);
        Assert.Equal(["gap=12", "border=wavy", "shade=1", "accent=blue"], refused);
    }

    [Fact]
    public void S6480_design_text_switches_the_blur_behind_widgets()
    {
        var design = new DesignState();

        var refused = DesignText.Apply(design, "blur=off,blur=maybe");

        Assert.False(design.BlurBehind);
        Assert.Equal(["blur=maybe"], refused);
        Assert.Empty(DesignText.Apply(design, "blur=on"));
        Assert.True(design.BlurBehind);
    }

    [Fact]
    public void S6480_design_text_reads_fills_with_their_own_opacity()
    {
        Assert.Equal(FillKind.Transparent, DesignText.Fill("none")!.Kind);
        Assert.Equal(FillKind.Default, DesignText.Fill("DEFAULT")!.Kind);
        Assert.Equal(0.25, DesignText.Fill("#102030@25%")!.Opacity, 3);
        Assert.Equal(0.5, DesignText.Fill("#102030", 0.5)!.Opacity, 3);
        Assert.Null(DesignText.Fill("#1020"));
        Assert.Null(DesignText.Fill(null));
    }

    [Fact]
    public void S11860_a_ready_made_group_stands_for_its_widgets_where_the_recipe_puts_them()
    {
        var recipe = ReadyMadeGroups.All[0];
        var scene = Parsed(One($$"""{ "readyMade": "{{recipe.Id}}", "at": [100, 200] }""")).Find("a")!;

        Assert.Equal(recipe.Widgets.Count, scene.Widgets.Count);
        for (var i = 0; i < recipe.Widgets.Count; i++)
        {
            var part = recipe.Widgets[i];
            var widget = scene.Widgets[i];
            Assert.Equal(part.Kind, widget.Kind.Value);
            Assert.Equal(new SceneRect(100 + part.Box.X, 200 + part.Box.Y, part.Box.Width, part.Box.Height), widget.At);
            Assert.Equal(part.Fragment, widget.Config);
            Assert.StartsWith(recipe.Id + "-" + part.Kind, widget.Id, StringComparison.Ordinal);
        }

        // [S-2475] Loose widgets, every one named once, none selected unless the entry says so.
        Assert.Equal(scene.Widgets.Count, scene.Widgets.Select(w => w.Id).Distinct().Count());
        Assert.All(scene.Widgets, w => Assert.False(w.Selected));
    }

    [Fact]
    public void S11860_a_ready_made_group_takes_its_own_id_selection_and_states()
    {
        var recipe = ReadyMadeGroups.All[0];
        var kind = recipe.Widgets[0].Kind;
        var file = $$"""{ "scenes": [ { "name": "a", "edit": {}, "widgets": [ { "readyMade": "{{recipe.Id}}", "at": [0, 0], "id": "left", "selected": true, "states": { "{{kind}}": "sample" } } ] } ] }""";
        var scene = Parsed(file).Find("a")!;

        Assert.All(scene.Widgets, w => Assert.True(w.Selected));
        Assert.Equal(scene.Widgets.Count, scene.Selected.Count());
        Assert.All(scene.Widgets, w => Assert.StartsWith("left-", w.Id, StringComparison.Ordinal));
        Assert.Equal("sample", scene.Widgets[0].State);
    }

    [Theory]
    [InlineData("""{ "readyMade": "noSuchGroup", "at": [0, 0] }""", "readyMade")]
    [InlineData("""{ "readyMade": "thisPc" }""", "at")]
    [InlineData("""{ "readyMade": "thisPc", "at": [0, 0, 10, 10] }""", "at")]
    [InlineData("""{ "readyMade": "thisPc", "at": [1900, 1060] }""", "at")]
    [InlineData("""{ "readyMade": "thisPc", "at": [0, 0], "states": { "noSuchKind": "sample" } }""", "states")]
    [InlineData("""{ "readyMade": "thisPc", "at": [0, 0], "kind": "clock" }""", "kind")]
    public void S11860_a_ready_made_group_written_wrongly_is_refused_where_it_stands(string entry, string where)
    {
        var refusal = Refused(One(entry));

        Assert.Contains(where, refusal.Path + " " + refusal.Problem, StringComparison.Ordinal);
    }
    [Fact]
    public void S19308_the_boxes_are_on_the_made_on_screen_and_the_picture_on_the_display()
    {
        var file = Parsed("""
            { "screen": { "width": 1280, "height": 720 }, "madeOn": { "width": 1920, "height": 1080 },
              "scenes": [ { "name": "fit", "widgets": [ { "kind": "clock", "at": [1660, 0, 260, 80] } ] } ] }
            """);

        Assert.Equal(new SceneScreen(1280, 720), file.Screen);
        Assert.Equal(new SceneScreen(1920, 1080), file.MadeOn);
        Assert.Equal(file.MadeOn, file.Layout);
    }

    [Fact]
    public void S19308_a_box_past_the_made_on_screen_is_refused_though_the_display_is_larger()
    {
        var refusal = Refused("""
            { "screen": { "width": 3440, "height": 1440 }, "madeOn": { "width": 1920, "height": 1080 },
              "scenes": [ { "name": "fit", "widgets": [ { "kind": "clock", "at": [1800, 0, 260, 80] } ] } ] }
            """);

        Assert.Contains("widgets[0].at", refusal.Path, StringComparison.Ordinal);
    }

    [Fact]
    public void S19308_without_it_the_boxes_are_on_the_display()
    {
        var file = Parsed(Day);

        Assert.Null(file.MadeOn);
        Assert.Equal(file.Screen, file.Layout);
    }
}
