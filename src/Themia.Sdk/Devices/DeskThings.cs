using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Devices;

/// <summary>[S-21762] Whether the thing an icon stands for is there.</summary>
public enum DeskThingState
{
    /// <summary>None is chosen yet: the icon waits.</summary>
    Waiting = 0,

    /// <summary>Its feed has not answered yet: nothing is claimed of it.</summary>
    Reading = 1,

    Here = 2,

    /// <summary>It is not there: the words say why, and there is no level.</summary>
    Away = 3,

    /// <summary>Its feed could not be read: the tip says so, and what was read before stands (<see cref="DeskThings.Kept"/>).</summary>
    Unread = 4,
}

/// <summary>[S-21762] An icon's picture as data: the glyph of what the thing is, and what it was read off.</summary>
/// <param name="Glyph">What stands for it on its tile ([S-23770]).</param>
/// <param name="Drive">The drive; null for a device.</param>
/// <param name="Device">What the device is; null for any other thing.</param>
/// <param name="Medium">[S-23224] What a network runs over; null for any other thing.</param>
public sealed record DeskThingPicture(string Glyph, DriveEntry? Drive = null, DeviceKind? Device = null, AdapterMedium? Medium = null)
{
    /// <summary>What makes it another picture: a drive's medium and state, never its free space, so a walk that only counted bytes builds no icon.</summary>
    public string Key => Drive is { } d ? $"{Glyph}|{d.Root}|{d.Label}|{d.Total}|{d.Kind}|{d.Hotplug}|{d.State}" : $"{Glyph}|{Device}|{Medium}";
}

/// <summary>[S-21765] One wording of a thing's answer.</summary>
/// <param name="Text">What is drawn.</param>
/// <param name="Measure">What its room is measured with: a battery's figure as 100, so the wording never changes while it runs down.</param>
/// <param name="Bolt">The charging bolt stands after it: the wording has no word for it.</param>
/// <param name="Bare">[S-24022] An amount without its word: only an icon's cell too narrow for the word says it, as the picture of a large icon does.</param>
/// <param name="Small">Drawn at the least type size: the shortest wording where it does not fit at the cell's own.</param>
/// <param name="OwnLine">Only for a line of its own, never beside a name ("419 GB free of 931 GB").</param>
public readonly record struct DeskThingWord(string Text, string Measure, bool Bolt = false, bool OwnLine = false, bool Small = false, bool Bare = false)
{
    public DeskThingWord(string text)
        : this(text, text)
    {
    }
}

/// <summary>
/// [S-21762] What a desktop icon draws of its thing: no layout, no control. Every kind of thing answers in this one shape,
/// so another kind is another rule and nothing else.
/// </summary>
/// <param name="Name">What the thing is called now, or was last; empty while none is known.</param>
/// <param name="Words">[S-21765] Its answer ("419 GB free", "80%", "Not plugged in"), the longest wording first; empty while there is none.</param>
/// <param name="Tip">What the tip says of it, a line each.</param>
/// <param name="Alarm">All is not well (a drive almost full, a battery low): the answer is semibold.</param>
/// <param name="Shows">[S-24020] What its tile is a picture of; null: its glyph alone.</param>
/// <param name="Dim">Its words and level are the last that could be read: drawn a text level quieter.</param>
public sealed record DeskThingFace(
    DeskThingState State,
    string Name,
    DeskThingPicture Picture,
    IReadOnlyList<DeskThingWord> Words,
    IReadOnlyList<string> Tip,
    bool Alarm = false,
    DeskTile? Shows = null,
    bool Dim = false)
{
    /// <summary>[S-24020] What its tile is a picture of.</summary>
    public DeskTile Tile => Shows ?? new PlainTile(Picture.Glyph);

    /// <summary>The picture is drawn faded: the thing is away.</summary>
    public bool Faded => State == DeskThingState.Away;

    /// <summary>Its share, 0..1, where it has one (a drive's used space, what a battery has left, a network's signal): a List's row draws it as a bar.</summary>
    public double? Level => Shows switch
    {
        LevelTile level => level.Share,
        StepsTile steps => steps.On / (double)steps.Of,
        _ => null,
    };

    /// <summary>The level's colour by the rule its card uses: the accent, Caution, Critical.</summary>
    public ColourRole LevelRole => Shows is LevelTile level ? level.Role : ColourRole.Accent;

    /// <summary>The answer in its longest wording, or null.</summary>
    public string? Fact => Words.Count > 0 ? Words[0].Text : null;

    /// <summary>Whether <paramref name="other"/> draws the same, so a read that changed nothing redraws nothing.</summary>
    public bool SameAs(DeskThingFace? other)
        => other is not null && State == other.State && Name == other.Name && Picture.Key == other.Picture.Key
            && Words.SequenceEqual(other.Words) && Tip.SequenceEqual(other.Tip, StringComparer.Ordinal)
            && Alarm == other.Alarm && Tile == other.Tile && Dim == other.Dim;
}

