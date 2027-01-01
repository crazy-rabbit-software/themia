using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Themia.Core.Model;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests.Readings;

/// <summary>
/// [S-22600]..[S-22606] The owner's rules for the system meters: at one size every kind has the same type steps at the same places, the bars reach
/// every edge behind the text, the gauge keeps the same rules, the title bar is Mail's and Contacts'.
/// </summary>
public sealed class MeterLayoutTests
{
    private static MeterPlot Plot(double? top = 1, params double[] values)
    {
        var track = new MeterSpanTrack(MeterTiming.Automatic, 1);
        double[] all = values.Length > 0 ? values : [.. Enumerable.Range(0, 3600).Select(i => 0.3 + (0.2 * Math.Sin(i / 200.0)))];
        track.Take(all, all.Length);
        return new MeterPlot(track.Read(), top);
    }

    private static MeterWord Percent(string value) => new(value, "%", Held: "888");

    private static MeterWord Rate(string value, string unit = " MB/s") => new(value, unit, unit[..2], value, "888", " MB/s");

    private static readonly MeterFacts Load = new("CPU", Percent("31"))
    {
        Contexts = [new("52 °C", "88 °C")],
        Plot = Plot(),
        Share = 0.31,
    };

    private static readonly MeterFacts Memory = Load with { Title = "Memory", ShortTitles = ["RAM"], Figure = Percent("52"), ShareName = "used", Contexts = ["15 GB free"] };

    private static readonly MeterFacts Download = Load with { Title = "Download", ShortTitles = ["Down"], Figure = Rate("3.4"), Share = null, Plot = Plot(null), Contexts = ["4.1 GB in the last hour", "4.1 GB in 1h"] };

    private static readonly MeterFacts Drive = new("photographs and recordings (P:)", Percent("55"))
    {
        ShortTitles = ["P:"],
        ShareName = "used",
        Share = 0.55,
        Level = true,
        Contexts = ["419 GB free"],
    };

    private static readonly MeterFacts Battery = Load with { Title = "Battery", Figure = Percent("78"), Share = 0.78, Contexts = ["3h 41m left"], Plot = Plot() };

    private static readonly MeterFacts Ping = Load with { Title = "Ping (1.1.1.1)", ShortTitles = ["Ping"], Figure = new("12", " ms", Held: "888"), Share = null, Plot = Plot(null), Contexts = ["Quick"] };

    private static MeterDirection Way(string name, string mark, double now) => new(name, mark, now, Rate("3.4"))
    {
        Hover = $"{name}, peak 8.9 MB/s in the last hour",
        Plot = Plot(null),
    };

    private static readonly MeterFacts Network = new("Network", new MeterWord("--")) { Directions = [Way("Down", "↓", 0.5), Way("Up", "↑", 0.1)] };

    private static readonly MeterFacts None = new("GPU", new MeterWord("--")) { Contexts = ["No graphics adapter to read", "No adapter"], Bare = true };

    private static readonly MeterFacts[] Singles = [Load, Memory, Download, Drive, Battery, Ping];

    private static readonly MeterFacts[] All = [.. Singles, Network, None];

    private static MeterText? Figure(MeterFace face, MeterFacts facts)
        => face.Parts.OfType<MeterText>().FirstOrDefault(t => t.Runs.Any(r => r.Text == facts.Figure.Value));

    [Fact]
    public void S20958_every_card_holds_together_at_every_size()
    {
        foreach (var facts in All)
        {
            foreach (var (width, height, hidden, gauge) in MeterWalk.Boxes(facts.Title))
            {
                // A graph alone says nothing: no title bar has room there, or the user hid it (S22608).
                Check.True(MeterWalk.Told(facts, width, height, hidden, gauge).Count > 0 || ((hidden || width < 100) && !facts.Bare), $"{facts.Title} {width}x{height}");
            }
        }
    }

    /// <summary>WR-176: "for the same size the texts in all the widgets should be the same size as well", "the spacing should be the same".</summary>
    [Fact]
    public void S22602_at_one_size_every_kind_has_the_same_steps_at_the_same_places()
    {
        foreach (var (width, height, hidden, gauge) in MeterWalk.Boxes())
        {
            var where = $"{width}x{height}{(gauge ? " gauge" : string.Empty)}{(hidden ? " no bar" : string.Empty)}";
            if (hidden || width < 100 || MeterWalk.Room(width, height, hidden, gauge).Bar > 0)
            {
                // [S-22608] The bar says them, on its one step, or nothing does.
                continue;
            }

            var figures = Singles.Select(f => Figure(MeterWalk.Fit(f, width, height, hidden, gauge), f)).ToList();
            Check.True(figures.All(f => f is not null), $"{where}: no figure");
            Check.True(figures.Select(f => (f!.Runs[0].Step, f.Box.Y, f.Box.Height)).Distinct().Count() == 1, $"{where}: {string.Join(", ", figures.Select(f => $"{f!.Runs[0].Step} at {f.Box.Y}"))}");

            // The name, where the body says it.
            var names = Singles.Select(f => MeterWalk.Fit(f, width, height, hidden, gauge).Parts.OfType<MeterText>()
                .FirstOrDefault(t => f.Title == t.Runs[0].Text || f.ShortTitles.Contains(t.Runs[0].Text) || t.Runs[0].Text.EndsWith("(P:)", StringComparison.Ordinal))).OfType<MeterText>().ToList();
            Check.True(names.Select(n => (n.Runs[0].Step, n.Box.Y)).Distinct().Count() <= 1, $"{where}: names {string.Join(", ", names.Select(n => $"{n.Runs[0].Step} at {n.Box.Y}"))}");
        }
    }

