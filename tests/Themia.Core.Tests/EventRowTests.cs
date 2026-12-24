using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Samples;
using Themia.Sdk.Schedule;
using Xunit;
using static Themia.Core.Tests.ScheduleTests;

namespace Themia.Core.Tests;

/// <summary>[S-21870]..[S-21873] An event's row: its words, the lines of a list, and where its facts stand in every box.</summary>
public sealed class EventRowTests
{
    private static readonly EventScope Scope = new(Now, Zone, Locale.En, _ => null, e => e.SourceIndex == 1 ? "Home" : "Work");

    private static double Wide(string text, TypeStep step) => Math.Ceiling(text.Length * step.FontSize * 0.52);

    private static EventRow Row(int index, EventScope? scope = null)
    {
        var at = scope ?? Scope;
        return EventRows.Of(Sample[index], at, NextMeetingRules.Pick(Sample, at.Now), index == 7 ? Sample[6] : null);
    }

    [Fact]
    public void S21870_the_next_event_says_how_long_until()
    {
        var row = Row(1);
        Assert.Equal((true, "in 18m", "45m", true, false), (row.Next, row.Soon, row.Length, row.Joins, row.Near));
        Assert.Equal(["Room 4.12 · Microsoft Teams", "Room 4.12"], row.Places);
        Assert.True(Row(1, Scope with { Now = At(10, 55) }).Near);
        Assert.Equal("Now, 25m left", Row(1, Scope with { Now = At(11, 20) }).Soon);
        Assert.False(Row(1, Scope with { Now = At(11, 46) }).Joins);
        Assert.False(Row(2).Next);
        Assert.Equal("Home calendar", Row(2).Calendar);
        Assert.Equal("(No title)", EventRows.Of(Sample[2] with { Subject = " " }, Scope).Name);
    }

    [Fact]
    public void S21870_a_declined_event_is_quiet_and_never_next()
    {
        CalendarEvent[] events = [Sample[1] with { Declined = true }];
        var row = EventRows.Of(events[0], Scope, NextMeetingRules.Pick(events, Now));
        Assert.Equal((false, true, false), (row.Next, row.Quiet, row.Joins));
        Assert.True(EventRowLayout.Of(row, 300, 40, 40, Wide).Of(EventPart.Name)!.Struck);
    }

    [Fact]
    public void S21871_the_lines_of_the_days_to_come()
    {
        var lines = EventRows.Lines(Sample, [new Birthday("Mia Chen", 12, 23, 1994), new Birthday("Jonas Weber", 12, 26, null)], Today, Today.AddDays(9), Scope, new EventListing(Gaps: true));
        Assert.Equal(
            ["Design review", "45m free", "Lunch", "30m free", "1:1", "1h 30m free", "Budget", "Mia Chen turns 32",
             "Tomorrow|Thu, Dec 24|3 events · 1h 15m", "Standup 2", "Northwind", "Release", "Sat, Dec 26||", "Mountains · until Sun", "Jonas Weber's birthday"],
            lines.Select(l => l.Kind == EventLineKind.Heading ? $"{l.Text}|{l.Unit}|{l.End}" : l.Row is { } row ? row.Until.Length > 0 ? $"{row.Name} · {row.Until}" : row.Name : l.Text));
        Assert.Equal("Northwind", lines.First(l => l.Row?.Name == "Release").Row!.Clash);
        Assert.Equal(10, lines.Count(l => l.IsItem));
    }

    [Fact]
    public void S21871_a_trip_stands_once_and_the_count_is_kept()
    {
        var from = Today.AddDays(4);
        Assert.Equal("Mountains", Assert.Single(EventRows.Lines(Sample, [], from, from.AddDays(3), Scope, new EventListing()), l => l.IsItem).Row!.Name);
        Assert.Equal(3, EventRows.Lines(Sample, [], Today, Today.AddDays(9), Scope, new EventListing(), most: 3).Count(l => l.IsItem));
        Assert.Empty(EventRows.Lines([], [], Today, Today.AddDays(9), Scope, new EventListing(TodayHeading: true)));
    }

    [Fact]
    public void S21872_a_row_of_40_says_the_end_and_where()
    {
        var fit = EventRowLayout.Of(Row(1), 300, 40, 40, Wide);
        Assert.Equal(new GraphBox(12, 2, 40, 20), fit.Of(EventPart.Start)!.Box);
        Assert.Equal(new GraphBox(12, 22, 40, 16), fit.Of(EventPart.End)!.Box);
        Assert.Equal(new GraphBox(56, 5, 2, 30), fit.Bar);
        Assert.Equal(66, fit.Of(EventPart.Name)!.Box.X);
        Assert.Equal("in 18m · Room 4.12", fit.Of(EventPart.Facts)!.Text);
        Assert.Equal(default, fit.Join);
    }

