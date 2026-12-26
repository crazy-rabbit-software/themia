using Themia.App.Services;
using Themia.App.Widgets.Meters;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Widget.Memory.Tests;

/// <summary>[S-1130] The memory reading's facts, its size and what it reads.</summary>
public sealed class MemoryTests
{
    private const ulong Gb = 1UL << 30;

    private static MeterSpan Track(IReadOnlyList<double> values)
    {
        var track = new MeterSpanTrack(MeterTiming.Automatic, 1);
        track.Take([.. values], values.Count);
        return track.Read();
    }

    private static MeterFacts Say(MeterSpan span, MemorySnapshot? memory)
        => MemoryMeter.Say(Locale.En, new MeterReading(0.52, "52%", true), span, memory);

    [Fact]
    public void S1130_it_leads_with_the_share_in_use_and_says_what_is_free_under_it()
    {
        var facts = Say(MeterSpan.Empty, new MemorySnapshot(32 * Gb, 15 * Gb));
        Assert.Equal(("52", "%", "used"), (facts.Figure.Value, facts.Figure.Unit, facts.ShareName));
        Assert.Equal(["15 GB free"], facts.Contexts.Select(c => c.Text));
    }

    [Fact]
    public void S1130_without_the_snapshot_the_share_stands_alone()
    {
        var facts = Say(MeterSpan.Empty, new MemorySnapshot(0, 0));
        Assert.Equal("52", facts.Figure.Value);
        Assert.Empty(facts.Contexts);
    }

    [Fact]
    public void S1130_a_peak_now_is_the_highest_and_an_older_one_a_figure()
    {
        double[] rising = [.. Enumerable.Range(0, 3600).Select(i => 0.3 + (0.22 * i / 3600))];
        Assert.Equal("Highest in the last hour", Say(Track(rising), null).Hover);
        Assert.StartsWith("Peak 52% in the last hour", Say(Track([.. rising.Reverse()]), null).Hover, StringComparison.Ordinal);
    }

    [Fact]
    public void S1130_it_is_one_design_under_a_title_bar()
    {
        var sizing = ModuleCatalog.Of(new WidgetId("memory")).Sizing(new MemoryConfig());
        Assert.Empty(sizing.Problems());
        Assert.Equal((300d, 130d), (sizing.Natural.Width, sizing.Natural.Height));
        Assert.True(WidgetStyles.Offers(new WidgetId("memory")));
        Assert.DoesNotContain(FeedKey.Create(SystemSource.Performance), SystemInterests.For(new MemoryConfig(), @"C:\").Feeds);
    }
}
