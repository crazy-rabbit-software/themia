using Themia.Sdk.Bases.Head;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Bluetooth;
using Xunit;

namespace Themia.Widget.Bluetooth.Tests;

/// <summary>
/// The Bluetooth list's size and layout ([S-16660], [S-19925]) and the signal/address rules behind its second line. [S-1255..S-1257]
/// </summary>
public class BluetoothLadderTests
{
    [Fact]
    public void S22134_a_list_stands_five_dense_devices_and_takes_every_cell_from_one()
    {
        var kind = Themia.Sdk.ModuleCatalog.Of(new Themia.Sdk.WidgetId("bluetooth"));
        var sizing = kind.Sizing(new BluetoothConfig { Style = ItemStyle.List });

        Assert.Equal((300d, HeadLayout.NaturalBand + (5 * 40)), (sizing.Natural.Width, sizing.Natural.Height));

        // [S-14500] One item at least, every cell taller too; [S-20059] Transparent, a block between two.
        Assert.Equal(HeadLayout.NaturalBand + (5 * 40) + (4 * 10), kind.SizingOn(WidgetGround.Transparent, new BluetoothConfig { Style = ItemStyle.List }).Natural.Height);

        // [S-22712] A new card is its columns; cells are three across.
        Assert.Equal((300d, HeadLayout.NaturalBand + 100), Natural(new BluetoothConfig()));
        Assert.Equal((300d, HeadLayout.NaturalBand + (2 * ItemSize.Optimal(70, ItemGrid.Default()))), Natural(new BluetoothConfig { Style = ItemStyle.Cells }));

        // [S-19900] [S-19940] A Grid and a Horizontal list stand the same five devices in the desktop icon cells the view draws: three over two, and five in a row.
        Assert.Equal((240d, HeadLayout.NaturalBand + (2 * 100)), Natural(new BluetoothConfig { Style = ItemStyle.Grid }));
        Assert.Equal((400d, HeadLayout.NaturalBand + 100), Natural(new BluetoothConfig { Style = ItemStyle.RowList }));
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
        Assert.Equal(ItemDensity.Dense, broken.Density);

        // [S-22125] A glyph alone names no device: a stored Icon only is the name below it.
        var alone = new BluetoothConfig { IconLayout = DesktopIconLayout.IconOnly };
        Assert.Single(alone.Repair());
        Assert.Equal(DesktopIconLayout.Below, alone.IconLayout);
    }

    private static Themia.Sdk.Devices.BatteryFacts Facts(BluetoothDeviceEntry device, BluetoothConfig? config = null, Locale? locale = null)
        => BluetoothItems.Facts(device, (config ?? new BluetoothConfig()).Shows, locale ?? Locale.En);

    [Fact]
    public void S22130_a_device_in_words_its_type_battery_and_low()
    {
        var entry = new BluetoothDeviceEntry("Slim Pen", "pen", true, BluetoothDeviceKind.Pen, 18, -88);
        var pen = Facts(entry);
        Assert.Equal(("Slim Pen", "Pen", 18, true, "Low", ""), (pen.Name, pen.Type, pen.Percent, pen.Low, pen.State, pen.Away));
        Assert.Equal("Slim Pen · Pen · Connected · 18%", pen.Tooltip);

        // An unknown type says nothing; a stale battery of a device not connected is none.
        Assert.Equal(string.Empty, Facts(entry with { Kind = BluetoothDeviceKind.Unknown }).Type);
        var phone = Facts(new BluetoothDeviceEntry("Pixel", "phone", false, BluetoothDeviceKind.Phone, 9));
        Assert.Equal(((int?)null, false, "Not connected", ""), (phone.Percent, phone.Low, phone.Away, phone.Connected));
        Assert.Equal("Nicht verbunden", Facts(new BluetoothDeviceEntry("Pixel", "phone", false, BluetoothDeviceKind.Phone, 9), locale: Locale.De).Away);

        // Both battery parts left out: none is read, so none is low.
        Assert.Equal(((int?)null, false), (Facts(entry, new BluetoothConfig { HiddenParts = [ItemPart.End, ItemPart.Bar] }).Percent, Facts(entry, new BluetoothConfig { HiddenParts = [ItemPart.End, ItemPart.Bar] }).Low));

        // The Connection switch takes "Connected" away, never "Not connected".
        var off = new BluetoothConfig { HiddenDetails = [BluetoothDetail.Connection] };
        Assert.Equal(string.Empty, Facts(entry, off).Connected);
        Assert.Equal(("Not connected", "Offline"), (Facts(entry with { Connected = false }, off).Away, Facts(entry with { Connected = false }, off).AwayShort));
    }

