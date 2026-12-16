using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>[S-19755] The brightness's look: its one item on a base, the slider in it on the rows.</summary>
[JsonConverter(typeof(StyleJsonConverter<BrightnessStyle>))]
public enum BrightnessStyle
{
    /// <summary>The thin row: the sun, the name, the slider, the level on one line.</summary>
    Thin = 0,

    /// <summary>The row item: the sun, the title over the slider, the level.</summary>
    Row = 1,

    /// <summary>The tile: the sun, the level, the title, the level's bar along its foot; no slider.</summary>
    Tile = 2,
}

/// <summary>[S-4440] The display brightness, one slider.</summary>
public sealed class BrightnessConfig : WidgetConfig, IStyled, Themia.Sdk.Bases.IItemBase
{
    private static readonly StyleOption[] BrightnessStyles =
    [
        Themia.Sdk.Bases.BaseStyles.Thin(BrightnessStyle.Thin),
        Themia.Sdk.Bases.BaseStyles.Row(BrightnessStyle.Row),
        Themia.Sdk.Bases.BaseStyles.Tile(BrightnessStyle.Tile),
    ];

    /// <summary>[S-19755] Its look: the item with its slider on the Thin row (the default, nearest its one-row look before) or the Row, or the Tile.</summary>
    public BrightnessStyle Style { get; set; } = BrightnessStyle.Thin;

    IReadOnlyList<StyleOption> IStyled.Styles => BrightnessStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (BrightnessStyle)value;
    }

    /// <summary>[S-19755] The base its style draws the item on.</summary>
    [JsonIgnore]
    public Themia.Sdk.Bases.ItemBase OnBase => Style switch
    {
        BrightnessStyle.Row => Themia.Sdk.Bases.ItemBase.Row,
        BrightnessStyle.Tile => Themia.Sdk.Bases.ItemBase.Tile,
        _ => Themia.Sdk.Bases.ItemBase.Thin,
    };

    [JsonIgnore]
    Themia.Sdk.Bases.ItemBase Themia.Sdk.Bases.IItemBase.Base
    {
        get => OnBase;
        set => Style = value switch
        {
            Themia.Sdk.Bases.ItemBase.Row => BrightnessStyle.Row,
            Themia.Sdk.Bases.ItemBase.Tile => BrightnessStyle.Tile,
            _ => BrightnessStyle.Thin,
        };
    }

    // [S-18686] Its base is its Style picker: no base line beside it.
    bool Themia.Sdk.Bases.IItemBase.OffersBase => false;

    /// <summary>[S-18649] Its tile's widest value (WR-51): the level, "100 %".</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Locale locale) => Themia.Sdk.Bases.TileValues.Percent(locale);

    /// <summary>[S-4442] Every display at once (the default), or the one the widget is on.</summary>
    public BrightnessScreens Screens { get; set; } = BrightnessScreens.All;

    public override WidgetConfig Clone() => new BrightnessConfig { Screens = Screens, Style = Style };

    /// <summary>An unknown number in a hand-edited file means the default.</summary>
    public override IReadOnlyList<string> Repair()
    {
        if (Enum.IsDefined(Screens))
        {
            return [];
        }

        var was = Screens;
        Screens = BrightnessScreens.All;
        return [$"brightness screens '{(int)was}' is unknown; setting every display"];
    }
}
