using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests.Readings;

/// <summary>[S-20958]..[S-20963] The meters' arrangement over every size, for a card of one figure and one of two directions.</summary>
public sealed class MeterLayoutTests
{
    /// <summary>About as wide as Segoe UI writes: narrow letters, wide ones, figures all alike.</summary>
    private static double Ruler(string text, MeterStep step)
    {
        var size = step switch { MeterStep.Caption or MeterStep.CaptionStrong => 12, MeterStep.Body or MeterStep.BodyStrong => 14, MeterStep.Title => 20, _ => 28 };
        return Math.Ceiling(text.Sum(c => " .,:il()/".Contains(c) ? 0.27 : "MWm%".Contains(c) ? 0.85 : 0.54) * size);
    }

    private static readonly MeterPlot Plot = new(Read(), 1);

    private static MeterSpan Read()
    {
        var track = new MeterSpanTrack(3600, 1);
        track.Take([.. Enumerable.Range(0, 3600).Select(i => 0.3 + (0.2 * Math.Sin(i / 200.0)))], 3600);
        return track.Read();
    }

    private static readonly MeterFacts Load = new("CPU", MeterWord.Of("31%"))
    {
        Contexts = ["Average 30%, 52 °C", "Average 30%"],
        RowsContexts = ["Average 30% in the last hour", "Average 30%"],
        Asides = ["Peak 74% in the last hour", "Peak 74% in 1 h", "Peak 74%"],
        Plot = Plot,
        Share = 0.31,
        LegendStart = "Last hour",
        LegendEnds = ["Peak 74% at 10:10", "Peak 74%"],
        Rows = [MeterRow.Of("Temperature", "52 °C"), MeterRow.Of("Speed now", "3.4 GHz"), MeterRow.Of("Running for", "2 d 5 h")],
        Programs = [.. Enumerable.Range(1, 8).Select(i => MeterRow.Program($"Program {i}", $"{i}%", "x"))],
        ProgramsTitles = ["Using it most"],
    };

    private static readonly MeterFacts Memory = Load with
    {
        Title = "Memory",
        ShortTitles = ["RAM"],
        Figure = MeterWord.Of("52%"),
        Lead = [new MeterWord("15", " GB free")],
        ShortLead = [new MeterWord("15", " GB")],
        ShortLeadContexts = ["free, 52% used"],
        SmallContexts = ["15 GB free"],
        FigureAtEnd = true,
        RowsFirst = 1,
    };

    private static readonly MeterFacts Download = Load with
    {
        Title = "Download",
        ShortTitles = ["Down"],
        Figure = new MeterWord("286", " KB/s", " K", "0.3"),
        Share = null,
        Programs = [],
        TwoRowsEarly = true,
    };

    private static readonly MeterFacts Drive = new("System (C:)", MeterWord.Of("55%"))
    {
        ShortTitles = ["C:"],
        Lead = [new MeterWord("419", " GB free")],
        ShortLead = [new MeterWord("419", " GB")],
        ShortLeadContexts = ["free, 55% used"],
        SmallContexts = ["419 GB free"],
        Contexts = ["of 931 GB"],
        Asides = ["512 GB used"],
        FigureAtEnd = true,
        Share = 0.55,
        TrackInCard = true,
        TrackInRow = true,
        Programs = [MeterRow.Thing("Data (D:)", "1.2 TB", "D:", 0.4), MeterRow.Thing("Games (E:)", "80 GB", "E:", 0.9)],
        ProgramsTitles = ["Free on other drives", "Free elsewhere"],
    };

    private static MeterDirection Way(string name, string mark, double now, MeterWord figure) => new(name, mark, now, figure)
    {
        Contexts = [$"{name}, peak 8.9 MB/s in the last hour", $"{name}, peak 8.9 MB/s in 1 h", $"{name}, peak 8.9 MB/s", name],
        Moved = "4.1 GB received",
        Rows = [MeterRow.Of("Average", "1.2 MB/s"), MeterRow.Of(name + "loaded in 1 h", "4.1 GB"), MeterRow.Of("Since Themia started", "6.9 GB")],
        Others = [MeterRow.Thing("Wi-Fi", "3.4 MB/s"), MeterRow.Thing("Ethernet", "0 MB/s")],
        Plot = Plot,
        PeakAt = "Peak at 9:47",
    };