    [Fact]
    public void S21872_one_line_says_how_long_until_and_places_stand_in_one_column()
    {
        Assert.Equal("in 18m", EventRowLayout.Of(Row(1), 600, 30, 40, Wide).Of(EventPart.Length)!.Text);
        Assert.Equal("1h", EventRowLayout.Of(Row(2), 600, 30, 40, Wide).Of(EventPart.Length)!.Text);
        Assert.Single(new[] { Row(1), Row(2) }.Select(row => EventRowLayout.Of(row, 800, 40, 40, Wide, row.Joins).Of(EventPart.Place)!.Box.X).Distinct());
    }

    [Theory]
    [InlineData("11:00", "11:00–11:45")]
    [InlineData("11:00 AM", "11:00–11:45 AM")]
    public void S21872_a_narrow_columns_time_is_never_cut(string start, string range)
    {
        // The half of the day leaves before the time does.
        var row = Row(2) with { Start = start, Range = range, Brief = "11:00" };
        var said = new List<string>();
        for (var width = 40.0; width < EventRowLayout.TimesFrom; width++)
        {
            var fit = EventRowLayout.Of(row, width, 60, 40, Wide);
            if (fit.Of(EventPart.Start) is { } time)
            {
                Assert.True(Wide(time.Text, time.Step) <= time.Box.Width, $"{width}: {time.Text}");
            }

            said.Add(fit.Of(EventPart.Start)?.Text ?? string.Empty);
        }

        Assert.Equal(new[] { string.Empty, "11:00", start, range }.Distinct(), said.Distinct());
    }

    [Fact]
    public void S21872_an_entry_of_whole_days_says_so()
    {
        var row = EventRows.Of(new Birthday("Jonas Weber", 12, 26, null), Today.AddDays(3), Scope);
        foreach (var height in new[] { 30.0, 40, 60 })
        {
            Assert.Equal("all day", EventRowLayout.Of(row, 200, height, 60, Wide).Of(EventPart.Start)!.Text);
        }

        Assert.Null(EventRowLayout.Of(row, 200, 20, 60, Wide).Of(EventPart.Start));
    }

    [Fact]
    public void S21872_the_last_day_of_a_trip_stands_whole_or_not_at_all()
    {
        var row = EventRows.Of(Sample[8] with { Subject = "Weekend in the mountains" }, Scope);
        double Real(string text, TypeStep step) => text.Length * step.FontSize * 0.45;
        string[] Said(double width, double height) => [.. EventRowLayout.Of(row, width, height, 60, Real).Texts.Where(t => t.Part != EventPart.Start).Select(t => t.Text).Order(StringComparer.Ordinal)];
        Assert.Equal(["Weekend in the mou…"], Said(200, 30));
        Assert.Equal(["Weekend in the mountains"], Said(200, 40)); // under "all day · until Sun"
        Assert.Equal("all day · until Sun", EventRowLayout.Of(row, 200, 40, 60, Real).Of(EventPart.Start)!.Text);
        Assert.Equal(["Weekend in the mountains", "until Sun"], Said(290, 40));
        Assert.Equal(["Weekend in the mountains"], Said(280, 30));
        Assert.Equal(["Weekend in the mountains · until Sun"], Said(400, 30));
    }

    [Fact]
    public void S21872_the_one_event_of_a_card_folds_its_name_before_it_cuts_it_at_every_width()
    {
        // 200 wide in its own step: whole on two lines in every card.
        var row = Row(1) with { Name = "Design review: new onboarding" };
        double Real(string text, TypeStep step) => text.Length * step.FontSize * 0.49;
        for (var width = 180.0; width <= 800; width += 10)
        {
            var name = EventRowLayout.Of(row, width, 60, 60, Real, folds: true).Of(EventPart.Name)!;
            Assert.True(Real(name.Text, name.Step) <= name.Box.Width * (name.Lines == 2 ? 1.6 : 1), $"{width}: {name.Box.Width} on {name.Lines}");
        }

        // Under 260 the time stands over it, and what the event runs into is said there.
        Assert.Equal("in 18m · " + row.Range, EventRowLayout.Of(row with { Places = [] }, 200, 60, 60, Real, folds: true).Of(EventPart.Facts)!.Text);
        Assert.Equal($"in 18m · {row.Range} · Room 4.12", EventRowLayout.Of(row, 259, 60, 60, Real, folds: true).Of(EventPart.Facts)!.Text);

        // Where Join arrives a name that one line holds stays on it: the button goes under it, beside both lines of facts.
        var arrived = EventRowLayout.Of(row with { Organizer = "Ana Silva", Service = "Microsoft Teams" }, 335, 60, 60, Real, folds: true);
        Assert.Equal((1, "in 18m · Room 4.12", "Ana Silva"), (arrived.Of(EventPart.Name)!.Lines, arrived.Of(EventPart.Facts)!.Text, arrived.Of(EventPart.Who)!.Text));
        Assert.Equal(30, arrived.Join.Y);
        Assert.EndsWith(" · overlaps", EventRowLayout.Of(Row(7), 200, 60, 60, Real, folds: true).Of(EventPart.Start)!.Text, StringComparison.Ordinal);

        // Join comes where a name of the held measure stands beside it, whatever this one's length; its one line in a low box says how long until.
        var from = EventRowLayout.Arrivals(60, Real).Join;
        foreach (var named in new[] { row, row with { Name = "Standup" } })
        {
            Assert.Equal(default, EventRowLayout.Of(named, from - 1, 60, 60, Real, folds: true).Join);
            Assert.NotEqual(default, EventRowLayout.Of(named, from, 60, 60, Real, folds: true).Join);
            Assert.Equal("in 18m", EventRowLayout.Of(named, 260, 30, 60, Real, folds: true).Of(EventPart.Length)!.Text);
        }
    }

