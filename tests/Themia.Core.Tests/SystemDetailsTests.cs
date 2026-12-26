using System.Buffers.Binary;
using System.Net;
using System.Text;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-2400]..[S-2432] The system detail widgets: each kind's parsing and rules (the shared ladder is DetailFaceTests).
/// </summary>
public sealed class SystemDetailsTests
{
    // ---- [S-2401] configs ----------------------------------------------------------------------

    // ---- [S-2405]..[S-2407] CPU ----------------------------------------------------------------

    [Fact]
    public void S2406_the_clock_is_base_times_performance_else_the_reported_one()
    {
        Assert.Equal(4800, CpuDetailRules.EffectiveMhz(150, 3200, 3200));
        Assert.Equal(3200, CpuDetailRules.EffectiveMhz(null, 3200, 3200));
        Assert.Equal(2900, CpuDetailRules.EffectiveMhz(0, 3200, 2900));
        Assert.Null(CpuDetailRules.EffectiveMhz(null, 0, 0));
        Assert.Equal("4.80 GHz", CpuDetailRules.Gigahertz(Locale.En, 4800));
    }

    [Fact]
    public void S2407_the_thermal_zone_is_the_hottest_plausible_one()
    {
        Assert.Equal(55, CpuDetailRules.HottestZone([300.15, 328.15, 0, double.NaN, 700])!.Value, 3);
        Assert.Null(CpuDetailRules.HottestZone([0, 273.15]));
    }

    [Theory]
    [InlineData("12th Gen Intel(R) Core(TM) i9-12900K", "Core i9-12900K")]
    [InlineData("AMD Ryzen 7 5800X 8-Core Processor            ", "Ryzen 7 5800X")]
    [InlineData("Intel(R) Core(TM) i7-8650U CPU @ 1.90GHz", "Core i7-8650U")]
    [InlineData("Snapdragon(R) X Elite - X1E78100 - Qualcomm(R) Oryon(TM) CPU", "Snapdragon X Elite - X1E78100 - Qualcomm Oryon")]
    public void S2405_the_processor_name_drops_vendor_noise(string raw, string clean)
        => Assert.Equal(clean, CpuDetailRules.CleanName(raw));

    [Fact]
    public void S2405_a_figure_windows_does_not_give_is_left_out()
    {
        var sheet = CpuDetailRules.Sheet(Locale.En, new CpuFigures(Load: 0.25, Mhz: 3000, Cores: 8));

        Assert.Equal("3.00 GHz", sheet.Hero);
        Assert.Equal("25% utilization", sheet.Caption);
        Assert.Equal(["Speed", "Cores"], sheet.Facts.Select(f => f.Label));
        Assert.False(CpuDetailRules.Sheet(Locale.En, new CpuFigures()).HeroAvailable);
    }

    // ---- [S-2408] [S-2409] memory --------------------------------------------------------------

    [Fact]
    public void S2409_page_files_are_summed_along_the_chain()
    {
        var buffer = new byte[64];
        Pagefile(buffer, 0, next: 32, size: 1000, used: 100);
        Pagefile(buffer, 32, next: 0, size: 500, used: 600);

        var usage = MemoryDetailRules.ParsePagefiles(buffer, 4096);

        Assert.Equal(1500UL * 4096, usage.Total);
        Assert.Equal(600UL * 4096, usage.Used); // the second file's in-use is capped at its size
    }

    [Fact]
    public void S2409_no_page_file_and_a_broken_chain_are_safe()
    {
        Assert.Equal(new PagefileUsage(0, 0), MemoryDetailRules.ParsePagefiles([], 4096));

        var buffer = new byte[40];
        Pagefile(buffer, 0, next: 4000, size: 10, used: 1);
        Assert.Equal(10UL * 4096, MemoryDetailRules.ParsePagefiles(buffer, 4096).Total);
    }

