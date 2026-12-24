using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Facts;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21960]..[S-21974] The one plan of the one-fact card: its forms, its ladder, what it never does.</summary>
public sealed class FactCardPlanTests
{
    private static FactCourse Hours(bool other = false) => new([.. Enumerable.Range(0, 26).Select(i => 10 + (5 * Math.Sin(i / 4.0)))], 0, 20)
    {
        Now = "Now",
        Other = other,
        Hours = [.. Enumerable.Range(1, 23).Select(i => new FactHour(i + 1, $"{i % 12} PM", i))],
        Peaks = [new FactPeak(7, "15°")],
    };

    private static FactLine Row(string name, string value) => FactLine.Of(name, value);

    /// <summary>A live fact with everything a card may have.</summary>
    private static FactCard Full(bool other = false) => new(FactClass.Live, ["CPU temperature", "CPU temp"], [FactFigure.Of("64", " °C"), FactFigure.Of("64", "°")])
    {
        Tags = ["CPU"],
        Dot = FactFigure.Of("64"),
        Level = new FactLevel("Normal"),
        Context = [new FactWords("CPU load 31 %", "load 31 %"), "board sensor"],
        SmallPicture = new FactRail(0.5),
        Picture = new FactRail(0.5, "Low", "High"),
        Rows = [Row("CPU load", "31 %"), Row("CPU speed", "3.41 GHz"), Row("CPU fan", "1,200 rpm"), Row("Case", "41 °C")],
        Causes = new FactCauses("Using the processor most", [Row("Chrome", "8 %"), Row("Teams", "4 %"), Row("Explorer", "1 %")]),
        Graph = Hours(other),
    };

    private static FactCard Moment() => new(FactClass.Moment, ["Sunset"], [FactFigure.Of(new TimeOnly(16, 38))])
    {
        Note = FactSay.In(new TimeSpan(5, 56, 0)),
        Context = ["Daylight 8h 31m", "2 minutes later than yesterday"],
        Rows = [Row("First light tomorrow", "7:31 AM") with { }, Row("Sunrise tomorrow", "8:05 AM")],
    };

    private static FactCard Constant() => new(FactClass.Constant, ["CPU cores", "Cores"], [FactFigure.Of("8")])
    {
        Context = ["16 threads", "2 sockets"],
        Rows = [Row("Threads", "16"), Row("Base speed", "3.40 GHz")],
        Picture = new FactRail(0.4),
        SmallPicture = new FactRail(0.4),
        Graph = Hours(),
    };

    private static double Size(FactPlan plan) => plan.Parts.OfType<FactText>().Single(t => t.Spot == FactSpot.Figure).Runs[0].Step.FontSize;

    [Fact]
    public void S21962_the_form_turns_at_its_box()
    {
        (double, double, FactForm)[] at =
        [
            (29, 400, FactForm.Dot), (59, 39, FactForm.Dot), (30, 40, FactForm.Tag), (59, 400, FactForm.Tag), (60, 49, FactForm.Line), (800, 49, FactForm.Line),
            (60, 50, FactForm.Small), (99, 400, FactForm.Small), (100, 50, FactForm.Two), (259, 87, FactForm.Two), (100, 88, FactForm.Stack), (259, 800, FactForm.Stack),
            (260, 50, FactForm.Head), (800, 129, FactForm.Head), (260, 130, FactForm.Tall), (800, 800, FactForm.Tall),
        ];
        Assert.All(at, a => Assert.Equal(a.Item3, FactCardPlan.Form(a.Item1, a.Item2)));
    }

    [Fact]
    public void S21960_a_live_fact_is_60_high_new_a_moment_and_a_constant_one_line()
    {
        Assert.Equal((300, 60), FactCardPlan.Natural(FactClass.Live));
        Assert.Equal((300, 30), FactCardPlan.Natural(FactClass.Moment));
        Assert.Equal((300, 30), FactCardPlan.Natural(FactClass.Constant));
        Assert.Equal((160, 130), FactCardPlan.NaturalGauge);
    }

    [Fact]
    public void S21974_every_class_and_state_holds_in_every_box()
    {
        (FactCard Card, bool Gauge)[] cards =
        [
            (Full(), false),
            (Full(other: true), false),
            (Full() with { Stale = new TimeOnly(8, 12) }, false),
            (Full() with { Graph = null }, false),
            (Full(), true),
            (Moment(), false),
            (Constant(), false),
            (FactCard.Unread(FactClass.Live, ["Precipitation", "Rain"], ["Rain"], new FactWords("No connection", "Offline")), false),
            (new FactCard(FactClass.Live, ["PC up time"], [FactFigure.Of(new TimeSpan(2, 5, 0))]), false),
        ];
        Assert.All(cards, c => FactPlans.Hold(c.Card, c.Gauge));
    }

    [Fact]
    public void S21976_a_card_is_laid_by_its_widest_value_not_by_the_present_one()
    {
        FactPlans.Same(Rate("8.9", "Friday", "Fri", "4%"), Rate("888", "Wednesday", "Wed", "100%"), text => text
            .Replace("888", "8.9").Replace("Wednesday", "Friday").Replace("Wed", "Fri").Replace("100%", "4%"));

        static FactCard Rate(string rate, string day, string brief, string share) => Full() with
        {
            Names = ["Download"],
            Tags = ["Down"],
            Figures = [FactFigure.Of(rate, " MB/s") with { Held = [FactFigure.Of("888", " MB/s")] }],
            Context = [Until(day, brief, Until("Wednesday", "Wed")), "board sensor"],
            Rows = [Row("Share of all", share) with { Held = "100%" }, .. Full().Rows],
        };

        static FactWords Until(string day, string brief, params IReadOnlyList<FactWords> held) => new($"until {day} evening", $"until {brief}") { Held = held };
    }

    [Fact]
    public void S21976_a_name_that_holds_a_day_has_the_widest_days_room()
    {
        FactPlans.Same(Wind("Friday", "Fri"), Wind("Wednesday", "Wed"), text => text.Replace("Wednesday", "Friday").Replace("Wed", "Fri"));

        static FactCard Wind(string day, string brief) => Full() with
        {
            Names = [$"Wind, {day}", $"Wind, {brief}"],
            HeldNames = ["Wind, Wednesday", "Wind, Wed"],
            Tags = ["Wind"],
            Rows = [Row(day, "12 km/h") with { Row = new Themia.Sdk.Cards.FactRow(day, Themia.Sdk.Cards.FactValue.Figure("12 km/h")) { Shorter = [brief] }, HeldNames = ["Wednesday", "Wed"] }, .. Full().Rows],
        };
    }