    [Fact]
    public void S21872_in_a_list_a_name_is_one_line_and_the_only_text_that_is_cut()
    {
        // The drawn width is up to a DIP more than the measured one.
        double Drawn(string text, TypeStep step) => text.Length * step.FontSize * 0.53;
        double Real(string text, TypeStep step) => Math.Floor(Drawn(text, step));
        var trip = EventRows.Of(Sample[8] with { Subject = "Weekend in the mountains" }, Scope);
        var rows = new[]
        {
            Row(0), Row(1), Row(2) with { Name = "Budget check-in with Northwind", Length = "11h 45m" }, Row(7), trip,
            Row(1) with { Places = ["Seminar room on the second floor"], Soon = "Now, 1h 25m left", Clash = "Northwind status call", ClashStart = "2:00 PM" },
            EventRows.Of(new Birthday("Mia Chen", 12, 23, 1994), Today, Scope),
        };
        foreach (var row in rows)
        {
            foreach (var height in new[] { 30.0, 40, 60 })
            {
                for (var width = 180.0; width <= 800; width += 5)
                {
                    var fit = EventRowLayout.Of(row, width, height, 60, Real);
                    foreach (var text in fit.Texts)
                    {
                        var where = $"{width}x{height}: {text.Text} in {text.Box.Width}";
                        Assert.Equal(1, text.Lines);
                        Assert.True(text.Pieces.Sum(p => Drawn(p.Text, text.Step)) <= text.Box.Width + (text.AtEnd ? 1 : 0), where);
                        Assert.True(text.Part == EventPart.Name || !text.Text.Contains('…'), where);
                        Assert.False(text.Text.EndsWith("-…", StringComparison.Ordinal) || text.Text.EndsWith(" …", StringComparison.Ordinal), where);
                    }
                }
            }
        }
    }

    [Fact]
    public void S21872_join_stands_in_a_row_as_wide_as_a_new_list()
    {
        // The held name is 167 wide in the app's type.
        double Drawn(string text, TypeStep step) => text == EventRowLayout.HeldName ? 167 : Math.Ceiling(text.Length * step.FontSize * 0.475);
        Assert.InRange(EventRowLayout.HeldName.Length, 20, 32);
        var from = EventRowLayout.Arrivals(40, Drawn);
        Assert.InRange(from.Join, EventRowLayout.JoinFrom, 300);
        Assert.True(from.Join < from.Length && from.Length <= from.Said && from.Soon <= from.Said && from.Said <= from.Place, $"{from}");
        Assert.True(EventRowLayout.Of(Row(1), 300, 60, 40, Drawn).Join.Width > 0);

        // Of two lines it waits for the room of the facts under the name.
        Assert.Equal(default, EventRowLayout.Of(Row(1), from.JoinLow - 1, 40, 40, Drawn).Join);
        Assert.True(EventRowLayout.Of(Row(1), from.JoinLow, 40, 40, Drawn).Join.Width > 0 && from.JoinLow <= from.Place);
    }