    [Fact]
    public void S2408_the_memory_sheet_leads_with_memory_in_use()
    {
        const ulong Gb = 1UL << 30;
        var sheet = MemoryDetailRules.Sheet(Locale.En, new PerformanceFigures(10 * Gb, 20 * Gb, 16 * Gb, 4 * Gb, 3 * Gb, Gb, Gb / 2, 1, 1, 1), new PagefileUsage(0, 0));

        Assert.Equal("12 GB", sheet.Hero);
        Assert.Equal("75% of 16 GB", sheet.Caption);
        Assert.Equal("None", sheet.Facts[^1].Value);
        Assert.Same(DetailSheet.Waiting, MemoryDetailRules.Sheet(Locale.En, null, null));
    }

    // ---- [S-2410]..[S-2414] processes ----------------------------------------------------------

    [Fact]
    public void S2410_the_snapshot_is_parsed_names_resolved_and_idle_left_out()
    {
        const ulong Base = 0x1000_0000;
        var buffer = new byte[(ProcessTable.EntrySize * 3) + 128];
        var names = (ProcessTable.EntrySize * 3) + 8;
        Encoding.Unicode.GetBytes("chrome.exe").CopyTo(buffer, names);

        Entry(buffer, 0, next: ProcessTable.EntrySize, pid: 0, nameAt: 0, nameLength: 0, Base, cpu: 999, memory: 0);
        Entry(buffer, ProcessTable.EntrySize, next: ProcessTable.EntrySize, pid: 42, nameAt: names, nameLength: 20, Base, cpu: 500, memory: 4096);
        Entry(buffer, ProcessTable.EntrySize * 2, next: 0, pid: 7, nameAt: 99999, nameLength: 8, Base, cpu: 1, memory: 1);

        var entries = ProcessTable.Parse(buffer, Base);

        Assert.Equal(2, entries.Count);
        Assert.Equal(new ProcessEntry(42, "chrome", 0, 500, 4096), entries[0]);
        Assert.Equal("7", entries[1].Name); // a name pointer outside the buffer is never read
    }

    [Fact]
    public void S2410_a_chain_running_off_the_buffer_stops()
    {
        var buffer = new byte[ProcessTable.EntrySize];
        Entry(buffer, 0, next: 0x4000, pid: 5, nameAt: 0, nameLength: 0, 0, cpu: 1, memory: 1);

        Assert.Single(ProcessTable.Parse(buffer, 0));
        Assert.Empty(ProcessTable.Parse(new byte[10], 0));
    }

    [Fact]
    public void S2414_a_share_is_of_the_whole_machine_and_a_reused_pid_starts_over()
    {
        Assert.Equal(0.5, ProcessTable.CpuFraction(4_000_000, 1_000_000, 8));
        Assert.Equal(1, ProcessTable.CpuFraction(99_000_000, 1_000_000, 1));
        Assert.Equal(0, ProcessTable.CpuFraction(-5, 1_000_000, 4));

        var tracker = new ProcessTracker();
        Assert.Equal(0, tracker.Update([new ProcessEntry(9, "a", 100, 1_000, 0)], 0, 1)[0].Cpu);
        Assert.Equal(0.5, tracker.Update([new ProcessEntry(9, "a", 100, 5_001_000, 0)], 10_000_000, 1)[0].Cpu, 3);

        // The same pid with another start time is another process: its whole lifetime is not one interval's work.
        Assert.Equal(0, tracker.Update([new ProcessEntry(9, "b", 200, 90_000_000, 0)], 20_000_000, 1)[0].Cpu);
    }

    [Fact]
    public void S2413_grouping_adds_a_programs_processes_up()
    {
        ProcessSample[] samples = [new("chrome", 0.1, 100), new("Chrome", 0.2, 300), new("code", 0.25, 50)];

        var grouped = ProcessTable.Rank(samples, ProcessSort.Cpu, group: true);

        Assert.Equal(["chrome", "code"], grouped.Select(s => s.Name));
        Assert.Equal(0.3, grouped[0].Cpu, 6);
        Assert.Equal(2, grouped[0].Count);
        Assert.Equal(3, ProcessTable.Rank(samples, ProcessSort.Cpu, group: false).Count);
    }

    [Fact]
    public void S2411_processes_rank_by_the_chosen_figure()
    {
        ProcessSample[] samples = [new("a", 0.9, 10), new("b", 0.1, 5000), new("c", 0.5, 20)];

        Assert.Equal(["b", "c", "a"], ProcessTable.Rank(samples, ProcessSort.Memory, group: false).Select(s => s.Name));
        Assert.Equal(["a", "c", "b"], ProcessTable.Rank(samples, ProcessSort.Cpu, group: false).Select(s => s.Name));
    }

