using System.Text.Json;
using Themia.App.Shell.Config;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Drive.Tests;

/// <summary>
/// [S-17420]..[S-17422] The drive widget: one kind whose config says what it shows (any drive, a USB stick, a network
/// drive), offered as a widget per choice (its presets), and each placed USB stick or network drive widget folded into it.
/// </summary>
public sealed class DriveShowsTests
{
    private static readonly WidgetId Kind = new("drive");

    [Fact]
    public void S17420_what_it_shows_is_written_by_its_camel_case_name_reads_back_and_is_kept_by_clone()
    {
        foreach (var (shows, key) in new[] { (DriveShows.Any, "any"), (DriveShows.UsbStick, "usbStick"), (DriveShows.NetworkDrive, "networkDrive") })
        {
            var config = new DriveConfig { Shows = shows, Drive = "E:\\", Style = DriveStyle.Ring };
            var json = JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig);
            Assert.Equal(key, (string)System.Text.Json.Nodes.JsonNode.Parse(json)!["shows"]!);
            var back = Assert.IsType<DriveConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
            Assert.Equal((shows, "E:\\", DriveStyle.Ring, Kind), (back.Shows, back.Drive, back.Style, back.Kind));
            var copy = (DriveConfig)config.Clone();
            Assert.Equal((shows, "E:\\", DriveStyle.Ring), (copy.Shows, copy.Drive, copy.Style));
        }
    }

    [Fact]
    public void S17420_a_choice_this_build_does_not_know_is_repaired_to_any_drive_and_said()
    {
        var config = Assert.IsType<DriveConfig>(JsonSerializer.Deserialize("""{"kind":"drive","shows":"floppy"}""", StateJson.WidgetConfig));

        Assert.Single(config.Repair());
        Assert.Equal(DriveShows.Any, config.Shows);
        Assert.Empty(config.Repair());
    }

    [Fact]
    public void S17420_its_shows_line_offers_every_choice_and_a_pick_sets_it_and_starts_on_its_default_drive()
    {
        var saves = 0;
        var config = new DriveConfig { Drive = "C:\\" };
        var menu = new WidgetMenuLines(() => saves++);
        DriveMenu.Lines(menu, config, [new("C:\\", VolumeKind.Fixed, DriveState.Ready, "System")]);

        var line = Assert.IsType<SettingsChoice>(menu.Lines.First(l => !l.IsSeparator));
        Assert.Equal(DriveStr.Drives_Shows.Text(), line.Text);
        Assert.Equal(OneDriveKinds.All.Select(k => k.Label.Text()), line.Options.Select(o => o.Text));

        line.Options.Single(o => o.Text == OneDriveKinds.UsbStick.Label.Text()).Pick();
        Assert.Equal((DriveShows.UsbStick, string.Empty, 1), (config.Shows, config.Drive, saves));
    }

    [Fact]
    public void S17421_each_choice_is_a_preset_named_and_drawn_as_its_old_kind_in_its_old_place()
    {
        var picks = ModuleCatalog.Of(Kind).Picks;
        Assert.Equal(["drive", "usbStick", "networkDrive"], picks.Select(p => p.Preset));
        foreach (var (pick, kind) in picks.Zip(OneDriveKinds.All))
        {
            Assert.Equal((kind.Label.Text(), kind.Glyph), (pick.Name, pick.Glyph));
            Assert.Equal((AddFolderId.Devices, 2, kind.Rank), (pick.Add.Shelf, pick.Add.Group, pick.Add.Rank));
            Assert.Equal(kind.Shows, ((DriveConfig)pick.CreateConfig()).Shows);
            Assert.Equal(pick, WidgetPick.Of(pick.CreateConfig()));
        }
    }

    [Fact]
    public void S17422_a_state_with_a_usb_stick_and_a_network_drive_widget_loads_them_as_drives_showing_them()
    {
        var json = """
            { "schemaVersion": 1, "activeViewId": "v1", "monitorViews": {}, "views": [ { "id": "v1", "name": "Home", "widgets": [
              { "id": "u", "x": 0.1, "y": 0.2, "w": 0.1, "h": 0.05, "config": { "kind": "usbStick", "drive": "E:\\", "style": "ring" } },
              { "id": "n", "x": 0.3, "y": 0.2, "w": 0.1, "h": 0.05, "config": { "kind": "networkDrive", "hiddenParts": ["subtitle"] } } ] } ] }
            """;
        var result = StateDocument.Parse(json);

        var widgets = result.State!.Views[0].Widgets;
        Assert.Equal(2, widgets.Count);
        var stick = Assert.IsType<DriveConfig>(widgets[0].Config);
        Assert.Equal(("u", Kind, DriveShows.UsbStick, "E:\\", DriveStyle.Ring), (widgets[0].Id, widgets[0].Kind, stick.Shows, stick.Drive, stick.Style));
        var share = Assert.IsType<DriveConfig>(widgets[1].Config);
        Assert.Equal(("n", Kind, DriveShows.NetworkDrive, DriveStyle.Bar), (widgets[1].Id, widgets[1].Kind, share.Shows, share.Style));
        Assert.Equal([Themia.Sdk.Items.ItemPart.Subtitle], share.HiddenParts);
        Assert.Contains(result.Repairs, r => r.Contains("usbStick 'u'", StringComparison.Ordinal));
        Assert.Contains(result.Repairs, r => r.Contains("networkDrive 'n'", StringComparison.Ordinal));
    }
}
