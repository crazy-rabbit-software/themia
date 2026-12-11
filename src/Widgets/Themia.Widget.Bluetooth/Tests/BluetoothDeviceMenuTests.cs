using Themia.App.Shell.Config;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Bluetooth.Tests;

/// <summary>
/// [S-16662] [S-16664] WR-73 (owner, 2026-12-11: "in the bluetooth device widget i am not able to select what device it should
/// show. it only shows first one connected but i should be able to select my headphones for example."): the Device line lists
/// every paired device, and a page built before the radios were read is built again when the pass comes.
/// </summary>
public sealed class BluetoothDeviceMenuTests
{
    private const string Headphones = @"Bluetooth#Bluetooth00:11:22:33:44:55-aa:bb:cc:dd:ee:01";
    private const string Keyboard = @"BluetoothLE#BluetoothLE00:11:22:33:44:55-aa:bb:cc:dd:ee:02";

    private static readonly BluetoothSnapshot Paired = new(BluetoothStatus.Ok,
    [
        new("Keychron K3", Keyboard, false, BluetoothDeviceKind.Unknown, null),
        new("WH-1000XM4", Headphones, true, BluetoothDeviceKind.Unknown, 20),
    ]);

    private int _saves;

    /// <summary>The host's passes as a test holds them: the one watch the menu takes, told when the test says.</summary>
    private sealed class Passes : IDisposable
    {
        public Action? Told { get; private set; }

        public int Watches { get; private set; }

        public IDisposable Watch(Action told)
        {
            Told = told;
            Watches++;
            return this;
        }

        public void Dispose() => Told = null;
    }

    private static SettingsChoice Device(WidgetMenuLines menu)
        => menu.Lines.OfType<SettingsChoice>().Single(l => l.Text == BluetoothStr.Bluetooth_Device_Which.Text());

    private WidgetMenuLines Build(BluetoothDeviceConfig config, Func<BluetoothSnapshot> now, Passes passes)
    {
        var menu = new WidgetMenuLines(() => _saves++);
        BluetoothMenu.Lines(menu, config, now, passes.Watch);
        return menu;
    }

    [Fact]
    public void S16664_a_page_built_before_the_first_pass_is_built_again_once_with_every_paired_device()
    {
        var pass = BluetoothSnapshot.Of(BluetoothStatus.Loading);
        var passes = new Passes();
        var config = new BluetoothDeviceConfig();
        var menu = Build(config, () => pass, passes);
        var outdated = 0;
        menu.Outdated += () => outdated++;

        Assert.Equal([BluetoothStr.Bluetooth_Device_First.Text()], Device(menu).Options.Select(o => o.Text));

        // A pass starting (still reading) offers the same: nothing to build again.
        passes.Told!();
        Assert.Equal(0, outdated);

        // The pass comes: the page is built again, once, and lets go of the host.
        pass = Paired;
        passes.Told!();
        Assert.Equal(1, outdated);
        Assert.Null(passes.Told);

        var again = Build(config, () => pass, passes);
        Assert.Equal([BluetoothStr.Bluetooth_Device_First.Text(), "WH-1000XM4", "Keychron K3"], Device(again).Options.Select(o => o.Text));

        // The same pass again changes nothing.
        again.Outdated += () => outdated++;
        passes.Told!();
        Assert.Equal(1, outdated);
    }

    [Fact]
    public void S16664_a_device_chosen_by_name_is_stored_and_shown_not_the_first_connected()
    {
        var config = new BluetoothDeviceConfig();
        var menu = Build(config, () => Paired, new Passes());

        Device(menu).Options.Single(o => o.Text == "Keychron K3").Pick();

        Assert.Equal(Keyboard, config.Device);
        Assert.Equal("Keychron K3", config.DeviceName);
        Assert.Equal(1, _saves);
        Assert.Equal(Keyboard, BluetoothItems.Pick(BluetoothRules.Arrange(Paired.Devices, connectedOnly: false, Strings.Current), config.Device)?.Id);

        // Its page says it: the keyboard dotted.
        Assert.True(Device(Build(config, () => Paired, new Passes())).Options.Single(o => o.Text == "Keychron K3").Holds);
    }

    [Fact]
    public void S16664_the_device_list_checklist_is_built_again_when_the_first_pass_comes()
    {
        var pass = BluetoothSnapshot.Of(BluetoothStatus.Loading);
        var passes = new Passes();
        var menu = new WidgetMenuLines(() => _saves++);
        BluetoothMenu.Lines(menu, new BluetoothConfig(), () => pass, passes.Watch);
        var outdated = 0;
        menu.Outdated += () => outdated++;

        pass = Paired;
        passes.Told!();

        Assert.Equal(1, outdated);
    }
}