    // ---- [S-2433] process icons ------------------------------------------------------------------

    [Fact]
    public void S2433_a_process_path_is_asked_once_per_process()
    {
        var asked = new List<int>();
        var cache = new ProcessPathCache(pid => { asked.Add(pid); return pid == 4 ? null : $@"C:\Apps\{pid}.exe"; });
        var app = new ProcessIdentity(10, 111);

        Assert.Equal(@"C:\Apps\10.exe", cache.PathOf(app));
        Assert.Equal(@"C:\Apps\10.exe", cache.PathOf(app));

        // A process Windows will not open is remembered as such, not asked every read.
        Assert.Null(cache.PathOf(new ProcessIdentity(4, 1)));
        Assert.Null(cache.PathOf(new ProcessIdentity(4, 1)));

        Assert.Equal([10, 4], asked);
    }

    [Fact]
    public void S2433_a_reused_pid_is_another_process_and_an_exited_one_is_forgotten()
    {
        var asked = 0;
        var cache = new ProcessPathCache(pid => { asked++; return $"p{asked}"; });

        Assert.Equal("p1", cache.PathOf(new ProcessIdentity(10, 111)));
        Assert.Equal("p2", cache.PathOf(new ProcessIdentity(10, 222)));

        cache.Retain([new ProcessIdentity(10, 222)]);
        Assert.Equal(1, cache.Count);
        Assert.Equal("p2", cache.PathOf(new ProcessIdentity(10, 222)));
    }

    [Fact]
    public void S2433_no_pid_is_no_path_and_asks_nothing()
    {
        var cache = new ProcessPathCache(_ => throw new InvalidOperationException("asked"));

        Assert.Null(cache.PathOf(default));
    }

    [Fact]
    public void S2433_a_group_takes_its_oldest_members_icon()
    {
        ProcessSample[] samples =
        [
            new("chrome", 0.1, 100, Process: new ProcessIdentity(30, 500)),
            new("chrome", 0.2, 300, Process: new ProcessIdentity(20, 100)),
            new("code", 0.25, 50, Process: new ProcessIdentity(40, 300)),
        ];

        var grouped = ProcessTable.Rank(samples, ProcessSort.Cpu, group: true);
        Assert.Equal(new ProcessIdentity(20, 100), grouped[0].Process);
    }

    [Fact]
    public void S24309_a_group_is_its_members_added_up_in_the_order_they_are_met()
    {
        ProcessSample[] samples =
        [
            new("Idle", 0.7, 1),
            new("chrome", 0.6, 100, 2),
            new("CHROME", 0.6, 300, Process: new ProcessIdentity(30, 500)),
            new("idle", 0.1, 2),
            new("Chrome", 0, 5, Process: new ProcessIdentity(20, 500), Image: @"C:\b.exe"),
            new("chrome", 0, 5, Process: new ProcessIdentity(0, 1), Image: @"C:\c.exe"),
        ];

        // The first name, all of the processor at most, the first of the oldest members Windows knows, the first picture known.
        Assert.Equal(
            [new ProcessSample("chrome", 1, 410, 5, new ProcessIdentity(30, 500), @"C:\b.exe"), new ProcessSample("Idle", 0.7 + 0.1, 3, 2)],
            ProcessTable.Rank(samples, ProcessSort.Cpu, group: true));
        Assert.Empty(ProcessTable.Rank([], ProcessSort.Cpu, group: true));
    }

    [Fact]
    public void S2433_the_tracker_keeps_each_processs_identity()
    {
        var tracker = new ProcessTracker();
        var sample = Assert.Single(tracker.Update([new ProcessEntry(9, "a", 100, 1_000, 0)], 0, 1));

        Assert.Equal(new ProcessIdentity(9, 100), sample.Process);
    }

    // ---- [S-2415]..[S-2419] network ------------------------------------------------------------

