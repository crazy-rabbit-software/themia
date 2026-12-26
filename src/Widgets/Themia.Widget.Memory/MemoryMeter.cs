using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.Memory;

namespace Themia.App.Widgets.Meters;

/// <summary>[S-1130] Physical memory as the meters' facts: am I running out, and what holds it.</summary>
internal sealed partial class MemoryMeter : MeterSource
{
    private IFeedWatch<MemorySnapshot?>? _memory;

    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    /// <inheritdoc />
    public override CardOpen? Opens(WidgetConfig config) => MemoryModule.Opens;

    /// <summary>[S-24068] The memory in use as a desktop icon.</summary>
    public override DeskThing? Icon(WidgetConfig config) => DeskThings.Of(Strings.Current, DeskReading.Memory);

    public override WidgetId Kind => new("memory");

    /// <summary>[S-1123] Caution from 70 %, Critical from 90 %.</summary>
    public override MeterPressure PressureOf(MeterReading reading)
        => MeterPressures.For(PressureScale.Usage, reading.Available ? reading.Fraction : null);

    public override IReadOnlyList<Themia.Sdk.Bases.Gauge.GaugeSegment> Sections => MeterPressures.Sections(PressureScale.Usage);

    public override IReadOnlyList<string> Titles => [ReadingName, MemoryStr.Styles_Memory_Short.Text()];

    public override MeterFacts Say(MeterTold told)
    {
        var read = _memory is { HasValue: true, Value: { } memory } ? memory : (MemorySnapshot?)null;
        PreviewRead(ref read);
        return Say(
            told.Locale,
            told.Reading,
            told.Span,
            read);
    }

    /// <summary>[S-1130] The facts of a share in use, what its span did and the memory there is.</summary>
    internal static MeterFacts Say(Locale locale, MeterReading reading, MeterSpan span, MemorySnapshot? memory)
    {
        ArgumentNullException.ThrowIfNull(span);
        var most = Formatting.Percent(locale, 1);
        var facts = new MeterFacts(MemoryStr.WidgetsA_Catalog_Memory_Label.Text(locale), MeterWords.ShareFigure(locale, reading.Fraction ?? 0))
        {
            Share = reading.Fraction,
        };

        if (memory is { Total: > 0 } there)
        {
            var size = Formatting.Bytes(locale, there.Available);
            var free = MemoryStr.Styles_Memory_Free.Format(locale, ("size", size));

            var largest = Formatting.Bytes(locale, 888.0 * (1L << 30));
            facts = facts with
            {
                ShareName = MemoryStr.Styles_Memory_UsedAlone.Text(locale),

                // Held at three digits, a computer's memory from nothing free to all of it.
                Contexts = [new MeterWording(free, MemoryStr.Styles_Memory_Free.Format(locale, ("size", largest)))],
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
            Hover = MeterWords.During(locale, span, peak)[0].Text,
            Plot = new MeterPlot(span, 1),
        };
    }

    public override void Watch(ISystemFeeds hub, IMeterFeed host)
    {
        ArgumentNullException.ThrowIfNull(hub);
        Unwatch();
        _memory = hub.Watch(Sources.Memory, _ => { });
    }

    public override void Unwatch()
    {
        _memory?.Dispose();
        _memory = null;
    }

    /// <summary>[S-1917] A debug render's made-up memory in place of the one read; nothing in the shipped app (Preview/).</summary>
    partial void PreviewRead(ref MemorySnapshot? read);
}