    [Fact]
    public void S21976_a_level_has_the_room_of_every_word_its_reading_can_get()
    {
        var good = FactLevels.Air(Strings.Current, Themia.Core.Model.AirQualityScale.Us, 20);
        var worst = FactLevels.Air(Strings.Current, Themia.Core.Model.AirQualityScale.Us, 400);
        FactPlans.Same(At(good), At(worst), text => text.Replace(worst.Word!, good.Word!, StringComparison.CurrentCultureIgnoreCase));

        static FactCard At(FactLevel level) => Full() with { Level = level };
    }

    [Theory]
    [InlineData(299, 25, 26)]
    [InlineData(400, 25, 26)]
    public void S21974_a_higher_line_says_what_a_lower_one_does(double width, double low, double high)
        => FactPlans.Grows(Full(), (width, low), (width, high));

    [Fact]
    public void S21974_a_card_keeps_its_name_where_the_tag_over_the_figure_turns_into_a_line()
        => FactPlans.Grows(new FactCard(FactClass.Constant, ["Threads"], [FactFigure.Of("3,046")]) { Tags = ["Threads"] }, (59, 40), (60, 40));

    [Theory]
    [InlineData(250)]
    [InlineData(300)]
    [InlineData(360)]
    public void S21974_a_larger_figure_takes_no_row_away(double height)
        => FactPlans.Grows(Full(), (179, height), (180, height));

    [Theory]
    [InlineData(90, 70, 99)]
    [InlineData(90, 80, 99)]
    [InlineData(100, 99, 110)]
    public void S21974_a_small_picture_takes_no_words_place(double narrow, double height, double wide)
        => FactPlans.Grows(Full() with { SmallPicture = new FactScale(20, 110, 64, "20 °C", new FactStop(85, "warm 85"), new FactStop(95, "95 hot")) }, (narrow, height), (wide, height));

    [Fact]
    public void S21974_a_lone_long_phrase_under_the_figure_leaves_the_rows_on_the_card()
        => FactPlans.Hold(new FactCard(FactClass.Live, ["Memory in use"], [FactFigure.Of("15.2", " GB")])
        {
            Context = ["Cached and ready for programs"],
            Rows = [Row("In use", "48 %"), Row("Free", "5.8 GB"), Row("Compressed", "1.2 GB"), Row("Committed", "22.4 GB")],
        });

    private static FactCard HighLow() => new(FactClass.Live, ["High and low"], [new FactFigure(new FigurePart("13°", " 6°"))])
    {
        Kind = FigureKind.Pair,
        Tags = ["Today"],
        ShortFigures = [FactFigure.Of("13°")],
        Dot = FactFigure.Of("13°"),
        Note = "now 9°",
        Context = [new FactWords("tomorrow 1° colder, 12° 5°", "tomorrow 12° 5°")],
        Rows = [Row("Tomorrow", "Overcast 12° 5°"), Row("Friday", "Mainly clear 13° 4°"), Row("Saturday", "Clear 14° 3°"), Row("Sunday", "Cloudy 14° 5°"), Row("Monday", "Rain 12° 7°")],
    };

    /// <summary>[S-21974] The step to the large type at 130 high took a row, a phrase or the age with it.</summary>
    [Fact]
    public void S21974_the_large_type_never_costs_a_word()
    {
        FactPlans.Hold(HighLow());
        FactPlans.Hold(HighLow() with { Graph = Hours() });
        FactPlans.Hold(Full() with { Note = "feels 8°", Picture = null, SmallPicture = null });
    }

    [Fact]
    public void S21974_an_old_reading_says_its_time_and_the_rest()
        => FactPlans.Hold(HighLow() with { Stale = new TimeOnly(8, 12), Graph = Hours() });

    private static FactCard Drive() => new(FactClass.Live, ["C: free space", "C: free"], [FactFigure.Of("419", " GB of 931 GB") with { Limited = true }, FactFigure.Of("419", " GB")])
    {
        Tags = ["C: free", "C:"],
        ShortFigures = [FactFigure.Of("45", "%")],
        Dot = FactFigure.Of("45"),
        Limit = new FactWords("of 931 GB") { AsIs = true },
        Level = new FactLevel("Fine"),
        Context = ["Samsung SSD 990"],
        SmallPicture = new FactRail(0.45),
        Picture = new FactRail(0.45, "419 GB free", "512 GB used"),
        Rows = [Row("Used", "512 GB"), Row("File system", "NTFS"), Row("D: free", "1.2 TB")],
    };

    [Fact]
    public void S21974_a_limit_said_on_one_line_is_said_under_an_arc_too()
    {
        FactPlans.Hold(Drive());
        FactPlans.Hold(Drive(), gauge: true);
        FactPlans.Hold(Drive() with { Rows = [] }, gauge: true);
    }

    /// <summary>[S-21963] A figure says a word only whole, and no word at all is said by none.</summary>
    [Fact]
    public void S21963_a_figure_says_whole_words_only()
    {
        Assert.True(FactFigure.Says("Hazardous 310", "310"));
        Assert.False(FactFigure.Says("Hazardous 310", "31"));
        Assert.False(FactFigure.Says("Hazardous 310", string.Empty));
    }

    /// <summary>[S-21966] The first of a ranked list keeps its row on a narrow card, its name cut; another fact's name is never cut.</summary>
    [Fact]
    public void S21966_a_ranked_list_never_leaves_out_its_first()
    {
        FactLine[] programs = [Row("Desktop Window Manager Session Host", "6%"), Row("Search", "2%")];
        IReadOnlyList<string> Names(bool cuts) => [.. FactPlans.Of(Drive() with { Rows = [], Causes = new FactCauses("Programs", [.. programs.Select(p => p with { Cuts = cuts })]) }, 200, 800)
            .Parts.OfType<FactRowsPart>().Where(p => p.Spot == FactSpot.Causes).SelectMany(p => p.Lines).Select(l => l.Row.Name)];

        var cut = Names(cuts: true);
        Assert.Equal(2, cut.Count);
        Assert.StartsWith("Desktop", cut[0], StringComparison.Ordinal);
        Assert.EndsWith("…", cut[0], StringComparison.Ordinal);
        Assert.Equal("Search", cut[1]);
        Assert.DoesNotContain(Names(cuts: false), n => n.StartsWith("Desktop", StringComparison.Ordinal));
    }

