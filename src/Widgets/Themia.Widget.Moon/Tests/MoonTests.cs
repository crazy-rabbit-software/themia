using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Moon.Tests;

/// <summary>[S-21261] [S-21262] [S-21267] The moon's card: its size, its title bar and its moons.</summary>
public sealed class MoonTests
{
    private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time");

    private static MeterFacts Say(int month, int day, int hour, bool southern = false, Locale locale = Locale.En)
    {
        var local = new DateTime(2026, month, day, hour, 0, 0);
        return MoonFacts.Of(locale, new DateTimeOffset(local, Zurich.GetUtcOffset(local)), Zurich, southern);
    }

    private static MeterMoons Moons(MeterFacts facts) => Assert.IsType<MeterMoons>(facts.Picture);

    [Fact]
    public void S21267_a_new_card_is_300_by_160_with_its_title_bar_and_130_without()
    {
        Assert.Equal(new Themia.Sdk.SizeDip(300, 160), MoonLayout.Sizing(new MoonConfig()).Natural);
        Assert.Equal(new Themia.Sdk.SizeDip(300, 130), MoonLayout.Sizing(new MoonConfig { Head = new HeadConfig { Place = HeadPlace.Hidden } }).Natural);
        Assert.Empty(MoonLayout.Sizing(new MoonConfig()).Problems());
    }

    [Fact]
    public void S21261_the_bar_says_how_much_is_lit_and_the_next_turn()
    {
        var evening = Say(12, 17, 20);
        Assert.Equal(("Moon", "Full in 7 days", 0.5), (evening.Title, evening.Figure.Value, Moons(evening).To));
        Assert.EndsWith("% lit", evening.Detail!.Value, StringComparison.Ordinal);
        Assert.Equal(evening.Figure.Least + " lit", evening.Detail.Value);

        var after = Say(12, 26, 12);
        Assert.StartsWith("New in ", after.Figure.Value, StringComparison.Ordinal);
        Assert.Equal(1, Moons(after).To);
        Assert.True(Moons(Say(12, 26, 12, southern: true)).Southern);
    }

    /// <summary>[S-21262] The day of a full or new moon is that day from midnight to midnight, and shows that moon alone.</summary>
    [Fact]
    public void S21262_the_day_of_a_turn_names_it_all_day_long()
    {
        var turns = Enumerable.Range(1, 31).Where(day => Say(12, day, 12).Figure.Value.EndsWith("today", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, turns.Count);
        foreach (var day in turns)
        {
            var said = Enumerable.Range(0, 24).Select(hour => Say(12, day, hour)).ToList();
            Assert.Single(said.Select(f => f.Figure.Value).Distinct());
            Assert.All(said, f => Assert.Equal(Moons(f).Phase, Moons(f).To));
        }
    }

    [Fact]
    public void S21261_every_box_keeps_its_parts_apart_from_night_to_night()
        => Assert.All([Say(12, 10, 20), Say(12, 17, 20), Say(12, 23, 10), Say(12, 24, 10), Say(12, 30, 20)], MeterWalk.Holds);
}