    [Fact]
    public void S22602_a_low_card_without_a_graph_says_two_directions_on_the_line_of_one_figure()
    {
        var one = Figure(MeterWalk.Fit(Load, 300, 50), Load)!;
        var two = MeterWalk.Fit(Network, 300, 50).Parts.OfType<MeterText>().Where(t => t.Runs.Any(r => r.Text == "3.4")).ToList();
        Assert.Equal(2, two.Count);
        Assert.All(two, t => Assert.Equal((one.Runs[0].Step, one.Box.Y), (t.Runs.First(r => r.Text == "3.4").Step, t.Box.Y)));
    }

    /// <summary>WR-187: the values are the title bar's, so it stands wherever name and figure have room beside each other, and everywhere a list has one.</summary>
    [Fact]
    public void S22601_the_title_bar_stands_wherever_a_lists_does_and_on_every_card_with_room_for_it()
    {
        foreach (var (width, height, _, _) in MeterWalk.Boxes().Where(b => b is { Hidden: false, Gauge: false }))
        {
            var stands = double.IsFinite(MeterLayout.Body(width, height).Width);
            Check.True(stands || !HeadForms.IsList(width, height), $"{width}x{height}");
            Assert.Equal(width >= 100 && height >= 60, stands);
        }
    }

    [Fact]
    public void S22601_a_card_too_low_for_a_title_bar_says_its_name_and_figure_in_a_line()
    {
        foreach (var (width, height, _, gauge) in MeterWalk.Boxes().Where(b => b is { Hidden: false, Width: >= 180, Height: < 60 }))
        {
            var face = MeterWalk.Fit(Load, width, height, gauge: gauge);
            Assert.Equal(MeterStep.BodyStrong, face.Parts.OfType<MeterText>().Single(t => t.Runs[0].Text == "CPU").Runs[0].Step);
            Assert.NotNull(Figure(face, Load));
        }
    }

    [Fact]
    public void S20956_the_form_never_follows_the_value()
    {
        static string Blank(string text) => text.Any(char.IsDigit) ? "#" : text;
        MeterWalk.OneForm(Blank, Load, Load with { Figure = Percent("0") }, Load with { Figure = Percent("100") });
        MeterWalk.OneForm(Blank, Download, Download with { Figure = Rate("888") });
    }

    [Fact]
    public void S20959_every_card_keeps_its_figure()
    {
        foreach (var facts in Singles)
        {
            MeterWalk.Keeps(facts, ("the figure", [facts.Figure.Value]));
        }
    }

    [Fact]
    public void S22607_no_card_says_more_than_its_name_its_figure_and_one_line()
    {
        foreach (var facts in All.Append(new MeterFacts("Cores", new MeterWord("12"))))
        {
            foreach (var (width, height, hidden, gauge) in MeterWalk.Boxes(facts.Title))
            {
                // Two directions stand in two pieces each, a mark and a figure.
                var most = facts.Directions.Count > 1 ? 5 : 3;
                Check.True(MeterWalk.Fit(facts, width, height, hidden, gauge).Parts.OfType<MeterText>().Count() <= most, $"{facts.Title} {width}x{height}");
            }
        }
    }

    [Fact]
    public void S22608_the_title_bar_says_the_figure_and_of_two_directions_both()
    {
        static string[] Said(MeterFacts facts) => [.. MeterLayout.Overview(facts).Words.Select(w => string.Concat(w.Select(r => r.Text)))];
        Assert.Equal(["31%"], Said(Load));
        Assert.Equal(["52%"], Said(Memory));
        Assert.Equal(["\u2193 3.4 MB/s, \u2191 3.4 MB/s", "\u2193 3.4 M, \u2191 3.4 M", "\u2193 3.4 MB/s", "\u2193 3.4 M", "3.4 M"], Said(Network));
        Assert.All(MeterLayout.Overview(Network).Words.Concat(MeterLayout.Overview(Load).Words), w => Assert.Contains(w, r => r.Step == MeterStep.BodyStrong));
    }

    [Fact]
    public void S22608_under_the_title_bar_the_graph_has_the_whole_body()
    {
        Assert.All(MeterWalk.Boxes().Where(b => !b.Hidden && MeterWalk.Room(b.Width, b.Height).Bar > 0), b
            => Assert.Equal(MeterLayout.Edge(MeterWalk.Room(b.Width, b.Height)).End, MeterSize.Of(MeterWalk.Room(b.Width, b.Height), true).Graph));
    }