    [Fact]
    public void S22133_a_weak_signal_is_a_word_never_a_number_and_only_where_asked_for()
    {
        var mouse = new BluetoothDeviceEntry("Mouse One", "m", true, BluetoothDeviceKind.Mouse, 60, -88);
        var asked = new BluetoothConfig { Style = ItemStyle.List, HiddenDetails = [] };
        Assert.Equal(("Weak signal", "Mouse One · Mouse · Connected · 60% · Weak signal"), (Facts(mouse, asked).State, Facts(mouse, asked).Tooltip));
        Assert.Equal((string.Empty, "Mouse One · Mouse · Connected · 60%"), (Facts(mouse with { SignalDbm = -52 }, asked).State, Facts(mouse with { SignalDbm = -52 }, asked).Tooltip));
        Assert.Equal(string.Empty, Facts(mouse).State);

        // A low battery comes first.
        Assert.Equal("Low", Facts(mouse with { BatteryPercent = 5 }, asked).State);
    }

    [Fact]
    public void S22132_the_title_bar_says_how_many_are_low_else_how_many_are_connected()
    {
        static Themia.Sdk.Devices.BatteryFacts Entry(bool connected, int? battery) => Facts(new BluetoothDeviceEntry("x", "x", connected, BluetoothDeviceKind.Mouse, battery));
        Assert.Equal(new ItemFact("1 low", ColourRole.Critical), BluetoothItems.Phrase([Entry(true, 20), Entry(true, 21), Entry(false, 5)], Locale.En));
        Assert.Equal("2 of 3 connected", BluetoothItems.Phrase([Entry(true, 50), Entry(true, null), Entry(false, 5)], Locale.En)?.Text);
        Assert.Equal("2 connected", BluetoothItems.Phrase([Entry(true, 50), Entry(true, null)], Locale.En)?.Text);
        Assert.Null(BluetoothItems.Phrase([Entry(false, null)], Locale.En));
        Assert.Null(BluetoothItems.Phrase([], Locale.En));
    }

    [Fact]
    public void S22135_a_small_card_counts_the_connected_only_where_its_first_device_tells_no_battery()
    {
        static Themia.Sdk.Devices.BatteryFacts Entry(bool connected, int? battery) => Facts(new BluetoothDeviceEntry("x", "x", connected, BluetoothDeviceKind.Mouse, battery));
        Assert.Equal("18", BluetoothItems.Face([Entry(true, 18), Entry(true, null)], ItemStyle.DenseList, [], Locale.En).Reading!.Bare);
        Assert.Equal(("2 connected", "2", "connected"), BluetoothItems.Face([Entry(true, null), Entry(true, null), Entry(false, 5)], ItemStyle.DenseList, [], Locale.En).Answer is { } said ? (said.Said, said.Figure, said.Word) : default);

        // Never a count of none: the first device alone, or the glyph before there is any.
        Assert.Null(BluetoothItems.Face([Entry(false, 5)], ItemStyle.DenseList, [], Locale.En).Answer);
        var none = BluetoothItems.Face([], ItemStyle.DenseList, [], Locale.En);
        Assert.Null(none.Answer);
        Assert.Null(none.First);
        Assert.Equal(BluetoothItems.Glyph, none.Glyph);
    }

    [Theory]
    [InlineData(-45, "\u221245 dBm", 4)]
    [InlineData(-60, "\u221260 dBm", 4)]
    [InlineData(-61, "\u221261 dBm", 3)]
    [InlineData(-85, "\u221285 dBm", 1)]
    [InlineData(-99, "\u221299 dBm", 0)]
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
    public void S22712_WR193_the_owners_list_types_come_first_and_a_new_list_is_columns()
    {
        IItemListLayout config = new BluetoothConfig();
        Assert.Equal([ItemStyle.Columns, ItemStyle.Cells, ItemStyle.Lines, ItemStyle.Standing, ItemStyle.Table, ItemStyle.List, ItemStyle.RowList, ItemStyle.Grid], config.Kinds.Select(k => (ItemStyle)k.Value));
        Assert.Equal(ItemStyle.Columns, config.Arrangement);
    }
}
