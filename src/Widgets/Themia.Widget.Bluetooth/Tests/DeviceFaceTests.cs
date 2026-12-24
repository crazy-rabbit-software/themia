using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.Bluetooth.Tests;

/// <summary>[S-21670..S-21675] The Bluetooth device's card: its facts, and what of them stands in every box.</summary>
public sealed class DeviceFaceTests
{
    private static readonly BluetoothDeviceEntry Keyboard = new("Keychron K3", "keyboard", true, BluetoothDeviceKind.Keyboard, 46, -52);
    private static readonly BluetoothDeviceEntry Pen = new("Slim Pen", "pen", true, BluetoothDeviceKind.Pen, 18);
    private static readonly BluetoothDeviceEntry Phone = new("Pixel 8", "phone", false, BluetoothDeviceKind.Phone, 80);
    private static readonly BluetoothDeviceEntry Mouse = new("MX Master 3S", "mouse", true, BluetoothDeviceKind.Mouse, null);
    private static readonly BluetoothDeviceEntry Headphones = new("WH-1000XM4", "headphones", true, BluetoothDeviceKind.Audio, 82);

    private static DeviceFacts Facts(string device, BluetoothDeviceConfig? config = null)
    {
        config ??= new BluetoothDeviceConfig();
        config.Device = device;
        return DeviceFacts.From(new BluetoothSnapshot(BluetoothStatus.Ok, [Keyboard, Pen, Phone, Mouse, Headphones]), config, Locale.En);
    }

    public static TheoryData<string> Devices => ["keyboard", "pen", "phone", "mouse", "gone", "long", "signal", "alone"];

    private static DeviceFacts Of(string name) => name switch
    {
        "gone" => Facts("gone", new BluetoothDeviceConfig { DeviceName = "Sony WH-1000XM4" }),
        "long" => Facts("pen") with { Name = "Microsoft Surface Precision Keyboard of the meeting room" },
        "signal" => Facts("keyboard", new BluetoothDeviceConfig { HiddenDetails = [] }),
        "alone" => Facts("keyboard", new BluetoothDeviceConfig { OtherDevices = false }),
        _ => Facts(name),
    };

    /// <summary>The room under the title bar the host leaves: the bar from 130 high and 100 wide.</summary>
    private static DeviceRoom Room(double width, double height, bool bare = false)
        => width >= DeviceFace.BarWidth && height >= CardForms.Row + DeviceFace.BarBody ? new(width, height - CardForms.Row, CardForms.Row, bare) : new(width, height, 0, bare);

    [Fact]
    public void S21670_a_device_is_its_name_type_battery_and_connection_and_one_not_connected_has_no_battery()
    {
        var keyboard = Facts("keyboard");
        Assert.Equal(("Keychron K3", "Keyboard", 46, null, "Connected", ""), (keyboard.Name, keyboard.Type, keyboard.Percent, keyboard.Why, keyboard.Status, keyboard.Signal));
        // [S-21676] A signal is a word only when it is weak, its strength a row for who asks for it.
        Assert.Equal(("\u221252 dBm", string.Empty), (Of("signal").Signal, Of("signal").Weak));
        var far = DeviceFacts.Of(Keyboard with { SignalDbm = -88 }, connection: true, signal: true, Locale.En);
        Assert.Equal("Weak signal", far.Weak);
        Assert.Equal(string.Empty, DeviceFacts.Of(Keyboard with { SignalDbm = -88 }, connection: true, signal: false, Locale.En).Weak);

        // A device whose kind nobody knows says none.
        Assert.Equal(string.Empty, DeviceFacts.Of(Keyboard with { Kind = BluetoothDeviceKind.Unknown }, connection: true, signal: false, Locale.En).Type);
        Assert.Equal("Mouse", Facts("mouse").Type);
        var unknown = DeviceFacts.Of(Headphones with { Kind = BluetoothDeviceKind.Unknown }, connection: true, signal: false, Locale.En);
        Assert.Equal(12, DeviceFace.Fit(unknown, Room(300, 100), CardBoxes.Wide).OfType<CardText>().Single(t => t.Text == "Connected").Box.X);
        Assert.False(keyboard.Low);
        Assert.True(Facts("pen").Low);

        // Windows keeps the last battery it saw: of a device that is not connected it is not said.
        var phone = Facts("phone");
        Assert.Equal((null, "Not connected", ""), (phone.Percent, phone.Why, phone.Status));
        Assert.Equal(string.Empty, Facts("keyboard", new BluetoothDeviceConfig { HiddenDetails = [BluetoothDetail.Connection] }).Status);

        // None named: the first connected.
        Assert.Null(Facts(string.Empty).Why);
    }

