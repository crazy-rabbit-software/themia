using Themia.App.Widgets.Details;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Themia.Sdk.Readings;

namespace Themia.Widget.GpuFacts;

/// <summary>Debug renders only (Preview/, [S-11850]): the states a GPU fact can be in, each from a made-up read ([S-22242], [S-22243]).</summary>
internal sealed partial class GpuMetricPart
{
    private const ulong Gb = 1UL << 30;

    private static readonly GpuDetail Sample = new("NVIDIA GeForce RTX 4070 Laptop GPU", 14, (ulong)(2.2 * Gb), 8 * Gb, Gb / 5, 16 * Gb, new GpuSensors(53, 2150, 1605, 8001));

    public override IReadOnlyList<PreviewRead> PreviewReads =>
    [
        new("unavailable", () => GpuCards.Unread(Strings.Current, key, GpuFactsStr.Details_Gpu_None.Text())),
        new("reading", () => GpuCards.Unread(Strings.Current, key, Strings.Get(Strings.Current, Str.Facts_Reading))),
        new("notReported", () => Read(Sample with { Load = null, DedicatedUsed = null, SharedUsed = null, Sensors = default })),
        new("integrated", () => Read(Sample with { Name = "Intel(R) Iris(R) Xe Graphics", DedicatedUsed = null, DedicatedTotal = 0, SharedUsed = 3 * Gb, Sensors = default })),
        new("several", () => GpuCards.Of(Strings.Current, key, Sample, several: true, Hour(3600))),
        .. GpuCards.Loads(key) ? (IReadOnlyList<PreviewRead>)[new("starting", () => GpuCards.Of(Strings.Current, key, Sample, load: Hour(3)))] : [],
        .. key switch
        {
            "dedicated" => (IReadOnlyList<PreviewRead>)
            [
                new("tight", () => Read(Sample with { DedicatedUsed = 6 * Gb })),
                new("nearlyFull", () => Read(Sample with { DedicatedUsed = (ulong)(7.6 * Gb) })),
            ],
            "temperature" =>
            [
                new("warm", () => Read(Sample with { Load = 88, Sensors = Sample.Sensors with { Celsius = 84 } })),
                new("hot", () => Read(Sample with { Load = 100, Sensors = Sample.Sensors with { Celsius = 97 } })),
                new("ownLimits", () => Read(Sample with { Load = 88, Sensors = Sample.Sensors with { Celsius = 88, Limits = (87, 95) } })),
            ],
            "fan" => [new("off", () => Read(Sample with { Load = 2, Sensors = Sample.Sensors with { FanRpm = 0 } }))],
            _ => [],
        },
    ];

    private FactCard Read(GpuDetail detail) => GpuCards.Of(Strings.Current, key, detail, load: Hour(3600));

    /// <summary>The load after <paramref name="seconds"/>: slow waves.</summary>
    private static MeterSpan Hour(int seconds)
    {
        var track = new MeterSpanTrack(MeterTiming.MaxSpanSeconds, 1);
        track.Take([.. Enumerable.Range(1 - seconds, seconds).Select(t => 0.24 - (0.1 * Math.Cos(t / 300.0)))], seconds);
        return track.Read();
    }
}