    /// <summary>[S-21966] The days of a week say their sky all or none, on bars of one length and one left edge.</summary>
    [Fact]
    public void S21966_a_week_s_rows_are_alike()
    {
        FactLine Day(string name, string low, string high, string sky, string? chance) => FactLine.Of(name, low + " " + high) with { Range = new FactRange(low, high, 0.2, 0.7) { Said = sky, Chance = chance } };
        var card = new FactCard(FactClass.Live, ["High and low"], [FactFigure.Of("13°", " 5°")])
        {
            Kind = FigureKind.Pair,
            Rows = [Day("Friday", "5°", "13°", "Overcast", null), Day("Wednesday", "-11°", "-9°", "Thunderstorm", "80%"), Day("Sunday", "3°", "9°", "Clear", null)],
        };
        var spoken = new HashSet<int>();
        for (var width = 300.0; width <= 520; width += 5)
        {
            var parts = FactPlans.Of(card, width, 260).Parts;
            var said = parts.OfType<FactText>().Count(t => t.Text is "Overcast" or "Thunderstorm" or "Clear");
            spoken.Add(said);
            Assert.True(said is 0 or 3, $"{width}: {said} of 3 rows say their sky");
            Assert.Single(parts.OfType<FactShape>().Where(s => s.Role == ColourRole.Track && s.Spot == FactSpot.Rows).Select(s => (s.Box.X, s.Box.Width)).Distinct());
        }

        Assert.Equal([0, 3], spoken.Order());
    }

    /// <summary>[S-21966] A narrow high card has a week's rows where the values it has fit, all of them or none, whatever a colder week would need.</summary>
    [Fact]
    public void S21966_a_week_stands_on_a_narrow_card_by_the_values_it_has()
    {
        FactCard Week(string low, string high) => new(FactClass.Live, ["High and low"], [FactFigure.Of("13°", " 5°")])
        {
            Kind = FigureKind.Pair,
            Rows =
            [
                .. new[] { ("Friday", "Fri", "5°", "13°"), ("Wednesday", "Wed", low, high) }.Select(d => FactLine.Of(d.Item1, d.Item4 + " " + d.Item3, d.Item2) with
                {
                    Held = "-88° -88°", Range = new FactRange(d.Item3, d.Item4, 0.2, 0.7),
                }),
            ],
        };
        int Days(FactCard card) => FactPlans.Of(card, 120, 240).Parts.OfType<FactText>().Count(t => t.Spot == FactSpot.Rows && t.Text is "Fri" or "Wed");
        Assert.Equal(2, Days(Week("4°", "11°")));
        Assert.Equal(0, Days(Week("-88.5°", "-88.5°")));
        FactPlans.Hold(Week("4°", "11°"));
    }

    /// <summary>[S-21962] The least card says a number whole; a degree sign with no room for it goes.</summary>
    [Fact]
    public void S21962_the_least_card_never_cuts_a_degree_sign()
    {
        var card = new FactCard(FactClass.Live, ["Temperature"], [FactFigure.Of("-13", " °C")]) { Tags = ["Temp"], Dot = FactFigure.Of("-13°") };
        string At(double width) => Assert.Single(FactPlans.Of(card, width, 20).Parts.OfType<FactText>()).Text;
        Assert.Equal("-13", At(16));
        Assert.Equal("-13°", At(30));
    }

    /// <summary>[S-21962] A number wider than its box is never cut: the kind's glyph stands for it until it is whole.</summary>
    [Fact]
    public void S21962_a_number_with_no_room_leaves_its_place_to_the_glyph()
    {
        var card = new FactCard(FactClass.Constant, ["Processes"], [FactFigure.Of("142")]) { Sign = "S" };
        Assert.Equal("S", Assert.IsType<FactGlyph>(Assert.Single(FactPlans.Of(card, 16, 16).Parts)).Glyph);
        Assert.Equal("142", Assert.IsType<FactText>(Assert.Single(FactPlans.Of(card, 30, 20).Parts)).Text);
    }

    /// <summary>[S-21962] The glyph that stands for a figure keeps 4 to every side at every widget scale, or is as small as a glyph gets.</summary>
    [Theory]
    [InlineData(1, 20, 12)]
    [InlineData(1.05, 20, 12)]
    [InlineData(1.25, 20, 12)]
    [InlineData(1, 40, 16)]
    [InlineData(1.05, 40, 16)]
    [InlineData(1.25, 40, 16)]
    public void S21962_a_glyph_for_a_figure_keeps_off_the_edge(double scale, double box, double size)
    {
        var card = new FactCard(FactClass.Constant, ["File system"], [FactFigure.Of("Unformatted")]) { Kind = FigureKind.Text, Glyph = "S" };
        var inner = box / scale;
        var glyph = Assert.IsType<FactGlyph>(Assert.Single(FactPlans.Of(card, inner, inner).Parts)).Box;
        Assert.Equal((size, size), (glyph.Width, glyph.Height));
        var least = size > 12 ? FamilySpace.S1 : Math.Floor((Math.Floor(inner) - size) / 2);
        Assert.All(new[] { glyph.X, glyph.Y, inner - glyph.X - size, inner - glyph.Y - size }, inset => Assert.True(inset >= least, $"{inset} of {least}"));
    }

    /// <summary>[S-21964] A piece that stands alone shares no line, before another or after it; on one line the first stands.</summary>
    [Fact]
    public void S21964_a_piece_that_stands_alone_shares_no_line()
    {
        FactCard Of(params IReadOnlyList<FactWords> context) => new(FactClass.Live, ["Daylight"], [FactFigure.Read("8h 27m")]) { Context = context };
        FactWords longer = new("longer") { Alone = true };
        IReadOnlyList<string> Said(FactCard card, double height) => [.. FactPlans.Of(card, 300, height).Parts.OfType<FactText>().Where(t => t.Spot == FactSpot.Context).Select(t => t.Text)];
        Assert.Equal(["Longer", "Until 4:38 PM"], Said(Of(longer, "until 4:38 PM"), 200));
        Assert.Equal(["Until 4:38 PM", "Longer"], Said(Of("until 4:38 PM", longer), 200));
        Assert.Equal(["Longer"], Said(Of(longer, "until 4:38 PM"), 60));
        Assert.Equal(["Until 4:38 PM"], Said(Of("until 4:38 PM", longer), 60));
        FactPlans.Hold(Of(longer, "until 4:38 PM"));
    }

