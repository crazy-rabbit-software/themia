using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Clock.Tests;

/// <summary>
/// Package PJ: the clock's parity with the original ([S-1480]..[S-1486]): zones, the picker, the
/// label, the offset line and repair. Moved with the widget from Core's DeskParityTests, unchanged in
/// what they assert.
/// </summary>
public sealed class ClockParityTests
{
    // ---------------------------------------------------------------------------------------------
    // Clock: zones
    // ---------------------------------------------------------------------------------------------

    [Fact]
    public void S1480_every_windows_zone_in_the_table_resolves_under_invariant_globalization()
    {
        var missing = ZoneCatalog.Choices
            .Select(entry => entry.WindowsId)
            .Distinct(StringComparer.Ordinal)
            .Where(id => ZoneCatalog.Windows(id, Find) is null)
            .ToList();

        Assert.Empty(missing);
    }

    private static TimeZoneInfo? Find(string id) => TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) ? zone : null;

    /// <summary>Alberta, British Columbia and Manitoba have zones of their own in Windows since 2026; the clock ran them on the US ones.</summary>
    [Theory]
    [InlineData("America/Edmonton", "Alberta Standard Time", "Mountain Standard Time")]
    [InlineData("America/Vancouver", "British Columbia Standard Time", "Pacific Standard Time")]
    [InlineData("America/Winnipeg", "Manitoba Standard Time", "Central Standard Time")]
    public void S24320_a_canadian_city_runs_on_its_own_zone_and_on_the_older_one_where_windows_lacks_it(string iana, string own, string older)
    {
        Assert.Equal(own, ZoneCatalog.Find(iana)?.WindowsId);

        static TimeZoneInfo Zone(string id) => TimeZoneInfo.CreateCustomTimeZone(id, TimeSpan.Zero, id, id);
        Assert.Equal(own, ZoneCatalog.Windows(own, Zone)?.Id);
        Assert.Equal(older, ZoneCatalog.Windows(own, id => id == own ? null : Zone(id))?.Id);
        Assert.Null(ZoneCatalog.Windows(own, _ => null));
        Assert.NotNull(ZoneCatalog.Resolve(iana));
    }

    [Fact]
    public void S1480_an_iana_id_does_not_resolve_on_its_own_which_is_why_the_table_exists()
        => Assert.False(TimeZoneInfo.TryFindSystemTimeZoneById("Asia/Tokyo", out _));

    [Theory]
    [InlineData("Asia/Tokyo", "Tokyo Standard Time")]
    [InlineData("Europe/Zurich", "W. Europe Standard Time")]
    [InlineData("America/New_York", "Eastern Standard Time")]
    [InlineData("Asia/Kolkata", "India Standard Time")]
    [InlineData("Asia/Calcutta", "India Standard Time")]
    [InlineData("Etc/UTC", "UTC")]
    [InlineData("asia/tokyo", "Tokyo Standard Time")]
    public void S1480_iana_ids_map_to_their_windows_zone(string iana, string windows)
        => Assert.Equal(windows, ZoneCatalog.Find(iana)?.WindowsId);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Mars/Olympus_Mons")]
    [InlineData("W. Europe Standard Time")]
    public void S1480_an_unknown_id_resolves_to_nothing_and_the_clock_falls_back_to_local(string? id)
    {
        Assert.Null(ZoneCatalog.Resolve(id));
        Assert.Equal(TimeZoneInfo.Local.Id, new ClockConfig { TimeZoneId = id }.ResolveTimeZone().Id);
    }

    [Fact]
    public void S1480_a_chosen_zone_drives_the_reading()
    {
        var config = new ClockConfig { TimeZoneId = "Asia/Tokyo" };
        var reading = ClockFormatter.Read(new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero), config, Locale.En, use24Hour: true);

        Assert.Equal("21:00", reading.Time);
    }

    [Fact]
    public void S1481_the_picker_lists_each_place_once_without_old_names_or_bare_offsets()
    {
        var ids = ZoneCatalog.Choices.Select(entry => entry.IanaId).ToList();

        Assert.Contains("Asia/Kolkata", ids);
        Assert.Contains("Europe/Kyiv", ids);
        Assert.Contains("Etc/UTC", ids);
        Assert.DoesNotContain("Asia/Calcutta", ids);
        Assert.DoesNotContain("Europe/Kiev", ids);
        Assert.DoesNotContain("Etc/GMT+12", ids);
        Assert.Equal(ids.Count, ids.Distinct(StringComparer.Ordinal).Count());
    }

    [Theory]
    [InlineData("America/Argentina/Buenos_Aires", "Buenos Aires", "America")]
    [InlineData("Europe/Zurich", "Zurich", "Europe")]
    [InlineData("Etc/UTC", "UTC", "")]
    public void S1481_a_zone_reads_as_its_city_and_region(string iana, string city, string region)
    {
        Assert.Equal(city, ZoneCatalog.City(iana));
        Assert.Equal(region, ZoneCatalog.Region(iana));
    }

    [Fact]
    public void S1481_search_matches_city_words_and_puts_prefix_matches_first()
    {
        var hits = ZoneCatalog.Search("york");
        Assert.Contains(hits, hit => hit.IanaId == "America/New_York");

        var buenos = ZoneCatalog.Search("buenos aires");
        Assert.Equal("America/Argentina/Buenos_Aires", buenos[0].IanaId);

        var z = ZoneCatalog.Search("zur");
        Assert.Equal("Europe/Zurich", z[0].IanaId);

        Assert.Equal(5, ZoneCatalog.Search(null, 5).Count);
        Assert.Empty(ZoneCatalog.Search("qqqq"));
    }

    [Fact]
    public void S24325_a_search_for_utc_or_gmt_finds_the_plain_offsets()
    {
        // Baker Island has no city in any table, and "GMT" found nothing at all.
        foreach (var query in new[] { "UTC-12", "gmt -12", "utc -12" })
        {
            Assert.Equal(["Etc/GMT+12"], ZoneCatalog.Search(query).Select(z => z.IanaId));
        }

        var all = ZoneCatalog.Search("GMT").Select(z => z.City).ToList();
        Assert.Equal(["UTC", "UTC-12", "UTC-11"], all.Take(3));
        Assert.Equal("UTC+14", all[^1]);

        // The name says the offset the zone has, the whole year.
        foreach (var zone in ZoneCatalog.Search("UTC").Skip(1))
        {
            var hours = int.Parse(zone.City.AsSpan(3), System.Globalization.CultureInfo.InvariantCulture);
            var found = ZoneCatalog.Resolve(zone.IanaId)!;
            Assert.Equal(TimeSpan.FromHours(hours), found.GetUtcOffset(new DateTimeOffset(2026, 1, 15, 0, 0, 0, TimeSpan.Zero)));
            Assert.Equal(TimeSpan.FromHours(hours), found.GetUtcOffset(new DateTimeOffset(2026, 7, 15, 0, 0, 0, TimeSpan.Zero)));
        }
    }

    // ---------------------------------------------------------------------------------------------
    // Clock: label, offset, repair
    // ---------------------------------------------------------------------------------------------

    [Fact]
    public void S1482_the_label_is_the_city_of_a_chosen_zone_else_none()
    {
        Assert.Null(ClockFormatter.Label(new ClockConfig()));
        Assert.Equal("Tokyo", ClockFormatter.Label(new ClockConfig { TimeZoneId = "Asia/Tokyo" }));
        Assert.Null(ClockFormatter.Label(new ClockConfig { TimeZoneId = "Atlantis/Capital" }));
    }

    [Theory]
    [InlineData(0, "UTC")]
    [InlineData(120, "UTC+2")]
    [InlineData(-180, "UTC−3")]
    [InlineData(330, "UTC+5:30")]
    [InlineData(-570, "UTC−9:30")]
    public void S1485_an_offset_from_utc_is_written_as_the_original_wrote_it(int minutes, string expected)
        => Assert.Equal(expected, ClockFormatter.UtcText(TimeSpan.FromMinutes(minutes)));

    [Fact]
    public void S1486_repair_brings_a_hand_edited_clock_back_to_its_invariants()
    {
        var config = new ClockConfig
        {
            OffsetMode = (ClockOffsetMode)9,
            TimeZoneId = "Atlantis/Capital",
        };

        var repairs = config.Repair();

        Assert.Equal(2, repairs.Count);
        Assert.Equal(ClockOffsetMode.None, config.OffsetMode);
        Assert.Null(config.TimeZoneId);
    }

    [Fact]
    public void S1486_a_sound_clock_needs_no_repair()
        => Assert.Empty(new ClockConfig { TimeZoneId = "Asia/Tokyo", Style = ClockStyle.Flip }.Repair());
}
