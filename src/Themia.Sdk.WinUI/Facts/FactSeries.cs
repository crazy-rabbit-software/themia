using Themia.App.Services;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Readings;

namespace Themia.Sdk.WinUI.Facts;

/// <summary>
/// [S-21971] The last hour of one of the hub's charted series for a card's graph: held only while the card's box may show it, each reading
/// folded once. The hub keeps a series' history only while something wants it, so a card that opened it itself starts with what there is.
/// </summary>
public sealed class FactSeries
{
    private readonly Func<SeriesPoint, double> _value;
    private ISeriesWatch? _watch;
    private MeterSpanTrack? _track;
    private SeriesInterest _series;

    /// <param name="value">What a point is worth; none: its first value.</param>
    public FactSeries(Func<SeriesPoint, double>? value = null) => _value = value ?? (static p => p.First);

    /// <summary>The newest reading; null before one, or while the series is not held.</summary>
    public MeterReading? Latest => _watch?.Latest;

    /// <summary>What the series did in the last hour; null while it is not held.</summary>
    public MeterSpan? Span
    {
        get
        {
            if (_watch is not { } watch || _track is not { } track)
            {
                return null;
            }

            if (track.PeriodSeconds != _series.Key.PeriodSeconds)
            {
                // [S-24830] Read at another cadence: its history lies on other seconds.
                _track = track = Track(_series);
            }

            if (watch.Added != track.Added)
            {
                var missing = watch.Added < track.Added ? watch.Added : watch.Added - track.Added;
                track.Take([.. watch.History((int)Math.Min(track.Wanted, missing)).Select(_value)], watch.Added);
            }

            return track.Read();
        }
    }

    /// <summary>Hold <paramref name="series"/> where <paramref name="wanted"/>, else let go; <paramref name="changed"/>: a reading came in.</summary>
    public void Hold(ISystemFeeds hub, SeriesInterest series, bool wanted, Action changed)
    {
        ArgumentNullException.ThrowIfNull(hub);
        if (!wanted)
        {
            Release();
            return;
        }

        if (_watch is not null && _series == series)
        {
            return;
        }

        Release();
        _series = series;
        _track = Track(series);
        _watch = hub.WatchSeries(series, _ => changed());
    }

    private static MeterSpanTrack Track(SeriesInterest series)
        => new(MeterTiming.Automatic, series.Key.PeriodSeconds, barSeconds: series.Key.Source == SystemSource.Battery ? MeterTiming.ChargeBarSeconds : 0);

    /// <summary>Let go; safe when nothing is held.</summary>
    public void Release()
    {
        _watch?.Dispose();
        _watch = null;
        _track = null;
    }
}
