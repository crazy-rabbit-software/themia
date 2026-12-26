using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.Timers;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21510]..[S-21518] What stands where on the card of the alarm and the timers, and their bar, at every size.</summary>
public sealed class TimeFrameTests
{
    private static readonly string[] Days = ["Su", "Mo", "Tu", "We", "Th", "Fr", "Sa"];

    private static TimeAction Act(string name, bool main = false) => new("x", name, () => { }) { Main = main };

    private static TimeShown Timer(TimeBar? bar = null) => new()
    {
        Names = ["Stopwatch"],
        Figure = "24:35",
        Short = ["24:35", "24\u2032"],
        Line = ["Lap 25, 0:12", "Lap 25"],
        Actions = [Act("Pause", true) with { InBar = true }, Act("Lap") with { InBar = true }, Act("Reset")],
        Bar = bar ?? TimeBar.Of(0.4),
    };

    private static TimeShown Alarm() => new()
    {
        Names = ["Wake up"],
        Figure = "6:45 AM",
        Short = ["6:45"],
        Line = ["Monday, in 2d 20h", "Mon, in 2d 20h", "in 2d 20h"],
        Actions = [Act("Switch off") with { On = true }],
        Bar = new TimeBar([.. Days.Select(_ => new TimeBlock(1, 1))])
        {
            Labels = [[.. Days.Select(d => new TimeLabel(d))], [.. Days.Select(d => new TimeLabel(d[..1]))]],
        },
    };

    private static TimeShown Ringing() => Alarm() with
    {
        Role = ColourRole.Caution,
        Actions = [],
        Bar = null,
        Answers = [Act("Snooze", true) with { Word = "Snooze", LongWord = "Snooze 10m" }, Act("Dismiss") with { Word = "Dismiss" }],
    };

    private static TimeShown Countdown() => new() { Names = ["Launch"], Figure = "3d 5h", Short = ["3d 5h", "3d"], Line = ["Mon, Dec 28, 4:00 PM", "Mon, Dec 28"], LineUntitled = true, Bar = TimeBar.Of(0.4) };

    private static TimeShown Sentence() => new() { Names = ["Focus session"], Line = ["A Windows focus session is on", "On in Windows"] };

    private static TimeShown Of(string kind) => kind switch
    {
        "timer" => Timer(),
        "nothing to draw yet" => Timer(new TimeBar([]) { Columns = 12 }),
        "alarm" => Alarm(),
        "ringing" => Ringing(),
        "countdown" => Countdown(),
        _ => Sentence(),
    };

    public static TheoryData<string> Kinds => ["timer", "nothing to draw yet", "alarm", "ringing", "countdown", "sentence"];

    private static string Slots(IEnumerable<TimeSpot> spots) => string.Join(' ', spots.Select(s => s.Slot).Order().Distinct());

    private static string Said(IEnumerable<TimeSpot> spots, TimeSlot slot) => string.Concat(spots.Where(s => s.Slot == slot).SelectMany(s => s.Runs).Select(r => r.Text));

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S21512_every_part_is_whole_inside_and_clear_of_the_others_and_a_larger_card_never_says_less(string kind)
    {
        var faults = TimerWalk.Faults(Of(kind));
        Assert.True(faults.Count == 0, $"{faults.Count}: {string.Join("; ", faults.Take(12))}");
    }

    [Fact]
    public void S24107_under_its_title_bar_the_body_is_the_bar_alone()
    {
        // Owner, 2026-12-26: "should not show the would end in the body, they should show it in the header. the body is just the progress bar then."
        Assert.Equal(new(12, 12, 276, 76), Assert.Single(TimerWalk.Fit(Timer().UnderBar, 300, 130)).Box);

        // Larger it is the same one larger: nothing joins.
        Assert.Equal((TimeSlot.Bar, new GraphBox(12, 12, 576, 346)), TimerWalk.Fit(Timer().UnderBar, 600, 400).Select(s => (s.Slot, s.Box)).Single());

        // A title bar too narrow for the buttons leaves them over the bar, never the words.
        var narrow = TimerWalk.Fit(Timer(), 300, 130);
        Assert.Equal("Bar Button", Slots(narrow));
        Assert.Equal([196, 228, 260], narrow.Where(s => s.Slot == TimeSlot.Button).Select(s => s.Box.X));
    }

    [Fact]
    public void S24107_the_title_bar_says_the_line_after_the_title_and_what_stood_there_before_it()
    {
        Assert.Equal(["Lap 25, 0:12", "Lap 25"], Timer().Asides);
        Assert.Equal(["2 of 4 \u00B7 Lap 25, 0:12", "2 of 4 \u00B7 Lap 25", "2 of 4"], (Timer() with { Aside = "2 of 4" }).Asides);

        // With nothing to draw the body says it, and a countdown's day is only a card's without a title bar.
        Assert.Empty(Timer(new TimeBar([]) { Columns = 12 }).Asides);
        Assert.Empty(Sentence().Asides);
        Assert.Empty(Countdown().Asides);
    }

