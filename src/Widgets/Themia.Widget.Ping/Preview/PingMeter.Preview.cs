using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;

namespace Themia.App.Widgets.Meters;

/// <summary>Debug renders only ([S-1917]): the states no sample machine is in.</summary>
internal sealed partial class PingMeter
{
    private static readonly SeriesPoint Lost = new(0, Missed: true);

    /// <summary>As the hub hands an unanswered probe on: its baseline fraction, and the prober's own reason, without which the feed takes the source for stopped ([S-20968]).</summary>
    private static MeterReading Silent => new(0, "--", false, Value: 0, Reason: $"1.1.1.1 · {Str.Shell_Ping_TimedOut.Text()}");

    /// <summary>[S-21386] A host that never answered.</summary>
    public override MeterReading? AbsentReading => Silent;

    /// <summary>[S-21386] [S-21387] Silent for three minutes after an hour with a loss now and then; losing answers; as slow as it gets; the first answers.</summary>
    public override IReadOnlyDictionary<string, (MeterReading Reading, IReadOnlyList<SeriesPoint> Points)> Made { get; }
        = new Dictionary<string, (MeterReading, IReadOnlyList<SeriesPoint>)>
        {
            ["offline"] = (Silent, [.. Answers(684, 12), .. Enumerable.Repeat(Lost, 36)]),
            ["lossy"] = (Of(41), Answers(720, 41, lost: 24)),
            ["slow"] = (Of(1240), Answers(720, 640, lost: 9)),
            ["quiet"] = (Of(3), Answers(720, 3)),
            ["first"] = (Of(12), Answers(3, 12)),
        };

    private static MeterReading Of(double ms) => new(Math.Clamp(ms / PingStats.LatencyCeilingMs, 0, 1), Formatting.Latency(ms), true, Value: ms);

    private static SeriesPoint[] Answers(int count, double ms, int lost = 0)
        => [.. Enumerable.Range(0, count).Select(i => lost > 0 && i % lost == 4 ? Lost : new SeriesPoint(ms * (1 + (0.12 * Math.Sin(i * 0.9)) + (i % 53 == 17 ? 0.8 : 0))))];
}
