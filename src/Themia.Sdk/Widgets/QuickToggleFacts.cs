using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Cards;

namespace Themia.Core.Widgets;

/// <summary>[S-21043] Which profile do not disturb is on with, where it is one of Windows' own two.</summary>
public enum QuietKind
{
    /// <summary>Not said, or a profile of the person's own.</summary>
    Other = 0,

    /// <summary>Priority notifications and alarms.</summary>
    Priority = 1,

    /// <summary>Alarms alone.</summary>
    Alarms = 2,
}

/// <summary>
/// [S-21043] What a toggle's own source reads besides on and off, as data: the words are <see cref="QuickToggleFacts"/>'. Part of
/// the reading, so a change of it alone reaches the widgets.
/// </summary>
public sealed record ToggleDetail
{
    /// <summary>Energy saver is on with Windows' high savings, not the standard ones.</summary>
    public bool HighSavings { get; init; }

    /// <summary>Night light: when it went on.</summary>
    public DateTimeOffset? Since { get; init; }

    /// <summary>Do not disturb: which profile is in force.</summary>
    public QuietKind Quiet { get; init; }

    /// <summary>Spatial sound: the format in use by its product name ("Windows Sonic"), the same in every language.</summary>
    public string? Format { get; init; }

    /// <summary>Sound: the output's level, 0..1.</summary>
    public double? Level { get; init; }

    /// <summary>Sound: the output's name.</summary>
    public string? Device { get; init; }
}

/// <summary>
/// [S-21044] What the host's other feeds last read, for the toggles whose facts another widget's feed already has. Null: not asked
/// for, or not read yet; then the card says less, never a guess.
/// </summary>
public sealed record ToggleFeeds(ThroughputSample? Network = null, BatteryPower? Battery = null, BluetoothSnapshot? Bluetooth = null)
{
    public static ToggleFeeds None { get; } = new();
}

/// <summary>[S-21044] Which of the host's feeds a toggle's facts come from.</summary>
public enum ToggleFeed
{
    None = 0,
    Network = 1,
    Battery = 2,
    Bluetooth = 3,
}

/// <summary>
/// [S-21042]..[S-21046] What a quick toggle's card says beside the name, toggle by toggle, from what Themia already reads. Never
/// "On" or "Off" ([S-17151]: the button and the switch say that). Pure.
/// </summary>
public static class QuickToggleFacts
{
    /// <summary>[S-21045] Under this charge a connected device's bar is in the caution role.</summary>
    private const int LowBattery = 20;

    /// <summary>[S-21044] The host's feed a toggle's facts need while it shows <paramref name="look"/>; none: its own source has them, or they follow from the state.</summary>
    public static ToggleFeed Feed(QuickToggle toggle, ToggleLook look) => (toggle, look) switch
    {
        (QuickToggle.Wifi, ToggleLook.On) => ToggleFeed.Network,
        (QuickToggle.Bluetooth, ToggleLook.On) => ToggleFeed.Bluetooth,
        (QuickToggle.EnergySaver, ToggleLook.On or ToggleLook.Off) => ToggleFeed.Battery,
        _ => ToggleFeed.None,
    };

    /// <summary>[S-21047] The name for a box the whole one does not fit; null where the language has none, or the name is short already.</summary>
    public static string? ShortName(Locale locale, QuickToggle toggle) => toggle switch
    {
        QuickToggle.AirplaneMode => StringCatalog.Raw(locale, Str.Toggles_AirplaneMode_Short),
        QuickToggle.EnergySaver => StringCatalog.Raw(locale, Str.Toggles_EnergySaver_Short),
        QuickToggle.NightLight => StringCatalog.Raw(locale, Str.Toggles_NightLight_Short),
        QuickToggle.RotationLock => StringCatalog.Raw(locale, Str.Toggles_RotationLock_Short),
        QuickToggle.DoNotDisturb => StringCatalog.Raw(locale, Str.Toggles_DoNotDisturb_Short),
        QuickToggle.Microphone => StringCatalog.Raw(locale, Str.Toggles_Microphone_Short),
        QuickToggle.SpatialSound => StringCatalog.Raw(locale, Str.Toggles_SpatialSound_Short),
        QuickToggle.MonoAudio => StringCatalog.Raw(locale, Str.Toggles_MonoAudio_Short),
        QuickToggle.ColorFilters => StringCatalog.Raw(locale, Str.Toggles_ColorFilters_Short),
        QuickToggle.GameMode => StringCatalog.Raw(locale, Str.Toggles_GameMode_Short),
        _ => null,
    };

    /// <summary>[S-21051] The toggle's card: its names and what it says now.</summary>
    public static PressCard Card(Locale locale, QuickToggle toggle, ToggleReading reading, ToggleLook look, bool refused, ToggleFeeds feeds, DateTimeOffset now)
        => new(new PressNames(QuickToggleRules.Name(locale, toggle), Small: ShortName(locale, toggle)), Of(locale, toggle, reading, look, refused, feeds, now), Disc: true);

