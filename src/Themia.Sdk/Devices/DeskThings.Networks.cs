using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;

namespace Themia.Sdk.Devices;

/// <summary>[S-23220]..[S-23224] The networks a desktop icon stands for: a saved Wi-Fi network and a network adapter.</summary>
public static partial class DeskThings
{
    /// <summary>[S-23222] Windows' Wi-Fi page: where a Wi-Fi network is opened that is connected, or cannot be.</summary>
    public const string WifiPage = "ms-settings:network-wifi";

    /// <summary>[S-23222] Windows' network page: where an adapter is opened.</summary>
    public const string NetworkPage = "ms-settings:network-status";

    /// <summary>The most bars Windows shows.</summary>
    private const int MostBars = 5;

    /// <summary>[S-23220] A saved Wi-Fi network as a thing.</summary>
    public static DeskThing Of(WifiNetwork network) => new() { Kind = DeskThingKind.Wifi, Id = network.Name, Name = DeviceRules.DisplayName(network.Name) };

    /// <summary>[S-23220] A network adapter as a thing: by its id, so a rename is still the same adapter.</summary>
    public static DeskThing Of(NetworkAdapterEntry adapter)
    {
        ArgumentNullException.ThrowIfNull(adapter);
        return new() { Kind = DeskThingKind.Adapter, Id = adapter.Id, Name = DeviceRules.DisplayName(adapter.Name), Medium = adapter.Medium };
    }

    /// <summary>
    /// [S-23222] Whether opening the Wi-Fi network <paramref name="name"/> connects to it: a saved one this PC is not on, nor on its
    /// way to, with Wi-Fi switched on. Otherwise opening it opens Windows' Wi-Fi page.
    /// </summary>
    public static bool CanConnect(string name, NetworkLinksSnapshot read)
    {
        ArgumentNullException.ThrowIfNull(read);
        return read is { Status: NetworkLinksStatus.Ok, Radio: WifiRadio.On } && read.Saved(name) is { Connected: false, Connecting: false };
    }

    /// <summary>[S-23222] Whether this PC is on the Wi-Fi network <paramref name="name"/>, so it can be left.</summary>
    public static bool CanDisconnect(string name, NetworkLinksSnapshot read)
    {
        ArgumentNullException.ThrowIfNull(read);
        return read.Status == NetworkLinksStatus.Ok && read.Saved(name) is { Connected: true };
    }

    /// <summary>
    /// [S-23221] A saved Wi-Fi network's face: "Connected" with Windows' own signal bars as its level, "Connecting…", else why not:
    /// not connected, Wi-Fi off, none in this PC, or no longer saved.
    /// </summary>
    public static DeskThingFace Wifi(Locale locale, DeskThing thing, NetworkLinksSnapshot read)
    {
        ArgumentNullException.ThrowIfNull(thing);
        ArgumentNullException.ThrowIfNull(read);
        var picture = NetworkPicture(AdapterMedium.Wireless);
        if (!thing.Chosen)
        {
            return new(DeskThingState.Waiting, string.Empty, picture, [], []);
        }

        if (Unsettled(locale, thing, read, picture) is { } unsettled)
        {
            return unsettled;
        }

        if (read.Radio != WifiRadio.On)
        {
            return NotOn(locale, thing.Name, picture, read.Radio == WifiRadio.Off ? Str.Desktop_Thing_WifiOff : Str.Desktop_Thing_NoWifi);
        }

        return read.Saved(thing.Id) switch
        {
            null => NotOn(locale, thing.Name, picture, Str.Desktop_Thing_NotSaved),
            { Connected: true } on => On(locale, thing.Name, picture, on.Bars),
            { Connecting: true } => new(DeskThingState.Reading, thing.Name, picture,
                [new(Strings.Get(locale, Str.Drives_Pending)), new(Strings.Get(locale, Str.Desktop_Thing_Joining))], [Strings.Get(locale, Str.Drives_Pending)]),
            _ => NotOn(locale, thing.Name, picture, Str.Details_Disk_NotConnected),
        };
    }

    /// <summary>[S-23221] A network adapter's face: its name as Windows has it, "Connected" or "Not connected"; one that is gone the same.</summary>
    public static DeskThingFace Adapter(Locale locale, DeskThing thing, NetworkLinksSnapshot read)
    {
        ArgumentNullException.ThrowIfNull(thing);
        ArgumentNullException.ThrowIfNull(read);
        if (!thing.Chosen)
        {
            return new(DeskThingState.Waiting, string.Empty, NetworkPicture(AdapterMedium.Ethernet), [], []);
        }

        var picture = NetworkPicture(thing.Medium ?? AdapterMedium.Other);
        if (Unsettled(locale, thing, read, picture) is { } unsettled)
        {
            return unsettled;
        }

        if (NetworkAdapterRules.Find(read.Adapters, thing.Id) is not { } adapter)
        {
            return NotOn(locale, thing.Name, picture, Str.Details_Disk_NotConnected);
        }

        var (name, shown) = (DeviceRules.DisplayName(adapter.Name), NetworkPicture(adapter.Medium));
        return adapter.Connected ? On(locale, name, shown, null) with { Shows = new GraphTile(shown.Glyph, ItemGraph.Empty) } : NotOn(locale, name, shown, Str.Details_Disk_NotConnected);
    }