    [Theory]
    [InlineData(150, 60)]
    [InlineData(300, 60)]
    public void S21510_too_low_for_both_the_bar_stands_alone_with_the_title_bar_and_without(int width, int height)
    {
        foreach (var hidden in new[] { false, true })
        {
            Assert.Equal("Bar", Slots(TimerWalk.Fit(Timer(), width, height, hidden).Where(s => s.Slot != TimeSlot.Label)));
            Assert.Equal("Bar", Slots(TimerWalk.Fit(Countdown(), width, height, hidden)));
        }
    }

    [Fact]
    public void S21510_with_nothing_to_draw_yet_a_low_card_says_its_words_and_is_never_empty()
    {
        var idle = Timer(new TimeBar([]) { Columns = 12 }) with { Line = ["No laps yet"] };
        foreach (var hidden in new[] { false, true })
        {
            Assert.Contains(TimerWalk.Fit(idle, 150, 60, hidden), s => s.Slot is TimeSlot.Line or TimeSlot.Figure);
        }
    }

    [Fact]
    public void S21512_a_card_too_small_for_any_word_has_the_kinds_glyph()
    {
        var sentence = Sentence() with { Mark = "x" };
        Assert.Equal("Mark", Slots(TimerWalk.Fit(sentence, 20, 20)));
        Assert.Equal("Mark", Slots(TimerWalk.Fit(sentence, 60, 160)));
        Assert.Equal("Line", Slots(TimerWalk.Fit(sentence, 300, 130)));
    }

    [Fact]
    public void S21510_without_its_title_bar_the_line_says_the_time_too()
    {
        var spots = TimerWalk.Fit(Timer(), 300, 130, hidden: true);
        Assert.Equal("Figure Line Bar Button", Slots(spots));
        Assert.Equal(("24:35", "Lap 25, 0:12"), (Said(spots, TimeSlot.Figure), Said(spots, TimeSlot.Line)));
    }

    [Fact]
    public void S21530_a_line_for_the_card_without_a_title_bar_stands_only_there()
    {
        Assert.Equal("Bar", Slots(TimerWalk.Fit(Countdown(), 300, 130)));
        Assert.Equal("Mon, Dec 28, 4:00 PM", Said(TimerWalk.Fit(Countdown(), 300, 130, hidden: true), TimeSlot.Line));

        // One with no bar to draw says its day under the title bar too.
        Assert.Equal("Line", Slots(TimerWalk.Fit(Countdown() with { Bar = null }, 300, 130)));
    }

    [Theory]
    [InlineData(300, 3)]
    [InlineData(230, 3)]
    [InlineData(200, 1)]
    [InlineData(150, 1)]
    public void S21513_all_its_buttons_stand_beside_a_hundred_for_the_words_else_the_first_alone(int width, int count)
        => Assert.Equal(count, TimerWalk.Fit(Timer(), width, 130).Count(s => s.Slot == TimeSlot.Button));

    [Fact]
    public void S21512_the_longest_wording_that_is_whole_stands_and_none_is_cut()
    {
        Assert.Equal("Mon, in 2d 20h", Said(TimerWalk.Fit(Alarm(), 200, 130, hidden: true), TimeSlot.Line));
        Assert.Equal("Monday, in 2d 20h", Said(TimerWalk.Fit(Alarm(), 300, 130, hidden: true), TimeSlot.Line));
        Assert.Equal(string.Empty, Said(TimerWalk.Fit(Alarm(), 100, 130, hidden: true), TimeSlot.Line));
        Assert.Equal("On in Windows", Said(TimerWalk.Fit(Sentence(), 150, 60), TimeSlot.Line));
    }

    [Fact]
    public void S21520_the_answers_fill_the_body_as_words_and_a_narrow_one_as_glyphs_under_each_other()
    {
        var spots = TimerWalk.Fit(Ringing(), 300, 130);
        Assert.Equal(["Snooze 10m", "Dismiss"], spots.Select(s => s.Word));
        Assert.All(spots, s => Assert.Equal((TimeSlot.Answer, 134.0, 76.0), (s.Slot, s.Box.Width, s.Box.Height)));
        var small = TimerWalk.Fit(Ringing(), 60, 100).Where(s => s.Slot == TimeSlot.Answer).ToList();
        Assert.Equal(["", ""], small.Select(s => s.Word));
        Assert.True(small[1].Box.Y > small[0].Box.Y);

        // Wherever two buttons have room a ring can be answered.
        for (var width = 100; width <= 800; width += 10)
        {
            for (var height = 60; height <= 800; height += 10)
            {
                Assert.Equal(2, TimerWalk.Fit(Ringing(), width, height).Count(s => s.Slot == TimeSlot.Answer));
                Assert.Equal(2, TimerWalk.Fit(Ringing(), width, height, hidden: true).Count(s => s.Slot == TimeSlot.Answer));
            }
        }
    }

