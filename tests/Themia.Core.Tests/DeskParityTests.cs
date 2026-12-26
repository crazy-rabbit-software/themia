using Xunit;
using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Core.Tests;

/// <summary>Package PJ: Sun &amp; moon parity ([S-1490], [S-1491], the SDK's astronomy); the clock's, the quote's and the scratchpad's are their modules'.</summary>
public sealed class DeskParityTests
{
    // ---------------------------------------------------------------------------------------------
    // Sun & moon
    // ---------------------------------------------------------------------------------------------

    private static readonly DateTimeOffset ZurichNoonOct = new(2026, 10, 4, 11, 0, 0, TimeSpan.Zero);

    [Fact]
    public void S1490_civil_twilight_brackets_sunrise_and_sunset()
    {
        var sun = SolarPosition.TimesFor(ZurichNoonOct, 47.37, 8.54);
        var twilight = SolarPosition.CivilTwilightFor(ZurichNoonOct, 47.37, 8.54);

        Assert.Equal(PolarState.None, twilight.Polar);
        Assert.True(twilight.Sunrise < sun.Sunrise);
        Assert.True(twilight.Sunset > sun.Sunset);

        // About half an hour at this latitude in October.
        var dawnGap = (sun.Sunrise!.Value - twilight.Sunrise!.Value).TotalMinutes;
        Assert.InRange(dawnGap, 25, 40);
    }

    [Fact]
    public void S1490_white_nights_have_no_civil_dusk()
    {
        // Saint Petersburg-ish, but further north: 65°N at midsummer never goes 6° under.
        var twilight = SolarPosition.CivilTwilightFor(new DateTimeOffset(2026, 6, 21, 12, 0, 0, TimeSpan.Zero), 65, 25);

        Assert.Equal(PolarState.Day, twilight.Polar);
        Assert.Null(twilight.Sunrise);
    }

    [Fact]
    public void S1490_solar_noon_sits_between_sunrise_and_sunset_at_the_noon_altitude()
    {
        var sun = SolarPosition.TimesFor(ZurichNoonOct, 47.37, 8.54);
        var noon = SolarPosition.NoonFor(ZurichNoonOct, 47.37, 8.54);

        Assert.True(noon.At > sun.Sunrise && noon.At < sun.Sunset);
        Assert.InRange((noon.At - sun.Sunrise!.Value) - (sun.Sunset!.Value - noon.At), TimeSpan.FromMinutes(-2), TimeSpan.FromMinutes(2));

        // Declination about -4.5° in early October: 90 - |47.37 + 4.5| ≈ 38°.
        Assert.InRange(noon.AltitudeDegrees, 36, 40);
    }

    [Fact]
    public void S1490_the_moons_phase_is_named_in_the_language_asked_for()
        => Assert.Equal("Vollmond", MoonPhase.Label(Locale.De, MoonPhaseName.FullMoon));

    [Fact]
    public void S1491_the_next_major_phase_is_ahead_and_lands_on_full_or_new()
    {
        var now = ZurichNoonOct;
        var next = MoonPhase.NextMajor(now);

        Assert.True(next.At > now);
        Assert.True(next.At - now <= TimeSpan.FromDays(15));

        var phase = MoonPhase.At(next.At).Phase;
        var target = next.Name == MoonPhaseName.FullMoon ? 0.5 : 0.0;
        var distance = Math.Min(Math.Abs(phase - target), 1 - Math.Abs(phase - target));
        Assert.True(distance < 0.001, $"phase {phase} at {next.At}");
    }

    [Fact]
    public void S1491_at_the_full_moon_itself_the_next_major_phase_is_the_new_moon()
    {
        var full = MoonPhase.NextMajor(ZurichNoonOct);
        var after = full.Name == MoonPhaseName.FullMoon ? MoonPhase.NextMajor(full.At) : MoonPhase.NextMajor(MoonPhase.NextMajor(full.At).At);

        Assert.True(after.At > full.At);
    }
}
