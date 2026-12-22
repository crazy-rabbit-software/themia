using Themia.Sdk.Bases.Head;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Widget.Bluetooth;
using Xunit;

namespace Themia.Widget.Bluetooth.Tests;

/// <summary>
/// The Bluetooth list's size and layout ([S-16660], [S-19925]) and the signal/address rules behind its second line. [S-1255..S-1257]
/// </summary>
public class BluetoothLadderTests
{
    [Fact]
    public void S19970_S16660_a_new_card_stands_three_device_items_and_takes_every_cell_from_one()
    {
        var kind = Themia.Sdk.ModuleCatalog.Of(new Themia.Sdk.WidgetId("bluetooth"));
        var sizing = kind.Sizing(new BluetoothConfig());

        Assert.Equal(HeadLayout.NaturalBand + (3 * 60), sizing.Natural.Height);
        Assert.Equal((220d, Themia.Sdk.SizeStretch.Ceiling), (sizing.Min.Width, sizing.Max.Width)); // relaxed, [S-12411]: no practical Max

        // [S-14500] One item at least, every cell taller too; [S-20059] Transparent, a block between two.
        Assert.Equal(HeadLayout.NaturalBand + 60, sizing.Min.Height);
        Assert.Equal(HeadLayout.NaturalBand + (3 * 60) + (2 * 10), kind.SizingOn(WidgetGround.Transparent, new BluetoothConfig()).Natural.Height);

        // [S-19900] [S-19940] A Grid and a Horizontal list are sized by the desktop icon cells the view draws.
        Assert.Equal((240d, HeadLayout.NaturalBand + 100), Natural(new BluetoothConfig { Style = ItemStyle.Grid }));
        Assert.Equal((240d, HeadLayout.NaturalBand + 100), Natural(new BluetoothConfig { Style = ItemStyle.RowList }));
        (double, double) Natural(BluetoothConfig config) => (kind.Sizing(config).Natural.Width, kind.Sizing(config).Natural.Height);
    }

    [Fact]
    public void S19970_its_layout_is_kept_by_clone_and_repaired_and_its_icon_cells_show_the_battery()
    {
        var config = new BluetoothConfig { Style = ItemStyle.Grid, Density = ItemDensity.Compact, IconLayout = DesktopIconLayout.Beside, IconSize = DesktopIconSize.Large, ColumnTitles = false };
        var copy = Assert.IsType<BluetoothConfig>(config.Clone());
        Assert.Equal((config.Style, config.Density, config.IconLayout, config.IconSize, config.ColumnTitles), (copy.Style, copy.Density, copy.IconLayout, copy.IconSize, copy.ColumnTitles));
        Assert.Equal(ItemCells.Icons(DesktopIconSize.Large, DesktopIconLayout.Beside, value: true), copy.Cells());

        var broken = new BluetoothConfig { Density = (ItemDensity)9 };
        Assert.Single(broken.Repair());
        Assert.Equal(ItemDensity.Regular, broken.Density);
    }

    [Fact]
    public void S16660_a_device_is_an_item_its_battery_the_reading_and_the_bar()
    {
        var config = new BluetoothConfig();
        var pen = BluetoothItems.Item(new BluetoothDeviceEntry("Slim Pen", "pen", true, BluetoothDeviceKind.Pen, 18), config.Shows, Locale.En);
        Assert.Equal(("Slim Pen", "18", "Pen · Connected", Themia.Sdk.Kit.ColourRole.Critical), (pen.Title, pen.End!.Value, pen.Subtitle, pen.Bar!.Role));
        Assert.Equal(0.18, pen.Bar!.To, 6);

        var phone = BluetoothItems.Item(new BluetoothDeviceEntry("Pixel", "phone", false, BluetoothDeviceKind.Phone, null), config.Shows, Locale.En);
        Assert.True(phone.Absent);
        // [S-16670] No battery is no percentage and no bar: not drawn, never greyed out.
        Assert.Equal(("Phone · Paired", (Themia.Sdk.Items.ItemBar?)null, Themia.Sdk.Kit.ColourRole.TextSecondary), (phone.Subtitle, phone.Bar, phone.Lead!.Role));

        var noBattery = BluetoothItems.Item(new BluetoothDeviceEntry("Pixel", "phone", true, BluetoothDeviceKind.Phone, 50), new BluetoothConfig { HiddenParts = [Themia.Sdk.Items.ItemPart.End, Themia.Sdk.Items.ItemPart.Bar] }.Shows, Locale.En);
        Assert.Null(noBattery.End);
        Assert.Null(noBattery.Bar);

        var off = BluetoothItems.Empty(BluetoothStatus.RadioOff, Locale.En);
        Assert.True(off.Absent);
        Assert.Equal(BluetoothRules.StatusMessage(BluetoothStatus.RadioOff, Locale.En), off.Subtitle);
    }

