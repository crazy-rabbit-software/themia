using System.Text.RegularExpressions;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.BatteryFacts.Tests;

/// <summary>[S-2423] [S-14660] [S-22282]..[S-22289] What the battery reports, a single metric each: the feeds, what every kind says, and what it says when the battery does not.</summary>
[Collection(GlobalLocaleCollection.Name)] // it switches the process's language: never beside a class that reads words
public sealed class BatteryMetricTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);
    private static readonly BatteryPower Draining = new(true, 78, false, false, new TimeSpan(3, 41, 0));
    private static readonly BatteryPower Charging = new(true, 40, true, true, null);
    private static readonly BatteryPack Pack = new(false, 70_000, 66_500, 51_870, -14_080, 15_620, 142, 33.5, "Li-ion", "SMP", 1);

    private static FactCard Card(string key, BatteryPower? power, BatteryPack? pack, MeterSpan? hour = null) => BatteryFactRules.Of(Locale.En, BatteryKinds.Of(key), new BatteryRead(Now, TimeZoneInfo.Utc)
    {
        Said = true,
        Power = power,
        PackSaid = true,
        Pack = pack,
        Hour = hour,
    });

    private static MeterSpan Hour(int minutes = 60)
    {
        var track = new MeterSpanTrack(MeterTiming.MaxSpanSeconds, 10);
        var values = Enumerable.Range(0, minutes * 6).Select(i => Math.Round(0.9 - (i / 3000.0), 2)).ToArray();
        track.Take(values, values.Length);
        return track.Read();
    }

    private static string Said(IEnumerable<FactWords> words) => string.Join(" · ", words.Select(w => w.Ways[0]));

    private static string Rows(FactCard card) => string.Join(" · ", card.Rows.Select(r => $"{r.Row.Name} {string.Concat(r.Row.Values.Select(v => v.Text))}"));

    private static string Time(int hour, int minute) => LocaleFormat.Time(Locale.En, new TimeOnly(hour, minute));

    [Fact]
    public void S14660_each_reads_the_charge_and_the_battery_pack()
    {
        foreach (var kind in BatteryKinds.All)
        {
            var wants = SystemInterests.For(kind.Create(), @"C:\");
            Assert.Equal([FeedKey.Create(SystemSource.Battery), FeedKey.Create(SystemSource.BatteryPack)], wants.Feeds);
        }
    }

    [Fact]
    public void S22283_the_kinds_about_how_it_runs_chart_the_charge_and_no_other_does()
    {
        foreach (var kind in BatteryKinds.All)
        {
            var wants = SystemInterests.For(kind.Create(), @"C:\");
            Assert.Equal(kind.Key is "time" or "status" or "rate" ? 1 : 0, wants.Series.Count);
            Assert.Equal(wants.Series.Count > 0, Card(kind.Key, Draining, Pack, Hour()).Graph is not null);
        }
    }

    [Fact]
    public void S14660_a_machine_without_a_battery_is_a_dash_and_why()
    {
        foreach (var kind in BatteryKinds.All)
        {
            var card = Card(kind.Key, new BatteryPower(false, null, true, false, null), null);
            Assert.Equal("--", card.Figures[0].Text);
            Assert.Equal(Strings.Get(Locale.En, Str.WidgetsB_Battery_None), card.Off!.Single().Ways[0]);
        }
    }

    [Fact]
    public void S22282_before_the_first_read_it_says_so_and_a_fact_the_battery_withholds_is_not_reported()
    {
        foreach (var kind in BatteryKinds.All)
        {
            var waiting = BatteryFactRules.Of(Locale.En, kind, new BatteryRead(Now, TimeZoneInfo.Utc));
            Assert.Equal(Strings.Get(Locale.En, Str.Facts_Reading), waiting.Off!.Single().Ways[0]);
            Assert.Equal(Strings.Get(Locale.En, Str.Shell_Meter_Unavailable), Card(kind.Key, null, null).Off!.Single().Ways[0]);
        }

        foreach (var key in new[] { "health", "fullCapacity", "designCapacity", "cycles", "rate", "voltage", "chemistry", "manufacturer" })
        {
            Assert.Equal("Not reported · 78% charged", Said(Card(key, Draining, null).Off!));
        }

        Assert.Equal("This PC has no sensor for it · 78% charged", Said(Card("temperature", Draining, null).Off!));

        // Percentages of its own (a relative pack) are no watts and no watt-hours.
        var relative = Pack with { Relative = true };
        Assert.NotNull(Card("rate", Draining, relative).Off);
        Assert.NotNull(Card("fullCapacity", Draining, relative).Off);
    }

    [Fact]
    public void S22283_the_time_left_says_until_when_and_the_way_to_empty()
    {
        var card = Card("time", Draining, Pack, Hour());

        Assert.Equal(("Battery time left", "3h 41m", "3:41h"), (card.Names[0], card.Figures[0].Text, Assert.Single(card.ShortFigures).Text));
        Assert.Equal($"until {Time(14, 23)}", card.Note!.Ways[0]);
        Assert.Equal("78% charged · drawing 14.1 W", Said(card.Context));
        Assert.Equal("Power drawn now 14.1 W · Energy left 51.9 Wh · Health 95%", Rows(card));
        Assert.Null(card.Level);

        var graph = Assert.IsType<FactHistory>(card.Graph);
        Assert.Equal((60.0 / (60 + 221), 0.78, 0.0), (graph.Plot.Ahead!.At, graph.Plot.Ahead.Now, graph.Plot.Ahead.End));

        // Before the hour is read its graph keeps its place; without a charge there is none to wait for.
        Assert.Equal(FactAwaits.Graph, Card("time", Draining, Pack).Awaits);
        Assert.Equal(FactAwaits.None, Card("status", Draining with { Percent = null }, Pack).Awaits);
    }

    [Fact]
    public void S22283_the_graph_says_its_end_only_where_no_line_does()
    {
        var taking = Pack with { RemainingCapacity = 26_600, Rate = 39_900 };
        Assert.Equal($"Empty at {Time(14, 23)}", Assert.IsType<FactHistory>(Card("status", Draining, Pack, Hour()).Graph).Peak!.Ways[0]);
        Assert.Equal($"Full at {Time(11, 42)}", Assert.IsType<FactHistory>(Card("status", Charging, taking, Hour()).Graph).Peak!.Ways[0]);
        foreach (var (key, power) in new[] { ("time", Draining), ("time", Charging), ("rate", Draining), ("rate", Charging) })
        {
            var card = Card(key, power, power.Charging ? taking : Pack, Hour());
            var clock = power.Charging ? Time(11, 42) : Time(14, 23);
            foreach (var (width, height) in new[] { (110.0, 100.0), (160, 160), (300, 60), (300, 130), (300, 200), (120, 240), (400, 400), (800, 200), (800, 800) })
            {
                var said = FactPlans.Texts(FactPlans.Of(card, width, height)).Count(t => t.Contains(clock, StringComparison.CurrentCultureIgnoreCase));
                Assert.True(said <= 1, $"{key} at {width}x{height}: {clock} {said} times");
            }
        }
    }

    [Fact]
    public void S22283_while_charging_it_names_itself_full_in()
    {
        var card = Card("time", Charging, Pack with { RemainingCapacity = 26_600, Rate = 39_900 }, Hour());

        // The short figure of whole hours is never longer than the figure ("1:00h").
        Assert.Equal(("Battery full in", "1h", "1h"), (card.Names[0], card.Figures[0].Text, Assert.Single(card.ShortFigures).Text));
        Assert.Equal($"at {Time(11, 42)}", card.Note!.Ways[0]);
        Assert.Equal("40% charged · taking 39.9 W", Said(card.Context));
        Assert.Equal(1, Assert.IsType<FactHistory>(card.Graph).Plot.Ahead!.End);
        Assert.Null(card.Level);
    }

    [Fact]
    public void S22283_without_an_end_it_says_what_the_battery_does()
    {
        var full = Card("time", new BatteryPower(true, 100, true, false, null), Pack with { Rate = 0 }, Hour());
        Assert.Equal(("Battery", "Plugged in 100%", null), (full.Names[0], full.Figures[0].Text, full.Note));
        Assert.Null(Assert.IsType<FactHistory>(full.Graph).Plot.Ahead);
        Assert.Equal("Charge, last hour", full.Graph is FactHistory hour ? hour.Label : null);

        var held = Card("time", new BatteryPower(true, 80, true, false, null), Pack with { Rate = 0 });
        Assert.Equal("not charging", held.Note!.Ways[0]);

        // The estimate takes Windows a minute or two after the plug is out; one past two days is noise.
        var unknown = Card("time", Draining with { Remaining = null }, Pack with { Rate = null });
        Assert.Equal(("--", "No estimate yet · 78% charged"), (unknown.Figures[0].Text, Said(unknown.Off!)));
        Assert.NotNull(Card("time", Draining with { Remaining = TimeSpan.FromHours(90) }, null).Off);
    }

    [Fact]
    public void S22283_an_end_a_day_away_has_its_weekday()
        => Assert.Equal($"until Thu {Time(12, 42)}", Card("time", Draining with { Remaining = TimeSpan.FromHours(26) }, Pack).Note!.Ways[0]);

    [Fact]
    public void S22285_the_state_is_a_word_the_charge_on_a_small_card()
    {
        var card = Card("status", Draining, Pack);
        Assert.Equal(("On battery 78%", "3h 41m left", "78%"), (card.Figures[0].Text, card.Note!.Ways[0], card.ShortFigures[0].Text));
        Assert.Equal("Charging 40%", Card("status", Charging, null).Figures[0].Text);
        Assert.Equal("Plugged in 100%", Card("status", new BatteryPower(true, 100, true, false, null), Pack).Figures[0].Text);
    }

    [Fact]
    public void S22283_a_low_charge_is_a_level_only_while_it_runs_the_pc()
    {
        foreach (var key in new[] { "time", "status" })
        {
            Assert.Equal(ColourRole.Critical, Card(key, Draining with { Percent = 9 }, Pack).Level!.Colour);
            Assert.Null(Card(key, Charging with { Percent = 9 }, Pack with { Rate = 20_000 }).Level);
        }
    }

    [Fact]
    public void S22286_the_drain_is_named_by_its_direction_and_zero_on_mains_is_a_reading()
    {
        var drain = Card("rate", Draining, Pack);
        Assert.Equal(("Battery drain", "14.1 W"), (drain.Names[0], drain.Figures[0].Text));
        var charge = Card("rate", Charging, Pack with { Rate = 39_900 });
        Assert.Equal(("Battery charging", "39.9 W"), (charge.Names[0], charge.Figures[0].Text));
        var rest = Card("rate", new BatteryPower(true, 100, true, false, null), Pack with { Rate = 0 });
        Assert.Equal(("0 W", "plugged in"), (rest.Figures[0].Text, rest.Note!.Ways[0]));
    }

    [Fact]
    public void S22284_the_temperature_has_its_word_and_its_scale()
    {
        var card = Card("temperature", Draining, Pack);
        Assert.Equal(card.Level!.Word, card.Note!.Ways[0]);
        var scale = Assert.IsType<FactScale>(card.Picture);
        Assert.Equal((10.0, 65.0, 33.5, 45.0, 55.0), (scale.Low, scale.High, scale.At, scale.First.At, scale.Second.At));
        Assert.Equal(ColourRole.Critical, Card("temperature", Draining, Pack with { TemperatureCelsius = 57 }).Level!.Colour);
    }

    [Fact]
    public void S22287_health_and_capacity_say_what_it_held_when_new()
    {
        var health = Card("health", Draining, Pack);
        Assert.Equal(("95%", "66.5 of 70.0 Wh · 142 cycles"), (health.Figures[0].Text, Said(health.Context)));
        Assert.Equal(0.95, Assert.IsType<FactRail>(health.Picture).To, 6);

        var capacity = Card("fullCapacity", Draining, Pack);
        Assert.Equal(["66.5 of 70.0 Wh", "66.5 Wh"], capacity.Figures.Select(f => f.Text));
        Assert.Equal(("95% of new", "3.5 Wh lost"), (Assert.IsType<FactRail>(capacity.Picture).Left!.Ways[0], ((FactRail)capacity.Picture!).Right!.Ways[0]));

        // Over its design it has lost nothing.
        Assert.Null(((FactRail)Card("fullCapacity", Draining, Pack with { FullCapacity = 71_000 }).Picture!).Right);
    }

    [Fact]
    public void S22288_what_nobody_waits_to_see_change_says_its_partners()
    {
        Assert.Equal(("holds 66.5 of 70.0 Wh", "Health 95% · Battery temperature 34 °C"), (Said(Card("cycles", Draining, Pack).Context), Rows(Card("cycles", Draining, Pack))));
        Assert.Equal("now holds 66.5 Wh · health 95%", Said(Card("designCapacity", Draining, Pack).Context));
        Assert.Equal(("15.62 V", "at 78% charge · drawing 14.1 W"), (Card("voltage", Draining, Pack).Figures[0].Text, Said(Card("voltage", Draining, Pack).Context)));
        Assert.Equal(("Li-ion", "made by SMP · 70.0 Wh new"), (Card("chemistry", Draining, Pack).Figures[0].Text, Said(Card("chemistry", Draining, Pack).Context)));
        Assert.Equal(("SMP", "Li-ion · 70.0 Wh new"), (Card("manufacturer", Draining, Pack).Figures[0].Text, Said(Card("manufacturer", Draining, Pack).Context)));
    }

    [Theory]
    [InlineData("time")]
    [InlineData("status")]
    [InlineData("rate")]
    [InlineData("temperature")]
    [InlineData("health")]
    [InlineData("fullCapacity")]
    [InlineData("cycles")]
    [InlineData("designCapacity")]
    [InlineData("voltage")]
    [InlineData("chemistry")]
    [InlineData("manufacturer")]
    public void S22289_a_kind_holds_in_every_box_in_every_state(string key)
    {
        (BatteryPower Power, BatteryPack? Pack)[] reads =
        [
            (Draining, Pack),
            (Draining, null),
            (Charging, Pack with { RemainingCapacity = 26_600, Rate = 39_900 }),
            (new BatteryPower(true, 100, true, false, null), Pack with { Rate = 0 }),
            (Draining with { Percent = 9, Remaining = TimeSpan.FromMinutes(24) }, Pack with { FullCapacity = 26_800, Cycles = 1_184, TemperatureCelsius = 57 }),
            (new BatteryPower(true, null, false, false, TimeSpan.FromHours(47)), Pack with { DesignCapacity = 170_000, FullCapacity = 166_500, Rate = -114_080 }),
        ];
        var kind = BatteryKinds.Of(key);
        try
        {
            // The walk over every box is one language's; in the longer one only the forms' turns.
            foreach (var locale in new[] { Locale.De, Locale.En })
            {
                Strings.SetLocale(locale);
                foreach (var (power, pack) in reads)
                {
                    var card = BatteryFactRules.Of(locale, kind, new BatteryRead(Now, TimeZoneInfo.Utc) { Said = true, Power = power, PackSaid = true, Pack = pack, Hour = pack is null ? null : Hour() });
                    FactPlans.Hold(card, turns: locale != Locale.En);
                }
            }
        }
        finally
        {
            Strings.SetLocale(Locale.En);
        }
    }

    [Fact]
    public void S22289_the_gauge_holds_in_every_box_in_every_state()
        => Assert.All(new BatteryPack?[] { Pack, null, Pack with { FullCapacity = 26_800 } }, pack => FactPlans.Hold(Card("health", Draining, pack), gauge: true, turns: true));

    [Theory]
    [InlineData("time")]
    [InlineData("status")]
    [InlineData("rate")]
    [InlineData("temperature")]
    public void S22289_a_card_keeps_its_parts_while_its_values_move(string key)
        => FactPlans.Same(
            Card(key, Draining with { Percent = 31, Remaining = new TimeSpan(1, 12, 0) }, Pack with { RemainingCapacity = 9_100, Rate = -8_100, TemperatureCelsius = 18 }, Hour()),
            Card(key, Draining with { Percent = 99, Remaining = new TimeSpan(9, 58, 0) }, Pack with { Rate = -24_600, TemperatureCelsius = 38 }, Hour()),
            text => Regex.Replace(text, "[0-9]+([.,:][0-9]+)?|AM|PM", "#"));

    [Fact]
    public void S2023_a_click_opens_its_settings_page()
        => Assert.All(BatteryKinds.All, kind => Assert.Equal("ms-settings:batterysaver", kind.Opens!.Target(kind.Create())!.Value));
}
