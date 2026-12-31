using Themia.App.Services;
using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Cpu.Tests;

/// <summary>[S-1140] The CPU reading's facts, its size and what it reads.</summary>
public sealed class CpuTests
{
    private static MeterSpan Hour(params double[] values)
    {
        var track = new MeterSpanTrack(MeterTiming.Automatic, 1);
        double[] all = [.. Enumerable.Repeat(values, 3600 / values.Length).SelectMany(v => v)];
        track.Take(all, all.Length);
        return track.Read();
    }

    private static readonly CpuFigures Figures = new(Mhz: 3410, BaseMhz: 2200, Uptime: new TimeSpan(2, 5, 0, 0), Temperature: new CpuTemperature(52, CpuTemperatureSource.ThermalZone));

    [Fact]
    public void S1140_the_facts_are_the_load_and_how_warm_it_runs()
    {
        var facts = CpuMeter.Say(Locale.En, new MeterReading(0.31, "31%", true), Hour(0.2, 0.4), Figures);
        Assert.Equal(("CPU", "31", "%", 0.31), (facts.Title, facts.Figure.Value, facts.Figure.Unit, facts.Share));
        Assert.Equal("52 °C", Assert.Single(facts.Contexts).Text);
        Assert.Equal("Peak 40% in the last hour", facts.Hover);
    }

    [Fact]
    public void S1140_what_is_not_read_is_not_said()
    {
        var facts = CpuMeter.Say(Locale.En, new MeterReading(0.31, "31%", true), MeterSpan.Empty, new CpuFigures());
        Assert.Empty(facts.Contexts);
        Assert.Null(facts.Plot);
        Assert.Equal(["Average 30%"], CpuMeter.Say(Locale.En, new MeterReading(0.31, "31%", true), Hour(0.3), null).Contexts.Select(c => c.Text));
    }

    [Fact]
    public void S1140_it_is_one_card_under_a_title_bar_and_reads_the_processors_figures()
    {
        var sizing = ModuleCatalog.Of(new WidgetId("cpu")).Sizing(new CpuConfig());
        Assert.Empty(sizing.Problems());
        Assert.Equal((300d, 130d), (sizing.Natural.Width, sizing.Natural.Height));
        Assert.True(WidgetStyles.Offers(new WidgetId("cpu")));
        Assert.Contains(FeedKey.Create(SystemSource.Processor), SystemInterests.For(new CpuConfig(), @"C:\").Feeds);
        Assert.DoesNotContain(FeedKey.Create(SystemSource.Processes), SystemInterests.For(new CpuConfig(), @"C:\").Feeds);
    }

    [Fact]
    public void S22610_the_processors_are_read_only_where_the_bars_show_them()
    {
        static bool Reads(CpuConfig config) => SystemInterests.For(config, @"C:\\").Feeds.Contains(FeedKey.Create(SystemSource.CpuCores));
        Assert.False(Reads(new CpuConfig()));
        Assert.True(Reads(new CpuConfig { Processors = true }));
        Assert.True(Reads((CpuConfig)new CpuConfig { Processors = true }.Clone()));
        Assert.False(Reads(new CpuConfig { Processors = true, Style = MeterStyle.Gauge }));
    }

    [Fact]
    public void S22610_each_processors_history_is_kept_while_the_card_is_on_a_view_and_its_time_span_is_a_setting()
    {
        static int Kept(CpuConfig config) => SystemInterests.For(config, @"C:\").Series.Count(s => s.Key.Source == SystemSource.CpuCores);
        Assert.Equal((0, Environment.ProcessorCount), (Kept(new CpuConfig()), Kept(new CpuConfig { Processors = true })));
        Assert.True(SharedSettings.TimeSpan.Holds(new CpuConfig { Processors = true }));
    }

    [Fact]
    public void S1140_the_temperature_is_offered_by_that_name_whichever_source_it_has()
        => Assert.Equal("Temperature", Assert.Single(new CpuConfig().Offered, static m => m.Key == "temperature").Name.Text());

    [Fact]
    public void S1140_windows_counts_are_read_only_for_a_metric_out_of_them_and_before_the_processor()
    {
        static List<SystemSource> Reads(params List<string> metrics) => [.. SystemInterests.For(new CpuConfig { Metrics = metrics }, @"C:\").Feeds.Select(f => f.Source)];
        Assert.DoesNotContain(SystemSource.Performance, Reads("temperature"));
        var both = Reads("threads");
        Assert.True(both.IndexOf(SystemSource.Performance) is >= 0 and var counts && counts < both.IndexOf(SystemSource.Processor));
    }
}
