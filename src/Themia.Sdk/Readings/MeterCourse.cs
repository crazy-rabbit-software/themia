namespace Themia.Sdk.Readings;

/// <summary>
/// [S-22604] [S-24221] What stands in each slot of a field a history is drawn in, the bars' and the line's alike. By itself a slot is one update and as
/// many of the newest stand as have room. Of a chosen span the whole of it stands: where its updates have no room each, a slot is a step of several, a
/// share's their mean and a rate's or an answer's their highest. A step stands once its last update is in and never changes after ([S-1829]). Pure.
/// </summary>
internal sealed class MeterCourse
{
    private readonly IReadOnlyList<MeterPlot?> _plots;
    private readonly IReadOnlyList<bool> _missed;
    private readonly int _size, _open;
    private readonly bool _mean;

    private MeterCourse(IReadOnlyList<MeterPlot?> plots, int most)
    {
        _plots = plots;
        var plot = plots.FirstOrDefault(static p => p is not null);
        _missed = plot?.Missed ?? [];
        _mean = plot?.Top is 1;
        Slots = most;
        _size = 1;
        if (plot?.Span is { Covers: > 0 } span)
        {
            _size = (int)Math.Ceiling((double)span.Covers / Slots);
            Slots = Math.Max(2, (int)Math.Ceiling((double)span.Covers / _size));
        }

        var kept = plot?.Span.Kept ?? 0;
        var read = plots.Max(static p => p?.Span.Readings.Count ?? 0);
        _open = (int)(kept % _size);
        (Last, Known) = (kept / _size, Math.Max(0, read - _open) / _size);
        if (Known == 0 && read > 0)
        {
            // Just begun: the step under way, or an hour's graph would stay empty for minutes.
            (_open, Known) = (0, 1);
        }
    }

    /// <summary>The course of <paramref name="plots"/>, two directions' together, in a field <paramref name="width"/> wide.</summary>
    /// <param name="fine">[S-24834] A small graph among others: its slots are half as wide.</param>
    public static MeterCourse Of(IReadOnlyList<MeterPlot?> plots, double width, bool fine = false) => new(plots, MeterBars.Updates(width, fine));

    /// <summary>[S-24902] The same where <paramref name="most"/> slots have room.</summary>
    public static MeterCourse Within(IReadOnlyList<MeterPlot?> plots, int most) => new(plots, Math.Clamp(most, 1, MeterSpanTrack.MostReadings));

    /// <summary>How many slots the field has.</summary>
    public int Slots { get; }

    /// <summary>How many of the newest have something read.</summary>
    public int Known { get; }

    /// <summary>[S-23522] How many the history ever had: what says it moved on by one.</summary>
    public long Last { get; }

    /// <summary>What <paramref name="series"/> was in the slot <paramref name="fromNow"/> from the newest; not a number where nothing was read.</summary>
    public double Value(int series, int fromNow)
    {
        var read = _plots[series]?.Span.Readings ?? [];
        var (sum, count, most) = (0.0, 0, double.NegativeInfinity);
        for (var i = First(fromNow); i < First(fromNow + 1) && i < read.Count; i++)
        {
            if (read[^(i + 1)] is var value && double.IsFinite(value))
            {
                (sum, count, most) = (sum + value, count + 1, Math.Max(most, value));
            }
        }

        return count == 0 ? double.NaN : _mean ? sum / count : most;
    }

    /// <summary>[S-21387] Whether the slot was asked in vain, wholly.</summary>
    public bool Missed(int fromNow)
    {
        for (var i = First(fromNow); i < First(fromNow + 1) && i < _missed.Count; i++)
        {
            if (_missed[^(i + 1)])
            {
                return true;
            }
        }

        return false;
    }

    private int First(int fromNow) => _open + (fromNow * _size);
}
