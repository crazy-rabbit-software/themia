using System.Runtime.InteropServices;
using Microsoft.Win32;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;

namespace Themia.App.Services;

/// <summary>
/// [S-2405]..[S-2407] The processor's figures for the CPU details widget, from Win32 and PDH only:
/// the clock from <c>CallNtPowerInformation</c> and
/// <c>\Processor Information(_Total)\% Processor Performance</c>, cores from
/// <c>GetLogicalProcessorInformationEx</c>, the temperature from Core Temp's or HWiNFO's shared memory
/// LibreHardwareMonitor or OpenHardwareMonitor (<see cref="SensorMemory"/>, [S-2434], [S-24329]) else <c>\Thermal Zone Information(*)\Temperature</c>, and the
/// name from the registry. No WMI, no driver of ours, no admin.
/// <para>
/// The counters are one <see cref="PdhQuery"/> held while a CPU details widget lives
/// (<see cref="Acquire"/>) and closed when the last one goes. What cannot change while Windows runs
/// (the name, the cores, the base clock) is read once. Read by the system hub alone, once per due
/// tick ([S-2501]); the load and the process counts are not read here but are the hub's CPU and
/// performance sources' ([S-2405]), so the CPU details never move the CPU meter's baseline.
/// </para>
/// </summary>
internal static unsafe partial class ProcessorInfo
{
    private const string Scope = "cpu";

    /// <summary>POWER_INFORMATION_LEVEL ProcessorInformation.</summary>
    private const int ProcessorInformationLevel = 11;

    /// <summary>LOGICAL_PROCESSOR_RELATIONSHIP RelationProcessorCore.</summary>
    private const int RelationProcessorCore = 0;

    /// <summary>ALL_PROCESSOR_GROUPS.</summary>
    private const ushort AllGroups = 0xFFFF;

    private static int _leases;
    private static PdhQuery? _query;
    private static PdhCounter? _performance;
    private static PdhCounter? _zones;
    private static bool _queryFailed;

    private static (double Base, double Reported)? _power;
    private static int? _cores;
    private static string? _name;
    private static bool _staticRead;

    /// <summary>Hold the counters open; dispose to let them go.</summary>
    public static IDisposable Acquire()
    {
        _leases++;
        return new SharedLease(Release);
    }

    /// <summary>One read of the processor's own figures (no load, no counts); a figure Windows would not give is null.</summary>
    public static CpuFigures Read()
    {
        ReadStatic();

        double? performance = null;
        double? zone = null;

        if (Open() is { } query)
        {
            query.Collect();
            performance = _performance is { } p ? query.Double(p) : null;
            zone = _zones is { } z ? CpuDetailRules.HottestZone(query.Doubles(z).Select(i => i.Value)) : null;
        }

        // [S-2434] A temperature tool's package reading first (not tied to PDH); the board's zone only without one.
        var temperature = (_leases > 0 ? SensorMemory.Read() : null)
            ?? (zone is { } celsius ? new CpuTemperature(celsius, CpuTemperatureSource.ThermalZone) : (CpuTemperature?)null);

        var logical = (int)GetActiveProcessorCount(AllGroups);

        return new CpuFigures(
            Mhz: _power is { } power ? CpuDetailRules.EffectiveMhz(performance, power.Base, power.Reported) : null,
            BaseMhz: _power?.Base is > 0 and var b ? b : null,
            Cores: _cores,
            Logical: logical > 0 ? logical : null,
            Uptime: TimeSpan.FromMilliseconds(Environment.TickCount64),
            Temperature: temperature,
            Name: _name);
    }

    /// <summary>The name, the cores and the base clock: once per run.</summary>
    private static void ReadStatic()
    {
        if (_staticRead)
        {
            return;
        }

        _staticRead = true;
        _power = ReadPower();
        _cores = ReadCores();
        _name = ReadName();
    }

    private static (double Base, double Reported)? ReadPower()
    {
        var count = Math.Max(1, (int)GetActiveProcessorCount(AllGroups));
        var bytes = (uint)(count * sizeof(PowerInformation));
        var buffer = (PowerInformation*)NativeMemory.Alloc(bytes);

        try
        {
            var status = CallNtPowerInformation(ProcessorInformationLevel, null, 0, buffer, bytes);

            if (status != 0)
            {
                Log.Warn(Scope, $"CallNtPowerInformation(ProcessorInformation) returned 0x{status:X8}; no clock speed");
                return null;
            }

            uint max = 0;
            uint current = 0;

            for (var i = 0; i < count; i++)
            {
                max = Math.Max(max, buffer[i].MaxMhz);
                current = Math.Max(current, buffer[i].CurrentMhz);
            }

            return (max, current);
        }
        finally
        {
            NativeMemory.Free(buffer);
        }
    }