    [Theory]
    [InlineData(40, "16:00")]
    [InlineData(60, "4:00 PM")]
    public void S21872_what_a_row_shows_is_decided_by_its_width_and_height_and_only_what_stands_beside_it_leaves_for_the_name(double times, string start)
    {
        double Real(string text, TypeStep step) => Math.Ceiling(text.Length * step.FontSize * (step.SemiBold ? 0.495 : 0.475));
        var rows = new[] { Row(1), Row(1) with { Next = false, Soon = string.Empty }, Row(2), Row(7), Row(1) with { Clash = "Northwind status call", ClashStart = start } };
        foreach (var row in rows.Select(r => r with { Start = start, End = start }))
        {
            foreach (var (height, folds) in new[] { (30.0, false), (40, false), (60, false), (30, true) })
            {
                HashSet<string> before = [];
                var whole = new HashSet<string>();
                for (var width = 160.0; width <= 760; width += 10)
                {
                    HashSet<string>? parts = null;
                    foreach (var name in new[] { "Standup", EventRowLayout.HeldName, "Budget check-in with Northwind", "Quarterly planning with everybody from the Lisbon and Zurich offices" })
                    {
                        var fit = EventRowLayout.Of(row with { Name = name }, width, height, times, Real, folds: folds);
                        var where = $"{name} {width}x{height}: ";
                        foreach (var text in fit.Texts.Where(t => t.Part != EventPart.Name))
                        {
                            Assert.False(text.Text.Contains('…') || text.Pieces.Sum(p => Real(p.Text, text.Step with { SemiBold = p.Strong })) > text.Box.Width, where + text.Text);
                        }

                        // A name of the held measure has every part its width gives; before a longer one is cut, the length, the place's column and Join leave.
                        HashSet<string> has = [.. fit.Texts.Select(t => t.Part.ToString()), .. fit.Join.Width > 0 ? new[] { "Join" } : []];
                        if (name.Length <= EventRowLayout.HeldName.Length)
                        {
                            Assert.True(parts is null || parts.SetEquals(has), where + string.Join(' ', has));
                            parts = has;
                        }
                        else
                        {
                            has.UnionWith([nameof(EventPart.Length), nameof(EventPart.Place), nameof(EventPart.Who), "Join"]);
                            Assert.True(parts!.IsSubsetOf(has), where + string.Join(' ', has));
                            Assert.True(fit.Of(EventPart.Place) is null || !fit.Of(EventPart.Name)!.Text.Contains('…'), where + "a place beside a cut name");
                        }

                        // At 180 the time takes a column before the name; the one line about a card's next event says how long until from 260, whatever the name.
                        if (width == 180 || (folds && width == 260))
                        {
                            whole.Remove(name);
                        }

                        var stands = fit.Of(EventPart.Name)!;
                        var shown = stands.Text == name && Real(name, stands.Step) * (stands.Lines == 1 ? 1 : 1.3) <= stands.Box.Width * stands.Lines;
                        Assert.True(shown || !whole.Contains(name) || name.Length > EventRowLayout.HeldName.Length, where + stands.Text);
                        if (shown)
                        {
                            whole.Add(name);
                        }
                    }

                    // Where the place takes its column, what the third line said of a row without an organiser moves up to the second.
                    parts!.Remove(nameof(EventPart.Who));
                    Assert.True(width <= 180 || before.IsSubsetOf(parts), $"{width}x{height}: {string.Join(' ', before.Except(parts))} left");
                    before = parts;
                }

                Assert.Equal(row.Joins, before.Contains("Join"));
                Assert.Contains(EventRowLayout.HeldName, whole);
            }
        }
    }

    [Theory]
    [InlineData("Budget check-in", 15, "Budget check-in")]
    [InlineData("Budget check-in", 14, "Budget check…")]
    [InlineData("Budget check-in", 13, "Budget check…")]
    [InlineData("Budget check-in", 12, "Budget chec…")]
    [InlineData("Budget check-in", 8, "Budget…")]
    [InlineData("Budget check-in", 7, "Budget…")]
    [InlineData("Budget check-in", 4, "Bud…")]
    [InlineData("Check-in now", 7, "Check…")]
    [InlineData("Party 🎉🎉", 8, "Party…")]
    public void S21872_a_name_is_never_cut_after_a_hyphen_or_a_space(string name, int letters, string said)
        => Assert.Equal(said, EventRowLayout.Cut(name, FamilyType.Body, (letters * 10) + 1, (text, _) => text.Length * 10));

    [Theory]
    [InlineData("Budget check-in with Northwind")]
    [InlineData("A – B: follow-up, part 2")]
    public void S21872_more_room_never_says_fewer_letters_of_a_name(string name)
    {
        var said = Enumerable.Range(2, name.Length).Select(letters => EventRowLayout.Cut(name, FamilyType.Body, (letters * 10) + 1, (text, _) => text.Length * 10).Length).ToList();

        Assert.Equal(said.Order(), said);
    }

    [Fact]
    public void S21872_a_line_of_facts_leaves_its_last_part_out_whole()
    {
        string? Facts(double width, double height) => EventRowLayout.Of(Row(1), width, height, 60, Wide).Of(EventPart.Facts)?.Text;
        foreach (var height in new[] { 40.0, 60 })
        {
            Assert.Equal(
                ["in 18m · Room 4.12", "in 18m · Room 4.12 · Microsoft Teams"],
                Enumerable.Range((int)EventRowLayout.Arrivals(60, Wide).Times, 400).Select(w => Facts(w, height)).Distinct().Where(t => t?.Contains("Ana", StringComparison.Ordinal) != true));
        }
    }

