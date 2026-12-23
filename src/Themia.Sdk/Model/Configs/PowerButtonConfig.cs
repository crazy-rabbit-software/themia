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
/// [S-1910] [S-17400] The power button (owner, 2026-12-08: "One widget per thing; you pick WHAT it shows ... and its SHAPE
/// ... in settings"): the whole tile is one button, of the action it holds (<see cref="Action"/>, its Action line), in one
/// design whose form is the card's size ([S-21060]: no Style; one a saved widget still names is not read). Offered as a widget
/// per action ([S-17401]).
/// </summary>
public sealed class PowerButtonConfig : WidgetConfig
{
    /// <summary>[S-17400] The action this button runs: its Action line; Lock at first, the least harmful.</summary>
    public PowerAction Action { get; set; } = PowerAction.Lock;

    public override WidgetConfig Clone() => new PowerButtonConfig { Action = Action };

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
