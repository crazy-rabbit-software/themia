using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Widget.WeatherForecast;

namespace Themia.Core.Model;

/// <summary>[S-21211] The forecast's styles: the days as rows, side by side over their temperatures, or as cells.</summary>
[JsonConverter(typeof(StyleJsonConverter<ForecastStyle, RetiredForecastStyles>))]
public enum ForecastStyle
{
    /// <summary>[S-21212] A row a day, its parts in aligned columns: the default.</summary>
    Table = 0,

    /// <summary>[S-21215] The days side by side over their highs and lows.</summary>
    Curve = 2,

    /// <summary>[S-21214] The days as cells in lines.</summary>
    Grid = 3,
}

/// <summary>[S-21216] The styles that went: the List showed the Table's facts, the Horizontal list its columns the Curve has.</summary>
public sealed class RetiredForecastStyles : IRetiredStyles<ForecastStyle>
{
    private RetiredForecastStyles()
    {
    }

    public static IReadOnlyDictionary<string, ForecastStyle> Retired { get; } = new Dictionary<string, ForecastStyle>(StringComparer.OrdinalIgnoreCase)
    {
        ["list"] = ForecastStyle.Table,
        ["rowList"] = ForecastStyle.Curve,
    };
}

/// <summary>
/// The next few days, from open-meteo's <c>daily</c> block. A widget of its own beside the weather now, because the two answer different
/// questions: what is it like out, and which days are good. Beside its place it remembers its style and its title bar alone: the width of its
/// card decides which parts of a day show.
/// </summary>
public sealed class WeatherForecastConfig : WeatherConfig, IStyled, IInterests, IListLayout, IHeaded, ILightsAlone, IShowsFormats
{
    /// <summary>[S-24370] Each day's high and low.</summary>
    WidgetFormats IShowsFormats.Formats => WidgetFormats.Temperature;

    [JsonIgnore]
    public override bool ReadsWeather => true;

    /// <summary>[S-14502] It asks for every day open-meteo gives: how many it shows is its card's.</summary>
    [JsonIgnore]
    public override int? ForecastDays => ForecastPlan.MostDays;

    /// <summary>[S-20660] The weather's shared cadence.</summary>
    CadenceUse? IInterests.Cadence => new(HostCadences.Weather);

    /// <summary>[S-2608] What the background sync keeps fresh for it.</summary>
    public void AddInterests(InterestsBuilder interests)
    {
        ArgumentNullException.ThrowIfNull(interests);
        if (WeatherInterests.For(this, interests.Unit, UpdateCadence.Interval(interests.Refresh, HostCadences.Weather)) is { } wants)
        {
            interests.Of<WeatherInterest>().Add(wants);
        }
    }

    private static readonly StyleOption[] ForecastStyles =
    [
        StyleOption.Of(ForecastStyle.Table, Str.Items_Style_Table.Local(), 0xE80A),
        StyleOption.Of(ForecastStyle.Curve, WeatherForecastStr.Styles_Forecast_Curve.Local(), 0xE9D2),
        StyleOption.Of(ForecastStyle.Grid, Str.Items_Style_Grid.Local(), 0xF0E2),
    ];

    /// <summary>[S-20160] [S-20290] What its title bar remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    public ForecastStyle Style { get; set; } = ForecastStyle.Table;

    /// <summary>[S-20020] The kind of list a style is; the curve is none.</summary>
    ItemStyle? IListLayout.ListKind => Style switch
    {
        ForecastStyle.Table => ItemStyle.Table,
        ForecastStyle.Grid => ItemStyle.Grid,
        _ => null,
    };

    /// <summary>[S-20020] A day's own cell: a day is no icon with a name, so no item style or size is offered.</summary>
    ItemCells IListLayout.BaseCells { get; } = new(CellWidth: ForecastPlan.CellWidth, CellHeight: ForecastPlan.CellHeight);

    IReadOnlyList<StyleOption> IStyled.Styles => ForecastStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (ForecastStyle)value;
    }

    /// <summary>[S-20160] Its title bar's values held to what this build knows, and says so.</summary>
    public override IReadOnlyList<string> Repair() => ListLayouts.Repair(this, "forecast");

    public override WidgetConfig Clone()
    {
        var copy = new WeatherForecastConfig { Head = Head.Clone(), Style = Style };
        CopyTo(copy);
        return copy;
    }
}
