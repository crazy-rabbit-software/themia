using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Drive.Tests;

/// <summary>[S-21454] One drive on the meters' card: its facts, and its card at every size.</summary>
public sealed class DriveTests
{
    private const ulong Gb = 1024UL * 1024 * 1024;

    private static readonly DriveEntry System = new("C:\\", VolumeKind.Fixed, DriveState.Ready, "System", "NTFS", 931 * Gb, 419 * Gb);

    private static readonly DriveEntry[] Pc =
    [
        System,
        new("D:\\", VolumeKind.Fixed, DriveState.Ready, "Data", "NTFS", 1863 * Gb, 1024 * Gb),
        new("G:\\", VolumeKind.Fixed, DriveState.Ready, "Games", "NTFS", 1863 * Gb, 92 * Gb),
    ];

    private static MeterFacts Facts(DriveEntry? drive, IReadOnlyList<DriveEntry> drives) => DriveFacts.Of(Locale.En, DriveAnswer.Of(Locale.En, OneDriveKinds.Drive, drive, drives));

    private static string Said(IEnumerable<MeterWord>? words) => string.Concat((words ?? []).Select(w => w.Value + w.Unit));

    [Fact]
    public void S21454_what_is_free_leads_and_its_track_is_its_picture()
    {
        var facts = Facts(System, Pc);
        Assert.Equal(("System (C:)", "C:"), (facts.Title, facts.ShortTitles[0]));
        Assert.Equal(("419 GB free", "419 GB", "45%"), (Said(facts.Lead), Said(facts.ShortLead), Said([facts.Figure])));
        Assert.Equal(("of 931 GB", "512 GB used"), (facts.Contexts[0].Text, facts.Asides[0].Text));
        Assert.True(facts.TrackInCard);
        Assert.Null(facts.Plot);
        Assert.Equal(["Games (G:) 92 GB", "Data (D:) 1.0 TB"], facts.Programs.Select(r => $"{r.Fact.Name} {r.Fact.Values[0].Text}"));
        Assert.Equal([ColourRole.Critical, ColourRole.Accent], facts.Programs.Select(r => r.Fact.BarRole));
        Assert.Equal((ColourRole.Critical, false), (facts.Programs[0].Fact.Values[0].Pieces[0].Role, facts.Programs[0].Fact.Values[0].Pieces[0].Quiet));
        Assert.NotEqual(ColourRole.Critical, facts.Programs[1].Fact.Values[0].Pieces[0].Role);
        Assert.Equal(ColourRole.TextPrimary, facts.Role);
        Assert.Equal(ColourRole.Critical, Facts(Pc[2], Pc).Role);
        Assert.Empty(Facts(System, [System]).Programs);
    }

    [Fact]
    public void S21454_a_drive_without_figures_says_why_alone()
    {
        var gone = Facts(new DriveEntry("Z:\\", VolumeKind.Network, DriveState.Disconnected, Share: @"\\nas\media"), Pc);
        Assert.True(gone.Bare);
        Assert.Equal(("--", "Disconnected network drive"), (gone.Figure.Value, gone.Contexts[0].Text));
        Assert.Null(gone.Share);
        Assert.Empty(gone.Programs);
    }

    [Fact]
    public void S21454_before_the_first_walk_the_card_names_its_drive_and_says_it_is_read()
    {
        static (string, string, string) Said(string root)
        {
            var facts = DriveFacts.Of(Locale.En, DriveAnswer.Reading(Locale.En, OneDriveKinds.Drive, root));
            return (facts.Title, facts.Figure.Value, facts.Contexts[0].Text);
        }

        Assert.Equal(("E:", "--", Strings.Get(Locale.En, Str.Common_Loading)), Said("E:\\"));
        Assert.Equal("Drive", Said(string.Empty).Item1);
    }

    [Fact]
    public void S21454_its_form_never_follows_what_is_free()
    {
        static MeterFacts At(ulong free) => Facts(System with { Free = free }, [System, .. Pc[1..]]);
        MeterWalk.KeepsItsForm(static (text, step) => HeroFit.Ems(text) * MeterSteps.Of(step).FontSize, At(419 * Gb), At(6 * Gb), At(Gb / 2), At(930 * Gb));
    }

    [Fact]
    public void S21454_its_card_holds_together_at_every_size()
    {
        foreach (var facts in new[] { Facts(System, Pc), Facts(System, [System]), Facts(null, Pc) })
        {
            // The title bar stands from 100 x 90 on; hidden, or in a smaller box, there is none.
            foreach (var bar in new[] { 0.0, 32 })
            {
                for (var width = bar > 0 ? 100 : 20; width <= 800; width += 6)
                {
                    var rows = 0;
                    for (var height = bar > 0 ? 90 : 20; height <= 800; height += 6)
                    {
                        var face = MeterLayout.Fit(facts, new MeterRoom(width, height, bar), static (text, step) => HeroFit.Ems(text) * MeterSteps.Of(step).FontSize);
                        MeterWalk.Holds(face, width, height - bar);
                        Assert.True(face.Programs >= rows, $"{width} x {height}: {face.Programs} drives after {rows}");
                        rows = face.Programs;
                    }
                }
            }
        }
    }