    /// <summary>[S-16663] Before, the glyph and one centred line stood alone, its name gone (WR-10, WR-11).</summary>
    [Fact]
    public void S16663_a_device_widget_without_its_device_keeps_the_devices_name_over_why()
    {
        var why = BluetoothRules.StatusMessage(BluetoothStatus.RadioOff, Locale.En);
        DeviceFacts Off(BluetoothDeviceConfig config) => DeviceFacts.From(BluetoothSnapshot.Of(BluetoothStatus.RadioOff), config, Locale.En);
        var off = Off(new BluetoothDeviceConfig { Device = "keyboard", DeviceName = "Keychron K3" });
        Assert.Equal(("Keychron K3", why, (int?)null), (off.Name, off.Why, off.Percent));

        // No device chosen: the widget's own name stands, never none.
        Assert.Equal(new BluetoothDeviceModule().Descriptor.Label.Text(Locale.En), Off(new BluetoothDeviceConfig()).Name);

        // Paired no more, the radio on: not connected.
        Assert.Equal(("Sony WH-1000XM4", "Not connected"), (Of("gone").Name, Of("gone").Why));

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

    [Fact]
    public void S21674_the_others_are_the_low_ones_then_the_connected_then_those_not_connected_and_never_the_device_itself()
    {
        Assert.Equal(["Slim Pen", "WH-1000XM4", "MX Master 3S", "Pixel 8"], Facts("keyboard").Others.Select(o => o.Name));
        Assert.DoesNotContain(Facts("pen").Others, o => o.Name == "Slim Pen");
        Assert.Empty(Of("alone").Others);

        // They come under the device from 200 high, beside it on a low card from 600 wide.
        Assert.DoesNotContain(Texts("keyboard", 300, 130), t => t.Text == "Other devices");
        Assert.Contains(Texts("keyboard", 300, 300), t => t.Text == "Other devices");
        Assert.Contains(Texts("keyboard", 600, 160), t => t.Text == "Other devices");
        Assert.DoesNotContain(Texts("alone", 600, 600), t => t.Text == "Other devices");
    }

    private static IEnumerable<CardText> Texts(string device, double width, double height) => DeviceFace.Fit(Of(device), Room(width, height), CardBoxes.Wide).OfType<CardText>();

    [Fact]
    public void S21675_a_low_battery_colours_the_figure_and_the_bars_filled_part_alone_and_not_connected_is_no_warning()
    {
        foreach (var (width, height) in new[] { (60d, 20d), (90, 100), (300, 60), (300, 200), (600, 400) })
        {
            var parts = DeviceFace.Fit(Of("pen") with { Others = [] }, Room(width, height), CardBoxes.Wide);
            foreach (var part in parts)
            {
                if (part is CardText text && text.Runs.Any(r => r.Role is ColourRole.Critical or ColourRole.Caution))
                {
                    Assert.StartsWith("18", text.Text, StringComparison.Ordinal);
                }

                Assert.False(part is CardGlyph { Role: ColourRole.Critical or ColourRole.Caution });
            }

            Assert.Contains(parts.OfType<CardText>().SelectMany(t => t.Runs), r => r.Role is ColourRole.Critical or ColourRole.Caution);
            Assert.All(DeviceFace.Fit(Of("phone") with { Others = [] }, Room(width, height), CardBoxes.Wide).OfType<CardText>().SelectMany(t => t.Runs),
                r => Assert.False(r.Role is ColourRole.Critical or ColourRole.Caution));
        }
    }

    [Theory]
    [MemberData(nameof(Devices))]
    public void S21671_every_box_is_whole_and_nothing_stands_over_another(string device)
    {
        var facts = Of(device);
        foreach (var width in CardBoxes.Sides)
        {
            foreach (var height in CardBoxes.Sides)
            {
                foreach (var bare in new[] { false, true })
                {
                    var room = Room(width, height, bare);
                    CardBoxes.Sound(DeviceFace.Fit(facts, room, CardBoxes.Wide), room.Width, room.Height, $"{device} {width}x{height}{(bare ? " bare" : "")}");
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Devices))]
    public void S21671_a_larger_card_never_says_less_nor_smaller(string device)
    {
        var facts = Of(device);
        CardBoxes.Grows(Says, device);

        IReadOnlyDictionary<string, double> Says(double width, double height)
        {
            var room = Room(width, height);
            var parts = DeviceFace.Fit(facts, room, CardBoxes.Wide);
            var said = new Dictionary<string, double>(StringComparer.Ordinal);
            var texts = parts.OfType<CardText>().ToList();
            if (facts.Percent is { } percent && texts.FirstOrDefault(t => t.Text.StartsWith(percent.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)) is { } figure)
            {
                said["battery"] = figure.Runs[0].Step.FontSize;
            }

            // The title bar names the device.
            if (room.Bar > 0 || texts.Any(t => t.Text == facts.Name && !t.Cut))
            {
                said["name"] = 1;
            }

            if (parts.Any(p => p is CardBar { Quiet: false }))
            {
                said["bar"] = 1;
            }

            if (facts.Why is { } why && texts.Any(t => t.Text == why && !t.Cut))
            {
                said["why"] = 1;
            }

            said["others"] = facts.Others.Count(o => texts.Any(t => t.Text == o.Name && !t.Cut));
            return said;
        }
    }

    [Fact]
    public void S21671_the_natural_card_is_name_and_battery_over_the_bar_over_what_it_is()
    {
        Assert.Equal((300d, 60d), (new BluetoothDeviceModule().Descriptor.Sizing(new BluetoothDeviceConfig()).Natural.Width, new BluetoothDeviceModule().Descriptor.Sizing(new BluetoothDeviceConfig()).Natural.Height));
        var parts = DeviceFace.Fit(Of("keyboard"), Room(300, 60), CardBoxes.Wide);
        Assert.Equal(["Keychron K3", Formatting.Percent(Locale.En, 0.46), "Keyboard", "Connected"], parts.OfType<CardText>().Select(t => t.Text));
        var bar = Assert.Single(parts.OfType<CardBar>());
        Assert.Equal(0.46, bar.Share, 6);
        Assert.Equal(300 - 12, bar.Box.X + bar.Box.Width);
    }

    /// <summary>The percentage is the formatter's own text, its unit where the language writes it.</summary>
    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    [InlineData(Locale.Ja)]
    public void S21670_the_percentage_reads_as_the_app_writes_one(Locale locale)
    {
        var facts = DeviceFacts.Of(Keyboard, connection: true, signal: false, locale);
        Assert.Contains(DeviceFace.Fit(facts, Room(300, 60), CardBoxes.Wide).OfType<CardText>(), t => t.Text == Formatting.Percent(locale, 0.46));
    }

    /// <summary>[S-21672] A stored widget naming a style the card no longer has loads as its one design, and the log says so.</summary>
    [Fact]
    public void S21672_a_stored_style_is_dropped_loudly_and_the_widget_loads()
    {
        var read = StoredStyles.Read(new BluetoothDeviceConfig { Device = "keyboard", DeviceName = "Keychron K3" }, out var repairs);

        Assert.Equal("Keychron K3", Assert.IsType<BluetoothDeviceConfig>(read).DeviceName);
        foreach (var key in StoredStyles.Keys)
        {
            Assert.Contains(repairs, r => r.Contains($"dropped the unknown config key '{key}'", StringComparison.Ordinal));
        }
    }
}
