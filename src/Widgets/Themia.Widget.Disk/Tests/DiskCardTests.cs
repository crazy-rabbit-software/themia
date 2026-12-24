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
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 42, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 23)));

    /// <summary>An hour at one rate with one burst <paramref name="ago"/> seconds before now, ending in <paramref name="now"/>.</summary>
    private static MeterSpan Hour(double steady, double burst, int ago, double now)
    {
        var values = Enumerable.Repeat(steady, 3600).ToArray();
        values[^(ago + 1)] = burst;
        values[^1] = now;
        var track = new MeterSpanTrack(3600, 1);
        track.Take(values, values.Length);
        return track.Read();
    }

    private static DiskShown Busy(string? letter = "C:") => new(letter, letter is null ? "All drives" : "System", new DiskRates(12.6 * Mb, 3.1 * Mb), Hour(3 * Mb, 83 * Mb, 2940, 12.6 * Mb), Hour(Mb, 24 * Mb, 600, 3.1 * Mb))
    {
        Others = [new("Data (D:)", new DiskRates(0, 5 * Mb))],
    };

    private static MeterFacts Card(DiskRole role, DiskShown shown) => DiskCard.Of(Locale.En, role, shown, Now);

    private static IEnumerable<(string Name, string Value)> Said(IEnumerable<MeterRow> rows) => rows.Select(r => (r.Fact.Name, r.Fact.Values[0].Text));

    [Fact]
    public void S21414_both_directions_stand_apart_and_no_sum_is_said_anywhere()
    {
        var card = Card(DiskRole.Both, Busy());
        Assert.Equal(("Disk (C:)", "Other drives"), (card.Title, card.OthersTitle));
        Assert.Equal([("Read", "R", "13"), ("Write", "W", "3.1")], card.Directions.Select(d => (d.Name, d.Mark, d.Figure.Value)));
        Assert.Equal("Read, peak 83 MB/s in the last hour", card.Directions[0].Contexts[0].Text);
        Assert.Equal("Write, peak 24 MB/s in the last hour", card.Directions[1].Contexts[0].Text);
        Assert.DoesNotContain("16 MB/s", card.Tooltip, StringComparison.Ordinal);
    }

    [Fact]
    public void S21414_each_direction_has_its_own_graph_scale_peak_average_and_amount()
    {
        var both = Card(DiskRole.Both, Busy()).Directions;
        Assert.Equal((83 * Mb, 24 * Mb), (both[0].Plot!.Span.Highest, both[1].Plot!.Span.Highest));
        Assert.All(both, d => Assert.Null(d.Plot!.Top));
        Assert.Equal("Peak at " + LocaleFormat.Time(Locale.En, new TimeOnly(9, 53)), both[0].PeakAt.Text);
        Assert.Equal("Peak at " + LocaleFormat.Time(Locale.En, new TimeOnly(10, 32)), both[1].PeakAt.Text);
        Assert.Equal([("Read", "10.6 GB"), ("Average", "3.0 MB/s")], Said(both[0].Rows));
        Assert.Equal([("Written", "3.5 GB"), ("Average", "1.0 MB/s")], Said(both[1].Rows));
    }

    [Theory]
    [InlineData(DiskRole.Read, "Disk read (C:)", "Read (C:)", "13", "10.6 GB read in the last hour", "Peak 83 MB/s in the last hour", "Writing now", "3.1 MB/s", "Data (D:), reading now", "0 MB/s")]
    [InlineData(DiskRole.Write, "Disk write (C:)", "Write (C:)", "3.1", "3.5 GB written in the last hour", "Peak 24 MB/s in the last hour", "Reading now", "13 MB/s", "Data (D:), writing now", "5.0 MB/s")]
    public void S21414_one_direction_leads_with_its_rate_and_says_the_other_as_a_row(
        object role, string title, string brief, string figure, string context, string aside, string other, string rate, string drive, string its)
    {
        var card = Card((DiskRole)role, Busy());
        Assert.Equal((title, brief, figure), (card.Title, card.ShortTitles[0], card.Figure.Value));
        Assert.Empty(card.Directions);
        Assert.Equal((context, aside), (card.Contexts[0].Text, card.Asides[0].Text));
        Assert.Equal([(other, rate), (drive, its)], Said(card.Rows).Skip(1));
        Assert.Equal("Data (D:)", Assert.Single(card.Rows[^1].Fact.Shorter));
    }

    /// <summary>[S-20956] What was moved is never said in fewer words in a larger card: the peak waits until both are whole.</summary>
    [Fact]
    public void S21414_the_amount_never_loses_its_words_to_the_peak()
    {
        foreach (var role in new[] { DiskRole.Read, DiskRole.Write })
        {
            foreach (var seconds in new[] { 60, 3600 })
            {
                var track = new MeterSpanTrack(seconds, 1);
                track.Take([.. Enumerable.Range(0, seconds).Select(i => i == seconds / 2 ? 24 * Mb : 3 * Mb)], seconds);
                var card = Card(role, Busy() with { Read = track.Read(), Write = track.Read() });
                var amount = card.Contexts.Select(c => c.Text).ToList();
                int Rung(double width, double height)
                {
                    var said = MeterWalk.Fit(card, width, height).Parts.OfType<MeterText>().Select(t => string.Concat(t.Runs.Select(r => r.Text))).ToList();
                    var rung = amount.FindIndex(said.Contains);
                    return rung < 0 ? amount.Count : rung;
                }

                for (var width = 110.0; width <= 420; width += 2)
                {
                    foreach (var (height, taller) in new[] { (100.0, 110.0), (110, 130), (130, 130) })
                    {
                        var here = Rung(width, height);
                        Assert.True(Rung(width, taller) <= here && Rung(width + 2, height) <= here, $"{role} {seconds} s {width}x{height}: {here}, taller {Rung(width, taller)}, wider {Rung(width + 2, height)}");
                    }
                }
            }
        }
    }

    [Fact]
    public void S21415_every_drive_together_is_disk_and_lists_each_drive()
    {
        var card = Card(DiskRole.Both, Busy(null));
        Assert.Equal(("Disk", "By drive"), (card.Title, card.OthersTitle));
        Assert.Equal([("Data (D:)", "0 MB/s")], Said(card.Directions[0].Others));
        Assert.Equal([("Data (D:)", "5.0 MB/s")], Said(card.Directions[1].Others));
        Assert.Equal(("Disk write", "Write"), (Card(DiskRole.Write, Busy(null)).Title, Card(DiskRole.Write, Busy(null)).ShortTitles[0]));
    }

    [Fact]
    public void S21414_a_direction_at_rest_says_for_how_long_in_place_of_the_amount()
    {
        var values = Enumerable.Repeat(Mb, 3600).ToArray();
        Array.Fill(values, 0, 3600 - 200, 200);
        var track = new MeterSpanTrack(3600, 1);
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
            .Concat(card.Rows.Concat(card.Directions.SelectMany(d => d.Rows.Concat(d.Others))).Select(r => r.Held))
            .Concat(card.Contexts.Concat(card.Asides).Concat(card.Directions.SelectMany(d => d.Contexts)).Select(c => c.Held)));
        Assert.Equal(
            Held(Card((DiskRole)role, Busy())),
            Held(Card((DiskRole)role, Busy() with { Now = new DiskRates(888 * Mb, 0), Read = Hour(90 * Mb, 888 * Mb, 5, 888 * Mb), Write = Hour(0, 300_000, 5, 0), Others = [new("Data (D:)", new DiskRates(777 * Mb, 12))] })));
    }

    [Theory]
    [InlineData(DiskRole.Both)]
    [InlineData(DiskRole.Read)]
    [InlineData(DiskRole.Write)]
    public void S21414_an_amount_never_stands_without_its_span_and_a_larger_card_says_all_a_smaller_one_does(object role)
    {
        var card = Card((DiskRole)role, Busy());
        foreach (var hidden in new[] { false, true })
        {
            for (var width = 20.0; width <= 800; width += 10)
            {
                for (var height = 20.0; height <= 800; height += 10)
                {
                    var parts = MeterWalk.Fit(card, width, height, hidden).Parts;
                    var said = parts.OfType<MeterText>().Select(t => string.Concat(t.Runs.Select(r => r.Text)))
                        .Concat(parts.OfType<MeterLines>().SelectMany(l => l.Rows).Select(r => r.Fact.Values[0].Text)).ToList();
                    var spanned = said.Contains("Last hour");
                    Assert.All(said.Where(t => t.Contains(" GB", StringComparison.Ordinal)), t => Assert.True(spanned || OfTheHour(t), $"{width}x{height}: {t}"));

                    // A peak is the peak of the graph beside it.
                    Assert.All(said.Where(t => t.Contains("eak ", StringComparison.Ordinal)), t => Assert.True(spanned || OfTheHour(t) || parts.Any(p => p is MeterGraph), $"{width}x{height}: {t}"));
                }
            }
        }

        MeterWalk.NeverLess(card, ("the rate", ["13", "3.1"]), ("the amount", [" GB"]), ("the peak", ["eak "]), ("the average", ["Average"]), ("the other drive", ["Data (D:)"]), ("the span", ["ast hour", " in 1h"]));

        static bool OfTheHour(string text) => text.Contains("last hour", StringComparison.Ordinal) || text.EndsWith(" in 1h", StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(DiskRole.Read, "10.6 GB read in 1h", "10.6 GB in 1h")]
    [InlineData(DiskRole.Write, "3.5 GB written in 1h", "3.5 GB in 1h")]
    public void S21414_in_less_room_the_amount_keeps_its_span_and_loses_its_verb(object role, string brief, string least)
        => Assert.Equal([brief, least], Card((DiskRole)role, Busy()).Contexts.Skip(1).Take(2).Select(c => c.Text));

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
    public void S21415_the_others_are_the_drives_windows_lists_and_the_counters_read_but_its_own_in_windows_order()
    {
        var snapshot = new DiskSnapshot(
            [new("C:\\", "System", false), new("D:\\", "Data", false), new("E:\\", string.Empty, true), new("F:\\", "Unread", false)],
            new DiskActivity(new Dictionary<string, DiskRates> { ["C:"] = new(1, 2), ["E:"] = new(5, 6), ["D:"] = new(3, 4) }));
        Assert.Equal(["Data (D:)", "USB Drive (E:)"], DiskCard.Others(Locale.En, "C:", snapshot).Select(o => o.Name));
        Assert.Equal(new DiskRates(3, 4), DiskCard.Others(Locale.En, "C:", snapshot)[0].Rates);
        Assert.Equal(3, DiskCard.Others(Locale.En, null, snapshot).Count);
        Assert.Empty(DiskCard.Others(Locale.En, "C:", null));
        Assert.Equal(("System", "All drives", ""), (DiskCard.Label(Locale.En, "C:", snapshot), DiskCard.Label(Locale.En, null, snapshot), DiskCard.Label(Locale.En, "Z:", snapshot)));
    }
}
