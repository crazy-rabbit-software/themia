using Themia.Core.Model;
using Themia.App.Widgets.Meters;
using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Disk.Tests;

/// <summary>[S-21414]..[S-21417] What the disk widgets say of a drive, as the system meters' facts.</summary>
public sealed class DiskCardTests
{
    private const double Mb = 1024 * 1024;

    /// <summary>An hour at one rate with one burst <paramref name="ago"/> seconds before now, ending in <paramref name="now"/>.</summary>
    private static MeterSpan Hour(double steady, double burst, int ago, double now)
    {
        var values = Enumerable.Repeat(steady, 3600).ToArray();
        values[^(ago + 1)] = burst;
        values[^1] = now;
        var track = new MeterSpanTrack(MeterTiming.Automatic, 1);
        track.Take(values, values.Length);
        return track.Read();
    }

    private static DiskShown Busy(string? letter = "C:") => new(letter, letter is null ? "All drives" : "System", new DiskRates(12.6 * Mb, 3.1 * Mb), Hour(3 * Mb, 83 * Mb, 2940, 12.6 * Mb), Hour(Mb, 24 * Mb, 600, 3.1 * Mb));

    private static MeterFacts Card(DiskRole role, DiskShown shown) => DiskCard.Of(Locale.En, role, shown);

    [Fact]
    public void S21414_both_directions_stand_apart_and_no_sum_is_said_anywhere()
    {
        var card = Card(DiskRole.Both, Busy());
        Assert.Equal("Disk (C:)", card.Title);
        Assert.Equal([("Read", "R", "13"), ("Write", "W", "3.1")], card.Directions.Select(d => (d.Name, d.Mark, d.Figure.Value)));
        Assert.Equal("Read, peak 83 MB/s in the last hour", card.Directions[0].Hover);
        Assert.Equal("Write, peak 24 MB/s in the last hour", card.Directions[1].Hover);
        Assert.DoesNotContain("16 MB/s", card.Tooltip, StringComparison.Ordinal);
    }

    [Fact]
    public void S21414_each_direction_has_its_own_graph_scale_and_peak()
    {
        var both = Card(DiskRole.Both, Busy()).Directions;
        Assert.Equal((83 * Mb, 24 * Mb), (both[0].Plot!.Span.Highest, both[1].Plot!.Span.Highest));
        Assert.All(both, d => Assert.Null(d.Plot!.Top));
    }

    [Theory]
    [InlineData(DiskRole.Read, "Disk read (C:)", "Read (C:)", "13", "10.6 GB in the last hour", "Peak 83 MB/s in the last hour")]
    [InlineData(DiskRole.Write, "Disk write (C:)", "Write (C:)", "3.1", "3.5 GB in the last hour", "Peak 24 MB/s in the last hour")]
    public void S21414_one_direction_leads_with_its_rate(
        object role, string title, string brief, string figure, string context, string aside)
    {
        var card = Card((DiskRole)role, Busy());
        Assert.Equal((title, brief, figure), (card.Title, card.ShortTitles[0], card.Figure.Value));
        Assert.Empty(card.Directions);
        Assert.Equal((context, aside), (card.Contexts[0].Text, card.Hover));
    }

    [Fact]
    public void S21415_every_drive_together_is_disk()
    {
        var card = Card(DiskRole.Both, Busy(null));
        Assert.Equal("Disk", card.Title);
        Assert.Equal(("Disk write", "Write"), (Card(DiskRole.Write, Busy(null)).Title, Card(DiskRole.Write, Busy(null)).ShortTitles[0]));
    }

    [Fact]
    public void S21414_a_direction_at_rest_says_for_how_long_in_place_of_the_amount()
    {
        var values = Enumerable.Repeat(Mb, 3600).ToArray();
        Array.Fill(values, 0, 3600 - 200, 200);
        var track = new MeterSpanTrack(MeterTiming.Automatic, 1);
        track.Take(values, values.Length);
        var card = Card(DiskRole.Read, Busy() with { Now = new DiskRates(0, Mb), Read = track.Read() });
        Assert.Equal(("0", "Quiet for 3m", "Quiet"), (card.Figure.Value, card.Instead[0].Text, card.Instead[^1].Text));
    }

    [Theory]
    [InlineData(DiskRole.Both)]
    [InlineData(DiskRole.Read)]
    [InlineData(DiskRole.Write)]
    public void S21414_the_card_is_laid_alike_whatever_the_rates_are_now(object role)
    {
        // A drive that starts to work must not change what its card says: every live figure is held at the widest it can be.
        static string Held(MeterFacts card) => string.Join('|', card.Directions.Select(d => d.Figure).Append(card.Figure).Select(f => f.Held + f.HeldUnit)
            .Concat(card.Contexts.Select(c => c.Held)));
        Assert.Equal(
            Held(Card((DiskRole)role, Busy())),
            Held(Card((DiskRole)role, Busy() with { Now = new DiskRates(888 * Mb, 0), Read = Hour(90 * Mb, 888 * Mb, 5, 888 * Mb), Write = Hour(0, 300_000, 5, 0) })));
    }

