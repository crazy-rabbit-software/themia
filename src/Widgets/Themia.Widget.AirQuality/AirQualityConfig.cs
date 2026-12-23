using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Widget.AirQuality;

namespace Themia.Core.Model;

/// <summary>
/// [S-21239] The air widget's one look. A style by name only so that a saved widget naming the gauge it once had is given this one
/// ([S-21330]); with one style no Style choice is offered ([S-6002]).
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<AirQualityStyle, AirQualityRetired>))]
public enum AirQualityStyle
{
    /// <summary>[S-21230] The answer, its facts and the coming days' curve.</summary>
    Number = 0,
}

/// <summary>[S-21330] The gauge went: the one look took its place.</summary>
public sealed class AirQualityRetired : IRetiredStyles<AirQualityStyle>
{
    public static IReadOnlyDictionary<string, AirQualityStyle> Retired { get; } =
        new Dictionary<string, AirQualityStyle>(StringComparer.OrdinalIgnoreCase) { ["gauge"] = AirQualityStyle.Number };
}

/// <summary>
/// [S-5100] Air quality, UV and pollen at a place. A weather-family widget: the same place picker and
/// the same header rule ([S-728]), so it derives from <see cref="WeatherConfig"/>; the sync tells the
/// kinds apart ([S-5101]).
/// </summary>
public sealed class AirQualityConfig : WeatherConfig, IStyled, IInterests, IHeaded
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

        if (HoursInterest(OnlineCadence.Air(interests.Refresh)) is { } hours)
        {
            interests.Of<AirHoursInterest>().Add(hours);
        }
    }

    /// <summary>[S-5101] What it asks for, or null without a place; the running app's cadence ([S-3780]).</summary>
    public AirInterest? Interest() => AirInterests.For(this);

    /// <summary>[S-5101] <see cref="Interest()"/> at a given cadence.</summary>
    public AirInterest? Interest(TimeSpan interval) => AirInterests.For(this, interval);

    /// <summary>[S-21230] The place's air hours, which say how long the air stays as it is; null without a place.</summary>
    public AirHoursInterest? HoursInterest(TimeSpan interval)
        => WebInput.AreCoordinates(Latitude, Longitude) ? new AirHoursInterest(Latitude!.Value, Longitude!.Value, interval) : null;

    private static readonly StyleOption[] AirStyles =
    [
        StyleOption.Of(AirQualityStyle.Number, AirQualityStr.Styles_Air_Number.Local(), 0xE75F),
    ];

    /// <summary>[S-21239] The widget's look.</summary>
    public AirQualityStyle Style { get; set; } = AirQualityStyle.Number;

    IReadOnlyList<StyleOption> IStyled.Styles => AirStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (AirQualityStyle)value;
    }

    /// <summary>[S-21238] Its title bar, the lists' own.</summary>
    public HeadConfig Head { get; set; } = new();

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
        if (!Enum.IsDefined(Scale))
        {
            said.Add($"air quality: index {(int)Scale} is not one; Auto");
            Scale = AirQualityScale.Auto;
        }

        return said;
    }
}