    [Fact]
    public void S21872_in_a_box_without_the_insets_a_row_says_what_a_card_as_wide_as_both_does()
    {
        foreach (var row in new[] { Row(1), Row(2), Row(7), EventRows.Of(Sample[8], Scope) })
        {
            foreach (var height in new[] { 30.0, 40, 60 })
            {
                for (var width = 100.0; width <= 800; width += 10)
                {
                    var (card, box) = (EventRowLayout.Of(row, width, height, 60, Wide), EventRowLayout.Of(row, width - 24, height, 60, Wide, bare: true));
                    Assert.Equal(card.Texts.Select(t => (t.Part, t.Text, t.Lines, t.Box with { X = t.Box.X - 12 })), box.Texts.Select(t => (t.Part, t.Text, t.Lines, t.Box)));
                    Assert.Equal(card.Join.Width, box.Join.Width);
                }
            }
        }
    }

    /// <summary>About the app's type: "Design review: new onboarding" 198, "11:00 AM" 58, "11:00" 35.</summary>
    private static double Typed(string text, TypeStep step) => Math.Ceiling(text.Sum(c => c is ' ' or ':' or 'i' or 'l' ? 0.27 : c is 'A' or 'M' or 'P' ? 0.7 : 0.555) * step.FontSize);

    [Theory]
    [InlineData("11:00")]
    [InlineData("11:00 AM")]
    public void S21872_a_part_at_the_right_or_the_time_leaves_before_the_name_is_cut(string start)
    {
        var name = EventRowLayout.HeldAlone;
        var row = Row(1) with { Name = name, Start = start, End = start, Brief = "11:00", Range = $"{start}–{start}" };
        var times = start == "11:00" ? 40.0 : 60;
        var least = Typed(name, FamilyType.BodyStrong) + 1;
        foreach (var height in new[] { 30.0, 40 })
        {
            for (var width = 180.0; width <= 800; width++)
            {
                var fit = EventRowLayout.Of(row, width, height, times, Typed, join: false);
                var (said, x) = (fit.Of(EventPart.Name)!, height == 30 ? 66 : 22);
                Assert.True(said.Text == name || width - 12 - x < least, $"{start} {width}x{height}: {said.Text}");
                if (said.Text != name)
                {
                    // Cut only where the row has nothing left to give.
                    Assert.Equal((x, width - 12 - x, null, null), (said.Box.X, said.Box.Width, fit.Of(EventPart.Length), fit.Of(EventPart.Place)));
                }
            }
        }

        // In a column of its own, the place goes under a longer name; nothing is lost.
        var wide = Math.Ceiling(EventRowLayout.Arrivals(times, Typed).Place);
        var longer = EventRowLayout.Of(row with { Name = string.Join(" and ", name, name) }, wide, 40, times, Typed);
        Assert.Null(longer.Of(EventPart.Place));
        Assert.Contains("Room 4.12 · Microsoft Teams", longer.Of(EventPart.Facts)!.Text, StringComparison.Ordinal);
        Assert.NotNull(EventRowLayout.Of(row with { Name = "Standup" }, wide, 40, times, Typed).Of(EventPart.Place));
    }

    [Fact]
    public void S21872_join_goes_under_the_name_or_leaves_before_it_cuts_the_name()
    {
        var row = Row(1) with { Name = EventRowLayout.HeldAlone, Places = ["Room 4.12"], Organizer = string.Empty };
        var (beside, under, gone) = (0, 0, 0);
        for (var width = Math.Ceiling(EventRowLayout.Arrivals(40, Typed).Join); width < EventRowLayout.PlaceFrom; width++)
        {
            var fit = EventRowLayout.Of(row, width, 60, 40, Typed);
            var name = fit.Of(EventPart.Name)!;
            Assert.Equal(row.Name, name.Text);
            _ = fit.Join.Width <= 0 ? gone++ : fit.Join.Y < name.Box.Y + name.Box.Height ? beside++ : under++;
            Assert.Equal("in 18m · Room 4.12", fit.Of(EventPart.Facts)!.Text);
        }

        // Its facts stand whole beside it, so it never leaves; a place too long for that takes it away until the name has room.
        Assert.True(beside > 0 && under > 0 && gone == 0, $"{beside} {under} {gone}");
        var full = Row(1) with { Name = row.Name, Places = ["Room 4.12 · Microsoft Teams and by telephone", "Room 4.12"] };
        Assert.Equal(default, EventRowLayout.Of(full, 310, 60, 40, Typed).Join);
        Assert.NotEqual(default, EventRowLayout.Of(full, 340, 60, 40, Typed).Join);
    }

