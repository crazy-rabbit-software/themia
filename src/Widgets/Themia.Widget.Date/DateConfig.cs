using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Widget.Date;

namespace Themia.Core.Model;

/// <summary>
/// [S-10801] The date widget's styles: today in four looks of its own and [S-10805] the three item bases. The first is the
/// default; an unknown stored name is repaired to it ([S-6004]).
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<DateWidgetStyle>))]
public enum DateWidgetStyle
{
    /// <summary>"Monday, 17 November": the weekday and the day, long.</summary>
    Long = 0,

    /// <summary>"Mon, Nov 17": the short names.</summary>
    Short = 1,

    /// <summary>"17.11.2026", "11/17/2026": the language's numeric date.</summary>
    Numeric = 2,

    /// <summary>A calendar page: the weekday over the day of the month, large, over the month.</summary>
    Page = 3,

    /// <summary>[S-10805] The thin row item: today as one item on one line.</summary>
    Thin = 4,

    /// <summary>[S-10805] The row item.</summary>
    Row = 5,

    /// <summary>[S-10805] The tile.</summary>
    Tile = 6,
}

/// <summary>
/// [S-10800] What one date widget remembers: its style. How big it is is the card's (no Size, [S-2449] retired).
/// Every property is stored; copied in <see cref="Clone"/>.
/// </summary>
public sealed class DateConfig : WidgetConfig, IStyled, IContentAligned, IDrawsItems, IItemBase
{
    private static readonly StyleOption[] DateStyles =
    [
        StyleOption.Of(DateWidgetStyle.Long, DateStr.Styles_Date_Long.Local(), 0xE8BF),
        StyleOption.Of(DateWidgetStyle.Short, DateStr.Styles_Date_Short.Local(), 0xE787),
        StyleOption.Of(DateWidgetStyle.Numeric, DateStr.Styles_Date_Numeric.Local(), 0xE8EF),
        StyleOption.Of(DateWidgetStyle.Page, DateStr.Styles_Date_Page.Local(), 0xE8D1),
        BaseStyles.Thin(DateWidgetStyle.Thin),
        BaseStyles.Row(DateWidgetStyle.Row),
        BaseStyles.Tile(DateWidgetStyle.Tile),
    ];

    /// <summary>[S-10801] The look.</summary>
    public DateWidgetStyle Style { get; set; } = DateWidgetStyle.Long;

    IReadOnlyList<StyleOption> IStyled.Styles => DateStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (DateWidgetStyle)value;
    }

    /// <summary>[S-6581] Its one block aligns; in the middle when nothing was chosen.</summary>
    ContentAlign IContentAligned.DefaultAlign => ContentAlign.Center;

    /// <summary>[S-10805] An item on a base is the base's layout: it does not align.</summary>
    bool IContentAligned.AlignApplies => OnBase is null;

    /// <summary>[S-10805] Only a base style draws an item; its own faces are the card's text.</summary>
    bool IDrawsItems.DrawsItems => OnBase is not null;

    /// <summary>[S-10805] The item base a base style draws its one item on; null for the date's own faces.</summary>
    [JsonIgnore]
    public ItemBase? OnBase => Style switch
    {
        DateWidgetStyle.Thin => ItemBase.Thin,
        DateWidgetStyle.Row => ItemBase.Row,
        DateWidgetStyle.Tile => ItemBase.Tile,
        _ => null,
    };

    ItemBase IItemBase.Base
    {
        get => OnBase ?? ItemBase.Row;
        set => Style = value switch
        {
            ItemBase.Thin => DateWidgetStyle.Thin,
            ItemBase.Tile => DateWidgetStyle.Tile,
            _ => DateWidgetStyle.Row,
        };
    }

    // [S-18686] Its base is its Style picker: no base line beside it.
    bool IItemBase.OffersBase => false;

    ReadoutText? ITileValue.TileWidest(Locale locale) => DateItem.Worst(locale);

    public override WidgetConfig Clone() => new DateConfig { Style = Style };
}
