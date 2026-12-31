using Themia.Core.SystemData;
using Themia.Core.Widgets;

namespace Themia.Sdk.Readings;

/// <summary>
/// [S-20950] What a series did over a span: cut into equal parts, each with its mean and its peak, and what the whole amounts to. A part
/// before the first reading, or without one, is a gap (NaN).
/// </summary>
/// <param name="Seconds">The span asked for.</param>
/// <param name="Means">Each part's mean, oldest first.</param>
/// <param name="Peaks">Each part's highest value.</param>
/// <param name="Last">The absolute number of the newest part: parts are joined by it, so a drawn line does not shimmer as the span moves on.</param>
public sealed record MeterSpan(int Seconds, IReadOnlyList<double> Means, IReadOnlyList<double> Peaks, long Last)
{
    /// <summary>A span nothing is known of.</summary>
    public static MeterSpan Empty { get; } = new(MeterTiming.MaxSpanSeconds, [], [], 0);

    /// <summary>The mean of every reading; not finite without one.</summary>
    public double Average { get; init; } = double.NaN;

    public double Highest { get; init; } = double.NaN;

    public double Lowest { get; init; } = double.NaN;

    /// <summary>The newest reading.</summary>
    public double Now { get; init; } = double.NaN;

    /// <summary>The part <see cref="Highest"/> is in; -1 without a reading.</summary>
    public int PeakPart { get; init; } = -1;

    /// <summary>How long ago <see cref="Highest"/> was read.</summary>
    public TimeSpan PeakAgo { get; init; }

    /// <summary>Whether the highest is now: read in the newest two parts.</summary>
    public bool PeakIsNow => PeakPart >= 0 && PeakPart >= Peaks.Count - 2;

    /// <summary>How long it has read nothing (a drive at rest); zero while it reads something.</summary>
    public TimeSpan Quiet { get; init; }

    /// <summary>A rate's sum over time: what was moved.</summary>
    public double Moved { get; init; }

    /// <summary>How much of the span there are readings of, the whole span once it is full.</summary>
    public TimeSpan Filled { get; init; }

    public bool HasReadings => PeakPart >= 0;

    /// <summary>[S-22604] The newest readings themselves, oldest first, one for each update: what the bars are. A reading that said nothing is NaN.</summary>
    public IReadOnlyList<double> Readings { get; init; } = [];

    /// <summary>[S-23522] How many readings it ever kept, the newest of <see cref="Readings"/> the last: what says a graph moved on by one.</summary>
    public long Kept { get; init; }

    /// <summary>[S-24221] How many of the newest readings its graph is of, however narrow it is; 0: as many as have a bar each.</summary>
    public int Covers { get; init; }

    /// <summary>
    /// [S-21387] Which of <see cref="Readings"/> were asked in vain. A moment nobody asked in (the PC slept) is a gap, not a miss.
    /// </summary>
    /// <param name="points">The newest points of the series, oldest first, the newest one <see cref="Readings"/>' newest.</param>
    public IReadOnlyList<bool> Missed(IReadOnlyList<SeriesPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        return [.. Enumerable.Range(points.Count - Readings.Count, Readings.Count).Select(i => i >= 0 && points[i].Missed)];
    }
}

/// <summary>
/// [S-20950] The parts of one series over one span, kept as its readings come in: an hour at a reading a second is folded once, never the
/// 3600 points again each second.
/// </summary>
public sealed class MeterSpanTrack
{
    /// <summary>The most parts a span is cut into: half a minute of an hour.</summary>
    public const int Parts = 120;

    /// <summary>[S-22604] The most readings kept for the bars: more than the widest card has room for.</summary>
    public const int MostReadings = 500;

    private readonly double _atRest;
    private readonly int _seconds;
    private readonly int _period;
    private readonly int _size;
    private readonly int _count;
    private readonly LinkedList<Part> _parts = [];
    private readonly Queue<double> _readings = new();
    private readonly int _every;
    private readonly int _most;
    private readonly bool _whole;
    private long _first = -1;
    private long _busy = -1;
    private double _now = double.NaN;

    private sealed class Part(long id)
    {
        public readonly long Id = id;
        public double Sum;
        public int Count;
        public double Top = double.NegativeInfinity;
        public double Low = double.PositiveInfinity;
        public long TopAt;
    }

