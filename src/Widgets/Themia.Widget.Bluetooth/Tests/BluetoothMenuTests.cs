using Themia.Core.Localization;
using Themia.App.Shell.Config;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Bluetooth.Tests;

/// <summary>[S-3255] The Bluetooth tile's options on its page.</summary>
public sealed class BluetoothMenuTests
{
    private int _saves;

    private WidgetMenuLines Build(BluetoothConfig config)
    {
        var lines = new WidgetMenuLines(() => _saves++);
        BluetoothMenu.Lines(lines, config);
        return lines;
    }

    [Fact]
    public void S3255_S19970_which_devices_and_the_gap_on_content_the_lists_lines_and_the_details_on_layout()
    {
        var lines = Build(new BluetoothConfig());

        Assert.Equal(
            [
                BluetoothStr.WidgetsA_Bluetooth_Settings_ConnectedOnly_Label.Text(),
                Str.Items_Shown.Text(),
                Str.Items_Gap.Text(),
            ],
            lines.Lines.Where(l => !l.IsSeparator).Select(l => l.Text));

        var details = Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details);
        Assert.Equal([Str.Kit_Density.Text(), Str.Items_Parts.Text(), details], lines.StyleLines.Select(l => l.Text));
        foreach (var kind in new[] { ItemStyle.RowList, ItemStyle.Grid })
        {
            Assert.Equal([Str.Items_ItemStyle.Text(), Str.Items_ItemSize.Text(), details], Build(new BluetoothConfig { Style = kind }).StyleLines.Select(l => l.Text));
        }

        // A table: its columns, and no gap.
        var table = Build(new BluetoothConfig { Style = ItemStyle.Table });
        Assert.Equal([Str.Items_Columns.Text(), Str.Items_ColumnTitles.Text(), details], table.StyleLines.Select(l => l.Text));
        Assert.DoesNotContain(Str.Items_Gap.Text(), table.Lines.Select(l => l.Text));
    }

    /// <summary>[S-16672] The lines and the lines inside their sections (what an item shows is one section).</summary>
    private static IEnumerable<SettingsLine> Flat(IEnumerable<SettingsLine> lines)
        => lines.SelectMany(l => l.Children is { } inner ? Flat(inner).Prepend(l) : [l]);

    [Fact]
    public void S19013_the_signal_is_a_detail_left_out_on_a_new_card_its_switch_turns_it_on_and_saves_once()
    {
        var config = new BluetoothConfig();
        Assert.Equal([BluetoothDetail.Signal], config.HiddenDetails);
        var lines = Build(config);

        // The details' card under the list's own lines, the base's checklist left as it is.
        var card = lines.StyleLines[^1];
        Assert.Equal(Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details), card.Text);
        Assert.Equal(
            [BluetoothStr.WidgetsA_Bluetooth_Settings_Connection_Label.Text(), BluetoothStr.WidgetsA_Bluetooth_Settings_Signal_Label.Text()],
            card.Children!.Select(l => l.Text));
        card.Children!.Single(l => l.Text == BluetoothStr.WidgetsA_Bluetooth_Settings_Signal_Label.Text()).Action!();

        Assert.True(config.Shows.Signal);
        Assert.Empty(config.HiddenDetails);
        Assert.Equal(1, _saves);
    }

    [Fact]
    public void S3256_connected_only_offers_no_connection_switch_and_draws_no_connection()
    {
        var connection = BluetoothStr.WidgetsA_Bluetooth_Settings_Connection_Label.Text();
        var config = new BluetoothConfig { ConnectedOnly = true, HiddenDetails = [] };

        Assert.DoesNotContain(connection, Flat(Build(config).StyleLines).Select(l => l.Text));
        Assert.False(config.Shows.Connection);

        // Every paired device listed again: the switch is back with the value it kept.
        config.ConnectedOnly = false;
        Assert.True(Flat(Build(config).StyleLines).Single(l => l.Text == connection).Checked);
        Assert.True(config.Shows.Connection);
    }

    [Fact]
    public void S3256_turning_connected_only_on_from_the_menu_takes_the_connection_switch_away()
    {
        var config = new BluetoothConfig();
        Build(config).Lines.Single(l => l.Text == BluetoothStr.WidgetsA_Bluetooth_Settings_ConnectedOnly_Label.Text()).Action!();

        Assert.True(config.ConnectedOnly);
        Assert.Equal(1, _saves);
        Assert.False(((Themia.Sdk.Parts.IPartSet<BluetoothDetail>)config).Offers(BluetoothDetail.Connection));
    }

    [Fact]
    public void S19013_the_device_widget_holds_the_same_details_copied_and_read_back()
    {
        var config = new BluetoothDeviceConfig { HiddenDetails = [BluetoothDetail.Connection] };
        var copy = Assert.IsType<BluetoothDeviceConfig>(config.Clone());
        Assert.Equal([BluetoothDetail.Connection], copy.HiddenDetails);
        Assert.Equal((true, false, true), (copy.Shows.Battery, copy.Shows.Connection, copy.Shows.Signal));

        var lines = new WidgetMenuLines(() => _saves++);
        BluetoothMenu.Lines(lines, config);
        Assert.Equal(Themia.Sdk.Parts.PartGroups.Name(Themia.Sdk.Parts.PartGroup.Details), Assert.Single(lines.StyleLines).Text);
    }
}