    [Theory]
    [InlineData(6, AdapterMedium.Ethernet)]
    [InlineData(117, AdapterMedium.Ethernet)]
    [InlineData(71, AdapterMedium.Wireless)]
    [InlineData(243, AdapterMedium.Cellular)]
    [InlineData(1, AdapterMedium.Other)]
    public void S2416_an_adapters_kind_comes_from_its_interface_type(int iana, AdapterMedium medium)
        => Assert.Equal(medium, NetworkRules.MediumOf(iana));

    [Theory]
    [InlineData(1_000_000_000L, "1 Gbps")]
    [InlineData(2_500_000_000L, "2.5 Gbps")]
    [InlineData(866_700_000L, "866.7 Mbps")]
    [InlineData(100_000_000L, "100 Mbps")]
    [InlineData(54_000_000L, "54 Mbps")]
    [InlineData(0L, "--")]
    public void S2415_a_link_speed_reads_as_windows_writes_it(long bits, string expected)
        => Assert.Equal(expected, NetworkDetailRules.LinkSpeed(Locale.En, bits));

    [Fact]
    public void S2416_an_idle_adapter_without_an_address_gets_no_row_but_still_counts()
    {
        var idle = new InterfaceRate("v", "Local Area Connection* 10", 0, 0, 0, 0);
        var busy = new InterfaceRate("w", "Wi-Fi", 100, 0, 100, 0, AdapterMedium.Wireless);
        var sample = new ThroughputSample(100, 0, [busy, idle], 100, 0);
        var sheet = NetworkDetailRules.Sheet(Locale.En, sample, new Dictionary<string, string>(), new PublicAddressReading(PublicAddressState.Off));

        Assert.Equal("w", Assert.Single(sheet.Rows).Key);
        Assert.True(NetworkDetailRules.Listed(idle, new Dictionary<string, string> { ["v"] = "192.168.137.1" }));
    }

    [Fact]
    public void S2416_an_adapter_line_is_its_address_and_speed_whichever_it_has()
    {
        Assert.Equal("10.0.0.2 · 1 Gbps", NetworkDetailRules.AdapterLine(Locale.En, "10.0.0.2", 1_000_000_000));
        Assert.Equal("10.0.0.2", NetworkDetailRules.AdapterLine(Locale.En, "10.0.0.2", 0));
        Assert.Equal("1 Gbps", NetworkDetailRules.AdapterLine(Locale.En, null, 1_000_000_000));
        Assert.Null(NetworkDetailRules.AdapterLine(Locale.En, null, 0));
    }

    [Theory]
    [InlineData("203.0.113.42\n", "203.0.113.42")]
    [InlineData("2001:db8::1", "2001:db8::1")]
    [InlineData("<html>login</html>", null)]
    [InlineData("", null)]
    [InlineData("999.1.1.1", null)]
    public void S2418_only_an_address_is_shown(string body, string? shown)
        => Assert.Equal(shown, NetworkDetailRules.PublicAddress(body));

    [Fact]
    public void S2419_the_local_address_skips_link_local_and_prefers_ipv4()
    {
        Assert.Equal("192.168.1.20", NetworkDetailRules.LocalAddress([IPAddress.Parse("fe80::1"), IPAddress.Parse("169.254.3.4"), IPAddress.Parse("192.168.1.20")]));
        Assert.Equal("2001:db8::5", NetworkDetailRules.LocalAddress([IPAddress.Parse("fe80::1"), IPAddress.Parse("2001:db8::5")]));
        Assert.Null(NetworkDetailRules.LocalAddress([IPAddress.Parse("169.254.0.1")]));
    }

