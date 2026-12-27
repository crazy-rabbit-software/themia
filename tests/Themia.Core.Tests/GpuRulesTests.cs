using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

public sealed class GpuRulesTests
{
    // ---- [S-433] one adapter per widget ----------------------------------------------------

    // ---- [S-434] counter instances ----------------------------------------------------------

    [Fact]
    public void S434_engine_instances_match_their_adapter_although_they_start_with_a_pid()
    {
        // The original matched "starts with the LUID", which a pid_-prefixed name never does, so
        // load collapsed to zero as soon as an adapter was chosen.
        const string instance = "pid_1234_luid_0x00000000_0x0000ABCD_phys_0_eng_0_engtype_3D";
        Assert.Equal("luid_0x00000000_0x0000abcd", GpuRules.LuidOf(instance));
        Assert.Equal(GpuRules.LuidKey(0, 0xABCD), GpuRules.LuidOf(instance));
    }

    [Fact]
    public void S434_memory_instances_and_engine_instances_agree()
    {
        Assert.Equal(
            GpuRules.LuidOf("luid_0x00000000_0x0000abcd_phys_0"),
            GpuRules.LuidOf("pid_9_luid_0x00000000_0x0000abcd_phys_0_eng_1_engtype_VideoDecode"));
    }

    [Fact]
    public void S23905_a_counter_is_its_adapters_by_the_whole_token()
    {
        const string instance = "pid_9_luid_0x00000000_0x0000ABCD_phys_0_eng_1_engtype_Video Decode";
        Assert.True(GpuRules.IsOf(instance, "luid_0x00000000_0x0000abcd"));
        Assert.False(GpuRules.IsOf(instance, "luid_0x00000000_0x0000abc"));
        Assert.False(GpuRules.IsOf("engtype_3d", string.Empty));
        Assert.Equal(GpuEngineKind.VideoDecode, GpuRules.EngineKindOf(instance));
        Assert.Null(GpuRules.EngineKindOf("phys_0_eng_1_engtype_Copy2"));
        Assert.Null(GpuRules.EngineKindOf("phys_0_eng_1_engtype_"));
    }

    [Fact]
    public void S434_a_name_without_a_luid_matches_nothing()
    {
        Assert.Null(GpuRules.LuidOf("engtype_3d"));
        Assert.Null(GpuRules.LuidOf(string.Empty));
        Assert.Equal("luid_0x0_0x1", GpuRules.LuidOf("pid_1_luid_0x0_0x1"));
    }

    [Fact]
    public void S434_load_is_the_busiest_engine_summed_across_processes()
    {
        var luid = GpuRules.LuidKey(0, 0xABCD);
        var engines = new List<(string, double)>
        {
            ("pid_1_luid_0x00000000_0x0000abcd_phys_0_eng_0_engtype_3D", 20),
            ("pid_2_luid_0x00000000_0x0000abcd_phys_0_eng_0_engtype_3D", 15),
            ("pid_3_luid_0x00000000_0x0000abcd_phys_0_eng_4_engtype_VideoDecode", 60),

            // Another adapter, and junk: neither counts.
            ("pid_4_luid_0x00000000_0x0000ffff_phys_0_eng_0_engtype_3D", 99),
            ("pid_5_luid_0x00000000_0x0000abcd_phys_0_eng_0_engtype_3D", double.NaN),
            ("pid_6_luid_0x00000000_0x0000abcd_phys_0_eng_0_engtype_3D", -5),
        };

        // The decoder at 60% is busier than the 3D engine's 35%: Task Manager's figure, not the
        // original's 3D-only sum.
        Assert.Equal(60, Read(engines).Utilization(luid));
    }

    [Fact]
    public void S434_load_is_clamped_and_zero_without_counters()
    {
        var luid = GpuRules.LuidKey(0, 1);
        Assert.Equal(0, Read([]).Utilization(luid));
        Assert.Equal(100, Read(
            [("pid_1_luid_0x00000000_0x00000001_phys_0_eng_0_engtype_3D", 80), ("pid_2_luid_0x00000000_0x00000001_phys_0_eng_0_engtype_3D", 70)])
            .Utilization(luid));
    }

