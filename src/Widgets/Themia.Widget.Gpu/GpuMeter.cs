using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Facts;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Readings;
using Themia.Widget.Gpu;

namespace Themia.App.Widgets.Meters;

/// <summary>
/// [S-430] One graphics adapter as the meters' facts: is it busy, is its memory full, is it hot. Its load is the hub's series for
/// it ([S-2504]); its name, its memory, its sensors and whether it is there at all are the GPU feed's snapshots.
/// </summary>
internal sealed partial class GpuMeter : MeterSource
{
    private int _index;
    private IFeedWatch<GpuSnapshot>? _snapshots;
    private string? _thing;

    /// <summary>[S-24068] The adapter's load as a desktop icon.</summary>
    public override DeskThing? Icon(WidgetConfig config) => DeskThings.Of(Strings.Current, DeskReading.Gpu, _index.ToString(System.Globalization.CultureInfo.InvariantCulture));

    public override WidgetId Kind => new("gpu");

    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    /// <inheritdoc />
    public override CardOpen? Opens(WidgetConfig config) => GpuModule.Opens;

    /// <summary>[S-432] Caution from 70 %, Critical from 90 % (the processor's one rule, [S-18662]).</summary>
    public override MeterPressure PressureOf(MeterReading reading)
        => MeterPressures.For(PressureScale.Usage, reading.Available ? reading.Fraction : null);

    public override IReadOnlyList<Themia.Sdk.Bases.Gauge.GaugeSegment> Sections => MeterPressures.Sections(PressureScale.Usage);

    /// <summary>[S-18903] The chosen adapter in the title where the PC has more than one, by its short name (WR-77).</summary>
    public override string? Thing => _thing;

    public override void ApplyConfig(WidgetConfig config, IMeterFeed host)
        => _index = Math.Max(0, (config as IGpuAdapter)?.Adapter ?? 0);

    /// <summary>[S-430] [S-433] The adapters: the chosen one names the card; none at its place draws the meter absent.</summary>
    public override void Watch(ISystemFeeds hub, IMeterFeed host)
    {
        ArgumentNullException.ThrowIfNull(hub);
        ArgumentNullException.ThrowIfNull(host);
        Unwatch();
        _snapshots = hub.Watch(Sources.Gpu, snapshot => Name(snapshot, host));
        if (_snapshots.HasValue)
        {
            Name(_snapshots.Value, host);
        }
    }

    public override void Unwatch()
    {
        _snapshots?.Dispose();
        _snapshots = null;
    }

    /// <summary>[S-24835] One of the adapter's facts, as its own card says it.</summary>
    public override FactCard? Metric(MeterTold told, string key) => Detail() is { } detail ? GpuCards.Of(told.Locale, key, detail) : null;

    public override MeterFacts Say(MeterTold told)
    {
        ArgumentNullException.ThrowIfNull(told);
        return Say(told.Locale, ReadingTitle, told.Reading, told.Span, Detail());
    }

    /// <summary>[S-21392] The facts of a load, what its span did, and the adapter's memory and sensors.</summary>
    internal static MeterFacts Say(Locale locale, string title, MeterReading reading, MeterSpan span, GpuDetail? detail)
    {
        ArgumentNullException.ThrowIfNull(span);
        var most = Formatting.Percent(locale, 1);
        MeterWording? average = span.HasReadings ? MeterWords.Average(locale, Formatting.Percent(locale, span.Average), most) : default(MeterWording?);
        var facts = new MeterFacts(title, MeterWords.ShareFigure(locale, reading.Fraction ?? 0))
        {
            ShortTitles = Brief(locale, title),
            Share = reading.Fraction,
            Contexts = GpuFacts.Context(locale, detail, average),
        };
        if (average is null)
        {
            return facts;
        }

        var peak = MeterWords.Peak(locale, Formatting.Percent(locale, span.Highest), most);
        return facts with
        {
            Hover = MeterWords.During(locale, span, peak)[0].Text,
            Plot = new MeterPlot(span, 1),
        };
    }

    /// <summary>[S-21392] No adapter to read says so; in a card too small for the sentence, "No adapter".</summary>
    public override MeterFacts SayMissing(MeterTold told)
    {
        ArgumentNullException.ThrowIfNull(told);
        var facts = base.SayMissing(told);
        return facts with
        {
            ShortTitles = Brief(told.Locale, facts.Title),
            Contexts = told.Reading.Absent ? [.. facts.Contexts, GpuStr.Gpu_Missing.Text(told.Locale)] : facts.Contexts,
        };
    }

    /// <summary>"GPU" for "GPU (RTX 4070)" where the body names the card; the title bar cuts the whole name at its end.</summary>
    private static IReadOnlyList<string> Brief(Locale locale, string title)
        => GpuStr.WidgetsA_Catalog_Gpu_Label.Text(locale) is var label && label != title ? [label] : [];

    /// <summary>The chosen adapter's memory and sensors as the newest snapshot has them; null before the first or without them.</summary>
    private GpuDetail? Detail()
        => _snapshots is { HasValue: true } watch && _index < watch.Value.Details.Count ? watch.Value.Details[_index] : null;

    private void Name(GpuSnapshot snapshot, IMeterFeed host)
    {
        _thing = GpuTexts.Thing(snapshot.Adapters, _index);

        // [S-433] [S-1940] No adapter at all, or not the chosen one (an eGPU unplugged): the same card without a figure, and why.
        if (snapshot.Adapters.Count == 0 || _index >= snapshot.Readings.Count)
        {
            host.SetAbsent(snapshot.Adapters.Count == 0 ? Str.Details_Gpu_NoAdapter.Text() : Str.Details_Gpu_AdapterMissing.Text());
            return;
        }

        host.SetAbsent(null);
    }
}

/// <summary>[S-18903] The GPU card's title: the adapter in brackets where there are several.</summary>
internal static class GpuTexts
{
    /// <summary>The adapter at <paramref name="index"/> by its short name ("RTX 4070") where the PC has more than one; null for one or none.</summary>
    public static string? Thing(IReadOnlyList<GpuAdapter> adapters, int index)
    {
        ArgumentNullException.ThrowIfNull(adapters);
        return adapters.Count > 1 && index >= 0 && index < adapters.Count ? GpuRules.ShortName(adapters[index].Name) : null;
    }
}
