using Themia.Core.Astronomy;
using Themia.Core.Office;
using Themia.Sdk.Samples;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-2050]..[S-2055] The Debug renders' one sample day: one moment, one place, one schedule, one cast.</summary>
public class SampleDayTests
{
    private static readonly DateOnly Day = new(2026, 11, 12);

    [Fact]
    public void S2050_the_moment_is_10_42_on_the_day_in_the_zone_with_that_days_offset()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("plus-two", TimeSpan.FromHours(2), "plus-two", "plus-two");

        var moment = SampleDay.On(Day, zone);

        Assert.Equal(new DateTime(2026, 11, 12, 10, 42, 0), moment.DateTime);
        Assert.Equal(TimeSpan.FromHours(2), moment.Offset);
        Assert.Equal(SampleDay.On(SampleDay.Today, TimeZoneInfo.Local), SampleDay.Now);
        Assert.Equal(SampleDay.Now.AddMinutes(-4), SampleDay.MinutesAgo(4));
    }

    [Fact]
    public void S2051_the_places_sunrise_and_sunset_are_the_astronomys_and_every_forecast_day_carries_its_own()
    {
        var (sunrise, sunset) = SamplePlace.Sun(SampleDay.Today);
        var times = SolarPosition.TimesFor(SampleDay.TodayAt(new TimeOnly(12, 0)), SamplePlace.Latitude, SamplePlace.Longitude);

        Assert.Equal(TimeOnly.FromDateTime(times.Sunrise!.Value.ToLocalTime().DateTime), sunrise);
        Assert.Equal(TimeOnly.FromDateTime(times.Sunset!.Value.ToLocalTime().DateTime), sunset);
        Assert.All(SampleWeather.Days(7), d => Assert.Equal(SamplePlace.Sun(d.Day), (d.Sunrise, d.Sunset)));
    }

    [Fact]
    public void S2052_one_reading_now_inside_todays_low_and_high_with_the_rain_today_names_on_its_way()
    {
        var reading = SampleWeather.Reading();
        var today = Assert.IsType<Themia.Core.Widgets.ForecastDay>(reading.Today);

        Assert.Equal(SampleDay.Today, today.Day);
        Assert.InRange(SampleWeather.Temperature, today.Low!.Value, today.High!.Value);
        Assert.Equal(SampleWeather.UvIndex, reading.UvIndex);
        Assert.InRange(SampleWeather.UvIndex, 0, today.UvMax!.Value);
        Assert.True(today.Precipitation > 0 && today.PrecipitationChance >= 50, "today's forecast names the rain");
        Assert.Equal(0, SampleWeather.NextQuarters[0]);
        Assert.Equal(today.Precipitation!.Value, SampleWeather.NextQuarters.Sum(), 6);
        Assert.Equal(reading.Days, SampleWeather.Days(7));
    }

    [Fact]
    public void S2053_the_cast_is_invented_on_example_domains()
    {
        Assert.All([SampleCast.Owner, .. SampleCast.Contacts], p => Assert.EndsWith(".example", p.Email, StringComparison.Ordinal));
        Assert.EndsWith(".example", SampleCast.OwnerHomeEmail, StringComparison.Ordinal);
        Assert.InRange(SampleCast.Contacts.Count, 8, 12);
        Assert.Equal(SampleCast.Contacts.Count, SampleCast.Contacts.Select(p => p.Name).Distinct().Count());
    }

    [Theory]
    [InlineData(2026, 11, 9)]
    [InlineData(2026, 11, 12)]
    [InlineData(2026, 11, 14)]
    [InlineData(2026, 11, 15)]
    public void S2054_the_next_meeting_after_the_moment_is_the_design_review_eighteen_minutes_on(int year, int month, int day)
    {
        var today = new DateOnly(year, month, day);
        var zone = TimeZoneInfo.Local;
        var now = SampleDay.On(today, zone);

        var next = SampleSchedule.Events(today, zone)
            .Where(e => !e.AllDay && e.Start > now)
            .OrderBy(e => e.Start)
            .First();

        Assert.Equal(SampleSchedule.NextMeetingId, next.Id);
        Assert.Equal(SampleSchedule.NextMeetingSubject, next.Subject);
        Assert.Equal(TimeSpan.FromMinutes(18), next.Start - now);
        Assert.Equal(SampleCast.Ana.Name, next.Organizer);
        Assert.NotNull(next.JoinUrl);
    }

    [Fact]
    public void S2054_every_day_near_today_has_one_to_five_events_and_a_workday_two_to_five()
    {
        var events = SampleSchedule.Events(Day, TimeZoneInfo.Local);
        var trips = events.Where(e => e.AllDay).ToList();

        for (var offset = -14; offset <= 14; offset++)
        {
            var day = Day.AddDays(offset);
            if (trips.Any(t => day >= t.FirstDay && day < t.EndDay))
            {
                continue;
            }

            var timed = events.Count(e => !e.AllDay && DateOnly.FromDateTime(e.Start.LocalDateTime) == day);
            var workday = day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
            Assert.InRange(timed, workday ? 2 : 1, 5);
        }

        Assert.Equal(events.Count, events.Select(e => e.Id).Distinct().Count());
        Assert.True(trips.Count(t => t.EndDay.DayNumber - t.FirstDay.DayNumber > 1 && Math.Abs(t.FirstDay.DayNumber - Day.DayNumber) < 31) >= 3, "the month keeps a few trips of several days");
    }

    [Fact]
    public void S21899_every_case_is_in_the_sample_whatever_day_it_is()
    {
        var zone = TimeZoneInfo.Local;
        for (var i = 0; i < 7; i++)
        {
            var today = Day.AddDays(i);
            var now = SampleDay.On(today, zone);
            var events = SampleSchedule.Events(today, zone);
            var week = CalendarRules.StartDay(events.First(e => e.Id == SampleSchedule.NextMeetingId), zone);
            bool Near(Themia.Core.Office.CalendarEvent e) => Math.Abs(CalendarRules.StartDay(e, zone).DayNumber - week.DayNumber) <= 3;
            var overlaps = Themia.Sdk.Schedule.BusyTime.Overlaps(events).Where(o => Near(o.Later)).ToList();
            Assert.Contains(overlaps, o => o.Later.Start > now);

            // In the week shown, whichever day it starts on: yesterday or the days after today.
            Assert.Contains(overlaps, o => Math.Abs(CalendarRules.StartDay(o.Later, zone).DayNumber - today.DayNumber) == 1);
            Assert.Contains(events, e => e.Declined && Near(e));
            Assert.Contains(events, e => e.AllDay && e.EndDay.DayNumber - e.FirstDay.DayNumber == 1 && e.FirstDay > today && Near(e));
            Assert.DoesNotContain(events, e => !e.AllDay && e.Start <= now && e.End > now);
            Assert.Equal(2, SampleSchedule.Events(today, zone, running: true).Count(e => !e.AllDay && e.Start <= now && e.End > now));
        }
    }

    [Fact]
    public void S2054_a_free_today_has_nothing_today_and_the_rest_of_the_week_unchanged()
    {
        var zone = TimeZoneInfo.Local;
        var busy = SampleSchedule.Events(Day, zone);
        var free = SampleSchedule.Events(Day, zone, freeToday: true);

        bool Today(Themia.Core.Office.CalendarEvent e) => !e.AllDay && DateOnly.FromDateTime(e.Start.LocalDateTime) == Day;
        Assert.DoesNotContain(free, Today);
        Assert.Equal(5, busy.Count(Today));
        Assert.Equal(busy.Where(e => !Today(e)).Select(e => e.Id), free.Select(e => e.Id));
    }

    [Fact]
    public void S2054_the_calendar_seam_filters_to_the_range_and_holds_the_problem_from_twenty_minutes_ago()
    {
        var data = new SampleCalendarData(stale: true);
        var today = SampleDay.Today;

        var slice = data.Slice(today, today, TimeZoneInfo.Local);

        Assert.Contains(slice.Events, e => e.Id == SampleSchedule.NextMeetingId);
        Assert.All(slice.Events, e => Assert.True(e.AllDay ? e.FirstDay <= today && e.EndDay > today : e.Start.LocalDateTime.Date <= today.ToDateTime(TimeOnly.MinValue) && e.End.LocalDateTime.Date >= today.ToDateTime(TimeOnly.MinValue)));
        var problem = Assert.Single(slice.Problems);
        Assert.Equal(SampleSchedule.WorkAccount, problem.Account);
        Assert.Equal(SampleDay.MinutesAgo(20), problem.At);
        Assert.Empty(new SampleCalendarData(empty: true).Slice(today, today.AddDays(30), TimeZoneInfo.Local).Events);
    }

    [Fact]
    public void S2056_a_price_series_is_a_seeded_walk_of_small_moves_ending_at_its_last_value()
    {
        var usd = SampleSeries.Walk("ecb-USD", 63, 1.1584, 0.0035);

        Assert.Equal(usd, SampleSeries.Walk("ecb-USD", 63, 1.1584, 0.0035));
        Assert.NotEqual(usd, SampleSeries.Walk("ecb-GBP", 63, 1.1584, 0.0035));
        Assert.Equal(63, usd.Count);
        Assert.Equal(1.1584, usd[^1], 10);
        var steps = usd.Zip(usd.Skip(1), (a, b) => Math.Abs(Math.Log(b / a))).ToList();
        Assert.All(steps, s => Assert.True(s <= (4 * 0.0035) + (0.03 * 0.2), $"step {s}"));
        Assert.True(steps.Count(s => s > 0.0005) > steps.Count / 2, "it moves most days");
        Assert.True(steps.Zip(steps.Skip(1), (a, b) => Math.Abs(a - b)).Distinct().Count() > 50, "not a regular curve");
    }

    [Fact]
    public void S2056_the_sample_pictures_are_ten_embedded_jpegs_each_named_by_its_slug()
    {
        Assert.Equal(10, SamplePictures.Count);
        Assert.Equal(SamplePictures.Count, SamplePictures.Names.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(SamplePictures.Count, SamplePictures.Slugs.Distinct(StringComparer.Ordinal).Count());
        Assert.All(SamplePictures.All, picture =>
        {
            Assert.Matches("^[a-z0-9]+(-[a-z0-9]+)*$", picture.Slug);
            var words = picture.Slug.Replace('-', ' ');
            Assert.Equal(char.ToUpperInvariant(words[0]) + words[1..] + ".png", picture.Name);

            var bytes = picture.Bytes();
            Assert.True(bytes.Length > 10_000, $"{picture.Slug}: {bytes.Length} bytes");
            Assert.Equal([0xFF, 0xD8], bytes[..2]);
            Assert.Equal([0xFF, 0xD9], bytes[^2..]);
        });
        Assert.Same(SamplePictures.All[3], SamplePictures.At(3 + SamplePictures.Count));
    }

    [Fact]
    public void S2056_the_album_cover_is_a_square_of_one_of_the_pictures()
    {
        var crop = SamplePictures.CoverCrop;

        Assert.Contains(SamplePictures.Cover, SamplePictures.All);
        Assert.Equal(SamplePictures.CoverSlug, SamplePictures.Cover.Slug);
        Assert.InRange(crop.X, 0, 1);
        Assert.InRange(crop.Y, 0, 1);
        Assert.InRange(crop.X + crop.Width, 0, 1);
        Assert.InRange(crop.Y + crop.Height, 0, 1);
        Assert.Equal(crop.Height, crop.Width * SamplePictures.Aspect, 6);
    }

    [Fact]
    public void S2056_every_sample_picture_is_credited_in_the_notices_and_listed_with_the_store_wallpapers()
    {
        var notices = File.ReadAllLines(RepoFiles.At("THIRD-PARTY-NOTICES.md"));
        using var listed = System.Text.Json.JsonDocument.Parse(File.ReadAllText(RepoFiles.At("store", "wallpapers.json")));
        var wallpapers = listed.RootElement.GetProperty("wallpapers").EnumerateArray()
            .ToDictionary(w => w.GetProperty("name").GetString()!, StringComparer.Ordinal);

        Assert.All(SamplePictures.All, picture =>
        {
            var line = Assert.Single(notices, l => l.Contains($"`{picture.Slug}.jpg`", StringComparison.Ordinal));
            Assert.Contains($"by {picture.Author},", line, StringComparison.Ordinal);
            Assert.Contains(picture.Page.ToString(), line, StringComparison.Ordinal);
            Assert.Contains("Unsplash License (https://unsplash.com/license)", line, StringComparison.Ordinal);

            Assert.True(wallpapers.TryGetValue(picture.Slug, out var wallpaper), $"store/wallpapers.json lists no {picture.Slug}");
            Assert.Equal(picture.Author, wallpaper.GetProperty("author").GetString());
            Assert.Equal(picture.Page.ToString(), wallpaper.GetProperty("page").GetString());
            Assert.Equal("Unsplash License", wallpaper.GetProperty("licence").GetString());
        });
    }

    [Theory]
    [InlineData(1600, 900, 1280, 800, 1423, 800)]
    [InlineData(1600, 900, 100, 400, 712, 400)]
    [InlineData(1600, 900, 1600, 900, 1600, 900)]
    [InlineData(1600, 900, 3840, 2160, 3840, 2160)]
    public void S2056_a_picture_fills_its_box_scaled_to_cover_it_with_its_middle_kept(int width, int height, int boxWidth, int boxHeight, int scaledWidth, int scaledHeight)
    {
        var fit = PictureFit.Cover(width, height, PictureCrop.Whole, boxWidth, boxHeight);

        Assert.Equal((scaledWidth, scaledHeight), (fit.ScaledWidth, fit.ScaledHeight));
        Assert.InRange(fit.X, 0, fit.ScaledWidth - boxWidth);
        Assert.InRange(fit.Y, 0, fit.ScaledHeight - boxHeight);
        Assert.InRange(Math.Abs((fit.X + (boxWidth / 2.0)) - (fit.ScaledWidth / 2.0)), 0, 1);
        Assert.InRange(Math.Abs((fit.Y + (boxHeight / 2.0)) - (fit.ScaledHeight / 2.0)), 0, 1);
    }

    [Fact]
    public void S2056_the_album_cover_is_its_crop_scaled_to_the_square_asked()
    {
        var fit = PictureFit.Cover(1600, 900, SamplePictures.CoverCrop, 600, 600);

        // The crop is 800 × 800 from x 550: three quarters of it is the 600 square, from x 412.5 of the 1200 × 675 picture.
        Assert.Equal((1200, 675), (fit.ScaledWidth, fit.ScaledHeight));
        Assert.InRange(fit.X, 412, 413);
        Assert.Equal(0, fit.Y);
    }

    [Fact]
    public void S2210_a_sample_wallpaper_is_found_by_its_slug_and_an_unknown_slug_is_none()
    {
        Assert.All(SamplePictures.All, picture => Assert.Same(picture, SamplePictures.Find(picture.Slug)));
        Assert.Equal(SamplePictures.All.Select(p => p.Slug), SamplePictures.Slugs);
        Assert.Null(SamplePictures.Find("nowhere"));
        Assert.Null(SamplePictures.Find("Warm-mountains"));
    }

    [Fact]
    public void S2056_the_sample_folder_is_written_fresh_with_each_files_size_and_age_and_nothing_else()
    {
        var name = "test-" + Guid.NewGuid().ToString("n");
        var path = SampleFiles.Write(name, [new("a.txt", 10, 1), new("Sub", 0, 2, IsFolder: true)]);
        Assert.NotNull(path);

        try
        {
            File.WriteAllText(Path.Combine(path, "stray.txt"), "x");
            path = SampleFiles.Write(name, SampleFiles.Documents);
            Assert.NotNull(path);

            Assert.False(File.Exists(Path.Combine(path, "stray.txt")));
            Assert.Equal(SampleFiles.Documents.Count, Directory.GetFileSystemEntries(path).Length);
            var pptx = SampleFiles.Documents.First(f => f.Name.EndsWith(".pptx", StringComparison.Ordinal));
            var info = new FileInfo(Path.Combine(path, pptx.Name));
            Assert.Equal(pptx.Size, info.Length);
            Assert.Equal(SampleDay.Now.AddHours(-pptx.HoursAgo).UtcDateTime, info.LastWriteTimeUtc, TimeSpan.FromSeconds(2));
        }
        finally
        {
            Directory.Delete(path!, recursive: true);
        }
    }

    /// <summary>
    /// [S-15163] A render's second folder card wrote the documents again while the first one listed them (a file open): the
    /// delete under it failed, the write gave null and the card kept the user's own profile folder. The same files written
    /// again are the folder already there, untouched, in this process's own folder.
    /// </summary>
    [Fact]
    public void S15163_the_same_sample_written_again_is_the_folder_already_there_in_this_process_own()
    {
        var name = "test-" + Guid.NewGuid().ToString("n");
        var path = SampleFiles.Write(name, SampleFiles.Documents);
        Assert.NotNull(path);

        try
        {
            Assert.Equal(Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture), Path.GetFileName(Path.GetDirectoryName(path)));
            var first = SampleFiles.Documents.First(f => !f.IsFolder);
            using (new FileStream(Path.Combine(path, first.Name), FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Assert.Equal(path, SampleFiles.Write(name, SampleFiles.Documents));
            }

            Assert.Equal(SampleFiles.Documents.Count, Directory.GetFileSystemEntries(path).Length);
        }
        finally
        {
            Directory.Delete(path!, recursive: true);
        }
    }

    [Fact]
    public void S20480_only_this_processs_sample_folders_are_a_previews_to_list()
    {
        var path = Themia.Sdk.Samples.SampleFiles.Write("Held", []);
        Assert.NotNull(path);
        Assert.True(Themia.Sdk.Samples.SampleFiles.Holds(path));
        Assert.True(Themia.Sdk.Samples.SampleFiles.Holds(System.IO.Path.Combine(path, "Archive")));
        Assert.False(Themia.Sdk.Samples.SampleFiles.Holds(System.IO.Path.Combine(path, "..", "..", "..", "Other")));
        Assert.False(Themia.Sdk.Samples.SampleFiles.Holds(System.IO.Path.GetTempPath()));
        Assert.False(Themia.Sdk.Samples.SampleFiles.Holds(string.Empty));
    }

    [Fact]
    public void S24456_every_symbol_has_a_sample_session_of_its_own_the_same_each_time()
    {
        string[] symbols = ["", "AAPL", "AMZN", "NVDA", "GOOGL", "SAP.DE"];
        var quotes = symbols.Select(s => SampleQuote.Of(s).Value!).ToList();

        Assert.Equal(["MSFT", .. symbols.Skip(1)], quotes.Select(q => q.Symbol));
        Assert.Equal(SampleQuote.Quote(rising: true).Value!.Bars, quotes[0].Bars);
        Assert.Equal(quotes[1].Bars, SampleQuote.Of("AAPL").Value!.Bars);

        // The shape, whatever the price: how far along each session stands above its own start.
        Assert.Equal(symbols.Length, quotes.Select(q => string.Join(' ', q.Bars.Select(b => (b.Close / q.Bars[0].Close).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)))).Distinct().Count());
        Assert.All(quotes, q => Assert.All(q.Bars, b => Assert.InRange(b.Close, 1, 1000)));
        Assert.True(quotes[1].ChangePercent > 0 && quotes[3].ChangePercent < 0);
    }
}