    // ---- the regions and the processors -----------------------------------------------------------------

    private static readonly MeterFacts Regioned = Load with { Regions = MeterPressures.Sections(PressureScale.Usage) };

    [Theory]
    [InlineData(0.1, 1)]
    [InlineData(0.69, 1)]
    [InlineData(0.8, 2)]
    [InlineData(0.95, 3)]
    [InlineData(1.4, 3)]
    public void S24694_a_bars_parts_lie_end_to_end_up_to_its_value_and_one_under_every_region_is_plain(double share, int count)
    {
        var parts = MeterBars.Parts(Regioned, share, MeterTone.Second);

        Assert.Equal(count, parts.Count);
        Assert.Equal((0, Math.Min(share, 1), MeterTone.Second), (parts[0].From, parts[^1].To, parts[0].Tone));
        Assert.All(parts.Zip(parts.Skip(1)), pair => Assert.Equal(pair.First.To, pair.Second.From));
        Assert.Equal([(0, Math.Min(share, 1), MeterTone.Second)], MeterBars.Parts(Load, share, MeterTone.Second));
    }

    /// <summary>WR-186: "the area should get the color when the value is over it, but only the part that is over it / in this defined region".</summary>
    [Fact]
    public void S22609_only_the_part_of_a_bar_in_a_region_has_its_colour()
    {
        static (MeterTone Tone, double From, double To)[] Bar(double value) => [.. Read(Regioned with { Plot = Plot(1, [.. Enumerable.Repeat(value, 3600)]) }, 300, 100).GroupBy(b => b.X).Last()
            .OrderByDescending(b => b.Top).Select(b => (b.Tone, 100 - b.Bottom, 100 - b.Top))];
        Assert.Equal([(MeterTone.First, 0, 50)], Bar(0.5));
        Assert.Equal([(MeterTone.First, 0, 70), (MeterTone.Caution, 70, 80)], Bar(0.8));
        Assert.Equal([(MeterTone.First, 0, 70), (MeterTone.Caution, 70, 90), (MeterTone.Critical, 90, 95)], Bar(0.95));
        Assert.Equal((MeterTone.First, 0, 2), Assert.Single(Bar(0)));
    }

    [Fact]
    public void S24831_a_charge_is_red_to_a_fifth_amber_to_a_half_and_never_of_two_colours()
    {
        MeterFacts At(double share) => Battery with { Share = share, Regions = MeterPressures.Sections(PressureScale.Charge), Plot = Plot(1, [.. Enumerable.Repeat(share, 3600)]) };
        foreach (var (share, tone, role) in new[]
        {
            (0.15, MeterTone.Critical, ColourRole.Critical), (0.20, MeterTone.Critical, ColourRole.Critical), (0.21, MeterTone.Caution, ColourRole.Caution),
            (0.50, MeterTone.Caution, ColourRole.Caution), (0.51, MeterTone.First, ColourRole.Accent), (1.0, MeterTone.First, ColourRole.Accent),
        })
        {
            Assert.Equal(tone, Assert.Single(Read(At(share), 300, 100).Select(b => b.Tone).Distinct()));
            Assert.All(MeterTraces.Of(At(share), ChartType.Area, 300, 100, smooth: false) is var trace ? [.. trace.Lines, .. trace.Washes] : Array.Empty<MeterShape>(), s => Assert.Equal(role, s.Role));
            Assert.Equal(role, MeterWalk.Fit(At(share), 300, 130, gauge: true).Parts.OfType<MeterArch>().Single().Role);
        }
    }

    [Fact]
    public void S22609_a_nearly_full_drives_last_bars_have_the_regions_colours()
    {
        var bars = MeterBars.Of(Drive with { Share = 0.95, Regions = Regioned.Regions }, 800, 100).Select(b => b.Tone).ToList();
        Assert.Equal((70, 20, 5), (bars.Count(t => t == MeterTone.First), bars.Count(t => t == MeterTone.Caution), bars.Count(t => t == MeterTone.Critical)));
    }

    /// <summary>WR-185: "for the cpu there should be the option to show the individual processors".</summary>
    [Theory]
    [InlineData(4)]
    [InlineData(24)]
    [InlineData(128)]
    public void S22610_every_processor_has_a_bar_of_its_own(int count)
    {
        var facts = Regioned with { Cores = [.. Enumerable.Range(0, count).Select(i => i == 2 ? 1.0 : 0.4)] };
        for (var width = 200.0; width <= 800; width += 37)
        {
            // A bar's parts stand on each other: each begins at a foot nothing is under.
            var bars = MeterBars.Of(facts, width, 100);
            var feet = bars.Where(b => !bars.Any(o => o.X == b.X && o.Top == b.Bottom)).OrderBy(b => b.Bottom).ThenBy(b => b.X).ToList();
            var tall = 100.0 / feet.Select(b => b.Bottom).Distinct().Count();
            var slots = feet.Select(foot => bars.Where(b => b.X == foot.X && b.Bottom <= foot.Bottom && b.Bottom > foot.Bottom - tall).ToList()).ToList();
            Assert.Equal(count, slots.Count);
            Assert.Contains(slots[2], b => b.Tone == MeterTone.Critical);
        }
    }

