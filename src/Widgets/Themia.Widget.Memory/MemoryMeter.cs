using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.Memory;

namespace Themia.App.Widgets.Meters;

/// <summary>[S-1130] Physical memory as the meters' facts: am I running out, and what holds it.</summary>
internal sealed class MemoryMeter : MeterSource
{
    private IFeedWatch<MemorySnapshot?>? _memory;
    private IFeedWatch<PerformanceSnapshot>? _counts;

    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    /// <inheritdoc />
    public override CardOpen? Opens(WidgetConfig config) => MemoryModule.Opens;

    public override WidgetId Kind => new("memory");

    /// <summary>[S-1123] Caution from 70 %, Critical from 90 %.</summary>
    public override MeterPressure PressureOf(MeterReading reading)
        => MeterPressures.For(PressureScale.Usage, reading.Available ? reading.Fraction : null);

    public override IReadOnlyList<Themia.Sdk.Bases.Gauge.GaugeSegment> Sections => MeterPressures.Sections(PressureScale.Usage);

    /// <summary>[S-20964] What holds the most of it.</summary>
    public override ProcessSort? UsedBy => ProcessSort.Memory;

    public override IReadOnlyList<string> Titles => [ReadingName, MemoryStr.Styles_Memory_Short.Text()];

    public override MeterFacts Say(MeterTold told)
    {
        var read = _memory is { HasValue: true, Value: { } memory } ? memory : (MemorySnapshot?)null;
#if DEBUG
        read = _made ?? read;
#endif
        return Say(
            told.Locale,
            told.Reading,
            told.Span,
            read,
            _counts is { HasValue: true, Value.Figures: { } counts } ? counts : null,
            told.Programs,
            told.Now);
    }

    /// <summary>[S-1130] The facts of a share in use, what its span did, the memory there is and Windows' own counts.</summary>
    internal static MeterFacts Say(Locale locale, MeterReading reading, MeterSpan span, MemorySnapshot? memory, PerformanceFigures? counts, IReadOnlyList<MeterRow> programs, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(span);
        var most = Formatting.Percent(locale, 1);
        var share = Formatting.Percent(locale, reading.Fraction ?? 0);
        var facts = new MeterFacts(MemoryStr.WidgetsA_Catalog_Memory_Label.Text(locale), MeterWords.ShareFigure(locale, reading.Fraction ?? 0))
        {
            Share = reading.Fraction,
            Rows = [.. Rows(locale, span, counts)],
            RowsFirst = counts is { CommitLimit: > 0 } ? 1 : 0,
            Programs = programs,
            ProgramsTitles = [MemoryStr.Styles_Memory_HoldingMost.Text(locale)],
        };

        if (memory is { Total: > 0 } there)
        {
            var size = Formatting.Bytes(locale, there.Available);
            var total = Formatting.Bytes(locale, there.Total);
            var free = MemoryStr.Styles_Memory_Free.Format(locale, ("size", size));

            // Held at three digits, a computer's memory from nothing free to all of it, and at a whole share.
            var largest = Formatting.Bytes(locale, 888.0 * (1L << 30));
            var held = MeterWord.Of(largest).Value;
            MeterWording Shared(MemoryStr sentence) => new(sentence.Format(locale, ("percent", share), ("total", total)), sentence.Format(locale, ("percent", most), ("total", total)));
            facts = facts with
            {
                Lead = [MeterWord.In(free, size) with { Held = held }],
                ShortLead = [MeterWord.Of(size) with { Held = held }],
                ShortLeadContexts = [Shared(MemoryStr.Styles_Memory_FreeUsed), MemoryStr.Styles_Memory_FreeAlone.Text(locale)],
                FigureAtEnd = true,
                ShareName = MemoryStr.Styles_Memory_UsedAlone.Text(locale),
                SmallContexts = [new MeterWording(free, MemoryStr.Styles_Memory_Free.Format(locale, ("size", largest)))],
                Contexts = [MemoryStr.Styles_Memory_Of.Format(locale, ("total", total))],
                BesideContexts = [Shared(MemoryStr.Styles_Memory_UsedOf), MemoryStr.Styles_Memory_Of.Format(locale, ("total", total))],
            };
        }

        if (!span.HasReadings)
        {
            return facts;
        }

        MeterWording peak = span.PeakIsNow
            ? new MeterWording(Strings.Get(locale, Str.Readings_Highest), MeterWords.Peak(locale, most, most).Held)
            : MeterWords.Peak(locale, Formatting.Percent(locale, span.Highest), most);
        return facts with
        {
            Asides = span.PeakIsNow ? [.. MeterWords.During(locale, span, peak).Where(w => w.Span), new MeterWording(Strings.Format(locale, Str.Readings_Now, ("what", peak.Text)), peak.Held)] : MeterWords.During(locale, span, peak),
            LegendEnds = span.PeakIsNow ? [MeterWords.LegendEnds(locale, span, peak, now)[0], new MeterWording(Strings.Format(locale, Str.Readings_Now, ("what", peak.Text)), peak.Held)] : MeterWords.LegendEnds(locale, span, peak, now),
            Plot = new MeterPlot(span, 1),
        };
    }

    private static IEnumerable<MeterRow> Rows(Locale locale, MeterSpan span, PerformanceFigures? counts)
    {
        if (counts is { CommitLimit: > 0 } c)
        {
            var used = Math.Min(c.CommitTotal, c.CommitLimit);
            yield return MeterRow.Of(Strings.Get(locale, Str.Details_Memory_Committed), MeterWords.Of(locale, used, c.CommitLimit), share: (double)used / c.CommitLimit);
        }

        if (counts is { SystemCache: > 0 } cached)
        {
            yield return MeterRow.Of(MemoryStr.Styles_Memory_CachedFreed.Text(locale), Formatting.Bytes(locale, cached.SystemCache), Strings.Get(locale, Str.Details_Memory_Cached));
        }

        if (span.HasReadings)
        {
            yield return MeterWords.AverageRow(locale, Formatting.Percent(locale, span.Average), Formatting.Percent(locale, 1));
        }
    }

    public override void Watch(ISystemFeeds hub, IMeterFeed host)
    {
        ArgumentNullException.ThrowIfNull(hub);
        Unwatch();
        _memory = hub.Watch(Sources.Memory, _ => { });
        _counts = hub.Watch(Sources.Performance, _ => { });
    }

    public override void Unwatch()
    {
        _memory?.Dispose();
        _counts?.Dispose();
        (_memory, _counts) = (null, null);
    }

#if DEBUG
    private MemorySnapshot? _made;

    /// <summary>[S-1917] A PC of 32 GB with so much of it in use.</summary>
    public override void MakeUp(double share) => _made = new MemorySnapshot(32UL << 30, (ulong)((1 - share) * (32UL << 30)));
#endif
}
