using Themia.App.Widgets.Details;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;

namespace Themia.Widget.PingFacts;

/// <summary>Debug renders only (Preview/, [S-11850]): the states of a ping fact, made up from no probe of any machine.</summary>
internal sealed partial class PingMetricPart
{
    public override IReadOnlyList<PreviewRead> PreviewReads =>
    [
        Read("reading", 0, _ => 12),
        Read("few", 3, i => 12 + i),
        Read("offline", 720, _ => null),
        Read("silent", 720, i => i > 712 ? null : 12 + (i % 3)),
        Read("lossy", 720, i => i % 97 == 0 || i is 668 or 669 or 690 or 704 ? null : 24 + (i * 7 % 11)),
        Read("slow", 720, i => 1150 + (i * 37 % 400)),
    ];

    /// <summary><paramref name="count"/> probes, each its answer in ms or null for none.</summary>
    private PreviewRead Read(string state, int count, Func<int, double?> answer)
        => new(state, () => PingCards.Of(Strings.Current, key, new PingRead(
            HostAddress.DefaultPingHost,
            60,
            [.. Enumerable.Range(0, count).Select(answer).Select(a => a is { } ms ? new SeriesPoint(ms) : new SeriesPoint(0, Missed: true))],
            count)));
}