    /// <summary>
    /// WR-187, 2026-12-25: "in some of the sizes it still shows the text in the center of the gauge or on top of the bar / bar chart. this should not
    /// be.": at no size, in no style and under no title bar does a body hold both a graph and a text.
    /// </summary>
    [Fact]
    public void S22608_no_body_has_a_text_and_a_graph_at_any_size_in_any_style()
    {
        foreach (var facts in All)
        {
            foreach (var (width, height, hidden, gauge) in MeterWalk.Boxes(facts.Title))
            {
                foreach (var level in gauge ? new[] { false } : [false, true])
                {
                    var room = MeterWalk.Room(width, height, hidden, gauge);
                    var parts = MeterWalk.Fit(facts, width, height, hidden, gauge, level).Parts;
                    var chart = !gauge && !level && !facts.Bare && MeterSize.Of(room, MeterSize.Alone(facts, room), true).Graph is not null;
                    var graph = chart || parts.Any(p => p is MeterArch);
                    Check.True(graph != parts.Any(p => p is MeterText), $"{facts.Title} {width}x{height}{(gauge ? " gauge" : level ? " bar" : string.Empty)}{(hidden ? " hidden" : string.Empty)}");
                }
            }
        }
    }

    [Fact]
    public void S20968_an_old_reading_says_since_when_where_no_title_bar_does()
    {
        var old = Load with { Stale = "From 8:12 AM", StaleShort = "8:12 AM" };
        Assert.Contains(MeterWalk.Fit(old with { Plot = null, Share = null }, 344, 80, hidden: true).Parts, p => MeterWalk.Said(p) == "From 8:12 AM");
        Assert.DoesNotContain(MeterWalk.Fit(old, 300, 130).Parts, p => MeterWalk.Said(p) == "From 8:12 AM");
        Assert.Equal(ColourRole.TextTertiary, Figure(MeterWalk.Fit(old, 344, 50), old)!.Runs[0].Role);
    }

    [Fact]
    public void S20960_rolled_up_the_name_leaves_the_figure_its_room()
    {
        string[] names = ["Disk read (C:)", "Read (C:)", "Read"];
        var read = new MeterFacts(names[0], Rate("13"));
        var figure = 10 + MeterWalk.Ruler("888", MeterStep.BodyStrong) + MeterWalk.Ruler(" MB/s", MeterStep.Caption);
        foreach (var name in names)
        {
            var room = MeterWalk.Ruler(name, MeterStep.BodyStrong) + figure;
            Assert.All(new[] { "0", "13", "888" }, value => Assert.Equal(name, MeterLayout.RolledTitle(names, read with { Figure = Rate(value) }, room, 10, MeterWalk.Ruler)));
        }

        // Over its graph the figure stands at any width: the shortest name beside it, never a long one cut.
        Assert.Equal("Read", MeterLayout.RolledTitle(names, read, 60, 10, MeterWalk.Ruler, stays: true));
    }

    private static List<MeterBar> Read(MeterFacts facts, double width, double height) => [.. MeterBars.Of(facts, width, height)];

    // ---- the bars ---------------------------------------------------------------------------------------

    /// <summary>WR-178: the bars go from one side of their field to the other, whose margins are the gauge's and the bar's.</summary>
    [Fact]
    public void S22604_the_bars_go_from_side_to_side_and_stand_on_the_foot()
    {
        foreach (var facts in Singles.Append(Network))
        {
            for (var width = 20.0; width <= 800; width += 7)
            {
                var bars = MeterBars.Of(facts, width, 130);
                Assert.Equal(0, bars.Min(b => b.X));
                Check.True(ReferenceEquals(facts, Drive) || width == bars.Max(b => b.X + b.Width), $"{facts.Title} {width}");
                Assert.All(bars.GroupBy(b => b.X), slot => Assert.Equal(130, slot.Max(b => b.Bottom)));
                Assert.All(bars, b => Assert.True(b.Top >= 0 && b.Top < b.Bottom && b.Width > 0));
            }
        }
    }

    [Fact]
    public void S22604_every_bar_is_as_wide_as_the_next_and_none_is_cut()
    {
        for (var width = 40.0; width <= 800; width += 7)
        {
            var bars = Read(Load, width, 130).OrderBy(b => b.X).ToList();
            Assert.True(bars.Max(b => b.Width) - bars.Min(b => b.Width) <= 1);
            Assert.All(bars.Zip(bars.Skip(1)), p => Assert.Equal(MeterBars.Gap, p.Second.X - (p.First.X + p.First.Width)));
        }
    }

    [Fact]
    public void S22604_a_share_stands_against_the_whole_and_now_is_the_reading()
    {
        var bars = Read(Load with { Plot = Plot(1, [.. Enumerable.Repeat(0.5, 3599), 0.9]) }, 300, 100);
        Assert.Equal(50, 100 - bars[0].Top);
        Assert.Equal(90, 100 - bars.MaxBy(b => b.X).Top);
    }

