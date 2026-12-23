using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.WeatherForecast;

namespace Themia.Core.Model;

/// <summary>
/// [S-6163] [S-16974] [S-20020] The forecast's styles: the kinds of list the days come in and the temperature curve (owner, 2026-11-23: "the current
/// weather forecast row view will be the new table view for this widget"; "weather should not loose any features"). Table is
/// what Rows was, Horizontal list what Columns was, Grid the grid, List the base's rows (how compact they are is
/// <see cref="WeatherForecastConfig.Density"/>, never a style of its own, WR-114); Curve the forecast's own chart, no list.
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<ForecastStyle>))]
public enum ForecastStyle
{
    /// <summary>[S-725] A row a day, its parts in aligned columns: what Rows was, the default.</summary>
    Table = 0,

    /// <summary>[S-726] The days side by side: what Columns was.</summary>
    RowList = 1,

    /// <summary>[S-6164] The days' highs and lows as two smooth curves across the week.</summary>
    Curve = 2,

    /// <summary>[S-6171] The days as cells in a grid.</summary>
    Grid = 3,

    /// <summary>[S-16941] The days as the item base's rows, in their density.</summary>
    List = 4,
}

/// <summary>
/// The next few days, from open-meteo's <c>daily</c> block.
/// <para>
/// A separate widget from the current conditions (<c>weatherNow</c>) rather than a mode of it, because the two
/// answer different questions and want different shapes on the desktop: one is a readout, the other
/// is a list.
/// </para>
/// </summary>
public sealed class WeatherForecastConfig : WeatherConfig, IStyled, IInterests, IItemParts, IListLayout, IListDensity, IListTitles, IHeaded, Themia.Sdk.Parts.IHasDetails<ForecastDetail>
{
    [JsonIgnore]
    public override bool ReadsWeather => true;

    /// <summary>[S-11145] [S-14502] It asks for every day open-meteo gives: how many it shows is its card's.</summary>
    [JsonIgnore]
    public override int? ForecastDays => MostDays;

    /// <summary>[S-20660] The weather's shared cadence.</summary>
    CadenceUse? IInterests.Cadence => new(HostCadences.Weather);

    /// <summary>[S-2608] What the background sync keeps fresh for it.</summary>
    public void AddInterests(InterestsBuilder interests)
    {
        if (WeatherInterests.For(this, interests.Unit, UpdateCadence.Interval(interests.Refresh, HostCadences.Weather)) is { } wants)
        {
            interests.Of<WeatherInterest>().Add(wants);
        }
    }

    private static readonly StyleOption[] ForecastStyles =
    [
        StyleOption.Of(ForecastStyle.Table, Str.Items_Style_Table.Local(), 0xE80A),
        StyleOption.Of(ForecastStyle.RowList, Str.Items_Style_HorizontalList.Local(), 0xE907),
        StyleOption.Of(ForecastStyle.Curve, WeatherForecastStr.Styles_Forecast_Curve.Local(), 0xE9D2),
        StyleOption.Of(ForecastStyle.Grid, Str.Items_Style_Grid.Local(), 0xF0E2),
        StyleOption.Of(ForecastStyle.List, Str.Items_Style_List.Local(), 0xEA37),
    ];

    /// <summary>
    /// [S-11145] [S-14410] [S-14502] How many days a new card shows: its natural size's. The days shown after are as many as
    /// its card holds (1 to <see cref="MostDays"/>, open-meteo's own limit), never stored.
    /// </summary>
    public const int DefaultDays = 5;

    /// <summary>[S-11145] The most days it shows and asks for: open-meteo's own limit.</summary>
    public const int MostDays = 14;

    /// <summary>[S-16946] The parts left out: the sky in words (what was the table's second line) by default.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> HiddenParts { get; set; } = [ItemPart.Subtitle];

    /// <summary>[S-16950] The parts' order: the table's columns.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> PartOrder { get; set; } = [];

    /// <summary>[S-16952] The table's column titles (off: the days need none).</summary>
    public bool ColumnTitles { get; set; }

