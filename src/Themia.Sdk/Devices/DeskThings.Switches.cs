using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Devices;

/// <summary>[S-24069]..[S-24072] A quick setting and a power action as desktop icons: what they are called and drawn as, and where a setting is in Windows. What they do is their widgets' own sources'.</summary>
public static partial class DeskThings
{
    /// <summary>[S-24069] The quick setting as a thing.</summary>
    public static DeskThing Of(Locale locale, QuickToggle toggle)
        => new() { Kind = DeskThingKind.Toggle, Id = QuickToggleRules.Key(toggle), Name = DeviceRules.DisplayName(QuickToggleRules.Name(locale, toggle)) };

    /// <summary>[S-24071] The power action as a thing.</summary>
    public static DeskThing Of(Locale locale, PowerAction action)
        => new() { Kind = DeskThingKind.Power, Id = PowerActionRules.Key(action), Name = DeviceRules.DisplayName(PowerActionRules.Label(locale, action)) };

    /// <summary>[S-24070] The page of Windows a quick setting is on.</summary>
    public static string TogglePage(QuickToggle toggle) => toggle switch
    {
        QuickToggle.Wifi => WifiPage,
        QuickToggle.Bluetooth => DevicesPage,
        QuickToggle.AirplaneMode => "ms-settings:network-airplanemode",
        QuickToggle.EnergySaver => BatteryPage,
        QuickToggle.NightLight => "ms-settings:nightlight",
        QuickToggle.RotationLock => "ms-settings:display",
        QuickToggle.DoNotDisturb => "ms-settings:notifications",
        QuickToggle.Sound or QuickToggle.Microphone or QuickToggle.SpatialSound => "ms-settings:sound",
        QuickToggle.MonoAudio => "ms-settings:easeofaccess-audio",
        QuickToggle.ColorFilters => "ms-settings:easeofaccess-colorfilter",
        QuickToggle.GameMode => "ms-settings:gaming-gamemode",
        _ => throw new ArgumentOutOfRangeException(nameof(toggle), toggle, "no page for this setting"),
    };

    /// <summary>
    /// [S-24069] The face of a quick setting: lit while it is on. One Windows does not let be switched is faded with why, one it did not switch
    /// says so, and until Windows has answered nothing is claimed of it.
    /// </summary>
    public static DeskThingFace Toggle(Locale locale, DeskThing thing, ToggleReading reading, bool refused)
    {
        ArgumentNullException.ThrowIfNull(thing);
        if (QuickToggleRules.OfKey(thing.Id) is not { } toggle)
        {
            return new(DeskThingState.Waiting, string.Empty, new DeskThingPicture(Glyphs.Settings), [], []);
        }

        var (name, picture, look) = (QuickToggleRules.Name(locale, toggle), new DeskThingPicture(QuickToggleRules.Glyph(toggle)), QuickToggleRules.Look(reading));
        switch (look)
        {
            case ToggleLook.Unavailable:
                var least = Strings.Get(locale, reading.Block is ToggleBlock.NoHardware or ToggleBlock.NoDevice ? Str.Desktop_Thing_NotHere : Str.Desktop_Thing_Blocked);
                return new(DeskThingState.Away, name, picture, Wordings(QuickToggleFacts.Blocked(locale, reading.Block), [.. QuickToggleFacts.BlockedShort(locale, reading.Block), least]),
                    [QuickToggleRules.Reason(locale, reading.Block) ?? QuickToggleFacts.Blocked(locale, reading.Block)]);
            case ToggleLook.On or ToggleLook.Off:
                var on = look == ToggleLook.On;
                var says = refused ? Strings.Get(locale, Str.Toggles_Fact_Refused) : QuickToggleRules.StateText(locale, look);
                return new(DeskThingState.Here, name, picture, refused ? Wordings(says, Strings.Get(locale, Str.Desktop_Thing_Refused)) : [new(says)], [refused ? Strings.Get(locale, Str.Toggles_Reason_Refused) : says],
                    Alarm: refused, Shows: new LitTile(QuickToggleRules.Glyph(toggle, on), on));
            default:
                return new(DeskThingState.Reading, name, picture, [], []);
        }
    }

