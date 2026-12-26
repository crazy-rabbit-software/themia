using Themia.Core.Desktop;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24069]..[S-24071] Quick settings and power actions as desktop icons.</summary>
public sealed class DeskSwitchTests
{
    private static DeskIcon Icon(DeskThing thing, string id = "one") => DeskIcon.Of(new DeskIconFake { ItemId = id, Thing = thing }, _ => false);

    [Fact]
    public void S24069_every_quick_setting_is_a_thing_with_a_page_that_survives_its_load()
        => Assert.All(QuickToggleRules.All, toggle =>
        {
            var thing = DeskThings.Of(Locale.En, toggle);
            Assert.True(thing.Repair([]));
            Assert.Equal(toggle, QuickToggleRules.OfKey(thing.Id));
            Assert.StartsWith("ms-settings:", DeskThings.Target(thing), StringComparison.Ordinal);
            Assert.Equal(DeskThings.Toggle(Locale.En, thing, ToggleReading.Of(true), false).Picture, DeskThings.Remembered(thing));
        });

    [Fact]
    public void S24069_a_setting_is_lit_while_on_and_says_why_it_cannot_be_switched()
    {
        var mic = DeskThings.Of(Locale.En, QuickToggle.Microphone);

        var on = DeskThings.Toggle(Locale.En, mic, ToggleReading.Of(true), refused: false);
        Assert.Equal(("On", true), (on.Fact, ((LitTile)on.Tile).On));
        var off = DeskThings.Toggle(Locale.En, mic, ToggleReading.Of(false), refused: false);
        Assert.Equal(("Off", false), (off.Fact, ((LitTile)off.Tile).On));
        Assert.NotEqual(on.Tile.Glyph, off.Tile.Glyph);

        var none = DeskThings.Toggle(Locale.En, mic, ToggleReading.Blocked(ToggleBlock.NoDevice), refused: false);
        Assert.Equal((DeskThingState.Away, "No device"), (none.State, none.Fact));
        Assert.Equal(["No device is connected"], none.Tip);
        Assert.All(Enum.GetValues<ToggleBlock>().Where(b => b > ToggleBlock.Reading), b => Assert.InRange(DeskThings.Toggle(Locale.En, mic, ToggleReading.Blocked(b), false).Words[^1].Text.Length, 1, 8));

        Assert.Equal((DeskThingState.Reading, null), (DeskThings.Toggle(Locale.En, mic, ToggleReading.Pending, false).State, DeskThings.Toggle(Locale.En, mic, ToggleReading.Pending, false).Fact));
        Assert.Equal(("Not switched", true), (DeskThings.Toggle(Locale.En, mic, ToggleReading.Of(false), true).Fact, DeskThings.Toggle(Locale.En, mic, ToggleReading.Of(false), true).Alarm));
    }

    [Fact]
    public void S24070_the_menu_says_what_a_double_click_would_do_and_nothing_where_it_does_nothing()
    {
        Assert.Equal(["Turn off", "Turn on", null, null],
            new[] { ToggleReading.Of(true), ToggleReading.Of(false), ToggleReading.Pending, ToggleReading.Blocked(ToggleBlock.NotNow) }.Select(r => DeskThings.ToggleDoes(Locale.En, r)));

        var icon = Icon(DeskThings.Of(Locale.En, QuickToggle.Sound));
        List<FileCommand> Lines(bool acts) => [.. DesktopCommands.Menu([icon], new DeskMenuFacts(false, false, false, [FileCommand.OpenSettings], acts), _ => false).Lines.Select(l => l.Command)];
        Assert.Contains(FileCommand.Act, Lines(true));
        Assert.DoesNotContain(FileCommand.Act, Lines(false));
        Assert.All(new[] { true, false }, acts => Assert.DoesNotContain(FileCommand.Open, Lines(acts)));
        Assert.Contains(FileCommand.OpenSettings, Lines(false));
    }

    [Fact]
    public void S24061_opening_several_flips_no_switch_and_runs_no_power_action()
    {
        DeskIcon[] several = [Icon(DeskThings.Of(Locale.En, QuickToggle.Sound)), Icon(DeskThings.Of(Locale.En, PowerAction.Shutdown), "two"), Icon(new DeskThing { Kind = DeskThingKind.Drive, Id = @"E:\" }, "three")];

        Assert.Null(DesktopCommands.OpenedAlone(several));
        Assert.Equal([@"E:\"], DesktopCommands.Open(several).Open.Select(o => o.Launch));
        Assert.Empty(DesktopCommands.Open(several[..2]).Open);
        Assert.False(DesktopCommands.Menu(several[..2], new DeskMenuFacts(false, false, false), _ => false).Lines.Single(l => l.Command == FileCommand.Open).Enabled);
        Assert.Same(several[1], DesktopCommands.OpenedAlone([several[1]]));
    }

    [Fact]
    public void S24071_a_power_action_asks_again_says_why_it_failed_and_is_faded_where_it_cannot()
    {
        var off = DeskThings.Of(Locale.En, PowerAction.Shutdown);
        var rest = DeskThings.Power(Locale.En, off, PowerLook.Rest, PowerOutcome.Ok);
        Assert.Equal(("Shut down", null, false), (rest.Name, rest.Fact, rest.Alarm));
        Assert.Equal(["Closes all apps"], rest.Tip);

        var armed = DeskThings.Power(Locale.En, off, PowerLook.Armed, PowerOutcome.Ok);
        Assert.Equal(("Again to shut down", true, ColourRole.Critical), (armed.Fact, armed.Alarm, armed.LevelRole));

        var failed = DeskThings.Power(Locale.En, off, PowerLook.Failed, PowerOutcome.Error(PowerActionRules.AccessDenied));
        Assert.Equal(("Access denied", true), (failed.Fact, failed.Alarm));
        Assert.Equal((DeskThingState.Away, "Off on this PC"), DeskThings.Power(Locale.En, DeskThings.Of(Locale.En, PowerAction.Hibernate), PowerLook.Unavailable, PowerOutcome.Ok) is var gone ? (gone.State, gone.Fact) : default);
    }

    [Fact]
    public void S24071_hibernation_is_offered_only_where_this_pc_can()
    {
        Assert.Equal(PowerActionRules.All, DeskThings.PowerActions(Locale.En, hibernates: true).Select(t => PowerActionRules.OfKey(t.Id)!.Value));
        Assert.DoesNotContain(DeskThings.PowerActions(Locale.En, hibernates: false), t => t.Id == "hibernate");
        var unknown = new DeskThing { Kind = DeskThingKind.Power, Id = "explode" };
        List<string> notes = [];
        Assert.True(unknown.Repair(notes));
        Assert.False(unknown.Chosen);
        Assert.NotEmpty(notes);
    }
}
