using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Battery.Tests;

/// <summary>[S-21446] [S-21447] This PC's battery on the meters' card: its facts and its card at every size.</summary>
public sealed class BatteryTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 23, 10, 42, 0, TimeSpan.Zero);

    private static readonly BatteryPack Pack = new(false, 70_000, 66_500, 51_900, -14_100, 11_900, 212, 31, "Li-ion", "Sample", 1);

    private static MeterFacts Facts(BatteryPower? power, BatteryPack? pack = null, bool read = true, double from = 0.91)
    {
        var track = new MeterSpanTrack(3600, 1);
        if (power?.Percent is { } percent)
        {
            track.Take([.. Enumerable.Range(0, 3600).Select(i => Math.Round(from + (((percent / 100.0) - from) * i / 3599), 2))], 3600);
        }

        var answer = BatteryAnswer.Of(read, power, pack);
        return BatteryFacts.Of(Locale.En, answer, new BatteryWords(Locale.En, answer, At, TimeZoneInfo.Utc, HourCycle.H24), track.Read());
    }

    private static string Said(IEnumerable<MeterWord>? words) => string.Concat((words ?? []).Select(w => w.Value + w.Unit));

    private static MeterFacts Draining => Facts(new BatteryPower(true, 78, false, false, TimeSpan.FromMinutes(221)), Pack);

    private static MeterFacts Charging => Facts(new BatteryPower(true, 64, true, true, null), new BatteryPack(false, 57_000, 52_000, 33_280, 18_000, 12_400, 210, 31, "Li-ion", "Sample", 1), from: 0.29);

    [Fact]
    public void S21446_the_charge_leads_the_time_left_under_it()
    {
        var facts = Draining;
        Assert.Equal(("78%", string.Empty, 0.78), (Said([facts.Figure]), facts.ShareName, facts.Share));
        Assert.Equal(("3h 41m left", "13% used in the last hour"), (facts.Contexts[0].Text, facts.Hover));
        Assert.Equal(("64%", "Full in 1h 2m", "35% gained in the last hour"), (Said([Charging.Figure]), Charging.Contexts[0].Text, Charging.Hover));
    }

    [Fact]
    public void S21446_without_an_estimate_the_charge_leads_alone_and_without_a_battery_only_why()
    {
        var facts = Facts(new BatteryPower(true, 78, false, false, null));
        Assert.Null(facts.Plot!.Ahead);

        var none = Facts(new BatteryPower(false, null, true, false, null));
        Assert.True(none.Bare);
        Assert.Equal(("--", "No battery"), (none.Figure.Value, none.Contexts[0].Text));
        Assert.Null(none.Share);
        Assert.Null(none.Plot);
    }

    [Fact]
    public void S21446_every_card_says_the_charge_or_why_there_is_none()
    {
        MeterWalk.Keeps(Draining, ("the charge", ["78"]));
        MeterWalk.Keeps(Charging, ("the charge", ["64"]));
        MeterWalk.Keeps(Facts(null, read: false), ("nothing", ["--"]));
    }

    [Fact]
    public void S21446_its_form_never_follows_the_time_left()
    {
        static MeterFacts At(int percent, int minutes, uint left) => Facts(new BatteryPower(true, percent, false, false, TimeSpan.FromMinutes(minutes)), Pack with { RemainingCapacity = left }, from: 1);
        MeterWalk.OneForm(text => text.Any(char.IsDigit) ? "#" : text, At(78, 221, 51_900), At(99, 1130, 66_000), At(50, 180, 33_000), At(6, 25, 4_000));
    }

    [Fact]
    public void S21443_the_way_ahead_goes_to_empty_or_to_full_at_the_estimate_and_there_is_none_without_one()
    {
        Assert.Equal((0.78, 0.0), (Draining.Plot!.Ahead!.Now, Draining.Plot.Ahead.End));
        Assert.Equal(3600 / (3600 + (221 * 60.0)), Draining.Plot.Ahead.At, 6);
        Assert.Equal((0.64, 1.0), (Charging.Plot!.Ahead!.Now, Charging.Plot.Ahead.End));
        Assert.Null(Facts(new BatteryPower(true, 78, false, false, null)).Plot!.Ahead);
    }

    [Fact]
    public void S21446_its_page_has_the_two_layouts_and_a_new_card_is_the_meters()
    {
        var kind = ModuleCatalog.Of(new WidgetId("battery"));
        Assert.Empty(kind.Sizing(new BatteryConfig()).Problems());
        Assert.Equal(new SizeDip(300, 130), kind.Sizing(new BatteryConfig()).Natural);
        Assert.True(WidgetStyles.Offers(new WidgetId("battery")));

        var config = new BatteryConfig { SpanSeconds = 900 };
        Assert.Equal(900, ((BatteryConfig)config.Clone()).SpanSeconds);
    }
}
