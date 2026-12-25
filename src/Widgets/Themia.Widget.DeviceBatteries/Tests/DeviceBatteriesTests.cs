using Themia.Core.Settings;
using Themia.Sdk.Bases.Head;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.DeviceBatteries.Tests;

/// <summary>[S-10000]..[S-10006] The Device batteries widget's rules: the fold, the order, the threshold, the rows and the menu.</summary>
public sealed class DeviceBatteriesTests
{
    private static readonly Guid Headset = Guid.Parse("6b1c2d4e-0000-4000-8000-000000000001");
    private static readonly Guid Pad1 = Guid.Parse("6b1c2d4e-0000-4000-8000-000000000002");
    private static readonly Guid Pad2 = Guid.Parse("6b1c2d4e-0000-4000-8000-000000000003");

    private static DeviceBatteryReading Reading(string id, string name, int percent, DeviceBatterySource source = DeviceBatterySource.BluetoothProperty, Guid? container = null, bool? charging = null, DeviceKind kind = DeviceKind.Unknown)
        => new(id, name, kind, percent, source, container, charging);

    [Fact]
    public void S10000_a_clone_is_a_config_of_its_own_with_every_setting()
    {
        var config = new DeviceBatteriesConfig { LowThreshold = 30, ShowCharging = false };
        var clone = Assert.IsType<DeviceBatteriesConfig>(config.Clone());

        Assert.NotSame(config, clone);
        Assert.Equal(30, clone.LowThreshold);
        Assert.False(clone.ShowCharging);
    }

    [Fact]
    public void S10001_rows_are_ordered_lowest_battery_first_then_by_name()
    {
        var rows = DeviceBatteriesRules.Arrange(
            [Reading("a", "Keyboard", 46), Reading("b", "mouse", 12), Reading("c", "Headset", 80), Reading("d", "Apple Pen", 46)],
            showCharging: true);

        Assert.Equal(["mouse", "Apple Pen", "Keyboard", "Headset"], rows.Select(r => r.Name));
    }

    [Fact]
    public void S10001_two_identical_reads_give_one_order_and_every_device_is_held()
    {
        var readings = Enumerable.Range(0, 40).Select(i => Reading($"id{i}", "Same", 50)).ToList();

        var first = DeviceBatteriesRules.Arrange(readings, true);
        var again = DeviceBatteriesRules.Arrange(Enumerable.Reverse(readings), true);

        // Same name and no container: one device as far as the fold knows.
        Assert.Single(first);
        Assert.Equal(first, again);

        var many = DeviceBatteriesRules.Arrange(Enumerable.Range(0, 40).Select(i => Reading($"id{i}", $"Device {i:D2}", 50, container: Guid.NewGuid())), true);
        Assert.Equal(40, many.Count);
    }

    [Fact]
    public void S10002_a_device_seen_through_two_paths_is_one_row_with_the_most_trusted_level()
    {
        var rows = DeviceBatteriesRules.Arrange(
        [
            Reading("container", "WH-1000XM4", 70, DeviceBatterySource.DeviceContainer, Headset, charging: false),
            Reading("bt", "WH-1000XM4", 80, DeviceBatterySource.BluetoothProperty, Headset, kind: DeviceKind.Audio),
        ], true);

        var row = Assert.Single(rows);
        Assert.Equal(80, row.Percent);
        Assert.Equal(DeviceBatterySource.BluetoothProperty, row.Source);
        Assert.Equal(DeviceKind.Audio, row.Kind);
        Assert.False(row.Charging);
    }

    [Fact]
    public void S10002_a_controller_folds_by_name_where_one_path_has_no_container()
    {
        var rows = DeviceBatteriesRules.Arrange(
        [
            Reading("controller:pad", "Xbox Wireless Controller", 63, DeviceBatterySource.GameController, charging: true, kind: DeviceKind.Gamepad),
            Reading("bt:pad", "xbox wireless controller", 64, DeviceBatterySource.BluetoothProperty, Pad1),
        ], true);

        var row = Assert.Single(rows);
        Assert.Equal(64, row.Percent);
        Assert.True(row.Charging);
        Assert.Equal(DeviceKind.Gamepad, row.Kind);
    }

