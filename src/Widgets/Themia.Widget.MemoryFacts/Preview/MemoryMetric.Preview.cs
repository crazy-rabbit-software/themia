using Themia.App.Services.SystemData;
using Themia.App.Widgets.Details;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Facts;

namespace Themia.Widget.MemoryFacts;

/// <summary>Debug renders only (Preview/, [S-11850]): the states a memory fact can be in, each from made-up figures ([S-22250], [S-22251]).</summary>
internal sealed partial class MemoryMetricPart
{
    private const ulong Gb = 1UL << 30;

    private static readonly PerformanceSnapshot Sample = new(
        new PerformanceFigures((ulong)(21.4 * Gb), (ulong)(36.5 * Gb), 32 * Gb, (ulong)(15.4 * Gb), (ulong)(9.8 * Gb), 912UL << 20, 448UL << 20, 1000, 200, 3000),
        new PagefileUsage((ulong)(4.5 * Gb), 318UL << 20));

    public override IReadOnlyList<PreviewRead> PreviewReads =>
    [
        new("reading", () => Read(default)),
        .. key switch
        {
            "available" => (IReadOnlyList<PreviewRead>)
            [
                new("starting", () => MemoryCards.Of(Strings.Current, key, Sample, Hour(3, 0.48))),
                new("tight", () => Read(Figures(f => f with { PhysicalAvailable = 7 * Gb }))),
                new("nearlyFull", () => Read(Figures(f => f with { PhysicalAvailable = 2 * Gb }))),
            ],
            "committed" =>
            [
                new("tight", () => Read(Figures(f => f with { CommitTotal = 28 * Gb }))),
                new("nearlyFull", () => Read(Figures(f => f with { CommitTotal = 35 * Gb }))),
                new("notReported", () => Read(Figures(f => f with { CommitLimit = 0 }))),
                new("noPageFile", () => Read(Sample with { Pagefile = new PagefileUsage(0, 0) })),
            ],
            "pageFile" =>
            [
                new("noPageFile", () => Read(Sample with { Pagefile = new PagefileUsage(0, 0) })),
                new("notReported", () => Read(Sample with { Pagefile = null })),
            ],
            _ => [],
        },
    ];

    private static PerformanceSnapshot Figures(Func<PerformanceFigures, PerformanceFigures> change) => Sample with { Figures = change(Sample.Figures!.Value) };

    private static readonly IReadOnlyList<FactProgram> Programs =
        [.. new[] { ("Blender", 6200L), ("Photos", 1400L), ("Notepad", 210L), ("Calculator", 64L) }.Select(p => new FactProgram(p.Item1, null, null, new ProcessSample(p.Item1, 0, p.Item2 << 20)))];

    private FactCard Read(PerformanceSnapshot read)
        => MemoryCards.Of(Strings.Current, key, read, read.Figures is { } f ? Hour(3600, (double)f.PhysicalAvailable / f.PhysicalTotal) : null, Users(Programs));

    /// <summary>The available share after <paramref name="seconds"/>: slow waves that end at <paramref name="now"/>.</summary>
    private static MeterSpan Hour(int seconds, double now)
    {
        var track = new MeterSpanTrack(MeterTiming.MaxSpanSeconds, 1);
        track.Take([.. Enumerable.Range(1 - seconds, seconds).Select(t => now + (0.05 * (1 - Math.Cos(t / 300.0))))], seconds);
        return track.Read();
    }
}
