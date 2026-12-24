using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Battery.Tests;

/// <summary>[S-21440]..[S-21444] The battery's answer: what it does, the time it has, what the hour used, the way to empty.</summary>
public sealed class BatteryAnswerTests
{
    /// <summary>10:42 on a Wednesday, two hours east of UTC all year.</summary>
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 8, 42, 0, TimeSpan.Zero);

    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(2), "test", "test");

    private static readonly BatteryPack Filling = new(false, 57_000, 52_000, 33_280, 18_000, 12_400, 210, 31, "Li-ion", "Sample", 1);

    private static BatteryPower On(int percent, TimeSpan? left = null) => new(true, percent, false, false, left);

    private static BatteryWords Say(BatteryAnswer answer) => new(Locale.En, answer, Now, Zone, HourCycle.H24);

    private static BatteryWords Say(BatteryPower power, BatteryPack? pack = null) => Say(BatteryAnswer.Of(true, power, pack));

    [Fact]
    public void S21440_the_time_is_windows_estimate_else_the_packs_and_never_made_up()
    {
        var draining = Filling with { Rate = -16_640 };
        Assert.Equal(TimeSpan.FromMinutes(221), BatteryAnswer.Of(true, On(78, TimeSpan.FromMinutes(221)), draining).Ahead);
        Assert.Equal(TimeSpan.FromHours(2), BatteryAnswer.Of(true, On(78), draining).Ahead);

        // Just unplugged: Windows has no estimate yet, the pack hides its rate, or what it says is noise.
        Assert.Null(BatteryAnswer.Of(true, On(78), null).Ahead);
        Assert.Null(BatteryAnswer.Of(true, On(78), Filling with { Rate = 0 }).Ahead);
        Assert.Null(BatteryAnswer.Of(true, On(78, TimeSpan.FromHours(200)), null).Ahead);
        Assert.Null(BatteryAnswer.Of(true, On(78, TimeSpan.Zero), null).Ahead);
        Assert.Equal(TimeSpan.FromHours(2), BatteryAnswer.Of(true, On(78, TimeSpan.FromHours(200)), draining).Ahead);

        // Plugged in and holding: a rate left in the pack is no time to anything.
        Assert.Null(BatteryAnswer.Of(true, new BatteryPower(true, 80, true, false, null), draining).Ahead);
    }

    [Fact]
    public void S21440_every_standing_is_its_own()
    {
        Assert.Equal(BatteryStanding.Reading, BatteryAnswer.Of(false, null, null).Standing);
        Assert.Equal(BatteryStanding.Unread, BatteryAnswer.Of(true, null, null).Standing);
        Assert.Equal(BatteryStanding.None, BatteryAnswer.Of(true, new BatteryPower(false, null, true, false, null), null).Standing);
        Assert.Equal(BatteryStanding.Unsaid, BatteryAnswer.Of(true, new BatteryPower(true, null, false, false, null), null).Standing);
        Assert.Equal(BatteryStanding.Charging, BatteryAnswer.Of(true, new BatteryPower(true, 64, true, true, null), null).Standing);
        Assert.Equal(BatteryStanding.Full, BatteryAnswer.Of(true, new BatteryPower(true, 100, true, false, null), null).Standing);
        Assert.Equal(BatteryStanding.Held, BatteryAnswer.Of(true, new BatteryPower(true, 80, true, false, null), null).Standing);
        Assert.Equal(BatteryStanding.Draining, BatteryAnswer.Of(true, On(78), null).Standing);
    }

    [Fact]
    public void S21441_draining_leads_with_the_time_left_and_says_until_when()
    {
        var words = Say(On(78, TimeSpan.FromMinutes(221)));
        Assert.Equal(("3h 41m left", "3|41"), (words.Lead.Text, string.Join('|', words.Lead.Figures)));
        Assert.Equal("3h 41m", words.Short!.Text);
        Assert.Equal(["left, 78%", "78%", "left"], words.Under);
        Assert.Equal("78%", words.Share);
        Assert.Equal(["Lasts until 14:23", "Until 14:23"], words.Context);
        Assert.Equal(["78%, until 14:23", "78%"], words.Beside);
        Assert.Equal(["3h 41m left", "3h 41m"], words.Small);
        Assert.Equal("Empty", words.End);
    }

    [Fact]
    public void S21441_charging_leads_with_the_time_to_full()
    {
        var words = Say(new BatteryPower(true, 64, true, true, null), Filling);
        Assert.Equal("1h 2m to full", words.Lead.Text);
        Assert.Equal(["to full, 64%", "64%", "to full"], words.Under);
        Assert.Equal(["Full at 11:44", "Full 11:44"], words.Context);
        Assert.Equal(["64%, full 11:44", "64%"], words.Beside);
        Assert.Equal(["Full in 1h 2m", "1h 2m"], words.Small);
        Assert.Equal("Full", words.End);
    }

    [Fact]
    public void S21441_without_an_estimate_the_charge_leads_alone_and_the_line_says_the_state()
    {
        foreach (var (power, state) in new (BatteryPower, string)[]
        {
            (On(78), "On battery"),
            (new BatteryPower(true, 64, true, true, null), "Charging"),
            (new BatteryPower(true, 100, true, false, null), "Fully charged"),
            (new BatteryPower(true, 80, true, false, null), "Plugged in, not charging"),
        })
        {
            var words = Say(power);
            Assert.Equal($"{power.Percent}%", words.Lead.Text);
            Assert.Equal(string.Empty, words.Share);
            Assert.Null(words.Short);
            Assert.Empty(words.Under);
            Assert.Equal(state, words.Context[0]);
            Assert.Equal(state, words.Small[0]);
            Assert.Equal(string.Empty, words.End);
        }
    }

    [Fact]
    public void S21441_no_charge_is_two_dashes_and_why()
    {
        foreach (var (answer, why) in new (BatteryAnswer, string)[]
        {
            (BatteryAnswer.Of(false, null, null), "Loading…"),
            (BatteryAnswer.Of(true, new BatteryPower(false, null, true, false, null), null), "No battery"),
        })
        {
            Assert.Equal(("--", why), (Say(answer).Lead.Text, Say(answer).Context[0]));
            Assert.Equal(string.Empty, Say(answer).Share);
        }

        Assert.NotEmpty(Say(BatteryAnswer.Of(true, null, null)).Context[0]);
    }

    [Theory]
    [InlineData(0.4, "1m")]
    [InlineData(25, "25m")]
    [InlineData(59.9, "59m")]
    [InlineData(60, "1h")]
    [InlineData(221, "3h 41m")]
    public void S21441_a_time_is_the_apps_one_wording(double minutes, string said)
    {
        var span = TimeSpan.FromMinutes(minutes);
        Assert.Equal(said, Say(On(50)).Length(span).Text);
        if (minutes >= 1)
        {
            foreach (var locale in new[] { Locale.De, Locale.Ar })
            {
                var length = new BatteryWords(locale, BatteryAnswer.Of(true, On(50, span), null), Now, TimeZoneInfo.Utc).Length(span);
                Assert.Equal(Formatting.Duration(locale, span), length.Text);
                Assert.All(length.Figures, f => Assert.Contains(f, length.Text));
            }
        }
    }

    [Fact]
    public void S21441_the_clock_is_the_pcs_own_and_from_a_day_on_there_is_none()
    {
        Assert.Equal("Lasts until 01:42", Say(On(90, TimeSpan.FromHours(15))).Context[0]);
        Assert.Equal("Lasts until 10:41", Say(On(90, new TimeSpan(23, 59, 0))).Context[0]);
        var day = Say(On(90, TimeSpan.FromDays(1)));
        Assert.All(day.Context, c => Assert.Empty(c));
        Assert.Equal(["90%", "90%"], day.Beside);
        Assert.Equal(("24h left", "24h left"), (day.Lead.Text, day.Small[0]));
    }

    private static MeterSpan Held(int seconds, IEnumerable<double> charge)
    {
        double[] all = [.. charge];
        var track = new MeterSpanTrack(seconds, 1);
        track.Take(all, all.Length);
        return track.Read();
    }

    private static IEnumerable<double> Way(double from, double to, int count) => Enumerable.Range(0, count).Select(i => Math.Round(from + ((to - from) * i / (count - 1)), 2));

    [Fact]
    public void S21442_the_hours_change_is_said_only_the_way_the_battery_goes()
    {
        Assert.Equal(new BatteryChange(13, false), BatteryCourse.Change(Held(3600, Way(0.91, 0.78, 3600)), charging: false));
        Assert.Equal(new BatteryChange(35, true), BatteryCourse.Change(Held(3600, Way(0.29, 0.64, 3600)), charging: true));

        // Unplugged after a charge: the hour gained, so nothing was "used"; a flat hour says nothing either.
        Assert.Null(BatteryCourse.Change(Held(3600, Way(0.29, 0.64, 3600)), charging: false));
        Assert.Null(BatteryCourse.Change(Held(3600, Enumerable.Repeat(0.8, 3600)), charging: false));

        // Nothing held, one reading, under a minute; then what twelve minutes hold.
        Assert.Null(BatteryCourse.Change(MeterSpan.Empty, charging: false));
        Assert.Null(BatteryCourse.Change(Held(3600, [0.9]), charging: false));
        Assert.Null(BatteryCourse.Change(Held(3600, Way(0.9, 0.8, 40)), charging: false));
        Assert.Equal(3, BatteryCourse.Change(Held(3600, Way(0.81, 0.78, 720)), charging: false)!.Value.Percent);
    }

    [Fact]
    public void S21444_only_a_low_battery_that_is_not_charging_warns()
    {
        Assert.Equal(ColourRole.Critical, BatteryAnswer.Of(true, On(20), null).Warning);
        Assert.Null(BatteryAnswer.Of(true, On(21), null).Warning);
        Assert.Null(BatteryAnswer.Of(true, On(45), null).Warning);
        Assert.Null(BatteryAnswer.Of(true, On(100), null).Warning);
        Assert.Null(BatteryAnswer.Of(true, new BatteryPower(true, 12, true, true, null), null).Warning);
        Assert.Null(BatteryAnswer.Of(true, new BatteryPower(false, null, true, false, null), null).Warning);
    }
}