    [Fact]
    public void S10002_two_containers_are_two_devices_and_nameless_ones_never_fold()
    {
        var twins = DeviceBatteriesRules.Arrange(
            [Reading("1", "Xbox Wireless Controller", 40, container: Pad1), Reading("2", "Xbox Wireless Controller", 90, container: Pad2)], true);
        var nameless = DeviceBatteriesRules.Arrange(
            [Reading("1", " ", 40, DeviceBatterySource.GattBatteryService), Reading("2", "", 90, DeviceBatterySource.GattBatteryService)], true);

        Assert.Equal(2, twins.Count);
        Assert.Equal(2, nameless.Count);
        Assert.All(nameless, row => Assert.Equal(string.Empty, row.Name));
    }

    [Fact]
    public void S10002_a_name_is_one_line_of_at_most_64_characters()
    {
        Assert.Equal("Surface Slim Pen 2", DeviceRules.DisplayName("  Surface\nSlim \t Pen 2 "));
        Assert.Equal(DeviceRules.MaxName, DeviceRules.DisplayName(new string('x', 100)).Length);
        Assert.Equal(string.Empty, DeviceRules.DisplayName(null));
    }

    private static Themia.Sdk.Devices.BatteryFacts Facts(int percent, int threshold = 20, bool? charging = null, Locale? locale = null, DeviceKind kind = DeviceKind.Mouse)
        => DeviceBatteriesItems.Facts(new DeviceBatteryRow("a", "MX Master 3S", kind, percent, charging, DeviceBatterySource.DeviceContainer), threshold, locale ?? Locale.En);

    [Fact]
    public void S10003_S22140_at_or_below_the_threshold_it_is_low_and_under_it_only_where_it_is()
    {
        Assert.Equal((true, "Low", "Low, under 20%"), (Facts(18).Low, Facts(18).State, Facts(18).StateLong));
        Assert.Equal((true, "Low", "Low"), (Facts(20).Low, Facts(20).State, Facts(20).StateLong));
        Assert.Equal((false, "", ""), (Facts(21).Low, Facts(21).State, Facts(21).StateLong));
        Assert.Equal("Low, under 30%", Facts(21, threshold: 30).StateLong);
        Assert.Contains(ItemRows.EndFact(ItemEnd.Percent(Locale.De, 0.2))!.Text, Facts(18, locale: Locale.De).StateLong, StringComparison.Ordinal);

        var items = new[] { 20, 21 }.Select(p => BatteryItems.Of(Facts(p), ItemStyle.List, [], Locale.En)).ToList();
        Assert.Equal([ColourRole.Critical, ColourRole.Accent], items.Select(i => i.Bar!.Role));
        Assert.Equal(("20", 0.2), (items[0].End!.Value, items[0].Bar!.To));
    }

    [Fact]
    public void S22140_charging_is_said_where_its_source_says_so_and_low_comes_first()
    {
        Assert.Equal("Charging", Facts(64, charging: true).State);
        Assert.Equal("Low", Facts(5, charging: true).State);
        Assert.Equal("MX Master 3S · 5% · Mouse · Low · Charging", Facts(5, charging: true).Tooltip);
        Assert.Equal(string.Empty, Facts(64, charging: false).State);
        Assert.Equal(string.Empty, Facts(64).State);
        Assert.Equal(string.Empty, Facts(64, kind: DeviceKind.Unknown).Type);
    }

    [Fact]
    public void S22141_the_title_bar_says_how_many_are_low_and_nothing_while_none_is()
    {
        Assert.Equal(new ItemFact("2 low", ColourRole.Critical), DeviceBatteriesItems.Phrase([Facts(5), Facts(20), Facts(64)], Locale.En));
        Assert.Null(DeviceBatteriesItems.Phrase([Facts(64)], Locale.En));
        Assert.Null(DeviceBatteriesItems.Phrase([], Locale.En));
    }

    [Fact]
    public void S22142_a_small_card_says_the_first_battery_and_with_the_percentage_left_out_how_many_are_low()
    {
        Assert.Equal(("5", "Low"), DeviceBatteriesItems.Face([Facts(5), Facts(64)], ItemStyle.List, [], Locale.En).Reading is { } read ? (read.Bare, read.Note) : default);
        Assert.Equal("1 low", DeviceBatteriesItems.Face([Facts(5), Facts(64)], ItemStyle.List, [ItemPart.End], Locale.En).Answer!.Said);
        Assert.Null(DeviceBatteriesItems.Face([Facts(64)], ItemStyle.List, [ItemPart.End], Locale.En).Answer);
    }

