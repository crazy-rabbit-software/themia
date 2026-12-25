using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Bluetooth.Tests;

/// <summary>[S-21670] The Bluetooth device's card: what it says, and its battery as the whole body.</summary>
public sealed class DeviceCardTests
{
    private static readonly BluetoothDeviceEntry Keyboard = new("Keychron K3", "keyboard", true, BluetoothDeviceKind.Keyboard, 46, -52);
    private static readonly BluetoothDeviceEntry Pen = new("Slim Pen", "pen", true, BluetoothDeviceKind.Pen, 18);
    private static readonly BluetoothDeviceEntry Phone = new("Pixel 8", "phone", false, BluetoothDeviceKind.Phone, 80);
    private static readonly BluetoothDeviceEntry Mouse = new("MX Master 3S", "mouse", true, BluetoothDeviceKind.Mouse, null);

    private static DeviceCard Card(string device, string name = "")
        => DeviceCard.From(new BluetoothSnapshot(BluetoothStatus.Ok, [Keyboard, Pen, Phone, Mouse]), new BluetoothDeviceConfig { Device = device, DeviceName = name }, Locale.En);

    [Fact]
    public void S21670_a_device_is_its_name_and_its_battery_and_one_not_connected_has_none()
    {
        var keyboard = Card("keyboard");
        Assert.Equal(["Keychron K3", "Keyboard"], keyboard.Titles);
        Assert.Equal(("46", 0.46, false), (keyboard.Facts.Figure.Value, keyboard.Facts.Share, keyboard.Facts.Bare));
        Assert.Equal(ColourRole.Accent, keyboard.Facts.Fill);
        Assert.Empty(Card("pen").Facts.Regions);

        // [S-3254] A low one is red: its figure and its bar.
        var pen = Card("pen");
        Assert.Equal((ColourRole.Critical, ColourRole.Critical), (pen.Facts.Role, pen.Facts.Fill));

        // Windows keeps the last battery it saw: of a device that is not connected it is not said. One that tells none is connected.
        Assert.Equal((true, "Not connected"), (Card("phone").Facts.Bare, Card("phone").Facts.Contexts[0].Text));
        Assert.Equal((true, "Connected"), (Card("mouse").Facts.Bare, Card("mouse").Facts.Contexts[0].Text));

        // None named: a connected one first.
        Assert.DoesNotContain("Not connected", Card(string.Empty).Facts.Contexts.Select(c => c.Text));
    }

    /// <summary>[S-16663] Before, the glyph and one centred line stood alone, its name gone (WR-10, WR-11).</summary>
    [Fact]
    public void S16663_a_device_widget_without_its_device_keeps_the_devices_name_over_why()
    {
        DeviceCard Off(BluetoothDeviceConfig config) => DeviceCard.From(BluetoothSnapshot.Of(BluetoothStatus.RadioOff), config, Locale.En);
        var off = Off(new BluetoothDeviceConfig { Device = "keyboard", DeviceName = "Keychron K3" });
        Assert.Equal(("Keychron K3", BluetoothRules.StatusMessage(BluetoothStatus.RadioOff, Locale.En)), (off.Titles[0], off.Facts.Contexts[0].Text));
        Assert.True(off.Facts.Contexts.Count > 1, "a shorter reason that is as true");

        // No device chosen: the widget's own name stands, never none.
        Assert.Equal(new BluetoothDeviceModule().Descriptor.Label.Text(Locale.En), Off(new BluetoothDeviceConfig()).Titles[0]);

        // Paired no more, the radio on: not connected.
        Assert.Equal(("Sony WH-1000XM4", "Not connected"), (Card("gone", "Sony WH-1000XM4").Titles[0], Card("gone", "Sony WH-1000XM4").Facts.Contexts[0].Text));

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

    /// <summary>Before, a card too small for "Not connected" drew nothing at all (WR-10).</summary>
    [Fact]
    public void S21670_a_card_too_small_for_the_reason_still_says_there_is_no_reading()
    {
        static double Wide(string text, MeterStep step) => text.Length * (step == MeterStep.Least ? 5 : 6);
        foreach (var facts in new[] { Card("phone").Facts, Card("mouse").Facts })
        {
            foreach (var style in new[] { MeterStyle.Bar, MeterStyle.Rise, MeterStyle.Gauge })
            {
                for (var width = 20; width <= 320; width += 10)
                {
                    foreach (var height in new[] { 20, 30, 40, 80, 400 })
                    {
                        var parts = MeterLayout.Fit(facts, new MeterRoom(width, height, 0, Named: false, Style: style), Wide).Parts;
                        Assert.True(parts.OfType<MeterText>().Any(), $"{width}x{height} {style}: nothing drawn");
                    }
                }
            }
        }
    }

    [Fact]
    public void S22715_WR193_it_offers_the_bar_the_same_from_below_and_the_gauge_the_bar_first()
    {
        var config = new BluetoothDeviceConfig();
        Assert.Equal([MeterStyle.Bar, MeterStyle.Rise, MeterStyle.Gauge], ((IStyled)config).Styles.Select(s => (MeterStyle)s.Value));
        Assert.Equal(MeterStyle.Bar, config.Style);
        Assert.Equal(MeterStyle.Rise, ((BluetoothDeviceConfig)new BluetoothDeviceConfig { Style = MeterStyle.Rise }.Clone()).Style);

        // The system widgets do not offer it.
        Assert.DoesNotContain(MeterStyles.All, s => s.Value == (int)MeterStyle.Rise);
    }
}