    [Fact]
    public void S2415_S2416_the_sheet_lists_every_adapter_and_says_no_connection()
    {
        var sample = new ThroughputSample(2048, 1024, [new InterfaceRate("w", "Wi-Fi", 2048, 1024, 10, 5, AdapterMedium.Wireless, null, 866_700_000)], 10, 5);
        var sheet = NetworkDetailRules.Sheet(Locale.En, sample, new Dictionary<string, string> { ["w"] = "10.0.0.2" }, new PublicAddressReading(PublicAddressState.Off));

        Assert.Equal("2.0 KB/s", sheet.Hero);
        Assert.Equal("Download over Wi-Fi", sheet.Caption);
        // [S-11020] The rates lead the facts: the download, then the upload.
        Assert.Equal(("Upload", "1.0 KB/s"), (sheet.Facts[1].Label, sheet.Facts[1].Value));
        Assert.Contains(sheet.Facts, f => f.Value == "10.0.0.2");
        Assert.Contains(sheet.Facts, f => f.Label == "Link speed" && f.Value == "866.7 Mbps");
        Assert.DoesNotContain(sheet.Facts, f => f.Label == "Public address");
        var row = Assert.Single(sheet.Rows);
        Assert.Equal("10.0.0.2 · 866.7 Mbps", row.Detail);
        Assert.Equal(RowSymbol.Wireless, row.Symbol);
        Assert.Equal(("↓ 2.0 KB/s", "↑ 1.0 KB/s"), (row.Value, row.Second));

        var none = NetworkDetailRules.Sheet(Locale.En, new ThroughputSample(0, 0, [], 0, 0), new Dictionary<string, string>(), new PublicAddressReading(PublicAddressState.Checking));
        Assert.Equal("No connection", none.Caption);
        Assert.Contains(none.Facts, f => f.Label == "Public address" && !f.Available);
    }

    // ---- [S-2423]..[S-2425] battery ------------------------------------------------------------

    [Fact]
    public void S2424_the_driver_structures_are_parsed_and_unknowns_are_null()
    {
        var info = new byte[BatteryDetailRules.InformationSize];
        Encoding.ASCII.GetBytes("LION").CopyTo(info, 8);
        BinaryPrimitives.WriteUInt32LittleEndian(info.AsSpan(12), 50_000);
        BinaryPrimitives.WriteUInt32LittleEndian(info.AsSpan(16), 45_000);
        BinaryPrimitives.WriteUInt32LittleEndian(info.AsSpan(32), 0);

        Assert.Equal(new BatteryInformation(false, "Li-ion", 50_000, 45_000, null), BatteryDetailRules.ParseInformation(info));
        Assert.Null(BatteryDetailRules.ParseInformation(new byte[10]));

        var status = new byte[BatteryDetailRules.StatusSize];
        BinaryPrimitives.WriteUInt32LittleEndian(status.AsSpan(4), 0xFFFFFFFF);
        BinaryPrimitives.WriteUInt32LittleEndian(status.AsSpan(8), 12_000);
        BinaryPrimitives.WriteInt32LittleEndian(status.AsSpan(12), -8_000);

        Assert.Equal(new BatteryState(0, null, 12_000, -8_000), BatteryDetailRules.ParseStatus(status));
        Assert.Equal(25, BatteryDetailRules.Celsius(2981));
        Assert.Null(BatteryDetailRules.Celsius(0));
    }

    [Fact]
    public void S2425_health_and_times_follow_from_the_capacities()
    {
        var pack = new BatteryPack(false, 50_000, 40_000, 20_000, -10_000, 12_000, 300, null, null, null, 1);

        Assert.Equal(0.8, BatteryDetailRules.Health(pack));
        Assert.Equal(TimeSpan.FromHours(2), BatteryDetailRules.TimeToEmpty(pack));
        Assert.Null(BatteryDetailRules.TimeToFull(pack));
        Assert.Equal(TimeSpan.FromHours(2), BatteryDetailRules.TimeToFull(pack with { Rate = 10_000 }));
        Assert.Null(BatteryDetailRules.TimeToEmpty(pack with { Relative = true }));
    }

    // ---- [S-2426]..[S-2429] ping ---------------------------------------------------------------

    // ---- [S-2430]..[S-2432] GPU ----------------------------------------------------------------

    [Fact]
    public void S2430_memory_counters_are_summed_per_adapter()
    {
        (string, long)[] instances = [("luid_0x00000000_0x0000abcd_phys_0", 100), ("luid_0x00000000_0x0000abcd_phys_1", 50), ("luid_0x00000000_0x00001111_phys_0", 7)];

        Assert.Equal(150UL, GpuDetailRules.SumFor(instances, "luid_0x00000000_0x0000abcd"));
        Assert.Null(GpuDetailRules.SumFor(instances, "luid_0x00000000_0x00009999"));
    }

