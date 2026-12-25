using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;

namespace Themia.Core.Model;

/// <summary>[S-20965] A widget that draws its readings over a span of time the user sets (<see cref="MeterTiming.SpanChoices"/>).</summary>
public interface ITimeSpan
{
    /// <summary>The span in seconds.</summary>
    int SpanSeconds { get; set; }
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
}

/// <summary>
/// [S-20965] What the system meters' configs share: the lists' title bar, the layout ([S-22600]) and the span their chart, peak and average are of.
/// </summary>
public abstract class MeterConfig : WidgetConfig, IHeaded, ITimeSpan, IMeterStyle
{
    /// <summary>[S-22600] The bars, the gauge or the bar.</summary>
    public MeterStyle Style { get; set; } = MeterStyle.Bars;

    /// <summary>[S-20290] What its title bar remembers.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-20965] An hour, all the hub keeps.</summary>
    public int SpanSeconds { get; set; } = MeterTiming.MaxSpanSeconds;

    /// <summary>What this class holds, for a kind's <see cref="WidgetConfig.Clone"/>.</summary>
    protected T With<T>(T copy)
        where T : MeterConfig
    {
        ArgumentNullException.ThrowIfNull(copy);
        (copy.Head, copy.SpanSeconds, copy.Style) = (Head.Clone(), SpanSeconds, Style);
        return copy;
    }

    public override IReadOnlyList<string> Repair()
    {
        List<string> said = [.. RollUps.Repair(this, Kind.ToString())];
        if (!MeterTiming.SpanChoices.Contains(SpanSeconds))
        {
            var nearest = MeterTiming.NearestSpan(SpanSeconds);
            said.Add($"{Kind}: a time span of {SpanSeconds} s is none offered; it is {nearest} s");
            SpanSeconds = nearest;
        }

        return said;
    }
}