    /// <summary>[S-21969] An old reading is one level quieter in every box, its unit too, and its mark stands on the first line behind the name.</summary>
    [Fact]
    public void S21969_an_old_reading_is_quieter_and_marked_on_the_first_line()
    {
        var card = new FactCard(FactClass.Live, ["Wind"], [FactFigure.Read("14 km/h")]) { Tags = ["Wind"], Ages = true, Stale = new TimeOnly(8, 12) };
        foreach (var (width, height) in FactPlans.Sizes)
        {
            var parts = FactPlans.Of(card, width, height).Parts;
            if (parts.OfType<FactText>().FirstOrDefault(t => t.Spot == FactSpot.Figure) is not { Runs: var runs })
            {
                continue;
            }

            Assert.Equal(ColourRole.TextSecondary, runs[0].Role);
            Assert.All(runs.Skip(1), r => Assert.Equal(ColourRole.TextTertiary, r.Role));
            if (width >= 260 || (width >= 100 && height >= 50))
            {
                var (name, mark) = (parts.First(p => p.Spot == FactSpot.Name).Box, Assert.Single(parts.OfType<FactGlyph>(), g => g.Glyph == Glyphs.Warning).Box);
                Assert.True(mark.X >= name.X + name.Width && mark.Y < name.Y + name.Height && mark.Y + mark.Height > name.Y, $"{width}x{height}: {mark} off the line of {name}");
            }
        }

        FactPlans.Hold(card);
    }

    /// <summary>[S-21976] The kind's fullest card gives all of them their form and the size and side of the figure, whatever a state lacks.</summary>
    [Fact]
    public void S21976_the_fullest_card_types_every_state()
    {
        FactCard Of(string figure) => new(FactClass.Moment, ["Next full moon"], [FactFigure.Of(figure)]) { Kind = FigureKind.Text, Context = ["in 29d"] };
        var full = Of("Wed, Sep 30");
        var (soon, late) = (Of("Today") with { Held = full, Context = [] }, Of("Fri, Jan 22") with { Held = full });
        var graphed = Full();
        var plain = graphed with { Graph = null, Rows = [], Held = graphed };
        foreach (var (width, height) in FactPlans.Sizes.Where(s => s.Width >= 60))
        {
            Assert.True(Type(soon, width, height) == Type(late, width, height), $"{width}x{height}: {Type(soon, width, height)} and {Type(late, width, height)}, {string.Join('|', FactPlans.Texts(FactPlans.Of(soon, width, height)))} and {string.Join('|', FactPlans.Texts(FactPlans.Of(late, width, height)))}");
            Assert.True(Type(graphed, width, height) == Type(plain, width, height), $"{width}x{height}: {Type(graphed, width, height)} and {Type(plain, width, height)}");
        }

        FactPlans.Hold(soon);
        FactPlans.Hold(plain);

        static (double Size, bool Right) Type(FactCard card, double width, double height)
        {
            var figure = FactPlans.Of(card, width, height).Parts.OfType<FactText>().First(p => p.Spot == FactSpot.Figure);
            return (figure.Runs[0].Step.FontSize, width >= 260 && figure.Box.X > 40);
        }
    }

    /// <summary>[S-21963] Of a figure in words the longest that fits stands: a larger card takes no shorter word to set it larger.</summary>
    [Fact]
    public void S21963_a_larger_card_keeps_the_longer_word()
    {
        var card = new FactCard(FactClass.Constant, ["Kind of drive Z:", "Drive Z:"], [FactFigure.Of("Disconnected network drive"), FactFigure.Of("Network")])
        {
            Kind = FigureKind.Text, Tags = ["Z:"], Context = ["media"],
        };
        string At(double width, double height) => FactPlans.Of(card, width, height).Parts.OfType<FactText>().Single(t => t.Spot == FactSpot.Figure).Text;
        Assert.All(new[] { 60.0, 100, 130, 200, 400 }, height => Assert.Equal("Disconnected network drive", At(300, height)));
        Assert.Equal("Network", At(110, 100));
        FactPlans.Hold(card);
    }

    /// <summary>[S-21965] Where a scale has no room for both levels' labels, the one the value is nearer to stands.</summary>
    [Theory]
    [InlineData(52, "warm 85")]
    [InlineData(97, "95 hot")]
    public void S21965_a_narrow_scale_names_the_nearer_level(double celsius, string label)
    {
        var card = Full() with
        {
            Rows = [], Causes = null, Graph = null,
            Picture = new FactScale(20, 110, celsius, "20 °C", new FactStop(85, "warm 85"), new FactStop(95, "95 hot")),
        };
        IReadOnlyList<string> Labels(double width) => [.. FactPlans.Of(card, width, 240).Parts.OfType<FactText>().Where(t => t.Spot == FactSpot.Picture).Select(t => t.Text)];
        Assert.Equal([label], Labels(120));
        Assert.Equal(3, Labels(300).Count);
        FactPlans.Hold(card);
    }

    /// <summary>[S-21965] A track without room for its own moment's name says no other moment's instead.</summary>
    [Fact]
    public void S21965_a_track_names_its_own_moment_or_none()
    {
        var card = new FactCard(FactClass.Moment, ["Sunset"], [FactFigure.Of("21:26")])
        {
            Picture = new FactTrack([new FactStretch(0.2, 0.9, ColourRole.TextTertiary)], 0.4, new FactStop(0.88, "Sunset over the sea"), [new FactStop(0.2, "Sunrise")]),
        };
        IReadOnlyList<string> Named(double width) => [.. FactPlans.Of(card, width, 200).Parts.OfType<FactText>().Where(t => t.Spot == FactSpot.Picture).Select(t => t.Text)];
        Assert.Empty(Named(110));
        Assert.Contains("Sunset over the sea", Named(180));
        FactPlans.Hold(card);
    }

    /// <summary>[S-21969] A strip of 300 by 30 with an old reading says so: the time, else the sign alone, before a longer name.</summary>
    [Fact]
    public void S21969_a_strip_marks_an_old_reading()
    {
        static FactCard Old(string[] names, string word, string number, string unit) => Worded(word, number, unit) with { Names = names, Tags = [names[^1]], Stale = new TimeOnly(11, 45), Ages = true, Graph = null };
        var uv = Old(["UV index"], "Low", "1", string.Empty);
        var pollen = Old(["Grass pollen", "Grass"], "Moderate", "12", "/m³");
        var index = Old(["Air quality, EU index", "EU index"], "Fair", "25", string.Empty);
        Assert.All(new[] { uv, pollen, index }, card => Assert.Contains(FactPlans.Of(card, 300, 30).Parts, p => p is FactGlyph g && g.Glyph == Glyphs.Warning));
        Assert.All(new[] { uv, pollen, index }, card => FactPlans.Hold(card));
    }

