using System.Text.Json.Serialization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;

namespace Themia.Core.Model;

/// <summary>[S-21760] What kind of live thing a desktop icon stands for. Each has one face rule (<see cref="DeskThings"/>) over a feed the host already reads.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DeskThingKind>))]
public enum DeskThingKind
{
    /// <summary>A drive (fixed, removable, network): its root is its id.</summary>
    Drive = 0,

    /// <summary>A paired Bluetooth device: its endpoint id, as the Bluetooth list keys it.</summary>
    Bluetooth = 1,

    /// <summary>A device whose battery Windows reports, on Bluetooth or not: its container where Windows names one, else its reading's id.</summary>
    Battery = 2,

    /// <summary>[S-23220] A Wi-Fi network Windows has saved: the name of its profile.</summary>
    Wifi = 3,

    /// <summary>[S-23220] A network adapter (Ethernet, a VPN's, Wi-Fi's own): its id.</summary>
    Adapter = 4,
}

/// <summary>
/// [S-21760] The live thing a desktop icon stands for: which one, and what it was last called and looked like, so an icon whose
/// thing is away keeps its name and picture. Opened, moved, fenced, named, copied and deleted as an own icon is; deleting the
/// icon does nothing to the thing.
/// </summary>
public sealed class DeskThing
{
    /// <summary>The longest id kept (a device-interface id is well under it).</summary>
    public const int MaxId = 512;

    public DeskThingKind Kind { get; set; }

    /// <summary>Which one (<see cref="DeskThingKind"/> says by what); empty until it is chosen.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>What it was last called, never shown while its feed names it. The user's own name for the icon is the icon's label.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>What a drive last was (a stick and an external disk both <see cref="VolumeKind.Removable"/>): a pulled stick keeps a stick's picture. Null for a device.</summary>
    public VolumeKind? Volume { get; set; }

    /// <summary>What a device last was, as its list has it, so one that is away keeps its picture. Null for a drive.</summary>
    public DeviceKind? Device { get; set; }

    /// <summary>[S-21764] The picture the user chose for a device; null: automatic, by what it is.</summary>
    public DeviceKind? Picture { get; set; }

    /// <summary>[S-23224] What a network last ran over, so one that is away keeps its picture. Null for any other thing.</summary>
    public AdapterMedium? Medium { get; set; }

    /// <summary>Whether a thing is chosen.</summary>
    [JsonIgnore]
    public bool Chosen => Id.Length > 0;

    /// <summary>Whether it is a device: a Bluetooth one, or one a battery is known of.</summary>
    [JsonIgnore]
    public bool IsDevice => Kind is DeskThingKind.Bluetooth or DeskThingKind.Battery;

    public DeskThing Clone() => new() { Kind = Kind, Id = Id, Name = Name, Volume = Volume, Device = Device, Picture = Picture, Medium = Medium };

    /// <summary>
    /// Load repair, each said: an id that names nothing of its kind is no choice (the icon waits for one), a name is one line.
    /// False where the kind is none this build knows: the icon then stands for no thing.
    /// </summary>
    public bool Repair(List<string> notes)
    {
        ArgumentNullException.ThrowIfNull(notes);
        if (!Enum.IsDefined(Kind))
        {
            notes.Add("desktop icon stood for an unknown kind of thing; dropped");
            return false;
        }

        var id = Id ?? string.Empty;
        var usable = Kind == DeskThingKind.Drive ? DiskRules.Root(id) ?? string.Empty
            : id.Length <= MaxId && !id.Any(char.IsControl) ? id
            : string.Empty;
        if (!string.Equals(usable, Id, StringComparison.Ordinal))
        {
            Id = usable;
            notes.Add("desktop icon's thing was unusable; made whole");
        }

        var name = DeviceRules.DisplayName(Name);
        if (!string.Equals(name, Name, StringComparison.Ordinal))
        {
            Name = name;
            notes.Add("desktop icon's last name of its thing was unusable; made whole");
        }

        if (Volume is { } volume && (Kind != DeskThingKind.Drive || !Enum.IsDefined(volume)))
        {
            Volume = null;
            notes.Add("desktop icon's last kind of drive was unusable; dropped");
        }

        if ((Device is { } device && (!IsDevice || !Enum.IsDefined(device))) || (Picture is { } picture && (!IsDevice || !Enum.IsDefined(picture))))
        {
            Device = null;
            Picture = null;
            notes.Add("desktop icon's kind of device was unusable; dropped");
        }

        if (Medium is { } medium && (Kind is not (DeskThingKind.Wifi or DeskThingKind.Adapter) || !Enum.IsDefined(medium)))
        {
            Medium = null;
            notes.Add("desktop icon's kind of network was unusable; dropped");
        }

        return true;
    }
}