    [Fact]
    public void S2432_sensors_are_kept_only_when_the_driver_reports_them()
    {
        var adapter = new byte[GpuDetailRules.AdapterPerfSize];
        BinaryPrimitives.WriteUInt64LittleEndian(adapter.AsSpan(8), 9_001_000_000);
        BinaryPrimitives.WriteUInt32LittleEndian(adapter.AsSpan(48), 0);
        BinaryPrimitives.WriteUInt32LittleEndian(adapter.AsSpan(56), 425);
        var node = new byte[GpuDetailRules.NodePerfSize];
        BinaryPrimitives.WriteUInt64LittleEndian(node.AsSpan(8), 2_535_000_000);
        var caps = new byte[GpuDetailRules.AdapterCapsSize];
        BinaryPrimitives.WriteUInt32LittleEndian(caps.AsSpan(24), 3000);

        var sensors = GpuDetailRules.ParseSensors(adapter, node, caps);
        Assert.Equal(new GpuSensors(42.5, 0, 2535, 9001), sensors);

        // No fan sensor in the caps: a 0 RPM is "not reported", not a stopped fan; no temperature is 0.
        BinaryPrimitives.WriteUInt32LittleEndian(adapter.AsSpan(56), 0);
        Assert.Equal(new GpuSensors(null, null, null, 9001), GpuDetailRules.ParseSensors(adapter, [], []));
    }

    [Theory]
    [InlineData(870, 950, 87, 95)]
    [InlineData(870, 0, null, null)]
    [InlineData(0, 950, null, null)]
    [InlineData(950, 870, null, null)]
    [InlineData(870, 9999, null, null)]
    public void S22241_the_driver_s_own_warning_and_maximum_are_kept_only_as_a_usable_pair(uint warning, uint maximum, int? warm, int? hot)
    {
        var caps = new byte[GpuDetailRules.AdapterCapsSize];
        BinaryPrimitives.WriteUInt32LittleEndian(caps.AsSpan(28), maximum);
        BinaryPrimitives.WriteUInt32LittleEndian(caps.AsSpan(32), warning);
        Assert.Equal(warm is { } w && hot is { } h ? (w, h) : ((double, double)?)null, GpuDetailRules.ParseSensors([], [], caps).Limits);
    }

    [Fact]
    public void S2430_an_integrated_adapter_leads_with_shared_memory()
    {
        const ulong Gb = 1UL << 30;
        var sheet = GpuDetailRules.Sheet(Locale.En, new GpuDetail("UHD", 12, null, 0, 2 * Gb, 16 * Gb, default));

        Assert.Equal("2.0 GB", sheet.Hero);
        Assert.Equal("of 16 GB shared memory", sheet.Caption);
        // [S-11016] The shared memory is a fact too (the facts atom has no hero); no dedicated memory to show.
        Assert.Equal(["Load", "Shared memory"], sheet.Facts.Select(f => f.Label));
    }

    // ---- helpers -------------------------------------------------------------------------------

    private static void Pagefile(byte[] buffer, int at, uint next, uint size, uint used)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(at), next);
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(at + 4), size);
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(at + 8), used);
    }

    private static void Entry(byte[] buffer, int at, uint next, long pid, int nameAt, ushort nameLength, ulong bufferAddress, long cpu, long memory)
    {
        var e = buffer.AsSpan(at);
        BinaryPrimitives.WriteUInt32LittleEndian(e, next);
        BinaryPrimitives.WriteInt64LittleEndian(e[ProcessTable.PrivateWorkingSetOffset..], memory);
        BinaryPrimitives.WriteInt64LittleEndian(e[ProcessTable.UserTimeOffset..], cpu);
        BinaryPrimitives.WriteUInt16LittleEndian(e[ProcessTable.NameLengthOffset..], nameLength);
        BinaryPrimitives.WriteUInt64LittleEndian(e[ProcessTable.NameBufferOffset..], bufferAddress + (ulong)nameAt);
        BinaryPrimitives.WriteInt64LittleEndian(e[ProcessTable.PidOffset..], pid);
    }
}
