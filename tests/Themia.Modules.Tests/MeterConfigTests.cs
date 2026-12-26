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
