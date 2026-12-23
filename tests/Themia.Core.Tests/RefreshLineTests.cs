using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Sync;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20660]..[S-20662] The Refresh line as data: its steps, what it stores, where it stands on a page.</summary>
public sealed class RefreshLineTests
{
    [Fact]
    public void S20662_every_cadence_has_the_one_row_of_intervals_from_what_its_service_takes()
    {
        Assert.Equal([1, 2, 5, 15, 30, 60, 180, 360, 720, 1440], UpdateCadence.Steps);
        Assert.All(HostCadences.All, row => Assert.Equal(UpdateCadence.Steps.Where(s => s >= row.LeastMinutes), row.Choices));
        Assert.Equal(
            [("weather", 15, 30), ("markets", 1, 5), ("feeds", 15, 30), ("accounts", 1, 2)],
            HostCadences.All.Select(r => (r.Id.Value, r.LeastMinutes, r.DefaultMinutes)));

        // Never none, whatever a service asks for.
        Assert.Equal([1440], UpdateCadence.From(100_000));
    }

    [Theory]
    [InlineData(1, "Every minute")]
    [InlineData(5, "Every 5 minutes")]
    [InlineData(60, "Every hour")]
    [InlineData(180, "Every 3 hours")]
    [InlineData(1440, "Every day")]
    public void S20662_an_interval_reads_as_windows_writes_one(int minutes, string text)
        => Assert.Equal(text, UpdateCadence.Every(minutes));

    [Fact]
    public void S20660_a_step_picked_is_the_one_stored_and_the_one_that_holds_stores_nothing()
    {
        var refresh = RefreshPreferences.WithDefaults();
        var asked = new List<int>();
        var line = RefreshLine.Of(new CadenceUse(HostCadences.Weather), refresh, asked.Add);

        Assert.Equal(("Refresh", "Every 30 minutes", "All weather widgets"), (line.Text, line.Value, line.ForAll));
        line.Stops[line.At].Pick();
        Assert.Empty(asked);

        line.Stops.Single(s => s.Text == "Every 6 hours").Pick();
        Assert.Equal([360], asked);
    }

    [Fact]
    public void S20660_air_quality_offers_the_weathers_steps_from_an_hour_and_says_what_it_is_asked_at()
    {
        var refresh = RefreshPreferences.WithDefaults();
        var line = RefreshLine.Of(OnlineCadence.AirUse, refresh, _ => { });

        Assert.Equal("Every hour", line.Stops[0].Text);
        Assert.Equal("Every hour", line.Value);
        Assert.Equal(TimeSpan.FromHours(1), OnlineCadence.Air(refresh));
    }

    [Fact]
    public void S20660_the_line_is_a_card_of_its_own_before_a_sources_credit()
    {
        static List<SettingsLine> With(params SettingsLine[] own)
        {
            List<SettingsLine> lines = [.. own];
            RefreshLine.AddTo(lines, new SettingsReading("refresh", "Refresh", null, null));
            return lines;
        }

        SettingsLine place = new SettingsReading("place", "Place", null, null);
        SettingsLine note = new SettingsNote("note", "Data: Open-Meteo");
        static string[] Keys(List<SettingsLine> lines) => [.. lines.Select(l => l.Key)];

        Assert.Equal(["refresh"], Keys(With()));
        Assert.Equal(["place", "-", "refresh"], Keys(With(place)));
        Assert.Equal(["place", "-", "refresh", "-", "note"], Keys(With(place, SettingsLine.Separator, note)));

        // A note that belongs to the line before it keeps its place.
        Assert.Equal(["place", "note", "-", "refresh"], Keys(With(place, note)));
    }
}
