using System.Runtime.InteropServices;
using Themia.Core.Diagnostics;

namespace Themia.App.Services;

/// <summary>A counter added to a <see cref="PdhQuery"/>. Owned by the query: it goes when the query closes.</summary>
internal sealed class PdhCounter(nint handle)
{
    public nint Handle { get; } = handle;

    /// <summary>
    /// [S-24693] The room the last read of every instance took, kept for the next: asking Windows how much is needed costs it as much as
    /// the read itself. Pinned, for the names in it are pointers into it.
    /// </summary>
    public byte[] Room { get; set; } = [];

    /// <summary>[S-24693] The names of the last read in their order, which the next read has too but for the processes that came and went.</summary>
    public List<string?> Names { get; } = [];
}

/// <summary>
/// [S-1125] One PDH query: a set of performance counters collected together.
/// <para>
/// PDH is the plain C API under Task Manager's and perfmon's charts, so <c>LibraryImport</c> binds it
/// with no runtime marshalling and it survives Native AOT — unlike <c>PerformanceCounter</c>, which
/// drags in the perf-counter registry stack and is not trim-safe, or WMI, which AOT cannot reach.
/// </para>
/// <para>
/// RAII: the query handle is a <see cref="SafeHandle"/>, closed exactly once on <see cref="Dispose"/>
/// or, if an owner forgets, by the finalizer. Counter handles belong to the query and close with it.
/// Counter paths are added by their English names (<c>PdhAddEnglishCounter</c>), so a German or
/// Japanese Windows finds the same counters. Not thread-safe: one owner samples it at a time.
/// </para>
/// </summary>
internal sealed partial class PdhQuery : IDisposable
{
    private const uint FormatDouble = 0x00000200;
    private const uint FormatLarge = 0x00000400;
    private const uint MoreData = 0x800007D2;

    /// <summary>PDH_CSTATUS_VALID_DATA and PDH_CSTATUS_NEW_DATA; anything above is a bad reading.</summary>
    private const uint LastGoodStatus = 1;

    /// <summary><c>PDH_CSTATUS_INVALID_DATA</c>: read, but it makes no value.</summary>
    private const uint InvalidData = 0xC0000BBA;

    private readonly QueryHandle _handle;
    private readonly string _scope;
    private bool _collected;

    /// <summary>
    /// [S-23905] The instance names read so far. A wildcard counter has the same thousand names (every process on every GPU engine)
    /// second after second; one string each, kept, instead of a thousand made and dropped at every read.
    /// </summary>
    private readonly HashSet<string> _names = new(StringComparer.Ordinal);

    private PdhQuery(QueryHandle handle, string scope)
    {
        _handle = handle;
        _scope = scope;
    }

    /// <summary>Open an empty query; null (and one log line) when PDH refuses.</summary>
    /// <param name="scope">The log scope of the owner, so a failure is filed with the widget it affects.</param>
    public static PdhQuery? Open(string scope)
    {
        var status = PdhOpenQuery(0, 0, out var handle);

        if (status != 0 || handle.IsInvalid)
        {
            handle.Dispose();
            Log.Warn(scope, $"could not open a performance counter query: 0x{status:X8}");
            return null;
        }

        return new PdhQuery(handle, scope);
    }

    /// <summary>
    /// Add a counter by its English path, wildcards allowed (<c>\GPU Engine(*)\Utilization Percentage</c>).
    /// Null when this machine has no such counter — an absent counter is not an error, so it is not logged.
    /// </summary>
    public PdhCounter? Add(string englishPath)
    {
        if (_handle.IsClosed)
        {
            return null;
        }

        return PdhAddEnglishCounter(_handle, englishPath, 0, out var counter) == 0 && counter != 0
            ? new PdhCounter(counter)
            : null;
    }

    /// <summary>
    /// Take one reading of every counter in the query. A rate counter needs two, so the first
    /// collection after opening reports "no data yet" for those; that one is not worth a log line.
    /// </summary>
    public void Collect()
    {
        if (_handle.IsClosed)
        {
            return;
        }

        var status = PdhCollectQueryData(_handle);

        if (status != 0 && _collected)
        {
            Log.Debug(_scope, $"collecting performance counters returned 0x{status:X8}");
        }

        _collected = true;
    }

    /// <summary>A single-instance counter's value as of the last <see cref="Collect"/>; null when it has no good reading.</summary>
    public double? Double(PdhCounter counter)
    {
        if (_handle.IsClosed)
        {
            return null;
        }

        return PdhGetFormattedCounterValue(counter.Handle, FormatDouble, out _, out var value) == 0
            && value.Status <= LastGoodStatus
            && double.IsFinite(value.Value.Double)
                ? value.Value.Double
                : null;
    }

    /// <summary>A single-instance counter as a 64-bit integer (byte counts); null when it has no good reading.</summary>
    public long? Large(PdhCounter counter)
    {
        if (_handle.IsClosed)
        {
            return null;
        }

        return PdhGetFormattedCounterValue(counter.Handle, FormatLarge, out _, out var value) == 0
            && value.Status <= LastGoodStatus
                ? value.Value.Large
                : null;
    }

