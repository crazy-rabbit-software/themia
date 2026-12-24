using Themia.App.Services;
using Themia.Core.Localization;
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
        var size = step switch { MeterStep.Least => 9, MeterStep.Caption or MeterStep.CaptionStrong => 12, MeterStep.Body or MeterStep.BodyStrong => 14, MeterStep.Title => 20, _ => 28 };
        return Math.Ceiling(text.Sum(c => " .,:il()/".Contains(c) ? 0.27 : "MWm%".Contains(c) ? 0.85 : 0.54) * size);
    }

    private static readonly MeterPlot Plot = new(Read(), 1);

    private static MeterSpan Read()
    {
        var track = new MeterSpanTrack(3600, 1);
        track.Take([.. Enumerable.Range(0, 3600).Select(i => 0.3 + (0.2 * Math.Sin(i / 200.0)))], 3600);
        return track.Read();
    }

    /// <summary>A sentence over the span, then without it, as the words of the span come.</summary>
    private static MeterWording[] Hour(string text, string? held = null)
        => [new MeterWording(text + " in the last hour", (held ?? FigureTemplate.Of(text)) + " in the last hour", Span: true), new MeterWording(text + " in 1h", (held ?? FigureTemplate.Of(text)) + " in 1h", Span: true), .. text.EndsWith(" received", StringComparison.Ordinal) ? new[] { new MeterWording("4.1 GB in 1h", AmountHeld + " in 1h", Span: true) } : [], new MeterWording(text, held ?? FigureTemplate.Of(text)) { Timeless = true, OfGraph = text.Contains("eak ", StringComparison.Ordinal) }];

    private const string RateHeld = "888 MB/s", AmountHeld = "88.8 GB";

    private static MeterWord Percent(string value) => new(value, "%", Held: "888");

    private static MeterWord Rate(string value, string unit = " MB/s", string? least = null) => new(value, unit, unit[..2], least ?? value, "888", " MB/s");

    private static readonly MeterFacts Load = new("CPU", Percent("31"))
    {
        Contexts = [new("Average 30%, 52 °C", "Average 888%, 88 °C"), new("Average 30%", "Average 888%")],
        Asides = Hour("Peak 74%", "Peak 888%"),
        Plot = Plot,
        Share = 0.31,
        LegendStart = "Last hour",
        LegendEnds = [new("Peak 74% at 10:10", "Peak 888% at 88:88"), new("Peak 74%", "Peak 888%")],
        Rows = [MeterRow.Of("Temperature", "52 °C") with { Line = Hour("Average 30%", "Average 888%") }, MeterRow.Of("Speed now", "3.4 GHz"), MeterRow.Of("Running for", "2 d 5 h")],
        Programs = [.. Enumerable.Range(1, 8).Select(i => MeterRow.Program($"Program {i}", $"{i}%", "x"))],
        ProgramsTitles = ["Using it most"],
    };

    private static readonly MeterFacts Memory = Load with
    {
        Title = "Memory",
        ShortTitles = ["RAM"],
        Figure = Percent("52"),
        Lead = [new MeterWord("15", " GB free", Held: "888")],
        ShortLead = [new MeterWord("15", " GB", Held: "888")],
        ShortLeadContexts = [new("free, 52% used", "free, 888% used"), new("free, 52%", "free, 888%"), "free"],
        ShareName = "used",
        SmallContexts = [new("15 GB free", "888 GB free")],
        FigureAtEnd = true,
        RowsFirst = 1,
        Contexts = ["of 32 GB"],
        BesideContexts = [new("52% used of 32 GB", "888% used of 32 GB"), "of 32 GB"],
        Rows = [MeterRow.Of("Committed", "21 of 37 GB", share: 0.57), MeterRow.Of("Cached, freed when needed", "10 GB", "Cached"), MeterRow.Of("Average", "50%") with { Held = "888%" }],
    };

    private static readonly MeterFacts Download = Load with
    {
        Title = "Download",
        ShortTitles = ["Down"],
        Figure = Rate("286", " KB/s", "0.3"),
        Share = null,
        Asides = Hour("Peak 8.9 MB/s", "Peak " + RateHeld),
        LegendEnds = [new("Peak 8.9 MB/s at 10:10", $"Peak {RateHeld} at 88:88"), new("Peak 8.9 MB/s", "Peak " + RateHeld)],
        Contexts = Hour("4.1 GB received", AmountHeld + " received"),
        Rows = [MeterRow.Of("Average", "1.2 MB/s") with { Held = RateHeld }, MeterRow.Of("Upload now", "286 KB/s", "Up") with { Held = RateHeld }, MeterRow.Of("Since Themia started", "6.9 GB", "Since start") with { Held = AmountHeld }],
        Programs = [],
        TwoRowsEarly = true,
    };

    private static readonly MeterFacts Drive = new("System (C:)", Percent("55"))
    {
        ShortTitles = ["C:"],
        Lead = [new MeterWord("419", " GB free")],
        ShortLead = [new MeterWord("419", " GB")],
        ShortLeadContexts = ["free, 55% used", "free, 55%", "free"],
        SmallContexts = ["419 GB free"],
        Contexts = ["of 931 GB"],
        Asides = ["512 GB used"],
        FigureAtEnd = true,
        ShareName = "used",
        Share = 0.55,
        TrackInCard = true,
        TrackInRow = true,
        Programs = [MeterRow.Thing("Data (D:)", "1.2 TB", "D:", 0.4), MeterRow.Thing("Games (E:)", "80 GB", "E:", 0.9)],
        ProgramsTitles = ["Free on other drives", "Free elsewhere"],
    };

    /// <summary>A drive on the network: a name as long as the user's, and other drives with names of their own.</summary>
    private static readonly MeterFacts Shared = Drive with
    {
        Title = "media (\\\\nas) (Z:)",
        ShortTitles = ["Z:"],
        Programs = [MeterRow.Thing("Data (D:)", "1.2 TB", "D:", 0.4), MeterRow.Thing("Family photos (E:)", "80 GB", "E:", 0.9)],
    };

    /// <summary>The same one when it is not there: why, and a name that is longer than the reason.</summary>
    private static readonly MeterFacts Gone = new(Shared.Title, new MeterWord("--")) { ShortTitles = Shared.ShortTitles, Contexts = ["No connection to the drive", "No connection"], Bare = true };

    private static MeterDirection Way(string name, string mark, double now, MeterWord figure) => new(name, mark, now, figure)
    {
        Contexts = [.. Hour($"{name}, peak 8.9 MB/s", $"{name}, peak {RateHeld}"), name],
        Rows = [MeterRow.Of(name, "4.1 GB") with { Held = AmountHeld }, MeterRow.Of("Average", "1.2 MB/s") with { Held = RateHeld }, MeterRow.Of("Since Themia started", "6.9 GB", "Since start") with { Held = AmountHeld }],
        Others = [MeterRow.Thing("Wi-Fi", "3.4 MB/s"), MeterRow.Thing("Ethernet", "0 MB/s")],
        Plot = Plot,
        PeakAt = new("Peak at 9:47", "Peak at 88:88"),
    };

    private static readonly MeterFacts Both = new("Network (Wi-Fi)", new MeterWord("--"))
    {
        ShortTitles = ["Network", "Net"],
        Directions = [Way("Down", "↓", 3.4, Rate("3.4")), Way("Up", "↑", 0.3, Rate("286", " KB/s", "0.3"))],
        Contexts = ["Home Wi-Fi 5 GHz"],
        LegendStart = "Last hour",
        OthersTitle = "By connection",
    };

    private static readonly MeterFacts None = new("GPU", new MeterWord("--")) { Contexts = ["No graphics adapter to read", "No adapter"], Bare = true };

    /// <summary>A disk's: names of three lengths, a mark as wide as a W and a figure with a decimal.</summary>
    private static readonly MeterFacts DiskRead = Download with
    {
        Title = "Disk read (C:)",
        ShortTitles = ["Read (C:)", "Read"],
        Figure = Rate("13"),
    };

    private static readonly MeterFacts Disk = Both with
    {
        Title = "Disk (C:)",
        ShortTitles = ["Disk"],
        Directions = [Way("Read", "R", 13, Rate("13")), Way("Write", "W", 3.1, Rate("3.1"))],
    };

    /// <summary>A battery without an estimate: a track in the row, a graph, no peak.</summary>
    private static readonly MeterFacts Held = new("Battery", Percent("78"))
    {
        Share = 0.78,
        SmallContexts = ["Plugged in"],
        Contexts = ["Plugged in"],
        Asides = Hour("22% used"),
        AsideStays = true,
        Plot = Plot,
        LegendStart = "Last hour",
        TrackInRow = true,
        Rows = [MeterRow.Of("Power drawn now", "8.4 W", "Power drawn"), MeterRow.Of("Energy left", "41 of 52 Wh", "Energy"), MeterRow.Of("Health", "91% of new"), MeterRow.Of("Charge cycles", "212", "Cycles")],
    };

    /// <summary>One that says how long it lasts, with its way ahead.</summary>
    private static readonly MeterFacts Battery = Held with
    {
        Lead = [new MeterWord("3", "h ", Held: "88"), new MeterWord("41", "m left", Held: "88")],
        ShortLead = [new MeterWord("3", "h ", Held: "88"), new MeterWord("41", "m", Held: "88")],
        ShortLeadContexts = [new("left, 78%", "left, 888%")],
        SmallContexts = ["3h 41m left"],
        Contexts = ["Lasts until 14:23", "Until 14:23"],
        BesideContexts = [new("78%, until 14:23", "888%, until 88:88"), new("78%", "888%")],
        FigureAtEnd = true,
        LegendEnds = ["Empty"],
        Plot = Plot with { Ahead = new(0.5, 0.78, 0) },
    };

    /// <summary>The same as the battery's card gives it: the time outlasts the name and the share's name.</summary>
    private static readonly MeterFacts Lasting = Battery with
    {
        ShareName = "charge",
        SmallContexts = [new("3h 41m left", "88h 88m left"), new("3h 41m", "88h 88m")],
        SmallKeeps = true,
        NameGives = true,
    };

    /// <summary>A graphics card: its memory in two figures and, as the last resort, in one.</summary>
    private static readonly MeterFacts Adapter = Load with
    {
        Title = "GPU",
        Contexts = [new("2.3 of 8 GB memory, 53 °C", "8.8 of 8 GB memory, 88 °C"), new("2.3 of 8 GB memory", "8.8 of 8 GB memory"), new("Memory 28%", "Memory 888%") { LastResort = true }],
        Rows = [MeterRow.Of("Memory", "2.3 of 8 GB", share: 0.28) with { Line = [new("53 °C, average 25%", "88 °C, average 888%"), "53 °C"] }, MeterRow.Of("Temperature", "53 °C") with { Line = Hour("Average 25%", "Average 888%") }],
        Programs = [],
        TwoRowsEarly = true,
    };

    /// <summary>The same with the card named in its title: longer than a card of 100 has room for, as its last resort is at its widest.</summary>
    private static readonly MeterFacts Named = Adapter with { Title = "GPU (RTX 4070)", ShortTitles = ["GPU"] };

    private static readonly string[] All = ["load", "memory", "download", "drive", "both", "none", "read", "disk", "battery", "held", "share", "gone", "adapter", "named", "lasting"];

    public static TheoryData<string> Kinds => [.. All];

    private static MeterFacts Of(string kind) => kind switch
    {
        "load" => Load,
        "memory" => Memory,
        "download" => Download,
        "drive" => Drive,
        "both" => Both,
        "read" => DiskRead,
        "disk" => Disk,
        "battery" => Battery,
        "held" => Held,
        "share" => Shared,
        "gone" => Gone,
        "adapter" => Adapter,
        "named" => Named,
        "lasting" => Lasting,
        _ => None,
    };

    private static MeterRoom Room(double w, double h, bool hidden = false, bool edgeless = false)
        => new(w, h, !hidden && w >= MeterLayout.Body.Width && h - HeadLayout.NaturalBand >= MeterLayout.Body.Height ? HeadLayout.NaturalBand : 0, !hidden, edgeless);

    private static string Said(MeterFace face) => string.Join(" | ", face.Parts.Select(p => p switch
    {
        MeterText t => string.Concat(t.Runs.Select(r => r.Text)),
        MeterLines l => $"[{string.Join(", ", l.Rows.Select(r => r.Fact.Name))}]",
        MeterGraph g => g.Marked ? "graph*" : "graph",
        MeterDot => "dot",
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
                            // [S-20963] A row's one graph is both directions', one drawn over the other.
                            Assert.False(Meet(face.Parts[i].Box, face.Parts[j].Box) && !(face.Parts[i] is MeterGraph { Second: false } one && face.Parts[j] is MeterGraph { Second: true } two && one.Box == two.Box && one.Plot.Top == two.Plot.Top), $"{at}: {face.Parts[i]} and {face.Parts[j]} meet");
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
                if (kind is "none" or "gone")
                {
                    // "--" is no figure: the reason takes its place.
                    var said = Said(MeterLayout.Fit(Of(kind), Room(w, h), Ruler));
                    Assert.True(said.Contains("--", StringComparison.Ordinal) != said.Contains("No ", StringComparison.Ordinal), $"{w}x{h}: {said}");
                    continue;
                }

                var here = Told(MeterLayout.Fit(Of(kind), Room(w, h), Ruler));
                foreach (var (dw, dh) in new[] { (10, 0), (0, 10) })
                {
                    var more = Told(MeterLayout.Fit(Of(kind), Room(w + dw, h + dh), Ruler));
                    Assert.True(more.Figure >= here.Figure && more.Facts >= here.Facts, $"{kind} {w}x{h} says {here}, {w + dw}x{h + dh} {more}");
                }
            }
        }
    }

    /// <summary>What a kind's card can say, each with the ways it is written.</summary>
    private static (string Thing, string[] Ways)[] Things(string kind) => kind switch
    {
        "load" => [("the figure", ["31"]), ("the average", ["Average"]), ("the temperature", ["°C"]), ("the peak", ["Peak"])],
        "adapter" or "named" => [("the figure", ["31"]), ("the memory", ["emory"]), ("the memory in two figures", ["2.3 of 8 GB"]), ("the peak", ["Peak"])],
        "memory" => [("what is free", ["15 GB"]), ("the share", ["52"]), ("the whole", ["of 32 GB"]), ("the peak", ["Peak"])],
        "download" => [("the figure", ["286", "0.3"]), ("what was moved", ["4.1 GB"]), ("the peak", ["Peak"])],
        "drive" or "share" => [("what is free", ["419 GB"]), ("the share", ["55"]), ("the whole", ["of 931 GB"]), ("what is used", ["512 GB used"])],
        "battery" or "lasting" => [("the charge", ["78%"]), ("the time", ["3h 41m"]), ("until when", ["ntil 14:23"]), ("what went", ["22% used"])],
        "held" => [("the charge", ["78%"]), ("what it does", ["Plugged in"]), ("what went", ["22% used"])],
        "both" => [("down", ["3.4"]), ("up", ["286", "0.3"]), ("the peak", ["peak", "Peak"]), ("what was moved", ["4.1 GB"])],
        "read" => [("the figure", ["13"]), ("what was moved", ["4.1 GB"]), ("the peak", ["Peak"])],
        "disk" => [("read", ["13"]), ("write", ["3.1"]), ("the peak", ["peak", "Peak"]), ("what was moved", ["4.1 GB"])],
        _ => [("the reason", ["No"]), ("the state", ["No", "--"])],
    };

    /// <summary>The things a card of a size says: its name (in the bar or in the body), the kind's own, a graph, a track.</summary>
    private static HashSet<string> Says(string kind, double w, double h, bool hidden)
    {
        var (facts, room) = (Of(kind), Room(w, h, hidden));
        var face = MeterLayout.Fit(facts, room, Ruler);
        var said = Said(face) + string.Concat(face.Parts.OfType<MeterLines>().SelectMany(l => l.Rows).Select(r => $" {r.Fact.Name} {string.Concat(r.Fact.Values.Select(v => v.Text))}"));
        var things = Things(kind).Where(t => t.Ways.Any(way => said.Contains(way, StringComparison.Ordinal))).Select(t => t.Thing).ToHashSet();
        if (new[] { "%", "KB/s", "MB/s" }.Any(unit => said.Contains(unit, StringComparison.Ordinal)) || (facts.Directions.Count == 0 && face.Parts.OfType<MeterText>().Any(t => t.Runs[^1].Text is " M" or " K")))
        {
            things.Add("the unit");
        }

        // When the peak was, and of what span the card speaks (a legend's or a sentence's words).
        if (said.Contains("eak", StringComparison.Ordinal) && (said.Contains(" at 10:10", StringComparison.Ordinal) || said.Contains(" at 9:47", StringComparison.Ordinal)))
        {
            things.Add("when the peak was");
        }

        if ((said.Contains("ast hour", StringComparison.Ordinal) || said.Contains(" in 1h", StringComparison.Ordinal)) && kind is not ("battery" or "lasting" or "held"))
        {
            things.Add("the span");
        }

        // Every row by its fact, whichever of its names it wears, and each direction's label.
        things.UnionWith(face.Parts.OfType<MeterLines>().SelectMany(l => l.Rows).Select(r => $"the row {r.Fact.Values[0].Text}"));
        things.UnionWith(facts.Directions.Where(d => face.Parts.OfType<MeterText>().Any(t => t.Runs[0].Text == d.Mark || t.Runs[0].Text.StartsWith(d.Name, StringComparison.Ordinal))).Select(d => "the label " + d.Name));

        // A name says its shorter wordings too: a longer one is never given up.
        // In two lines, "Ping" over "1.1.1.1", it is said whole.
        string[] names = [facts.Title, .. facts.ShortTitles];
        said = face.Parts is [MeterText { Runs: [var first] }, MeterText { Runs: [var second] }, ..] && facts.Title == $"{first.Text} ({second.Text})" ? facts.Title : said;
        var name = hidden ? -1 : room.Bar > 0 ? 0 : Array.FindIndex(names, n => said.Contains(n, StringComparison.Ordinal));
        things.UnionWith(name < 0 ? [] : names[name..].Select(n => $"the name {n}"));

        // A share's track is its graph's stand-in: where one stood, the other may.
        if (face.Parts.Any(p => p is MeterGraph) || (facts.Share is not null && face.Parts.Any(p => p is MeterTrack)))
        {
            things.Add("the graph or the track");
        }

        return things;
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20959_a_box_that_holds_another_never_says_less(string kind)
    {
        var less = new List<(string Lost, string At)>();
        foreach (var hidden in new[] { false, true })
        {
            for (var w = 20.0; w < 800; w += 10)
            {
                for (var h = 20.0; h < 800; h += 10)
                {
                    var here = Says(kind, w, h, hidden);
                    foreach (var (dw, dh) in new[] { (10, 0), (0, 10) })
                    {
                        var lost = here.Except(Says(kind, w + dw, h + dh, hidden)).ToList();
                        if (lost.Count > 0)
                        {
                            less.Add(($"{(hidden ? "no bar, " : string.Empty)}{(dw > 0 ? "wider" : "taller")} loses {string.Join(", ", lost)}", $"{w}x{h}"));
                        }
                    }
                }
            }
        }

        Assert.True(less.Count == 0, $"{kind}: {string.Join("; ", less.GroupBy(l => l.Lost).Select(g => $"{g.Key} ({g.Count()}) at {string.Join(" ", g.Select(l => l.At).Take(12))}"))}");
    }

    /// <summary>The same card at rest, busy and at its widest: every live figure in it another.</summary>
    private static MeterFacts Now(MeterFacts facts, int state)
    {
        var rate = state switch { 1 => Rate("0"), 2 => Rate("999", " KB/s", "1"), _ => Rate("888") };
        var share = state switch { 1 => "4", 2 => "100", _ => "78" };
        return facts with
        {
            Figure = facts.Figure.Unit == "%" ? facts.Figure with { Value = share } : facts.Figure.Brief is null ? facts.Figure : rate,
            Directions = [.. facts.Directions.Select((d, i) => d with { Now = i == state % 2 ? 1 : 0, Figure = rate })],
            Instead = facts.Figure.Brief is null || state != 1 ? [] : ["Quiet for 3m", "Quiet"],
        };
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20959_the_form_never_follows_the_value(string kind)
    {
        // What stands where, but not how wide a figure is now, nor what a context says while there is nothing to say.
        static string Form(MeterFace face) => string.Join(" | ", face.Parts.Select(p => p switch
        {
            MeterText t => $"{t.Box.Y} {t.Runs[0].Step} {t.Runs[0].Role} {(t.Runs[0].Text.StartsWith("Quiet", StringComparison.Ordinal) || t.Runs[0].Text.Contains(" received", StringComparison.Ordinal) || t.Runs[0].Text == "4.1 GB in 1h" ? "a context" : t.Runs[0].Text.All(c => char.IsDigit(c) || c is '.') ? "a figure" : t.Runs[0].Text.Replace("KB/s", "MB/s", StringComparison.Ordinal))}",
            MeterLines l => $"{l.Box} {string.Join(", ", l.Rows.Select(r => r.Fact.Name))}",
            _ => $"{p.GetType().Name} {p.Box}",
        }));

        for (var w = 20.0; w <= 800; w += 10)
        {
            for (var h = 20.0; h <= 800; h += h < 300 ? 10 : 50)
            {
                // Where one direction alone fits it is the busier: its mark, not the form, is the value's.
                var forms = Enumerable.Range(1, 3).Select(s => Form(MeterLayout.Fit(Now(Of(kind), s), Room(w, h), Ruler))).Select(f => kind is "both" or "disk" ? f.Replace("↑", "↓", StringComparison.Ordinal).Replace("W", "R", StringComparison.Ordinal).Replace("Write", "Read", StringComparison.Ordinal).Replace("Rrite", "Read", StringComparison.Ordinal).Replace("Up", "Down", StringComparison.Ordinal) : f).Distinct().ToList();
                Assert.True(forms.Count == 1, $"{kind} {w}x{h}: {string.Join(" <> ", forms)}");
            }
        }
    }

    [Fact]
    public void S20951_a_peak_is_marked_only_where_one_is_said()
    {
        for (var w = 100.0; w <= 800; w += 50)
        {
            for (var h = 100.0; h <= 800; h += 50)
            {
                Assert.DoesNotContain(MeterLayout.Fit(Held, Room(w, h), Ruler).Parts, p => p is MeterGraph { Marked: true });
            }
        }

        Assert.Contains(MeterLayout.Fit(Load, Room(400, 400), Ruler).Parts, p => p is MeterGraph { Marked: true });
    }

    [Fact]
    public void S20959_a_low_row_puts_what_is_in_the_names_brackets_under_the_rest_of_it()
    {
        var ping = new MeterFacts("Ping (1.1.1.1)", new MeterWord("14", " ms") { Held = "888" }) { ShortTitles = ["Ping"], Contexts = ["Average 14 ms"] };
        Assert.Equal("Ping | 1.1.1.1 | 14 ms", Said(MeterLayout.Fit(ping, Room(160, 60), Ruler)));
        Assert.StartsWith("Ping (1.1.1.1) | ", Said(MeterLayout.Fit(ping, Room(220, 60), Ruler)), StringComparison.Ordinal);
    }

    [Fact]
    public void S20959_under_60_wide_there_is_the_figure_and_its_name_alone()
    {
        foreach (var kind in All)
        {
            for (var h = 20.0; h <= 800; h += 20)
            {
                Assert.All(MeterLayout.Fit(Of(kind), Room(50, h), Ruler).Parts, p => Assert.IsType<MeterText>(p));
            }
        }
    }

    [Fact]
    public void S20963_both_directions_say_their_names_or_neither()
    {
        foreach (var facts in new[] { Both, Disk })
        {
            for (var w = 60.0; w <= 800; w += 10)
            {
                for (var h = 50.0; h <= 300; h += 10)
                {
                    var said = MeterLayout.Fit(facts, Room(w, h), Ruler).Parts.OfType<MeterText>().Select(t => string.Concat(t.Runs.Select(r => r.Text))).ToList();
                    bool Names(MeterDirection d) => said.Any(t => t == d.Name || t.StartsWith(d.Name + ",", StringComparison.Ordinal) || t.StartsWith(d.Name + " ", StringComparison.Ordinal));
                    Assert.True(Names(facts.Directions[0]) == Names(facts.Directions[1]), $"{w}x{h}: {string.Join(" | ", said)}");
                }
            }
        }
    }

    /// <summary>The first column of a row takes what its longest words need, never more: the graph has the rest.</summary>
    [Fact]
    public void S20959_a_wide_rows_graph_begins_where_its_words_end()
    {
        foreach (var facts in new[] { Load, Download, DiskRead })
        {
            var from = new[] { 600.0, 700, 800 }.Select(w => Assert.Single(MeterLayout.Fit(facts, Room(w, 60), Ruler).Parts.OfType<MeterGraph>()).Box.X).Distinct().ToList();
            var words = Math.Max(108, Math.Max(Ruler(facts.Title, MeterStep.BodyStrong), Ruler(facts.Contexts[0].Held, MeterStep.Caption)));
            Assert.True(from is [var x] && x <= words + 24, $"{facts.Title}: {string.Join(" ", from)} after {words}");
        }
    }

    [Fact]
    public void S20963_a_row_of_two_has_one_graph_of_both_and_never_a_hole()
    {
        foreach (var facts in new[] { Both, Disk })
        {
            var stood = false;
            for (var w = 160.0; w <= 800; w += 10)
            {
                foreach (var h in new[] { 50.0, 60, 80 })
                {
                    var face = MeterLayout.Fit(facts, Room(w, h), Ruler);
                    var graphs = face.Parts.OfType<MeterGraph>().ToList();
                    Assert.True(graphs.Count is 0 or 2 && (graphs.Count > 0 || !stood || h != 60), $"{w}x{h}: {Said(face)}");
                    Assert.Equal(graphs.Count == 0 ? [] : new[] { false, true }, graphs.Select(g => g.Second));
                    Assert.True(graphs.Count == 0 || graphs.All(g => g.Plot.Top >= facts.Directions.Max(d => d.Plot!.Span.Highest)));
                    stood |= h == 60 && graphs.Count > 0;
                    Assert.True(w < 390 || graphs.Count > 0, $"{w}x{h}: {Said(face)}");
                }
            }
        }

        Assert.Contains("Home Wi-Fi 5 GHz", Said(MeterLayout.Fit(Both, Room(390, 60), Ruler)), StringComparison.Ordinal);
    }

    [Fact]
    public void S20963_the_second_direction_wears_the_second_shade_graph_and_dot_alike()
    {
        foreach (var (w, h) in new[] { (60, 200), (160, 200), (300, 130), (260, 300), (400, 400) })
        {
            var parts = MeterLayout.Fit(Disk, Room(w, h), Ruler).Parts;
            Assert.Equal([false, true], parts.OfType<MeterGraph>().Select(g => g.Second));
            Assert.Equal(w < 100 ? [] : new[] { false, true }, parts.OfType<MeterDot>().Select(d => d.Second));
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
    [MemberData(nameof(Kinds))]
    public void S20956_a_card_says_its_span_once(string kind)
    {
        foreach (var hidden in new[] { false, true })
        {
            for (var w = 20.0; w <= 800; w += 10)
            {
                for (var h = 20.0; h <= 800; h += 10)
                {
                    var face = MeterLayout.Fit(Of(kind), Room(w, h, hidden), Ruler);
                    var said = $"{Said(face)} {string.Join(" ", face.Parts.OfType<MeterLines>().SelectMany(l => l.Rows).Select(r => r.Fact.Name))}";
                    var (legends, phrases) = (said.Split("Last hour").Length - 1, said.Split("last hour").Length - 1);
                    var cards = Of(kind).Directions.Count > 1 ? 2 : 1;
                    Assert.True(legends <= cards && phrases <= cards && (legends == 0 || phrases == 0), $"{kind} {w}x{h}: {said}");
                }
            }
        }
    }

    [Theory]
    [InlineData("both")]
    [InlineData("disk")]
    public void S20963_a_mark_stands_clear_of_its_figure(string kind)
    {
        var marks = Of(kind).Directions.Select(d => d.Mark).ToHashSet();
        for (var w = 20.0; w <= 800; w++)
        {
            foreach (var h in new[] { 20.0, 30, 40, 50, 60, 70, 80, 89, 90, 100, 120, 130, 160, 220, 400 })
            {
                foreach (var hidden in new[] { false, true })
                {
                    var texts = MeterLayout.Fit(Of(kind), Room(w, h, hidden), Ruler).Parts.OfType<MeterText>().ToList();
                    foreach (var mark in texts.Where(t => marks.Contains(t.Runs[0].Text)))
                    {
                        var figure = texts.Where(t => t != mark && t.Box.X > mark.Box.X && t.Box.Y < mark.Box.Y + mark.Box.Height && mark.Box.Y < t.Box.Y + t.Box.Height).MinBy(t => t.Box.X);
                        Assert.True(figure is null || figure.Box.X - mark.Box.X - mark.Box.Width >= FamilySpace.S1, $"{kind} {w}x{h}: {mark.Runs[0].Text} at {mark.Box} touches {figure?.Runs[0].Text} at {figure?.Box}");
                    }
                }
            }
        }
    }

    [Theory]
    [InlineData("load", 20, 20, "31")]
    [InlineData("load", 40, 20, "31%")]
    [InlineData("load", 80, 20, "CPU | 31%")]
    [InlineData("load", 60, 60, "CPU | 31%")]
    [InlineData("drive", 60, 160, "Syst… (C:) | 55% | track")]
    [InlineData("battery", 100, 30, "Battery | 78%")]
    [InlineData("load", 300, 130, "31% | Average 30%, 52 °C | Peak 74% in 1h | graph")]
    [InlineData("adapter", 110, 100, "31% | Memory 28%")]
    [InlineData("memory", 80, 20, "RAM | 52%")]
    [InlineData("memory", 140, 100, "15 GB | free, 52% used")]
    [InlineData("memory", 160, 130, "15 GB | 52% | free | used | graph")]
    [InlineData("download", 20, 20, "0.3")]
    [InlineData("download", 40, 20, "286 K")]
    [InlineData("both", 20, 20, "3.4")]
    [InlineData("both", 40, 20, "3.4 M")]
    [InlineData("disk", 160, 20, "Disk | R | 13 MB/s")]
    [InlineData("disk", 160, 30, "Disk | R | 13 MB/s")]
    [InlineData("disk", 200, 40, "Disk (C:) | R | 13 MB/s | W | 3.1 MB/s")]
    [InlineData("both", 60, 60, "Network | ↓ | 3.4 M | ↑ | 286 K")]
    [InlineData("none", 110, 100, "No adapter")]
    [InlineData("none", 300, 130, "No graphics adapter to read")]
    [InlineData("none", 200, 40, "GPU | No adapter")]
    [InlineData("none", 80, 60, "GPU | No adapter")]
    [InlineData("none", 160, 60, "GPU | No adapter")]
    [InlineData("none", 20, 20, "--")]
    [InlineData("none", 60, 60, "GPU | --")]
    [InlineData("gone", 150, 30, "Z: | No connection")]
    [InlineData("drive", 300, 60, "System (C:) | 419 GB free | 55% | used | track")]
    [InlineData("drive", 600, 20, "System (C:) | 419 GB free | 55% used | track")]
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
        Assert.Equal(1, MeterLayout.Fit(Load, Room(300, 180), Ruler).Programs);
        Assert.Equal(2, MeterLayout.Fit(Load, Room(300, 200), Ruler).Programs);
        Assert.Equal(5, MeterLayout.Fit(Load, Room(400, 400), Ruler).Programs);
    }

    /// <summary>A graphics card's: a line of three parts, three rows that say one of them each, and what comes in their place.</summary>
    private static readonly MeterFacts ThreeRows = new("GPU", Percent("25"))
    {
        Contexts = ["2 of 8 GB, 53 °C, 90 W"],
        Asides = Hour("Peak 74%", "Peak 888%"),
        LegendEnds = ["Peak 74%"],
        Plot = Plot,
        LegendStart = "Last hour",
        Rows =
        [
            MeterRow.Of("Memory", "2 of 8 GB") with { Line = [new("Average 25%, 53 °C, 90 W", "Average 888%, 88 °C, 888 W"), "53 °C, 90 W"] },
            MeterRow.Of("Temperature", "53 °C") with { Line = [new("Average 25%, 90 W", "Average 888%, 888 W"), "90 W"] },
            MeterRow.Of("Power", "90 W") with { Line = Hour("Average 25%", "Average 888%") },
        ],
    };

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S20960_a_part_leaves_the_line_only_for_a_row_that_stands(bool early)
    {
        var facts = ThreeRows with { TwoRowsEarly = early };
        HashSet<string> Parts(double w, double h)
        {
            var face = MeterLayout.Fit(facts, Room(w, h), Ruler);
            var said = Said(face) + string.Concat(face.Parts.OfType<MeterLines>().SelectMany(l => l.Rows).Select(r => " " + string.Concat(r.Fact.Values.Select(v => v.Text))));
            return [.. new[] { "2 of 8 GB", "53 °C", "90 W", "Average" }.Where(p => said.Contains(p, StringComparison.Ordinal))];
        }

        var counts = new HashSet<int>();
        for (var w = 400.0; w <= 800; w += 10)
        {
            for (var h = 100.0; h <= 300; h += 10)
            {
                var here = Parts(w, h);
                Assert.True(here.Count >= 3, $"{w}x{h} says {string.Join(", ", here)}");
                Assert.True(here.IsSubsetOf(Parts(w + 10, h)), $"{w}x{h}, wider");
                Assert.True(here.IsSubsetOf(Parts(w, h + 10)), $"{w}x{h}, taller");
                counts.Add(MeterLayout.Fit(facts, Room(w, h), Ruler).Parts.OfType<MeterLines>().Sum(l => l.Rows.Count));
            }
        }

        // One, two and three rows stood somewhere on the way.
        Assert.Superset(new HashSet<int> { 0, 1, 2, 3 }, counts);
    }

    [Fact]
    public void S20959_in_a_low_line_the_unit_is_said_shorter_before_the_name_goes()
    {
        foreach (var facts in new[] { DiskRead, DiskRead with { Title = "Disk write (C:)", ShortTitles = ["Write (C:)", "Write"], Figure = Rate("3.1") } })
        {
            foreach (var h in new[] { 20.0, 30 })
            {
                var (named, whole) = (false, false);
                for (var w = 40.0; w <= 200; w++)
                {
                    var texts = MeterLayout.Fit(facts, Room(w, h), Ruler).Parts.OfType<MeterText>().ToList();
                    var name = texts.Any(t => t.Runs[0].Text == facts.Title || facts.ShortTitles.Contains(t.Runs[0].Text));
                    var unit = texts[^1].Runs[^1].Text == " MB/s";
                    Assert.True(name || !named, $"{w}x{h} drops the name");
                    Assert.True(!name || !named || unit || !whole, $"{w}x{h} drops the unit");
                    Assert.True(name || w < 80, $"{w}x{h} has no name");
                    (named, whole) = (name, name && unit);
                }

                Assert.True(named && whole);
            }
        }
    }

    [Fact]
    public void S20963_in_a_line_and_a_row_the_last_rate_ends_at_the_inset_whatever_it_is()
    {
        foreach (var rate in new[] { "0", "13", "888" })
        {
            var facts = Disk with { Directions = [.. Disk.Directions.Select(d => d with { Figure = Rate(rate) })] };
            for (var w = 160.0; w <= 800; w += 10)
            {
                for (var h = 20.0; h <= 80; h += 10)
                {
                    var texts = MeterLayout.Fit(facts, Room(w, h), Ruler).Parts.OfType<MeterText>().ToList();
                    var side = h < 50 ? Math.Min(FamilySpace.Inset, 3 + Math.Floor((w - 100) / 2)) : FamilySpace.Inset;
                    Assert.Equal(w - side, texts.Max(t => t.Box.X + t.Box.Width));
                }
            }
        }
    }

    [Theory]
    [InlineData("both")]
    [InlineData("disk")]
    public void S20963_an_amount_stands_only_where_a_legend_says_its_span(string kind)
    {
        var (amounts, alone) = (0, 0);
        for (var w = 100.0; w <= 800; w += 10)
        {
            for (var h = 90.0; h <= 800; h += 10)
            {
                var face = MeterLayout.Fit(Of(kind), Room(w, h), Ruler);
                var legends = face.Parts.OfType<MeterText>().Count(t => t.Runs[0].Text == "Last hour");
                var rows = face.Parts.OfType<MeterLines>().Any();
                Assert.True(!rows || legends == 2, $"{kind} {w}x{h}: {Said(face)}");
                amounts += rows ? 1 : 0;
                alone += legends == 2 && !Said(face).Contains("Peak at", StringComparison.Ordinal) ? 1 : 0;
            }
        }

        // The span alone where the peak's time has no room beside it, and rows somewhere.
        Assert.True(amounts > 0 && alone > 0);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20959_three_digits_never_reach_the_edge_of_the_least_card(string kind)
    {
        for (var w = 20.0; w < 60; w++)
        {
            foreach (var h in new[] { 20.0, 40, 100 })
            {
                Assert.All(MeterLayout.Fit(Now(Of(kind), 3), Room(w, h), Ruler).Parts, p => Assert.True(p.Box.X >= 1 && p.Box.X + p.Box.Width <= w - 1, $"{kind} {w}x{h}: {p}"));
            }
        }
    }

    [Fact]
    public void S20968_an_old_reading_stands_dimmed_where_a_live_one_does()
    {
        static List<GraphBox> Boxes(MeterFace face) => [.. face.Parts.Select(p => p.Box)];
        foreach (var facts in new[] { Load, DiskRead, Disk })
        {
            var old = facts with { Role = ColourRole.TextTertiary, Stale = "From 8:12 AM" };
            foreach (var (w, h) in new[] { (300.0, 130.0), (400, 400), (600, 200), (160, 200) })
            {
                var face = MeterLayout.Fit(old, Room(w, h), Ruler);
                Assert.Equal(Boxes(MeterLayout.Fit(facts, Room(w, h), Ruler)), Boxes(face));
                Assert.DoesNotContain(face.Parts.OfType<MeterText>().SelectMany(t => t.Runs), r => r.Role == ColourRole.TextPrimary);
            }

            // [S-20968] Its unit is as dim as the figure.
            Assert.DoesNotContain(MeterLayout.Fit(old, Room(300, 130), Ruler).Parts.OfType<MeterText>().SelectMany(t => t.Runs), r => r.Text.Trim() is "%" or "MB/s" or "KB/s" && r.Role != ColourRole.TextTertiary);
            Assert.DoesNotContain(MeterLayout.Overview(old).Words.SelectMany(r => r), r => r.Text.Trim() is "%" or "MB/s" or "KB/s" && r.Role != ColourRole.TextTertiary);
            Assert.DoesNotContain(MeterLayout.Overview(old).Words.SelectMany(r => r), r => r.Role == ColourRole.TextPrimary);
        }

        // Without a title bar the words say since when, in a row of two rates too.
        Assert.Contains("From 8:12 AM", Said(MeterLayout.Fit(Both with { Stale = "From 8:12 AM" }, Room(400, 60), Ruler)), StringComparison.Ordinal);
        Assert.Contains("From 8:12 AM", Said(MeterLayout.Fit(Load with { Stale = "From 8:12 AM" }, Room(260, 30), Ruler)), StringComparison.Ordinal);
    }

    [Fact]
    public void S20968_a_low_row_without_room_for_the_words_says_the_time_alone()
    {
        var old = Load with { Role = ColourRole.TextTertiary, Stale = "From 10:42 AM", StaleShort = "10:42 AM" };
        var low = Said(MeterLayout.Fit(old, Room(160, 60), Ruler));
        Assert.Contains("10:42 AM", low, StringComparison.Ordinal);
        Assert.DoesNotContain("From", low, StringComparison.Ordinal);
        Assert.Contains("From 10:42 AM", Said(MeterLayout.Fit(old, Room(220, 60), Ruler)), StringComparison.Ordinal);
    }

    [Fact]
    public void S20968_in_the_title_bar_the_name_outlasts_the_words()
    {
        string[] names = ["Disk read (C:)", "Read (C:)", "Read"];
        const string From = "From 8:12 AM";
        var (longest, worded) = (names.Length, false);
        for (var room = 60.0; room <= 400; room++)
        {
            var (title, words) = MeterStale.Bar(names, From, room, Ruler);
            var at = Array.IndexOf(names, title);
            Assert.True(at <= longest && (words || !worded) && (!words || at == 0), $"{room}: {title}, {words}");
            Assert.True(Ruler(title, MeterStep.BodyStrong) + (words ? Ruler(From, MeterStep.Caption) + FamilySpace.S1 : 0) + FamilyShape.Icon + HeadLayout.PartGap <= room, $"{room}: {title}, {words}");
            (longest, worded) = (at, words);
        }

        Assert.True(worded);
        Assert.False(MeterStale.Bar(names, From, 86, Ruler).Words);
    }

    [Fact]
    public void S20968_only_a_source_that_answered_and_failed_leaves_an_old_reading()
    {
        var last = new MeterReading(0.3, "30%", true);
        var failed = MeterReading.Unavailable(Str.WidgetsB_Meters_Unavailable.Text());
        Assert.Equal(last, MeterStale.Of(failed, last, Plot.Span));
        Assert.Null(MeterStale.Of(last, last, Plot.Span));
        Assert.Null(MeterStale.Of(failed, null, Plot.Span));
        Assert.Null(MeterStale.Of(failed, last, MeterSpan.Empty));
        Assert.Null(MeterStale.Of(MeterReading.Unavailable("No drive E:"), last, Plot.Span));
        Assert.Null(MeterStale.Of(MeterReading.Missing("No adapter"), last, Plot.Span));
        Assert.Equal("Unavailable", MeterStale.Sentence("unavailable"));
    }

    [Fact]
    public void S20953_a_row_keeps_room_for_a_bar_only_where_it_draws_one()
    {
        var bars = new HashSet<bool>();
        for (var w = 100.0; w <= 800; w++)
        {
            foreach (var h in new[] { 200.0, 300, 400 })
            {
                foreach (var (facts, rows, box) in new[] { Drive, Shared }.SelectMany(f => MeterLayout.Fit(f, Room(w, h), Ruler).Parts.OfType<MeterLines>().Select(l => (f, l.Rows, l.Box))))
                {
                    foreach (var row in rows)
                    {
                        var most = box.Width - FamilySpace.ColumnGap - Ruler(row.Fact.Values[0].Text, MeterStep.Body) - (row.Fact.Led ? FamilyShape.Icon + FamilySpace.GlyphGap : 0);
                        var whole = facts.Programs.First(p => p.Fact.Names.Contains(row.Fact.Name)).Fact.Name;
                        Assert.True(row.Fact.Name == whole || Ruler(whole, MeterStep.Body) > most, $"{w}x{h}: {row.Fact.Name} for {whole} in {most}");
                        bars.Add(row.Fact.Share is not null);
                    }
                }
            }
        }

        Assert.Equal(2, bars.Count);
    }

    [Theory]
    [InlineData("memory")]
    [InlineData("drive")]
    [InlineData("share")]
    public void S20960_a_share_beside_what_is_free_says_whose_it_is(string kind)
    {
        var (facts, named) = (Of(kind), 0);
        foreach (var hidden in new[] { false, true })
        {
            for (var w = 20.0; w <= 800; w += 5)
            {
                for (var h = 20.0; h <= 800; h += h < 300 ? 5 : 50)
                {
                    var face = MeterLayout.Fit(facts, Room(w, h, hidden), Ruler);
                    var share = face.Parts.OfType<MeterText>().FirstOrDefault(t => t.Runs[0].Text == facts.Figure.Value);
                    if (share is null || !Said(face).Contains("free", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    // After it on its line, or right under it at the same end.
                    named++;
                    Assert.True(share.Runs[^1].Text == " used" || face.Parts.OfType<MeterText>().Any(t => t.Runs[0].Text == "used" && t.Box.Y >= share.Box.Y + share.Box.Height && t.Box.X + t.Box.Width == share.Box.X + share.Box.Width), $"{kind} {w}x{h} hidden {hidden}: {Said(face)}");
                }
            }
        }

        Assert.True(named > 0);
    }

    [Fact]
    public void S20959_a_long_name_pushes_out_neither_the_reason_nor_the_amount()
    {
        for (var w = 140.0; w <= 800; w += 10)
        {
            for (var h = 20.0; h < 90; h += 10)
            {
                Assert.True(Said(MeterLayout.Fit(Gone, Room(w, h), Ruler)).Contains("No connection", StringComparison.Ordinal), $"{w}x{h}: {Said(MeterLayout.Fit(Gone, Room(w, h), Ruler))}");
                Assert.True(!(w >= 280 || (h >= 70 && w >= 160)) || Said(MeterLayout.Fit(Shared, Room(w, h), Ruler)).Contains("419 GB free", StringComparison.Ordinal), $"{w}x{h}: {Said(MeterLayout.Fit(Shared, Room(w, h), Ruler))}");
            }
        }
    }

    [Fact]
    public void S20959_a_bar_under_words_keeps_the_gap()
    {
        for (var w = 60.0; w < 100; w++)
        {
            for (var h = 120.0; h <= 400; h += 10)
            {
                var parts = MeterLayout.Fit(Drive, Room(w, h), Ruler).Parts;
                var track = Assert.Single(parts.OfType<MeterTrack>());
                Assert.True(track.Box.Y - parts.OfType<MeterText>().Max(t => t.Box.Y + t.Box.Height) >= FamilySpace.S2, $"{w}x{h}");
            }
        }
    }

    [Fact]
    public void S20969_only_a_figure_that_warns_brings_a_plate()
    {
        Assert.Equal(ColourRole.CriticalGround, (Load with { Role = ColourRole.Critical }).Plate);
        Assert.Equal(ColourRole.CautionGround, (Load with { Role = ColourRole.Caution }).Plate);
        Assert.Null(Load.Plate);
        Assert.Null((Load with { Role = ColourRole.TextTertiary }).Plate);
        Assert.Null((None with { Role = ColourRole.Critical }).Plate);
    }

    [Fact]
    public void S20959_in_one_line_a_levels_bar_stands_where_a_graph_does()
    {
        var (graphed, level) = (Load with { Share = null }, Load with { Plot = null });
        var drawn = 0;
        for (var w = 200.0; w <= 800; w += 10)
        {
            for (var h = 20.0; h <= 30; h += 10)
            {
                var graph = MeterLayout.Fit(graphed, Room(w, h), Ruler).Parts.OfType<MeterGraph>().SingleOrDefault()?.Box;
                var bar = MeterLayout.Fit(level, Room(w, h), Ruler).Parts.OfType<MeterTrack>().SingleOrDefault()?.Box;
                Assert.Equal((graph?.X, graph?.Width), (bar?.X, bar?.Width));
                drawn += bar is null ? 0 : 1;
            }
        }

        Assert.True(drawn > 0);
        Assert.Contains(MeterLayout.Fit(Drive, Room(600, 20), Ruler).Parts, p => p is MeterTrack);
    }

    [Fact]
    public void S20960_rolled_up_the_bar_says_the_figure()
    {
        static string[] Words(MeterFacts facts) => [.. MeterLayout.Overview(facts).Words.Select(w => string.Concat(w.Select(r => r.Text)))];
        Assert.Equal(["31%"], Words(Load));
        Assert.Equal(["15 GB free   52% used", "52%"], Words(Memory));
        Assert.Equal(["Down 3.4 MB/s   Up 286 KB/s", "↓ 3.4 MB/s   ↑ 286 KB/s", "Down 3.4 MB/s", "↓ 3.4 MB/s", "↓ 3.4 M", "3.4 M"], Words(Both));
        Assert.Equal(["286 KB/s", "286 K"], Words(Download));
        Assert.Equal([0, 0, 2, 1], new[] { Load, Memory, Both, Download }.Select(f => MeterLayout.Overview(f).Brief));
    }

    /// <summary>What is counted over the span says of what span, in every size: in its own words or by the legend; a peak also by its graph.</summary>
    [Theory]
    [MemberData(nameof(Kinds))]
    public void S20956_a_peak_and_an_amount_never_stand_without_their_span(string kind)
    {
        foreach (var (hidden, edgeless) in new[] { (false, false), (true, false), (false, true) })
        {
            for (var w = 20.0; w <= 800; w += 10)
            {
                for (var h = 20.0; h <= 800; h += 10)
                {
                    var face = MeterLayout.Fit(Of(kind), Room(w, h, hidden, edgeless), Ruler);
                    string[] said = [.. face.Parts.OfType<MeterText>().Select(t => string.Concat(t.Runs.Select(r => r.Text)))];
                    var graph = face.Parts.OfType<MeterGraph>().Any();
                    var counted = said.Where(t => (!graph && t.Contains("eak ", StringComparison.Ordinal)) || t.StartsWith("4.1 GB", StringComparison.Ordinal) || t.StartsWith("22% used", StringComparison.Ordinal)).ToList();
                    Assert.True(said.Contains("Last hour") || counted.All(t => t.Contains(" in 1h", StringComparison.Ordinal) || t.Contains("last hour", StringComparison.Ordinal)), $"{kind} {w}x{h}: {Said(face)}");
                }
            }
        }
    }

    [Fact]
    public void S20960_a_name_the_title_bar_cuts_is_said_shorter_rolled_up()
    {
        var ping = new MeterFacts("Ping (1.1.1.1)", new MeterWord("12", " ms", Held: "888")) { ShortTitles = ["Ping"] };
        var figure = 10 + Ruler("888", MeterStep.CaptionStrong) + Ruler(" ms", MeterStep.Caption);
        Assert.Equal("Ping", MeterLayout.RolledTitle([ping.Title], ping, Ruler("Ping", MeterStep.BodyStrong) + figure, 10, Ruler));
        Assert.Equal(ping.Title, MeterLayout.RolledTitle([ping.Title], ping, Ruler(ping.Title, MeterStep.BodyStrong) + figure, 10, Ruler));
    }

    [Fact]
    public void S20960_rolled_up_the_name_leaves_the_figure_its_room()
    {
        string[] names = ["Disk read (C:)", "Read (C:)", "Read"];
        var read = new MeterFacts(names[0], Rate("13"));
        string Said(string value, double room) => MeterLayout.RolledTitle(names, read with { Figure = Rate(value) }, room, 10, Ruler);
        double Wide(string name) => Ruler(name, MeterStep.BodyStrong);
        var figure = 10 + Ruler("888", MeterStep.CaptionStrong) + Ruler(" MB/s", MeterStep.Caption);
        foreach (var name in names)
        {
            Assert.Equal(name, Said("13", Wide(name) + figure));
        }

        // No room for the figure beside any of them: the longest that is whole.
        Assert.Equal(names[1], Said("13", Wide(names[1])));
        Assert.Equal(names[2], Said("13", 1));
        for (var room = 1.0; room <= 300; room++)
        {
            Assert.Equal(Said("1", room), Said("888", room));
        }
    }

    [Fact]
    public void S21388_a_figure_that_says_nothing_has_its_state_under_it_in_the_narrow_form()
    {
        var silent = new MeterFacts("Ping", new MeterWord("--")) { State = "Offline", Role = ColourRole.Critical, Lead = [new MeterWord("Offline")], Contexts = ["No answer for 3m", "For 3m"], Plot = Plot };
        for (var height = 60; height <= 400; height += 10)
        {
            var texts = MeterLayout.Fit(silent, new MeterRoom(60, height, 0), Ruler).Parts.OfType<MeterText>().ToList();
            Assert.Equal(["Ping", "--", "Offline"], texts.Select(t => string.Concat(t.Runs.Select(r => r.Text))));
            Assert.Equal(ColourRole.Critical, texts[1].Runs[0].Role);
            Assert.True(texts[1].Box.Y + texts[1].Box.Height <= texts[2].Box.Y);
            Assert.True(texts[2].Box.Y + texts[2].Box.Height <= height);
        }

        // Without a state nothing of the form changes.
        Assert.DoesNotContain(MeterLayout.Fit(Load, new MeterRoom(60, 60, 0), Ruler).Parts.OfType<MeterText>(), t => t.Runs.Any(r => r.Text == "Offline"));
    }
}