    private static readonly MeterFacts Both = new("Network (Wi-Fi)", new MeterWord("--"))
    {
        ShortTitles = ["Network", "Net"],
        SmallContexts = ["Wi-Fi"],
        Directions = [Way("Down", "↓", 3.4, new("3.4", " MB/s", " M", "3.4")), Way("Up", "↑", 0.3, new("286", " KB/s", " K", "0.3"))],
        LegendStart = "Last hour",
        OthersTitle = "By connection",
    };

    private static readonly MeterFacts None = new("GPU", new MeterWord("--")) { Contexts = ["No graphics adapter to read", "No adapter"], Bare = true };

    public static TheoryData<string> Kinds => ["load", "memory", "download", "drive", "both", "none"];

    private static MeterFacts Of(string kind) => kind switch { "load" => Load, "memory" => Memory, "download" => Download, "drive" => Drive, "both" => Both, _ => None };

    private static MeterRoom Room(double w, double h, bool hidden = false, bool edgeless = false)
        => new(w, h, !hidden && w >= MeterLayout.Body.Width && h - HeadLayout.NaturalBand >= MeterLayout.Body.Height ? HeadLayout.NaturalBand : 0, !hidden, edgeless);

    private static string Said(MeterFace face) => string.Join(" | ", face.Parts.Select(p => p switch
    {
        MeterText t => string.Concat(t.Runs.Select(r => r.Text)),
        MeterLines l => $"[{string.Join(", ", l.Rows.Select(r => r.Fact.Name))}]",
        MeterGraph g => g.Marked ? "graph*" : "graph",
        MeterTrack => "track",
        _ => "rule",
    }));

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20958_every_size_draws_whole_parts_on_whole_dips_inside_the_body_and_none_over_another(string kind)
    {
        foreach (var (hidden, edgeless) in new[] { (false, false), (true, false), (false, true) })
        {
            for (var w = 20.0; w <= 800; w += 10)
            {
                for (var h = 20.0; h <= 800; h += h < 160 ? 5 : 10)
                {
                    var room = Room(w, h, hidden, edgeless);
                    var face = MeterLayout.Fit(Of(kind), room, Ruler);
                    var at = $"{kind} {w}x{h} hidden {hidden} edgeless {edgeless}: {Said(face)}";
                    Assert.True(face.Parts.Any(p => p is MeterText t && t.Runs.Any(r => r.Text.Length > 0)), at);
                    foreach (var part in face.Parts)
                    {
                        var b = part.Box;
                        Assert.True(b.X == Math.Round(b.X) && b.Y == Math.Round(b.Y) && b.Width == Math.Round(b.Width) && b.Height == Math.Round(b.Height), $"{at}: {part} is off the DIPs");
                        Assert.True(b.X >= 0 && b.Y >= -1 && b.X + b.Width <= w + 1 && b.Y + b.Height <= h - room.Bar + 1, $"{at}: {part} is outside");
                    }

                    for (var i = 0; i < face.Parts.Count; i++)
                    {
                        for (var j = i + 1; j < face.Parts.Count; j++)
                        {
                            Assert.False(Meet(face.Parts[i].Box, face.Parts[j].Box), $"{at}: {face.Parts[i]} and {face.Parts[j]} meet");
                        }
                    }
                }
            }
        }
    }

