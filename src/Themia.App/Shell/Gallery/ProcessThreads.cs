#if DEBUG
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-23901] Debug only: what every thread of this process did between two readings: its processor time (from its cycles: Windows'
/// own thread times count whole scheduler ticks, so a thread that works a millisecond a second reads as nothing or as 16) and how
/// often it woke (its context switches). A thread is named by its description, or by the module its start address lies in.
/// </summary>
internal static unsafe partial class ProcessThreads
{
    private const int SystemProcessInformation = 5;
    private const int StatusLengthMismatch = unchecked((int)0xC0000004);
    private const int ThreadQuerySetWin32StartAddress = 9;
    private const uint ThreadQueryInformation = 0x0040;
    private const uint FromAddressUnchanged = 0x4 | 0x2;

    /// <summary>One thread at one moment.</summary>
    internal readonly record struct Reading(int Id, ulong Cycles, uint Wakes);

    /// <summary>A thread's work between two readings.</summary>
    internal readonly record struct Work(int Id, string Name, double Ms, long Wakes);

    /// <summary>How many of this processor's cycles a millisecond of work is: the best of a few short spins.</summary>
    public static double CyclesPerMs { get; } = Calibrate();

    public static IReadOnlyDictionary<int, Reading> Read()
    {
        var size = 1 << 20;
        while (true)
        {
            var buffer = NativeMemory.Alloc((nuint)size);
            try
            {
                var status = NtQuerySystemInformation(SystemProcessInformation, buffer, (uint)size, out _);
                if (status == StatusLengthMismatch)
                {
                    size *= 2;
                    continue;
                }

                if (status != 0)
                {
                    throw new InvalidOperationException($"the threads could not be read: 0x{status:X8}");
                }

                return Parse((byte*)buffer);
            }
            finally
            {
                NativeMemory.Free(buffer);
            }
        }
    }

    /// <summary>What each thread living at both readings did between them, the busiest first; a thread that came later counts whole.</summary>
    public static IReadOnlyList<Work> Between(IReadOnlyDictionary<int, Reading> before, IReadOnlyDictionary<int, Reading> after)
    {
        var work = new List<Work>();
        foreach (var (id, now) in after)
        {
            var then = before.GetValueOrDefault(id);
            var cycles = now.Cycles > then.Cycles ? now.Cycles - then.Cycles : 0;
            work.Add(new Work(id, NameOf(id), cycles / CyclesPerMs, (long)now.Wakes - then.Wakes));
        }

        return [.. work.OrderByDescending(w => w.Ms).ThenByDescending(w => w.Wakes)];
    }

    private static Dictionary<int, Reading> Parse(byte* at)
    {
        const int header = 0x100;
        const int threadSize = 0x50;
        var threads = new Dictionary<int, Reading>();
        while (true)
        {
            if (*(nint*)(at + 0x50) == Environment.ProcessId)
            {
                var count = *(uint*)(at + 4);
                for (var i = 0; i < count; i++)
                {
                    var thread = at + header + (i * threadSize);
                    var id = (int)*(nint*)(thread + 0x30);
                    threads[id] = new Reading(id, CyclesOf(id), *(uint*)(thread + 0x40));
                }

                return threads;
            }

            var next = *(uint*)at;
            if (next == 0)
            {
                throw new InvalidOperationException("this process is not in Windows' list");
            }

            at += next;
        }
    }

    private static ulong CyclesOf(int id)
    {
        var handle = OpenThread(ThreadQueryInformation, false, (uint)id);
        if (handle == 0)
        {
            return 0; // ignore: the thread ended since the list was made.
        }

        try
        {
            return QueryThreadCycleTime(handle, out var cycles) ? cycles : 0;
        }
        finally
        {
            _ = CloseHandle(handle);
        }
    }

    private static string NameOf(int id)
    {
        var handle = OpenThread(ThreadQueryInformation, false, (uint)id);
        if (handle == 0)
        {
            return "ended";
        }

        try
        {
            if (GetThreadDescription(handle, out var text) >= 0 && text != 0)
            {
                var name = Marshal.PtrToStringUni(text);
                _ = LocalFree(text);
                if (!string.IsNullOrEmpty(name))
                {
                    return name;
                }
            }

            nint start = 0;
            if (NtQueryInformationThread(handle, ThreadQuerySetWin32StartAddress, &start, (uint)sizeof(nint), 0) == 0
                && GetModuleHandleEx(FromAddressUnchanged, start, out var module))
            {
                var path = stackalloc char[260];
                var length = GetModuleFileName(module, path, 260);
                return $"{Path.GetFileName(new string(path, 0, (int)length))}+{start - module:x}";
            }

            return "unnamed";
        }
        finally
        {
            _ = CloseHandle(handle);
        }
    }

    private static double Calibrate()
    {
        var best = 0.0;
        for (var i = 0; i < 6; i++)
        {
            _ = QueryThreadCycleTime(GetCurrentThread(), out var from);
            var clock = Stopwatch.StartNew();
            while (clock.Elapsed.TotalMilliseconds < 20)
            {
            }

            var elapsed = clock.Elapsed.TotalMilliseconds;
            _ = QueryThreadCycleTime(GetCurrentThread(), out var to);
            best = Math.Max(best, (to - from) / elapsed);
        }

        return best;
    }

    [LibraryImport("ntdll.dll")]
    private static partial int NtQuerySystemInformation(int kind, void* buffer, uint length, out uint needed);

    [LibraryImport("ntdll.dll")]
    private static partial int NtQueryInformationThread(nint thread, int kind, void* buffer, uint length, nint needed);

    [LibraryImport("kernel32.dll")]
    private static partial nint OpenThread(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint id);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);

    [LibraryImport("kernel32.dll")]
    private static partial nint GetCurrentThread();

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool QueryThreadCycleTime(nint thread, out ulong cycles);

    [LibraryImport("kernel32.dll")]
    private static partial int GetThreadDescription(nint thread, out nint text);

    [LibraryImport("kernel32.dll")]
    private static partial nint LocalFree(nint memory);

    [LibraryImport("kernel32.dll", EntryPoint = "GetModuleHandleExW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetModuleHandleEx(uint flags, nint address, out nint module);

    [LibraryImport("kernel32.dll", EntryPoint = "GetModuleFileNameW")]
    private static partial uint GetModuleFileName(nint module, char* path, uint size);
}
#endif
