using System.Text.Json.Serialization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.Widget.WeatherFacts;

/// <summary>
/// [S-13900] [S-13903] What one weather fact card remembers: its place (the weather family's, [S-2840]) and the span of its graph
/// ([S-21973]); its fact is its kind's. It reads the same weather feed as the reading (<c>weatherNow</c>): every card at one
/// place is one request ([S-2663]).
/// </summary>
public abstract class WeatherFactConfig(WeatherFactKind fact) : WeatherConfig, IInterests, IMetricSpan, IDayChoice
{
    /// <summary>[S-13900] The one reading its kind shows.</summary>
    [JsonIgnore]
    public WeatherFactKind Fact { get; } = fact;

    /// <summary>[S-15513] The day from today it shows (0 today), where its fact means something for a day ahead.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Day { get; set; }

    /// <inheritdoc />
    [JsonIgnore]
    public bool TakesDay => WeatherFactRules.TakesDay(Fact);

    [JsonIgnore]
    public override bool ReadsWeather => true;

    /// <inheritdoc />
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Span { get; set; }

    MetricKind IMetric.Kind => WeatherFactKinds.Of(Fact);

    /// <summary>[S-20660] The weather's shared cadence.</summary>
    CadenceUse? IInterests.Cadence => new(HostCadences.Weather);

    /// <summary>[S-2608] What the background sync keeps fresh for it.</summary>
    public void AddInterests(InterestsBuilder interests)
    {
        ArgumentNullException.ThrowIfNull(interests);
        var interval = UpdateCadence.Interval(interests.Refresh, HostCadences.Weather);
        if (WeatherInterests.For(this, interests.Unit, interval) is { } wants)
        {
            interests.Of<WeatherInterest>().Add(wants);
        }
    }

    /// <summary>
    /// [S-21971] The place's hours its graph is drawn from, at <paramref name="interval"/>: null without a place or a graph over them. Only the
    /// card knows whether its box has the graph, so the card asks, never the background sync.
    /// </summary>
    public HoursInterest? HoursInterest(TimeSpan interval)
        => WeatherFactKinds.Of(Fact).Hours is not null && WebInput.AreCoordinates(Latitude, Longitude) ? new HoursInterest(Latitude!.Value, Longitude!.Value, interval) : null;

    /// <summary>[S-21973] A span its graph does not offer is the nearest it does, loudly; [S-15513] a day past the forecast, or one a fact of the present holds, is today.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>(base.Repair());
        if (MetricRules.RepairSpan(this, GetType().Name) is { } span)
        {
            notes.Add(span);
        }

        if (Day != 0 && (!TakesDay || Day < 0 || Day >= WeatherReport.ForecastDays))
        {
            notes.Add($"{GetType().Name}: day {Day} is not one it shows; today");
            Day = 0;
        }

        return notes;
    }

    public override WidgetConfig Clone()
    {
        var copy = (WeatherFactConfig)WeatherFactKinds.Of(Fact).Create();
        CopyTo(copy);
        copy.Span = Span;
        copy.Day = Day;
        return copy;
    }
}

/// <summary>[S-22966] A kind of the family with a graph over time, and so with a type of it.</summary>
public abstract class WeatherGraphConfig(WeatherFactKind fact) : WeatherFactConfig(fact), IGraphLook
{
    /// <inheritdoc />
    public ChartType Chart { get; set; } = ChartType.Bars;

    public override WidgetConfig Clone()
    {
        var copy = (WeatherGraphConfig)base.Clone();
        copy.Chart = Chart;
        return copy;
    }

    public override IReadOnlyList<string> Repair() => [.. base.Repair(), .. ChartLooks.Repair(this, Kind.Value)];
}
