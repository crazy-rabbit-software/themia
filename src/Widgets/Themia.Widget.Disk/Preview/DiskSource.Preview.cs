using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Readings;

namespace Themia.App.Widgets.Meters;

/// <summary>[S-1917] Debug renders: the drive the config names is gone, and the readings the sample machine does not come to.</summary>
internal sealed partial class DiskSource
{
    public override MeterReading? AbsentReading => MeterReading.Unavailable(Str.WidgetsB_Disk_Unavailable.Format(("drive", Letter ?? "E:")));

    /// <summary>
    /// "one", "two", "three": the first samples after a start; "wide": both rates at their three digits; "rest": both still for
    /// four minutes; "stale": the counters stopped answering after an hour of readings.
    /// </summary>
    public override IReadOnlyDictionary<string, (MeterReading Reading, IReadOnlyList<SeriesPoint> Points)> Made
    {
        get
        {
            var hour = Enumerable.Range(0, 3600).Select(i => Rates(42 + (30 * Math.Sin(i / 97d)) + (i % 211 == 0 ? 640 : 0), 9 + (6 * Math.Sin(i / 61d)) + (i % 307 == 0 ? 210 : 0))).ToArray();
            SeriesPoint[] start = [Rates(12.6, 3.1), Rates(83, 24), Rates(41, 0.4)];
            SeriesPoint[] wide = [.. hour[..^1], Rates(888, 666)];
            SeriesPoint[] rest = [.. hour[..^240], .. Enumerable.Repeat(Rates(0, 0), 240)];
            return new Dictionary<string, (MeterReading Reading, IReadOnlyList<SeriesPoint> Points)>
            {
                ["one"] = Ending(start[..1]),
                ["two"] = Ending(start[..2]),
                ["three"] = Ending(start),
                ["wide"] = Ending(wide),
                ["rest"] = Ending(rest),
                ["stale"] = (MeterReading.Unavailable(Str.WidgetsB_Meters_Unavailable.Text()), hour),
            };
        }
    }

    /// <summary>A point of <paramref name="read"/> and <paramref name="write"/> MB/s.</summary>
    private static SeriesPoint Rates(double read, double write) => new((read + write) * 1024 * 1024, write * 1024 * 1024);

    /// <summary>The points with their last as the reading.</summary>
    private static (MeterReading Reading, IReadOnlyList<SeriesPoint> Points) Ending(SeriesPoint[] points)
        => (new MeterReading(1, MeterWords.Rate(points[^1].First), true, Value: points[^1].First, Second: points[^1].Second), points);
}