    [Fact]
    public void S22604_a_gap_has_no_bar_and_a_reading_of_nothing_has_one()
    {
        // 37 bars in 300: 12 readings of nothing, 13 the PC slept through, 12 again.
        var bars = Read(Load with { Plot = Plot(1, [.. Enumerable.Repeat(0.0, 12), .. Enumerable.Repeat(double.NaN, 13), .. Enumerable.Repeat(0.4, 12)]) }, 300, 100);
        Assert.Equal(MeterBars.Least, bars[0].Bottom - bars[0].Top);
        Assert.Equal(24, bars.Count);
        Assert.DoesNotContain(bars, b => b.X > 100 && b.X < 200);
    }

    /// <summary>WR-178: "one bar should represent one update. right now the newest bar is updated multiple times".</summary>
    [Fact]
    public void S22604_an_update_is_a_bar_of_its_own_and_no_bar_changes_after()
    {
        const int Slots = 37;
        double[] all = [.. Enumerable.Range(0, 200).Select(i => 0.1 + (0.8 * (i * 37 % 101) / 101.0))];
        var track = new MeterSpanTrack(MeterTiming.Automatic, 1);
        double[]? before = null;
        for (var i = 0; i < all.Length; i++)
        {
            track.Take([all[i]], i + 1);
            double[] tall = [.. Read(Load with { Plot = new MeterPlot(track.Read(), 1) }, 300, 100).GroupBy(b => b.X).OrderBy(g => g.Key).Select(g => 100 - g.Min(b => b.Top))];
            Assert.Equal(Math.Min(i + 1, Slots), tall.Length);
            Assert.Equal(Math.Round(all[i] * 100), tall[^1]);
            if (before is not null)
            {
                Assert.Equal(before.TakeLast(tall.Length - 1), tall.SkipLast(1));
            }

            before = tall;
        }
    }

    [Fact]
    public void S22604_a_slow_value_has_a_bar_a_minute_that_stays()
    {
        double[] charge = [.. Enumerable.Range(0, 3600).Select(i => 1 - (i / 7200.0))];
        var track = new MeterSpanTrack(MeterTiming.Automatic, 1, barSeconds: 60);
        track.Take(charge, charge.Length);
        var bars = track.Read().Readings;
        Assert.Equal(60, bars.Count);
        track.Take([.. Enumerable.Repeat(0.5, 59)], charge.Length + 59);
        Assert.Equal(61, track.Read().Readings.Count);
        Assert.Equal(bars, track.Read().Readings.Take(60));
        Assert.True(track.Wanted >= 3600);
    }

    [Fact]
    public void S21387_a_reading_nothing_answered_is_a_mark_at_the_foot()
    {
        var plot = Plot(null, 12, double.NaN, double.NaN, 12) with { Missed = [false, true, false, false] };
        var bars = Read(Ping with { Plot = plot }, 300, 100);
        Assert.Equal([MeterTone.First, MeterTone.Missed, MeterTone.First], bars.OrderBy(b => b.X).Select(b => b.Tone));
        Assert.Equal(MeterBars.Least, bars.Single(b => b.Tone == MeterTone.Missed) is var lost ? lost.Bottom - lost.Top : 0);
    }

    // ---- the title bar's values ----------------------------------------------------------------------------

    private static string Words(IReadOnlyList<MeterRun> words) => string.Concat(words.Select(r => r.Text));

    private static MeterRow Row(string name, params MeterWording[] figures) => new([name, name[..2]], figures);

    [Fact]
    public void S24904_S24906_the_title_bar_says_values_alone_with_a_comma_between_two_and_none_at_an_end()
    {
        var facts = Load with { Answers = [Row("Speed", "3.4 GHz"), null, Row("Threads", "4,120")] };
        Assert.Equal(["3.4 GHz, 31%, 4,120", "3.4 GHz, 31%", "3.4 GHz"], MeterLayout.Overview(facts).Words.Select(Words));

        // What the user switched off, or a wording without room for it, leaves no comma behind.
        Assert.Equal([string.Empty], MeterLayout.Overview(facts with { Answers = [] }).Words.Select(Words));
        Assert.All(MeterLayout.Overview(Network).Words.Concat(MeterLayout.Overview(facts).Words), w => Assert.Null(MeterLayout.Values(w)[^1].Comma));
    }

    [Fact]
    public void S24904_an_arrow_is_part_of_its_value_and_a_letter_is_not()
    {
        var disk = Network with { Directions = [Way("Read", "R", 0.5), Way("Write", "W", 0.1)] };
        Assert.Equal("3.4 MB/s, 3.4 MB/s", Words(MeterLayout.Overview(disk).Words[0]));
        var chosen = Network with { Answers = [Row("Upload", "0.2 MB/s") with { Arrow = "↑" }, Row("Address", "10.0.0.2")] };
        Assert.Equal("↑ 0.2 MB/s, 10.0.0.2", Words(MeterLayout.Overview(chosen).Words[0]));

        // A direction the user picked is cut short as one nobody touched: a narrow bar says it still.
        var own = Network with { Answers = [Row("Upload", "0.2 MB/s") with { Arrow = "↑", Own = Rate("0.2") }] };
        Assert.Equal(["↑ 0.2 MB/s", "↑ 0.2 M", "0.2 M"], MeterLayout.Overview(own).Words.Select(Words));
    }