    [Fact]
    public void S23301_what_the_title_bar_holds_leaves_the_body_and_the_bar_gets_its_room()
    {
        var alarm = Alarm() with { Actions = [Act("Switch off") with { On = true, InBar = true }] };
        var under = TimerWalk.Fit(alarm.UnderBar, 300, 130);
        Assert.Equal("Bar Label", Slots(under));
        Assert.True(under.Single(s => s.Slot == TimeSlot.Bar).Box.Height > TimerWalk.Fit(alarm, 300, 130).Single(s => s.Slot == TimeSlot.Bar).Box.Height);

        // Without a title bar the body has it: it is never out of reach.
        Assert.Contains(TimerWalk.Fit(alarm, 300, 130, hidden: true), s => s.Slot == TimeSlot.Button);
        var faults = TimerWalk.Faults(alarm.UnderBar);
        Assert.True(faults.Count == 0, string.Join("; ", faults.Take(12)));
                Assert.Empty(Timer().UnderBar.Actions);
    }

    [Fact]
    public void S23301_the_title_bar_holds_a_control_only_beside_the_whole_time()
    {
        var toggle = TimeFrameLayout.ControlRoom([Act("Switch off") with { On = true }]);
        Assert.Equal((48, 32, 56, 0), (toggle, TimeFrameLayout.ControlRoom([Act("Start")]), TimeFrameLayout.ControlRoom(Timer().BarActions), TimeFrameLayout.ControlRoom([])));

        // A long name is cut down to 96, no further; a wider line never loses the control again.
        Assert.True(TimeFrameLayout.InBar(96 + 60 + 48, 400, 60, toggle, chevron: false));
        Assert.False(TimeFrameLayout.InBar(96 + 60 + 47, 400, 60, toggle, chevron: false));

        // A bar with a chevron cuts no name, it drops the time: there the whole name has to fit.
        Assert.False(TimeFrameLayout.InBar(400, 400, 60, toggle, chevron: true));
        Assert.True(TimeFrameLayout.InBar(508, 400, 60, toggle, chevron: true));
        Assert.False(TimeFrameLayout.InBar(1000, 40, 0, 0, chevron: false));
    }

    [Fact]
    public void S21518_a_ring_brings_its_ground_and_nothing_else_does()
    {
        Assert.Equal(ColourRole.CautionGround, Ringing().Plate);
        Assert.All(new[] { Timer(), Alarm(), Countdown(), Sentence() }, s => Assert.Null(s.Plate));
    }

    [Fact]
    public void S21521_the_names_stand_under_their_sections_and_the_longest_that_stay_apart()
    {
        var spots = TimerWalk.Fit(Alarm(), 300, 130);
        var names = spots.Where(s => s.Slot == TimeSlot.Label).ToList();
        Assert.Equal(Days, names.Select(s => s.Runs[0].Text));
        var bar = spots.Single(s => s.Slot == TimeSlot.Bar).Box;
        Assert.All(names, n => Assert.True(n.Box.Y >= bar.Y + bar.Height));
        Assert.Equal("SMTWTFS", Said(TimerWalk.Fit(Alarm(), 110, 130), TimeSlot.Label));

        // A bar that would get too low keeps its height and has none.
        Assert.DoesNotContain(TimerWalk.Fit(Alarm(), 300, 100), s => s.Slot == TimeSlot.Label);
    }

    // ---- the bar --------------------------------------------------------------------------------------

    [Fact]
    public void S21514_one_bar_is_its_track_and_over_it_what_is_filled()
    {
        var pieces = TimeBars.Pieces(TimeBar.Of(0.25), 200, 40);
        var track = new GraphBox(0, 0, 200, 40);
        Assert.Equal([new(track, ColourRole.Track) { Track = track, Radius = 12 }, new(new(0, 0, 50, 40), ColourRole.Accent) { Track = track, Radius = 12, Tip = 50 }], pieces);
        Assert.Single(TimeBars.Pieces(TimeBar.Of(0), 200, 40));
        Assert.Equal(4, TimeBars.Pieces(TimeBar.Of(1), 200, 8)[0].Radius);
        Assert.Single(TimeBars.Pieces(TimeBar.Of(double.NaN), 200, 40));
    }