    [Theory]
    [InlineData(DiskRole.Both)]
    [InlineData(DiskRole.Read)]
    [InlineData(DiskRole.Write)]
    public void S21414_an_amount_under_the_figure_never_stands_without_its_span(object role)
    {
        var card = Card((DiskRole)role, Busy());
        foreach (var (width, height, hidden, gauge) in MeterWalk.Boxes())
        {
            var said = MeterWalk.Fit(card, width, height, hidden, gauge).Parts.OfType<MeterText>().Select(MeterWalk.Said);
            Assert.All(said.Where(t => t.Contains(" GB", StringComparison.Ordinal)), t => Assert.True(t.Contains("last hour", StringComparison.Ordinal) || t.EndsWith(" in 1h", StringComparison.Ordinal), $"{width}x{height}: {t}"));
        }

        MeterWalk.Keeps(card, ("the rate", ["13", "3.1"]));
    }

    [Fact]
    public void S21416_a_murmur_stays_a_line_at_the_foot()
        => Assert.Equal(DiskRules.ChartFloor, Card(DiskRole.Read, Busy()).Plot!.Floor);

    [Theory]
    [InlineData(DiskRole.Both)]
    [InlineData(DiskRole.Read)]
    [InlineData(DiskRole.Write)]
    public void S21417_without_a_rate_the_card_keeps_its_name_and_says_why_and_draws_nothing_else(object role)
    {
        var waiting = Card((DiskRole)role, new DiskShown("C:", "System", null, MeterSpan.Empty, MeterSpan.Empty));
        Assert.True(waiting.Bare);
        Assert.Equal(("--", "Reading…"), (waiting.Figure.Value, Assert.Single(waiting.Contexts).Text));
        Assert.Empty(waiting.Directions);
        Assert.Null(waiting.Plot);

        var gone = Card((DiskRole)role, new DiskShown("E:", string.Empty, null, MeterSpan.Empty, MeterSpan.Empty) { Reason = "Drive E: is not answering" });
        Assert.Equal("Drive E: is not answering", Assert.Single(gone.Contexts).Text);
        Assert.Contains("(E:)", gone.Title, StringComparison.Ordinal);
    }

    [Fact]
    public void S15166_the_reads_are_the_total_less_the_writes_and_a_point_without_its_writes_is_a_gap()
    {
        var point = new SeriesPoint(4_000_000, 1_000_000);
        Assert.Equal((3_000_000d, 1_000_000d), (DiskCard.RateIn(DiskRole.Read, point), DiskCard.RateIn(DiskRole.Write, point)));

        // Counters read a moment apart may give more writes than the total: nothing was read then, never less.
        Assert.Equal(0, DiskCard.RateIn(DiskRole.Read, new SeriesPoint(1_000_000, 1_500_000)));
        Assert.True(double.IsNaN(DiskCard.RateIn(DiskRole.Read, new SeriesPoint(4_000_000))));
        Assert.True(double.IsNaN(DiskCard.RateIn(DiskRole.Write, new SeriesPoint(4_000_000))));
    }

    [Fact]
    public void S24833_a_drives_operations_are_its_own_all_drives_their_sum_and_none_counted_is_no_zero()
    {
        var read = new DiskActivity(new Dictionary<string, DiskRates>(), new Dictionary<string, DiskRates> { ["C:"] = new(1200.4, 34), ["D:"] = new(10, 0) });
        string? Said(string key, DiskScope scope, DiskActivity? activity) => DiskOperations.Of(Locale.En, key, activity, scope, "C:\\")?.Figures[0].Text;
        Assert.Equal(("1,234", "1,200", "34"), (Said("iops", DiskScope.OneDrive, read), Said("readIops", DiskScope.OneDrive, read), Said("writeIops", DiskScope.OneDrive, read)));
        Assert.Equal("1,244", Said("iops", DiskScope.AllDrives, read));
        Assert.Null(Said("iops", DiskScope.OneDrive, read with { Operations = null }));
        Assert.Null(Said("iops", DiskScope.OneDrive, null));
    }

    [Fact]
    public void S21415_a_drive_is_labelled_as_windows_names_it()
    {
        var snapshot = new DiskSnapshot(
            [new("C:\\", "System", false), new("D:\\", "Data", false), new("E:\\", string.Empty, true), new("F:\\", "Unread", false)],
            new DiskActivity(new Dictionary<string, DiskRates> { ["C:"] = new(1, 2), ["E:"] = new(5, 6), ["D:"] = new(3, 4) }));
        Assert.Equal(("System", "All drives", ""), (DiskCard.Label(Locale.En, "C:", snapshot), DiskCard.Label(Locale.En, null, snapshot), DiskCard.Label(Locale.En, "Z:", snapshot)));
    }
}
