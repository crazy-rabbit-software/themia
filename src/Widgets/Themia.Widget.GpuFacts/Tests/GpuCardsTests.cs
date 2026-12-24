using System.Text.RegularExpressions;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.GpuFacts.Tests;

/// <summary>[S-22242]..[S-22245] What each GPU fact says: its record at every edge, held by the one card in every box.</summary>
[Collection(GlobalLocaleCollection.Name)]
public sealed class GpuCardsTests
{
    private const ulong Gb = 1UL << 30;

    private static GpuDetail Detail(double? load = 14, double usedGb = 2.2, ulong totalGb = 8, double? celsius = 53, double? rpm = 2150, double? core = 1605, double? memory = 8001, ulong? shared = 214UL << 20, string name = "NVIDIA GeForce RTX 4070 Laptop GPU")
        => new(name, load, (ulong)(usedGb * Gb), totalGb * Gb, shared, 16 * Gb, new GpuSensors(celsius, rpm, core, memory));

    private static MeterSpan Hour(int points = 3600)
    {
        var track = new MeterSpanTrack(3600, 1);
        track.Take([.. Enumerable.Range(0, points).Select(i => 0.1 + (0.4 * i / points))], points);
        return track.Read();
    }

    private static FactCard Card(string key, GpuDetail? detail = null, bool several = false, MeterSpan? load = null) => GpuCards.Of(Locale.En, key, detail ?? Detail(), several, load);

    private static string[] Said(IEnumerable<FactWords> words) => [.. words.Select(w => w.ToString())];

    private static string[] Rows(FactCard card) => [.. card.Rows.Select(r => $"{r.Row.Name}: {r.Row.Values[0].Text}")];

    public static TheoryData<string> Keys() => [.. GpuKinds.All.Select(k => k.Key)];

    [Fact]
    public void S22242_the_sample_s_records()
    {
        var memory = Card("dedicated");
        Assert.Equal(["2.2 of 8 GB", "2.2 GB"], memory.Figures.Select(f => f.Text));
        Assert.Equal(["5.8 GB free", "RTX 4070 Laptop GPU|RTX 4070"], Said(memory.Context));
        Assert.Equal(["GPU load: 14%", "GPU temperature: 53 °C", "Shared memory: 0.21 of 16 GB"], Rows(memory));
        var rail = Assert.IsType<FactRail>(memory.Picture);
        Assert.Equal(("27% used", (string?)null), (rail.Left!.ToString(), rail.Right?.ToString()));

        var shared = Card("shared");
        Assert.Equal(["0.21 of 16 GB", "214 MB"], shared.Figures.Select(f => f.Text));
        Assert.Equal("0.21", shared.Dot!.Text);
        Assert.Equal(["16 GB free", "part of the PC's memory|PC memory"], Said(shared.Context));
        Assert.Equal(["GPU memory: 2.2 of 8 GB", "GPU load: 14%"], Rows(shared));

        var temperature = Card("temperature");
        Assert.Equal(("53 °C", "Normal", (string?)null), (temperature.Figures[0].Text, temperature.Level!.Word, temperature.Note?.ToString()));
        Assert.Equal(["GPU load 14%|load 14%", "fan 2,150 RPM"], Said(temperature.Context));
        Assert.Equal(["GPU clock: 1,605 MHz", "GPU memory: 2.2 of 8 GB"], Rows(temperature));

        var fan = Card("fan");
        Assert.Equal(("2,150 RPM", (FactFigure?)null, GpuKinds.Of("fan").Glyph, "load 14%"), (fan.Figures[0].Text, fan.Dot, fan.Glyph, fan.Note!.ToString()));
        Assert.Equal(["GPU at 53 °C|GPU 53 °C"], Said(fan.Context));

        var clock = Card("clock");
        Assert.Equal(("1,605 MHz", "1.6 GHz", "1.6"), (clock.Figures[0].Text, clock.ShortFigures[0].Text, clock.Dot!.Text));
        Assert.Equal(["GPU load: 14%", "Memory clock: 8,001 MHz", "Fan: 2,150 RPM"], Rows(clock));

        var memoryClock = Card("memoryClock");
        Assert.Equal((FactClass.Constant, "8,001 MHz"), (memoryClock.Class, memoryClock.Figures[0].Text));
        Assert.Equal(["2.2 of 8 GB used|2.2 GB used", "GPU load 14%|load 14%"], Said(memoryClock.Context));
        Assert.Null(memoryClock.Picture);
    }