    [Theory]
    [InlineData(7, 276)]
    [InlineData(7, 45)]
    [InlineData(24, 60)]
    public void S21514_sections_fill_the_bar_from_end_to_end_two_apart(int count, int width)
    {
        var spans = TimeBars.Spans([.. Enumerable.Range(1, count).Select(i => new TimeBlock(i % 3 * 5, 0))], width);
        Assert.Equal((0, (double)width), (spans[0].From, spans[^1].To));
        Assert.All(spans.Zip(spans.Skip(1)), p => Assert.True(p.Second.From >= p.First.To && p.Second.From - p.First.To <= TimeBars.Gap));
    }

    [Fact]
    public void S21514_only_the_bars_own_ends_are_round()
    {
        var pieces = TimeBars.Pieces(new TimeBar([new(1, 1), new(1, 0.5), new(1, 0)]), 304, 40);
        Assert.All(pieces, p => Assert.Equal((new GraphBox(0, 0, 304, 40), 12.0, null, null), (p.Track!.Value, p.Radius, p.Head, p.Tip)));
        Assert.Equal([100, 50, 50, 100], pieces.Select(p => (int)p.Box.Width));
    }

    [Fact]
    public void S21554_columns_stand_on_the_foot_as_high_as_they_are_filled_and_leave_the_others_room()
    {
        var pieces = TimeBars.Pieces(new TimeBar([new(1, 1), new(1, 0.5), new(1, 0.001), new(1, 0)]) { Columns = 12 }, 276, 40);
        Assert.Equal([40, 20, 2], pieces.Select(p => (int)p.Box.Height));
        Assert.All(pieces, p => Assert.Equal((40, true), (p.Box.Y + p.Box.Height, p.Box.X + p.Box.Width < 80)));
        Assert.Empty(TimeBars.Pieces(new TimeBar([]) { Columns = 12 }, 276, 40));
    }

    // ---- the words ------------------------------------------------------------------------------------

    [Fact]
    public void S21511_the_figure_is_its_digits_strong_and_its_units_small_in_its_own_colour()
    {
        Assert.Equal([MeterStep.BodyStrong, MeterStep.Caption], Ringing().Runs.Select(r => r.Step));
        Assert.Equal([ColourRole.Caution, ColourRole.TextSecondary], Ringing().Runs.Select(r => r.Role));
        Assert.Equal("88:88", string.Concat(Timer().Held.Select(r => r.Text)));
    }

    [Theory]
    [InlineData("6:45 AM", "6:45|\u2009AM")]
    [InlineData("06:45", "06:45")]
    [InlineData("3 d 5 h", "3|\u2009d\u00A0|5|\u2009h")]
    [InlineData("3d 5h 18m", "3|d\u00A0|5|h\u00A0|18|m")]
    [InlineData("3日5時間", "3|日|5|時間")]
    [InlineData("\u22122d", "\u22122|d")]
    [InlineData("88:88.8", "88:88.8")]
    [InlineData("2 days ago", "2|\u2009days\u00A0ago")]
    [InlineData("vor 2 Tagen", "vor\u00A0|2|\u2009Tagen")]
    [InlineData("Now", "Now")]
    [InlineData("", "")]
    public void S21511_the_digits_are_the_figure_and_the_words_its_unit(string sentence, string runs)
        => Assert.Equal(runs, string.Join('|', TimeFigure.Runs(sentence).Select(r => r.Text)));

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    [InlineData(Locale.Ja)]
    public void S21517_a_figure_says_a_length_as_the_app_does(Locale locale)
    {
        foreach (var (span, parts) in new[] { (new TimeSpan(3, 5, 18, 7), 3), (new TimeSpan(20, 3, 0), 2), (new TimeSpan(0, 12, 5), 2) })
        {
            var said = Formatting.Duration(locale, span, parts);
            Assert.Equal(said, string.Concat(TimeFigure.Runs(said).Select(r => r.Text)).Replace(TimeFigure.Space, ' ').Replace(TimeFigure.Narrow, ' '));
            Assert.Equal(TimeWords.Length(locale, new TimeSpan(20, 3, 0)), Formatting.Duration(locale, new TimeSpan(20, 3, 0), 2));
        }
    }

    [Fact]
    public void S21511_a_unit_is_marked_as_one()
        => Assert.Equal([true, false, true], TimeFigure.Runs("vor 2 Tagen").Select(r => r.Unit));

    /// <summary>In Arabic an alarm's Monday stood over Friday: its names ran from the right, its days from the left.</summary>
    [Fact]
    public void S21514_a_bar_with_names_runs_as_they_do_and_one_of_time_left_to_right()
    {
        Assert.True((TimeBar.Of(1) with { Labels = [[new TimeLabel("Mo", false)]] }).RunsWithText);
        Assert.False(TimeBar.Of(0.5).RunsWithText);
    }
}
