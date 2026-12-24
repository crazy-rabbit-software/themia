using Themia.App.Services.Brightness;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Brightness.Tests;

/// <summary>[S-21010]..[S-21012] The brightness card: its forms, a slider a screen, the battery and night light, and nothing to dim.</summary>
public sealed class BrightnessCardTests
{
    private static readonly DateTimeOffset Morning = new(2026, 12, 23, 7, 30, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 23, 7, 30, 0)));

    private static readonly BatteryPower Power = new(true, 62, false, false, new TimeSpan(3, 41, 0));

    private static readonly BrightnessFacts Both = new(Power, ToggleReading.Of(true, new ToggleDetail { Since = Morning }), Morning.AddHours(2));

    private static ShownBrightness Shown(BrightnessFacts? facts = null, BrightnessScreens screens = BrightnessScreens.All, params int[] levels)
        => new(false, BrightnessCard.Screens([.. levels.Select((l, i) => new BrightnessDisplay("d" + i, i == 0 ? BrightnessPath.BuiltIn : BrightnessPath.Ddc, l))], "d0", screens, d => d.Level), screens == BrightnessScreens.ThisDisplay, facts ?? new());

    private static LevelPlan Plan(double width, double height, ShownBrightness shown, bool bare = false) => BrightnessCard.Of(width, height, PlacedParts.Wide, bare, shown);

    private static List<string> Texts(LevelPlan plan) => [.. plan.Levels.SelectMany(l => l.Texts).Select(t => t.Says.Text)];

    private static List<string> Rows(LevelPlan plan) => [.. plan.Rows.SelectMany(r => r.Rows).Select(r => r.Name)];

    [Fact]
    public void S21010_a_new_card_is_300_by_60_with_no_style_and_one_line()
    {
        Assert.Equal(new SizeDip(300, 60), ModuleCatalog.Of(new WidgetId("brightness")).Sizing(new BrightnessConfig()).Natural);
        Assert.Empty(WidgetStyles.For(new WidgetId("brightness")));
        var level = Assert.Single(Plan(300, 60, Shown(null, BrightnessScreens.All, 70, 45)).Levels);
        Assert.Equal(["Brightness", Formatting.Percent(0.7), "Monitor " + Formatting.Percent(0.45)], level.Texts.Select(t => t.Says.Text));
        Assert.Equal(new GraphBox(12, 30, 276, 22), level.Rail);
        Assert.True(level.Drags);
    }

    [Theory]
    [InlineData("""{"kind":"brightness","style":"tile"}""")]
    [InlineData("""{"kind":"brightness","style":"row","screens":"ThisDisplay"}""")]
    public void S21010_a_card_saved_in_a_style_that_is_gone_loads_as_the_one_look(string json)
        => Assert.IsType<BrightnessConfig>(ConfigJson.Read("brightness", json));

    [Fact]
    public void S21010_every_box_holds_its_parts_on_whole_dips_none_over_another()
    {
        foreach (var shown in new[] { Shown(Both, BrightnessScreens.All, 70, 45), Shown(Both, BrightnessScreens.All, 100), Shown(Both, BrightnessScreens.All, 70, 45, 5), Shown(Both) with { Pending = true } })
        {
            foreach (var (width, height) in PlacedParts.Boxes())
            {
                PlacedParts.Hold(Plan(width, height, shown), width, height);
                PlacedParts.Hold(Plan(width, height, shown, bare: true), width, height);
            }
        }
    }

    [Fact]
    public void S21010_a_card_that_contains_another_never_says_less()
    {
        var states = new Dictionary<string, ShownBrightness>
        {
            ["one"] = Shown(Both, BrightnessScreens.All, 70),
            ["one, no facts"] = Shown(null, BrightnessScreens.All, 70),
            ["one, one fact"] = Shown(Both with { Battery = null }, BrightnessScreens.All, 70),
            ["one, no estimate"] = Shown(Both with { Battery = Power with { Remaining = null } }, BrightnessScreens.All, 70),
            ["one, no charge"] = Shown(Both with { Battery = Power with { Percent = null } }, BrightnessScreens.All, 70),
            ["two"] = Shown(Both, BrightnessScreens.All, 70, 45),
            ["two alike"] = Shown(Both, BrightnessScreens.All, 70, 70),
            ["three"] = Shown(Both, BrightnessScreens.All, 70, 45, 5),
            ["three alike"] = Shown(Both, BrightnessScreens.All, 70, 70, 70),
            ["pending"] = Shown() with { Pending = true },
        };
        foreach (var (name, shown) in states)
        {
            BoxWalk.Contain(name, (w, h) => Facts(Plan(w, h, shown), shown, bare: false));
            BoxWalk.Contain(name + ", transparent", (w, h) => Facts(Plan(w, h, shown, bare: true), shown, bare: true));
        }
    }

    /// <summary>What a card says, each fact alike however it is worded.</summary>
    private static IEnumerable<string> Facts(LevelPlan plan, ShownBrightness shown, bool bare)
    {
        var texts = plan.Levels[0].Texts.Select(t => t.Says.Text).ToList();
        if (texts.Contains("Brightness") || texts.Contains("Screen"))
        {
            yield return "the name";
        }

        if (plan.Levels[0].Rail.Width > 0)
        {
            yield return "the bar";
        }

        if (texts.Contains(Formatting.Percent(0.7)) || texts.Contains("70"))
        {
            yield return "the level";
        }

        for (var i = 1; i < plan.Levels.Count; i++)
        {
            yield return "screen " + i;
        }

        if (texts.Any(t => t.StartsWith("Monitor ", StringComparison.Ordinal)))
        {
            yield return "screen 1";
        }

        if (shown.Screens.Count > 1 && (plan.Levels.Count == shown.Screens.Count || texts.Any(t => t.Contains("other", StringComparison.Ordinal) || t.Contains("screens", StringComparison.Ordinal) || t.StartsWith("Monitor ", StringComparison.Ordinal))))
        {
            yield return "how many there are";
        }

        // Each row by the wording it draws at its width.
        foreach (var (name, value) in plan.Rows.SelectMany(r => r.Rows.Select(row => PlacedParts.Drawn(row, r.Box.Width, bare))))
        {
            yield return name == "Night" ? "Night light" : name;
            foreach (var (part, fact) in new[] { (Formatting.Percent(0.62), "the charge"), (Formatting.Duration(new TimeSpan(3, 41, 0)), "the time left"), ("Warm", "warm"), ("since", "since when") })
            {
                if (value.Contains(part, StringComparison.Ordinal))
                {
                    yield return fact;
                }
            }
        }
    }

    [Theory]
    [InlineData(20)]
    [InlineData(80)]
    public void S21010_a_full_level_in_the_narrowest_card_stands_smaller_and_in_the_middle(double height)
    {
        var figure = Assert.Single(Assert.Single(Plan(20, height, Shown(null, BrightnessScreens.All, 100)).Levels).Texts);
        Assert.Equal(("100", AnswerType.Least.FontSize), (figure.Says.Text, figure.Step.FontSize));
        Assert.Equal(Math.Ceiling(figure.Step.LineHeight), figure.Box.Height);
        Assert.InRange(figure.Box.Y + (figure.Box.Height / 2), (height / 2) - 0.5, (height / 2) + 0.5);
    }

    [Fact]
    public void S21010_the_forms_say_the_figure_and_whose_it_is()
    {
        var shown = Shown(null, BrightnessScreens.All, 70);
        Assert.Equal(["70"], Texts(Plan(20, 20, shown)));
        Assert.Equal([Formatting.Percent(0.7)], Texts(Plan(40, 20, shown)));
        Assert.Equal(["Screen", Formatting.Percent(0.7)], Texts(Plan(60, 60, shown)));
        Assert.Equal(["70"], Texts(Plan(20, 80, shown)));
        var block = Assert.Single(Plan(110, 100, shown).Levels);
        Assert.Contains(block.Texts, t => t.Step.FontSize == FamilyType.Big28.FontSize || t.Step == FamilyType.Title);
        Assert.Equal((12.0, 86.0), (block.Rail.X, block.Rail.Width));
    }

    [Fact]
    public void S21011_a_screen_gets_a_slider_of_its_own_once_its_line_fits()
    {
        var shown = Shown(null, BrightnessScreens.All, 70, 45, 5);
        Assert.Single(Plan(300, 119, shown).Levels);
        Assert.Equal(2, Plan(300, 120, shown).Levels.Count);
        Assert.Equal(3, Plan(300, 180, shown).Levels.Count);
        Assert.Single(Plan(200, 140, shown).Levels);
        Assert.Equal(2, Plan(200, 150, shown).Levels.Count);
        Assert.Equal(3, Plan(600, 120, shown).Levels.Count);
        Assert.Equal(["Built-in", "Monitor", "Monitor 2"], shown.Screens.Select(s => s.Name));

        // Each says which it is; the first, beside its own name.
        Assert.Contains("Built-in", Texts(Plan(300, 180, shown)));
        Assert.Single(Plan(300, 400, Shown(null, BrightnessScreens.ThisDisplay, 70, 45)).Levels);
    }

    [Fact]
    public void S21011_one_slider_says_what_the_others_stand_at()
    {
        Assert.Contains("2 screens", Texts(Plan(300, 60, Shown(null, BrightnessScreens.All, 70, 70))));
        Assert.Contains("2 others", Texts(Plan(300, 60, Shown(null, BrightnessScreens.All, 70, 45, 5))));
        Assert.Contains("1 other", Texts(Plan(300, 130, Shown(null, BrightnessScreens.All, 70, 45, 5))));
        Assert.Equal(2, Texts(Plan(300, 60, Shown(null, BrightnessScreens.All, 70))).Count);
        Assert.Equal(2, Texts(Plan(300, 60, Shown(null, BrightnessScreens.ThisDisplay, 70, 45))).Count);
    }

    [Fact]
    public void S21012_the_battery_and_night_light_stand_under_the_screens_while_they_mean_something()
    {
        Assert.Equal(["Battery", "Night light"], Rows(Plan(300, 200, Shown(Both, BrightnessScreens.All, 70, 45))));
        Assert.Equal(["Battery", "Night light"], Rows(Plan(300, 130, Shown(Both, BrightnessScreens.All, 70))));
        Assert.Equal(["Battery", "Night light"], Rows(Plan(600, 100, Shown(Both, BrightnessScreens.All, 70, 45))));
        Assert.Empty(Rows(Plan(300, 200, Shown(new(new BatteryPower(true, 62, true, true, null), ToggleReading.Of(false), Morning), BrightnessScreens.All, 70))));
        Assert.Empty(Rows(Plan(300, 200, Shown(new(new BatteryPower(false, null, true, false, null), ToggleReading.Pending, Morning), BrightnessScreens.All, 70))));

        // No estimate: the charge.
        var row = Assert.Single(Plan(300, 200, Shown(new(new BatteryPower(true, 62, false, false, null)), BrightnessScreens.All, 70)).Rows).Rows[0];
        Assert.Equal(Formatting.Percent(0.62), row.Values[0].Text);
    }

    [Fact]
    public void S21012_the_battery_says_its_charge_at_every_width_and_the_time_left_after_it_where_it_fits()
    {
        var (charge, time) = (Formatting.Percent(0.62), Formatting.Duration(new TimeSpan(3, 41, 0)));
        FactRow Row(BatteryPower power, double width = 300) => Plan(width, 300, Shown(new(power), BrightnessScreens.All, 70)).Rows.SelectMany(r => r.Rows).Single();
        string Said(double width) => PlacedParts.Drawn(Row(Power, width), width, bare: false).Value;

        Assert.Equal([$"{charge} · {time} left", $"{charge} · {time}", charge], Row(Power).Values.Select(v => v.Text));
        Assert.Equal([$"{time} left", time], Row(Power with { Percent = null }).Values.Select(v => v.Text));
        Assert.Equal((charge, $"{charge} · {time} left"), (Said(120), Said(300)));
        Assert.All(Enumerable.Range(11, 70), w => Assert.StartsWith(charge, Said(w * 10), StringComparison.Ordinal));

        // Neither known: no row; and none whose shortest wording is not whole beside its name.
        Assert.Empty(Plan(300, 300, Shown(new(new BatteryPower(true, null, false, false, null)), BrightnessScreens.All, 70)).Rows);
        Assert.Empty(Plan(100, 300, Shown(new(Power), BrightnessScreens.All, 70)).Rows);
    }

    [Fact]
    public void S21012_since_when_is_said_only_within_the_day_and_where_it_fits()
    {
        FactRow Night(double width, DateTimeOffset now) => Plan(width, 300, Shown(Both with { Now = now }, BrightnessScreens.All, 70)).Rows.SelectMany(r => r.Rows).Single(r => r.Name == "Night light");
        Assert.StartsWith("Warm since", Night(300, Morning.AddHours(2)).Values[0].Text, StringComparison.Ordinal);
        Assert.Equal("Warm", Night(300, Morning.AddDays(3)).Values[0].Text);
        Assert.Equal("Warm", Night(200, Morning.AddHours(2)).Values[0].Text);
    }

    [Fact]
    public void S21012_nothing_is_read_for_a_card_with_no_room_for_a_row()
    {
        foreach (var screens in new[] { 1, 2, 3 })
        {
            var shown = Shown(Both, BrightnessScreens.All, [.. new[] { 70, 45, 5 }.Take(screens)]);
            foreach (var (width, height) in PlacedParts.Boxes())
            {
                if (Rows(Plan(width, height, shown)).Count > 0)
                {
                    Assert.True(BrightnessCard.HasRows(width, height, screens), $"{width}x{height} with {screens} shows rows it does not read");
                }
            }
        }

        Assert.False(BrightnessCard.HasRows(300, 60, 1));
        Assert.False(BrightnessCard.HasRows(300, 120, 2));
    }

    [Fact]
    public void S21011_a_screens_word_stands_whole_or_is_said_shorter_and_keeps_its_slider()
    {
        foreach (var own in new[] { true, false })
        {
            // Its own screen first: the built-in one, then a monitor.
            BrightnessDisplay[] displays = [new("in", BrightnessPath.BuiltIn, 70), new("one", BrightnessPath.Ddc, 45), new("two", BrightnessPath.Ddc, 100)];
            var shown = Shown() with { Screens = BrightnessCard.Screens(displays, own ? "in" : "one", BrightnessScreens.All, d => d.Level) };
            foreach (var (width, height) in PlacedParts.Boxes())
            {
                foreach (var level in Plan(width, height, shown).Levels.Skip(1))
                {
                    Assert.True(PlacedParts.Wide(level.Texts[0].Says.Text, level.Texts[0].Step) <= level.Texts[0].Box.Width, $"{width}x{height}: {level.Texts[0].Says.Text} is cut");
                    Assert.True(level.Drags && level.Rail.Width > 0);
                }
            }

            Assert.Equal(own ? ["1", "2"] : ["PC", "2"], Plan(100, 240, shown).Levels.Skip(1).Select(l => l.Texts[0].Says.Text));
            Assert.Equal(own ? ["Monitor", "Monitor 2"] : ["Built-in", "Monitor 2"], Plan(300, 240, shown).Levels.Skip(1).Select(l => l.Texts[0].Says.Text));
        }
    }

    [Fact]
    public void S21010_a_small_cards_figure_is_never_at_its_edge()
    {
        foreach (var (width, height) in PlacedParts.Boxes().Where(b => b.Width < CardForms.Head))
        {
            foreach (var level in new[] { 7, 70, 100 })
            {
                var text = Plan(width, height, Shown(Both, BrightnessScreens.All, level)).Levels[0].Texts[^1];
                Assert.True(PlacedParts.Wide(text.Says.Text, text.Step) <= width - 4, $"{width}x{height}: {text.Says.Text}");
            }
        }
    }

    [Fact]
    public void S21011_from_600_wide_plugging_the_pc_in_moves_no_slider()
    {
        for (var width = 600.0; width <= 800; width += 10)
        {
            foreach (var height in new[] { 57.0, 60, 130 })
            {
                var on = Plan(width, height, Shown(Both, BrightnessScreens.All, 70)).Levels[0].Rail;
                Assert.Equal(on, Plan(width, height, Shown(null, BrightnessScreens.All, 70)).Levels[0].Rail);
                Assert.Equal((on.X, on.Width), (Plan(width, height, Shown() with { Pending = true }).Levels[0].Rail.X, Plan(width, height, Shown() with { Pending = true }).Levels[0].Rail.Width));
            }
        }
    }

    [Fact]
    public void S21010_a_card_at_a_scale_of_105_keeps_its_line_of_context()
        => Assert.Equal(3, Texts(Plan(Math.Floor(300 / 1.05), Math.Floor(60 / 1.05), Shown(null, BrightnessScreens.All, 70, 45))).Count);

    [Fact]
    public void S4445_with_nothing_to_dim_the_message_base_says_why()
    {
        Assert.Equal(["No screen here can be dimmed", "No screen to dim", "No screen"], BrightnessCard.State(Shown())!.Wordings);
        Assert.Equal("This screen cannot be dimmed", BrightnessCard.State(Shown(null, BrightnessScreens.ThisDisplay))!.Sentence);
        Assert.Null(BrightnessCard.State(Shown(null, BrightnessScreens.All, 70)));
        Assert.Null(BrightnessCard.State(Shown() with { Pending = true }));

        var pending = Assert.Single(Plan(300, 60, Shown() with { Pending = true }).Levels);
        Assert.Equal(["Brightness", "--"], pending.Texts.Select(t => t.Says.Text));
        Assert.False(pending.Drags);
        Assert.Equal(0, pending.Percent);
    }
}