    [Theory]
    [InlineData(5.5, null, null)]
    [InlineData(5.6, "Tight", ColourRole.Caution)]
    [InlineData(7.2, "Nearly full", ColourRole.Critical)]
    public void S22242_its_own_memory_is_judged_by_the_one_table(double used, string? word, ColourRole? colour)
    {
        var level = Card("dedicated", Detail(usedGb: used)).Level;
        Assert.Equal((word, colour, colour == ColourRole.Critical ? "Full" : null), (level?.Word, level?.Colour, level?.Short));
        Assert.Null(Card("shared", Detail(shared: 15 * Gb)).Level);
    }

    [Theory]
    [InlineData(79, "Normal", null)]
    [InlineData(80, "Warm", ColourRole.Caution)]
    [InlineData(90, "Hot", ColourRole.Critical)]
    public void S22242_a_temperature_is_judged_by_the_table_and_its_marks_are_the_levels(double celsius, string word, ColourRole? colour)
    {
        var card = Card("temperature", Detail(celsius: celsius));
        Assert.Equal((word, colour), (card.Level!.Word, card.Level.Colour));
        var scale = Assert.IsType<FactScale>(card.Picture);
        Assert.Equal((20, 105, "20 °C", new FactStop(80, "warm 80"), new FactStop(90, "90 hot")), (scale.Low, scale.High, scale.Start, scale.First, scale.Second));
    }

    [Fact]
    public void S22242_the_driver_s_own_limits_move_the_marks_and_the_word_together()
    {
        var detail = Detail(celsius: 88);
        var card = Card("temperature", detail with { Sensors = detail.Sensors with { Limits = (87, 95) } });
        var scale = Assert.IsType<FactScale>(card.Picture);
        Assert.Equal((87, 95, 110, "Warm"), (scale.First.At, scale.Second.At, scale.High, card.Level!.Word));
    }

