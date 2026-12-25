using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-14602] [S-14604] [S-21960] [S-21970] [S-21973] The single metric's rules around its card: styles, sizes, spans, the plainest record.</summary>
public sealed class MetricRulesTests
{
    private sealed class Probe(FactClass kind, MetricHours? hours = null) : MetricConfig, IMetricSpan
    {
        private MetricKind? _kind;

        protected override MetricKind Metric => _kind ??= new MetricKind("probe", "probe", "", kind, default, default, default, [], () => new Probe(kind, hours)) { Hours = hours };

        public int Span { get; set; }

        public MetricKind OwnKind => Metric;

        public override WidgetConfig Clone() => new Probe(kind, hours) { Span = Span };
    }

    private sealed class Share : MetricConfig, IMetricStyle
    {
        private MetricKind? _kind;

        protected override MetricKind Metric => _kind ??= new MetricKind("share", "share", "", FactClass.Live, default, default, default, [], () => new Share());

        public MeterStyle Style { get; set; }

        public MetricKind OwnKind => Metric;

        public override WidgetConfig Clone() => new Share { Style = Style };
    }

    private static readonly MetricKind Kind = new Probe(FactClass.Live).OwnKind;

    [Fact]
    public void S21970_a_metric_is_the_card_and_a_share_of_a_fixed_whole_the_gauge_too()
    {
        Assert.False(typeof(IStyled).IsAssignableFrom(typeof(Probe)));
        Assert.False(new Probe(FactClass.Live).OwnKind.Gauge);
        Assert.True(new Share().OwnKind.Gauge);
        Assert.Equal(["bars", "gauge", "bar"], ((IStyled)new Share()).Styles.Select(s => s.Name));
        Assert.True(MetricRules.IsGauge(new Share { Style = MeterStyle.Gauge }));
        Assert.False(MetricRules.IsGauge(new Share()));
    }

    [Fact]
    public void S21960_its_natural_size_is_its_class_s_and_every_box_is_allowed()
    {
        Assert.Equal((300, 60), Natural(new Probe(FactClass.Live)));
        Assert.Equal((300, 30), Natural(new Probe(FactClass.Moment)));
        Assert.Equal((300, 30), Natural(new Probe(FactClass.Constant)));
        Assert.Equal((160, 130), Natural(new Share { Style = MeterStyle.Gauge }));

        static (double, double) Natural(WidgetConfig config) => (MetricRules.SizingOf(config).Natural.Width, MetricRules.SizingOf(config).Natural.Height);
    }

    [Fact]
    public void S21973_a_span_is_the_kind_s_own_until_one_is_chosen_and_one_not_offered_the_nearest_loudly()
    {
        Assert.Equal((24, 48, 12), (MetricHours.Weather.Of(0, false), MetricHours.Weather.Of(0, true), MetricHours.Weather.Of(12, true)));
        Assert.Equal(96, MetricHours.Air.Of(0, false));

        var config = new Probe(FactClass.Live, hours: MetricHours.Weather) { Span = 96 };
        Assert.NotNull(MetricRules.RepairSpan(config, "probe"));
        Assert.Equal(48, config.Span);
        Assert.Null(MetricRules.RepairSpan(config, "probe"));

        var none = new Probe(FactClass.Live) { Span = 24 };
        Assert.NotNull(MetricRules.RepairSpan(none, "probe"));
        Assert.Equal(0, none.Span);
    }

    [Fact]
    public void S14602_a_value_not_sent_is_no_figure()
    {
        Assert.NotNull(MetricRules.Plain(Kind, "—").Off);
        Assert.Equal("--", MetricRules.Plain(Kind, "—").Figures[0].Text);
        var read = MetricRules.Plain(Kind, "64 °C");
        Assert.Null(read.Off);
        Assert.Equal(("64 °C", FigureKind.Number), (read.Figures[0].Text, read.Kind));
        Assert.Equal(FigureKind.Text, MetricRules.Plain(Kind, "Li-ion").Kind);
    }

    [Fact]
    public void S14604_a_sheet_s_fact_is_its_metric_and_one_not_read_or_absent_says_why()
    {
        var sheet = new DetailSheet(null, null, [new DetailFact("Probe", "12 GB", Key: "probe"), new DetailFact("Other", "1", Key: "other")], [], Note: "the note");
        Assert.Equal("12 GB", MetricRules.Plain(Kind, sheet).Figures[0].Text);
        var none = MetricRules.Plain(Kind, sheet with { Facts = [] });
        Assert.Equal(("--", "the note"), (none.Figures[0].Text, none.Off!.Single().Ways[0]));
        Assert.NotNull(MetricRules.Plain(Kind, sheet with { Absent = true }).Off);
    }

    [Fact]
    public void S14706_the_families_sources_are_their_own_widgets_targets()
    {
        var any = new Probe(FactClass.Live);
        Assert.Equal(System.IO.Path.Combine(Environment.SystemDirectory, "Taskmgr.exe"), MetricOpens.TaskManager.Target(any)!.Value);
        Assert.Equal("ms-settings:network-status", MetricOpens.Network.Target(any)!.Value);
        Assert.Equal("ms-settings:batterysaver", MetricOpens.Battery.Target(any)!.Value);

        // A place's page needs the place; a drive's needs a drive config.
        Assert.Null(MetricOpens.Weather.Target(any));
        Assert.Null(MetricOpens.Drive.Target(any));
        Assert.All(new[] { MetricOpens.TaskManager, MetricOpens.Network, MetricOpens.Battery, MetricOpens.Weather, MetricOpens.Drive },
            open => Assert.False(string.IsNullOrWhiteSpace(open.Label.Text())));
    }
}
