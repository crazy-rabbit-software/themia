using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Xunit;
using Page = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.Core.Tests;

/// <summary>[S-20122]..[S-20125] The settings' inputs as rules: the steps, a moment, a length of time.</summary>
public sealed class SettingsInputTests
{
    private static readonly (int Value, string Text)[] Minutes = [(15, "Every 15 minutes"), (30, "Every 30 minutes"), (60, "Every hour")];

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(9)]
    public void S20500_every_stop_stands_as_far_from_the_next_the_ends_half_a_thumb_in(int stops)
    {
        const double thumb = 18;
        var at = Enumerable.Range(0, stops).Select(s => Page.StopAt(s, stops, Page.SlideTrack, thumb)).ToList();

        Assert.Equal(thumb / 2, at[0]);
        Assert.Equal(Page.SlideTrack - (thumb / 2), at[^1], 6);
        Assert.All(at.Zip(at.Skip(1)), pair => Assert.Equal((Page.SlideTrack - thumb) / (stops - 1), pair.Second - pair.First, 6));
        Assert.Equal(thumb / 2, Page.StopAt(0, 1, Page.SlideTrack, thumb));
    }

    [Fact]
    public void S20501_a_button_alone_in_an_opened_card_starts_its_words_where_the_rows_names_do()
    {
        foreach (var level in new[] { 0, 1, 2 })
        {
            Assert.Equal(Page.WordsAt(level), Page.FootAt(level) + Page.FootPad);
        }
    }

    /// <summary>[S-20640] [S-20641] What a row opens starts where its name does, on the page and in a section a step in, dragged or not.</summary>
    [Fact]
    public void S20640_what_a_row_opens_starts_at_its_name_and_a_handle_moves_no_name()
    {
        foreach (var level in new[] { 0, 1, 2 })
        {
            Assert.Equal(Page.WordsAt(level), Page.WordsAt(SettingsRows.Opened(level)));
            Assert.Equal(Page.IndentStep, Page.WordsAt(SettingsRows.Opened(level, inset: true)) - Page.WordsAt(level));
        }

        Assert.True(Page.HandleIn + Page.Handle <= Page.IconAt, "the handle runs into the icon");
    }

    [Theory]
    [InlineData(@"D:\Photos\Harbour.png", 40, @"D:\Photos\Harbour.png")]
    [InlineData(@"D:\Northwind\Photos\Harbour.png", 20, @"…\Photos\Harbour.png")]
    [InlineData(@"D:\Northwind\Photos\Harbour.png", 19, @"…\Harbour.png")]
    [InlineData(@"D:\Northwind\Photos\", 10, @"…\Photos\")]
    [InlineData(@"\\server\share\Harbour.png", 19, @"…\share\Harbour.png")]
    [InlineData("https://example.com/feeds/news.xml", 10, "…/news.xml")]
    [InlineData(@"D:\A long name of a picture.png", 12, "…picture.png")]
    [InlineData("no separator at all", 7, "…at all")]
    [InlineData("anything", 0, "…")]
    public void S20502_a_path_too_long_keeps_its_end(string path, int room, string shown)
        => Assert.Equal(shown, PathWords.End(path, text => text.Length <= room));

    [Fact]
    public void S20502_a_name_is_never_cut_inside_a_letter()
        => Assert.Equal("….png", PathWords.End("D:\\a\U0001F600.png", text => text.Length <= 6));

    [Fact]
    public void S20122_steps_stand_at_the_value_that_holds_and_say_its_words()
    {
        var picked = new List<int>();
        var line = SettingsSteps.Of("k", "Weather", null, Minutes, 30, picked.Add);

        Assert.Equal(1, line.At);
        Assert.Equal("Every 30 minutes", line.Value);
        line.Stops[1].Pick(); // the one that holds changes nothing
        line.Stops[2].Pick();
        Assert.Equal([60], picked);
        Assert.Equal("Mixed", (line with { At = -1, ValueText = "Mixed" }).Value);
        Assert.Null((line with { At = -1 }).Value);
    }

    [Theory]
    [InlineData(5, 0)]
    [InlineData(15, 0)]
    [InlineData(45, 1)]
    [InlineData(500, 2)]
    public void S20122_a_value_between_two_stops_stands_at_the_last_it_reaches(int value, int at)
    {
        var picked = new List<int>();
        var line = SettingsSteps.Of("k", "Weather", null, Minutes, value, picked.Add);

        Assert.Equal(at, line.At);

        // Off its stops, the stop it stands at is a change too.
        line.Stops[at].Pick();
        Assert.Equal(value == 15 ? 0 : 1, picked.Count);
    }

    [Fact]
    public void S20124_a_moment_is_typed_as_a_day_a_time_or_both()
    {
        DateOnly day = new(2026, 12, 24);
        TimeOnly time = new(18, 30);

        Assert.Equal((day, (TimeOnly?)null), MomentEntry.Read(MomentParts.Date, "24.12.2026", null, null));
        Assert.Equal(((DateOnly?)null, time), MomentEntry.Read(MomentParts.Time, "6:30 pm", null, null));
        Assert.Equal((day, time), MomentEntry.Read(MomentParts.Both, "2026-12-24 18:30", null, null));
        Assert.Equal((day, time), MomentEntry.Read(MomentParts.Both, "24.12.2026, 6:30 pm", null, null));
        Assert.Equal((day, time), MomentEntry.Read(MomentParts.Both, "2026-12-24", null, time));
        Assert.Equal((day, TimeOnly.MinValue), MomentEntry.Read(MomentParts.Both, "2026-12-24", null, null));
        Assert.Equal((day, time), MomentEntry.Read(MomentParts.Both, "18:30", day, null));

        Assert.Null(MomentEntry.Read(MomentParts.Both, "18:30", null, null)); // no day to fall on
        Assert.Null(MomentEntry.Read(MomentParts.Date, "12/11/2026", null, null)); // two days in two countries
        Assert.Null(MomentEntry.Read(MomentParts.Time, "25:00", null, null));
        Assert.Null(MomentEntry.Read(MomentParts.Both, "soon", day, time));
    }

    [Theory]
    [InlineData(MomentParts.Date)]
    [InlineData(MomentParts.Time)]
    [InlineData(MomentParts.Both)]
    public void S20124_what_the_box_holds_to_type_in_reads_back_as_itself(MomentParts parts)
    {
        DateOnly? day = parts == MomentParts.Time ? null : new DateOnly(2027, 2, 3);
        TimeOnly? time = parts == MomentParts.Date ? null : new TimeOnly(0, 5);

        Assert.Equal((day, time), MomentEntry.Read(parts, MomentEntry.Typable(parts, day, time), null, null));
        Assert.Equal(string.Empty, MomentEntry.Typable(parts, null, null));
        Assert.Null(MomentEntry.Shown(parts, null, null));
        Assert.NotNull(MomentEntry.Shown(parts, day, time));
    }

    [Fact]
    public void S20124_the_keys_move_through_the_month_and_stop_at_the_calendars_ends()
    {
        DateOnly day = new(2026, 12, 24); // a Thursday
        DateOnly To(MomentKey key, bool mirrored = false) => MomentEntry.Move(day, key, WeekStartDay.Monday, mirrored)!.Value;

        Assert.Equal(23, To(MomentKey.Left).Day);
        Assert.Equal(25, To(MomentKey.Left, mirrored: true).Day);
        Assert.Equal(new DateOnly(2026, 12, 31), To(MomentKey.Down));
        Assert.Equal(new DateOnly(2027, 1, 24), To(MomentKey.PageDown));
        Assert.Equal(new DateOnly(2026, 12, 21), To(MomentKey.Home));
        Assert.Equal(new DateOnly(2026, 12, 27), To(MomentKey.End));
        Assert.Null(MomentEntry.Move(DateOnly.MaxValue, MomentKey.Right, WeekStartDay.Monday));
        Assert.Null(MomentEntry.Move(DateOnly.MinValue, MomentKey.PageUp, WeekStartDay.Monday));
    }

    [Fact]
    public void S20124_a_picked_hour_keeps_the_minutes_and_a_picked_half_the_hour()
    {
        TimeOnly held = new(18, 35);

        Assert.Equal(new TimeOnly(7, 35), MomentEntry.WithHour(held, 7));
        Assert.Equal(new TimeOnly(18, 5), MomentEntry.WithMinute(held, 5));
        Assert.Equal(new TimeOnly(6, 35), MomentEntry.WithHalf(held, pm: false));
        Assert.Equal(new TimeOnly(18, 35), MomentEntry.WithHalf(held, pm: true));
        Assert.Equal(new TimeOnly(9, 0), MomentEntry.WithHour(null, 9));

        Assert.Equal(["12", "1", "11"], new[] { 12, 13, 23 }.Select(h => MomentEntry.HourText(h, use24: false)));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public void S23310_every_number_on_the_dial_is_read_where_it_stands(bool use24, bool pm)
    {
        foreach (var size in new[] { 200.0, 232.0 })
        {
            foreach (var part in Enum.GetValues<DialPart>())
            {
                var numbers = ClockDial.Numbers(part, use24, pm);
                Assert.Equal(part == DialPart.Hour && use24 ? 24 : 12, numbers.Distinct().Count());
                Assert.All(numbers, n =>
                {
                    var (x, y) = ClockDial.At(part, n, use24, size);
                    var half = ClockDial.Handle(size) / 2;
                    Assert.InRange(x, half, size - half);
                    Assert.InRange(y, half, size - half);
                    Assert.Equal(n, ClockDial.Read(part, x, y, size, use24, pm, fives: true));
                });
            }

            Assert.All(Enumerable.Range(0, 60), m =>
            {
                var (x, y) = ClockDial.At(DialPart.Minute, m, use24, size);
                Assert.Equal(m, ClockDial.Read(DialPart.Minute, x, y, size, use24, pm, fives: false));
            });
        }
    }

    [Fact]
    public void S24011_a_dial_by_the_quarter_has_four_numbers_and_reads_nothing_between_them()
    {
        Assert.Equal([0, 15, 30, 45], ClockDial.Numbers(DialPart.Minute, use24: true, pm: false, step: 15));
        Assert.Equal(24, ClockDial.Numbers(DialPart.Hour, use24: true, pm: false, step: 15).Count);
        foreach (var fives in new[] { true, false })
        {
            Assert.Equal([0, 15, 30, 45], Enumerable.Range(0, 60).Select(m =>
            {
                var (x, y) = ClockDial.At(DialPart.Minute, m, true, 200);
                return ClockDial.Read(DialPart.Minute, x, y, 200, true, false, fives, step: 15)!.Value;
            }).Distinct().Order());
        }

        TimeOnly held = new(8, 45);
        Assert.Equal((new TimeOnly(8, 0), new TimeOnly(8, 30)), (ClockDial.Step(held, DialPart.Minute, 1, far: false, step: 15), ClockDial.Step(held, DialPart.Minute, -1, far: true, step: 15)));
        Assert.Equal(new TimeOnly(9, 45), ClockDial.Step(held, DialPart.Hour, 1, far: false, step: 15));
    }

    [Fact]
    public void S23310_a_dial_has_twelve_at_the_top_midnight_inside_and_nothing_in_its_middle()
    {
        Assert.Equal((100, 19), ClockDial.At(DialPart.Hour, 12, use24: true, 200));
        Assert.Equal((100, 49), ClockDial.At(DialPart.Hour, 0, use24: true, 200));
        Assert.Equal((100, 19), ClockDial.At(DialPart.Hour, 0, use24: false, 200));
        Assert.Null(ClockDial.Read(DialPart.Minute, 101, 99, 200, true, false, fives: true));

        // Pressed between two numbers the nearest of them; dragged there, the minute itself.
        var (x, y) = ClockDial.At(DialPart.Minute, 58, true, 200);
        Assert.Equal(0, ClockDial.Read(DialPart.Minute, x, y, 200, true, false, fives: true));
        Assert.Equal(58, ClockDial.Read(DialPart.Minute, x, y, 200, true, false, fives: false));
    }

    [Fact]
    public void S23311_the_keys_go_round_the_dial_each_hand_alone()
    {
        TimeOnly held = new(23, 58);

        Assert.Equal(new TimeOnly(0, 58), ClockDial.Step(held, DialPart.Hour, 1, far: false));
        Assert.Equal(new TimeOnly(11, 58), ClockDial.Step(held, DialPart.Hour, 1, far: true));
        Assert.Equal(new TimeOnly(23, 3), ClockDial.Step(held, DialPart.Minute, 1, far: true));
        Assert.Equal(new TimeOnly(23, 59), ClockDial.Step(new TimeOnly(23, 0), DialPart.Minute, -1, far: false));
        Assert.Equal(new TimeOnly(23, 0), ClockDial.Step(TimeOnly.MinValue, DialPart.Hour, -1, far: false));
    }

    [Fact]
    public void S23312_the_title_goes_up_to_the_months_and_the_years_and_a_pick_comes_down_again()
    {
        Assert.Equal((CalendarLevel.Months, CalendarLevel.Years, CalendarLevel.Years), (MomentCalendar.Up(CalendarLevel.Days), MomentCalendar.Up(CalendarLevel.Months), MomentCalendar.Up(CalendarLevel.Years)));
        Assert.Equal((CalendarLevel.Months, CalendarLevel.Days), (MomentCalendar.Down(CalendarLevel.Years), MomentCalendar.Down(CalendarLevel.Months)));

        DateOnly shown = new(2026, 12, 24);
        Assert.Equal(Enumerable.Range(1, 12).Select(m => (DateOnly?)new DateOnly(2026, m, 1)), MomentCalendar.Of(CalendarLevel.Months, shown));
        Assert.Equal(Enumerable.Range(2019, 12).Select(y => (DateOnly?)new DateOnly(y, 12, 1)), MomentCalendar.Of(CalendarLevel.Years, shown));

        // The calendar's two ends have no year before or after them.
        Assert.Equal(2, MomentCalendar.Of(CalendarLevel.Years, DateOnly.MinValue).Count(d => d is null));
        Assert.Null(MomentCalendar.Of(CalendarLevel.Years, DateOnly.MaxValue)[^1]);
    }

    [Fact]
    public void S23312_the_keys_move_through_the_months_and_the_years()
    {
        DateOnly from = new(2026, 12, 24);
        DateOnly? To(CalendarLevel level, MomentKey key, bool mirrored = false) => MomentCalendar.Move(level, from, key, mirrored);

        Assert.Equal(new DateOnly(2027, 1, 1), To(CalendarLevel.Months, MomentKey.Right));
        Assert.Equal(new DateOnly(2026, 11, 1), To(CalendarLevel.Months, MomentKey.Right, mirrored: true));
        Assert.Equal(new DateOnly(2026, 8, 1), To(CalendarLevel.Months, MomentKey.Up));
        Assert.Equal(new DateOnly(2025, 12, 1), To(CalendarLevel.Months, MomentKey.PageUp));
        Assert.Equal(new DateOnly(2026, 1, 1), To(CalendarLevel.Months, MomentKey.Home));
        Assert.Equal(new DateOnly(2030, 12, 1), To(CalendarLevel.Years, MomentKey.Down));
        Assert.Equal(new DateOnly(2036, 12, 1), To(CalendarLevel.Years, MomentKey.PageDown));
        Assert.Equal(new DateOnly(2029, 12, 1), To(CalendarLevel.Years, MomentKey.End));
        Assert.Null(MomentCalendar.Move(CalendarLevel.Months, DateOnly.MaxValue, MomentKey.Right));
        Assert.Null(MomentCalendar.Move(CalendarLevel.Years, DateOnly.MinValue, MomentKey.Up));
    }

    [Fact]
    public void S20124_a_moment_stores_a_change_only()
    {
        var days = new List<DateOnly>();
        var moments = new List<DateTime>();
        DateOnly held = new(2026, 12, 24);
        var day = SettingsMoment.Day("d", "Date", null, held, days.Add);
        var both = SettingsMoment.Both("m", "At", null, null, moments.Add);

        day.Set(held, null);
        day.Set(null, null);
        day.Set(held.AddDays(1), null);
        Assert.Equal([held.AddDays(1)], days);

        both.Set(held, null);
        both.Set(held, new TimeOnly(18, 30));
        Assert.Equal([new DateTime(2026, 12, 24, 18, 30, 0)], moments);
    }

    [Theory]
    [InlineData("90", DurationUnit.Minutes, 90.0)]
    [InlineData("90 min", DurationUnit.Minutes, 90.0)]
    [InlineData("1h 30m", DurationUnit.Minutes, 90.0)]
    [InlineData("1,5 h", DurationUnit.Minutes, 90.0)]
    [InlineData("1:30", DurationUnit.Minutes, 90.0)]
    [InlineData("90 s", DurationUnit.Minutes, 1.5)]
    [InlineData("90", DurationUnit.Seconds, 90.0)]
    [InlineData("2 min", DurationUnit.Seconds, 120.0)]
    [InlineData("1 30", DurationUnit.Minutes, null)]
    [InlineData("1:75", DurationUnit.Minutes, null)]
    [InlineData("5 apples", DurationUnit.Minutes, null)]
    [InlineData("min", DurationUnit.Minutes, null)]
    [InlineData("", DurationUnit.Minutes, null)]
    public void S20125_a_length_of_time_is_typed_with_or_without_its_unit(string typed, DurationUnit unit, double? read)
        => Assert.Equal(read, DurationEntry.Read(typed, unit));

    [Theory]
    [InlineData(45, DurationUnit.Minutes)]
    [InlineData(90, DurationUnit.Minutes)]
    [InlineData(600, DurationUnit.Minutes)]
    [InlineData(45, DurationUnit.Seconds)]
    [InlineData(90, DurationUnit.Seconds)]
    [InlineData(5400, DurationUnit.Seconds)]
    public void S20125_what_the_box_writes_reads_back_as_itself(int value, DurationUnit unit)
        => Assert.Equal(value, DurationEntry.Read(DurationEntry.Format(value, unit), unit));
}
