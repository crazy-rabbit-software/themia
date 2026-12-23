using System.Text.Json;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.SystemData;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// The host's meter rules a meter widget is the example of ([S-1120] the spans, [S-2503] the one
/// cadence, [S-6310] [S-6318] what the hub reads for a style): they need the meters' configs, which are
/// their modules', so they run here, beside every module. Moved from Core's MeterFrameworkTests,
/// MeterStylesTests and CoreGraphsTests, unchanged in what they assert.
/// </summary>
public sealed class MeterHostTests
{
    [Fact]
    public void S2503_a_stored_cadence_is_not_a_setting()
    {
        var cpu = (CpuConfig)ConfigJson.Read("Cpu", """{ "kind": "cpu", "intervalSeconds": 300 }""");

        Assert.Empty(cpu.Repair());
        Assert.Null(typeof(ReadingConfig).GetProperty("IntervalSeconds"));
    }

    [Fact]
    public void S1120_clone_carries_the_shared_settings()
    {
        var ping = new Themia.Widget.PingFacts.PingAverageConfig { Window = 180, Host = "example.com" };
        var copy = (Themia.Widget.PingFacts.PingAverageConfig)ping.Clone();

        Assert.Equal((180, "example.com"), (copy.Window, copy.Host));
    }
}