    /// <summary>[S-21979] Two wordings are one quantity by their digits, a share never an amount.</summary>
    [Fact]
    public void S21979_a_share_is_never_an_amount()
    {
        Assert.True(FactFigure.Alike(FactFigure.Of("419", " GB"), FactFigure.Of("419", " of 931 GB")));
        Assert.True(FactFigure.Alike(FactFigure.Of("On battery", " 78%"), FactFigure.Of("78", "%")));
        Assert.True(FactFigure.Alike(FactFigure.Of("Network drive"), FactFigure.Of("Network")));
        Assert.True(FactFigure.Alike(FactFigure.Of("200", " MB"), FactFigure.Of("0.2", " of 32 GB")));
        Assert.True(FactFigure.Alike(FactFigure.Of("On battery"), FactFigure.Of("78", "%")));
        Assert.False(FactFigure.Alike(FactFigure.Of("55", "%"), FactFigure.Of("512", " of 931 GB")));
        Assert.False(FactFigure.Alike(FactFigure.Of("50", "%"), FactFigure.Of("50", " of 100 GB")));
    }

    /// <summary>[S-21979] What leads a card is one quantity as it widens, and the rail does not say it again.</summary>
    [Fact]
    public void S21979_one_quantity_leads_and_the_rail_does_not_repeat_it()
    {
        var used = Drive() with
        {
            Figures = [FactFigure.Of("512", " of 931 GB") with { Limited = true }, FactFigure.Of("55", "%")],
            ShortFigures = [],
            Dot = FactFigure.Of("55"),
            Level = null,
            Picture = new FactRail(0.55, "55% used", "419 GB free"),
        };
        FactPlans.Hold(used);
        string Lead(double width, double height) => FactPlans.Of(used, width, height).Parts.OfType<FactText>().First(t => t.Spot == FactSpot.Figure).Text;
        Assert.All(new[] { 180.0, 200, 259, 260, 300, 560 }, width => Assert.Equal("512 of 931 GB", Lead(width, 60)));
        Assert.Equal("512 of 931 GB", Lead(400, 400));

        IEnumerable<string> Ends(FactCard card) => FactPlans.Of(card, 400, 400).Parts.OfType<FactText>().Where(t => t.Spot == FactSpot.Picture).Select(t => t.Text);
        Assert.Equal(["55% used", "419 GB free"], Ends(used));
        Assert.Equal(["419 GB free"], Ends(used with { Figures = [FactFigure.Of("55", "%")], Limit = null }));
    }

    private static FactCard Worded(string word, string number, string unit) => new(FactClass.Live, ["Air quality, US index", "US index"], [new FactFigure(new FigurePart(word, " "), new FigurePart(number, unit))])
    {
        Tags = ["US air"],
        Kind = FigureKind.Text,
        ShortFigures = [FactFigure.Of(number, unit)],
        Dot = FactFigure.Of(number),
        Level = new FactLevel(word, ColourRole.Critical),
        Context = ["until 11 AM", "then very bad"],
        SmallPicture = new FactRail(1),
        Graph = Hours(),
        Rows = [Row("Highest", "300 today, 11 AM"), Row("Friday", "Very unhealthy, up to 292"), Row("Saturday", "Good, up to 20")],
    };

    /// <summary>[S-21963] A number with its level's word: neither is lost to the other, to a larger type or to an old reading's time.</summary>
    [Fact]
    public void S21963_a_figure_with_its_level_s_word_keeps_both()
    {
        FactPlans.Hold(Worded("Hazardous", "310", string.Empty));
        // Two that read the same, the second one with less room kept for its other values: the least cards have that one.
        var one = Worded("Hazardous", "310", string.Empty).Figures[0];
        FactPlans.Hold(Worded("Hazardous", "310", string.Empty) with
        {
            Figures = [one with { Held = [FactFigure.Of("Unhealthy for sensitive groups", " 200")] }, one with { Held = [FactFigure.Of("Hazardous", " 200")] }],
            Graph = null,
        });
        FactPlans.Hold(Worded("Hazardous", "310", string.Empty) with { Stale = new TimeOnly(11, 45) });
        FactPlans.Hold(Worded("Moderate", "12", "/m³") with { Stale = new TimeOnly(11, 45), Graph = null });
        FactPlans.Hold(Worded("None", "0", "/m³") with { Names = ["Mugwort pollen", "Mugwort"], Tags = ["Mugwort"], Context = [], Rows = [], Graph = null });
    }

    /// <summary>[S-21963] A longer wording that fits a wider card is in no smaller type than the shorter one before it.</summary>
    [Fact]
    public void S21963_a_longer_wording_never_makes_the_figure_smaller()
    {
        FactPlans.Hold(new FactCard(FactClass.Live, ["Battery state"], [FactFigure.Of("On battery", " 78%")])
        {
            Tags = ["Battery"], Kind = FigureKind.Text, ShortFigures = [FactFigure.Of("78", "%")], Dot = FactFigure.Of("78"), Context = ["3h 41m left", "drawing 14.1 W"], Rows = [Row("Health", "95%")],
        });
        FactPlans.Hold(new FactCard(FactClass.Constant, ["Kind of drive C:", "Kind of C:"], [FactFigure.Of("Network drive"), FactFigure.Of("Network")])
        {
            Tags = ["C:"], Kind = FigureKind.Text, Context = ["Backups of the whole studio 2019 to 2026", "NTFS"], Rows = [Row("File system", "NTFS"), Row("Size", "931 GB"), Row("Free", "419 GB")],
        });
        FactPlans.Hold(new FactCard(FactClass.Moment, ["Alder pollen"], [FactFigure.Of("1,024.5", " MB/s")]) { Tags = ["Alder"] });
    }

    /// <summary>[S-21977] The one fact is the largest thing on a card with room to spare; where a graph earns the room it stays 28.</summary>
    [Fact]
    public void S21977_the_figure_of_a_card_without_a_graph_takes_the_spare_room()
    {
        foreach (var card in new[] { Constant(), HighLow(), Drive(), new FactCard(FactClass.Constant, ["Drive type"], [FactFigure.Of("SSD")]) { Kind = FigureKind.Text } })
        {
            Assert.True(Size(FactPlans.Of(card, 400, 400)) >= FamilyType.Hero68.FontSize, card.Names[0]);
            Assert.True(Size(FactPlans.Of(card, 300, 100)) >= FamilyType.Title.FontSize, card.Names[0]);
        }

        Assert.Equal(FamilyType.Big28.FontSize, Size(FactPlans.Of(Full(), 400, 400)));
        Assert.Equal(FamilyType.Body.FontSize, Size(FactPlans.Of(Constant(), 300, 60)));
    }

