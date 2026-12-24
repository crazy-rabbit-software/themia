using System.Text.RegularExpressions;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-22452] A sample picture never shows this PC's clock. The two pieces that hold its moment need a dispatcher, so their
/// wiring is read from the source: the render's ticker stands still, and a system reading's moment is the hub's.
/// </summary>
public sealed partial class SampleMomentTests
{
    [GeneratedRegex(@"DateTime(Offset)?\s*\.\s*(Utc)?(Now|Today)\b")]
    private static partial Regex Clock();

    [GeneratedRegex(@":\s*(SystemMetricPart|MeterSource)\b")]
    private static partial Regex SystemReading();

    private static string Code(string fileName) => File.ReadAllText(RepoFiles.Source(fileName));

    /// <summary>[S-22452] The sample machine and the first preview state hold the render's ticker, before anything is shown on it.</summary>
    [Fact]
    public void S22452_the_ticker_of_a_sample_picture_stands_still()
    {
        Assert.Contains("ticker.Still = true;", Code("RenderMachine.cs"), StringComparison.Ordinal);

        var render = Code("WidgetRender.cs");
        var held = render.IndexOf("harness.Ticker.Still = true;", StringComparison.Ordinal);
        var shown = render.IndexOf(".ShowPreviewStateAsync(", StringComparison.Ordinal);
        Assert.True(held >= 0 && held < shown, "a preview state is shown on a ticker that still ticks");
    }

    /// <summary>[S-22452] The widget gallery's cards are samples too: the page's one ticker is still from the start, for its hub and its cards alike.</summary>
    [Fact]
    public void S22452_the_widget_gallerys_samples_stand_still()
    {
        var gallery = Code("WidgetGalleryView.cs");
        Assert.Single(Regex.Matches(gallery, @"new Services\.Ticker\("));
        Assert.Contains("_ticker = new Services.Ticker(dispatcher) { Still = true };", gallery, StringComparison.Ordinal);
        Assert.DoesNotContain("_ticker.Still", gallery, StringComparison.Ordinal);
    }

    /// <summary>[S-22452] A still ticker neither wakes nor calls anyone when a pause ends: only a subscription's own first call is left.</summary>
    [Fact]
    public void S22452_a_still_ticker_calls_a_subscriber_once()
    {
        var ticker = Code("Ticker.cs");
        Assert.Contains("if (_still || _subscriptions.Count == 0)", ticker, StringComparison.Ordinal);
        Assert.Contains("if (_disposed || _paused || _still)", ticker, StringComparison.Ordinal);
        Assert.Matches(@"if \(!_still\)\s*\{\s*foreach \(var subscription in _subscriptions", ticker);
    }

    /// <summary>[S-22452] The sample PC's readings are of the sample day's moment.</summary>
    [Fact]
    public void S22452_the_sample_machine_reads_at_the_sample_moment()
        => Assert.Contains("override DateTimeOffset Now => SampleDay.Now;", Code("SampleMachine.cs"), StringComparison.Ordinal);

    /// <summary>
    /// [S-22452] What says a time from a system reading asks the hub for its moment. The listed files still read the clock:
    /// their cards say this PC's time in a sample picture.
    /// </summary>
    [Fact]
    public void S22452_a_system_reading_never_takes_its_moment_from_the_clock()
    {
        string[] still =
        [
            "src/Widgets/Themia.Widget.BatteryFacts/BatteryMetric.cs",
            "src/Widgets/Themia.Widget.CpuFacts/CpuMetric.cs",
            "src/Widgets/Themia.Widget.CpuFacts/Preview/CpuMetric.Preview.cs",
        ];

        var modules = RepoFiles.WidgetModules()
            .Select(m => RepoFiles.CSharp(m).ToList())
            .Where(files => files.Any(f => SystemReading().IsMatch(File.ReadAllText(f))))
            .ToList();
        Assert.True(modules.Count >= 12, "the meters and the system facts are not found any more");
        Assert.Empty(RepoFiles.AllowList(modules.SelectMany(files => files).Where(f => Clock().IsMatch(File.ReadAllText(f))), still));

        // The meters' shared feed: the clock only where there is no hub yet.
        var feed = Code("MeterFeed.cs").Replace("_host.System?.Now ?? DateTimeOffset.Now", string.Empty, StringComparison.Ordinal);
        Assert.DoesNotMatch(Clock(), feed);
    }
}
