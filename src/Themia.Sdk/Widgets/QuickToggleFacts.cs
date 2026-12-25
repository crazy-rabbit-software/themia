using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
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

    /// <summary>[S-21056] What the live figures are held at: a link of the most digits, as many devices as two digits count, an output's name of usual length.</summary>
    private const long WidestLink = 888_800_000;
    private const int WidestCount = 88;
    private const string HeldDevice = "Speakers (USB)";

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

    /// <summary>[S-22800] The toggle's card: its names and, while it cannot be switched or Windows refused, why ([S-22806]).</summary>
    public static ToggleCard Card(Locale locale, QuickToggle toggle, ToggleReading reading, ToggleLook look, bool refused)
        => new(
            Names(locale, toggle),
            AllNames.GetOrAdd(locale, l => [.. QuickToggleRules.All.Select(t => Names(l, t))]),
            look == ToggleLook.Unavailable || refused ? Of(locale, toggle, reading, look, refused, ToggleFeeds.None, default) : CardFacts.None);

    /// <summary>
    /// [S-22807] What stands under the pointer: the state in words ([S-3904]) and, a line each, what else is known of it (WR-180: a card says no
    /// more when it is larger, so the facts are here).
    /// </summary>
    public static string Hover(Locale locale, QuickToggle toggle, ToggleReading reading, ToggleLook look, bool refused, ToggleFeeds feeds, DateTimeOffset now)
    {
        var tip = QuickToggleRules.Tooltip(locale, toggle, reading, look, refused);
        if (refused || look is not (ToggleLook.On or ToggleLook.Off))
        {
            return tip;
        }

        var facts = Of(locale, toggle, reading, look, refused, feeds, now);
        var first = facts.RowsSay ? facts.Short : facts.Long;
        return string.Join('\n', [tip, .. first.Length > 0 ? [first] : Array.Empty<string>(), .. facts.Rows.Skip(facts.Said).Select(r => $"{r.Name}: {string.Join(' ', r.Values.Take(1).Select(v => v.Text))}")]);
    }

    /// <summary>[S-21068] Every toggle's names by language.</summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Locale, IReadOnlyList<PressNames>> AllNames = new();

    private static PressNames Names(Locale locale, QuickToggle toggle) => new(QuickToggleRules.Name(locale, toggle), ShortName(locale, toggle));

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
            return CardFacts.Of(QuickToggleRules.Reason(locale, reading.Block) ?? Blocked(locale, reading.Block), [Blocked(locale, reading.Block), .. BlockedShort(locale, reading.Block)]);
        }

        if (look == ToggleLook.Unknown)
        {
            return CardFacts.Of(S(Str.Toggles_Fact_CheckingLong), S(Str.Toggles_Fact_Checking));
        }

        if (refused)
        {
            return CardFacts.Of(S(Str.Toggles_Reason_Refused), S(Str.Toggles_Fact_Refused));
        }

        var on = look == ToggleLook.On;
        var detail = reading.On == on ? reading.Detail : null;
        return (toggle, on) switch
        {
            (QuickToggle.Wifi, true) => Wifi(locale, feeds.Network),
            (QuickToggle.Bluetooth, true) => Bluetooth(locale, feeds.Bluetooth),
            (QuickToggle.AirplaneMode, true) => CardFacts.Of(S(Str.Toggles_Fact_NoRadio), S(Str.Toggles_Fact_NoWireless)),
            (QuickToggle.EnergySaver, _) => Saver(locale, on && detail is { HighSavings: true }, feeds.Battery),
            (QuickToggle.NightLight, true) => Night(locale, detail?.Since, now),
            (QuickToggle.RotationLock, true) => CardFacts.Only(S(Str.Toggles_Fact_Rotation)),
            (QuickToggle.DoNotDisturb, true) => detail?.Quiet switch
            {
                QuietKind.Priority => CardFacts.Of(S(Str.Toggles_Fact_PriorityLong), S(Str.Toggles_Fact_Priority)),
                QuietKind.Alarms => CardFacts.Of(S(Str.Toggles_Fact_Alarms), S(Str.Toggles_Fact_Alarms)),
                _ => CardFacts.None,
            },
            (QuickToggle.Sound, true) => Level(locale, detail),
            (QuickToggle.Sound, false) => Sound(locale, detail?.Device, S(Str.Toggles_Fact_Muted), name => Strings.Format(locale, Str.Toggles_Fact_DeviceMuted, ("device", name))),
            (QuickToggle.Microphone, true) => CardFacts.Only(S(Str.Toggles_Fact_Heard)),
            (QuickToggle.Microphone, false) => CardFacts.Of(S(Str.Toggles_Fact_NotHeardLong), S(Str.Toggles_Fact_NotHeard)),
            (QuickToggle.SpatialSound, true) => detail?.Format is { Length: > 0 } format ? CardFacts.Of(format, format, Maker(format)) : CardFacts.None,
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

    /// <summary>[S-21046] <see cref="Blocked"/> in fewer words, the longest first; null where the language has none, none where it is short already.</summary>
    private static IReadOnlyList<string?> BlockedShort(Locale locale, ToggleBlock block) => block switch
    {
        ToggleBlock.NoHardware => [StringCatalog.Raw(locale, Str.Toggles_Block_NoHardware_Short)],
        ToggleBlock.NotOnWindows => [StringCatalog.Raw(locale, Str.Toggles_Block_NotOnWindows_Short)],
        ToggleBlock.NoSwitch or ToggleBlock.NotSupported => [StringCatalog.Raw(locale, Str.Toggles_Block_NotSupported_Short)],

        // Who holds it, for as long as that fits: never a wording that reads as the ordinary off state.
        ToggleBlock.TurnedOff => [StringCatalog.Raw(locale, Str.Toggles_Block_TurnedOff_Short), StringCatalog.Raw(locale, Str.Toggles_Block_TurnedOff_Least)],
        _ => [],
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
            return Unconnected(locale, Str.Toggles_Fact_NoNetwork);
        }

        var wifi = wireless[0];
        var connected = Links(locale, Str.Toggles_Fact_Connected, Str.Toggles_Fact_NoNetwork);
        var rows = new List<FactRow>(3);
        FactWording? said = null;
        if (wifi.LinkBitsPerSecond > 0)
        {
            var link = NetworkDetailRules.LinkSpeed(locale, wifi.LinkBitsPerSecond);
            said = new(
                Strings.Format(locale, Str.Toggles_Fact_ConnectedAt, ("speed", link)),
                Strings.Format(locale, Str.Toggles_Fact_ConnectedAt, ("speed", NetworkDetailRules.LinkSpeed(locale, WidestLink))));
            rows.Add(new FactRow(Strings.Get(locale, Str.Details_Network_LinkSpeed), FactValue.Figure(link)));
        }

        rows.Add(new FactRow(Strings.Get(locale, Str.Details_Network_Download), FactValue.Figure(Formatting.Rate(locale, wifi.Down))));
        rows.Add(new FactRow(Strings.Get(locale, Str.Details_Network_Upload), FactValue.Figure(Formatting.Rate(locale, wifi.Up))));
        return said is null ? new CardFacts(connected, 0, rows) : new CardFacts([said, .. connected], 1, rows, Said: 1);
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
            return Unconnected(locale, Str.Toggles_Fact_NoDevice);
        }

        var count = new FactWording(Strings.Plural(locale, Str.Toggles_Fact_Devices, devices.Count), Strings.Plural(locale, Str.Toggles_Fact_Devices, WidestCount));
        var batteries = devices.Where(d => d is { BatteryPercent: >= 0 and <= 100, Name.Length: > 0 }).OrderBy(d => d.BatteryPercent).ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase).ToList();
        if (batteries.Count == 0)
        {
            return CardFacts.Of(count, count);
        }

        string Lowest(string devices, int percent) => Strings.Format(locale, Str.Toggles_Fact_DevicesLowest, ("devices", devices), ("percent", LocaleFormat.Percent(locale, percent)));
        return new CardFacts(
            [new(Lowest(count.Text, batteries[0].BatteryPercent!.Value), Lowest(count.Held, 100)), count],
            1,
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

        FactWording Left(Str words) => new(Strings.Format(locale, words, ("percent", LocaleFormat.Percent(locale, percent))), Strings.Format(locale, words, ("percent", LocaleFormat.Percent(locale, 100))));
        var left = Left(Str.Toggles_Fact_Left);
        return new CardFacts(
            high ? [Left(Str.Toggles_Fact_HighLeft), left] : [left],
            high ? 1 : 0,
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

        // Held by the widest time and the widest date, so neither the minute nor the day after changes the card.
        var widest = HeldTime.Widest([HeldTime.Clock(locale), HeldTime.Date(locale, DateStyle.MonthDayShort)]);
        FactWording Since(Str words) => new(Strings.Format(locale, words, ("time", when)), Strings.Format(locale, words, ("time", widest)));
        return CardFacts.Of(Since(Str.Toggles_Fact_WarmSince), Since(Str.Toggles_Fact_Since));
    }

    private static CardFacts Level(Locale locale, ToggleDetail? detail)
    {
        if (detail?.Level is not { } level)
        {
            return CardFacts.None;
        }

        var (percent, full) = (Formatting.Percent(locale, level), Formatting.Percent(locale, 1));
        string At(string share) => Strings.Format(locale, Str.Toggles_Fact_At, ("percent", share));
        string With(string name, string share) => Strings.Format(locale, Str.Toggles_Fact_DeviceAt, ("device", name), ("percent", share));
        var at = new FactWording(At(percent), At(full));
        return detail.Device is { Length: > 0 } device ? CardFacts.Of(new FactWording(With(device, percent), With(HeldDevice, full)), at) : CardFacts.Of(at, at);
    }

    /// <summary>Muted, with the output's name where the card has the room its name is held at.</summary>
    private static CardFacts Sound(Locale locale, string? device, string muted, Func<string, string> named)
        => device is { Length: > 0 } ? CardFacts.Of(new FactWording(named(device), named(HeldDevice)), new FactWording(muted)) : CardFacts.Of(muted, muted);

    /// <summary>[S-21056] Connected or not, each wording held by the wider of the two: a connection that goes changes the words and no form.</summary>
    private static IReadOnlyList<FactWording> Links(Locale locale, Str state, Str least)
    {
        var (on, off) = (Strings.Get(locale, Str.Toggles_Fact_Connected), Strings.Get(locale, Str.Toggles_Fact_NotConnected));
        var connected = state == Str.Toggles_Fact_Connected;
        var words = new FactWording(connected ? on : off, HeldTime.Widest([on, off]));
        return StringCatalog.Raw(locale, least) is { } none ? [words, new(connected ? on : none, HeldTime.Widest([on, none]))] : [words];
    }

    private static CardFacts Unconnected(Locale locale, Str least) => new(Links(locale, Str.Toggles_Fact_NotConnected, least), 0, []);

    /// <summary>A spatial format without its maker: "Sonic", "Atmos"; null where the name is one word.</summary>
    private static string? Maker(string format) => format.IndexOf(' ', StringComparison.Ordinal) is > 0 and var at ? format[(at + 1)..] : null;
}