    /// <summary>
    /// [S-16663] The device widget with no device to show drew its glyph and one centred line ("Not connected", "Bluetooth is
    /// turned off"), its name gone (WR-10, WR-11): it keeps its two lines, the chosen device's name over why, no battery drawn.
    /// </summary>
    [Fact]
    public void S16663_a_device_widget_without_its_device_keeps_the_devices_name_over_why()
    {
        var why = BluetoothRules.StatusMessage(BluetoothStatus.RadioOff, Locale.En);
        var off = BluetoothItems.Unread(BluetoothStatus.RadioOff, "Keychron K3", why, Locale.En);
        Assert.Equal(("Keychron K3", why), (off.Title, off.Subtitle));
        Assert.Null(off.End);
        Assert.Null(off.Bar);
        Assert.NotNull(off.Lead);

        // No device chosen: the widget's own name stands as the title, never none.
        var none = BluetoothItems.Unread(BluetoothStatus.RadioOff, string.Empty, why, Locale.En);
        Assert.Equal(new BluetoothDeviceModule().Descriptor.Label.Text(Locale.En), none.Title);

        // Choosing a device keeps its name; the first connected keeps none; a device paired no more keeps the one it had.
        var config = new BluetoothDeviceConfig();
        IReadOnlyList<(string, string)> paired = [("fixture:keyboard", "Keychron K3")];
        Themia.App.Shell.Config.BluetoothMenu.Choose(config, "fixture:keyboard", paired);
        Assert.Equal(("fixture:keyboard", "Keychron K3"), (config.Device, config.DeviceName));
        Themia.App.Shell.Config.BluetoothMenu.Choose(config, "fixture:keyboard", []);
        Assert.Equal("Keychron K3", config.DeviceName);
        Assert.Equal("Keychron K3", ((BluetoothDeviceConfig)config.Clone()).DeviceName);
        Themia.App.Shell.Config.BluetoothMenu.Choose(config, string.Empty, paired);
        Assert.Equal(string.Empty, config.DeviceName);
    }

    [Theory]
    [InlineData(-45, "-45 dBm", 4)]
    [InlineData(-60, "-60 dBm", 4)]
    [InlineData(-61, "-61 dBm", 3)]
    [InlineData(-85, "-85 dBm", 1)]
    [InlineData(-99, "-99 dBm", 0)]
    public void S1256_Signal_reads_as_dBm_and_bars(int dbm, string label, int bars)
    {
        Assert.Equal(label, BluetoothRules.SignalLabel(dbm));
        Assert.Equal(bars, BluetoothRules.SignalBars(dbm));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-128)]
    [InlineData(20)]
    public void S1256_No_reading_or_an_implausible_one_is_no_column(int? dbm)
    {
        Assert.Null(BluetoothRules.SignalLabel(dbm));
        Assert.Null(BluetoothRules.SignalBars(dbm));
    }

    [Fact]
    public void S1256_Addresses_parse_from_the_property_and_the_endpoint_id()
    {
        Assert.Equal(0xC0288D123456UL, BluetoothReadings.ParseAddress("c0:28:8d:12:34:56"));
        Assert.Equal(0xC0288D123456UL, BluetoothReadings.ParseAddress("C0288D123456"));
        Assert.Null(BluetoothReadings.ParseAddress("c0:28:8d:12:34"));
        Assert.Null(BluetoothReadings.ParseAddress("zz:28:8d:12:34:56"));
        Assert.Null(BluetoothReadings.ParseAddress(null));

        Assert.Equal(0xC0288D123456UL, BluetoothReadings.AddressFromId("BluetoothLE#BluetoothLE00:1a:7d:da:71:13-c0:28:8d:12:34:56"));
        Assert.Null(BluetoothReadings.AddressFromId("BluetoothLE#nothing-"));
        Assert.Null(BluetoothReadings.AddressFromId("fixture:Surface Pen"));
    }

    [Fact]
    public void S1256_A_dual_mode_device_keeps_the_LE_entrys_signal()
    {
        var classic = new BluetoothDeviceEntry("Headset", "a", true, BluetoothDeviceKind.Audio, null);
        var le = new BluetoothDeviceEntry("Headset", "b", true, BluetoothDeviceKind.Audio, 70, -62);

        var merged = Assert.Single(BluetoothRules.Arrange([classic, le], connectedOnly: false, locale: Locale.En));

        Assert.Equal(-62, merged.SignalDbm);
        Assert.Equal(70, merged.BatteryPercent);
    }

    [Fact]
    public void S1255_The_second_line_lists_only_what_was_reported_and_enabled()
    {
        var device = new BluetoothDeviceEntry("Mouse", "id", true, BluetoothDeviceKind.Mouse, 45, null);

        Assert.Equal("Mouse · Connected · 45%", BluetoothRules.DetailLine(device, true, true, true, Locale.En));
        Assert.Equal("Mouse", BluetoothRules.DetailLine(device, false, false, true, Locale.En));
    }
}