    /// <summary>[S-24070] The word of a click on a quick setting, for the icon's menu: what it would do now; null where it does nothing.</summary>
    public static string? ToggleDoes(Locale locale, ToggleReading reading)
        => reading.CanSwitch ? Strings.Get(locale, reading.On == true ? Str.Desktop_Thing_TurnOff : Str.Desktop_Thing_TurnOn) : null;

    /// <summary>[S-24069] What a quick setting shows on Add icon, which asks Windows for none of them: a usual PC's.</summary>
    public static ToggleReading SampleToggle(string id)
        => ToggleReading.Of(QuickToggleRules.OfKey(id) is QuickToggle.Wifi or QuickToggle.Bluetooth or QuickToggle.Sound or QuickToggle.Microphone);

    /// <summary>
    /// [S-24071] The face of a power action: its glyph alone, with nothing to say. Armed, it is filled red and asks for the second opening; a
    /// run that failed says why, one this PC cannot do is faded.
    /// </summary>
    public static DeskThingFace Power(Locale locale, DeskThing thing, PowerLook look, PowerOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(thing);
        if (PowerActionRules.OfKey(thing.Id) is not { } action)
        {
            return new(DeskThingState.Waiting, string.Empty, new DeskThingPicture(Glyphs.Power), [], []);
        }

        var (name, picture) = (PowerActionRules.Label(locale, action), new DeskThingPicture(PowerActionRules.Glyph(action)));
        switch (look)
        {
            case PowerLook.Unavailable:
                return new(DeskThingState.Away, name, picture, Wordings(Strings.Get(locale, Str.WidgetsC_Power_OffHere), StringCatalog.Raw(locale, Str.WidgetsC_Power_OffHereShort), Strings.Get(locale, Str.Toggle_Off)),
                    [Strings.Get(locale, Str.WidgetsC_Power_HibernateUnavailable)]);
            case PowerLook.Armed:
                var again = Strings.Format(locale, Str.Desktop_Power_Again, ("action", PowerActionRules.Verb(locale, action)));
                return new(DeskThingState.Here, name, picture, [new(again), new(Strings.Get(locale, Str.WidgetsC_Power_Again))], [again],
                    Alarm: true, Shows: new LevelTile(picture.Glyph, 1, ColourRole.Critical));
            case PowerLook.Running:
                var working = Strings.Get(locale, Str.WidgetsC_Power_Working);
                return new(DeskThingState.Here, name, picture, [new(working)], [working], Shows: new PlainTile(picture.Glyph) { Busy = true });
            case PowerLook.Failed:
                return new(DeskThingState.Here, name, picture, Wordings(PowerActionRules.FailureReason(locale, outcome), [.. PowerActionRules.ShortReasons(locale, outcome), Strings.Get(locale, Str.WidgetsC_Power_FailedShort)]),
                    [PowerActionRules.FailureMessage(locale, action, outcome) ?? name], Alarm: true);
            default:
                return new(DeskThingState.Here, name, picture, [], [PowerButtonFacts.Effect(locale, action)]);
        }
    }

    /// <summary>An answer in every wording there is of it, each once, the longest first.</summary>
    private static IReadOnlyList<DeskThingWord> Wordings(string? whole, params IReadOnlyList<string?> shorter)
        => [.. shorter.Prepend(whole).OfType<string>().Distinct(StringComparer.Ordinal).Select(w => new DeskThingWord(w))];

    /// <summary>[S-24071] The power actions Add icon offers: hibernation only where this PC can.</summary>
    public static IReadOnlyList<DeskThing> PowerActions(Locale locale, bool hibernates)
        => [.. PowerActionRules.All.Where(a => PowerActionRules.Available(a, hibernates)).Select(a => Of(locale, a))];
}
