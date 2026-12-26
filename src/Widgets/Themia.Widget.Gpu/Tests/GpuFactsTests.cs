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
        var track = new MeterSpanTrack(MeterTiming.Automatic, 1);
        double[] all = [.. Enumerable.Repeat(values, 3600 / values.Length).SelectMany(v => v)];
        track.Take(all, all.Length);
        return track.Read();
    }

    private static IEnumerable<string> Context(GpuDetail? detail, MeterWording? average = null) => GpuFacts.Context(Locale.En, detail, average).Select(w => w.Text);

    /// <summary>A text without its figures and its time.</summary>
    private static string Blank(string text) => Regex.Replace(text.Replace('\u202f', ' '), @"now$|at \d+:\d+( [AP]M)?|[\d.,]+", "#");

    private static MeterFacts Load(double share, double low, GpuDetail detail)
        => GpuMeter.Say(Locale.En, "GPU (RTX 4070)", new MeterReading(share, Formatting.Percent(Locale.En, share), true), Hour(low, share), detail);

    [Fact]
    public void S21392_a_card_of_a_size_is_one_form_at_rest_and_at_full_load() => MeterWalk.OneForm(
        Blank,
        Load(0.03, 0.01, Card(used: 300UL << 20, shared: 40UL << 20, celsius: 38, fan: 0)),
        Load(0.31, 0.2, Card()),
        Load(1, 0.5, Card(used: 8 * Gb, shared: 16 * Gb, celsius: 104, fan: 4200)));

    [Fact]
    public void S21392_every_card_says_the_load() => MeterWalk.Keeps(Load(0.14, 0.4, Card()), ("the load", ["14"]));

    [Fact]
    public void S21390_a_live_figure_is_held_at_its_widest()
    {
        var facts = Load(0.03, 0.01, Card(used: 300UL << 20));
        Assert.Equal("888", facts.Figure.Held);
        Assert.Equal("888 °C", facts.Contexts[0].Held);
    }

    [Fact]
    public void S21391_the_line_under_the_load_is_its_temperature_else_how_full_its_memory_is()
    {
        MeterWording average = "Average 25%";
        Assert.Equal(["53 °C"], Context(Card(), average));
        Assert.Equal(["Memory 25%"], Context(Card(celsius: null), average));
        Assert.Equal(["Average 25%"], Context(null, average));
        Assert.Empty(Context(null));
    }

    [Fact]
    public void S21392_the_card_is_the_load_with_what_its_hour_did()
    {
        var facts = GpuMeter.Say(Locale.En, "GPU (RTX 4070)", new MeterReading(0.14, "14%", true), Hour(0.1, 0.4), Card());
        Assert.Equal(("GPU (RTX 4070)", "14", "%", 0.14), (facts.Title, facts.Figure.Value, facts.Figure.Unit, facts.Share));
        Assert.Equal(["GPU"], facts.ShortTitles);
        Assert.Equal("Peak 40% in the last hour", facts.Hover);
        Assert.Equal(1, facts.Plot!.Top);

        // The first second: the figure alone.
        var first = GpuMeter.Say(Locale.En, "GPU", new MeterReading(0.14, "14%", true), MeterSpan.Empty, null);
        Assert.Empty(first.Contexts);
        Assert.Empty(first.ShortTitles);
        Assert.Null(first.Plot);
    }

    [Fact]
    public void S21392_a_missing_adapter_says_so_in_the_room_it_has_and_a_first_read_that_it_reads()
    {
        var gone = new GpuMeter().SayMissing(new(MeterReading.Missing("No graphics adapter to read"), [], Now));
        Assert.Equal(["No graphics adapter to read", "No adapter"], gone.Contexts.Select(c => c.Text));
        Assert.True(gone.Bare);
        Assert.Equal("--", gone.Figure.Value);
        Assert.Single(new GpuMeter().SayMissing(new(new GpuMeter().Waiting, [], Now)).Contexts);
    }
}