    /// <summary>
    /// What the card says: why it cannot be switched or that it is not read yet or was refused, before anything else; else the
    /// facts of the state shown. The source's detail is the read state's: while a click is on its way to the other one it is left out.
    /// </summary>
    public static CardFacts Of(Locale locale, QuickToggle toggle, ToggleReading reading, ToggleLook look, bool refused, ToggleFeeds feeds, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(feeds);
        string S(Str id) => Strings.Get(locale, id);
        if (look == ToggleLook.Unavailable)
        {
            return CardFacts.Of(Blocked(locale, reading.Block), QuickToggleRules.Reason(locale, reading.Block) ?? string.Empty);
        }

        if (look == ToggleLook.Unknown)
        {
            return CardFacts.Of(S(Str.Toggles_Fact_Checking), S(Str.Toggles_Fact_CheckingLong));
        }

        if (refused)
        {
            return CardFacts.Of(S(Str.Toggles_Fact_Refused), S(Str.Toggles_Reason_Refused));
        }

        var on = look == ToggleLook.On;
        var detail = reading.On == on ? reading.Detail : null;
        return (toggle, on) switch
        {
            (QuickToggle.Wifi, true) => Wifi(locale, feeds.Network),
            (QuickToggle.Bluetooth, true) => Bluetooth(locale, feeds.Bluetooth),
            (QuickToggle.AirplaneMode, true) => CardFacts.Of(S(Str.Toggles_Fact_NoWireless), S(Str.Toggles_Fact_NoRadio)),
            (QuickToggle.EnergySaver, _) => Saver(locale, on && detail is { HighSavings: true }, feeds.Battery),
            (QuickToggle.NightLight, true) => Night(locale, detail?.Since, now),
            (QuickToggle.RotationLock, true) => CardFacts.Only(S(Str.Toggles_Fact_Rotation)),
            (QuickToggle.DoNotDisturb, true) => detail?.Quiet switch
            {
                QuietKind.Priority => CardFacts.Of(S(Str.Toggles_Fact_Priority), S(Str.Toggles_Fact_PriorityLong)),
                QuietKind.Alarms => CardFacts.Of(S(Str.Toggles_Fact_Alarms)),
                _ => CardFacts.None,
            },
            (QuickToggle.Sound, true) => Level(locale, detail),
            (QuickToggle.Sound, false) => CardFacts.Of(S(Str.Toggles_Fact_Muted), detail?.Device is { Length: > 0 } device
                ? Strings.Format(locale, Str.Toggles_Fact_DeviceMuted, ("device", device))
                : S(Str.Toggles_Fact_Muted)),
            (QuickToggle.Microphone, true) => CardFacts.Only(S(Str.Toggles_Fact_Heard)),
            (QuickToggle.Microphone, false) => CardFacts.Of(S(Str.Toggles_Fact_NotHeard), S(Str.Toggles_Fact_NotHeardLong)),
            (QuickToggle.SpatialSound, true) => detail?.Format is { Length: > 0 } format ? CardFacts.Of(format) : CardFacts.None,
            (QuickToggle.MonoAudio, true) => CardFacts.Only(S(Str.Toggles_Fact_Mono)),
            (QuickToggle.ColorFilters, true) => CardFacts.Only(S(Str.Toggles_Fact_Filters)),
            (QuickToggle.GameMode, true) => CardFacts.Only(S(Str.Toggles_Fact_Game)),
            _ => CardFacts.None,
        };
    }

    /// <summary>[S-21046] Why it cannot be switched, for a tile; the whole sentence is <see cref="QuickToggleRules.Reason"/>.</summary>
    public static string Blocked(Locale locale, ToggleBlock block) => block switch
    {
        ToggleBlock.NoHardware => Strings.Get(locale, Str.Toggles_Block_NoHardware),
        ToggleBlock.NoDevice => Strings.Get(locale, Str.Toggles_Block_NoDevice),
        ToggleBlock.NotOnWindows => Strings.Get(locale, Str.Toggles_Block_NotOnWindows),
        ToggleBlock.NotNow => Strings.Get(locale, Str.Toggles_Block_NotNow),
        ToggleBlock.NoSwitch or ToggleBlock.NotSupported => Strings.Get(locale, Str.Toggles_Block_NotSupported),
        ToggleBlock.TurnedOff => Strings.Get(locale, Str.Toggles_Block_TurnedOff),
        _ => string.Empty,
    };

