using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.DeviceBatteries.Tests;

/// <summary>
/// [S-17620]..[S-17624] The user ticks which devices the list shows and orders them (owner, 2026-12-08: "the widgets like
/// network drives or usb sticks i should be able to select the ones shown"): the hidden ones left out, the user's order first.
/// </summary>
public sealed class DeviceBatteriesChoiceTests
{
    private static readonly Guid A = Guid.Parse("6b1c2d4e-0000-4000-8000-00000000000a");
    private static readonly Guid B = Guid.Parse("6b1c2d4e-0000-4000-8000-00000000000b");
    private static readonly Guid C = Guid.Parse("6b1c2d4e-0000-4000-8000-00000000000c");

    /// <summary>Headset 80, mouse 12, pen 46: lowest first the mouse, the pen, the headset.</summary>
    private static readonly DeviceBatteryReading[] Readings =
    [
        new("bt:headset", "Headset", DeviceKind.Audio, 80, DeviceBatterySource.BluetoothProperty, A),
        new("container:mouse", "Mouse", DeviceKind.Mouse, 12, DeviceBatterySource.DeviceContainer, B),
        new("le:pen", "Pen", DeviceKind.Pen, 46, DeviceBatterySource.GattBatteryService, C),
    ];

    private static List<string> Names(DeviceBatteriesConfig config, IEnumerable<DeviceBatteryReading>? readings = null)
        => [.. DeviceBatteriesRules.Arrange(readings ?? Readings, config.ShowCharging, DeviceBatteriesConfig.MaxDevices, config).Select(r => r.Name)];

    [Fact]
    public void S17622_a_hidden_device_is_left_out_ignoring_case()
    {
        Assert.Equal(["Mouse", "Pen", "Headset"], Names(new DeviceBatteriesConfig()));
        Assert.Equal(["Mouse", "Headset"], Names(new DeviceBatteriesConfig { Hidden = ["LE:PEN"] }));
    }

    [Fact]
    public void S17622_the_users_order_first_every_other_after_lowest_battery_first()
    {
        Assert.Equal(["Headset", "Pen", "Mouse"], Names(new DeviceBatteriesConfig { Order = ["bt:headset", "le:pen"] }));

        // One the order does not name keeps the kind's order after the ordered ones.
        Assert.Equal(["Headset", "Mouse", "Pen"], Names(new DeviceBatteriesConfig { Order = ["bt:headset"] }));
    }

    [Fact]
    public void S17622_an_absent_hidden_device_stays_hidden_when_it_comes_back_and_a_new_one_shows()
    {
        var config = new DeviceBatteriesConfig { Hidden = ["le:pen"], Order = ["le:pen", "container:mouse"] };

        // The pen gone: nothing breaks, the order holds for the rest.
        Assert.Equal(["Mouse", "Headset"], Names(config, Readings.Where(r => r.Id != "le:pen")));

        // The pen back and a watch new: the pen still hidden, the watch shown after the ordered ones by its battery.
        DeviceBatteryReading watch = new("le:watch", "Watch", DeviceKind.Watch, 5, DeviceBatterySource.GattBatteryService);
        Assert.Equal(["Mouse", "Watch", "Headset"], Names(config, [.. Readings, watch]));
    }

    [Fact]
    public void S17622_the_ceiling_counts_the_shown_devices()
    {
        var many = Enumerable.Range(0, 40)
            .Select(i => new DeviceBatteryReading($"d{i:D2}", $"Device {i:D2}", DeviceKind.Unknown, 50, DeviceBatterySource.DeviceContainer, Guid.NewGuid()))
            .ToList();
        var config = new DeviceBatteriesConfig { Hidden = [.. Enumerable.Range(0, 15).Select(i => $"d{i:D2}")] };

        var rows = DeviceBatteriesRules.Arrange(many, true, DeviceBatteriesConfig.MaxDevices, config);
        Assert.Equal(25, rows.Count);
        Assert.Equal("d15", rows[0].Id);
    }

