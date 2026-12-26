using System.Security.Cryptography;
using System.Text;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Sdk.Devices;

/// <summary>[S-21766] [S-23460] What of this PC a desktop icon can stand for, from the feeds' last records: an icon's page chooses among them, Add icon shows them.</summary>
public static partial class DeskThings
{
    /// <summary>[S-23460] The drives Windows lists, in its order.</summary>
    public static IReadOnlyList<DeskThing> Drives(Locale locale, IReadOnlyList<DriveEntry> drives)
    {
        ArgumentNullException.ThrowIfNull(drives);
        return [.. drives.Select(d => Of(locale, d))];
    }

    /// <summary>
    /// [S-21766] The devices an icon can stand for, by name: every paired Bluetooth one, and those whose battery Windows
    /// reports that are not among them (a controller, a mouse on its own receiver), told apart by name.
    /// </summary>
    public static IReadOnlyList<DeskThing> Devices(Locale locale, BluetoothSnapshot paired, DeviceBatterySnapshot batteries)
    {
        ArgumentNullException.ThrowIfNull(batteries);
        var list = new List<DeskThing>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Add(DeskThing? thing)
        {
            if (thing is not null && (thing.Name.Length == 0 || names.Add(thing.Name)) && !list.Exists(d => Same(d, thing)))
            {
                list.Add(thing);
            }
        }

        if (paired.Status == BluetoothStatus.Ok)
        {
            DeviceRules.Arrange(paired.Devices, connectedOnly: false, string.Empty).ForEach(device => Add(Of(device)));
        }

        foreach (var reading in batteries.Readings)
        {
            Add(Of(batteries.Readings, reading.Id));
        }

        return [.. list.OrderBy(d => Called(locale, d), StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>[S-23223] The networks an icon of <paramref name="kind"/> can stand for: every Wi-Fi one Windows has saved, or every adapter, by name.</summary>
    public static IReadOnlyList<DeskThing> Networks(DeskThingKind kind, NetworkLinksSnapshot read)
    {
        ArgumentNullException.ThrowIfNull(read);
        var things = kind == DeskThingKind.Wifi ? read.Wifi.Select(Of) : read.Adapters.Select(Of);
        return [.. things.OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>What a list calls <paramref name="thing"/>: its name, or that it has none, or what is yet to be chosen.</summary>
    public static string Called(Locale locale, DeskThing thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return thing.Name.Length > 0 ? thing.Name : DeskThingRules.Of(thing).Unchosen(locale);
    }

    /// <summary>[S-23461] [S-24064] Whether both stand for one thing: its kind, which and what of it, whatever it was last called.</summary>
    public static bool Same(DeskThing a, DeskThing b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return a.Kind == b.Kind && string.Equals(a.Id, b.Id, StringComparison.OrdinalIgnoreCase)
            && string.Equals(a.Which ?? string.Empty, b.Which ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>[S-23460] An own icon's id for the offer of <paramref name="thing"/>: the same at every read, and it says nothing of the thing.</summary>
    public static string OfferId(DeskThing thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(thing.Which is { } which ? $"{thing.Kind}|{thing.Id}|{which}" : $"{thing.Kind}|{thing.Id}")))[..32];
    }
}
