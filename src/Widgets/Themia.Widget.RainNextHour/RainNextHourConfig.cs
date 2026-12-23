using System.Text.Json.Serialization;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Widget.RainNextHour;

namespace Themia.Core.Model;

/// <summary>
/// [S-5120] [S-19850] Rain in the next two hours at a place: a weather-family config like air quality, and a single metric's
/// (<see cref="IMetricGraph"/>: its style, its trend, its graph's chart look; its one span is its kind's two hours).
/// </summary>
public sealed class RainNextHourConfig : WeatherConfig, IInterests, IMetricGraph
{
    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public MetricTrend Trend { get; set; }

    /// <inheritdoc />
    [JsonIgnore]
    public MetricHistory History => RainKind.Kind.History;

    /// <inheritdoc />
    [JsonIgnore]
    public MetricGraph? Graph => RainKind.Kind.Graph;

    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Span { get; set; }

    /// <summary>[S-14703] How its quarters are drawn: its kind's graph's default (Bars) unless another is stored.</summary>
    [JsonIgnore]
    public ChartType Chart
    {
        get => ChartStored ?? DefaultChart;
        set => ChartStored = value == DefaultChart ? null : value;
    }

    /// <summary>[S-14710] The chart type stored: only one other than its kind's default.</summary>
    [JsonPropertyName("chart")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ChartType? ChartStored { get; set; }

    /// <summary>[S-19401] An item's graph is Simple, no words written ([S-17601]): no Detailed to choose.</summary>
    ChartDetail IChartLooks.Detail
    {
        get => ChartDetail.Simple;
        set { }
    }

    /// <summary>
    /// [S-19850] Its style: Graph below by default (it was a chart widget, [S-19841]); always written, since the enum's own
    /// default (the thin row) is not its. Its kind's <see cref="MetricKind.DefaultStyle"/> (a test holds the two the same); never
    /// read from the kind here: the kind makes a config to learn its type.
    /// </summary>
    public MetricStyle Style { get; set; } = MetricStyle.GraphBelow;

    MetricKind IMetricStyle.Kind => RainKind.Kind;

    /// <summary>[S-14710] The types its graph offers.</summary>
    [JsonIgnore]
    public IReadOnlyList<ChartType> ChartTypes => MetricGraphs.Types(Graph);

    [JsonIgnore]
    public ChartType DefaultChart => MetricGraphs.Default(Graph);

    bool IChartLooks.OffersDetail => false;

    /// <summary>[S-20660] The weather's shared cadence ([S-5121]).</summary>
    CadenceUse? IInterests.Cadence => new(HostCadences.Weather);

    /// <summary>[S-2608] What the background sync keeps fresh for it.</summary>
    public void AddInterests(InterestsBuilder interests)
    {
        ArgumentNullException.ThrowIfNull(interests);
        if (Interest(OnlineCadence.Rain(interests.Refresh)) is { } wants)
        {
            interests.Of<RainInterest>().Add(wants);
        }
    }

    /// <summary>[S-5121] What it asks for, or null without a place; the running app's cadence ([S-3780]).</summary>
    public RainInterest? Interest() => Interest(OnlineCadence.Rain(UpdateCadence.Current));

    /// <summary>[S-5121] <see cref="Interest()"/> at a given cadence.</summary>
    public RainInterest? Interest(TimeSpan interval)
        => WebInput.AreCoordinates(Latitude, Longitude) ? new RainInterest(Latitude!.Value, Longitude!.Value, interval) : null;

    /// <summary>[S-14603] A trend, a chart look or a span it cannot draw is the one it can, loudly.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>(base.Repair());
        if (MetricRules.Repair(this) is { } note)
        {
            notes.Add(note);
        }

        notes.AddRange(ChartLooks.Repair(this, GetType().Name));
        if (MetricGraphs.RepairSpan(this, GetType().Name) is { } span)
        {
            notes.Add(span);
        }

        return notes;
    }

    public override WidgetConfig Clone()
    {
        var copy = new RainNextHourConfig();
        CopyTo(copy);
        MetricGraphs.Copy(this, copy);
        return copy;
    }
}
