using Themia.Core.Widgets;

namespace Themia.Widget.TopProcesses;

/// <summary>[S-22186] The made-up processes a render shows. Pure.</summary>
public static class SampleRows
{
    /// <summary>
    /// A PC's worth of processes, <paramref name="count"/>, each <paramref name="read"/> ranked the other way round and named after it ("read2-017").
    /// None carries a process id, and each says that it has no executable: a live id would have Windows asked for the program behind it, and the
    /// picture would show this PC's.
    /// </summary>
    public static IReadOnlyList<ProcessSample> Many(int read, int count = 300)
        => [.. Enumerable.Range(0, count).Select(i => new ProcessSample(
            $"read{read}-{i:000}",
            Cpu: (read % 2 == 0 ? i + 1 : count - i) / (4.0 * count),
            Memory: (1 + i) * 4L * 1024 * 1024,
            Image: string.Empty))];
}