    [Fact]
    public void S24905_each_value_says_what_it_means_in_every_wording()
    {
        var facts = Load with { Own = [Row("Utilization", "31%")], Answers = [null, Row("Speed", "3.4 GHz")] };
        Assert.Equal([["Utilization: 31%", "Speed: 3.4 GHz"], ["Utilization: 31%"]], MeterLayout.Overview(facts).Words.Select(w => MeterLayout.Values(w).Select(v => v.Spoken)));
        Assert.All(MeterLayout.Overview(Network).Words, w => Assert.Equal(new[] { "Down", "Up" }.Take(MeterLayout.Values(w).Count), MeterLayout.Values(w).Select(v => v.Tip)));
        Assert.Equal("Down: 3.4 MB/s", MeterLayout.Values(MeterLayout.Overview(Network).Words[0])[0].Spoken);
    }

    /// <summary>[S-24907] The wordings and their number are the same at any value: the one chosen at the widest is there to draw.</summary>
    [Fact]
    public void S24907_the_widest_has_every_wording_the_values_have()
    {
        var chosen = Load with { Answers = [null, Row("Speed", "3.4 GHz", "3.4"), Row("Threads", "--")] };
        foreach (var facts in new[] { Load, Memory, Network, chosen, Network with { Answers = [Row("Upload", "--")] } })
        {
            var (now, held) = (MeterLayout.Overview(facts), MeterLayout.Overview(MeterLayout.Widest(facts)));
            Assert.Equal((now.Words.Count, now.Brief), (held.Words.Count, held.Brief));
            Assert.All(now.Words.Zip(held.Words), w => Assert.True(MeterLayout.Wide(w.First, MeterWalk.Ruler) <= MeterLayout.Wide(w.Second, MeterWalk.Ruler)));
        }
    }

    [Fact]
    public void S22604_two_directions_share_a_bar_and_never_leave_the_card()
    {
        var bars = Read(Network, 300, 100);
        foreach (var slot in bars.GroupBy(b => b.X))
        {
            var (first, second) = (slot.Single(b => b.Tone == MeterTone.First), slot.Single(b => b.Tone == MeterTone.Second));
            Assert.Equal(first.Top, second.Bottom);
        }
    }

    [Fact]
    public void S22605_a_drives_bars_are_filled_up_to_its_used_share()
    {
        var bars = MeterBars.Of(Drive, 304, 130);
        // WR-178: "the bars should not have the filled background".
        Assert.Equal(21, bars.Count);
        Assert.Equal(37, MeterBars.Of(Drive with { Share = 0.999 }, 304, 130).Count);
        Assert.Contains(MeterBars.Of(Drive with { Share = 0.001 }, 304, 130), b => b.Tone == MeterTone.First);
        Assert.Empty(MeterBars.Of(None, 304, 130));
    }

    // ---- the gauge --------------------------------------------------------------------------------------

    [Fact]
    public void S22606_a_share_fills_its_ring_and_a_rate_against_its_own_peak()
    {
        static MeterArch[] Rings(MeterFacts facts) => [.. MeterWalk.Fit(facts, 300, 130, gauge: true).Parts.OfType<MeterArch>()];
        Assert.Equal(0.31, Assert.Single(Rings(Load)).Share);
        Assert.Equal(0.55, Assert.Single(Rings(Drive)).Share);
        Assert.Equal(0.5, Assert.Single(Rings(Download with { Plot = Plot(null, [.. Enumerable.Repeat(8.0, 1800), .. Enumerable.Repeat(4.0, 1800)]) })).Share);
        Assert.Empty(Rings(None));

        // WR-184: "the network bars should also be combined, not shown underneath each other. same for the network gauge": one band, one after the other.
        var both = Assert.Single(Rings(Network));
        var stretches = MeterArches.Value(both, 2);
        Assert.Equal([ColourRole.Accent, ColourRole.AccentSecond], stretches.Select(v => v.Role));
        Assert.Equal((0, stretches[0].To), (stretches[0].From, stretches[1].From));
        Assert.True(stretches[1].To <= 1);
        Assert.Equal(Network.Directions[0].Now / Network.Directions[1].Now, both.Share / both.Then, 6);
    }

    [Fact]
    public void S22606_every_ring_of_a_size_is_one_ring()
    {
        foreach (var (width, height, hidden, _) in MeterWalk.Boxes().Where(b => b.Gauge))
        {
            var rings = Singles.Select(f => MeterWalk.Fit(f, width, height, hidden, true).Parts.OfType<MeterArch>().SingleOrDefault()).Select(a => (a?.Box, a?.Stroke)).Distinct().ToList();
            Check.True(rings.Count == 1, $"{width}x{height}: {string.Join(", ", rings)}");
        }
    }