    [Fact]
    public void S22143_a_stored_icon_only_is_the_name_below_the_glyph()
    {
        var config = new DeviceBatteriesConfig { IconLayout = DesktopIconLayout.IconOnly };
        Assert.Single(config.Repair());
        Assert.Equal(DesktopIconLayout.Below, config.IconLayout);
    }

    [Fact]
    public void S10003_a_threshold_off_the_offered_steps_is_repaired_to_the_default()
    {
        var config = new DeviceBatteriesConfig { LowThreshold = 17 };

        Assert.Equal(DeviceBatteriesConfig.DefaultThreshold, config.EffectiveThreshold);
        Assert.NotEmpty(config.Repair());
        Assert.Equal(DeviceBatteriesConfig.DefaultThreshold, config.LowThreshold);
        Assert.Empty(new DeviceBatteriesConfig { LowThreshold = 30 }.Repair());
    }

    [Fact]
    public void S10004_charging_devices_are_left_out_only_when_switched_off()
    {
        DeviceBatteryReading[] readings = [Reading("a", "Pad", 60, charging: true, container: Pad1), Reading("b", "Mouse", 30, container: Pad2)];

        Assert.Equal(2, DeviceBatteriesRules.Arrange(readings, true).Count);
        Assert.Equal("Mouse", Assert.Single(DeviceBatteriesRules.Arrange(readings, false)).Name);
    }

    [Fact]
    public void S10000_no_battery_to_show_is_a_state_of_the_list_with_why_and_a_failed_read_a_problem()
    {
        var none = DeviceBatteriesItems.State(DeviceBatteryStatus.Ok, Locale.En, () => { });
        Assert.Equal((StatusKind.Empty, DeviceBatteriesStr.DeviceBatteries_Empty.Text(Locale.En)), (none.Kind, none.Sentence));
        Assert.Equal(StatusKind.Problem, DeviceBatteriesItems.State(DeviceBatteryStatus.Failed, Locale.En, () => { }).Kind);
        Assert.Equal(StatusKind.Empty, DeviceBatteriesItems.State(DeviceBatteryStatus.Loading, Locale.En, () => { }).Kind);
    }

    [Theory]
    [InlineData(DeviceBatteryStatus.Ok, "No connected device reports its battery", "No batteries")]
    [InlineData(DeviceBatteryStatus.Failed, "Couldn't read the batteries", "Could not load", "Failed")]
    [InlineData(DeviceBatteryStatus.Loading, "Loading")]
    public void S22144_every_state_says_itself_shorter_and_a_failed_read_has_retry(DeviceBatteryStatus status, params string[] wordings)
    {
        var tried = 0;
        var state = DeviceBatteriesItems.State(status, Locale.En, () => tried++);
        Assert.Equal(wordings, state.Wordings);
        Assert.Equal(status == DeviceBatteryStatus.Failed, state.Action is { Label: "Retry", Glyph: not null });
        state.Action?.Run();
        Assert.Equal(status == DeviceBatteryStatus.Failed ? 1 : 0, tried);
    }

    [Fact]
    public void S10001_every_kind_has_its_own_glyph()
    {
        var glyphs = Enum.GetValues<DeviceKind>().Select(DeviceItems.Glyph).ToList();
        Assert.Equal(glyphs.Count, glyphs.Distinct().Count());
    }

    [Fact]
    public void S10005_an_items_menu_opens_bluetooth_and_devices_and_refreshes()
    {
        var opened = 0;
        var refreshed = 0;
        var entries = DeviceBatteriesItems.Menu(() => opened++, null, () => refreshed++).Where(e => !e.IsSeparator).ToList();

        Assert.Equal([DeviceBatteriesStr.DeviceBatteries_OpenSettings.Text(), Str.Common_Refresh.Text()], entries.Select(e => e.Text));
        entries[0].Action!();
        entries[1].Action!();
        Assert.Equal((1, 1), (opened, refreshed));
    }

