using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Readings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21967] A series' last hour as a card's graph, and what the programs that use a thing are called.</summary>
public sealed class FactHistoriesTests
{
    private static MeterSpan After(int seconds)
    {
        var track = new MeterSpanTrack(MeterTiming.MaxSpanSeconds, 1);
        track.Take([.. Enumerable.Range(0, seconds).Select(i => i == seconds / 2 ? 0.74 : 0.3)], seconds);
        return track.Read();
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21967_the_label_claims_no_more_than_there_are_readings_of(Locale locale)
    {
        Assert.Equal("CPU load, last hour", FactHistories.Label(Locale.En, "CPU load", After(3600)));
        Assert.EndsWith(Formatting.Duration(locale, After(720).Filled), FactHistories.Label(locale, "CPU load", After(720)), StringComparison.Ordinal);
        Assert.EndsWith(Formatting.Duration(locale, TimeSpan.FromMinutes(1)), FactHistories.Label(locale, "CPU load", After(5)), StringComparison.Ordinal);
    }

    [Fact]
    public void S21967_a_series_with_nothing_read_is_no_graph_and_one_read_says_its_highest()
    {
        Assert.Null(FactHistories.Of(null, "CPU load", 1, v => $"{v}"));
        Assert.Null(FactHistories.Of(MeterSpan.Empty, "CPU load", 1, v => $"{v}"));
        Assert.Equal("Peak 74 %", FactHistories.Of(After(3600), "CPU load", 1, v => $"{v * 100:0} %")!.Peak!.Ways[0]);
    }

    [Fact]
    public void S21966_a_program_is_called_what_it_calls_itself_and_windows_own_what_they_do()
    {
        Assert.Equal(("Blender", null), MeterPrograms.Names(Locale.En, "blender.exe", "Blender", 1));
        Assert.Equal(("tool", null), MeterPrograms.Names(Locale.En, "tool.exe", "Microsoft® Windows® Operating System", 1));
        Assert.Equal(("Desktop Window Manager", "Desktop"), MeterPrograms.Names(Locale.En, "dwm.exe", null, 1));
        Assert.Equal(("Windows services (12)", "Services (12)"), MeterPrograms.Names(Locale.En, "svchost.exe", null, 12));
    }
}