    [Fact]
    public void S21454_a_larger_card_never_says_less()
        => MeterWalk.NeverSaysLess(
            Facts(System, Pc), static (text, step) => HeroFit.Ems(text) * MeterSteps.Of(step).FontSize,
            ("name", ["C:"]), ("share", ["45"]), ("free", ["419 GB"]), ("whole", ["931"]), ("used", ["512"]), ("first", ["(G:)", "G:"]), ("second", ["(D:)", "D:"]), ("track", ["(picture)"]));

    /// <summary>[S-20959] A share's whole path pushes out neither the amount nor the reason.</summary>
    [Fact]
    public void S21454_a_long_name_never_makes_a_larger_card_say_less()
    {
        const string Share = @"\\archive-server\photographs and recordings";
        MeterWalk.NeverSaysLess(
            Facts(new DriveEntry("P:\\", VolumeKind.Network, DriveState.Ready, string.Empty, "NTFS", 3726 * Gb, 1201 * Gb, Share), Pc), static (text, step) => HeroFit.Ems(text) * MeterSteps.Of(step).FontSize,
            ("name", ["P:", "photographs"]), ("share", ["32"]), ("free", ["1.2 TB"]), ("track", ["(picture)"]));
        MeterWalk.NeverSaysLess(
            Facts(new DriveEntry("P:\\", VolumeKind.Network, DriveState.Disconnected, Share: Share), Pc), static (text, step) => HeroFit.Ems(text) * MeterSteps.Of(step).FontSize,
            ("name", ["P:", "photographs"]), ("nothing", ["--", "isconnected"]), ("why", ["isconnected"]));
    }

    /// <summary>The name is cut, the figures are held: what is free and its share in every box with room for both, the track in every wide row, the letter in every name.</summary>
    [Theory]
    [InlineData(@"\\archive-server\photographs and recordings")]
    [InlineData(@"\\nas\media")]
    public void S21454_a_long_name_is_cut_and_the_figures_are_held(string share)
    {
        var facts = Facts(new DriveEntry("P:\\", VolumeKind.Network, DriveState.Ready, string.Empty, "NTFS", 3726 * Gb, 1201 * Gb, share), Pc);
        for (var width = 80; width <= 800; width += 10)
        {
            for (var height = 20; height < 90; height += 10)
            {
                var face = MeterLayout.Fit(facts, new MeterRoom(width, height, 0), Segoe);
                string[] said = [.. face.Parts.OfType<MeterText>().Select(t => string.Concat(t.Runs.Select(r => r.Text)))];
                var where = $"{width}x{height}: {string.Join(" | ", said)}";
                Assert.True(said.Any(t => t.StartsWith("32", StringComparison.Ordinal)), where);
                Assert.True((width < 140 && height < 40) || said.Contains("1.2 TB free"), where);
                Assert.True(width < 110 || height < 40 || said.Any(t => t.StartsWith(share[(share.LastIndexOf('\\') + 1)..][..3], StringComparison.Ordinal) && t.EndsWith("(P:)", StringComparison.Ordinal)), where);
                Assert.True(width < 330 || height < 50 || face.Parts.Any(p => p is MeterTrack), where);
            }
        }
    }

    /// <summary>More room never says fewer letters of the name: it goes beside the figure, and the bar comes, only where it keeps those it had.</summary>
    [Theory]
    [InlineData(@"\\archive-server\photographs and recordings")]
    [InlineData(@"\\nas\media")]
    [InlineData(@"\\nas\pictures 2026")]
    public void S21454_a_wider_card_never_says_fewer_letters_of_the_name(string share)
    {
        var facts = Facts(new DriveEntry("P:\\", VolumeKind.Network, DriveState.Ready, string.Empty, "NTFS", 3726 * Gb, 1201 * Gb, share), Pc);
        string[] names = [facts.Title, .. facts.ShortTitles];
        foreach (MeterRuler ruler in new MeterRuler[] { Segoe, static (text, step) => HeroFit.Ems(text) * MeterSteps.Of(step).FontSize })
        {
            for (var height = 20; height <= 200; height += 5)
            {
                var (letters, track, before) = (0, false, string.Empty);
                for (var width = 20; width <= 800; width += 5)
                {
                    double bar = width >= 100 && height >= 90 ? 32 : 0;
                    var face = MeterLayout.Fit(facts, new MeterRoom(width, height, bar), ruler);
                    var name = bar > 0
                        ? MeterNames.Fit(names, width - 24, t => ruler(t, MeterStep.BodyStrong)) ?? string.Empty
                        : face.Parts.OfType<MeterText>().Select(t => string.Concat(t.Runs.Select(r => r.Text))).FirstOrDefault(t => t.EndsWith("P:", StringComparison.Ordinal) || t.EndsWith("(P:)", StringComparison.Ordinal)) ?? string.Empty;
                    var now = name == facts.Title ? int.MaxValue : name.Replace("…", string.Empty, StringComparison.Ordinal).Length;
                    var drawn = face.Parts.Any(p => p is MeterTrack);
                    Assert.True(now >= letters, $"{width}x{height}: \"{name}\" after \"{before}\"");
                    Assert.True(drawn || !track, $"{width}x{height}: no bar after one");
                    (letters, track, before) = (now, drawn, name);
                }
            }
        }
    }

