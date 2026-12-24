using Themia.Core.SystemData;

namespace Themia.Sdk.Readings;

/// <summary>[S-21389] The points of a meter's series as they were read, for what a mean over parts of its span no longer says (a ping's losses and its silence).</summary>
/// <param name="Points">Oldest first.</param>
/// <param name="Added">How many the series ever had, the newest one counted, as its spans number them.</param>
public sealed record MeterPoints(IReadOnlyList<SeriesPoint> Points, long Added)
{
    public static MeterPoints None { get; } = new([], 0);

    /// <summary>The newest <paramref name="most"/> points of <paramref name="standIn"/> where a debug render makes them up, else of <paramref name="watch"/>.</summary>
    /// <param name="counted">How many points the spans have taken: a shorter span takes fewer of the ones made up, and numbers them by that.</param>
    public static MeterPoints Of(ISeriesWatch? watch, Func<int, IReadOnlyList<SeriesPoint>>? standIn, int most, long counted)
        => standIn is not null ? new(standIn(most), counted)
            : watch is not null ? new(watch.History(most), watch.Added)
            : None;
}