    [Theory]
    [InlineData("en", 60)]
    [InlineData("de", 40)]
    public void S21872_the_next_meeting_has_join_wherever_any_row_of_its_list_has(string language, double times)
    {
        var scope = Scope with { Locale = language == "de" ? Locale.De : Locale.En };
        var rows = EventRows.Lines(SampleSchedule.Events(Today, Zone), [], Today, Today.AddDays(6), scope, new EventListing()).Select(l => l.Row).OfType<EventRow>().Where(r => r.Joins).ToList();
        Assert.True(rows.Count > 1 && rows[0].Next && rows[0].Lead is null && rows.Skip(1).All(r => r.Lead?.Name == rows[0].Name));
        var had = 0;
        foreach (var height in new[] { 30.0, 40, 60 })
        {
            for (var width = 280.0; width <= 420; width++)
            {
                var fits = rows.Select(r => EventRowLayout.Of(r, width, height, times, Typed)).ToList();
                Assert.True(fits[0].Join.Width > 0 || fits.All(f => f.Join.Width == 0), $"{language} {width}x{height}");

                // At one place, but for a name longer than the next one's, which keeps its button under it until it has the room beside it.
                var shown = fits.Zip(rows).Where(f => f.First.Join.Width > 0 && Typed(f.Second.Name, FamilyType.Body) <= Typed(rows[0].Name, FamilyType.BodyStrong)).Select(f => f.First.Join).Distinct().ToList();
                Assert.True(shown.Count <= 1, $"{language} {width}x{height}: {string.Join(", ", shown)}");
                had += shown.Count;
            }
        }

        Assert.True(had > 60, $"{had}");

        // A next one whose facts cannot stand beside it takes it from every row, however short a later one's are.
        var full = rows[0] with { Places = ["The large room on the second floor", "The large room"] };
        var led = EventRows.Led([.. new[] { full, rows[1] }.Select(r => new EventLine(EventLineKind.Event, Today, Row: r))]);
        var narrow = Enumerable.Range(280, 140).First(w => EventRowLayout.Of(rows[0], w, 60, times, Typed).Join.Width > 0);
        Assert.All(led, l => Assert.Equal(default, EventRowLayout.Of(l.Row!, narrow, 60, times, Typed).Join));
    }

