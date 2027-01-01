using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Widget.Drive;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Readings;

[assembly: ThemiaWidget("drive", typeof(DriveModule))]

namespace Themia.Widget.Drive;

/// <summary>
/// [S-16646] [S-17420] What one drive's widget shows, as data (owner, 2026-11-23: "there should be individual widgets for the
/// drive, bluetooth device, usb stick, network drive ... they should still try to share the same structure in the backen";
/// 2026-12-08: "One widget per thing; you pick WHAT it shows"): its config's choice (<see cref="Shows"/>, its preset's key
/// and the removed kind's id), the kind of drive it picks from (<see cref="Group"/>; null: any drive, the system drive by
/// default), its words and glyph, its place on the add page and why it shows no drive (none of its kind there).
/// </summary>
public sealed record OneDriveKind(
    DriveShows Shows,
    string Id,
    DriveGroup? Group,
    LocalText Label,
    LocalText Description,
    string Glyph,
    IReadOnlyList<string> Keywords,
    int Rank,
    Func<Locale, string> Nothing);

/// <summary>[S-16646] [S-17420] What a drive widget shows: the Drive (any drive), the USB stick, the network drive.</summary>
public static class OneDriveKinds
{
    public static OneDriveKind Drive { get; } = new(
        DriveShows.Any, "drive", null, DriveStr.Drives_Drive_Label.Local(), DriveStr.Drives_Drive_Desc.Local(), Glyphs.Disk,
        ["disk", "storage", "free space", "capacity", "ssd", "hdd", "network drive", "mapped drive", "nas", "share"], 0,
        locale => Strings.Get(locale, Str.Details_Disk_NotConnected));

    public static OneDriveKind UsbStick { get; } = new(
        DriveShows.UsbStick, "usbStick", DriveGroup.External, DriveStr.Drives_UsbStick_Label.Local(), DriveStr.Drives_UsbStick_Desc.Local(), Glyphs.Usb,
        ["usb", "usb stick", "flash drive", "sd card", "memory card", "external disk", "eject"], 2,
        locale => DriveStr.Drives_NothingPlugged.Text(locale));

    public static OneDriveKind NetworkDrive { get; } = new(
        DriveShows.NetworkDrive, "networkDrive", DriveGroup.Network, DriveStr.Drives_NetworkDrive_Label.Local(), DriveStr.Drives_NetworkDrive_Desc.Local(), Glyphs.NetworkDrive,
        ["network drive", "mapped drive", "nas", "share", "server"], 4,
        locale => DriveStr.Drives_NoShare.Text(locale));

    /// <summary>Every choice, in the add page's order.</summary>
    public static IReadOnlyList<OneDriveKind> All { get; } = [Drive, UsbStick, NetworkDrive];

    /// <summary>What <paramref name="shows"/> is; one this build does not know is any drive.</summary>
    public static OneDriveKind Of(DriveShows shows) => All.FirstOrDefault(k => k.Shows == shows) ?? Drive;

    /// <summary>[S-17421] Each choice as a widget of its own: its preset (the add page, search, the gallery, groups).</summary>
    public static IReadOnlyList<WidgetPreset> Presets { get; } = [.. All.Select(k => new WidgetPreset
    {
        Key = k.Id,
        Label = k.Label,
        Description = k.Description,
        Glyph = k.Glyph,
        Keywords = k.Keywords,
        Add = new AddPlacement(AddFolderId.Devices, 2, k.Rank),
        Apply = config => ((DriveConfig)config).Shows = k.Shows,
        Holds = config => config is DriveConfig { Shows: var shows } && shows == k.Shows,
    })];

    /// <summary>[S-17422] The removed kinds (<c>usbStick</c>, <c>networkDrive</c>): a placed one becomes the drive showing it, alone.</summary>
    public static IReadOnlyList<MergeFrom> Merges { get; } =
        [.. All.Where(k => k.Group is not null).Select(k => new MergeFrom(k.Id) { Fold = MergeFold.Alone, Sets = ("shows", k.Id) })];
}

/// <summary>
/// [S-4670] [S-16646] [S-17420] One drive's card, whatever it shows (any drive, a USB stick, a network drive: its config's
/// <see cref="DriveConfig.Shows"/>): what is free on it, on the meters' card ([S-21454]). Offered as a widget per choice ([S-17421]). SPEC.md beside this file.
/// </summary>
public sealed class DriveModule : IWidgetModule
{
    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("drive"),
        ConfigType = typeof(DriveConfig),
        CreateDefault = () => new DriveConfig(),
        Json = DriveJsonContext.Default,
        Keywords = OneDriveKinds.Drive.Keywords,
        Label = OneDriveKinds.Drive.Label,
        Description = OneDriveKinds.Drive.Description,
        Glyph = OneDriveKinds.Drive.Glyph,
        // [S-24630] A drive's bars are its share in strips, no history: one slim bar as the Bar is.
        Sizing = config => HeadLayout.Over(MeterLayout.NaturalIn(((DriveConfig)config).Style is MeterStyle.Bars ? MeterStyle.Bar : ((DriveConfig)config).Style), ((DriveConfig)config).Head),
        Traits = WidgetTraits.HasItems,
        Colours = static c => CommonSlots.Meter(c, CommonSlots.Filling),
        Links = LinkUse.Of([LinkTopicId.HoveredDrive], []),
        Add = new(AddFolderId.Devices, 2, OneDriveKinds.Drive.Rank),
        Presets = OneDriveKinds.Presets,
        Merges = OneDriveKinds.Merges,
    };

    /// <summary>[S-2032] A click on the card opens the drive's root in File Explorer: its own drive, else the system drive.</summary>
    internal static CardOpen? Opens(string drive, string? systemRoot)
        => CardOpen.Place(DiskRules.Root(drive) ?? DiskRules.Root(systemRoot));

    /// <summary>[S-3719] Every option is on the selection's page: the widget has no settings page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
        => DriveMenu.Lines(menu, (DriveConfig)config, DriveList.Now());

    public FrameworkElement CreateView(IWidgetHost host) => new DriveView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(DriveConfig))]
internal sealed partial class DriveJsonContext : JsonSerializerContext;
