using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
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

    private static MeterFacts Facts(DriveEntry? drive) => DriveFacts.Of(Locale.En, DriveAnswer.Of(Locale.En, OneDriveKinds.Drive, drive));

    private static string Said(IEnumerable<MeterWord>? words) => string.Concat((words ?? []).Select(w => w.Value + w.Unit));

    [Fact]
    public void S21454_what_is_used_leads_and_fills_the_card()
    {
        var facts = Facts(System);
        Assert.Equal(("System (C:)", "C:"), (facts.Title, facts.ShortTitles[0]));
        Assert.Equal(("55%", "used", "419 GB free"), (Said([facts.Figure]), facts.ShareName, facts.Contexts[0].Text));
        Assert.True(facts.Level);
        Assert.Equal(512 / 931.0, facts.Share!.Value, 3);
        Assert.Null(facts.Plot);
        Assert.Equal(ColourRole.TextPrimary, facts.Role);
        Assert.Equal(ColourRole.Critical, Facts(Pc[2]).Role);
    }

    [Fact]
    public void S21454_a_drive_without_figures_says_why_alone()
    {
        var gone = Facts(new DriveEntry("Z:\\", VolumeKind.Network, DriveState.Disconnected, Share: @"\\nas\media"));
        Assert.True(gone.Bare);
        Assert.Equal(("--", "Disconnected network drive"), (gone.Figure.Value, gone.Contexts[0].Text));
        Assert.Null(gone.Share);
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

    /// <summary>[S-20959] A share's whole path pushes out neither the figure nor the reason.</summary>
    [Fact]
    public void S21454_a_long_name_is_cut_and_the_figure_is_held()
    {
        const string Share = @"\\archive-server\photographs and recordings";
        MeterWalk.Keeps(Facts(new DriveEntry("P:\\", VolumeKind.Network, DriveState.Ready, string.Empty, "NTFS", 3726 * Gb, 1201 * Gb, Share)), ("the share used", ["68"]));
        MeterWalk.Keeps(Facts(new DriveEntry("P:\\", VolumeKind.Network, DriveState.Disconnected, Share: Share)), ("nothing", ["--"]));
    }

    [Fact]
    public void S21454_its_form_never_follows_what_is_free()
    {
        static MeterFacts At(ulong free) => Facts(System with { Free = free });
        MeterWalk.OneForm(text => text.Any(char.IsDigit) ? "#" : text, At(419 * Gb), At(6 * Gb), At(Gb / 2), At(930 * Gb));
    }

    /// <summary>The title bar of the natural card: 300 less its insets.</summary>
    [Fact]
    public void S21454_the_title_bar_cuts_the_name_and_keeps_the_letter()
    {
        var facts = Facts(new DriveEntry("P:\\", VolumeKind.Network, DriveState.Ready, string.Empty, "NTFS", 3726 * Gb, 1201 * Gb, @"\\archive-server\photographs and recordings"));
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
    public void S21454_a_new_card_is_the_slim_bar_s() => Assert.Equal(new SizeDip(300, 60), ModuleCatalog.Of(new WidgetId("drive")).Sizing(new DriveConfig()).Natural);
}