    /// <summary>Only a name that needs the room stands nearer to the edge.</summary>
    [Fact]
    public void S21454_a_name_that_is_whole_keeps_the_usual_inset()
    {
        static double Left(MeterFacts facts, double width) => MeterLayout.Fit(facts, new MeterRoom(width, 200, 0), Segoe).Parts.OfType<MeterText>().Min(t => t.Box.X);
        Assert.Equal(8, Left(Facts(System, Pc), 90));
        Assert.Equal(4, Left(Facts(System, Pc), 80));
        Assert.Equal(4, Left(Facts(new DriveEntry("P:\\", VolumeKind.Network, DriveState.Ready, string.Empty, "NTFS", 3726 * Gb, 1201 * Gb, @"\\nas\photographs"), Pc), 90));
    }

    /// <summary>Three lines in a low card: as much room over them as under them.</summary>
    [Fact]
    public void S21454_three_lines_in_a_low_card_stand_in_its_middle()
    {
        for (var height = 60; height < 68; height++)
        {
            var lines = MeterLayout.Fit(Facts(System, Pc), new MeterRoom(130, height, 0), Segoe).Parts.OfType<MeterText>().Select(t => t.Box).ToList();
            Assert.Equal(3, lines.Count);
            Assert.InRange(height - lines.Max(b => b.Y + b.Height) - lines.Min(b => b.Y), 0, 1);
        }
    }

    /// <summary>The title bar of the natural card: 300 less its insets.</summary>
    [Fact]
    public void S21454_the_title_bar_cuts_the_name_and_keeps_the_letter()
    {
        var facts = Facts(new DriveEntry("P:\\", VolumeKind.Network, DriveState.Ready, string.Empty, "NTFS", 3726 * Gb, 1201 * Gb, @"\\archive-server\photographs and recordings"), Pc);
        string? In(double room) => MeterNames.Fit([facts.Title, .. facts.ShortTitles], room, t => Segoe(t, MeterStep.BodyStrong));
        Assert.StartsWith("photographs and rec", In(276), StringComparison.Ordinal);
        Assert.EndsWith("… (P:)", In(276), StringComparison.Ordinal);
        Assert.EndsWith("… (P:)", In(76), StringComparison.Ordinal);
        Assert.Equal("P:", In(40));
    }

    /// <summary>A text's width near to Segoe UI Variable's; <see cref="HeroFit"/> reckons every letter wide.</summary>
    private static double Segoe(string text, MeterStep step)
        => text.Sum(c => char.IsDigit(c) ? 0.54 : "fijlrt ,.:()\\".Contains(c, StringComparison.Ordinal) ? 0.32 : 0.6) * MeterSteps.Of(step).FontSize;

    [Fact]
    public void S21454_under_its_free_space_a_share_always_says_whose_it_is()
        => Assert.Equal(["45% free", "free"], Facts(System, Pc).ShortLeadContexts.Select(c => c.Text));

    /// <summary>A card and the next larger one never say the two sides of one share: "55%", then "45% free".</summary>
    [Fact]
    public void S21454_in_every_box_its_figure_is_what_is_free()
    {
        var facts = Facts(System, Pc);
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += 10)
            {
                foreach (var bar in width >= 100 && height >= 90 ? new[] { 0.0, 32 } : [0.0])
                {
                    var face = MeterLayout.Fit(facts, new MeterRoom(width, height, bar), static (text, step) => HeroFit.Ems(text) * MeterSteps.Of(step).FontSize);
                    var texts = face.Parts.OfType<MeterText>().Select(t => string.Concat(t.Runs.Select(r => r.Text))).ToList();
                    Assert.True(texts.Any(t => t.StartsWith("45", StringComparison.Ordinal) || t.StartsWith("419 GB", StringComparison.Ordinal)), $"{width}x{height}: {string.Join(" / ", texts)}");
                    Assert.DoesNotContain(texts, t => t.Contains("55", StringComparison.Ordinal));
                }
            }
        }

        // Rolled up too.
        Assert.All(MeterLayout.Overview(facts).Words, w => Assert.DoesNotContain("55", string.Concat(w.Select(r => r.Text)), StringComparison.Ordinal));
    }

    [Fact]
    public void S21454_a_new_card_is_the_meters() => Assert.Equal(new SizeDip(300, 130), ModuleCatalog.Of(new WidgetId("drive")).Sizing(new DriveConfig()).Natural);
}

