using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Widget.Power;

[assembly: ThemiaWidget("power", typeof(PowerModule))]

namespace Themia.Widget.Power;

/// <summary>
/// [S-17400] [S-17401] The power button's actions as data, one row each (the seven kinds' that were, owner 2026-12-08: "One
/// widget per thing; you pick WHAT it shows ... and its SHAPE ... in settings"): the action (its preset's key and the removed
/// kind's id are its camelCase name), its add-page name and caption, its search words and its place among the power buttons.
/// Its glyph is the view's (<see cref="PowerButtonView.Glyph"/>). The order here is the add page's.
/// </summary>
internal static class PowerActions
{
    /// <summary>Every action, in the add page's order.</summary>
    public static IReadOnlyList<PowerEntry> All { get; } =
    [
        new(PowerAction.Shutdown, PowerStr.Power_Action_Shutdown.Local(), PowerStr.WidgetsC_Power_Desc_Shutdown.Local(),
            ["power", "shutdown", "power off", "turn off", "switch off"], 0),
        new(PowerAction.Restart, PowerStr.Power_Action_Restart.Local(), PowerStr.WidgetsC_Power_Desc_Restart.Local(),
            ["power", "reboot", "restart", "reset"], 1),
        new(PowerAction.Sleep, PowerStr.Power_Action_Sleep.Local(), PowerStr.WidgetsC_Power_Desc_Sleep.Local(),
            ["power", "standby", "suspend"], 2),
        new(PowerAction.Hibernate, PowerStr.Power_Action_Hibernate.Local(), PowerStr.WidgetsC_Power_Desc_Hibernate.Local(),
            ["power", "suspend to disk", "deep sleep"], 3),
        new(PowerAction.Lock, PowerStr.Power_Action_Lock.Local(), PowerStr.WidgetsC_Power_Desc_Lock.Local(),
            ["power", "lock screen", "away", "security"], 4),
        new(PowerAction.SignOut, PowerStr.Power_Action_SignOut.Local(), PowerStr.WidgetsC_Power_Desc_SignOut.Local(),
            ["power", "log off", "log out", "logout", "sign off"], 5),
        new(PowerAction.ScreenOff, PowerStr.Power_Action_ScreenOff.Local(), PowerStr.WidgetsC_Power_Desc_ScreenOff.Local(),
            ["power", "monitor off", "screen off", "blank screen", "display"], 6),
    ];

    /// <summary>[S-17401] Each action as a widget of its own: its preset (the add page, search, the gallery, groups, the seed).</summary>
    public static IReadOnlyList<WidgetPreset> Presets { get; } = [.. All.Select(e => new WidgetPreset
    {
        Key = e.Key,
        Label = e.Label,
        Description = e.Description,
        Glyph = PowerButtonView.Glyph(e.Action),
        Keywords = e.Keywords,
        Add = new AddPlacement(AddFolderId.PowerButtons, 0, e.Rank),
        Apply = config => ((PowerButtonConfig)config).Action = e.Action,
        Holds = config => config is PowerButtonConfig { Action: var action } && action == e.Action,
    })];

    /// <summary>[S-17402] Each removed kind (<c>shutdown</c> …): a placed one becomes the power button of its action alone.</summary>
    public static IReadOnlyList<MergeFrom> Merges { get; } =
        [.. All.Select(e => new MergeFrom(e.Key) { Fold = MergeFold.Alone, Sets = ("action", e.Key) })];
}

/// <summary>One action as the add page offers it: which action, its picker name and caption, its search words, its place.</summary>
internal sealed record PowerEntry(PowerAction Action, LocalText Label, LocalText Description, IReadOnlyList<string> Keywords, int Rank)
{
    /// <summary>Its key: the action's camelCase name (<c>signOut</c>), as its config writes it.</summary>
    public string Key => char.ToLowerInvariant(Action.ToString()[0]) + Action.ToString()[1..];
}

/// <summary>
/// [S-17400] The power button: one kind whose config holds one of the seven actions (its Action line) in one of the two
/// looks; offered as a widget per action ([S-17401]), drawn by the SDK's one view (<see cref="PowerButtonView"/>).
/// </summary>
public sealed class PowerModule : IWidgetModule
{
    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("power"),
        ConfigType = typeof(PowerButtonConfig),
        CreateDefault = () => new PowerButtonConfig(),
        Json = PowerJsonContext.Default,
        Keywords = ["power", "power button"],
        Label = PowerStr.Power_Kind_Label.Local(),
        Description = PowerStr.Power_Kind_Desc.Local(),
        Glyph = Glyphs.Power,
        // [S-17151] A power button's Switch row keeps the room for its why line (armed, failed); its tile none at rest.
        // [S-17403] The button's free box in Tile and Round; the thin row's sizing in Thin row.
        Sizing = c => PowerButtonFace.Sizing((PowerButtonConfig)c, Strings.Current),
        Traits = WidgetTraits.HasItems | WidgetTraits.OneReadout,
        Add = new(AddFolderId.PowerButtons, 0, 0),
        Presets = PowerActions.Presets,
        Merges = PowerActions.Merges,
    };

    public FrameworkElement CreateView(IWidgetHost host) => new PowerButtonView(host);

    /// <summary>[S-17400] Its own line: Action, which action it runs, every action by its name.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        if (config is not PowerButtonConfig power)
        {
            return;
        }

        (PowerAction, string)[] actions = [.. PowerActions.All.Select(e => (e.Action, PowerActionRules.Label(e.Action)))];
        menu.Lines.Add(menu.Choice(PowerButtonView.Glyph(power.Action), PowerStr.Power_Action_Label.Text(), actions, power.Action, value => power.Action = value));
    }
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(PowerButtonConfig))]
internal sealed partial class PowerJsonContext : JsonSerializerContext;
