using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Widget.Sun;

namespace Themia.Core.Model;

/// <summary>
/// [S-6045] [S-19760] How the Sun draws its day: the path across the sky, the day as a bar, or what comes next as one item on a
/// base (Thin row, Row, Tile).
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<SunStyle>))]
public enum SunStyle
{
    Arc = 0,
    DayBar = 1,
    ThinRow = 2,
    Row = 3,
    Tile = 4,
}

/// <summary>[S-11110] The sun's day where the observer is, as a graphic; its times are the <c>sunTimes</c> atom's.</summary>
public sealed class SunConfig : SkyPlaceConfig, IStyled, Themia.Sdk.Bases.IItemBase
{
    private static readonly StyleOption[] SunStyles =
    [
        StyleOption.Of(SunStyle.Arc, SunStr.Styles_Sun_Arc.Local(), 0xE706),
        StyleOption.Of(SunStyle.DayBar, SunStr.Styles_Sun_DayBar.Local(), 0xE7A5),
        Themia.Sdk.Bases.BaseStyles.Thin(SunStyle.ThinRow),
        Themia.Sdk.Bases.BaseStyles.Row(SunStyle.Row),
        Themia.Sdk.Bases.BaseStyles.Tile(SunStyle.Tile),
    ];

    /// <summary>[S-6045] [S-19760] The sun's day as an arc or a bar, or its next event as an item on a base.</summary>
    public SunStyle Style { get; set; } = SunStyle.Arc;

    IReadOnlyList<StyleOption> IStyled.Styles => SunStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (SunStyle)value;
    }

    /// <summary>[S-19760] The base its item stands on in a base style; the row (unused) for the arc and the day bar.</summary>
    Themia.Sdk.Bases.ItemBase Themia.Sdk.Bases.IItemBase.Base
    {
        get => SunFace.BaseOf(Style) ?? Themia.Sdk.Bases.ItemBase.Row;
        set => Style = value switch
        {
            Themia.Sdk.Bases.ItemBase.Thin => SunStyle.ThinRow,
            Themia.Sdk.Bases.ItemBase.Tile => SunStyle.Tile,
            _ => SunStyle.Row,
        };
    }

    // [S-18686] Its base is its Style picker: no base line beside it.
    bool Themia.Sdk.Bases.IItemBase.OffersBase => false;

    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Locale locale) => SunFace.Worst(locale);

    public override WidgetConfig Clone() => CopyPlaceTo(new SunConfig { Style = Style });
}
