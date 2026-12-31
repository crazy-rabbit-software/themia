using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-20965] The config every system meter shares.</summary>
public sealed class MeterConfigTests
{
    [Fact]
    public void S20965_a_stored_span_none_offered_becomes_the_nearest_and_is_said()
    {
        var meters = ModuleCatalog.Widgets.Select(w => w.CreateDefault()).OfType<MeterConfig>().ToList();
        Assert.NotEmpty(meters);
        Assert.All(meters, config =>
        {
            config.TimeSpanSeconds = 77;
            Assert.Contains("77 s", Assert.Single(config.Repair()), StringComparison.Ordinal);
            Assert.Equal(60, config.TimeSpanSeconds);
            Assert.Empty(config.Repair());
        });
    }

    /// <summary>[S-24835] The meters with metrics to add: each is one it can show, kept by its key, copied, and read by the hub before it is shown.</summary>
    [Fact]
    public void S24835_every_system_meter_offers_metrics_keeps_the_picked_and_drops_what_it_has_not()
    {
        var offering = new List<string>();
        foreach (var config in ModuleCatalog.Widgets.Select(w => w.CreateDefault()).OfType<MeterConfig>().Where(c => c.Offered.Count > 0))
        {
            offering.Add(config.Kind.Value);
            Assert.Empty(config.Metrics);
            Assert.Equal(config.Offered.Count, config.Offered.Select(m => m.Key).Distinct().Count());
            var last = config.Offered[^1].Key;

            // [S-24889] In the order they were put in, not the kind's.
            config.Metrics = [last, config.Offered[0].Key];
            Assert.Equal([last, config.Offered[0].Key], config.Shown.Select(m => m.Key));
            var copy = (MeterConfig)config.Clone();
            copy.Metrics.Remove(last);
            Assert.Equal((2, 1), (config.Shown.Count, copy.Shown.Count));

            config.Metrics.AddRange(["none of its own", last]);
            Assert.Contains("2 of its metrics", Assert.Single(config.Repair()), StringComparison.Ordinal);
            Assert.Equal(2, config.Metrics.Count);
            Assert.Empty(config.Repair());
        }

        Assert.Equal(["battery", "cpu", "disk", "diskRead", "diskWrite", "gpu", "memory", "network", "networkDownload", "networkUpload", "ping"], offering.Order(StringComparer.Ordinal));
    }

    /// <summary>[S-24890] What a kind reads itself is a metric as any other: on the card and in the title bar, where it stands alone until something is chosen.</summary>
    [Fact]
    public void S24890_every_system_meters_own_reading_can_be_chosen_too()
    {
        foreach (var config in ModuleCatalog.Widgets.Select(w => w.CreateDefault()).OfType<MeterConfig>())
        {
            var own = config.Readings.Select(m => m.Key).ToList();
            Assert.Equal(config.Kind.Value is "network" or "disk" ? 2 : 1, own.Count);
            Assert.Equal(config.Choices.Count, config.Choices.Select(m => m.Key).Distinct().Count());
            Assert.Equal(own, config.InHead.Select(m => m.Key));
            Assert.Empty(config.Said);

            config.Metrics = [.. own];
            config.HeadMetrics = [];
            Assert.Empty(config.Repair());
            Assert.Equal(own, config.Shown.Select(m => m.Key));

            // Emptied is not "never chosen": the title bar then says the name alone.
            Assert.Empty(((MeterConfig)config.Clone()).InHead);

            // The hub is asked for what is beside the readings alone.
            Assert.Empty(config.Said);
            config.HeadMetrics = [config.Offered[0].Key, "none of its own"];
            Assert.Single(config.Repair());
            Assert.Equal([config.Offered[0].Key], config.Said.Select(m => m.Key));
        }
    }

    /// <summary>What is on the card and in the title bar stands in the user's order, each on its own; a title bar never touched says the kind's own readings, one with none switched on nothing.</summary>
    [Fact]
    public void S24888_S24889_the_metrics_stand_in_the_users_order_on_the_card_and_in_the_title_bar()
    {
        static string[] Keys(IReadOnlyList<MeterMetric> metrics) => [.. metrics.Select(static m => m.Key)];
        var config = new CpuConfig { Metrics = ["processes", "load", "speed"] };
        Assert.Equal(["processes", "load", "speed"], Keys(config.Shown));
        Assert.Equal(["load"], Keys(config.InHead));

        config.HeadMetrics = ["speed", "none", "processes", "speed"];
        Assert.NotEmpty(config.Repair());
        var copy = (CpuConfig)config.Clone();
        Assert.Equal(["speed", "processes"], Keys(copy.InHead));
        Assert.Equal(["processes", "load", "speed"], Keys(copy.Shown));
        Assert.Equal(["processes", "speed"], Keys(copy.Said));

        copy.HeadMetrics = [];
        Assert.Empty(copy.Repair());
        Assert.Empty(copy.InHead);
    }

    [Fact]
    public void S24221_a_meter_starts_on_automatic_and_a_chosen_time_is_in_force_only_while_a_course_of_it_is_drawn()
    {
        foreach (var config in ModuleCatalog.Widgets.Select(w => w.CreateDefault()).OfType<MeterConfig>())
        {
            Assert.Equal((config.Kind, MeterTiming.Automatic), (config.Kind, config.TimeSpanSeconds));
            Assert.Empty(config.Repair());
            config.TimeSpanSeconds = 300;
            foreach (var style in Enum.GetValues<MeterStyle>())
            {
                config.Style = style;
                Assert.Equal((config.Kind, style, ((IGraphLook)config).DrawsGraph), (config.Kind, style, SharedSettings.TimeSpan.Holds(config)));
                Assert.Equal((config.Kind, style, ((IGraphLook)config).DrawsGraph ? 300 : MeterTiming.Automatic), (config.Kind, style, ((ITimeSpan)config).SpanInForce));
            }
        }
    }
}
