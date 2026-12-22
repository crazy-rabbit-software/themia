using System.Text.Json;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Drives.Tests;

/// <summary>
/// [S-17423] [S-17424] The drive list: one kind whose config says what it lists (the PC's drives, the USB sticks, the network
/// drives), offered as a widget per choice, and each placed USB sticks or network drives list folded into it.
/// </summary>
public sealed class DrivesShowsTests
{
    private static readonly WidgetId Kind = new("drives");

    [Fact]
    public void S17423_what_it_lists_is_written_by_its_camel_case_name_reads_back_and_is_kept_by_clone()
    {
        foreach (var (shows, key) in new[] { (DrivesShows.Local, "local"), (DrivesShows.UsbSticks, "usbSticks"), (DrivesShows.NetworkDrives, "networkDrives") })
        {
            var config = new DrivesConfig { Shows = shows, Density = ItemDensity.Compact };
            var json = JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig);
            Assert.Equal(key, (string)System.Text.Json.Nodes.JsonNode.Parse(json)!["shows"]!);
            var back = Assert.IsType<DrivesConfig>(JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
            Assert.Equal((shows, ItemDensity.Compact, Kind), (back.Shows, back.Density, back.Kind));
            Assert.Equal(shows, ((DrivesConfig)config.Clone()).Shows);
        }
    }

    [Fact]
    public void S17423_a_choice_this_build_does_not_know_is_repaired_to_the_pcs_drives_and_said()
    {
        var config = Assert.IsType<DrivesConfig>(JsonSerializer.Deserialize("""{"kind":"drives","shows":"tapes"}""", StateJson.WidgetConfig));

        Assert.Single(config.Repair());
        Assert.Equal(DrivesShows.Local, config.Shows);
        Assert.Empty(config.Repair());
    }

    [Fact]
    public void S17423_its_shows_line_comes_first_and_a_pick_sets_it_with_nothing_hidden()
    {
        var saves = 0;
        var config = new DrivesConfig { Hidden = ["C:\\"], Order = ["D:\\"] };
        var menu = new WidgetMenuLines(() => saves++);
        DrivesModule.Lines(menu, config, [new("C:\\", VolumeKind.Fixed, DriveState.Ready, "System")]);

        var line = Assert.IsType<SettingsChoice>(menu.Lines[0]);
        Assert.Equal(DrivesStr.Drives_Shows.Text(), line.Text);
        Assert.Equal(DriveListKinds.All.Select(k => k.Label.Text()), line.Options.Select(o => o.Text));

        line.Options.Single(o => o.Text == DriveListKinds.NetworkDrives.Label.Text()).Pick();
        Assert.Equal((DrivesShows.NetworkDrives, 0, 0, 1), (config.Shows, config.Hidden.Count, config.Order.Count, saves));
    }

    [Fact]
    public void S16655_S19972_the_drives_and_the_gap_are_on_content_every_lists_lines_on_layout()
    {
        string[] Content(ItemStyle style) => [.. Lines(style).Lines.Where(l => !l.IsSeparator).Select(l => l.Text)];
        string[] Layout(ItemStyle style) => [.. Lines(style).StyleLines.Select(l => l.Text)];
        static WidgetMenuLines Lines(ItemStyle style)
        {
            var menu = new WidgetMenuLines(() => { });
            DrivesModule.Lines(menu, new DrivesConfig { Style = style }, []);
            return menu;
        }

        Assert.Equal([DrivesStr.Drives_Shows.Text(), Str.Items_Shown.Text(), Str.Items_Gap.Text()], Content(ItemStyle.List));
        Assert.Equal([DrivesStr.Drives_Shows.Text(), Str.Items_Shown.Text()], Content(ItemStyle.Table));
        Assert.Equal([Str.Kit_Density.Text(), Str.Items_Parts.Text()], Layout(ItemStyle.List));
        Assert.Equal([Str.Items_ItemStyle.Text(), Str.Items_ItemSize.Text()], Layout(ItemStyle.RowList));
        Assert.Equal([Str.Items_ItemStyle.Text(), Str.Items_ItemSize.Text()], Layout(ItemStyle.Grid));
        Assert.Equal([Str.Items_Columns.Text(), Str.Items_ColumnTitles.Text()], Layout(ItemStyle.Table));
    }