    [Fact]
    public void S22606_a_body_too_low_for_the_band_has_the_bar()
    {
        Assert.False(MeterWalk.Fit(Load, 300, 70, gauge: true).Parts.OfType<MeterArch>().Single().Straight);
        Assert.True(MeterWalk.Fit(Load, 300, 60, gauge: true).Parts.OfType<MeterArch>().Single().Straight);
    }

    /// <summary>
    /// WR-187: "change the design so that it uses up the whole space in all the aspect ratios", "it should still be fat like the current gauge and
    /// should still have proper spacing on the sides", "remove the shown metrics from the center of the gauge again": under a title bar it is empty.
    /// </summary>
    [Theory]
    [InlineData(100, 100)]
    [InlineData(100, 400)]
    [InlineData(300, 130)]
    [InlineData(800, 160)]
    [InlineData(500, 500)]
    public void S22606_the_gauge_fills_a_card_of_any_shape(double width, double height)
    {
        foreach (var facts in Singles.Append(Network))
        {
            var face = MeterWalk.Fit(facts, width, height, gauge: true);
            var band = face.Parts.OfType<MeterArch>().First();
            var tall = height - MeterWalk.Room(width, height).Bar;
            Assert.Equal((FamilySpace.Inset, FamilySpace.Inset, width - (2 * FamilySpace.Inset), tall - (2 * FamilySpace.Inset)), (band.Box.X, band.Box.Y, band.Box.Width, band.Box.Height));
            Check.True(band.Stroke >= 6, $"{width}x{height}: {band.Stroke}");
            Assert.Single(face.Parts);
        }
    }

    /// <summary>"the gauge does not have the correct padding in all sizes" (2026-12-25): one margin all round, whatever the size, in every style alike.</summary>
    [Theory]
    [InlineData(60, 60, 8, 8)]
    [InlineData(60, 300, 8, 8)]
    [InlineData(100, 100, 12, 12)]
    [InlineData(300, 90, 12, 12)]
    [InlineData(300, 60, 12, 8)]
    [InlineData(800, 800, 12, 12)]
    public void S22602_a_graph_keeps_one_margin_all_round(double width, double height, double side, double end)
    {
        var tall = height - MeterWalk.Room(width, height).Bar;
        foreach (var gauge in new[] { true, false })
        {
            var box = MeterWalk.Fit(Load, width, height, gauge: gauge, level: !gauge).Parts.OfType<MeterArch>().Single().Box;
            Assert.Equal((side, end, side, end), (box.X, box.Y, width - box.X - box.Width, tall - box.Y - box.Height));
        }
    }

    [Fact]
    public void S22606_the_band_goes_up_over_and_down_with_round_corners()
    {
        var arch = new MeterArch(new(0, 0, 200, 100), 0.5, ColourRole.Accent, 10, 20, []);
        var band = BarPieceTests.Points(MeterArches.Outline(arch, new(0, 1, null, true, true)));
        Assert.Equal((0.0, 200.0, 0.0, 100.0), (band.Min(p => p.X), band.Max(p => p.X), band.Min(p => p.Y), band.Max(p => p.Y)));

        // Its middle is half way along the top; its two legs, the top and two quarters round.
        var half = BarPieceTests.Points(MeterArches.Outline(arch, new(0, 0.5, null, true, false)));
        Assert.Equal([(100.0, 0.0), (100.0, 10.0)], half.Where(p => p.X > 99.9).Order());
        Assert.Equal((2 * 70) + 150 + (20 * Math.PI), MeterArches.Length(arch), 6);
    }

    /// <summary>WR-188: "a bar style should also be implemented for the system widgets, with sections as well".</summary>
    [Fact]
    public void S22612_the_bar_lies_from_side_to_side_in_its_sections()
    {
        foreach (var facts in All)
        {
            foreach (var (width, height, hidden, _) in MeterWalk.Boxes(facts.Title).Where(b => !b.Gauge))
            {
                var parts = MeterWalk.Fit(facts, width, height, hidden, level: true).Parts;
                var bars = parts.OfType<MeterArch>().ToList();
                if (facts.Bare || bars.Count == 0)
                {
                    continue;
                }

                Assert.Single(bars);
                var (side, _) = MeterLayout.Edge(MeterWalk.Room(width, height, hidden));
                Assert.All(bars, b => Assert.Equal((side, width - (2 * side)), (b.Box.X, b.Box.Width)));
                Assert.Single(parts);
            }
        }

        var bar = MeterWalk.Fit(Regioned with { Share = 0.95 }, 300, 130, level: true).Parts.OfType<MeterArch>().Single();

        // [S-22609] The empty track is divided and plain (owner: "they should not be color filled at least. i think the division should stay"); a scale's is its colours.
        Assert.Equal([null, null, null], MeterArches.Track(bar, 2).Select(t => t.Role));
        Assert.Equal([null, ColourRole.Caution, ColourRole.Critical], MeterArches.Track(bar with { Scale = true }, 2).Select(t => t.Role is ColourRole.Caution or ColourRole.Critical ? t.Role : null));
        Assert.Equal(3, MeterArches.Value(bar, 2).Count);
    }

