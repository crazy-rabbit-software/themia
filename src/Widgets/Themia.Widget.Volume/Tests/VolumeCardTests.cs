using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Volume.Tests;

/// <summary>[S-21013]..[S-21016] The volume card: its forms and mute, the outputs, what is playing, and no level to show.</summary>
public sealed class VolumeCardTests
{
    private static readonly AudioDevice[] Devices = [new("a", "Speakers"), new("b", "Surface Headphones 2"), new("c", "Monitor"), new("d", "Dock"), new("e", "TV")];

    private static readonly MixerRow[] Apps =
    [
        new("1", "Microsoft Edge", null, 0.45, false, true, false, 1),
        new("2", "Microsoft Teams", null, 0.7, false, true, false, 1),
        new("3", "Spotify", null, 0.8, false, true, false, 1),
    ];

    private static ShownVolume Shown(int outputs = 2, int apps = 3, bool muted = false, bool canSet = true, AudioStatus? status = AudioStatus.Ready)
        => new(status, 0.62, muted, canSet, "Speakers", Devices[..outputs], Apps[..apps], "Dock is not connected");

    private static LevelPlan Plan(double width, double height, ShownVolume shown, bool bare = false) => VolumeCard.Of(width, height, PlacedParts.Wide, bare, shown);

    private static List<string> Texts(LevelPlan plan) => [.. plan.Levels.SelectMany(l => l.Texts).Select(t => t.Says.Text)];

    private static int Rows(LevelPlan plan, int key) => plan.Rows.Where(r => r.Key == key).Sum(r => r.Rows.Count);

    [Fact]
    public void S21013_a_new_card_is_the_brightness_cards_size_with_its_slider_in_the_same_place()
    {
        Assert.Equal(ModuleCatalog.Of(new WidgetId("brightness")).Sizing(new BrightnessConfig()).Natural, ModuleCatalog.Of(new WidgetId("volume")).Sizing(new VolumeConfig()).Natural);
        Assert.Empty(WidgetStyles.For(new WidgetId("volume")));
        var level = Assert.Single(Plan(300, 60, Shown()).Levels);
        Assert.Equal(["Volume", Formatting.Percent(0.62), "Speakers"], level.Texts.Select(t => t.Says.Text));
        Assert.Equal(new GraphBox(12, 30, 276, 22), level.Rail);
        Assert.Equal(new GraphBox(266, 9, 22, 22), level.Button);
    }

    [Theory]
    [InlineData("""{"kind":"volume","style":"tile"}""")]
    [InlineData("""{"kind":"volume","style":"thin","allowControl":true}""")]
    public void S21013_a_card_saved_in_a_style_that_is_gone_loads_as_the_one_look(string json)
        => Assert.IsType<VolumeConfig>(ConfigJson.Read("volume", json));

    [Fact]
    public void S21013_every_box_holds_its_parts_on_whole_dips_none_over_another()
    {
        foreach (var shown in new[] { Shown(), Shown(5), Shown(1), Shown(muted: true), Shown(canSet: false), Shown(muted: true, canSet: false), Shown(apps: 0), Shown(status: AudioStatus.NoDevice), Shown(status: null) })
        {
            foreach (var (width, height) in PlacedParts.Boxes())
            {
                PlacedParts.Hold(Plan(width, height, shown), width, height);
                PlacedParts.Hold(Plan(width, height, shown, bare: true), width, height);
            }
        }
    }

    [Fact]
    public void S21013_a_card_that_contains_another_never_says_less()
    {
        MixerRow[] many = [.. Enumerable.Range(1, 7).Select(i => new MixerRow("m" + i, "App " + i, null, 0.5, false, true, false, 1))];
        var states = new Dictionary<string, ShownVolume>
        {
            ["two outputs"] = Shown(),
            ["one output"] = Shown(1),
            ["five outputs"] = Shown(5),
            ["one app"] = Shown(2, 1),
            ["seven apps"] = Shown() with { Heard = many },
            ["quiet"] = Shown(2, 0),
            ["one output, quiet"] = Shown(1, 0),
            ["muted"] = Shown(muted: true),
            ["muted, one output"] = Shown(1, muted: true),
            ["fixed"] = Shown(canSet: false),
            ["muted, fixed"] = Shown(muted: true, canSet: false),
            ["none"] = Shown(status: AudioStatus.NoDevice),
            ["missing"] = Shown(status: AudioStatus.DeviceMissing),
            ["pending"] = Shown(status: null),
        };
        foreach (var (name, shown) in states)
        {
            BoxWalk.Contain(name, (w, h) => Facts(Plan(w, h, shown), shown, bare: false));
            BoxWalk.Contain(name + ", transparent", (w, h) => Facts(Plan(w, h, shown, bare: true), shown, bare: true));
        }
    }

