using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Alarm.Tests;

/// <summary>[S-4628] [S-11301] [S-18705] The alarm as one item on the bases: its time split into the figures and the meridiem, its card, its item and its controls.</summary>
public sealed class AlarmFaceTests
{
    private static readonly DateTime Now = new(2026, 12, 11, 12, 0, 0, DateTimeKind.Utc);

    private static AlarmConfig WakeUp(bool on = true) => new() { Time = "06:45", Days = ["mon", "tue", "wed", "thu", "fri"], On = on, Label = "Wake up" };

    private static IReadOnlyList<ItemControl> Controls(AlarmStatus status, AlarmConfig config)
        => AlarmFace.ControlsOf(Locale.En, status, config, () => { }, () => { }, () => { });

    [Theory]
    [InlineData("6:45 AM", "6:45", " AM")]
    [InlineData("06:45", "06:45", "")]
    [InlineData("6:45 PM", "6:45", " PM")]
    [InlineData("午前 6:45", "午前 6:45", "")]
    [InlineData("", "", "")]
    public void S4628_the_meridiem_is_the_values_unit_and_a_24_hour_time_is_all_value(string time, string value, string unit)
        => Assert.Equal((value, unit), AlarmFace.Split(time));

    [Fact]
    public void S11301_the_meridiem_is_the_languages_widest_and_none_on_a_24_hour_clock()
    {
        Assert.Equal(" AM", AlarmFace.Unit(Locale.En));
        Assert.Equal(string.Empty, AlarmFace.Unit(Locale.De));
        Assert.Equal(new ReadoutText("88:88", " AM", LineUnder: true, OneReadout: true), AlarmFace.Worst(" AM"));
    }

    [Fact]
    public void S18705_each_style_is_its_bases_card_and_there_is_no_gauge()
    {
        Assert.Equal(AlarmStyle.Row, new AlarmConfig().Style);
        Assert.Equal(60, AlarmFace.Sizing(new AlarmConfig(), Locale.En).Natural.Height);
        Assert.Equal(30, AlarmFace.Sizing(new AlarmConfig { Style = AlarmStyle.Thin }, Locale.En).Natural.Height);
        Assert.Equal(new SizeDip(110, 130), AlarmFace.Sizing(new AlarmConfig { Style = AlarmStyle.Tile }, Locale.En).Natural);
        Assert.Equal(3, ((IStyled)new AlarmConfig()).Styles.Count);
        Assert.Equal(AlarmStyle.Tile, ((AlarmConfig)new AlarmConfig { Style = AlarmStyle.Tile }.Clone()).Style);
    }

    [Fact]
    public void S18705_its_switch_or_the_rings_answers()
    {
        var on = Assert.Single(Controls(new AlarmStatus(AlarmPhase.Set), WakeUp()));
        Assert.True(on.IsSwitch);
        Assert.True(on.On);
        Assert.False(Assert.Single(Controls(new AlarmStatus(AlarmPhase.Off), WakeUp(on: false))).On);
        Assert.Equal(["Snooze", "Dismiss"], Controls(new AlarmStatus(AlarmPhase.Ringing), WakeUp()).Select(c => c.Name));
        Assert.Equal(["Dismiss"], Controls(new AlarmStatus(AlarmPhase.Snoozed, Until: Now), WakeUp()).Select(c => c.Name));

        // The row's slot holds both answers on one line.
        Assert.Equal(ControlsPlace.Slot, ItemControls.Place(ItemBase.Row, AlarmFace.Shape.Controls));
        Assert.Equal(2, ItemControls.Shown(Controls(new AlarmStatus(AlarmPhase.Ringing), WakeUp()), ControlsPlace.Slot).Count);
    }

    [Fact]
    public void S18705_the_item_reads_its_name_its_days_and_its_time_secondary_while_off()
    {
        var item = AlarmFace.Item(Locale.En, WakeUp(), new AlarmStatus(AlarmPhase.Set), Now, TimeZoneInfo.Utc, []);
        Assert.Equal("Wake up", item.Title);
        Assert.Equal(AlarmWords.Days(Locale.En, WakeUp().Plan.Days), item.Subtitle);
        Assert.Equal(("6:45", " AM"), (item.End!.Value, item.End.Unit));
        Assert.Equal(ColourRole.TextPrimary, item.End.Role);
        Assert.Null(item.Bar);
        Assert.Equal(ColourRole.TextSecondary, AlarmFace.Item(Locale.En, WakeUp(on: false), new AlarmStatus(AlarmPhase.Off), Now, TimeZoneInfo.Utc, []).End!.Role);
        Assert.Equal(AlarmWords.Hint(Locale.En, new AlarmStatus(AlarmPhase.Ringing), WakeUp().Plan, Now, TimeZoneInfo.Utc),
            AlarmFace.Item(Locale.En, WakeUp(), new AlarmStatus(AlarmPhase.Ringing), Now, TimeZoneInfo.Utc, []).Subtitle);
    }
}