/// <summary>What must hold of every card the meters' layout lays.</summary>
file static class MeterWalk
{
    public static void Holds(MeterFace face, double width, double height)
    {
        Assert.NotEmpty(face.Parts);
        for (var i = 0; i < face.Parts.Count; i++)
        {
            var (part, box) = (face.Parts[i], face.Parts[i].Box);
            var where = $"{part.GetType().Name} {box} in {width} x {height}";
            Assert.True(box is { X: >= 0, Y: >= 0 } && box.X + box.Width <= width + 0.5 && box.Y + box.Height <= height + 0.5, $"past the card: {where}");
            Assert.True(new[] { box.X, box.Y, box.Width, box.Height }.All(v => v == Math.Floor(v)), $"no whole DIPs: {where}");
            foreach (var other in face.Parts.Skip(i + 1).Select(p => p.Box))
            {
                Assert.False(
                    box.X < other.X + other.Width && other.X < box.X + box.Width && box.Y < other.Y + other.Height && other.Y < box.Y + box.Height,
                    $"on another part {other}: {where}");
            }
        }
    }

    /// <summary>[S-20956] The same parts on the same steps at the same heights, whatever the live values are.</summary>
    public static void KeepsItsForm(MeterRuler ruler, params MeterFacts[] states)
    {
        static string Form(MeterFace face) => string.Join(" | ", face.Parts.Select(p => $"{p.GetType().Name} {p.Box.Y} {p.Box.Height} {(p is MeterText t ? $"{t.Runs[0].Step} {t.AtEnd}" : p is MeterLines l ? string.Join(", ", l.Rows.Select(r => r.Fact.Name)) : string.Empty)}"));
        for (var width = 20; width <= 800; width += 10)
        {
            for (var height = 20; height <= 800; height += height < 160 ? 10 : 40)
            {
                double bar = width >= 100 && height >= 90 ? 32 : 0;
                string[] forms = [.. states.Select(s => Form(MeterLayout.Fit(s, new MeterRoom(width, height, bar), ruler)))];
                Assert.All(forms, f => Assert.True(f == forms[0], $"{width}x{height}: {forms[0]} became {f}"));
            }
        }
    }

    /// <summary>What each said thing is known by, over every box from 20 to 800, the title bar standing from 100 x 90: a box that contains another never says less.</summary>
    public static void NeverSaysLess(MeterFacts facts, MeterRuler ruler, params (string Thing, string[] Any)[] things)
    {
        const int Step = 10;
        var said = new Dictionary<(int, int), bool[]>();
        var lost = new List<string>();
        for (var width = 20; width <= 800; width += Step)
        {
            for (var height = 20; height <= 800; height += Step)
            {
                double bar = width >= 100 && height >= 90 ? 32 : 0;
                var face = MeterLayout.Fit(facts, new MeterRoom(width, height, bar), ruler);
                string[] texts =
                [
                    bar > 0 ? facts.Title : string.Empty,
                    .. face.Parts.OfType<MeterText>().Select(t => string.Concat(t.Runs.Select(r => r.Text))),
                    .. face.Parts.OfType<MeterLines>().SelectMany(l => l.Rows).Select(r => r.Fact.Name),
                    face.Parts.Any(p => p is MeterTrack or MeterGraph) ? "(picture)" : string.Empty,
                ];
                bool[] now = [.. things.Select(t => t.Any.Any(a => texts.Any(x => x.Contains(a, StringComparison.Ordinal))))];
                said[(width, height)] = now;
                foreach (var smaller in new[] { (width - Step, height), (width, height - Step) })
                {
                    if (said.TryGetValue(smaller, out var before))
                    {
                        lost.AddRange(things.Where((_, i) => before[i] && !now[i]).Select(t => $"{t.Thing}: {smaller.Item1}x{smaller.Item2} says it, {width}x{height} does not"));
                    }
                }
            }
        }

        Assert.True(lost.Count == 0, $"{lost.Count} lost: {string.Join("; ", lost.Take(12))}");
    }
}
