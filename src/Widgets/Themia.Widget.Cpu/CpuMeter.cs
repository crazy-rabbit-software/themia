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
using Themia.Widget.Cpu;

namespace Themia.App.Widgets.Meters;

/// <summary>[S-1140] Processor load across all cores as the meters' facts: is it busy, and with what.</summary>
internal sealed class CpuMeter : MeterSource
{
    private IFeedWatch<CpuFigures>? _figures;

    /// <summary>[S-11912] At a moment pointed at on a history of its subject, the reading shows its value then.</summary>
    public override LinkTopic<InstantLink>? Instant => LinkTopics.HoveredInstant;

    /// <inheritdoc />
    public override CardOpen? Opens(WidgetConfig config) => CpuModule.Opens;

    public override WidgetId Kind => new("cpu");

    /// <summary>[S-1123] Caution from 70 %, Critical from 90 %.</summary>
    public override MeterPressure PressureOf(MeterReading reading)
        => MeterPressures.For(PressureScale.Usage, reading.Available ? reading.Fraction : null);

    public override IReadOnlyList<Themia.Sdk.Bases.Gauge.GaugeSegment> Sections => MeterPressures.Sections(PressureScale.Usage);

    /// <summary>[S-20964] What uses the processor most.</summary>
    public override ProcessSort? UsedBy => ProcessSort.Cpu;

    public override MeterFacts Say(MeterTold told)
    {
        return Say(told.Locale, told.Reading, told.Span, _figures is { HasValue: true, Value: { } read } ? read : null, told.Programs, told.Now);
    }

    /// <summary>[S-1140] The facts of a load, what its span did and the processor's figures.</summary>
    internal static MeterFacts Say(Locale locale, MeterReading reading, MeterSpan span, CpuFigures? figures, IReadOnlyList<MeterRow> programs, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(span);
        var most = Formatting.Percent(locale, 1);
        var warm = figures?.Temperature is { } t ? CpuDetailRules.Celsius(locale, t.Celsius) : null;
        var facts = new MeterFacts(CpuStr.WidgetsA_Catalog_Cpu_Label.Text(locale), MeterWords.ShareFigure(locale, reading.Fraction ?? 0))
        {
            Share = reading.Fraction,
            Rows = [.. Rows(locale, figures, warm)],
            Programs = programs,
            ProgramsTitles = [Strings.Get(locale, Str.Readings_UsingMost)],
        };
        if (!span.HasReadings)
        {
            return facts;
        }

        var average = MeterWords.Average(locale, Formatting.Percent(locale, span.Average), most);
        var peak = MeterWords.Peak(locale, Formatting.Percent(locale, span.Highest), most);
        return facts with
        {
            Contexts = warm is null ? [average] : [MeterWords.And(locale, average, warm), average],
            Rows = [.. facts.Rows.Select((r, i) => i == 0 && warm is not null ? r with { Line = MeterWords.During(locale, span, average) } : r)],
            Asides = MeterWords.During(locale, span, peak),
            LegendEnds = MeterWords.LegendEnds(locale, span, peak, now),
            Plot = new MeterPlot(span, 1),
        };
    }

    private static IEnumerable<MeterRow> Rows(Locale locale, CpuFigures? figures, string? warm)
    {
        if (warm is not null)
        {
            yield return MeterRow.Of(CpuStr.Styles_Cpu_Temperature.Text(locale), warm);
        }

        if (figures?.Mhz is { } mhz && mhz > 0)
        {
            var speed = CpuDetailRules.Gigahertz(locale, mhz);
            yield return MeterRow.Of(
                CpuStr.Styles_Cpu_SpeedNow.Text(locale),
                figures.BaseMhz is { } normal && normal > 0 ? CpuStr.Styles_Cpu_SpeedOfBase.Format(locale, ("speed", speed), ("base", LocaleFormat.Number(locale, normal / 1000, 1))) : speed,
                CpuStr.Styles_Cpu_Speed.Text(locale));
        }

        if (figures?.Uptime is { } up)
        {
            yield return MeterRow.Of(CpuStr.Styles_Cpu_RunningFor.Text(locale), Formatting.Duration(locale, up, 2), CpuStr.Styles_Cpu_Running.Text(locale));
        }
    }

    public override void Watch(ISystemFeeds hub, IMeterFeed host)
    {
        ArgumentNullException.ThrowIfNull(hub);
        _figures?.Dispose();
        _figures = hub.Watch(Sources.Processor, _ => { });
    }

    public override void Unwatch()
    {
        _figures?.Dispose();
        _figures = null;
    }
}