    /// <param name="spanSeconds">The span, one of <see cref="MeterTiming.SpanChoices"/>, which its graph is then of; <see cref="MeterTiming.Automatic"/>: all the hub keeps, the graph its newest readings, a bar each ([S-24221]).</param>
    /// <param name="periodSeconds">The series' spacing.</param>
    /// <param name="atRest">A value under it is nothing (<see cref="MeterWords.AtRest"/> for a rate): what <see cref="MeterSpan.Quiet"/> counts.</param>
    /// <param name="barSeconds">[S-22604] How far apart the kept readings lie; 0: every one. For a value that hardly moves (a battery's charge).</param>
    public MeterSpanTrack(int spanSeconds, int periodSeconds, double atRest = 0, int barSeconds = 0)
    {
        _atRest = atRest;
        _whole = spanSeconds != MeterTiming.Automatic;
        _seconds = _whole ? MeterTiming.NearestSpan(spanSeconds) : MeterTiming.MaxSpanSeconds;
        _period = Math.Max(1, periodSeconds);
        Points = MeterTiming.Points(_seconds, _period);
        _size = Math.Max(1, Points / Parts);
        _count = Math.Max(2, Points / _size);
        _every = _whole ? 1 : Math.Max(1, barSeconds / _period);

        // Half as much again: the oldest step of a graph is then whole however few of them there are, and stands until it leaves.
        _most = _whole ? Math.Max(MostReadings, Points * 3 / 2) : MostReadings;
        Wanted = Math.Max(Points, Math.Min(_most * _every, SeriesHistory.Points(_period)));
    }

    /// <summary>[S-24830] The spacing it was made for: a series read at another is another's to fold.</summary>
    public int PeriodSeconds => _period;

    /// <summary>The readings a span holds.</summary>
    public int Points { get; }

    /// <summary>The newest readings it asks a series for: the span's and the bars'.</summary>
    public int Wanted { get; }

    /// <summary>How many readings of the series it has taken or passed.</summary>
    public long Added { get; private set; }

    /// <summary>
    /// Take the newest <paramref name="values"/> of the series, oldest first, <paramref name="added"/> being all it ever had: ones taken
    /// before are skipped, and a series begun again begins this again.
    /// </summary>
    public void Take(ReadOnlySpan<double> values, long added)
    {
        if (added < Added)
        {
            _parts.Clear();
            _readings.Clear();
            (Added, _first, _busy, _now) = (0, -1, -1, double.NaN);
        }

        var fresh = (int)Math.Min(values.Length, added - Added);
        Added = added - fresh;
        foreach (var value in values[(values.Length - fresh)..])
        {
            Add(value);
        }
    }

    private void Add(double value)
    {
        var at = Added++;
        var id = at / _size;
        if (_parts.Last?.Value is not { } part || part.Id != id)
        {
            part = new Part(id);
            _parts.AddLast(part);
            while (_parts.First!.Value.Id <= id - _count)
            {
                _parts.RemoveFirst();
            }
        }

        if (at % _every == 0)
        {
            _readings.Enqueue(value);
            if (_readings.Count > _most)
            {
                _readings.Dequeue();
            }
        }

        _now = value;
        if (!double.IsFinite(value))
        {
            return;
        }

        _first = _first < 0 ? at : _first;
        _busy = value > 0 && value >= _atRest ? at : _busy;
        part.Sum += value;
        part.Count++;
        part.Low = Math.Min(part.Low, value);
        if (value >= part.Top)
        {
            (part.Top, part.TopAt) = (value, at);
        }
    }

    /// <summary>The span as it is now.</summary>
    public MeterSpan Read()
    {
        var last = Added > 0 ? (Added - 1) / _size : 0;
        var (means, peaks) = (new double[_count], new double[_count]);
        Array.Fill(means, double.NaN);
        Array.Fill(peaks, double.NaN);
        double sum = 0;
        long count = 0;
        Part? top = null;
        var low = double.PositiveInfinity;
        foreach (var part in _parts)
        {
            var index = (int)(part.Id - last) + _count - 1;
            if (part.Count == 0 || index < 0)
            {
                continue;
            }

            (means[index], peaks[index]) = (part.Sum / part.Count, part.Top);
            (sum, count, low) = (sum + part.Sum, count + part.Count, Math.Min(low, part.Low));
            top = top is null || part.Top >= top.Top ? part : top;
        }

        var kept = Added > 0 ? ((Added - 1) / _every) + 1 : 0;
        if (top is null)
        {
            return new MeterSpan(_seconds, means, peaks, last) { Readings = [.. _readings], Kept = kept, Covers = _whole ? Points : 0 };
        }

        return new MeterSpan(_seconds, means, peaks, last)
        {
            Readings = [.. _readings],
            Kept = kept,
            Covers = _whole ? Points : 0,
            Average = sum / count,
            Highest = top.Top,
            Lowest = low,
            Now = _now,
            PeakPart = (int)(top.Id - last) + _count - 1,
            PeakAgo = TimeSpan.FromSeconds((Added - 1 - top.TopAt) * _period),
            Quiet = TimeSpan.FromSeconds((Added - 1 - Math.Max(_busy, _first)) * _period),
            Moved = sum * _period,
            Filled = TimeSpan.FromSeconds(Math.Min(_seconds, (Added - _first) * _period)),
        };
    }
}