    [Fact]
    public void S21872_the_services_name_leaves_first_for_join()
    {
        var row = Row(1) with { Name = EventRowLayout.HeldAlone, Service = "Microsoft Teams" };
        var other = row with { Service = string.Empty };
        var from = Math.Ceiling(EventRowLayout.Arrivals(40, Typed).Join);
        var (under, beside) = (EventRowLayout.Of(row, from, 60, 40, Typed), EventRowLayout.Of(row, 420, 60, 40, Typed));
        Assert.True(under.Join.Y > 26 && under.Join.Width > 0);
        Assert.Equal(("in 18m · Room 4.12", "Ana Silva"), (under.Of(EventPart.Facts)!.Text, under.Of(EventPart.Who)!.Text));
        Assert.Equal("in 18m · Room 4.12 · Microsoft Teams", beside.Of(EventPart.Facts)!.Text);

        // A part of the place that is no service's name is a fact the button does not say.
        Assert.Equal(default, EventRowLayout.Of(other, from, 60, 40, Typed).Join);
        Assert.Contains("Microsoft Teams", EventRowLayout.Of(other, from, 60, 40, Typed).Of(EventPart.Facts)!.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://teams.microsoft.com/l/meetup-join/x", "Room 4.12 · Microsoft Teams", "Microsoft Teams")]
    [InlineData("https://teams.microsoft.com/l/meetup-join/x", "Microsoft Teams-Besprechung", "Microsoft Teams-Besprechung")]
    [InlineData("https://zoom.us/j/1", "Room 4.12 · Microsoft Teams", "")]
    [InlineData("https://zoom.us/j/1", "Zoom · Room 4.12", "Zoom")]
    [InlineData("https://zoom.us/j/1", "Zoom room 3", "")]
    [InlineData("https://example.com/j", "Google Meet", "Google Meet")]
    [InlineData(null, "Microsoft Teams", "")]
    public void S21870_a_place_names_the_service_its_link_opens(string? link, string place, string service)
    {
        var row = EventRows.Of(Sample[1] with { JoinUrl = link, Location = place }, Scope);
        Assert.Equal(service, row.Service);
        Assert.DoesNotContain(row.WithoutService.Places, p => service.Length > 0 && p.Contains(service, StringComparison.Ordinal));
    }

    [Fact]
    public void S21872_the_half_of_the_day_leaves_before_a_name_beside_how_long_until_is_cut()
    {
        var row = Row(1) with { Name = EventRowLayout.HeldAlone, Start = "11:00 AM", Brief = "11:00" };
        var letters = 0;
        for (var width = 260.0; width <= 500; width++)
        {
            var fit = EventRowLayout.Of(row, width, 30, 60, Typed, folds: true);
            var name = fit.Of(EventPart.Name)!.Text;
            Assert.True(fit.Of(EventPart.Start)!.Text == "11:00" || name == row.Name, $"{width}: {name}");
            Assert.True(name.Length >= letters, $"{width}: {name}");
            letters = name.Length;
            Assert.Equal("in 18m", fit.Of(EventPart.Length)!.Text);
        }

        Assert.Equal("11:00 AM", EventRowLayout.Of(row, 500, 30, 60, Typed, folds: true).Of(EventPart.Start)!.Text);
    }

    [Fact]
    public void S21872_a_quiet_line_among_rows_with_their_time_over_the_name_stands_where_they_do()
    {
        var birthday = EventRows.Of(new Birthday("Mia Chen", 12, 23, 1994), Today, Scope);
        var fit = EventRowLayout.Of(birthday, 270, 20, 60, Typed, folds: true);
        Assert.Equal((12, "Mia Chen turns 32 · all day"), (fit.Bar.X, Assert.Single(fit.Texts).Text));
        Assert.Equal(EventRowLayout.Of(Row(1), 270, 40, 60, Typed).Bar.X, fit.Bar.X);
    }

    [Fact]
    public void S21872_in_a_narrow_row_the_bar_is_as_long_as_its_text()
    {
        var one = EventRowLayout.Of(Row(2), 130, 60, 40, Typed);
        var two = EventRowLayout.Of(Row(2) with { Name = EventRowLayout.HeldAlone }, 130, 60, 40, Typed);
        Assert.Equal((1, 2), (one.Of(EventPart.Name)!.Lines, two.Of(EventPart.Name)!.Lines));
        foreach (var fit in new[] { one, two })
        {
            var (top, foot) = (fit.Texts.Min(t => t.Box.Y), fit.Texts.Max(t => t.Box.Y + t.Box.Height));
            Assert.InRange(foot - top - fit.Bar.Height, 0, 4);
            Assert.InRange(fit.Bar.Y - top, 0, 3);
        }
    }

    [Fact]
    public void S21872_the_place_goes_before_the_end_of_the_time_does()
    {
        var row = Row(2) with { Places = ["Microsoft Teams"], Range = "4:00–4:30 PM", Start = "4:00 PM", Brief = "4:00" };
        var said = Enumerable.Range(60, 199).Select(w => EventRowLayout.Of(row, w, 60, 40, Typed, folds: true).Of(EventPart.Start)?.Text ?? string.Empty).Distinct();
        Assert.Equal(["4:00", "4:00 PM", "4:00–4:30 PM", "4:00–4:30 PM · Microsoft Teams"], said);
    }

    [Fact]
    public void S21873_the_time_stands_as_far_from_the_bar_as_the_name_where_that_has_the_room()
    {
        var row = Row(1) with { Start = "11:00 AM", End = "11:45 AM", Brief = "11:00" };
        const double times = 60;
        var whole = EventRowLayout.Arrivals(times, Typed).Times;
        for (var width = 180.0; width <= 800; width++)
        {
            foreach (var height in new[] { 30.0, 40, 60 })
            {
                var fit = EventRowLayout.Of(row, width, height, times, Typed);
                if (fit.Of(EventPart.Start) is { } time && time.Box.X + time.Box.Width <= fit.Bar.X)
                {
                    Assert.True(fit.Bar.X - time.Box.X - Typed(time.Text, time.Step) >= (width >= whole && width < whole + 3 ? 5 : 8), $"{width}x{height}: {time.Text}");
                }

                Assert.Equal(8, fit.Of(EventPart.Name)!.Box.X - fit.Bar.X - fit.Bar.Width);
            }
        }
    }

    [Fact]
    public void S21872_the_overlap_names_the_other_or_its_start()
    {
        Assert.Equal("Overlaps Northwind", EventRowLayout.Of(Row(7), 300, 40, 40, Wide).Of(EventPart.Facts)!.Text);
        Assert.Equal("Overlaps 14:00", EventRowLayout.Of(Row(7) with { Clash = new string('x', 90), ClashStart = "14:00" }, 300, 40, 40, Wide).Of(EventPart.Facts)!.Text);
        Assert.Equal("overlaps", EventRowLayout.Of(Row(7), 600, 30, 40, Wide).Of(EventPart.Length)!.Text);
    }

    [Fact]
    public void S21872_in_every_box_nothing_overlaps_and_both_sides_are_12()
    {
        foreach (var row in new[] { Row(0), Row(1), Row(2), Row(7), EventRows.Of(Sample[8], Scope), EventRows.Of(new Birthday("Mia Chen", 12, 23, 1994), Today, Scope) })
        {
            foreach (var height in new[] { 20.0, 30, 40, 60, 70 }.Where(h => h > 20 || row.AllDay))
            {
                for (var width = 100.0; width <= 800; width += 10)
                {
                    foreach (var times in new[] { 40.0, 60 })
                    {
                        var fit = EventRowLayout.Of(row, width, height, times, Wide);
                        var boxes = fit.Texts.Select(t => t.Box).Append(fit.Bar).Append(fit.Join).Where(b => b.Width > 0).ToList();
                        var where = $"{row.Name} {width}x{height}";
                        Assert.All(boxes, b =>
                        {
                            Assert.True(b.X >= 12 && b.X + b.Width <= width - 12, where);
                            Assert.True(b.Y >= 0 && b.Y + b.Height <= height, where);
                            Assert.True(b.X == Math.Round(b.X) && b.Y == Math.Round(b.Y), where);
                        });
                        for (var i = 0; i < boxes.Count; i++)
                        {
                            for (var j = i + 1; j < boxes.Count; j++)
                            {
                                var (a, b) = (boxes[i], boxes[j]);
                                Assert.False(a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height, $"{where}: {a} over {b}");
                            }
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void S21873_the_time_column_is_40_on_the_24_hour_clock_and_60_on_the_other()
    {
        Assert.Equal(40, EventRowLayout.TimeColumn(Locale.De, Wide));
        Assert.Equal(60, EventRowLayout.TimeColumn(Locale.En, (t, _) => t.Length * 7));
    }

    /// <summary>What a row says, fact by fact, whatever part says it.</summary>
    private static HashSet<string> Facts(EventRow row, EventRowFit fit)
    {
        var said = string.Join('|', fit.Texts.Select(t => t.Text));
        HashSet<string> facts = [.. row.Places.SelectMany(p => p.Split(" · ")).Append(row.Organizer).Append(row.Soon).Where(f => f.Length > 0 && said.Contains(f, StringComparison.Ordinal))];
        if (said.Contains(row.Start, StringComparison.Ordinal))
        {
            facts.Add("start");
        }

        if (row.Clash.Length > 0 && said.Contains("verlaps", StringComparison.Ordinal))
        {
            facts.Add("overlaps");
        }

        if (fit.Join.Width > 0)
        {
            facts.Add("join");
            if (row.Service.Length > 0)
            {
                // The button says what the service's name says.
                facts.Add(row.Service);
            }
        }

        var name = fit.Of(EventPart.Name)!;
        if (row.Name.Length <= EventRowLayout.HeldName.Length && name.Text.StartsWith(row.Name, StringComparison.Ordinal))
        {
            facts.Add("name");
        }

        return facts;
    }

    [Theory]
    [InlineData(40, "16:00", 0.475)]
    [InlineData(60, "4:00 PM", 0.475)]
    [InlineData(40, "16:00", 0.52)]
    [InlineData(60, "4:00 PM", 0.52)]
    public void S21872_a_wider_or_a_higher_row_never_says_less(double times, string start, double em)
    {
        double Real(string text, TypeStep step) => Math.Ceiling(text.Length * step.FontSize * (step.SemiBold ? em + 0.02 : em));
        var next = Row(1) with { Organizer = "Ana Silva" };
        var rows = new[]
        {
            next, next with { Places = ["Microsoft Teams"] }, next with { Soon = "Now, 25m left", Places = ["Microsoft Teams"] }, next with { Soon = "Now, 1h 25m left" }, next with { Next = false, Soon = string.Empty },
            next with { Next = false, Soon = string.Empty, Places = ["Microsoft Teams"] },
            Row(2) with { Organizer = "Jonas Weber", Places = ["Microsoft Teams"] }, Row(2), next with { Clash = "Northwind status call", ClashStart = start }, Row(7) with { Organizer = "Lena Hofer", Places = ["Room 3.02"] },
        };
        rows = [.. rows, .. rows.Where(r => r.Joins && r.Places.Any(p => p.Contains("Microsoft Teams", StringComparison.Ordinal))).Select(r => r with { Service = "Microsoft Teams", Name = EventRowLayout.HeldAlone })];
        double[] heights = [30, 40, 60];
        var lost = new List<string>();
        foreach (var row in rows.Select(r => r with { Start = start, End = start, Range = $"{start}–{start}" }))
        {
            foreach (var folds in new[] { false, true })
            {
                var said = new Dictionary<(double W, double H), HashSet<string>>();
                foreach (var height in heights)
                {
                    for (var width = 100.0; width <= 900; width += 5)
                    {
                        said[(width, height)] = Facts(row, EventRowLayout.Of(row, width, height, times, Real, folds: folds));
                        foreach (var smaller in new[] { (width - 5, height), (width, height == 60 ? 40 : 30) })
                        {
                            if (said.TryGetValue(smaller, out var had) && smaller != (width, height))
                            {
                                if (height == 30 && (width == 180 || width == 260))
                                {
                                    // One line has one place beside the name: the time from 180, and how long until in a card from 260.
                                    had = [.. had.Except(["name"])];
                                }

                                if (width < 210 && said[(width, height)].Contains(row.Soon))
                                {
                                    // In a column how long until takes the time's one line, where both do not fit.
                                    had = [.. had.Except(["start"])];
                                }

                                lost.AddRange(had.Except(said[(width, height)]).Select(f => $"{(folds ? "folds " : "")}{row.Soon}/{row.Places.FirstOrDefault()}: '{f}' at {smaller}, not at {width}x{height}"));
                            }
                        }
                    }
                }
            }
        }

        Assert.True(lost.Count == 0, $"{lost.Count}:\n" + string.Join("\n", lost.Take(90)));
    }
}