    /// <summary>WR-127: a transparent card has no padding at its sides: the bar and the gauge start under its title, as the bars do.</summary>
    [Theory]
    [InlineData(MeterStyle.Bar)]
    [InlineData(MeterStyle.Gauge)]
    public void S20055_a_transparent_cards_bar_and_gauge_reach_its_sides(MeterStyle style)
    {
        foreach (var (edgeless, side) in new[] { (false, 12.0), (true, 0.0) })
        {
            var room = MeterWalk.Room(300, 130, facts: Regioned) with { Edgeless = edgeless, Style = style };
            var arch = MeterLayout.Fit(Regioned, room, MeterWalk.Ruler).Parts.OfType<MeterArch>().Single();
            Assert.Equal((side, 300 - (2 * side)), (arch.Box.X, arch.Box.Width));
        }
    }

    private static MeterArch Scale(double share, bool straight) => (straight
        ? new MeterArch(new(12, 12, 276, 106), 0, null, 106, 12, []) { Straight = true }
        : MeterLayout.Band(new(12, 12, 276, 106))) with { Share = share, Held = 1, Regions = [new(0, 0.5, ColourRole.LevelGood), new(0.5, 1, ColourRole.LevelBad)] };

    /// <summary>WR-220: "it should not be a filled gauge, just a point that moves on it. the segments there should always have their color and be highlighted when the point is in the segment".</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void S23390_a_scale_is_never_filled_its_steps_keep_their_colours_and_one_is_lit(bool straight)
    {
        foreach (var share in new[] { -1, 0, 0.01, 0.499, 0.5, 0.7, 1, 2 })
        {
            var arch = Scale(share, straight);
            Assert.Empty(MeterArches.Value(arch, 2));
            var track = MeterArches.Track(arch, 2);
            Assert.Equal([ColourRole.LevelGood, ColourRole.LevelBad], track.Select(s => s.Role!.Value).Distinct());
            Assert.All(track, s => Assert.Equal(s.Role == ColourRole.LevelBad, s.Lit));

            // The point stays on the scale: past it by no more than what it stands over it anywhere.
            var point = MeterArches.Point(arch)!.Value;
            Check.True(point.X >= -3 && point.Y >= -3 && point.X + point.Width <= 279 && point.Y + point.Height <= 109, $"{share}: {point}");
        }

        Assert.Null(MeterArches.Point(Scale(0.7, straight) with { Held = null }));
    }

    /// <summary>WR-220: the point is the air quality's alone (owner, 2026-12-25: "Only air quality"); UV and pollen are filled.</summary>
    [Fact]
    public void S23390_a_scale_without_a_point_is_filled_up_to_its_place()
    {
        var level = FactMeter.Level(new Themia.Sdk.Facts.FactSteps(0.7, [new(0, 0.5, ColourRole.LevelGood), new(0.5, 1, ColourRole.LevelBad)]));
        Assert.Null(level.Held);
        var arch = MeterWalk.Fit(Regioned with { Picture = level }, 300, 130).Parts.OfType<MeterArch>().Single();
        Assert.Null(MeterArches.Point(arch));
        Assert.Equal(0.7, MeterArches.Value(arch, 2)[^1].To, 6);
        Assert.Equal([ColourRole.LevelGood, ColourRole.LevelBad], MeterArches.Track(arch, 2).Select(s => s.Role!.Value));
    }

    [Fact]
    public void S23390_nothing_lies_under_the_bars_mark_and_it_stands_on_whole_dips()
    {
        for (var share = 0.0; share <= 1; share += 0.01)
        {
            var arch = Scale(share, straight: true);
            var point = MeterArches.Point(arch)!.Value;
            Assert.Equal(Math.Round(point.X), point.X, 6);
            Assert.All(MeterArches.Track(arch, 2), s => Check.True((s.To * 276) <= point.X - 2.9 || (s.From * 276) >= point.X + point.Width + 2.9, $"{share}: {s}"));
        }
    }

    /// <summary>WR-187: "when the header is hidden it should only show the graph, not additional information".</summary>
    [Fact]
    public void S22608_with_its_title_bar_hidden_a_card_is_its_graph_alone()
    {
        foreach (var facts in All)
        {
            foreach (var (width, height, _, gauge) in MeterWalk.Boxes(facts.Title).Where(b => b.Hidden))
            {
                foreach (var level in new[] { false, true })
                {
                    var parts = MeterWalk.Fit(facts, width, height, hidden: true, gauge, level).Parts;
                    Assert.Equal(facts.Bare, parts.Any(p => p is MeterText));
                    Check.True(facts.Bare || (gauge || level ? parts.Count == 1 : MeterSize.Of(MeterWalk.Room(width, height, true), true).Graph == MeterLayout.Edge(MeterWalk.Room(width, height, true)).End), $"{facts.Title} {width}x{height}");
                }
            }
        }

        // A fact without a graph still says itself.
        Assert.NotEmpty(MeterWalk.Fit(new MeterFacts("Cores", new MeterWord("12")), 300, 60, hidden: true).Parts);
    }
}
