using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21760]..[S-21763] The live things a desktop icon stands for: their faces, what they remember and what opens.</summary>
public sealed class DeskThingsTests
{
    private const ulong Gb = 1_000_000_000;

    private static DriveEntry Stick(ulong free = 41 * Gb) => new(@"E:\", VolumeKind.Removable, DriveState.Ready, "Photos", "exFAT", 128 * Gb, free);

    private static DeskThingFace Drive(DeskThing thing, params DriveEntry[] drives) => DeskThings.Drive(Locale.En, thing, drives, read: true);

    private static BluetoothSnapshot Pass(params BluetoothDeviceEntry[] devices) => new(BluetoothStatus.Ok, devices);

    /// <summary>What the list draws the device as, off a pass (<see cref="DeviceRules.Arrange"/>).</summary>
    private static DeskThing Thing(BluetoothDeviceEntry device) => DeskThings.Of(DeviceRules.Arrange([device], connectedOnly: false, string.Empty)[0]);

    private static BluetoothDeviceEntry Device(string name, string id = "one", bool connected = true, int? battery = null)
        => new(name, id, connected, BluetoothDeviceKind.Unknown, battery);

    private static DeviceBatterySnapshot Read(params DeviceBatteryReading[] readings) => new(DeviceBatteryStatus.Ok, readings);

    [Fact]
    public void S21762_a_drive_says_its_free_space_the_longest_wording_first()
    {
        var face = Drive(DeskThings.Of(Locale.En, Stick()), Stick());
        var free = Formatting.Bytes(Locale.En, 41 * Gb);

        Assert.Equal(DeskThingState.Here, face.State);
        Assert.Equal("Photos (E:)", face.Name);
        Assert.Equal([DriveRules.SpaceLine(Locale.En, Stick()), $"{free} free", free], face.Words.Select(w => w.Text));
        Assert.Equal([$"Free: {free} of {Formatting.Bytes(Locale.En, 128 * Gb)}", "Used: 68%"], face.Tip);
        Assert.False(face.Alarm);
        Assert.Equal(87.0 / 128, face.Level!.Value, 6);
        Assert.Equal(ColourRole.Accent, face.LevelRole);
        Assert.Equal(@"E:\", face.Picture.Drive!.Root);
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21762_sizes_percents_and_reasons_are_the_texts_the_cards_and_lists_write(Locale locale)
    {
        var (stick, full) = (Stick(), Stick(free: 4 * Gb));
        Assert.Contains(Formatting.Bytes(locale, stick.Free), DeskThings.Drive(locale, DeskThings.Of(locale, stick), [stick], read: true).Words[^1].Text, StringComparison.Ordinal);
        var almost = DeskThings.Drive(locale, DeskThings.Of(locale, full), [full], read: true);
        Assert.Contains(Formatting.Bytes(locale, full.Free), almost.Fact, StringComparison.Ordinal);
        Assert.Contains(Formatting.Percent(locale, full.UsedFraction!.Value), almost.Tip[1], StringComparison.Ordinal);

        foreach (var state in new[] { DriveState.Missing, DriveState.Disconnected, DriveState.NoMedia, DriveState.Pending })
        {
            var drive = stick with { State = state, Total = 0, Free = 0 };
            Assert.Equal(DriveRules.SpaceLine(locale, drive), DeskThings.Drive(locale, DeskThings.Of(locale, stick), [drive], read: true).Fact);
        }

        var device = Device("Headphones", battery: 18);
        var words = DeskThings.Bluetooth(locale, Thing(device), Pass(device)).Words;
        Assert.Equal(LocaleFormat.Percent(locale, 18), words[^1].Text);
        Assert.Equal(Formatting.Percent(locale, 0.18), words[^1].Text);
        Assert.Contains(words[^1].Text, words[0].Text, StringComparison.Ordinal);
    }

    [Fact]
    public void S21762_a_nearly_full_drive_is_critical_as_its_card()
    {
        var full = Stick(free: 4 * Gb);
        var face = Drive(DeskThings.Of(Locale.En, full), full);

        Assert.Equal(DriveRules.Role(full), face.LevelRole);
        Assert.Equal(ColourRole.Critical, face.LevelRole);
        Assert.True(face.Alarm);
        Assert.StartsWith("Only ", face.Fact, StringComparison.Ordinal);
        Assert.All(face.Words.Where(w => !w.Bare), w => Assert.EndsWith(" free", w.Text, StringComparison.Ordinal));
        Assert.Equal(["Full"], Drive(DeskThings.Of(Locale.En, full), full with { Free = 0 }).Words.Select(w => w.Text));
    }

    [Theory]
    [InlineData(31, ColourRole.Accent, false)]
    [InlineData(30, ColourRole.Caution, false)]
    [InlineData(11, ColourRole.Caution, false)]
    [InlineData(10, ColourRole.Critical, true)]
    public void S21762_a_drives_level_and_words_turn_at_its_cards_thresholds(int freePercent, ColourRole role, bool alarm)
    {
        var drive = Stick() with { Total = 100 * Gb, Free = (ulong)freePercent * Gb };
        var face = Drive(DeskThings.Of(Locale.En, drive), drive);

        Assert.Equal((role, alarm), (face.LevelRole, face.Alarm));
    }

    [Fact]
    public void S21762_a_pulled_stick_keeps_its_name_and_picture_and_says_why()
    {
        var face = Drive(DeskThings.Of(Locale.En, Stick()));

        Assert.Equal(DeskThingState.Away, face.State);
        Assert.Equal("Photos (E:)", face.Name);
        Assert.Equal(["Not connected", "Away"], face.Words.Select(w => w.Text));
        Assert.True(face.Faded);
        Assert.Null(face.Level);
        Assert.Equal(DriveStockIcon.Removable, DriveRules.StockIcon(face.Picture.Drive!));
    }

    [Fact]
    public void S23773_an_external_disk_away_and_a_share_out_of_reach_fade_alike()
    {
        var disk = new DriveEntry(@"F:\", VolumeKind.Fixed, DriveState.Ready, "Backup", Total: Gb, Free: Gb, Hotplug: true);
        var share = new DriveEntry(@"Z:\", VolumeKind.Network, DriveState.Ready, Total: Gb, Free: Gb, Share: @"\\nas\media");

        Assert.Equal("Not connected", Drive(DeskThings.Of(Locale.En, disk)).Fact);
        var gone = Drive(DeskThings.Of(Locale.En, share));
        Assert.Equal("Disconnected", gone.Fact);

        Assert.True(gone.Faded);
        Assert.Equal(DriveStockIcon.NetworkDisconnected, DriveRules.StockIcon(gone.Picture.Drive!));
    }

    [Fact]
    public void S23771_a_drive_is_busy_from_a_megabyte_a_second_and_a_stick_can_be_taken_out()
    {
        var stick = Drive(DeskThings.Of(Locale.En, Stick()), Stick());
        Assert.Equal(Glyphs.Eject, stick.Tile.Mark);
        Assert.Null(Drive(DeskThings.Of(Locale.En, Stick()), Stick() with { Kind = VolumeKind.Fixed }).Tile.Mark);

        Assert.False(DeskThings.Working(stick, null).Tile.Busy);
        Assert.False(DeskThings.Working(stick, new DiskRates(300_000, 300_000)).Tile.Busy);
        Assert.True(DeskThings.Working(stick, new DiskRates(600_000, 600_000)).Tile.Busy);
        Assert.False(DeskThings.Working(Drive(DeskThings.Of(Locale.En, Stick())), new DiskRates(9e6, 0)).Tile.Busy);
        Assert.False(stick.SameAs(stick with { Shows = stick.Tile with { Busy = true } }));
    }

    [Fact]
    public void S21762_nothing_is_claimed_before_the_first_walk()
    {
        var face = DeskThings.Drive(Locale.En, DeskThings.Of(Locale.En, Stick()), [], read: false);

        Assert.Equal(DeskThingState.Reading, face.State);
        Assert.Empty(face.Words);
    }

    [Fact]
    public void S21762_a_device_at_twelve_percent_is_critical()
    {
        var device = Device("Headphones", battery: 12);
        var face = DeskThings.Bluetooth(Locale.En, Thing(device), Pass(device));

        Assert.Equal(["Battery low, 12%", "Low, 12%", "12%"], face.Words.Select(w => w.Text));
        Assert.True(face.Alarm);
        Assert.Equal(0.12, face.Level!.Value, 6);
        Assert.Equal(ColourRole.Critical, face.LevelRole);
        Assert.Equal(DeviceItems.Glyph(DeviceKind.Audio), face.Picture.Glyph);
    }

    [Fact]
    public void S21762_a_device_without_a_reading_says_connected_and_has_no_level()
    {
        var device = Device("Desk keyboard");
        var face = DeskThings.Bluetooth(Locale.En, Thing(device), Pass(device));

        Assert.Equal(DeskThingState.Here, face.State);
        Assert.Equal("Connected", face.Fact);
        Assert.Null(face.Level);
    }

    [Fact]
    public void S21762_a_device_away_or_paired_no_more_is_not_connected_under_its_last_name()
    {
        var thing = Thing(Device("Headphones"));
        foreach (var pass in new[] { Pass(Device("Headphones", connected: false)), Pass() })
        {
            var face = DeskThings.Bluetooth(Locale.En, thing, pass);

            Assert.Equal((DeskThingState.Away, "Headphones", "Not connected"), (face.State, face.Name, face.Fact));
            Assert.Equal(DeviceItems.Glyph(DeviceKind.Audio), face.Picture.Glyph);
        }

        Assert.Equal("Bluetooth off", DeskThings.Bluetooth(Locale.En, thing, BluetoothSnapshot.Of(BluetoothStatus.RadioOff)).Fact);
        Assert.Equal(DeskThingState.Unread, DeskThings.Bluetooth(Locale.En, thing, BluetoothSnapshot.Of(BluetoothStatus.Failed)).State);
    }

    [Fact]
    public void S21762_a_failed_read_keeps_the_last_figure_dimmed_and_says_why()
    {
        var device = Device("Headphones", battery: 12);
        var thing = Thing(device);
        var last = DeskThings.Bluetooth(Locale.En, thing, Pass(device));
        var failed = DeskThings.Bluetooth(Locale.En, thing, BluetoothSnapshot.Of(BluetoothStatus.Failed));

        var kept = DeskThings.Kept(failed, last);
        Assert.Equal((true, last.Level, true), (kept.Dim, kept.Level, kept.Alarm));
        Assert.Equal(last.Words, kept.Words);
        Assert.Equal([.. last.Tip, "Could not be read now"], kept.Tip);

        // Failing on, it stays as it is; read again, or off, it is what the read says.
        Assert.True(DeskThings.Kept(failed, kept).SameAs(kept));
        Assert.True(DeskThings.Kept(last, kept).SameAs(last));
        var off = DeskThings.Bluetooth(Locale.En, thing, BluetoothSnapshot.Of(BluetoothStatus.RadioOff));
        Assert.Same(off, DeskThings.Kept(off, kept));

        // With no figure before, nothing is said but why, in the tip.
        Assert.Empty(DeskThings.Kept(failed, null).Words);
        Assert.Empty(DeskThings.Kept(failed, off).Words);
        Assert.Equal(["Could not be read now"], failed.Tip);
        Assert.Equal(["Not allowed"], DeskThings.Bluetooth(Locale.En, thing, BluetoothSnapshot.Of(BluetoothStatus.PermissionDenied)).Tip);
    }

    [Fact]
    public void S21762_a_failed_battery_read_keeps_the_last_figure_too()
    {
        var reading = new DeviceBatteryReading("hid-1", "Controller", DeviceKind.Gamepad, 55, DeviceBatterySource.GameController);
        var thing = DeskThings.Of([reading], "hid-1")!;
        var last = DeskThings.Battery(Locale.En, thing, Read(reading));

        Assert.True(DeskThings.Kept(DeskThings.Battery(Locale.En, thing, new(DeviceBatteryStatus.Failed, [])), last) is { Dim: true, Fact: "Battery 55%" });
        Assert.False(DeskThings.Kept(DeskThings.Battery(Locale.En, thing, DeviceBatterySnapshot.Loading), last).Dim);
    }

    [Fact]
    public void S21760_a_device_of_two_radios_is_found_by_either_entry()
    {
        var classic = Device("Headphones", "classic", connected: false);
        var le = Device("Headphones", "le", battery: 70);

        Assert.Equal("Battery 70%", DeskThings.Bluetooth(Locale.En, Thing(classic), Pass(classic, le)).Fact);
        Assert.Equal("Battery 70%", DeskThings.Bluetooth(Locale.En, Thing(le), Pass(classic, le)).Fact);
    }

    [Fact]
    public void S21760_a_battery_device_is_known_by_its_container()
    {
        var container = Guid.NewGuid();
        var first = new DeviceBatteryReading("hid-1", "Controller", DeviceKind.Gamepad, 55, DeviceBatterySource.GameController, container);
        var thing = DeskThings.Of([first], "hid-1")!;

        // Connected again, its reading has another id.
        Assert.Equal("Battery 55%", DeskThings.Battery(Locale.En, thing, Read(first with { Id = "hid-2" })).Fact);
        Assert.Equal("Not connected", DeskThings.Battery(Locale.En, thing, Read()).Fact);
        Assert.Null(DeskThings.Of([first], "gone"));
    }

    [Fact]
    public void S21761_what_a_thing_is_called_is_remembered_once()
    {
        var thing = DeskThings.Of(Locale.En, Stick());
        var renamed = Stick() with { Label = "Holiday" };
        var face = Drive(thing, renamed);

        Assert.True(DeskThings.Remember(thing, face, null));
        Assert.False(DeskThings.Remember(thing, face, null));
        Assert.Equal("Holiday (E:)", thing.Name);
        Assert.False(DeskThings.Remember(thing, Drive(thing), null));
        Assert.Equal(("Holiday (E:)", VolumeKind.Removable), (thing.Name, thing.Volume));
    }

    [Fact]
    public void S21777_a_thing_nothing_watches_yet_has_the_picture_it_is_remembered_by()
    {
        var stick = new DeskThing { Kind = DeskThingKind.Drive, Id = @"E:\", Volume = VolumeKind.Removable };
        var share = new DeskThing { Kind = DeskThingKind.Drive, Id = @"Z:\", Volume = VolumeKind.Network };
        var mouse = new DeskThing { Kind = DeskThingKind.Bluetooth, Id = "mouse", Device = DeviceKind.Mouse };

        Assert.Equal(DriveStockIcon.Removable, DriveRules.StockIcon(DeskThings.Remembered(stick).Drive!));
        Assert.Equal(DriveStockIcon.Network, DriveRules.StockIcon(DeskThings.Remembered(share).Drive!));
        Assert.Equal(DeviceKind.Mouse, DeskThings.Remembered(mouse).Device);
        mouse.Picture = DeviceKind.Audio;
        Assert.Equal(DeviceKind.Audio, DeskThings.Remembered(mouse).Device);
        Assert.Null(DeskThings.Remembered(new DeskThing { Kind = DeskThingKind.Battery }).Device);
    }

    [Fact]
    public void S21761_a_name_is_one_line_of_at_most_sixty_four()
    {
        var sixty = new string('n', 60);
        Assert.Equal(sixty, DeskThings.Of(Device(sixty)).Name);
        Assert.Equal(DeviceRules.MaxName, DeskThings.Of(Device(new string('n', 90))).Name.Length);
        Assert.Equal("a b", DeskThings.Of(Device("a\r\n b")).Name);
    }

    [Fact]
    public void S21762_a_read_that_only_counted_other_bytes_keeps_the_picture()
    {
        var thing = DeskThings.Of(Locale.En, Stick());
        var (a, b) = (Drive(thing, Stick()), Drive(thing, Stick(free: 30 * Gb)));

        Assert.False(b.SameAs(a));
        Assert.Equal(a.Picture.Key, b.Picture.Key);
        Assert.True(a.SameAs(Drive(thing, Stick())));
    }

    [Fact]
    public void S21762_a_charging_controller_says_so_and_never_warns()
    {
        var reading = new DeviceBatteryReading("pad", "Controller", DeviceKind.Gamepad, 12, DeviceBatterySource.GameController, Charging: true);
        var face = DeskThings.Battery(Locale.En, DeskThings.Of([reading], "pad")!, Read(reading));

        Assert.Equal([new("Charging, 12%", "Charging, 100%"), new("12%", "100%", Bolt: true)], face.Words);
        Assert.False(face.Alarm);
        Assert.Equal(["Battery: 12%, charging", "State: Connected"], face.Tip);
    }

    [Fact]
    public void S21764_a_chosen_picture_wins_over_what_the_list_says_and_is_never_forgotten()
    {
        var device = Device("Headphones", battery: 80);
        var thing = Thing(device);
        thing.Picture = DeviceKind.Watch;

        Assert.Equal(DeviceKind.Watch, DeskThings.Bluetooth(Locale.En, thing, Pass(device)).Picture.Device);
        Assert.Equal(DeviceKind.Watch, DeskThings.Bluetooth(Locale.En, thing, Pass()).Picture.Device);
        Assert.Equal(DeviceKind.Watch, thing.Clone().Picture);

        // What it is, is still what the list says: Automatic goes back to it.
        thing.Picture = null;
        Assert.Equal(DeviceKind.Audio, DeskThings.Bluetooth(Locale.En, thing, Pass()).Picture.Device);
    }

    [Theory]
    [InlineData(99)]
    [InlineData(100)]
    [InlineData(21)]
    public void S21765_a_batterys_wording_never_changes_while_it_runs_down(int percent)
    {
        var device = Device("Headphones", battery: percent);
        var words = DeskThings.Bluetooth(Locale.En, Thing(device), Pass(device)).Words;

        // Room for "Battery 99%" and not for "Battery 100%": the short form at every figure.
        Assert.Equal($"{percent}%", DeskThings.Fit(words, "Battery 99%".Length, w => w.Measure.Length).Text);
        Assert.Equal($"Battery {percent}%", DeskThings.Fit(words, "Battery 100%".Length, w => w.Measure.Length).Text);
    }

    [Fact]
    public void S21765_a_name_gives_way_and_a_drive_never_loses_its_letter()
    {
        var drive = DeskThings.Of(Locale.En, Stick());
        Assert.Equal(["Photos (E:)", "Photos E:", "E: Photos"], DeskThings.Names(drive, "Photos (E:)"));
        Assert.Equal(["E:"], DeskThings.Names(drive, "E:"));

        var share = new DriveEntry(@"Z:\", VolumeKind.Network, DriveState.Ready, Total: Gb, Free: Gb, Share: @"\\nas\media");
        Assert.Equal([DriveRules.Title(Locale.En, share), "media (Z:)", "Z:"], DeskThings.Names(DeskThings.Of(Locale.En, share), DriveRules.Title(Locale.En, share)));
        Assert.Equal(["(old) (E:)", "E:"], DeskThings.Names(drive, "(old) (E:)"));

        var device = Thing(Device("Surface Slim Pen 2"));
        Assert.Equal(["Surface Slim Pen 2", "Slim Pen 2"], DeskThings.Names(device, "Surface Slim Pen 2"));
        Assert.Equal(["Xbox Wireless Controller"], DeskThings.Names(device, "Xbox Wireless Controller"));
        Assert.Equal(["Surface"], DeskThings.Names(device, "Surface"));
        Assert.Equal("E: Photos", DeskThings.Fit(DeskThings.Names(drive, "Photos (E:)"), 3, n => n.Length));
    }

    [Fact]
    public void S21763_a_drive_opens_its_root_a_device_the_devices_page()
    {
        Assert.Equal(@"E:\", DeskThings.Target(DeskThings.Of(Locale.En, Stick())));
        Assert.Equal("ms-settings:bluetooth", DeskThings.Target(DeskThings.Of(Device("Headphones"))));
        Assert.Equal(string.Empty, DeskThings.Target(new DeskThing()));
        Assert.True(LaunchTargets.Classify(@"E:\").IsValid);
        Assert.True(LaunchTargets.Classify(DeskThings.DevicesPage).IsValid);
    }

    [Fact]
    public void S21763_a_drive_that_is_away_says_at_the_click_why_it_did_not_open()
    {
        Assert.Equal("Holiday did not open: Not connected", DeskThings.NotOpened(Locale.En, DeskThings.Of(Locale.En, Stick()), "Holiday"));
        var share = new DriveEntry(@"Z:\", VolumeKind.Network, DriveState.Ready, Total: Gb, Free: Gb, Share: @"\\nas\media");
        Assert.Equal("Media did not open: Disconnected", DeskThings.NotOpened(Locale.En, DeskThings.Of(Locale.En, share), "Media"));

        // Windows' devices page opens for one that is away too.
        Assert.Null(DeskThings.NotOpened(Locale.En, Thing(Device("Headphones")), "Headphones"));
    }

    [Fact]
    public void S21763_only_a_removable_drive_that_is_there_ejects()
    {
        Assert.True(DeskThings.CanEject(@"E:\", [Stick()]));
        Assert.False(DeskThings.CanEject(@"E:\", []));
        Assert.False(DeskThings.CanEject(@"C:\", [new DriveEntry(@"C:\", VolumeKind.Fixed, DriveState.Ready)]));
    }

    [Fact]
    public void S21760_an_unusable_id_is_no_choice_and_an_unknown_kind_no_thing()
    {
        var notes = new List<string>();
        var bad = new DeskThing { Id = @"\\server\share", Name = "x" };
        Assert.True(bad.Repair(notes));
        Assert.False(bad.Chosen);
        Assert.NotEmpty(notes);

        Assert.False(new DeskThing { Kind = (DeskThingKind)99, Id = @"E:\" }.Repair(notes));

        notes.Clear();
        Assert.True(DeskThings.Of(Locale.En, Stick()).Repair(notes));
        Assert.Empty(notes);
    }
}