    /// <summary>[S-21977] A graph or causes that are only on their way keep their place: the figure does not turn when they come.</summary>
    [Fact]
    public void S21977_what_is_still_to_be_read_has_its_place()
    {
        var read = Full(other: true);
        var waiting = read with { Causes = null, Graph = null, Awaits = FactAwaits.Causes | FactAwaits.OtherGraph };
        foreach (var (width, height) in FactPlans.Sizes)
        {
            Assert.Equal(Size(FactPlans.Of(read, width, height)), Size(FactPlans.Of(waiting, width, height)));
        }
    }

    /// <summary>[S-21966] What is read later comes under the rows or beside them: no row moves for it.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S21966_what_comes_later_moves_no_row(bool other)
    {
        var read = Full(other);
        var waiting = read with { Causes = null, Graph = null, Awaits = FactAwaits.Causes | (other ? FactAwaits.OtherGraph : FactAwaits.Graph) };
        static List<GraphBox> Rows(FactPlan plan) => [.. plan.Parts.Where(p => p.Spot == FactSpot.Rows).Select(p => p.Box)];
        Assert.All(FactPlans.Sizes, box => Assert.Equal(Rows(FactPlans.Of(waiting, box.Width, box.Height)), Rows(FactPlans.Of(read, box.Width, box.Height))));
    }

    /// <summary>[S-21966] The rows stand where they stood when a larger card gets the causes.</summary>
    [Fact]
    public void S21966_the_causes_stand_under_the_rows()
    {
        var plan = FactPlans.Of(Full() with { Graph = null }, 400, 400);
        Assert.True(plan.Parts.First(p => p.Spot == FactSpot.Rows).Box.Y < plan.Parts.First(p => p.Spot == FactSpot.Causes).Box.Y);
    }

    /// <summary>[S-21967] On a wide card with nothing beside its rows the graph has the right half, from the top to the foot.</summary>
    [Fact]
    public void S21967_a_graph_takes_the_half_nothing_else_has()
    {
        var card = Full(other: true) with { Causes = null, Rows = [Row("GPU clock", "1,605 MHz")] };
        var graph = FactPlans.Of(card, 600, 200).Parts.OfType<FactCurve>().Single().Box;
        Assert.True(graph is { X: >= 280, Height: >= 180 } && graph.X + graph.Width == 600);
        FactPlans.Hold(card);
    }

    /// <summary>[S-21968] A colour never stands without its word where a line has room for it: it goes before the limit and before a longer name.</summary>
    [Fact]
    public void S21968_past_a_level_its_word_comes_first()
    {
        var card = new FactCard(FactClass.Live, ["Memory committed", "Committed"], [FactFigure.Of("35", " of 37 GB") with { Limited = true }, FactFigure.Of("35", " GB")])
        {
            Tags = ["Commit"], Limit = "of 37 GB", Level = new FactLevel("Nearly full", ColourRole.Critical), SmallPicture = new FactRail(0.9), Picture = new FactRail(0.9),
        };
        Assert.All(new[] { (110.0, 100.0), (300, 30), (300, 60) }, box
            => Assert.Contains(FactPlans.Of(card, box.Item1, box.Item2).Parts.OfType<FactText>(), t => t.Text.StartsWith("Nearly full", StringComparison.Ordinal)));
        FactPlans.Hold(card);
    }

    /// <summary>[S-21966] A program's name is cut only where its row is full, whatever room a wider value would take.</summary>
    [Fact]
    public void S21966_a_name_with_room_is_whole()
    {
        const string name = "Desktop Window Manager";
        var value = "212 MB";
        var room = Math.Ceiling(FactPlans.Measure(name, FamilyType.Body) + FactPlans.Measure(value, FamilyType.Body)) + FamilySpace.Inset;
        var line = FactLine.Of(name, value) with { Cuts = true, Keeps = true, Held = "888.8 GB" };
        var card = new FactCard(FactClass.Live, ["Memory"], [FactFigure.Of("21", " GB")]) { Causes = new FactCauses("Using", [line, line with { Row = new FactRow("Search", FactValue.Figure("1 MB")) }]) };
        var rows = FactPlans.Of(card, room + (2 * FamilySpace.Inset) + 1, 300).Parts.OfType<FactRowsPart>().Single(p => p.Spot == FactSpot.Causes);
        Assert.Equal(name, rows.Lines[0].Row.Name);
    }

    /// <summary>[S-21978] A level's colour brings its own ground where the card has none; no reading, no colour, no plate.</summary>
    [Fact]
    public void S21978_a_figure_that_warns_has_a_ground()
    {
        ColourRole? Plate(ColourRole? role) => (Full() with { Level = new FactLevel("Word", role) }).Plate;
        Assert.Equal(ColourRole.CriticalGround, Plate(ColourRole.Critical));
        Assert.Equal(ColourRole.CautionGround, Plate(ColourRole.Caution));
        Assert.Null(Plate(null));
        Assert.Null((Full() with { Level = null }).Plate);
        Assert.Null(FactCard.Unread(FactClass.Live, ["CPU temperature"], ["CPU"], new FactWords("Not reported")).Plate);
    }

    /// <summary>[S-21962] The one rule of alignment: under 60 wide the figure and its tag stand in the middle, from there everything stands left.</summary>
    [Fact]
    public void S21962_under_60_wide_all_is_centred_from_60_on_all_is_left()
    {
        foreach (var width in new[] { 40, 59, 60, 99, 100, 250, 300, 400 })
        {
            var texts = FactPlans.Of(Full(), width, 60).Parts.OfType<FactText>().Where(t => t.Spot is FactSpot.Name).ToList();
            Assert.All(texts, t => Assert.True(width < 60 ? Math.Abs(width - t.Box.Width - (2 * t.Box.X)) <= 1 : t.Box.X <= 12, $"{width}: {t.Box}"));
        }
    }