    [Fact]
    public void S22242_a_fan_that_stands_is_off()
    {
        var card = Card("fan", Detail(rpm: 0));
        Assert.Equal(("Off", FigureKind.Text, (FactFigure?)null), (card.Figures[0].Text, card.Kind, card.Dot));
        Assert.All(card.Figures[0].Held, held => Assert.Equal("Off", held.Text));
        Assert.Null(card.Glyph);
        Assert.Contains("fan off", Said(Card("temperature", Detail(rpm: 0)).Context));
        Assert.Contains("Fan: Off", Rows(Card("clock", Detail(rpm: 0))));
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void S22243_a_fact_the_driver_does_not_report_says_so_and_whose_it_is(string key)
    {
        var detail = new GpuDetail("AMD Radeon RX 7800", null, null, 8 * Gb, null, 16 * Gb, default);
        var card = Card(key, detail);
        Assert.Equal("--", card.Figures[0].Text);
        Assert.Equal(["Not reported", "Radeon RX 7800"], Said(card.Off!));
        FactPlans.Hold(card);
    }

    [Fact]
    public void S22243_an_integrated_adapter_has_no_memory_of_its_own_and_its_shared_memory_says_so()
    {
        var detail = Detail(totalGb: 0);
        Assert.Equal(["none of its own|integrated", "it uses the PC's memory|uses PC memory"], Said(Card("dedicated", detail).Off!));
        var shared = Card("shared", detail);
        Assert.Equal(["GPU memory, shared", "GPU shared"], shared.Names);
        Assert.Equal(["16 GB free", "this GPU has none of its own|none of its own|integrated"], Said(shared.Context));
        Assert.DoesNotContain(Rows(shared), r => r.StartsWith("GPU memory", StringComparison.Ordinal));
        FactPlans.Hold(shared);
    }

    [Fact]
    public void S22242_a_load_not_read_yet_is_said_nowhere()
    {
        foreach (var kind in GpuKinds.All)
        {
            var card = Card(kind.Key, Detail(load: null));
            Assert.Null(card.Note);
            Assert.DoesNotContain(card.Context, w => w.ToString().Contains("load", StringComparison.Ordinal));
            Assert.DoesNotContain(Rows(card), r => r.StartsWith("GPU load", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void S22242_with_several_adapters_every_card_says_whose_fact_it_is()
        => Assert.All(GpuKinds.All, kind => Assert.Single(Said(Card(kind.Key, several: true).Context), "RTX 4070 Laptop GPU|RTX 4070"));

    [Fact]
    public void S22244_the_load_s_graph_stands_under_what_moves_with_it_and_says_whose_line_it_is()
    {
        foreach (var key in new[] { "temperature", "fan", "clock" })
        {
            Assert.Null(Card(key).Graph);
            Assert.Null(Card(key, load: MeterSpan.Empty).Graph);
            var graph = Assert.IsType<FactHistory>(Card(key, load: Hour()).Graph);
            Assert.True(graph.Other);
            Assert.Equal((1.0, "GPU load, last hour", "Peak 50%"), (graph.Plot.Top!.Value, graph.Label, graph.Peak!.ToString()));
        }

        Assert.Equal("GPU load, last 12m", Assert.IsType<FactHistory>(Card("fan", load: Hour(720)).Graph).Label);
        Assert.All(new[] { "dedicated", "shared", "memoryClock" }, key => Assert.Null(Card(key, load: Hour()).Graph));
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void S22244_the_head_and_the_picture_stay_when_the_load_s_hour_comes(string key)
    {
        var (waiting, read) = (Card(key), Card(key, load: Hour()));
        Assert.Equal(GpuCards.Loads(key) ? FactAwaits.OtherGraph : FactAwaits.None, waiting.Awaits);
        foreach (var (width, height) in new[] { (300.0, 200.0), (400.0, 300.0), (600.0, 300.0), (160.0, 260.0) })
        {
            var rest = FactPlans.Of(read, width, height).Parts.Where(p => p.Spot is not (FactSpot.Graph or FactSpot.Rows)).Select(p => (p.Spot, p.Box));
            Assert.Equal(rest, FactPlans.Of(waiting, width, height).Parts.Where(p => p.Spot != FactSpot.Rows).Select(p => (p.Spot, p.Box)));
        }
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void S22245_every_record_holds_in_every_box(string key)
    {
        FactPlans.Hold(Card(key, load: Hour()));
        FactPlans.Hold(Card(key, Detail(load: 100, usedGb: 23.6, totalGb: 24, celsius: 101, rpm: 0, core: 300, name: "NVIDIA RTX PRO 6000 Blackwell Max-Q Workstation Edition"), several: true, load: Hour(60)));
        FactPlans.Hold(GpuCards.NoAdapter(Locale.En, key));
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void S22247_no_card_follows_the_width_of_its_values(string key)
    {
        // A narrow scale names the level the value is nearer to [S-21965]: which of the two is not compared, that one stands is.
        static string Plain(string text) => Regex.Replace(Regex.Replace(Regex.Replace(text, @"\d[\d.,]*k?( [KMGT]B)?|^[KMGT]B$", "#"), "Normal|Warm|Hot", "W"), "^(warm #|# hot)$", "level");
        var (quiet, busy) = (Detail(load: 2, usedGb: 1.5, celsius: 45, rpm: 850, core: 300, memory: 800, shared: 9UL << 20), Detail(load: 100, usedGb: 5.4, celsius: 100, rpm: 4850, core: 2850, memory: 12001));
        FactPlans.Same(Card(key, quiet, load: Hour()), Card(key, busy, load: Hour()), Plain);
        if (key == "dedicated")
        {
            FactPlans.Same(Card(key, Detail(usedGb: 0.3)), Card(key, Detail(usedGb: 5.4)), Plain);
        }
    }

    [Fact]
    public void S22245_every_figure_is_the_formatter_s_in_another_language_too()
    {
        var locale = Locale.De;
        FactCard Of(string key) => GpuCards.Of(locale, key, Detail());
        Assert.Equal(CpuDetailRules.Celsius(locale, 53), Of("temperature").Figures[0].Text);
        Assert.Equal(GpuDetailRules.Megahertz(locale, 1605), Of("clock").Figures[0].Text);
        Assert.Contains(Formatting.Percent(locale, 0.14), Of("fan").Note!.ToString(), StringComparison.Ordinal);
        Assert.Contains(Formatting.BytesOf(locale, 2.2 * Gb, 8.0 * Gb).Whole, Of("dedicated").Figures[0].Text, StringComparison.Ordinal);
    }
}