    /// <summary>Physical cores: one RelationProcessorCore record each.</summary>
    private static int? ReadCores()
    {
        uint length = 0;
        _ = GetLogicalProcessorInformationEx(RelationProcessorCore, null, &length); // ignore: sizing call, fails by design

        if (length is 0 or > 1 << 20)
        {
            Log.Warn(Scope, $"could not size the processor topology ({Marshal.GetLastPInvokeError()})");
            return null;
        }

        var buffer = (byte*)NativeMemory.Alloc(length);

        try
        {
            if (!GetLogicalProcessorInformationEx(RelationProcessorCore, buffer, &length))
            {
                Log.Warn(Scope, $"could not read the processor topology ({Marshal.GetLastPInvokeError()})");
                return null;
            }

            var cores = 0;
            uint offset = 0;

            // Each record starts with its relationship and its own size: walk by the size.
            while (offset + 8 <= length)
            {
                var size = *(uint*)(buffer + offset + 4);

                if (size < 8 || offset + size > length)
                {
                    break;
                }

                if (*(int*)(buffer + offset) == RelationProcessorCore)
                {
                    cores++;
                }

                offset += size;
            }

            return cores > 0 ? cores : null;
        }
        finally
        {
            NativeMemory.Free(buffer);
        }
    }

    private static string? ReadName()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            return CpuDetailRules.CleanName(key?.GetValue("ProcessorNameString") as string);
        }
        catch (System.Security.SecurityException ex)
        {
            Log.Warn(Scope, "could not read the processor's name", ex);
            return null;
        }
        catch (IOException ex)
        {
            Log.Warn(Scope, "could not read the processor's name", ex);
            return null;
        }
        catch (UnauthorizedAccessException ex)
        {
            Log.Warn(Scope, "could not read the processor's name", ex);
            return null;
        }
    }

    private static PdhQuery? Open()
    {
        if (_query is not null || _queryFailed || _leases == 0)
        {
            return _query;
        }

        _query = PdhQuery.Open(Scope);

        if (_query is null)
        {
            // Logged by Open. Not retried every tick: the clock falls back to the reported one.
            _queryFailed = true;
            return null;
        }

        _performance = _query.Add(@"\Processor Information(_Total)\% Processor Performance");
        _zones = _query.Add(@"\Thermal Zone Information(*)\Temperature");

        if (_zones is null)
        {
            Log.Info(Scope, "this machine reports no ACPI thermal zone; the CPU details show a temperature only from Core Temp or HWiNFO");
        }

        // A rate counter needs a first collection to have something to rate against.
        _query.Collect();
        return _query;
    }

    private static void Release()
    {
        _leases = Math.Max(0, _leases - 1);

        if (_leases > 0)
        {
            return;
        }

        _query?.Dispose();
        _query = null;
        _performance = _zones = null;
        _queryFailed = false;
        SensorMemory.Release();
    }

    [LibraryImport("powrprof")]
    private static partial int CallNtPowerInformation(int level, void* input, uint inputLength, void* output, uint outputLength);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetLogicalProcessorInformationEx(int relationship, byte* buffer, uint* length);

    [LibraryImport("kernel32.dll")]
    private static partial uint GetActiveProcessorCount(ushort group);

    /// <summary>PROCESSOR_POWER_INFORMATION: Number, MaxMhz, CurrentMhz, MhzLimit, MaxIdleState, CurrentIdleState.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 24)]
    private readonly struct PowerInformation
    {
        [FieldOffset(4)]
        public readonly uint MaxMhz;

        [FieldOffset(8)]
        public readonly uint CurrentMhz;
    }
}

/// <summary>One holder's lease on a shared reader. Disposing twice releases once.</summary>
internal sealed class SharedLease(Action release) : IDisposable
{
    private bool _released;

    public void Dispose()
    {
        if (_released)
        {
            return;
        }

        _released = true;
        release();
    }
}