    /// <summary>What a card says, each fact alike however it is worded.</summary>
    private static IEnumerable<string> Facts(LevelPlan plan, ShownVolume shown, bool bare)
    {
        var level = plan.Levels[0];
        var texts = Texts(plan);
        if (texts.Contains("Volume") || texts.Contains("Sound"))
        {
            yield return "the name";
        }

        if (level.Rail.Width > 0)
        {
            yield return "the bar";
        }

        if (level.Button.Width > 0)
        {
            yield return "the mute button";
        }

        if (shown.Status == AudioStatus.Ready)
        {
            if (shown.Muted ? texts.Contains("Muted") || level.Glyph.Width > 0 : texts.Contains(Formatting.Percent(0.62)) || texts.Contains("62"))
            {
                yield return "the level";
            }

            if (shown.Muted && texts.Any(t => t.Contains("62", StringComparison.Ordinal)))
            {
                yield return "the level it goes back to";
            }
        }
        else if (shown.Status is not null && texts.Any(t => t is not ("Volume" or "Sound" or "--")))
        {
            yield return "the reason";
        }

        var outputs = Rows(plan, VolumeCard.Outputs);
        for (var i = 0; i < outputs; i++)
        {
            yield return "output " + i;
        }

        if (outputs > 0 || texts.Contains(shown.Output))
        {
            yield return "the output in use";
        }

        var apps = Rows(plan, VolumeCard.Apps);
        for (var i = 0; i < apps; i++)
        {
            yield return "app " + i;
        }

        // The one row by the wording it draws at its width: the first app by name, or their number alone.
        if (shown.Heard.Count > 0 && plan.Rows.Where(r => r.Key == VolumeCard.Playing).Any(r => PlacedParts.Drawn(r.Rows[0], r.Box.Width, bare).Value.Contains(PlayingApps.Short(shown.Heard[0].Name), StringComparison.Ordinal)))
        {
            yield return "app 0";
        }

        if (shown.Heard.Count > 0 && (Rows(plan, VolumeCard.Playing) > 0 || apps == shown.Heard.Count || texts.Concat(plan.Captions.Select(c => c.Says.Text)).Any(t => t.StartsWith($"{shown.Heard.Count} app", StringComparison.Ordinal))))
        {
            yield return "how many play";
        }
    }

    [Fact]
    public void S21013_muted_says_the_word_and_the_level_it_goes_back_to()
    {
        var level = Assert.Single(Plan(300, 60, Shown(muted: true)).Levels);
        Assert.Equal(["Volume", "Muted", "Back to " + Formatting.Percent(0.62)], level.Texts.Select(t => t.Says.Text));
        Assert.Equal((62, ColourRole.TextTertiary, true), (level.Percent, level.Role, level.Drags));
        Assert.True(Assert.Single(Plan(20, 20, Shown(muted: true)).Levels).Glyph.Width > 0);
        Assert.Empty(Texts(Plan(44, 20, Shown(muted: true))));
        Assert.Equal(["Muted"], Texts(Plan(80, 20, Shown(muted: true))));
    }

    [Fact]
    public void S21013_without_changes_the_level_is_a_bar_and_has_no_button()
    {
        foreach (var muted in new[] { false, true })
        {
            var level = Assert.Single(Plan(300, 60, Shown(canSet: false, muted: muted)).Levels);
            Assert.False(level.Drags);
            Assert.Equal((FamilyShape.Track, 0.0), (level.Rail.Height, level.Button.Width));
        }
    }

    [Fact]
    public void S21015_with_one_output_every_wide_card_says_how_many_play_in_the_line_or_in_the_row_under_it()
    {
        var shown = Shown(1);
        Assert.Equal(3, shown.Heard.Count);
        for (var width = 300.0; width <= 590; width += 10)
        {
            for (var height = 60.0; height <= 170; height += 10)
            {
                var plan = Plan(width, height, shown);
                var row = plan.Rows.Where(r => r.Key == VolumeCard.Playing).Select(r => PlacedParts.Drawn(r.Rows[0], r.Box.Width, false).Value).SingleOrDefault();
                Assert.True(row is null ? Texts(plan).Contains("3 apps playing") : row.EndsWith("and 2 more", StringComparison.Ordinal), $"{width} x {height}: {row ?? string.Join('|', Texts(plan))}");
            }
        }
    }