    [Fact]
    public void S21974_the_newest_probes_stay_on_the_card()
        => FactPlans.Hold(new FactCard(FactClass.Live, ["Average ping", "Average"], [FactFigure.Of("24", " ms")])
        {
            Tags = ["Ping"],
            Context = ["1.1.1.1", "last 60 probes"],
            SmallPicture = new FactProbes([.. Enumerable.Range(0, 60).Select(i => 20.0 + (i % 7))], 40),
        });

    [Fact]
    public void S21963_an_address_over_two_lines_is_one_figure()
    {
        var card = new FactCard(FactClass.Constant, ["Local address"], [FactFigure.Of("192.168.178.114")]) { Tags = ["Local"], Kind = FigureKind.Text, Address = true, ShortFigures = [FactFigure.Of(".178.114")], Dot = FactFigure.Of("114") };
        Assert.True(FactPlans.Of(card, 60, 60).Parts.Count(p => p.Spot == FactSpot.Figure) > 1);
        FactPlans.Hold(card);
    }

    [Fact]
    public void S21976_a_rails_ends_come_and_go_by_their_widest_values()
    {
        FactPlans.Same(At("5.8 GB used", "9.1 GB free"), At("15.8 GB used", "19.1 GB free"), text => text.Replace("15.8", "5.8", StringComparison.Ordinal).Replace("19.1", "9.1", StringComparison.Ordinal));

        static FactCard At(string used, string free) => Full() with
        {
            Picture = new FactRail(0.5, new FactWords(used) { Held = ["88.8 GB used"] }, new FactWords(free) { Held = ["88.8 GB free"] }),
        };
    }

    [Fact]
    public void S21976_a_phrase_that_opens_a_line_is_held_with_its_capital()
    {
        // A capital is a DIP or two wider: only every width shows where a form turns by it.
        for (var width = 100; width <= 420; width++)
        {
            foreach (var height in new[] { 30, 60, 100 })
            {
                Assert.Equal(Texts("until 8:40 PM", width, height), Texts("until 11:54 AM", width, height));
            }
        }

        static IEnumerable<string> Texts(string until, double width, double height)
            => [$"{width}x{height}", .. FactPlans.Texts(FactPlans.Of(At(until), width, height)).Select(t => t.Replace("11:54 AM", "8:40 PM", StringComparison.Ordinal))];

        static FactCard At(string until) => new(FactClass.Live, ["Battery"], [FactFigure.Of("80", "%")])
        {
            Note = new FactWords(until) { Held = ["until 11:54 AM", "until 10:48 PM"] },
            NoteInContext = false,
            Context = [new FactWords("drawing 8.1 W", "8.1 W"), "on battery"],
        };
    }

    [Fact]
    public void S21974_every_box_from_20_to_800_holds_and_a_larger_one_never_says_the_figure_smaller()
    {
        foreach (var card in new[] { Full(), Moment(), Constant() })
        {
            for (var height = 20; height <= 800; height += 13)
            {
                var last = 0.0;
                for (var width = 100; width <= 800; width += 13)
                {
                    FactPlans.Hold(card, width, height, bare: false, gauge: false);
                    var size = Size(FactPlans.Of(card, width, height));
                    Assert.True(size >= last, $"{card.Names[0]} {width}x{height}: {size} after {last}");
                    last = size;
                }
            }
        }
    }

    [Fact]
    public void S21966_the_ladder_adds_the_picture_then_the_graph_or_rows_and_an_other_graph_only_from_200()
    {
        var natural = FactPlans.Of(Full(), 300, 60);
        Assert.True(natural.Shows(FactSpot.Context));
        Assert.False(natural.Shows(FactSpot.Rows) || natural.Shows(FactSpot.Graph));
        Assert.True(FactPlans.Of(Full(), 300, 200).Shows(FactSpot.Graph));
        Assert.False(FactPlans.Of(Full(other: true), 800, 199).Shows(FactSpot.Graph));
        var large = FactPlans.Of(Full(), 600, 400);
        Assert.All(new[] { FactSpot.Picture, FactSpot.Rows, FactSpot.Causes, FactSpot.Graph }, spot => Assert.True(large.Shows(spot), $"{spot}"));
    }

    [Fact]
    public void S21964_what_is_said_already_is_no_row_unless_it_is_another_fact()
    {
        var card = Full() with { Graph = null, Causes = null, Rows = [Row("The same", "64 °C"), Row("CPU load", "31 %")] };
        IEnumerable<string> Named(FactCard c) => FactPlans.Of(c, 300, 400).Parts.OfType<FactRowsPart>().SelectMany(r => r.Lines).Select(l => l.Row.Name);
        Assert.DoesNotContain("The same", Named(card));
        Assert.Contains("The same", Named(card with { Rows = [card.Rows[0] with { Keeps = true }] }));
    }

    [Fact]
    public void S21966_rows_shorten_their_names_together_and_never_cut_one()
    {
        var card = Moment() with
        {
            Rows = [FactLine.Of("First light tomorrow", new TimeOnly(7, 31), "First light"), FactLine.Of("Sunrise tomorrow", new TimeOnly(8, 5), "Sunrise")],
        };
        string[] Named(double width) => [.. FactPlans.Of(card, width, 400).Parts.OfType<FactRowsPart>().SelectMany(r => r.Lines).Select(l => l.Row.Name)];
        Assert.Equal(["First light tomorrow", "Sunrise tomorrow"], Named(400));
        Assert.Equal(["First light", "Sunrise"], Named(190));
    }

    private static FactCard Air(string name) => new(FactClass.Live, [name], [FactFigure.Of("Fair 25"), FactFigure.Of("25")])
    {
        Level = new FactLevel("Fair"),
        Context = ["PM2.5 the most", "up to 31 at 3 PM"],
    };

    [Fact]
    public void S21964_a_word_the_figure_holds_is_not_said_again()
    {
        var card = Air("Air quality");
        Assert.Equal("Air quality · Fair 25 · PM2.5 the most · up to 31 at 3 PM", card.Tooltip);
        foreach (var (width, height) in FactPlans.Sizes)
        {
            var texts = FactPlans.Texts(FactPlans.Of(card, width, height));
            Assert.True(texts.Count(t => t.Contains("Fair", StringComparison.Ordinal)) <= 1, $"{width}x{height}: {string.Join(" / ", texts)}");
        }

        FactPlans.NeverLess(card);
    }