    private static bool Meet(GraphBox a, GraphBox b)
        => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    /// <summary>The most telling text there is, by its step, and how many facts stand.</summary>
    private static (double Figure, int Facts) Told(MeterFace face)
    {
        var texts = face.Parts.OfType<MeterText>().SelectMany(t => t.Runs).Where(r => r.Role != ColourRole.TextSecondary || r.Step >= MeterStep.Title).ToList();
        return (texts.Count == 0 ? 0 : texts.Max(r => MeterSteps.Of(r.Step).FontSize), face.Parts.OfType<MeterLines>().Sum(l => l.Rows.Count));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20959_a_larger_card_never_has_a_smaller_figure_nor_fewer_rows(string kind)
    {
        for (var w = 20.0; w <= 800; w += 10)
        {
            for (var h = 20.0; h <= 800; h += 10)
            {
                var here = Told(MeterLayout.Fit(Of(kind), Room(w, h), Ruler));
                foreach (var (dw, dh) in new[] { (10, 0), (0, 10) })
                {
                    var more = Told(MeterLayout.Fit(Of(kind), Room(w + dw, h + dh), Ruler));
                    Assert.True(more.Figure >= here.Figure && more.Facts >= here.Facts, $"{kind} {w}x{h} says {here}, {w + dw}x{h + dh} {more}");
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20959_what_is_written_keeps_the_same_sides(string kind)
    {
        for (var w = 100.0; w <= 800; w += 10)
        {
            foreach (var h in new[] { 90.0, 130, 200, 300, 400, 600 })
            {
                foreach (var edgeless in new[] { false, true })
                {
                    var side = edgeless ? 0 : FamilySpace.Inset;
                    foreach (var part in MeterLayout.Fit(Of(kind), Room(w, h, edgeless: edgeless), Ruler).Parts.Where(p => p is not (MeterGraph or MeterRule)))
                    {
                        Assert.True(part.Box.X >= side && part.Box.X + part.Box.Width <= w - side, $"{kind} {w}x{h}: {part}");
                    }
                }
            }
        }
    }

    [Theory]
    [InlineData("load", 20, 20, "31")]
    [InlineData("load", 40, 20, "31%")]
    [InlineData("load", 80, 20, "CPU | 31%")]
    [InlineData("load", 60, 60, "CPU | 31% | track")]
    [InlineData("load", 300, 130, "31% | Average 30%, 52 °C | Peak 74% in the last hour | graph")]
    [InlineData("memory", 80, 20, "RAM | 52%")]
    [InlineData("download", 20, 20, "0.3")]
    [InlineData("download", 40, 20, "286 K")]
    [InlineData("both", 20, 20, "3.4")]
    [InlineData("both", 40, 20, "3.4 M")]
    [InlineData("both", 60, 60, "Net | ↓ | 3.4 M | ↑ | 286 K")]
    [InlineData("none", 110, 100, "-- | No adapter")]
    public void S20959_the_small_and_the_natural_forms_say_what_the_design_says(string kind, double w, double h, string said)
        => Assert.Equal(said, Said(MeterLayout.Fit(Of(kind), Room(w, h), Ruler)));

    [Fact]
    public void S20963_two_directions_always_say_the_same_with_the_same_rows()
    {
        for (var w = 190.0; w <= 800; w += 10)
        {
            for (var h = 90.0; h <= 800; h += 10)
            {
                var face = MeterLayout.Fit(Both, Room(w, h), Ruler);
                var rate = face.Parts.OfType<MeterText>().Where(t => t.Runs[^1].Text.EndsWith("/s", StringComparison.Ordinal) && t.Runs.Count > 1).ToList();
                Assert.Equal(2, rate.Count);
                Assert.Equal(rate[0].Runs[0].Step, rate[1].Runs[0].Step);
                var rows = face.Parts.OfType<MeterLines>().Select(l => l.Rows.Count).ToList();
                Assert.True(rows.Count % 2 == 0 && rows.Take(rows.Count / 2).SequenceEqual(rows.Skip(rows.Count / 2)), $"{w}x{h}: {Said(face)}");
            }
        }
    }

    [Fact]
    public void S20964_programs_are_counted_only_where_they_stand()
    {
        Assert.Equal(0, MeterLayout.Fit(Load, Room(300, 130), Ruler).Programs);
        Assert.Equal(2, MeterLayout.Fit(Load, Room(300, 200), Ruler).Programs);
        Assert.Equal(5, MeterLayout.Fit(Load, Room(400, 400), Ruler).Programs);
    }

    [Fact]
    public void S20960_rolled_up_the_bar_says_the_figure()
    {
        Assert.Equal("31%", string.Concat(MeterLayout.Overview(Load).Select(r => r.Text)));
        Assert.Equal("15 GB free   52%", string.Concat(MeterLayout.Overview(Memory).Select(r => r.Text)));
        Assert.Equal("Down 3.4 MB/s   Up 286 KB/s", string.Concat(MeterLayout.Overview(Both).Select(r => r.Text)));
    }
}
