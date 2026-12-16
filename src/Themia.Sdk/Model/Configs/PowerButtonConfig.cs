using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;

namespace Themia.Core.Model;

/// <summary>
/// [S-1910] [S-17400] The closed set of things a power button can do: its config's <see cref="PowerButtonConfig.Action"/>,
/// written by its camelCase name (<c>shutdown</c>, <c>signOut</c>); a name this build does not know reads as none and load
/// validation repairs it to Lock.
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<PowerAction>))]
public enum PowerAction
{
    Shutdown = 0,
    Restart = 1,
    Sleep = 2,
    Hibernate = 3,
    Lock = 4,
    SignOut = 5,
    ScreenOff = 6,
}

/// <summary>
/// [S-1919] The looks every power button shares: one enum for all seven actions, named as the toggles'
/// looks of the same shape are (the round button is one part for both). The first is the default;
/// an unknown stored name is repaired to it ([S-6004]).
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<PowerButtonStyle>))]
public enum PowerButtonStyle
{
    /// <summary>[S-1911] The whole tile is the button: icon with the name under it.</summary>
    Tile = 0,

    /// <summary>[S-1919] A circular accent button holding the icon, the name under it.</summary>
    Round = 1,

    /// <summary>[S-17403] The thin row item: the glyph and the name on one line, the row the button.</summary>
    Thin = 2,
}

/// <summary>
/// [S-1910] [S-17400] The power button (owner, 2026-12-08: "One widget per thing; you pick WHAT it shows ... and its SHAPE
/// ... in settings"): the whole tile is one button, of the action it holds (<see cref="Action"/>, its Action line), drawn in
/// the style every action shares ([S-1919]). Offered as a widget per action ([S-17401]).
/// </summary>
public sealed class PowerButtonConfig : WidgetConfig, IStyled, IDrawsItems
{
    /// <summary>
    /// [S-11307] The look as the Tile block (the button, [S-18657]) draws it; [S-17403] null for the Thin row style, the thin
    /// row item.
    /// </summary>
    [JsonIgnore]
    public TileLook? Look => Style switch
    {
        PowerButtonStyle.Round => TileLook.Round,
        PowerButtonStyle.Thin => null,
        _ => TileLook.Tile,
    };

    /// <summary>
    /// [S-6573] The tile is an item; the round button's circle is the accent's own fill, an item only
    /// for the moment a press failed ([S-1915]), which is no reason to offer a colour it would rarely show.
    /// </summary>
    bool IDrawsItems.DrawsItems => Style != PowerButtonStyle.Round;

    private static readonly StyleOption[] PowerStyles =
    [
        StyleOption.Of(PowerButtonStyle.Tile, Str.Styles_Toggles_Tile.Local(), 0xECA5),
        StyleOption.Of(PowerButtonStyle.Round, Str.Styles_Toggles_Round.Local(), 0xEA3B),
        Themia.Sdk.Bases.BaseStyles.Thin(PowerButtonStyle.Thin),
    ];

    /// <summary>[S-17400] The action this button runs: its Action line; Lock at first, the least harmful.</summary>
    public PowerAction Action { get; set; } = PowerAction.Lock;

    /// <summary>[S-1919] How the button is drawn; copied by <see cref="Clone"/>.</summary>
    public PowerButtonStyle Style { get; set; } = PowerButtonStyle.Tile;

    IReadOnlyList<StyleOption> IStyled.Styles => PowerStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (PowerButtonStyle)value;
    }

    public override WidgetConfig Clone() => new PowerButtonConfig { Action = Action, Style = Style };

    /// <summary>[S-17400] An action this build does not know (a hand edit) is Lock, said.</summary>
    public override IReadOnlyList<string> Repair()
    {
        if (Enum.IsDefined(Action))
        {
            return [];
        }

        Action = PowerAction.Lock;
        return ["its action was not a power action of this build; it is Lock"];
    }
}
