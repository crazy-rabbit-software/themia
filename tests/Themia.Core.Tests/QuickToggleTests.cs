using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// The quick-setting toggle widgets: the decoders of what Windows answers,
/// the look and the tile's state. [S-3903..S-3915] Nothing here touches the machine. Which kinds
/// are toggles, their configs and their names are the module test host's QuickToggleHostTests (the
/// toggles are module projects).
/// </summary>
public class QuickToggleTests
{
    private static readonly DateTimeOffset T0 = new(2026, 10, 12, 9, 0, 0, TimeSpan.Zero);

    // ---- reading and look ----------------------------------------------------------------------

    [Fact]
    public void S3903_only_a_known_unblocked_reading_can_switch()
    {
        Assert.True(ToggleReading.Of(true).CanSwitch);
        Assert.True(ToggleReading.Of(false).CanSwitch);
        Assert.False(ToggleReading.Pending.CanSwitch);
        Assert.False(ToggleReading.Blocked(ToggleBlock.NoHardware).CanSwitch);
        Assert.False(new ToggleReading(true, ToggleBlock.NotNow).CanSwitch);
    }

    [Fact]
    public void S3904_the_look_follows_the_reading_and_a_pending_switch_shows_at_once()
    {
        Assert.Equal(ToggleLook.On, QuickToggleRules.Look(ToggleReading.Of(true)));
        Assert.Equal(ToggleLook.Off, QuickToggleRules.Look(ToggleReading.Of(false)));
        Assert.Equal(ToggleLook.Unknown, QuickToggleRules.Look(ToggleReading.Pending));
        Assert.Equal(ToggleLook.Unavailable, QuickToggleRules.Look(ToggleReading.Blocked(ToggleBlock.NoSwitch)));
        Assert.Equal(ToggleLook.Unavailable, QuickToggleRules.Look(new ToggleReading(true, ToggleBlock.NotNow)));

        var detailed = ToggleReading.Of(true, new ToggleDetail { Level = 0.6 });
        Assert.Equal(ToggleReading.Of(true), QuickToggleRules.Shown(ToggleReading.Of(false), wanted: true));
        Assert.Equal(ToggleReading.Of(false), QuickToggleRules.Shown(detailed, wanted: false));
        Assert.Equal(detailed, QuickToggleRules.Shown(detailed, wanted: true));
        Assert.Equal(detailed, QuickToggleRules.Shown(detailed, wanted: null));

        // [S-23840] A radio that reads nothing for a moment while it switches still shows where it goes.
        Assert.Equal(ToggleReading.Of(true), QuickToggleRules.Shown(ToggleReading.Pending, wanted: true));

        // A switch on its way never hides that the thing went away meanwhile.
        Assert.Equal(ToggleLook.Unavailable, QuickToggleRules.Look(QuickToggleRules.Shown(ToggleReading.Blocked(ToggleBlock.NoHardware), wanted: true)));
    }

    [Fact]
    public void S3904_the_tooltip_names_the_toggle_and_its_state_or_reason()
    {
        Assert.Equal("Wi-Fi: On", QuickToggleRules.Tooltip(Locale.En, QuickToggle.Wifi, ToggleReading.Of(true), ToggleLook.On, refused: false));
        Assert.Equal("Sound: Off", QuickToggleRules.Tooltip(Locale.En, QuickToggle.Sound, ToggleReading.Of(false), ToggleLook.Off, refused: false));
        Assert.Equal(
            "Bluetooth: This PC does not have it",
            QuickToggleRules.Tooltip(Locale.En, QuickToggle.Bluetooth, ToggleReading.Blocked(ToggleBlock.NoHardware), ToggleLook.Unavailable, refused: false));
        Assert.Equal(
            "Night light: Windows did not switch it",
            QuickToggleRules.Tooltip(Locale.En, QuickToggle.NightLight, ToggleReading.Of(false), ToggleLook.Off, refused: true));
    }

    [Fact]
    public void S3903_every_block_but_none_has_a_reason_in_every_language()
    {
        foreach (var locale in Enum.GetValues<Locale>())
        {
            foreach (var block in Enum.GetValues<ToggleBlock>())
            {
                var reason = QuickToggleRules.Reason(locale, block);
                Assert.Equal(block == ToggleBlock.None, reason is null);
            }
        }
    }

