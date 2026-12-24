using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;

namespace Themia.Widget.Drives;

/// <summary>
/// [S-16650] [S-17423] What a drive list shows, as data (owner, 2026-11-23: "for all of those there should also be the list
/// version of it that basically shows the list of them"; 2026-12-08: "One widget per thing; you pick WHAT it shows"): its
/// config's choice (<see cref="Shows"/>), its preset's key (the removed kind's id), the kinds of drive it lists, its words
/// and glyph, its place on the add page, why it shows none, and the removed kinds a placed one of becomes it.
/// </summary>
public sealed record DriveListKind(
    DrivesShows Shows,
    string Id,
    IReadOnlyList<DriveGroup> Groups,
    LocalText Label,
    LocalText Description,
    string Glyph,
    IReadOnlyList<string> Keywords,
    int Rank,
    Func<Locale, ItemListState> Nothing,
    IReadOnlyList<MergeFrom> Merges);

/// <summary>[S-16650] [S-17423] What a drive list shows: the PC's drives, the USB sticks, the network drives.</summary>
public static class DriveListKinds
{
    public static DriveListKind Drives { get; } = new(
        DrivesShows.Local, "drives", [DriveGroup.Local], DrivesStr.Drives_List_Label.Local(), DrivesStr.Drives_List_Desc.Local(), Glyphs.Disk,
        ["drives", "disks", "storage", "free space", "ssd", "hdd", "disc"], 1,
        locale => Empty(Glyphs.Disk, DrivesStr.Drives_List_None.Text(locale), DrivesStr.Drives_List_Short.Text(locale)), []);

    /// <summary>[S-16656] [S-17424] A placed Removable drives widget becomes this list in place (owner, 2026-11-23).</summary>
    public static DriveListKind UsbSticks { get; } = new(
        DrivesShows.UsbSticks, "usbSticks", [DriveGroup.External], DrivesStr.Drives_Sticks_Label.Local(), DrivesStr.Drives_Sticks_Desc.Local(), Glyphs.Usb,
        ["usb", "usb sticks", "flash drive", "sd card", "memory card", "external disk", "eject", "safely remove"], 3,
        locale => Empty(Glyphs.Usb, DrivesStr.Drives_Nothing.Text(locale), Strings.Get(locale, Str.Message_Nothing)), [new MergeFrom("removableDrives") { Fold = MergeFold.Alone, Sets = ("shows", "usbSticks") }]);

    public static DriveListKind NetworkDrives { get; } = new(
        DrivesShows.NetworkDrives, "networkDrives", [DriveGroup.Network], DrivesStr.Drives_Shares_Label.Local(), DrivesStr.Drives_Shares_Desc.Local(), Glyphs.NetworkDrive,
        ["network drives", "mapped drives", "nas", "shares", "server"], 5,
        locale => Empty(Glyphs.NetworkDrive, DrivesStr.Drives_Shares_None.Text(locale), DrivesStr.Drives_List_Short.Text(locale)), []);

    /// <summary>[S-16657] WR-46: nothing to show, the message base's quiet state; <paramref name="less"/> in a card too small for the sentence ([S-22523]).</summary>
    private static ItemListState Empty(string glyph, string sentence, string less) => new(StatusKind.Empty, glyph, sentence) { Shorter = [less] };

    /// <summary>Every choice, in the add page's order.</summary>
    public static IReadOnlyList<DriveListKind> All { get; } = [Drives, UsbSticks, NetworkDrives];

    /// <summary>What <paramref name="shows"/> is; one this build does not know is the PC's drives.</summary>
    public static DriveListKind Of(DrivesShows shows) => All.FirstOrDefault(k => k.Shows == shows) ?? Drives;

    /// <summary>[S-17423] Each choice as a widget of its own: its preset (the add page, search, the gallery, groups).</summary>
    public static IReadOnlyList<WidgetPreset> Presets { get; } = [.. All.Select(k => new WidgetPreset
    {
        Key = k.Id,
        Label = k.Label,
        Description = k.Description,
        Glyph = k.Glyph,
        Keywords = k.Keywords,
        Add = new AddPlacement(AddFolderId.Devices, 2, k.Rank),
        Apply = config => ((DrivesConfig)config).Shows = k.Shows,
        Holds = config => config is DrivesConfig { Shows: var shows } && shows == k.Shows,
    })];

    /// <summary>
    /// [S-17424] The removed kinds (<c>usbSticks</c>, <c>networkDrives</c>): a placed one becomes the list showing them, alone;
    /// with the merges each choice carried before (a Removable drives widget, the USB sticks list, [S-16656]).
    /// </summary>
    public static IReadOnlyList<MergeFrom> Merges { get; } =
        [.. All.Where(k => k.Shows != DrivesShows.Local).Select(k => new MergeFrom(k.Id) { Fold = MergeFold.Alone, Sets = ("shows", k.Id) }), .. All.SelectMany(k => k.Merges)];
}

/// <summary>[S-16650]..[S-16652] Which drives a drive list shows, in what order. Pure.</summary>
public static class DrivesRules
{
    /// <summary>[S-16650] The drives of the list's kinds in a walk, by letter (an empty reader left out), hidden ones too.</summary>
    public static IReadOnlyList<DriveEntry> OfKind(IEnumerable<DriveEntry> drives, DriveListKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var walk = (drives ?? []).ToList();
        return [.. kind.Groups.SelectMany(g => DriveRules.OfGroup(walk, g)).OrderBy(d => d.Root, StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>[S-16650] [S-16651] [S-16652] [S-22162] The drives the list shows: of its kind, not hidden, the user's order first, then the ones filling up.</summary>
    public static IReadOnlyList<DriveEntry> Arrange(IEnumerable<DriveEntry> drives, DriveListKind kind, IItemChoice config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return ItemOrder.Arrange(DriveRows.FullestFirst(OfKind(drives, kind)), d => d.Root, config.Hidden, config.Order);
    }
}
