using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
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
            config.Show(last, true);
            config.Show(config.Offered[0].Key, true);
            Assert.Equal([config.Offered[0].Key, last], config.Shown.Select(m => m.Key));
            var copy = (MeterConfig)config.Clone();
            copy.Show(last, false);
            Assert.Equal((2, 1), (config.Shown.Count, copy.Shown.Count));

            config.Metrics.AddRange(["none of its own", last]);
            Assert.Contains("2 of its metrics", Assert.Single(config.Repair()), StringComparison.Ordinal);
            Assert.Equal(2, config.Metrics.Count);
            Assert.Empty(config.Repair());
        }

        Assert.Equal(["battery", "cpu", "disk", "diskRead", "diskWrite", "gpu", "memory", "network", "networkDownload", "networkUpload", "ping"], offering.Order(StringComparer.Ordinal));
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