    /// <summary>[S-23772] The adapter whose traffic is <paramref name="thing"/>'s: itself, or the one that is on the Wi-Fi network; null while there is none.</summary>
    public static string? AdapterOf(DeskThing thing, NetworkLinksSnapshot read)
    {
        ArgumentNullException.ThrowIfNull(thing);
        ArgumentNullException.ThrowIfNull(read);
        return thing.Kind switch
        {
            DeskThingKind.Adapter => thing.Id,
            DeskThingKind.Wifi => read.Saved(thing.Id) is { Connected: true } on ? on.Adapter : null,
            _ => null,
        };
    }

    /// <summary>
    /// [S-23772] <paramref name="face"/>, a network's this PC is on, saying what comes in and goes out through <paramref name="rate"/> in place of
    /// "Connected", and the link's speed in its tip. The wording is measured at the widest rate of three figures, so it does not change as the rate does.
    /// </summary>
    public static DeskThingFace Moving(Locale locale, DeskThingFace face, InterfaceRate? rate)
    {
        ArgumentNullException.ThrowIfNull(face);
        if (face.State != DeskThingState.Here || rate is not { } now)
        {
            return face;
        }

        return face with
        {
            Words = Rates(locale, now.Down, now.Up),
            Tip = now.LinkBitsPerSecond > 0 ? [.. face.Tip, Say(locale, Str.Desktop_Thing_Tip_LinkSpeed, "speed", NetworkDetailRules.LinkSpeed(locale, now.LinkBitsPerSecond))] : face.Tip,
        };
    }

    /// <summary>What comes in and what goes out, then what comes in alone, each measured at the widest rate of three figures.</summary>
    private static IReadOnlyList<DeskThingWord> Rates(Locale locale, double comes, double goes)
    {
        const double Widest = 999 * 1024.0 * 1024;
        static string Longer(string a, string b) => a.Length >= b.Length ? a : b;
        var (down, up) = (NetworkDetailRules.DownRate(locale, comes), NetworkDetailRules.UpRate(locale, goes));
        var (most, mostUp) = (Longer(NetworkDetailRules.DownRate(locale, Widest), down), Longer(NetworkDetailRules.UpRate(locale, Widest), up));
        return [new($"{down}  {up}", $"{most}  {mostUp}") { OwnLine = true }, new(down, most)];
    }

    /// <summary>The face while there is no good read: nothing said before the first, why for the tip after a failed one.</summary>
    private static DeskThingFace? Unsettled(Locale locale, DeskThing thing, NetworkLinksSnapshot read, DeskThingPicture picture) => read.Status switch
    {
        NetworkLinksStatus.Ok => null,
        NetworkLinksStatus.Failed => Unread(thing, picture, Strings.Get(locale, Str.Desktop_Thing_Tip_Unread)),
        _ => new(DeskThingState.Reading, thing.Name, picture, [], []),
    };

    private static DeskThingFace On(Locale locale, string name, DeskThingPicture picture, int? bars)
    {
        var connected = Strings.Get(locale, Str.Desktop_Thing_Connected);
        var state = Say(locale, Str.Desktop_Thing_Tip_State, "state", connected);
        var signal = bars is >= 0 and <= MostBars ? bars : null;
        return new(DeskThingState.Here, name, picture, [new(connected), new(string.Empty)],
            signal is { } has
                ? [state, Strings.Format(locale, Str.Desktop_Thing_Tip_Signal, ("bars", LocaleFormat.Integer(locale, has)), ("most", LocaleFormat.Integer(locale, MostBars)))]
                : [state],
            Shows: signal is { } lit ? new StepsTile(picture.Glyph, lit, MostBars) : null);
    }

    /// <summary>A network this PC is not on: why, in short "Offline".</summary>
    private static DeskThingFace NotOn(Locale locale, string name, DeskThingPicture picture, Str key)
    {
        var why = Strings.Get(locale, key);
        return new(DeskThingState.Away, name, picture, [new(why), new(Strings.Get(locale, Str.Desktop_Thing_Offline))], [why]);
    }

    internal static DeskThingPicture NetworkPicture(AdapterMedium medium) => new(DeviceItems.Glyph(medium), Medium: medium);
}
