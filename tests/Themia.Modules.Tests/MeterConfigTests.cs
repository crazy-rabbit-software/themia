using Themia.Core.Model;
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
            config.SpanSeconds = 77;
            Assert.Contains("77 s", Assert.Single(config.Repair()), StringComparison.Ordinal);
            Assert.Equal(60, config.SpanSeconds);
            Assert.Empty(config.Repair());
        });
    }
}