    /// <summary>
    /// [S-21044] The Wi-Fi adapter's own link and traffic, never the PC's sum: the wireless adapter that is up, the one that moved
    /// the most since Themia started where there are several (Wi-Fi Direct's idle one beside the real one).
    /// </summary>
    private static CardFacts Wifi(Locale locale, ThroughputSample? network)
    {
        if (network is null)
        {
            return CardFacts.None;
        }

        var wireless = network.Interfaces.Where(i => i.Medium == AdapterMedium.Wireless).OrderByDescending(i => i.SessionDown + i.SessionUp).ToList();
        if (wireless.Count == 0)
        {
            return CardFacts.Of(Strings.Get(locale, Str.Toggles_Fact_NotConnected));
        }

        var wifi = wireless[0];
        var connected = Strings.Get(locale, Str.Toggles_Fact_Connected);
        var rows = new List<FactRow>(3);
        var (said, first) = (connected, 0);
        if (wifi.LinkBitsPerSecond > 0)
        {
            var link = NetworkDetailRules.LinkSpeed(locale, wifi.LinkBitsPerSecond);
            said = Strings.Format(locale, Str.Toggles_Fact_ConnectedAt, ("speed", link));
            rows.Add(new FactRow(Strings.Get(locale, Str.Details_Network_LinkSpeed), FactValue.Figure(link)));
            first = 1;
        }

        rows.Add(new FactRow(Strings.Get(locale, Str.Details_Network_Download), FactValue.Figure(Formatting.Rate(locale, wifi.Down))));
        rows.Add(new FactRow(Strings.Get(locale, Str.Details_Network_Upload), FactValue.Figure(Formatting.Rate(locale, wifi.Up))));
        return new CardFacts(connected, said, rows, first);
    }

    /// <summary>[S-21045] How many devices are connected and the lowest battery among them; each one that reports a battery a row, the lowest first.</summary>
    private static CardFacts Bluetooth(Locale locale, BluetoothSnapshot? bluetooth)
    {
        if (bluetooth is not { Status: BluetoothStatus.Ok, Devices: var all })
        {
            return CardFacts.None;
        }

        var devices = BluetoothReadings.Connected(all);
        if (devices.Count == 0)
        {
            return CardFacts.Of(Strings.Get(locale, Str.Toggles_Fact_NotConnected));
        }

        var count = Strings.Plural(locale, Str.Toggles_Fact_Devices, devices.Count);
        var batteries = devices.Where(d => d is { BatteryPercent: >= 0 and <= 100, Name.Length: > 0 }).OrderBy(d => d.BatteryPercent).ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase).ToList();
        if (batteries.Count == 0)
        {
            return CardFacts.Of(count);
        }

        var lowest = LocaleFormat.Percent(locale, batteries[0].BatteryPercent!.Value);
        return new CardFacts(
            count,
            Strings.Format(locale, Str.Toggles_Fact_DevicesLowest, ("devices", count), ("percent", lowest)),
            [.. batteries.Select(d => new FactRow(d.Name, FactValue.Figure(LocaleFormat.Percent(locale, d.BatteryPercent!.Value)))
            {
                Share = d.BatteryPercent.Value / 100.0,
                BarRole = d.BatteryPercent < LowBattery ? ColourRole.Caution : ColourRole.Accent,
            })],
            RowsSay: true);
    }

    /// <summary>The charge left and the time it lasts; a PC without a battery says nothing.</summary>
    private static CardFacts Saver(Locale locale, bool high, BatteryPower? battery)
    {
        if (battery is not { HasBattery: true, Percent: { } percent } power)
        {
            return CardFacts.None;
        }

        var share = LocaleFormat.Percent(locale, percent);
        var left = Strings.Format(locale, Str.Toggles_Fact_Left, ("percent", share));
        return new CardFacts(
            left,
            high ? Strings.Format(locale, Str.Toggles_Fact_HighLeft, ("percent", share)) : left,
            power.Remaining is { } remaining ? [new FactRow(Strings.Get(locale, Str.Details_Battery_TimeLeft), FactValue.Plain(Formatting.Duration(locale, remaining)))] : []);
    }

    /// <summary>Since when: the time of day within the last 24 hours, the day before that; a time to come (a clock set back) is none.</summary>
    private static CardFacts Night(Locale locale, DateTimeOffset? since, DateTimeOffset now)
    {
        if (since is not { } at || at > now)
        {
            return CardFacts.None;
        }

        var local = at.ToOffset(now.Offset).DateTime;
        var when = now - at < TimeSpan.FromHours(24) ? LocaleFormat.Time(locale, local) : LocaleFormat.Date(locale, local, DateStyle.MonthDayShort);
        return CardFacts.Of(Strings.Format(locale, Str.Toggles_Fact_Since, ("time", when)), Strings.Format(locale, Str.Toggles_Fact_WarmSince, ("time", when)));
    }

    private static CardFacts Level(Locale locale, ToggleDetail? detail)
    {
        if (detail?.Level is not { } level)
        {
            return CardFacts.None;
        }

        var percent = Formatting.Percent(locale, level);
        var at = Strings.Format(locale, Str.Toggles_Fact_At, ("percent", percent));
        return CardFacts.Of(at, detail.Device is { Length: > 0 } device ? Strings.Format(locale, Str.Toggles_Fact_DeviceAt, ("device", device), ("percent", percent)) : at);
    }
}