    /// <summary>
    /// [S-19016] The details left out: each day's precipitation (its chance and amount after the sky in words, the horizontal list's
    /// foot, the curve's line under each column). Shown on a new card.
    /// </summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<ForecastDetail>))]
    public List<ForecastDetail> HiddenDetails { get; set; } = [];

    /// <summary>[S-19016] The grid's cell is the day, its sky and its figures alone ([S-6171]): it offers no precipitation.</summary>
    bool Themia.Sdk.Parts.IHasDetails<ForecastDetail>.Offers(ForecastDetail detail) => Style != ForecastStyle.Grid;

    /// <summary>[S-19016] Whether the days draw their precipitation now: its detail offered and shown.</summary>
    [JsonIgnore]
    public bool DrawsPrecipitation => Themia.Sdk.Parts.PartRules.Shows(this, ForecastDetail.Precipitation);

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-6163] [S-16974] The table, the horizontal list, the curve, the grid or the list.</summary>
    public ForecastStyle Style { get; set; } = ForecastStyle.Table;

    /// <summary>[S-20020] How compact the List's days are (WR-114), Regular on a new one; no other style reads it.</summary>
    public ItemDensity Density { get; set; } = ItemDensity.Regular;

    bool IListDensity.OffersDensity => Style == ForecastStyle.List;

    /// <summary>[S-20020] The kind of list a style is; the curve is none.</summary>
    ItemStyle? IListLayout.ListKind => Style switch
    {
        ForecastStyle.Table => ItemStyle.Table,
        ForecastStyle.RowList => ItemStyle.RowList,
        ForecastStyle.Grid => ItemStyle.Grid,
        ForecastStyle.List => ItemStyle.List,
        _ => null,
    };

    /// <summary>[S-20020] A day's own column and cell: a day is no icon with a name, so no item style or size is offered.</summary>
    ItemCells IListLayout.BaseCells => ForecastItems.Cells;

    /// <summary>[S-16974] The item base's arrangement drawn now (a List's its density's); null for the curve.</summary>
    [JsonIgnore]
    public ItemStyle? Arrangement => ((IListLayout)this).ListKind is { } kind ? ListLayouts.Arrangement(kind, Density) : null;

    IReadOnlyList<StyleOption> IStyled.Styles => ForecastStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (ForecastStyle)value;
    }

    /// <summary>[S-16951] The item base's keys held to their range, and says so.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();
        repairs.AddRange(Themia.Sdk.Parts.PartRules.Repair<ItemPart, ItemParts>(this, "forecast"));
        PartOrder = ItemOrder.Repaired(PartOrder, "forecast", repairs);
        repairs.AddRange(Themia.Sdk.Parts.PartRules.Repair<ForecastDetail, ForecastDetails>(this, "forecast"));
        repairs.AddRange(ListLayouts.Repair(this, "forecast", ItemDensity.Regular));
        return repairs;
    }

    public override WidgetConfig Clone()
    {
        var copy = new WeatherForecastConfig
        {
            Head = Head.Clone(),
            HiddenDetails = [.. HiddenDetails ?? []],
            Style = Style,
            Density = Density,
            HiddenParts = [.. HiddenParts],
            PartOrder = [.. PartOrder],
            ColumnTitles = ColumnTitles,
        };

        CopyTo(copy);
        return copy;
    }
}

/// <summary>[S-19016] A day's own details beside the item base's parts.</summary>
public enum ForecastDetail
{
    /// <summary>Its chance of rain and the amount.</summary>
    Precipitation = 0,
}

/// <summary>[S-19016] The forecast's detail table: the precipitation in the Details card.</summary>
public sealed class ForecastDetails : Themia.Sdk.Parts.IPartTable<ForecastDetail>
{
    private ForecastDetails()
    {
    }

    public static Themia.Sdk.Parts.PartGroup Group(ForecastDetail detail) => detail switch
    {
        ForecastDetail.Precipitation => Themia.Sdk.Parts.PartGroup.Details,
    };

    public static string Name(ForecastDetail detail) => detail switch
    {
        ForecastDetail.Precipitation => WeatherForecastStr.WidgetsC_Weather_Settings_ShowPrecipitation_Label.Text(),
    };
}