    /// <summary>Every instance of a wildcard counter, as doubles. Bad readings are left out.</summary>
    public List<(string Instance, double Value)> Doubles(PdhCounter counter)
    {
        var result = new List<(string, double)>(counter.Names.Count);
        ReadArray(counter, FormatDouble, (name, value) => result.Add((name, value.Double)));
        return result;
    }

    /// <summary>
    /// [S-24895] Every instance of a wildcard counter of a time not idle, none left out: one Windows gives no number for because it was idle for longer than the time
    /// between the reads (<see cref="InvalidData"/>: its load comes out under nothing) is 0, one it could not read for another reason is no number.
    /// </summary>
    public List<(string Instance, double Value)> Loads(PdhCounter counter)
    {
        var result = new List<(string, double)>(counter.Names.Count);
        ReadArray(counter, FormatDouble, (name, value) => result.Add((name, value.Double)), (name, status) => result.Add((name, status == InvalidData ? 0 : double.NaN)));
        return result;
    }

    /// <summary>Every instance of a wildcard counter, as 64-bit integers. Bad readings are left out.</summary>
    public List<(string Instance, long Value)> Larges(PdhCounter counter)
    {
        var result = new List<(string, long)>(counter.Names.Count);
        ReadArray(counter, FormatLarge, (name, value) => result.Add((name, value.Large)));
        return result;
    }

    private unsafe void ReadArray(PdhCounter counter, uint format, Action<string, Value> each, Action<string, uint>? bad = null)
    {
        if (_handle.IsClosed)
        {
            return;
        }

        // The instance list grows as processes start, so the room is asked for again a few times rather than once.
        for (var attempt = 0; attempt < 3; attempt++)
        {
            fixed (byte* room = counter.Room)
            {
                var size = (uint)counter.Room.Length;
                var read = PdhGetFormattedCounterArray(counter.Handle, format, ref size, out var count, (nint)room);
                if (read == 0 && room is not null)
                {
                    Hand(counter, (Item*)room, (int)count, each, bad);
                    return;
                }

                if (read != MoreData)
                {
                    return;
                }
            }

            // Only without any room does it say how much it needs.
            uint needed = 0;
            if (PdhGetFormattedCounterArray(counter.Handle, format, ref needed, out _, 0) != MoreData || needed == 0)
            {
                return;
            }

            counter.Room = GC.AllocateUninitializedArray<byte>((int)Math.Min(needed + (needed / 8), int.MaxValue), pinned: true);
        }
    }

    private unsafe void Hand(PdhCounter counter, Item* items, int count, Action<string, Value> each, Action<string, uint>? bad)
    {
        if (_names.Count > Math.Max(256, count * 4))
        {
            // Mostly names of processes that ended.
            _names.Clear();
        }

        var last = counter.Names;
        if (last.Count > count)
        {
            last.RemoveRange(count, last.Count - count);
        }

        var known = _names.GetAlternateLookup<ReadOnlySpan<char>>();
        for (var i = 0; i < count; i++)
        {
            if (i == last.Count)
            {
                last.Add(null);
            }

            var good = items[i].Status <= LastGoodStatus;
            if ((!good && bad is null) || items[i].Name is null)
            {
                continue;
            }

            var name = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(items[i].Name);
            if (last[i] is not { } kept || !name.SequenceEqual(kept))
            {
                if (!known.TryGetValue(name, out kept))
                {
                    kept = name.ToString();
                    _names.Add(kept);
                }

                last[i] = kept;
            }

            if (good)
            {
                each(kept, items[i].Value);
            }
            else
            {
                bad?.Invoke(kept, items[i].Status);
            }
        }
    }

    public void Dispose() => _handle.Dispose();

    /// <summary>The query handle. Closing it also frees every counter added to it.</summary>
    private sealed class QueryHandle : SafeHandle
    {
        public QueryHandle()
            : base(0, ownsHandle: true)
        {
        }

        public override bool IsInvalid => handle == 0;

        protected override bool ReleaseHandle() => PdhCloseQuery(handle) == 0;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct Value
    {
        [FieldOffset(0)]
        public double Double;

        [FieldOffset(0)]
        public long Large;
    }

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct Item
    {
        public char* Name;
        public uint Status;
        public Value Value;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FormattedValue
    {
        public uint Status;
        public Value Value;
    }

    [LibraryImport("pdh.dll", EntryPoint = "PdhOpenQueryW")]
    private static partial uint PdhOpenQuery(nint dataSource, nint userData, out QueryHandle query);

    [LibraryImport("pdh.dll", EntryPoint = "PdhAddEnglishCounterW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial uint PdhAddEnglishCounter(QueryHandle query, string path, nint userData, out nint counter);

    [LibraryImport("pdh.dll")]
    private static partial uint PdhCollectQueryData(QueryHandle query);

    [LibraryImport("pdh.dll")]
    private static partial uint PdhGetFormattedCounterValue(nint counter, uint format, out uint type, out FormattedValue value);

    [LibraryImport("pdh.dll", EntryPoint = "PdhGetFormattedCounterArrayW")]
    private static partial uint PdhGetFormattedCounterArray(nint counter, uint format, ref uint bufferSize, out uint itemCount, nint buffer);

    [LibraryImport("pdh.dll")]
    private static partial uint PdhCloseQuery(nint query);
}