    [Fact]
    public void S24693_a_name_in_another_place_than_last_time_still_counts_for_its_own_engine()
    {
        const string first = "pid_1_luid_0x00000000_0x00000001_phys_0_eng_0_engtype_3D";
        const string second = "pid_2_luid_0x00000000_0x00000002_phys_0_eng_0_engtype_3D";
        const string third = "pid_3_luid_0x00000000_0x00000001_phys_0_eng_0_engtype_3D";
        var engines = new GpuEngines();
        engines.Read([(first, 10), (second, 20), (third, 5)]);
        Assert.Equal((15, 20), (engines.Utilization(GpuRules.LuidKey(0, 1)), engines.Utilization(GpuRules.LuidKey(0, 2))));

        // The first process ended, and the others moved up.
        engines.Read([(second, 30), (third, 7)]);
        Assert.Equal((7, 30), (engines.Utilization(GpuRules.LuidKey(0, 1)), engines.Utilization(GpuRules.LuidKey(0, 2))));

        engines.Read([(third, 1), (first, 2), (second, 3)]);
        Assert.Equal((3, 3), (engines.Utilization(GpuRules.LuidKey(0, 1)), engines.Utilization(GpuRules.LuidKey(0, 2))));
    }

    private static GpuEngines Read(IReadOnlyCollection<(string, double)> counters)
    {
        var engines = new GpuEngines();
        engines.Read(counters);
        return engines;
    }

    [Fact]
    public void S24301_a_reading_takes_the_place_of_the_last()
    {
        const string busy = "pid_1_luid_0x00000000_0x00000001_phys_0_eng_0_engtype_3D";
        const string gone = "pid_1_luid_0x00000000_0x00000001_phys_0_eng_4_engtype_VideoDecode";
        var luid = GpuRules.LuidKey(0, 1);
        var engines = Read([(busy, 80), (gone, 90)]);

        engines.Read([(busy, 30)]);

        // The same name again counts once, and an engine no longer listed is gone rather than at its last load.
        Assert.Equal(30, engines.Utilization(luid));
        Assert.Equal([new GpuEngineLoad(GpuEngineKind.ThreeD, 30)], engines.Loads(luid));
    }

    [Fact]
    public void S24301_a_known_name_is_not_taken_apart_again()
    {
        (string, double)[] counters =
        [
            .. Enumerable.Range(0, 1000).Select(i => ($"pid_{i}_luid_0x00000000_0x00000001_phys_0_eng_{i % 8}_engtype_3D", 0.1)),
        ];
        var engines = Read(counters);

        var before = GC.GetAllocatedBytesForCurrentThread();
        engines.Read(counters);

        // Taking a name apart makes strings; a second reading of the same thousand makes next to nothing.
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 4096);
    }

    [Fact]
    public void S24301_the_names_of_ended_processes_are_let_go()
    {
        var engines = new GpuEngines();
        for (var pid = 0; pid < 2000; pid++)
        {
            engines.Read([($"pid_{pid}_luid_0x00000000_0x00000001_phys_0_eng_0_engtype_3D", 10)]);
        }

        Assert.InRange(engines.KnownNames, 1, 257);
        Assert.Equal(10, engines.Utilization(GpuRules.LuidKey(0, 1)));
    }

    // ---- [S-435] whose load figure wins ------------------------------------------------------

    [Fact]
    public void S435_the_drivers_figure_wins_over_the_counters()
    {
        // A borderless full-screen game: the 3D counter collapsed to 4% while the card was pegged.
        Assert.Equal(87, GpuRules.ChooseUtilization(87, 4));
    }

    [Fact]
    public void S435_the_counters_are_used_without_a_driver_figure()
    {
        Assert.Equal(23.5, GpuRules.ChooseUtilization(null, 23.5));
        Assert.Equal(23.5, GpuRules.ChooseUtilization(double.NaN, 23.5));
    }

    [Fact]
    public void S435_the_chosen_figure_is_clamped()
    {
        Assert.Equal(100, GpuRules.ChooseUtilization(140, 0));
        Assert.Equal(0, GpuRules.ChooseUtilization(-5, 0));
        Assert.Equal(100, GpuRules.ChooseUtilization(null, 250));
    }

    [Theory]
    [InlineData("NVIDIA GeForce RTX 4060 Ti", "RTX 4060 Ti")]
    [InlineData("Intel(R) UHD Graphics 770", "UHD Graphics 770")]
    [InlineData("AMD Radeon(TM) RX 7900 XTX", "Radeon RX 7900 XTX")]
    [InlineData("NVIDIA", "NVIDIA")]
    [InlineData("  ", "GPU")]
    public void S430_card_titles_drop_vendor_and_trademark_noise(string name, string expected)
        => Assert.Equal(expected, GpuRules.ShortName(name));
}