    [Fact]
    public void S16651_each_presets_checklist_offers_its_own_drives_hidden_ones_unticked()
    {
        DriveEntry[] walk =
        [
            new("C:\\", VolumeKind.Fixed, DriveState.Ready, "System"),
            new("E:\\", VolumeKind.Removable, DriveState.Ready, "STICK"),
            new("Z:\\", VolumeKind.Network, DriveState.Ready, string.Empty, Share: @"\\nas\media"),
        ];
        foreach (var (shows, root) in new[] { (DrivesShows.Local, "C:\\"), (DrivesShows.UsbSticks, "E:\\"), (DrivesShows.NetworkDrives, "Z:\\") })
        {
            var menu = new WidgetMenuLines(() => { });
            DrivesModule.Lines(menu, new DrivesConfig { Shows = shows, Hidden = [root] }, walk);

            var item = Assert.Single(menu.Lines.Single(l => l.Text == Str.Items_Shown.Text()).Children!.OfType<SettingsItem>());
            Assert.Equal((root, Themia.App.Shell.Glyphs.Unchecked), (item.Key, item.Tools[0].Glyph));
        }
    }

    [Fact]
    public void S17423_each_choice_is_a_preset_named_and_drawn_as_its_old_kind_in_its_old_place()
    {
        var picks = ModuleCatalog.Of(Kind).Picks;
        Assert.Equal(["drives", "usbSticks", "networkDrives"], picks.Select(p => p.Preset));
        foreach (var (pick, kind) in picks.Zip(DriveListKinds.All))
        {
            Assert.Equal((kind.Label.Text(), kind.Glyph), (pick.Name, pick.Glyph));
            Assert.Equal((AddFolderId.Devices, 2, kind.Rank), (pick.Add.Shelf, pick.Add.Group, pick.Add.Rank));
            Assert.Equal(kind.Shows, ((DrivesConfig)pick.CreateConfig()).Shows);
            Assert.Equal(pick, WidgetPick.Of(pick.CreateConfig()));
        }
    }

    [Fact]
    public void S17424_a_state_with_usb_sticks_network_drives_and_removable_drives_lists_loads_them_as_drive_lists_showing_them()
    {
        var json = """
            { "schemaVersion": 3, "activeViewId": "v1", "monitorViews": {}, "views": [ { "id": "v1", "name": "Home", "widgets": [
              { "id": "u", "config": { "kind": "usbSticks", "hidden": ["E:\\"] } },
              { "id": "n", "config": { "kind": "networkDrives", "gap": 1 } },
              { "id": "r", "config": { "kind": "removableDrives" } } ], "layouts": [ { "grid": { "columns": 1000, "rows": 1000 }, "boxes": [ { "id": "u", "column": 100, "row": 200, "columns": 100, "rows": 100 }, { "id": "n", "column": 300, "row": 200, "columns": 100, "rows": 100 }, { "id": "r", "column": 500, "row": 200, "columns": 100, "rows": 100 } ] } ] } ] }
            """;
        var result = StateDocument.Parse(json);

        var widgets = result.State!.Views[0].Widgets;
        Assert.Equal(["u", "n", "r"], widgets.Select(w => w.Id));
        Assert.All(widgets, w => Assert.Equal(Kind, w.Kind));
        var configs = widgets.Select(w => Assert.IsType<DrivesConfig>(w.Config)).ToList();
        Assert.Equal((DrivesShows.UsbSticks, "E:\\"), (configs[0].Shows, Assert.Single(configs[0].Hidden)));
        Assert.Equal((DrivesShows.NetworkDrives, 1), (configs[1].Shows, configs[1].Gap));
        Assert.Equal(DrivesShows.UsbSticks, configs[2].Shows);
        Assert.Contains(result.Repairs, r => r.Contains("usbSticks 'u'", StringComparison.Ordinal));
        Assert.Contains(result.Repairs, r => r.Contains("networkDrives 'n'", StringComparison.Ordinal));
    }
}
