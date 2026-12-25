using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.RecycleBin.Tests;

/// <summary>[S-21692] What the bin's card says: how much, how many, and how much of what Windows allows it that is.</summary>
public sealed class BinFactsTests
{
    private const long Gb = 1L << 30;

    private static MeterFacts Of(long items, long bytes, long? allowed) => BinFacts.Of(Locale.En, new RecycleBinState(items, bytes, allowed));

    [Fact]
    public void S21692_it_says_the_size_and_the_count_and_fills_its_bar_by_what_it_may_hold()
    {
        var facts = Of(37, 1_288_490_189, 5 * Gb);

        Assert.Equal(("Recycle Bin", "1.2", " GB", "37 items"), (facts.Title, facts.Figure.Value, facts.Figure.Unit, facts.Detail!.Value));
        Assert.Equal(["Bin"], facts.ShortTitles);
        Assert.Equal(0.24, facts.Share!.Value, 2);
        Assert.True(facts.Level && facts.Regions.Count == 3);
        Assert.Equal("1 item", Of(1, Gb, null).Detail!.Value);
    }

    [Theory]
    [InlineData(0.24, ColourRole.TextPrimary)]
    [InlineData(0.8, ColourRole.Caution)]
    [InlineData(0.95, ColourRole.Critical)]
    [InlineData(2.0, ColourRole.Critical)]
    public void S21692_the_size_warns_as_the_bar_s_regions_do(double full, ColourRole role)
    {
        var facts = Of(9, (long)(full * 10 * Gb), 10 * Gb);
        Assert.Equal((role, Math.Min(1, full)), (facts.Role, Math.Round(facts.Share!.Value, 6)));
    }

    [Fact]
    public void S21692_an_empty_bin_says_so_and_never_0_B()
    {
        var facts = Of(0, 0, 5 * Gb);
        Assert.Equal(("Empty", string.Empty, null, 0d), (facts.Figure.Value, facts.Figure.Unit, facts.Detail, facts.Share!.Value));
        Assert.False(facts.Bare);
    }

    [Fact]
    public void S21692_before_the_first_answer_it_is_counting_and_without_a_limit_it_has_no_bar()
    {
        var counting = BinFacts.Of(Locale.En, null);
        Assert.Equal((true, "Counting…"), (counting.Bare, counting.Contexts[0].Text));

        var unlimited = Of(37, Gb, null);
        Assert.Equal((null, false, "1.0"), (unlimited.Share, unlimited.Bare, unlimited.Figure.Value));
    }

    [Fact]
    public void S21692_the_count_leaves_the_title_bar_before_the_size_does()
    {
        var (words, brief) = MeterLayout.Overview(Of(37, 1_288_490_189, 5 * Gb));
        Assert.Equal(["37 items   1.2 GB", "1.2 GB"], words.Select(w => string.Concat(w.Select(r => r.Text))));
        Assert.Equal(0, brief);
    }
}
