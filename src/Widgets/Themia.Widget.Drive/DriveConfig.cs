using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk;
using Themia.Widget.Drive;

namespace Themia.Core.Model;


/// <summary>[S-17420] What a drive widget shows: any drive (the system drive by default), a USB stick, a network drive.</summary>
[JsonConverter(typeof(StyleJsonConverter<DriveShows>))]
public enum DriveShows
{
    /// <summary>[S-4670] Any drive: the one named, else the system drive.</summary>
    Any = 0,

    /// <summary>[S-16646] A USB stick or external disk: the one named, else the first plugged in.</summary>
    UsbStick = 1,

    /// <summary>[S-16646] A mapped network drive: the one named, else the first there.</summary>
    NetworkDrive = 2,
}

/// <summary>
/// [S-4670] [S-16646] [S-17420] One drive's widget, whatever it shows (any drive, a USB stick, a network drive): what it
/// shows and which drive. One look, the device item ([S-16645]; the ring retired 2026-12-09, [S-6274]): no Style choice.
/// </summary>
public sealed class DriveConfig : WidgetConfig, IDriveChoice, Themia.Sdk.Items.IItemParts
{
    /// <summary>[S-17420] What it shows (its preset): any drive, a USB stick, a network drive.</summary>
    public DriveShows Shows { get; set; } = DriveShows.Any;

    /// <summary>The drive's root (<c>C:\</c>); empty for the kind's default (the system drive, the first stick or share there).</summary>
    public string Drive { get; set; } = string.Empty;

    /// <summary>[S-16672] The parts its face leaves out.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<Themia.Sdk.Items.ItemPart> HiddenParts { get; set; } = [];

    /// <summary>[S-16950] The parts' order (a face has no columns).</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<Themia.Sdk.Items.ItemPart> PartOrder { get; set; } = [];

    /// <summary>Anything that is not a drive letter (a folder, a typo) is the kind's default again, loudly.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>();
        if (!Enum.IsDefined(Shows))
        {
            notes.Add($"{Kind} widget showed an unknown kind of drive; showing any drive");
            Shows = DriveShows.Any;
        }

        notes.AddRange(Themia.Sdk.Parts.PartRules.Repair<Themia.Sdk.Items.ItemPart, Themia.Sdk.Items.ItemParts>(this, Kind.Value));
        PartOrder = Themia.Sdk.Items.ItemOrder.Repaired(PartOrder, Kind.Value, notes);
        if (string.IsNullOrEmpty(Drive))
        {
            return notes;
        }

        if (DiskRules.Root(Drive) is not { } root)
        {
            notes.Add($"{Kind} widget named '{Drive}', which is not a drive; showing its default");
            Drive = string.Empty;
            return notes;
        }

        Drive = root;
        return notes;
    }

    public override WidgetConfig Clone() => new DriveConfig
    {
        Shows = Shows,
        Drive = Drive,
        HiddenParts = [.. HiddenParts],
        PartOrder = [.. PartOrder],
    };
}