    [Fact]
    public void S21963_two_figures_written_alike_are_one_and_a_unit_without_room_beside_its_number_opens_the_next_line()
    {
        Assert.Equal(FactFigure.Of("4.87", " GHz"), FactFigure.Of("4.87", " GHz"));
        Assert.NotEqual(FactFigure.Of("4.87", " GHz"), FactFigure.Of("4.87", " MHz"));
        var pressure = new FactCard(FactClass.Live, ["Air pressure"], [FactFigure.Of("1,013", " hPa")]) { Tags = ["Air"] };
        Assert.Equal(["Air", "1,013", "hPa"], FactPlans.Texts(FactPlans.Of(pressure, 68, 90)));
        FactPlans.NeverLess(pressure);
    }

    [Fact]
    public void S21962_the_small_stack_keeps_4_at_60_wide_and_8_from_68_whatever_its_name()
    {
        foreach (var name in new[] { "UV", "Grass" })
        {
            double[] sides = [.. new double[] { 60, 68, 99 }.Select(w => FactPlans.Of(Air(name), w, 60).Parts.OfType<FactText>().First(t => t.Spot == FactSpot.Name).Box.X)];
            Assert.Equal(new double[] { 4, 8, 8 }, sides);
        }
    }

    [Fact]
    public void S21969_without_a_reading_the_card_says_why_and_draws_nothing_else()
    {
        var off = FactCard.Unread(FactClass.Live, ["Wind"], [], "No connection");
        foreach (var (width, height) in FactPlans.Sizes)
        {
            var plan = FactPlans.Of(off, width, height);
            Assert.Contains("--", FactPlans.Texts(plan));
            Assert.DoesNotContain(plan.Parts, p => p.Spot is FactSpot.Picture or FactSpot.Rows or FactSpot.Causes or FactSpot.Graph);
        }

        Assert.Contains("No connection", FactPlans.Texts(FactPlans.Of(off, 300, 60)));
    }

    [Fact]
    public void S21970_the_gauge_stands_from_100_by_90_and_is_the_card_under_it()
    {
        Assert.Contains(FactPlans.Of(Full(), 160, 130, gauge: true).Parts, p => p is FactArc);
        Assert.DoesNotContain(FactPlans.Of(Full(), 99, 130, gauge: true).Parts, p => p is FactArc);
        Assert.DoesNotContain(FactPlans.Of(Full(), 300, 89, gauge: true).Parts, p => p is FactArc);
    }

    /// <summary>[S-21970] The arc arrives only where the figure stands whole in it: "512.5 MB/s" fits the large one alone, "1,024.5 MB/s" none.</summary>
    [Theory]
    [InlineData("80%", true, true)]
    [InlineData("512.5 MB/s", false, true)]
    [InlineData("1,024.5 MB/s", false, false)]
    public void S21970_an_arc_never_costs_the_figure_its_unit(string figure, bool small, bool large)
    {
        var card = new FactCard(FactClass.Live, ["Battery health"], [FactFigure.Read(figure)]) { GaugeNames = ["Health"] };
        bool Arc(double width, double height) => FactPlans.Of(card, width, height, gauge: true).Parts.Any(p => p is FactArc);
        Assert.Equal((small, large, large), (Arc(100, 90), Arc(150, 126), Arc(600, 400)));
        FactPlans.Hold(card, gauge: true, turns: true);
    }

    /// <summary>[S-21968] A line whose word stands beside the name says no more there than the column of a wider one.</summary>
    [Fact]
    public void S21968_a_word_beside_its_name_stands_alone()
        => FactPlans.Hold(new FactCard(FactClass.Live, ["Wind"], [FactFigure.Read("14 km/h")])
        {
            Level = new FactLevel("Light", ColourRole.TextPrimary),
            Context = [new FactWords("from the southwest", "southwest", "SW"), "gusts 29"],
        });

    [Theory]
    [InlineData("4:38 PM", "4:38| PM")]
    [InlineData("3h 41m", "3|h |41|m")]
    [InlineData("1,013 hPa", "1,013| hPa")]
    [InlineData("-3 °C", "-3| °C")]
    [InlineData("Li-ion", "Li-ion|")]
    [InlineData("80%", "80|%")]
    public void S21963_a_written_reading_is_its_numbers_and_their_units(string text, string parts)
        => Assert.Equal(parts, string.Join('|', FactFigure.Read(text).Parts.SelectMany(p => new[] { p.Number, p.Unit })));

    [Fact]
    public void S21963_a_length_a_time_and_a_share_are_worded_by_the_app_s_formatter()
    {
        var (length, time) = (new TimeSpan(3, 41, 0), new TimeOnly(16, 38));
        Assert.Equal(Formatting.Duration(length), FactFigure.Of(length).Text);
        Assert.Equal(LocaleFormat.Time(time), FactFigure.Of(time).Text);
        Assert.Equal(Formatting.Percent(0.42), FactFigure.Percent(0.42).Text);
        Assert.Contains(Formatting.Duration(length), FactSay.In(length).Ways[0], StringComparison.Ordinal);
        Assert.Contains(LocaleFormat.Time(time), FactSay.Since(time).Ways[0], StringComparison.Ordinal);
        Assert.Contains(LocaleFormat.Time(time), FactSay.Until(time).Ways[0], StringComparison.Ordinal);
    }

    [Fact]
    public void S21967_a_service_s_hours_start_an_hour_before_now_and_name_their_hours_or_from_two_days_on_their_days()
    {
        var first = new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);
        List<(DateTimeOffset At, double? Value)> hours = [.. Enumerable.Range(0, 100).Select(i => (first.AddHours(i), (double?)i))];
        var (values, words) = FactHours.Of(Locale.En, hours, h => h.At, h => h.Value, first.AddHours(1.5), 24);
        Assert.Equal((26, 0, 1, 25), (values.Count, values[0], values[1], values[^1]));
        Assert.Equal((2, 11), (words[0].At, words[0].Hour));
        Assert.Equal("Thu", words.Single(w => w.Hour == 0).Label);

        var (_, days) = FactHours.Of(Locale.En, hours, h => h.At, h => h.Value, first.AddHours(1.5), 96);
        Assert.Equal(["Thu", "Fri", "Sat", "Sun"], days.Select(d => d.Label));
        Assert.All(days, d => Assert.Null(d.Hour));
        Assert.Empty(FactHours.Of(Locale.En, hours, h => h.At, h => h.Value, first.AddHours(-1), 24).Values);
    }

    [Fact]
    public void S21967_a_scale_widens_by_its_step_never_to_a_value()
        => Assert.Equal((-10, 30), FactCourse.Scale([-3, 24, double.NaN], 0, 20, 10));
}
