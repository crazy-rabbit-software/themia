using System.Text.Json.Serialization;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Widget.AirQuality;

namespace Themia.Core.Model;

/// <summary>
/// [S-5100] The air quality index at a place. A weather-family widget: the same place picker and
/// the same header rule ([S-728]), so it derives from <see cref="WeatherConfig"/>; the sync tells the
/// kinds apart ([S-5101]).
/// </summary>
public sealed class AirQualityConfig : WeatherConfig, IInterests, IHeaded, IMeterStyle
{
    /// <summary>[S-20393] The air's readings are the Copernicus service's, handed out by Open-Meteo: both ask to be credited.</summary>
    [JsonIgnore]
    public override string DataSource => "Copernicus Atmosphere Monitoring Service (CAMS) · Open-Meteo";

    /// <summary>[S-20660] The weather's shared cadence, hourly at the most ([S-5101]).</summary>
    CadenceUse? IInterests.Cadence => OnlineCadence.AirUse;

    /// <summary>[S-2608] What the background sync keeps fresh for it.</summary>
    public void AddInterests(InterestsBuilder interests)
    {
        if (Interest(OnlineCadence.Air(interests.Refresh)) is { } wants)
        {
            interests.Of<AirInterest>().Add(wants);
        }
    }

    /// <summary>[S-5101] What it asks for, or null without a place; the running app's cadence ([S-3780]).</summary>
    public AirInterest? Interest() => AirInterests.For(this);

    /// <summary>[S-5101] <see cref="Interest()"/> at a given cadence.</summary>
    public AirInterest? Interest(TimeSpan interval) => AirInterests.For(this, interval);

    /// <summary>[S-22601] Its title bar, the lists' own.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-23391] Its scale as the thick bar, or as the gauge round the card (WR-220).</summary>
    public MeterStyle Style { get; set; } = MeterStyle.Bar;

    IReadOnlyList<StyleOption> IStyled.Styles => Offered;

    private static readonly IReadOnlyList<StyleOption> Offered = [.. new[] { MeterStyle.Bar, MeterStyle.Gauge }.Select(style => MeterStyles.All.First(o => o.Value == (int)style))];

    /// <summary>[S-5103] Auto picks by the place, not by the user's region: the index is about the air there.</summary>
    public AirQualityScale Scale { get; set; } = AirQualityScale.Auto;

    public override WidgetConfig Clone()
    {
        var copy = new AirQualityConfig { Scale = Scale, Style = Style, Head = Head.Clone() };
        CopyTo(copy);
        return copy;
    }

    public override IReadOnlyList<string> Repair()
    {
        List<string> said = [.. base.Repair(), .. RollUps.Repair(this, "air quality")];
        if (Style is not (MeterStyle.Bar or MeterStyle.Gauge))
        {
            said.Add($"air quality: style {Style} is not offered; {MeterStyle.Bar}");
            Style = MeterStyle.Bar;
        }

        if (!Enum.IsDefined(Scale))
        {
            said.Add($"air quality: index {(int)Scale} is not one; Auto");
            Scale = AirQualityScale.Auto;
        }

        return said;
    }
}
