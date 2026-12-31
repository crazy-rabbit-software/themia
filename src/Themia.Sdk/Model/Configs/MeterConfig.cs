using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Core.Model;

/// <summary>[S-20965] A widget that draws its readings over a span of time the user can set.</summary>
public interface ITimeSpan
{
    /// <summary>The span in seconds, one of <see cref="MeterTiming.SpanChoices"/>; <see cref="MeterTiming.Automatic"/>: the newest updates the card has room for ([S-24221]).</summary>
    int TimeSpanSeconds { get; set; }

    /// <summary>[S-24221] The span in force: the chosen one while a course over it is drawn.</summary>
    int SpanInForce { get; }
}

/// <summary>[S-22600] How a system meter shows its reading (WR-178, WR-179): a bar chart behind the text, the gauge, or one bar.</summary>
[JsonConverter(typeof(StyleJsonConverter<MeterStyle>))]
public enum MeterStyle
{
    /// <summary>[S-22604] The bars over the whole card, the text on them.</summary>
    Bars,

    /// <summary>[S-22606] A band along three edges, the figure in its middle.</summary>
    Gauge,

    /// <summary>[S-22612] One thick bar in its regions, the figure over it.</summary>
    Bar,

    /// <summary>[S-22709] The same bar filling from its foot; one Bluetooth device's alone.</summary>
    Rise,
}

/// <summary>[S-22600] A system meter: its layout is a choice of three, the same three for every kind.</summary>
public interface IMeterStyle : IStyled
{
    /// <summary>The layout; the bars by default.</summary>
    MeterStyle Style { get; set; }

    IReadOnlyList<StyleOption> IStyled.Styles => MeterStyles.All;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (MeterStyle)value;
    }
}

/// <summary>[S-22600] The three layouts' names and glyphs. One instance ([S-6001]).</summary>
public static class MeterStyles
{
    public static IReadOnlyList<StyleOption> All { get; } = [StyleOption.Of(MeterStyle.Bars, Str.Chart_Type_Bars.Local(), 0xE9D9), BaseStyles.Gauge(MeterStyle.Gauge), StyleOption.Of(MeterStyle.Bar, Str.Readings_Style_Bar.Local(), 0xEC13)];

    /// <summary>[S-22966] The same three of a meter with a history: the first is a graph, whose type is a choice of its own.</summary>
    public static IReadOnlyList<StyleOption> Graphed { get; } = [StyleOption.Of(MeterStyle.Bars, Str.Chart_Graph.Local(), 0xE9D9), All[1], All[2]];
}

/// <summary>
/// [S-20965] What the system meters' configs share: the lists' title bar, the layout ([S-22600]) and the span their chart, peak and average are of.
/// </summary>
public abstract class MeterConfig : WidgetConfig, IHeaded, ITimeSpan, IMeterStyle, IGraphLook
{
    /// <summary>[S-22966] How the graph is drawn: bars, an area or a line.</summary>
    public ChartType Chart { get; set; } = ChartType.Bars;

    bool IGraphLook.DrawsGraph => DrawsCourse;

    /// <summary>Whether its graph is a course over time now: not in a gauge or a bar.</summary>
    protected virtual bool DrawsCourse => Style == MeterStyle.Bars;

    IReadOnlyList<StyleOption> IStyled.Styles => MeterStyles.Graphed;

    /// <summary>[S-22600] The bars, the gauge or the bar.</summary>
    public MeterStyle Style { get; set; } = MeterStyle.Bars;

    /// <summary>[S-20290] What its title bar remembers.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <inheritdoc />
    public int TimeSpanSeconds { get; set; } = MeterTiming.Automatic;

    int ITimeSpan.SpanInForce => DrawsCourse ? SpanSeconds : MeterTiming.Automatic;

    /// <summary>[S-24830] How far apart the graph's bars lie at the closest: the hub's reads.</summary>
    protected virtual int BarSeconds => SystemCadence.TickSeconds;

    /// <summary>[S-24830] The spans its graph can be of at the cadence set.</summary>
    [JsonIgnore]
    public IReadOnlyList<int> Spans => MeterTiming.SpansOf(BarSeconds);

    /// <summary>[S-24830] The span its graph is of: the one chosen, or while that is too short for the cadence the shortest there is; the choice is kept.</summary>
    [JsonIgnore]
    public int SpanSeconds => TimeSpanSeconds == MeterTiming.Automatic ? TimeSpanSeconds : Math.Max(TimeSpanSeconds, Spans[0]);

    /// <summary>[S-24835] The keys of the metrics the user added to the card; none by default.</summary>
    public List<string> Metrics { get; set; } = [];

    /// <summary>[S-24835] The metrics the kind can show beside its reading, in their order.</summary>
    [JsonIgnore]
    public virtual IReadOnlyList<MeterMetric> Offered => [];

    /// <summary>[S-24835] The added ones, in the order they are offered.</summary>
    [JsonIgnore]
    public IReadOnlyList<MeterMetric> Shown => Metrics.Count == 0 ? [] : [.. Offered.Where(m => Metrics.Contains(m.Key))];

    /// <summary>[S-24835] Add a metric to the card, or take it off.</summary>
    public void Show(string key, bool on)
    {
        Metrics.RemoveAll(m => m == key);
        if (on)
        {
            Metrics.Add(key);
        }
    }

    /// <summary>What this class holds, for a kind's <see cref="WidgetConfig.Clone"/>.</summary>
    protected T With<T>(T copy)
        where T : MeterConfig
    {
        ArgumentNullException.ThrowIfNull(copy);
        (copy.Head, copy.TimeSpanSeconds, copy.Style, copy.Chart, copy.Metrics) = (Head.Clone(), TimeSpanSeconds, Style, Chart, [.. Metrics]);
        return copy;
    }

    public override IReadOnlyList<string> Repair()
    {
        List<string> said = [.. RollUps.Repair(this, Kind.ToString()), .. ChartLooks.Repair(this, Kind.ToString())];
        if (TimeSpanSeconds != MeterTiming.Automatic && !MeterTiming.SpanChoices.Contains(TimeSpanSeconds))
        {
            var nearest = MeterTiming.NearestSpan(TimeSpanSeconds);
            said.Add($"{Kind}: a time span of {TimeSpanSeconds} s is none offered; it is {nearest} s");
            TimeSpanSeconds = nearest;
        }

        Metrics ??= [];
        var known = Metrics.Distinct(StringComparer.Ordinal).Where(key => Offered.Any(m => m.Key == key)).ToList();
        if (known.Count != Metrics.Count)
        {
            said.Add($"{Kind}: {Metrics.Count - known.Count} of its metrics are none it has, or there twice; left out");
            Metrics = known;
        }

        return said;
    }
}