/// <summary>
/// [S-21760]..[S-21765] The live things a desktop icon stands for: the face of each kind over the record its feed already
/// gives, what opening one opens and by what it is known. Pure: the feeds are the host's, read at the cadence of the same
/// thing's card.
/// </summary>
public static partial class DeskThings
{
    /// <summary>[S-21763] Windows' Bluetooth and devices page: where a device is opened. Themia connects none.</summary>
    public const string DevicesPage = "ms-settings:bluetooth";

    /// <summary>[S-21763] What opening <paramref name="thing"/> opens, through the launcher as any own icon's target: a drive's root, the page of Windows its kind is on; empty while none is chosen.</summary>
    public static string Target(DeskThing thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return !thing.Chosen ? string.Empty : thing.Kind switch
        {
            DeskThingKind.Drive => thing.Id,
            DeskThingKind.Wifi => WifiPage,
            DeskThingKind.Adapter => NetworkPage,
            _ => DevicesPage,
        };
    }

    /// <summary>
    /// [S-21763] What a notice says when opening <paramref name="thing"/>, called <paramref name="name"/>, found nothing there: that
    /// it did not open and why, as its icon says it. Null for a device: its page of Windows opens whether it is there or not.
    /// </summary>
    public static string? NotOpened(Locale locale, DeskThing thing, string name)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return thing.Kind != DeskThingKind.Drive ? null
            : Strings.Format(locale, Str.Desktop_Thing_NotOpened, ("name", name), ("why", Drive(locale, thing, [], read: true).Tip[0]));
    }

    /// <summary>[S-21763] Whether the drive at <paramref name="root"/> can be ejected now: a removable one that is there ([S-4660]).</summary>
    public static bool CanEject(string root, IReadOnlyList<DriveEntry> drives)
    {
        ArgumentNullException.ThrowIfNull(drives);
        return drives.Any(d => string.Equals(d.Root, root, StringComparison.OrdinalIgnoreCase) && DriveRules.IsRemovable(d));
    }

    /// <summary>[S-21760] The drive <paramref name="drive"/> as a thing.</summary>
    public static DeskThing Of(Locale locale, DriveEntry drive)
    {
        ArgumentNullException.ThrowIfNull(drive);
        return new DeskThing { Kind = DeskThingKind.Drive, Id = drive.Root, Name = DeviceRules.DisplayName(DriveRules.Title(locale, drive)), Volume = LastVolume(drive) };
    }

    /// <summary>[S-21760] A paired Bluetooth device as a thing, as the list has it (<see cref="DeviceRules.Arrange"/>).</summary>
    public static DeskThing Of(BluetoothDeviceEntry device)
        => new() { Kind = DeskThingKind.Bluetooth, Id = device.Id, Name = DeviceRules.DisplayName(device.Name), Device = (DeviceKind)device.Kind };

    /// <summary>
    /// [S-21760] The device whose battery reading <paramref name="id"/> is, as a thing: by its container where the reading names
    /// one (a reading's id lasts only while the device stays connected), else by that id. Null for a reading that is gone.
    /// </summary>
    public static DeskThing? Of(IReadOnlyList<DeviceBatteryReading> readings, string id)
    {
        ArgumentNullException.ThrowIfNull(readings);
        foreach (var reading in readings)
        {
            if (string.Equals(reading.Id, id, StringComparison.OrdinalIgnoreCase))
            {
                return new DeskThing { Kind = DeskThingKind.Battery, Id = BatteryId(reading), Name = DeviceRules.DisplayName(reading.Name), Device = reading.Kind };
            }
        }

        return null;
    }

    private static string BatteryId(DeviceBatteryReading reading)
        => reading.Container is { } container && container != Guid.Empty ? container.ToString("d") : reading.Id;

    /// <summary>What a drive is remembered as: This PC's external drives alike ([S-16650]).</summary>
    private static VolumeKind LastVolume(DriveEntry drive) => DriveRules.Group(drive) == DriveGroup.External ? VolumeKind.Removable : drive.Kind;

    /// <summary>
    /// [S-21761] Remember what <paramref name="face"/> says of <paramref name="thing"/> while it is there: its name and what it
    /// is, for when it is away. True when that is news, to be kept with the icon.
    /// </summary>
    /// <param name="device">What its list says a device is; null for a drive.</param>
    public static bool Remember(DeskThing thing, DeskThingFace face, DeviceKind? device)
    {
        ArgumentNullException.ThrowIfNull(thing);
        ArgumentNullException.ThrowIfNull(face);
        if (face.State != DeskThingState.Here)
        {
            return false;
        }

        var name = DeviceRules.DisplayName(face.Name);
        var volume = face.Picture.Drive is { } drive ? LastVolume(drive) : (VolumeKind?)null;
        if (name == thing.Name && volume == thing.Volume && device == thing.Device && face.Picture.Medium == thing.Medium)
        {
            return false;
        }

        (thing.Name, thing.Volume, thing.Device, thing.Medium) = (name, volume, device, face.Picture.Medium);
        return true;
    }

    /// <summary>
    /// [S-21777] The picture of <paramref name="thing"/> by what is remembered of it, claiming nothing of whether it is there:
    /// for a rolled-up fence whose icons were not drawn yet, so nothing watches the thing.
    /// </summary>
    public static DeskThingPicture Remembered(DeskThing thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        if (thing.Kind is DeskThingKind.Wifi or DeskThingKind.Adapter)
        {
            return NetworkPicture(thing.Kind == DeskThingKind.Wifi ? AdapterMedium.Wireless : thing.Medium ?? AdapterMedium.Other);
        }

        if (thing.Kind != DeskThingKind.Drive)
        {
            return thing.Chosen ? PictureOf(thing, thing.Device) : new(Glyphs.Devices);
        }

        var drive = new DriveEntry(thing.Id, thing.Volume ?? VolumeKind.Fixed, DriveState.Pending);
        return thing.Chosen ? new(DriveRules.Glyph(drive), drive) : new(Glyphs.Disk);
    }

    /// <summary>[S-21764] The kinds of device the user can say a device is, in the order the icon's page offers them.</summary>
    public static IReadOnlyList<DeviceKind> Kinds { get; } =
        [DeviceKind.Audio, DeviceKind.Mouse, DeviceKind.Keyboard, DeviceKind.Pen, DeviceKind.Gamepad, DeviceKind.Phone, DeviceKind.Watch];

    // ---- the faces ---------------------------------------------------------------------------------

    /// <summary>[S-23771] <paramref name="face"/>, a drive's, with what is read and written there now: busy from the least rate a drive's graph shows.</summary>
    public static DeskThingFace Working(DeskThingFace face, DiskRates? rates)
    {
        ArgumentNullException.ThrowIfNull(face);
        return face.State == DeskThingState.Here && rates is { } now && now.Total >= DiskRules.ChartFloor ? face with { Shows = face.Tile with { Busy = true } } : face;
    }

    /// <summary>
    /// [S-21762] A drive's face: its picture and its name as This PC has them, its free space, the used share in its load's
    /// colour ([S-4653]), semibold from 90 %. One without figures says
    /// why as its card and its row do ([S-4653], <see cref="DriveRules.SpaceLine"/>), a share out of reach among them. By its letter: the drive list knows no id of a
    /// volume's own, so another stick that takes the letter is shown under it.
    /// </summary>
    /// <param name="read">Whether a walk is in; before the first nothing is said.</param>
    public static DeskThingFace Drive(Locale locale, DeskThing thing, IReadOnlyList<DriveEntry> drives, bool read)
    {
        ArgumentNullException.ThrowIfNull(thing);
        ArgumentNullException.ThrowIfNull(drives);
        if (!thing.Chosen)
        {
            return new(DeskThingState.Waiting, string.Empty, new DeskThingPicture(Glyphs.Disk), [], []);
        }

        var share = thing.Volume == VolumeKind.Network;
        var last = new DriveEntry(thing.Id, thing.Volume ?? VolumeKind.Fixed, share ? DriveState.Disconnected : DriveState.Missing);
        var name = thing.Name.Length > 0 ? thing.Name : last.Letter;
        if (drives.FirstOrDefault(d => string.Equals(d.Root, thing.Id, StringComparison.OrdinalIgnoreCase)) is not { } drive)
        {
            var picture = new DeskThingPicture(DriveRules.Glyph(last), last);
            return !read ? new(DeskThingState.Reading, name, picture, [], [])
                : share ? Unreachable(locale, name, picture, last)
                : Away(locale, name, picture, DriveRules.SpaceLine(locale, last));
        }

        var shown = new DeskThingPicture(DriveRules.Glyph(drive), drive);
        if (drive.UsedFraction is { } used)
        {
            var free = Formatting.Bytes(locale, drive.Free);
            var full = DriveRules.Pressure(drive) == MeterPressure.Critical;
            var percent = Formatting.Percent(locale, used);
            IReadOnlyList<DeskThingWord> words = drive.Free == 0 ? [new(Strings.Get(locale, Str.Desktop_Thing_Full))]
                : full ? [new(Say(locale, Str.Desktop_Thing_OnlyFree, "free", free)), new(Say(locale, Str.Desktop_Thing_Free, "free", free)), new(free) { Bare = true }]
                : [new(DriveRules.SpaceLine(locale, drive)) { OwnLine = true }, new(Say(locale, Str.Desktop_Thing_Free, "free", free)), new(free) { Bare = true }];
            return new(DeskThingState.Here, DriveRules.Title(locale, drive), shown, words,
                [
                    Strings.Format(locale, Str.Desktop_Thing_Tip_Free, ("free", free), ("total", Formatting.Bytes(locale, drive.Total))),
                    Say(locale, full ? Str.Desktop_Thing_Tip_UsedFull : Str.Desktop_Thing_Tip_Used, "percent", percent),
                ],
                Alarm: full,
                Shows: new LevelTile(shown.Glyph, used, DriveRules.Role(drive)) { Number = TileNumber.Of(free), Mark = DriveRules.IsRemovable(drive) ? Glyphs.Eject : null });
        }

        // An empty reader and a share out of reach have no label to read: the last name stands.
        name = thing.Name.Length > 0 ? thing.Name : DriveRules.Title(locale, drive);
        return drive.State switch
        {
            DriveState.Pending or DriveState.NoMedia => Says(DeskThingState.Reading, name, shown, DriveRules.SpaceLine(locale, drive)),
            DriveState.Disconnected => Unreachable(locale, name, shown, drive),
            DriveState.Missing => Away(locale, name, shown, DriveRules.SpaceLine(locale, drive)),
            _ => new(DeskThingState.Reading, name, shown, [], []),
        };
    }

    /// <summary>[S-21760] The entry <paramref name="thing"/> is in a pass, folded and named as the Bluetooth list has it, or null.</summary>
    private static BluetoothDeviceEntry? Find(DeskThing thing, BluetoothSnapshot pass)
    {
        var arranged = DeviceRules.Arrange(pass.Devices, connectedOnly: false, string.Empty);
        bool Is(BluetoothDeviceEntry device) => string.Equals(device.Id, thing.Id, StringComparison.OrdinalIgnoreCase);
        var at = arranged.FindIndex(Is);
        if (at < 0 && pass.Devices.FirstOrDefault(Is) is { Id: not null } folded)
        {
            // Its other radio's entry led the fold this time.
            var called = DeviceRules.DisplayName(folded.Name);
            at = arranged.FindIndex(d => string.Equals(d.Name, called, StringComparison.OrdinalIgnoreCase));
        }

        return at < 0 ? null : arranged[at];
    }

    /// <summary>[S-21761] What the Bluetooth list says <paramref name="thing"/> is now, else what it last was.</summary>
    public static DeviceKind? KindOf(DeskThing thing, BluetoothSnapshot pass)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return Find(thing, pass) is { } device ? (DeviceKind)device.Kind : thing.Device;
    }

    /// <summary>[S-21761] What the battery list says <paramref name="thing"/> is now, else what it last was.</summary>
    public static DeviceKind? KindOf(DeskThing thing, DeviceBatterySnapshot read)
    {
        ArgumentNullException.ThrowIfNull(thing);
        ArgumentNullException.ThrowIfNull(read);
        return Mine(thing, read).Select(r => (DeviceKind?)r.Kind).FirstOrDefault(k => k != DeviceKind.Unknown) ?? thing.Device;
    }

    /// <summary>
    /// [S-21762] A paired Bluetooth device's face: the picture of what the list says it is, its battery with what is left
    /// (low by the tray's rule, [S-3254]), "Connected" for one that reports none; "Not connected" while it is away or paired
    /// no more, "Bluetooth off" while the radio is.
    /// </summary>
    public static DeskThingFace Bluetooth(Locale locale, DeskThing thing, BluetoothSnapshot pass)
    {
        ArgumentNullException.ThrowIfNull(thing);
        if (!thing.Chosen)
        {
            return Waits();
        }

        switch (pass.Status)
        {
            case BluetoothStatus.Loading:
                return new(DeskThingState.Reading, thing.Name, PictureOf(thing, thing.Device), [], []);
            case BluetoothStatus.Failed or BluetoothStatus.PermissionDenied:
                return Unread(thing, PictureOf(thing, thing.Device), Strings.Get(locale, pass.Status == BluetoothStatus.Failed ? Str.Desktop_Thing_Tip_Unread : Str.Message_NotAllowed));
            case BluetoothStatus.RadioOff or BluetoothStatus.NoRadio:
                return Away(locale, Known(locale, thing), PictureOf(thing, thing.Device), Strings.Get(locale, Str.Desktop_Thing_BluetoothOff));
        }

        if (Find(thing, pass) is not { } device)
        {
            return Away(locale, Known(locale, thing), PictureOf(thing, thing.Device), Strings.Get(locale, Str.Details_Disk_NotConnected));
        }

        var name = device.Name.Length > 0 ? device.Name : Known(locale, thing);
        var picture = PictureOf(thing, (DeviceKind)device.Kind);
        return device.Connected ? Connected(locale, name, picture, device.BatteryPercent is >= 0 and <= 100 ? device.BatteryPercent : null, charging: false)
            : Away(locale, name, picture, Strings.Get(locale, Str.Details_Disk_NotConnected));
    }

    /// <summary>The readings of <paramref name="thing"/>, the most trusted source's first, as Device batteries has them.</summary>
    private static List<DeviceBatteryReading> Mine(DeskThing thing, DeviceBatterySnapshot read)
        => [.. read.Readings
            .Where(r => r.Percent is >= 0 and <= 100
                && (string.Equals(BatteryId(r), thing.Id, StringComparison.OrdinalIgnoreCase) || string.Equals(r.Id, thing.Id, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(r => r.Source).ThenBy(r => r.Id, StringComparer.Ordinal)];

    /// <summary>
    /// [S-21762] The face of a device whose battery Windows reports (a controller, a mouse on its own receiver): what is left,
    /// and whether it charges; one with no reading any more is not connected.
    /// </summary>
    public static DeskThingFace Battery(Locale locale, DeskThing thing, DeviceBatterySnapshot read)
    {
        ArgumentNullException.ThrowIfNull(thing);
        ArgumentNullException.ThrowIfNull(read);
        if (!thing.Chosen)
        {
            return Waits();
        }

        var picture = PictureOf(thing, KindOf(thing, read));
        if (read.Status != DeviceBatteryStatus.Ok)
        {
            return read.Status == DeviceBatteryStatus.Failed ? Unread(thing, picture, Strings.Get(locale, Str.Desktop_Thing_Tip_Unread))
                : new(DeskThingState.Reading, thing.Name, picture, [], []);
        }

        var mine = Mine(thing, read);
        if (mine.Count == 0)
        {
            return Away(locale, Known(locale, thing), picture, Strings.Get(locale, Str.Details_Disk_NotConnected));
        }

        var name = mine.Select(r => DeviceRules.DisplayName(r.Name)).FirstOrDefault(n => n.Length > 0) ?? Known(locale, thing);
        return Connected(locale, name, picture, mine[0].Percent, mine.Any(r => r.Charging == true));
    }

    private static DeskThingFace Connected(Locale locale, string name, DeskThingPicture picture, int? battery, bool charging)
    {
        var connected = Strings.Get(locale, Str.Desktop_Thing_Connected);
        var state = Say(locale, Str.Desktop_Thing_Tip_State, "state", connected);
        if (battery is not { } percent)
        {
            // "Connected" is no news: where the word does not fit, the line stays empty.
            return new(DeskThingState.Here, name, picture, [new(connected), new(string.Empty)], [state]);
        }

        var (figure, whole) = (LocaleFormat.Percent(locale, percent), LocaleFormat.Percent(locale, 100));
        DeskThingWord Word(Str key) => new(Say(locale, key, "percent", figure), Say(locale, key, "percent", whole));
        var low = DeviceRules.IsLowBattery(percent);
        IReadOnlyList<DeskThingWord> words = charging ? [Word(Str.Desktop_Thing_Charging), new(figure, whole, Bolt: true)]
            : low ? [Word(Str.Desktop_Thing_BatteryLow), Word(Str.Desktop_Thing_Low), new(figure, whole)]
            : [Word(Str.Desktop_Thing_Battery), new(figure, whole)];
        var tip = Say(locale, charging ? Str.Desktop_Thing_Tip_BatteryCharging : low ? Str.Desktop_Thing_Tip_BatteryLow : Str.Desktop_Thing_Tip_Battery, "percent", figure);
        return new(DeskThingState.Here, name, picture, words, [tip, state],
            Alarm: low && !charging,
            Shows: new LevelTile(picture.Glyph, percent / 100.0, DeviceItems.BatteryRole(percent, DeviceRules.LowBattery)) { Number = TileNumber.Of(figure, whole), Mark = charging ? Glyphs.ChargingBolt : null });
    }

    /// <summary>A device whose read failed: nothing of it but why, for the tip.</summary>
    private static DeskThingFace Unread(DeskThing thing, DeskThingPicture picture, string why) => new(DeskThingState.Unread, thing.Name, picture, [], [why]);

    /// <summary>
    /// [S-21762] The face to draw after <paramref name="last"/>, the same thing's: a read that failed keeps the last figure and
    /// level, dimmed, its tip says why; one that has not answered again leaves them as they are. With none before, nothing is said.
    /// </summary>
    public static DeskThingFace Kept(DeskThingFace now, DeskThingFace? last)
    {
        ArgumentNullException.ThrowIfNull(now);
        if (last is not { State: DeskThingState.Here } || now.Words.Count > 0)
        {
            return now;
        }

        return now.State switch
        {
            DeskThingState.Unread => last with { Dim = true, Picture = now.Picture, Tip = last.Dim ? last.Tip : [.. last.Tip, .. now.Tip] },
            DeskThingState.Reading when now.Picture.Drive is null => last with { Picture = now.Picture },
            _ => now,
        };
    }

    /// <summary>A thing that is away: why, then "Away".</summary>
    private static DeskThingFace Away(Locale locale, string name, DeskThingPicture picture, string why)
        => new(DeskThingState.Away, name, picture, [new(why), new(Strings.Get(locale, Str.Desktop_Thing_Away))], [why]);

    /// <summary>[S-23773] A share out of reach: faded as anything that is away, its short word another.</summary>
    private static DeskThingFace Unreachable(Locale locale, string name, DeskThingPicture picture, DriveEntry drive)
    {
        var why = DriveRules.SpaceLine(locale, drive);
        return new(DeskThingState.Away, name, picture, [new(why), new(Strings.Get(locale, Str.Desktop_Thing_Offline))], [why]);
    }

    private static DeskThingFace Says(DeskThingState state, string name, DeskThingPicture picture, string word) => new(state, name, picture, [new(word)], [word]);

    private static string Say(Locale locale, Str key, string name, string value) => Strings.Format(locale, key, (name, value));

    private static DeskThingFace Waits() => new(DeskThingState.Waiting, string.Empty, new DeskThingPicture(Glyphs.Devices), [], []);

    private static string Known(Locale locale, DeskThing thing) => thing.Name.Length > 0 ? thing.Name : Strings.Get(locale, Str.Desktop_Thing_UnknownDevice);

    /// <summary>[S-21764] The picture the user chose, else that of what the device is.</summary>
    private static DeskThingPicture PictureOf(DeskThing thing, DeviceKind? kind)
    {
        var shown = thing.Picture ?? kind ?? DeviceKind.Unknown;
        return new(DeviceItems.Glyph(shown), Device: shown);
    }

    // ---- the words that fit ------------------------------------------------------------------------

    /// <summary>
    /// Makers a device's name may lose from its front where it does not fit ([S-21765]). Xbox is none: "Wireless C…" says less
    /// than "Xbox Wirel…".
    /// </summary>
    private static readonly string[] Makers = ["Surface", "Microsoft", "Logitech", "Sony", "Bose", "Apple", "Samsung", "Google", "Jabra", "Razer", "Corsair", "SteelSeries", "Sennheiser", "Lenovo", "Dell", "HP", "JBL", "Beats"];

    /// <summary>
    /// [S-21765] The wordings of a thing's own name, the longest first; the last is cut where even it does not fit. A drive
    /// loses its brackets, then its letter leads, so the letter is never what is cut; one with brackets of its own (a share's host) loses
    /// those, then all but its letter; a device loses its maker's name.
    /// </summary>
    public static IReadOnlyList<string> Names(DeskThing thing, string name)
    {
        ArgumentNullException.ThrowIfNull(thing);
        ArgumentNullException.ThrowIfNull(name);
        if (thing.Kind == DeskThingKind.Drive)
        {
            var letter = thing.Chosen ? DiskRules.Instance(thing.Id) : string.Empty;
            var brackets = $" ({letter})";
            var at = letter.Length > 0 ? name.LastIndexOf(brackets, StringComparison.OrdinalIgnoreCase) : -1;
            var plain = at > 0 ? name.Remove(at, brackets.Length) : string.Empty;
            if (plain.Length == 0)
            {
                return [name];
            }

            // A share's host stands in brackets of its own: without them, never cut inside them.
            var bracket = plain.IndexOf('(', StringComparison.Ordinal);
            return bracket < 0 ? [name, $"{plain} {letter}", $"{letter} {plain}"]
                : bracket > 0 ? [name, plain[..bracket].TrimEnd() + brackets, letter] : [name, letter];
        }

        if (thing.Kind is DeskThingKind.Wifi or DeskThingKind.Adapter)
        {
            // A network's name is the user's or the router's: no part of it is a maker's.
            return [name];
        }

        var maker = Array.Find(Makers, m => name.Length > m.Length + 1 && name.StartsWith(m + " ", StringComparison.OrdinalIgnoreCase));
        return maker is null ? [name] : [name, name[(maker.Length + 1)..]];
    }

    /// <summary>
    /// [S-21765] The answer's longest wording that fits <paramref name="room"/> whole, else its shortest at the least type size,
    /// else none: nothing is cut.
    /// </summary>
    public static DeskThingWord? Answer(IReadOnlyList<DeskThingWord> forms, double room, Func<DeskThingWord, double> measure)
    {
        ArgumentNullException.ThrowIfNull(forms);
        ArgumentNullException.ThrowIfNull(measure);
        foreach (var form in forms)
        {
            if (measure(form) <= room)
            {
                return form;
            }
        }

        return forms.Count > 0 && forms[^1] with { Small = true } is var small && measure(small) <= room ? small : null;
    }

    /// <summary>[S-21765] The longest wording that fits <paramref name="room"/> whole, as <paramref name="measure"/> has it; the last where none does.</summary>
    public static T Fit<T>(IReadOnlyList<T> forms, double room, Func<T, double> measure)
    {
        ArgumentNullException.ThrowIfNull(forms);
        ArgumentNullException.ThrowIfNull(measure);
        for (var i = 0; i < forms.Count - 1; i++)
        {
            if (measure(forms[i]) <= room)
            {
                return forms[i];
            }
        }

        return forms[^1];
    }
}