    [Fact]
    public void S21014_the_outputs_stand_from_two_the_one_in_use_first()
    {
        Assert.Equal(["b", "a", "c"], VolumeCard.Order(Devices[..3], "b").Select(d => d.Id));
        Assert.Equal(0, Rows(Plan(300, 119, Shown()), VolumeCard.Outputs));
        Assert.Equal(2, Rows(Plan(300, 120, Shown()), VolumeCard.Outputs));
        Assert.Equal(2, Rows(Plan(200, 160, Shown()), VolumeCard.Outputs));
        Assert.Equal(3, Rows(Plan(300, 150, Shown(5)), VolumeCard.Outputs));
        Assert.Equal(4, Rows(Plan(300, 500, Shown(5)), VolumeCard.Outputs));
        Assert.Equal(0, Rows(Plan(300, 500, Shown(1)), VolumeCard.Outputs));

        // The chosen row says it: the line has no context then.
        Assert.DoesNotContain("Speakers", Texts(Plan(300, 120, Shown())));
    }

    [Fact]
    public void S21015_what_plays_is_a_row_then_a_row_an_app()
    {
        Assert.Equal(0, Rows(Plan(300, 153, Shown()), VolumeCard.Playing));
        Assert.Equal(1, Rows(Plan(300, 154, Shown()), VolumeCard.Playing));
        Assert.Equal(3, Rows(Plan(400, 300, Shown()), VolumeCard.Apps));
        Assert.Single(Plan(400, 300, Shown()).Captions);
        Assert.Equal(3, Rows(Plan(600, 200, Shown()), VolumeCard.Apps));
        Assert.Equal(1, Rows(Plan(600, 60, Shown()), VolumeCard.Playing));
        Assert.Empty(Plan(600, 60, Shown(apps: 0)).Rows);

        // More apps than rows: the caption counts them.
        var many = Shown() with { Heard = [.. Enumerable.Range(1, 7).Select(i => new MixerRow("m" + i, "App " + i, null, 0.5, false, true, false, 1))] };
        Assert.Equal("7 apps playing", Assert.Single(Plan(400, 300, many).Captions).Says.Text);
        Assert.Equal("Playing now", Assert.Single(Plan(400, 400, many).Captions).Says.Text);

        // One output: how many play, and the output once they have a row of their own.
        Assert.Contains("3 apps playing", Texts(Plan(300, 60, Shown(1))));
        Assert.Contains("Speakers", Texts(Plan(300, 100, Shown(1))));
        Assert.Contains("Speakers", Texts(Plan(300, 60, Shown(1, 0))));
    }

    [Fact]
    public void S21015_a_lead_column_stands_only_where_an_apps_picture_is_known()
    {
        static IEnumerable<FactRow> Rows(ShownVolume shown) => Plan(400, 300, shown).Rows.Single(r => r.Key == VolumeCard.Apps).Rows;
        Assert.All(Rows(Shown()), r => Assert.False(r.Led));
        Assert.All(Rows(Shown() with { Heard = [Apps[0], Apps[1], Apps[2] with { Path = @"C:\Spotify.exe" }] }), r => Assert.True(r.Led));
    }

    [Fact]
    public void S21015_the_apps_are_read_only_for_a_card_that_can_say_them()
    {
        foreach (var outputs in new[] { 1, 2, 5 })
        {
            foreach (var (width, height) in PlacedParts.Boxes())
            {
                var plan = Plan(width, height, Shown(outputs));
                if (Rows(plan, VolumeCard.Playing) + Rows(plan, VolumeCard.Apps) > 0 || Texts(plan).Contains("3 apps playing"))
                {
                    Assert.True(VolumeCard.ReadsApps(width, height, outputs), $"{width}x{height} with {outputs}");
                }
            }
        }

        Assert.False(VolumeCard.ReadsApps(300, 60, 2));
        Assert.False(VolumeCard.ReadsApps(80, 400, 1));
    }

    [Theory]
    [InlineData(AudioStatus.NoDevice, "No output device connected", "No output")]
    [InlineData(AudioStatus.DeviceMissing, "Dock is not connected", "Not connected")]
    [InlineData(AudioStatus.Unavailable, "Sound is not available", "No sound")]
    public void S21016_without_a_level_the_card_says_why_and_has_no_slider(AudioStatus status, string whole, string line)
    {
        var plan = Plan(300, 60, Shown(status: status));
        Assert.Equal(["Volume", whole], Texts(plan));
        Assert.Equal((0.0, 0.0), (plan.Levels[0].Rail.Width, plan.Levels[0].Button.Width));
        Assert.Equal([line], Texts(Plan(100, 20, Shown(status: status))));

        // Where no reason fits, the glyph says that something is missing; "--" is only for a level still to come.
        foreach (var width in status == AudioStatus.DeviceMissing ? new[] { 20.0, 80 } : [20.0])
        {
            var least = Plan(width, 20, Shown(status: status)).Levels[0];
            Assert.Equal((0, 16.0), (least.Texts.Count, least.Glyph.Width));
        }
    }
}