    // ---- the tile ------------------------------------------------------------------------------

    // ---- decoders ------------------------------------------------------------------------------

    [Fact]
    public void S3910_airplane_mode_is_the_opposite_of_the_radios_enabled()
    {
        Assert.False(QuickToggleRules.AirplaneFrom(0, 1));
        Assert.True(QuickToggleRules.AirplaneFrom(0, 0));
        Assert.Null(QuickToggleRules.AirplaneFrom(unchecked((int)0x80004005), 1));
    }

    [Fact]
    public void S3911_energy_saver_is_on_in_standard_and_high_savings()
    {
        Assert.False(QuickToggleRules.EnergySaverFrom(0));
        Assert.True(QuickToggleRules.EnergySaverFrom(1));
        Assert.True(QuickToggleRules.EnergySaverFrom(2));
        Assert.Null(QuickToggleRules.EnergySaverFrom(7));
    }

    [Fact]
    public void S3912_rotation_lock_reads_as_windows_own_handler_reads_it()
    {
        Assert.Equal(ToggleReading.Of(false), QuickToggleRules.Rotation(0x0));
        Assert.Equal(ToggleReading.Of(true), QuickToggleRules.Rotation(0x1));
        Assert.Equal(ToggleBlock.NoHardware, QuickToggleRules.Rotation(0x10).Block);
        Assert.Equal(ToggleBlock.NoHardware, QuickToggleRules.Rotation(0x20 | 0x1).Block);
        Assert.Equal(ToggleBlock.NoHardware, QuickToggleRules.Rotation(null).Block);
        Assert.Equal(ToggleBlock.NotNow, QuickToggleRules.Rotation(0x8).Block);
        Assert.Equal(ToggleBlock.NotNow, QuickToggleRules.Rotation(0x40).Block);
        Assert.Equal(ToggleBlock.NotNow, QuickToggleRules.Rotation(0x80).Block);
        Assert.Equal(ToggleBlock.NotNow, QuickToggleRules.Rotation(0x4).Block);

        // AR_SUPPRESSED is the shell's own and does not lock anything.
        Assert.Equal(ToggleReading.Of(false), QuickToggleRules.Rotation(0x2));
    }

    [Fact]
    public void S3913_do_not_disturb_is_on_while_any_profile_but_the_off_one_is_in_force()
    {
        Assert.False(QuickToggleRules.DoNotDisturbOn(QuickToggleRules.QuietOffProfile, QuickToggleRules.QuietOffProfile));
        Assert.True(QuickToggleRules.DoNotDisturbOn(QuickToggleRules.QuietPriorityProfile, QuickToggleRules.QuietOffProfile));
        Assert.True(QuickToggleRules.DoNotDisturbOn("Microsoft.QuietHoursProfile.AlarmsOnly", null));
        Assert.False(QuickToggleRules.DoNotDisturbOn("microsoft.quiethoursprofile.unrestricted", null));
        Assert.False(QuickToggleRules.DoNotDisturbOn(null, null));
    }

    [Fact]
    public void S3914_spatial_sound_is_off_for_no_format_or_guid_null()
    {
        Assert.True(QuickToggleRules.SpatialIsOff(null));
        Assert.True(QuickToggleRules.SpatialIsOff(""));
        Assert.True(QuickToggleRules.SpatialIsOff(QuickToggleRules.SpatialOff));
        Assert.True(QuickToggleRules.SpatialIsOff("not a guid"));
        Assert.False(QuickToggleRules.SpatialIsOff("{B53D940C-B846-4831-9F76-D102B9B725A0}"));
    }

    [Fact]
    public void S3915_a_dword_setting_reads_absent_as_its_default_and_anything_else_as_unknown()
    {
        Assert.True(QuickToggleRules.DwordSetting(null, absent: true));
        Assert.False(QuickToggleRules.DwordSetting(null, absent: false));
        Assert.True(QuickToggleRules.DwordSetting(1, absent: false));
        Assert.False(QuickToggleRules.DwordSetting(0, absent: true));
        Assert.Null(QuickToggleRules.DwordSetting("1", absent: false));
        Assert.Null(QuickToggleRules.DwordSetting(new byte[] { 1 }, absent: false));
    }
}