    [Fact]
    public void S10006_S19971_the_menu_is_the_threshold_the_charging_switch_and_the_devices_its_layout_every_lists()
    {
        var saves = 0;
        var config = new DeviceBatteriesConfig { Style = ItemStyle.List };
        var menu = new WidgetMenuLines(() => saves++);
        DeviceBatteriesMenu.Lines(menu, config, () => DeviceBatterySnapshot.Loading, DeviceBatteryList.Watch);

        Assert.Equal(
            [DeviceBatteriesStr.DeviceBatteries_Settings_Low.Text(), DeviceBatteriesStr.DeviceBatteries_Settings_Charging.Text(), Str.Items_Shown.Text()],
            menu.Lines.Where(l => !l.IsSeparator).Select(l => l.Text));
        Assert.Equal([Str.Kit_Density.Text(), Str.Items_Parts.Text()], menu.StyleLines.Select(l => l.Text));

        menu.Lines[1].Action!();
        Assert.False(config.ShowCharging);
        Assert.Equal(1, saves);

        // [S-20382] The threshold is a slider over its steps.
        var low = Assert.IsType<SettingsSteps>(menu.Lines[0]);
        Assert.Equal(DeviceBatteriesConfig.Thresholds.Count, low.Stops.Count);
        low.Stops[^1].Pick();
        Assert.Equal((DeviceBatteriesConfig.Thresholds[^1], 2), (config.LowThreshold, saves));
    }

    [Fact]
    public void S19971_S16665_a_list_stands_three_device_items_and_takes_every_cell_from_one()
    {
        var kind = ModuleCatalog.Of(new WidgetId("deviceBatteries"));
        Assert.Equal(HeadLayout.NaturalBand + 100, kind.SizingOf().Natural.Height);
        Assert.Equal(HeadLayout.NaturalBand + (3 * 60), kind.SizingOf(new DeviceBatteriesConfig { Style = ItemStyle.List }).Natural.Height);
        Assert.Equal(HeadLayout.NaturalBand + (3 * 60) + (2 * 10), kind.SizingOn(WidgetGround.Transparent, new DeviceBatteriesConfig { Style = ItemStyle.List }).Natural.Height);

        // [S-19900] [S-19940] A Grid and a Horizontal list are sized by the desktop icon cells the view draws.
        foreach (var style in new[] { ItemStyle.Grid, ItemStyle.RowList })
        {
            var natural = kind.SizingOf(new DeviceBatteriesConfig { Style = style }).Natural;
            Assert.Equal((240.0, HeadLayout.NaturalBand + 100), (natural.Width, natural.Height));
        }
    }

    [Fact]
    public void S20410_the_rolled_up_head_counts_the_low_devices_of_the_list_a_charging_one_too()
    {
        static DeviceBatteryRow Row(string id, int percent, bool? charging = null) => new(id, id, DeviceKind.Mouse, percent, charging, default);
        DeviceBatteryRow[] rows = [Row("a", 20), Row("b", 21), Row("c", 5, charging: true)];
        string? Said(int threshold) => BatteryItems.Rolled(DeviceBatteriesItems.Phrase([.. rows.Select(r => DeviceBatteriesItems.Facts(r, threshold, Locale.En))], Locale.En)) is [[var run]] ? $"{run.Text} {run.Role}" : null;
        Assert.Equal("2 low Critical", Said(20));
        Assert.Equal("1 low Critical", Said(10));
        Assert.Null(Said(4));
    }

    [Fact]
    public void S19971_its_layout_is_kept_by_clone_and_repaired_and_its_icon_cells_show_the_battery()
    {
        var config = new DeviceBatteriesConfig { Style = ItemStyle.Grid, Density = ItemDensity.Compact, IconLayout = DesktopIconLayout.Beside, IconSize = DesktopIconSize.Large, ColumnTitles = false };
        var copy = Assert.IsType<DeviceBatteriesConfig>(config.Clone());
        Assert.Equal((config.Style, config.Density, config.IconLayout, config.IconSize, config.ColumnTitles), (copy.Style, copy.Density, copy.IconLayout, copy.IconSize, copy.ColumnTitles));
        Assert.Equal(ItemCells.Icons(DesktopIconSize.Large, DesktopIconLayout.Beside, value: true), copy.Cells());

        var broken = new DeviceBatteriesConfig { Density = (ItemDensity)9 };
        Assert.Single(broken.Repair());
        Assert.Equal(ItemDensity.Regular, broken.Density);
    }

    [Fact]
    public void S22711_WR193_the_owners_list_types_come_first_and_a_new_list_is_columns()
    {
        IItemListLayout config = new DeviceBatteriesConfig();
        Assert.Equal([ItemStyle.Columns, ItemStyle.Standing, ItemStyle.Cells, ItemStyle.Table, ItemStyle.Lines, ItemStyle.List, ItemStyle.RowList, ItemStyle.Grid], config.Kinds.Select(k => (ItemStyle)k.Value));
        Assert.Equal(ItemStyle.Columns, config.Arrangement);
    }
}