    [Fact]
    public void S17621_the_choice_is_repaired_and_copied_whole()
    {
        var config = new DeviceBatteriesConfig { Hidden = ["bt:a", "", "BT:A"], Order = ["x", "x", " "] };

        Assert.Equal(4, config.Repair().Count);
        Assert.Equal(["bt:a"], config.Hidden);
        Assert.Equal(["x"], config.Order);

        var copy = Assert.IsType<DeviceBatteriesConfig>(config.Clone());
        Assert.Equal(config.Hidden, copy.Hidden);
        Assert.Equal(config.Order, copy.Order);
        Assert.NotSame(config.Hidden, copy.Hidden);
        Assert.NotSame(config.Order, copy.Order);
    }

    [Fact]
    public void S17623_the_menu_offers_every_device_there_now_in_the_lists_order_hidden_ones_too()
    {
        var saves = 0;
        var config = new DeviceBatteriesConfig { Hidden = ["le:pen"], Order = ["bt:headset"] };
        var menu = new WidgetMenuLines(() => saves++);
        DeviceBatteriesMenu.Lines(menu, config, () => new DeviceBatterySnapshot(DeviceBatteryStatus.Ok, Readings), DeviceBatteryList.Watch);

        var shown = menu.Lines.Single(l => l.Text == Str.Items_Shown.Text());
        var items = shown.Children!.OfType<SettingsItem>().ToList();
        Assert.Equal(["Headset", "Mouse", "Pen"], items.Select(i => i.Text));
        Assert.Equal(["bt:headset", "container:mouse", "le:pen"], items.Select(i => i.Key));
        Assert.Equal(DeviceItems.Glyph(DeviceKind.Pen), items[2].Glyph);
        Assert.Equal([Glyphs.Checked, Glyphs.Checked, Glyphs.Unchecked], items.Select(i => i.Tools[0].Glyph));

        // Ticking the pen shows it again; unticking the mouse hides it; each a save.
        items[2].Tools[0].Run!();
        items[1].Tools[0].Run!();
        Assert.Equal(["container:mouse"], config.Hidden);
        Assert.Equal(2, saves);

        // Dragging the pen to the top puts it first, the headset after it.
        items[2].Order!.Move(2, 0);
        Assert.Equal(["le:pen", "bt:headset", "container:mouse"], config.Order);
    }

    [Fact]
    public void S17623_before_the_first_read_the_checklist_says_there_is_none()
    {
        var menu = new WidgetMenuLines(() => { });
        DeviceBatteriesMenu.Lines(menu, new DeviceBatteriesConfig(), () => DeviceBatterySnapshot.Loading, DeviceBatteryList.Watch);

        var shown = menu.Lines.Single(l => l.Text == Str.Items_Shown.Text());
        Assert.DoesNotContain(shown.Children!, l => l is SettingsItem);
    }

    [Fact]
    public void S17624_a_page_built_before_the_first_read_is_built_again_once_when_the_read_comes()
    {
        var batteries = DeviceBatterySnapshot.Loading;
        Action? told = null;
        var menu = new WidgetMenuLines(() => { });
        DeviceBatteriesMenu.Lines(menu, new DeviceBatteriesConfig(), () => batteries, changed =>
        {
            told = changed;
            return DeviceBatteryList.Watch(changed);
        });
        var outdated = 0;
        menu.Outdated += () => outdated++;

        // A read starting offers the same: nothing to build again.
        told!();
        Assert.Equal(0, outdated);

        batteries = new DeviceBatterySnapshot(DeviceBatteryStatus.Ok, Readings);
        told();
        told();
        Assert.Equal(1, outdated);
    }

    [Fact]
    public void S17623_a_nameless_device_is_offered_as_unknown()
    {
        var choices = DeviceBatteriesMenu.Choices(
            new DeviceBatterySnapshot(DeviceBatteryStatus.Ok, [new("le:x", " ", DeviceKind.Unknown, 40, DeviceBatterySource.GattBatteryService)]),
            showCharging: true);

        Assert.Equal(DeviceBatteriesStr.DeviceBatteries_Unknown.Text(), Assert.Single(choices).Name);
    }
}
