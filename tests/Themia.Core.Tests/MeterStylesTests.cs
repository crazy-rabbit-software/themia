using System.Text.Json;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>The CPU, memory and GPU meters' styles ([S-6300]..[S-6322]) and the shared gauge, bar and tile rules.</summary>
public sealed class MeterStylesTests
{
    // ---- the styles themselves -----------------------------------------------------------------

    // ---- [S-6301] shades -------------------------------------------------------------------------

    // ---- [S-6303] [S-6304] [S-6305] bars and tiles -----------------------------------------------

    // ---- [S-6322] GPU engines ------------------------------------------------------------------

    private const string Luid = "luid_0x00000000_0x0000d1f2";

    [Theory]
    [InlineData("pid_1_luid_0x00000000_0x0000d1f2_phys_0_eng_0_engtype_3D", GpuEngineKind.ThreeD)]
    [InlineData("pid_1_luid_0x00000000_0x0000d1f2_phys_0_eng_2_engtype_Copy", GpuEngineKind.Copy)]
    [InlineData("pid_1_luid_0x00000000_0x0000d1f2_phys_0_eng_5_engtype_VideoEncode", GpuEngineKind.VideoEncode)]
    [InlineData("pid_1_luid_0x00000000_0x0000d1f2_phys_0_eng_4_engtype_VideoDecode", GpuEngineKind.VideoDecode)]
    [InlineData("pid_1_luid_0x00000000_0x0000d1f2_phys_0_eng_4_engtype_videodecode", GpuEngineKind.VideoDecode)]
    public void S6322_an_engine_instance_names_its_type(string instance, GpuEngineKind kind)
        => Assert.Equal(kind, GpuRules.EngineKindOf(instance));

    [Theory]
    [InlineData("pid_1_luid_0x00000000_0x0000d1f2_phys_0_eng_7_engtype_Compute_0")]
    [InlineData("pid_1_luid_0x00000000_0x0000d1f2_phys_0_eng_8_engtype_VideoProcessing")]
    [InlineData("pid_1_luid_0x00000000_0x0000d1f2_phys_0_eng_8")]
    [InlineData("")]
    public void S6322_other_engine_types_are_not_drawn(string instance)
        => Assert.Null(GpuRules.EngineKindOf(instance));

    [Fact]
    public void S6322_each_type_is_its_busiest_engine_summed_across_processes_on_its_own_adapter()
    {
        var loads = Loads(
        [
            ($"pid_1_{Luid}_phys_0_eng_0_engtype_3D", 30),
            ($"pid_2_{Luid}_phys_0_eng_0_engtype_3D", 25),
            ($"pid_3_{Luid}_phys_0_eng_1_engtype_3D", 40),
            ($"pid_1_{Luid}_phys_0_eng_4_engtype_VideoDecode", 12.5),
            ($"pid_1_{Luid}_phys_0_eng_2_engtype_Copy", 0),
            ($"pid_1_{Luid}_phys_0_eng_7_engtype_Compute_0", 99),
            ("pid_1_luid_0x00000000_0x0000aaaa_phys_0_eng_5_engtype_VideoEncode", 70),
            ($"pid_9_{Luid}_phys_0_eng_0_engtype_3D", double.NaN),
        ]);

        Assert.Equal(
            [new GpuEngineLoad(GpuEngineKind.ThreeD, 55), new GpuEngineLoad(GpuEngineKind.Copy, 0), new GpuEngineLoad(GpuEngineKind.VideoDecode, 12.5)],
            loads);
    }

    [Fact]
    public void S6322_an_engine_never_reads_over_full()
    {
        var loads = Loads([($"pid_1_{Luid}_phys_0_eng_0_engtype_3D", 80), ($"pid_2_{Luid}_phys_0_eng_0_engtype_3D", 80)]);
        Assert.Equal(100, Assert.Single(loads).Percent);
    }

    private static IReadOnlyList<GpuEngineLoad> Loads(IReadOnlyCollection<(string, double)> counters)
    {
        var engines = new GpuEngines();
        engines.Read(counters);
        return engines.Loads(Luid);
    }
}
