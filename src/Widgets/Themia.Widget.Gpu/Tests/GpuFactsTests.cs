using System.Text.RegularExpressions;
using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Gpu.Tests;

/// <summary>[S-21390] [S-21391] [S-21392] What the GPU card says, each fact only where the driver reports it.</summary>
public sealed class GpuFactsTests
{
    private const ulong Gb = 1UL << 30;

    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 40, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 23)));

    private static GpuDetail Card(ulong? used = 2 * Gb, ulong total = 8 * Gb, ulong? shared = 214UL << 20, double? celsius = 53, double? fan = 2150)
        => new("NVIDIA GeForce RTX 4070 Laptop GPU", 14, used, total, shared, 16 * Gb, new GpuSensors(celsius, fan, 1605, 8001));

    private static MeterSpan Hour(params double[] values)
    {
        var track = new MeterSpanTrack(3600, 1);
        double[] all = [.. Enumerable.Repeat(values, 3600 / values.Length).SelectMany(v => v)];
        track.Take(all, all.Length);
        return track.Read();
    }

    private static IEnumerable<(string, string)> Rows(GpuDetail? detail) => GpuFacts.Rows(Locale.En, detail, MeterSpan.Empty).Select(r => (r.Fact.Name, r.Fact.Values.Single().Text));

    private static IEnumerable<string> Context(GpuDetail? detail, MeterWording? average = null) => GpuFacts.Context(Locale.En, detail, average).Select(w => w.Text);

    /// <summary>A text without its figures and its time.</summary>
    private static string Blank(string text) => Regex.Replace(text.Replace('\u202f', ' '), @"now$|at \d+:\d+( [AP]M)?|[\d.,]+", "#");

    private static MeterFacts Load(double share, double low, GpuDetail detail)
        => GpuMeter.Say(Locale.En, "GPU (RTX 4070)", new MeterReading(share, Formatting.Percent(Locale.En, share), true), Hour(low, share), detail, Now);

    [Fact]
    public void S21392_a_card_of_a_size_is_one_form_at_rest_and_at_full_load() => MeterWalk.OneForm(
        Blank,
        Load(0.03, 0.01, Card(used: 300UL << 20, shared: 40UL << 20, celsius: 38, fan: 0)),
        Load(0.31, 0.2, Card()),
        Load(1, 0.5, Card(used: 8 * Gb, shared: 16 * Gb, celsius: 104, fan: 4200)));

    [Fact]
    public void S21392_a_larger_card_says_all_a_smaller_one_does() => MeterWalk.NeverLess(
        Load(0.14, 0.4, Card()) with { LegendStart = "Last hour" },
        ("the load", ["14"]), ("its unit", ["%"]), ("the memory", ["2.0 of 8 GB"]), ("how full the memory is", ["emory"]), ("the temperature", ["53 °C"]), ("the average", ["verage"]), ("the peak", ["Peak"]), ("the span", ["ast hour"]));

    [Fact]
    public void S21390_a_live_figure_is_held_at_its_widest()
    {
        var facts = Load(0.03, 0.01, Card(used: 300UL << 20));
        Assert.Equal("888", facts.Figure.Held);
        Assert.Equal(["8.88 of 8 GB", "888 °C", "8.88 of 88 GB", "8,888 RPM"], facts.Rows.Select(r => r.Held));
        Assert.Equal("8.88 of 8 GB memory, 888 °C", facts.Contexts[0].Held);
    }

    [Fact]
    public void S21390_the_facts_stand_in_the_order_a_larger_card_adds_them()
    {
        Assert.Equal([("Memory", "2.0 of 8 GB"), ("Temperature", "53 °C"), ("Shared memory", "0.21 of 16 GB"), ("Fan", "2,150 RPM")], Rows(Card()));
        var rows = GpuFacts.Rows(Locale.En, Card(), MeterSpan.Empty);
        Assert.Equal([0.25, null, 214.0 / (16 * 1024), null], rows.Select(r => r.Fact.Share));
        Assert.Equal(["Shared"], rows[2].Fact.Shorter);
    }

    [Fact]
    public void S21390_what_is_not_read_has_no_row()
    {
        Assert.Equal(["Memory", "Shared memory"], Rows(Card(celsius: null, fan: null)).Select(r => r.Item1));
        Assert.Equal(["Temperature", "Fan"], Rows(Card(used: null, shared: null)).Select(r => r.Item1));
        Assert.Empty(Rows(Card(used: null, shared: null, celsius: null, fan: null)));
        Assert.Empty(Rows(null));

        // A fan standing still is a reading.
        Assert.Contains(("Fan", "0 RPM"), Rows(Card(fan: 0)));
    }

    [Fact]
    public void S21390_an_integrated_adapters_shared_memory_is_its_memory_and_is_said_once()
        => Assert.Equal([("Memory", "1.0 of 16 GB"), ("Temperature", "53 °C")], Rows(Card(used: null, total: 0, shared: Gb, fan: null)));

    [Fact]
    public void S21391_the_line_under_the_load_is_its_memory_and_its_temperature_each_where_read()
    {
        MeterWording average = "Average 25%";
        Assert.Equal(["2.0 of 8 GB memory, 53 °C", "2.0 of 8 GB memory", "Memory 25%"], Context(Card(), average));
        Assert.Equal(["2.0 of 8 GB memory", "Memory 25%"], Context(Card(celsius: null), average));
        Assert.Equal(["Average 25%, 53 °C", "Average 25%"], Context(Card(used: null), average));
        Assert.Equal(["Average 25%"], Context(null, average));
        Assert.Equal([false, false, true], GpuFacts.Context(Locale.En, Card(), average).Select(w => w.LastResort));
        Assert.Empty(Context(null));
    }

    [Fact]
    public void S21392_the_card_is_the_load_with_what_its_hour_did()
    {
        var facts = GpuMeter.Say(Locale.En, "GPU (RTX 4070)", new MeterReading(0.14, "14%", true), Hour(0.1, 0.4), Card(), Now);
        Assert.Equal(("GPU (RTX 4070)", "14", "%", 0.14), (facts.Title, facts.Figure.Value, facts.Figure.Unit, facts.Share));
        Assert.Equal(["GPU"], facts.ShortTitles);
        Assert.Equal(["53 °C, average 25%", "53 °C"], facts.Rows[0].Line!.Select(w => w.Text));
        Assert.Equal("888 °C, average 100%", facts.Rows[0].Line![0].Held);
        Assert.Equal(["Average 25% in the last hour", "Average 25% in 1h", "Average 25%"], facts.Rows[1].Line!.Select(w => w.Text));
        Assert.All(facts.Rows.Skip(2), r => Assert.Null(r.Line));
        Assert.Equal(("Peak 40% in the last hour", "Peak 40%"), (facts.Asides[0].Text, facts.Asides[^1].Text));
        Assert.Equal(1, facts.Plot!.Top);
        Assert.True(facts.TwoRowsEarly);
        Assert.Empty(facts.Programs);

        // The first second: the figure alone.
        var first = GpuMeter.Say(Locale.En, "GPU", new MeterReading(0.14, "14%", true), MeterSpan.Empty, null, Now);
        Assert.Empty(first.Contexts);
        Assert.Equal(["53 °C"], GpuFacts.Rows(Locale.En, Card(), MeterSpan.Empty)[0].Line!.Select(w => w.Text));
        Assert.Equal("Average 25% in the last hour", GpuFacts.Rows(Locale.En, Card(celsius: null), Hour(0.1, 0.4))[0].Line![0].Text);
        Assert.Empty(first.ShortTitles);
        Assert.Null(first.Plot);
    }

    [Fact]
    public void S21392_a_missing_adapter_says_so_in_the_room_it_has_and_a_first_read_that_it_reads()
    {
        var gone = new GpuMeter().SayMissing(new(MeterReading.Missing("No graphics adapter to read"), [], [], Now));
        Assert.Equal(["No graphics adapter to read", "No adapter"], gone.Contexts.Select(c => c.Text));
        Assert.True(gone.Bare);
        Assert.Equal("--", gone.Figure.Value);
        Assert.Single(new GpuMeter().SayMissing(new(new GpuMeter().Waiting, [], [], Now)).Contexts);
    }
}
