using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21042]..[S-21049] What a quick toggle's card says beside its name, toggle by toggle, and how long a refusal is said.</summary>
public sealed class QuickToggleFactsTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 14, 9, 30, 0, TimeSpan.FromHours(2));

    private static CardFacts On(QuickToggle toggle, ToggleDetail? detail = null, ToggleFeeds? feeds = null)
        => QuickToggleFacts.Of(Locale.En, toggle, ToggleReading.Of(true, detail), ToggleLook.On, false, feeds ?? ToggleFeeds.None, Now);

    private static CardFacts Off(QuickToggle toggle, ToggleDetail? detail = null, ToggleFeeds? feeds = null)
        => QuickToggleFacts.Of(Locale.En, toggle, ToggleReading.Of(false, detail), ToggleLook.Off, false, feeds ?? ToggleFeeds.None, Now);

    private static InterfaceRate Adapter(string id, AdapterMedium medium, double down = 0, long moved = 0, long link = 0) => new(id, id, down, 0, moved, 0, medium, LinkBitsPerSecond: link);

    private static ToggleFeeds Network(params InterfaceRate[] adapters) => new(new ThroughputSample(9e9, 9e9, adapters, 0, 0));

    [Fact]
    public void S21042_no_toggle_ever_says_on_or_off()
    {
        foreach (var toggle in QuickToggleRules.All)
        {
            foreach (var facts in new[] { On(toggle), Off(toggle) })
            {
                Assert.DoesNotContain(facts.Short, new[] { "On", "Off", "--" });
                Assert.DoesNotContain(facts.Long, new[] { "On", "Off", "--" });
            }
        }
    }

    [Fact]
    public void S21044_wifi_says_its_own_adapters_link_and_traffic_never_the_sum()
    {
        var facts = On(QuickToggle.Wifi, feeds: Network(
            Adapter("cable", AdapterMedium.Ethernet, down: 5e6, moved: 900, link: 10_000_000_000),
            Adapter("direct", AdapterMedium.Wireless),
            Adapter("wifi", AdapterMedium.Wireless, down: 3.4 * 1024 * 1024, moved: 100, link: 866_700_000)));

        Assert.Equal(("Connected", "Connected, 866.7 Mbps"), (facts.Short, facts.Long));
        Assert.Equal([("Link speed", "866.7 Mbps"), ("Download", "3.4 MB/s"), ("Upload", "0 B/s")], facts.Rows.Select(r => (r.Name, r.Values[0].Text)));
        Assert.Equal(1, facts.Said);
    }

    [Fact]
    public void S21044_wifi_on_without_a_network_is_not_connected_and_not_read_yet_says_nothing()
    {
        Assert.Equal("Not connected", On(QuickToggle.Wifi, feeds: Network(Adapter("cable", AdapterMedium.Ethernet, link: 1))).Short);
        Assert.Same(CardFacts.None, On(QuickToggle.Wifi));
        Assert.Same(CardFacts.None, Off(QuickToggle.Wifi, feeds: Network(Adapter("wifi", AdapterMedium.Wireless))));

        // A link Windows does not report is not said.
        var noLink = On(QuickToggle.Wifi, feeds: Network(Adapter("wifi", AdapterMedium.Wireless)));
        Assert.Equal(("Connected", 2), (noLink.Long, noLink.Rows.Count));
        Assert.Equal(0, noLink.Said);
    }

    [Fact]
    public void S21045_bluetooth_counts_each_device_once_and_lists_the_batteries_lowest_first()
    {
        var devices = new BluetoothSnapshot(BluetoothStatus.Ok,
        [
            new("Headphones", "classic", true, BluetoothDeviceKind.Audio, null),
            new("headphones ", "le", false, BluetoothDeviceKind.Audio, 80),
            new("Pen", "pen", true, BluetoothDeviceKind.Pen, 18),
            new("Mouse", "mouse", true, BluetoothDeviceKind.Mouse, 20),
            new("Speaker", "speaker", true, BluetoothDeviceKind.Audio, null),
            new("Phone", "phone", false, BluetoothDeviceKind.Phone, 5),
        ]);
        var facts = On(QuickToggle.Bluetooth, feeds: new ToggleFeeds(Bluetooth: devices));

        Assert.Equal(("4 connected", "4 connected, lowest 18%"), (facts.Short, facts.Long));
        Assert.True(facts.RowsSay);
        Assert.Equal([("Pen", 0.18, ColourRole.Caution), ("Mouse", 0.2, ColourRole.Accent), ("Headphones", 0.8, ColourRole.Accent)], facts.Rows.Select(r => (r.Name, r.Share!.Value, r.BarRole)));

        Assert.Equal("Not connected", On(QuickToggle.Bluetooth, feeds: new ToggleFeeds(Bluetooth: new(BluetoothStatus.Ok, []))).Short);
        Assert.Same(CardFacts.None, On(QuickToggle.Bluetooth, feeds: new ToggleFeeds(Bluetooth: BluetoothSnapshot.Of(BluetoothStatus.Loading))));

        // Nameless devices are not one device.
        Assert.Equal(2, BluetoothReadings.Connected([new("", "a", true, BluetoothDeviceKind.Unknown, null), new(" ", "b", true, BluetoothDeviceKind.Unknown, null)]).Count);
    }

    [Fact]
    public void S21056_with_nothing_connected_each_radio_says_it_shorter_in_its_own_words()
    {
        Assert.Equal(["Not connected", "No network"], On(QuickToggle.Wifi, feeds: Network()).Words.Select(w => w.Text));
        Assert.Equal(["Not connected", "No device"], On(QuickToggle.Bluetooth, feeds: new ToggleFeeds(Bluetooth: new(BluetoothStatus.Ok, []))).Words.Select(w => w.Text));
    }

    [Fact]
    public void S21046_energy_saver_says_the_charge_on_and_off_and_nothing_without_a_battery()
    {
        var battery = new ToggleFeeds(Battery: new BatteryPower(true, 78, false, false, TimeSpan.FromMinutes(221)));
        Assert.Equal(("78% left", "High savings, 78% left"), (On(QuickToggle.EnergySaver, new() { HighSavings = true }, battery).Short, On(QuickToggle.EnergySaver, new() { HighSavings = true }, battery).Long));
        Assert.Equal("78% left", On(QuickToggle.EnergySaver, feeds: battery).Long);
        Assert.Equal([("Time left", "3h 41m")], Off(QuickToggle.EnergySaver, feeds: battery).Rows.Select(r => (r.Name, r.Values[0].Text)));

        // Plugged in, Windows estimates no time: no row.
        Assert.Empty(On(QuickToggle.EnergySaver, feeds: new ToggleFeeds(Battery: new BatteryPower(true, 100, true, false, null))).Rows);
        Assert.Same(CardFacts.None, On(QuickToggle.EnergySaver, new() { HighSavings = true }, new ToggleFeeds(Battery: new BatteryPower(false, null, true, false, null))));
        Assert.True(QuickToggleRules.IsHighSavings(2));
        Assert.False(QuickToggleRules.IsHighSavings(1));
    }

    [Fact]
    public void S21046_night_light_says_the_time_it_went_on_within_a_day_and_the_day_before_that()
    {
        string Since(DateTimeOffset? since) => On(QuickToggle.NightLight, new() { Since = since }).Short;

        Assert.Equal("Since " + LocaleFormat.Time(Locale.En, new TimeOnly(7, 30)), Since(new DateTimeOffset(2026, 10, 14, 5, 30, 0, TimeSpan.Zero)));
        Assert.Equal("Since " + LocaleFormat.Date(Locale.En, new DateOnly(2026, 10, 12), DateStyle.MonthDayShort), Since(Now.AddDays(-2)));
        Assert.Equal(string.Empty, Since(Now.AddMinutes(5)));
        Assert.Equal(string.Empty, Since(null));

        Assert.Equal(Now, QuickToggleRules.Changed((ulong)Now.ToFileTime()));
        Assert.Null(QuickToggleRules.Changed(0));
        Assert.Null(QuickToggleRules.Changed(ulong.MaxValue));
        Assert.Null(QuickToggleRules.Changed(long.MaxValue));
    }

    [Fact]
    public void S21046_do_not_disturb_says_which_of_windows_own_profiles_is_on()
    {
        Assert.Equal(("Priority only", "Priority notifications only"), (On(QuickToggle.DoNotDisturb, new() { Quiet = QuietKind.Priority }).Short, On(QuickToggle.DoNotDisturb, new() { Quiet = QuietKind.Priority }).Long));
        Assert.Equal("Alarms only", On(QuickToggle.DoNotDisturb, new() { Quiet = QuietKind.Alarms }).Short);
        Assert.Same(CardFacts.None, On(QuickToggle.DoNotDisturb, new() { Quiet = QuietKind.Other }));

        Assert.Equal(QuietKind.Priority, QuickToggleRules.Quiet("microsoft.quiethoursprofile.priorityonly"));
        Assert.Equal(QuietKind.Alarms, QuickToggleRules.Quiet(QuickToggleRules.QuietAlarmsProfile));
        Assert.Equal(QuietKind.Other, QuickToggleRules.Quiet(null));
    }

    [Fact]
    public void S21046_sound_says_the_level_and_the_output_and_that_it_is_muted()
    {
        var speakers = new ToggleDetail { Level = 0.62, Device = "Speakers" };
        Assert.Equal(("At 62%", "Speakers at 62%"), (On(QuickToggle.Sound, speakers).Short, On(QuickToggle.Sound, speakers).Long));
        Assert.Equal(("Muted", "Speakers muted"), (Off(QuickToggle.Sound, speakers).Short, Off(QuickToggle.Sound, speakers).Long));
        Assert.Equal("At 62%", On(QuickToggle.Sound, new() { Level = 0.62, Device = string.Empty }).Long);
        Assert.Equal("Muted", Off(QuickToggle.Sound).Long);
    }

    [Fact]
    public void S21046_the_toggles_whose_fact_follows_from_the_state()
    {
        Assert.Equal(("No wireless", "Every radio is off"), (On(QuickToggle.AirplaneMode).Short, On(QuickToggle.AirplaneMode).Long));
        Assert.Equal(("Not heard", "No app can hear you"), (Off(QuickToggle.Microphone).Short, Off(QuickToggle.Microphone).Long));
        Assert.Equal((string.Empty, "Apps can hear you"), (On(QuickToggle.Microphone).Short, On(QuickToggle.Microphone).Long));
        Assert.Equal("Windows Sonic", On(QuickToggle.SpatialSound, new() { Format = "Windows Sonic" }).Short);
        foreach (var toggle in new[] { QuickToggle.RotationLock, QuickToggle.MonoAudio, QuickToggle.ColorFilters, QuickToggle.GameMode })
        {
            Assert.Equal(string.Empty, On(toggle).Short);
            Assert.NotEqual(string.Empty, On(toggle).Long);
            Assert.Same(CardFacts.None, Off(toggle));
        }
    }

    [Fact]
    public void S21046_a_state_with_something_in_the_way_says_that_before_any_fact()
    {
        CardFacts Of(ToggleReading reading, ToggleLook look, bool refused = false) => QuickToggleFacts.Of(Locale.En, QuickToggle.AirplaneMode, reading, look, refused, ToggleFeeds.None, Now);

        Assert.Equal(("Checking", "Checking with Windows"), (Of(ToggleReading.Pending, ToggleLook.Unknown).Short, Of(ToggleReading.Pending, ToggleLook.Unknown).Long));
        Assert.Equal(("Not switched", "Windows did not switch it"), (Of(ToggleReading.Of(true), ToggleLook.On, true).Short, Of(ToggleReading.Of(true), ToggleLook.On, true).Long));

        foreach (var block in Enum.GetValues<ToggleBlock>().Where(b => b is not ToggleBlock.None and not ToggleBlock.Reading))
        {
            var facts = Of(ToggleReading.Blocked(block), ToggleLook.Unavailable);
            Assert.NotEqual(string.Empty, facts.Short);
            Assert.Equal(QuickToggleRules.Reason(Locale.En, block), facts.Long);

            // Never a wording that reads as the ordinary off state.
            Assert.All(facts.Words.Skip(1), w => Assert.False(w.Text.EndsWith(" off", StringComparison.OrdinalIgnoreCase), w.Text));
        }

        Assert.Equal(["Turned off by Windows or your organization", "Blocked by Windows", "Set by Windows", "Blocked"], Of(ToggleReading.Blocked(ToggleBlock.TurnedOff), ToggleLook.Unavailable).Words.Select(w => w.Text));
    }

    [Fact]
    public void S21043_a_click_on_its_way_never_shows_the_other_states_detail()
    {
        // Read off with a level, shown on: the level is the muted output's no more than it is the new one's.
        var facts = QuickToggleFacts.Of(Locale.En, QuickToggle.NightLight, ToggleReading.Of(false, new() { Since = Now.AddHours(-1) }), ToggleLook.On, false, ToggleFeeds.None, Now);
        Assert.Same(CardFacts.None, facts);
        Assert.NotEqual(ToggleReading.Of(true, new() { Level = 0.5 }), ToggleReading.Of(true, new() { Level = 0.6 }));
        Assert.Equal(ToggleReading.Of(true, new() { Level = 0.5 }), ToggleReading.Of(true, new() { Level = 0.5 }));
    }

    [Fact]
    public void S21047_a_short_name_is_a_languages_own_or_none()
    {
        Assert.Equal("Quiet", QuickToggleFacts.ShortName(Locale.En, QuickToggle.DoNotDisturb));
        Assert.Equal("Ruhe", QuickToggleFacts.ShortName(Locale.De, QuickToggle.DoNotDisturb));
        Assert.Null(QuickToggleFacts.ShortName(Locale.Fr, QuickToggle.DoNotDisturb));
        Assert.Null(QuickToggleFacts.ShortName(Locale.En, QuickToggle.Wifi));
    }

    [Fact]
    public void S21044_only_a_toggle_whose_facts_another_feed_has_asks_for_one_and_only_in_the_state_that_shows_it()
    {
        Assert.Equal(ToggleFeed.Network, QuickToggleFacts.Feed(QuickToggle.Wifi, ToggleLook.On));
        Assert.Equal(ToggleFeed.None, QuickToggleFacts.Feed(QuickToggle.Wifi, ToggleLook.Off));
        Assert.Equal(ToggleFeed.Battery, QuickToggleFacts.Feed(QuickToggle.EnergySaver, ToggleLook.Off));
        Assert.All(QuickToggleRules.All, t => Assert.Equal(ToggleFeed.None, QuickToggleFacts.Feed(t, ToggleLook.Unavailable)));
    }

    [Fact]
    public void S21049_a_refusal_is_said_until_the_next_reading_or_for_ten_seconds()
    {
        ToggleGate Refused()
        {
            var gate = new ToggleGate();
            gate.Press(ToggleReading.Of(false), Now);
            gate.Settled(succeeded: false, Now);
            return gate;
        }

        var gate = Refused();
        Assert.False(gate.Calm(Now.AddSeconds(9)));
        Assert.True(gate.Refused);
        Assert.True(gate.Calm(Now.AddSeconds(10)));
        Assert.False(gate.Refused);

        // A clock set back does not hold it for ever; a reading that says nothing does not end it.
        Assert.True(Refused().Calm(Now.AddMinutes(-1)));
        gate = Refused();
        gate.Read(ToggleReading.Pending);
        Assert.True(gate.Refused);
        gate.Read(ToggleReading.Of(false));
        Assert.False(gate.Refused);
    }
}
