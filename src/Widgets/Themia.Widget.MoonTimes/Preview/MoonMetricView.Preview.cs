using Themia.Sdk.Samples;

namespace Themia.Widget.MoonTimes;

/// <summary>Debug renders only ([S-1917]): <c>sample</c> is the sample (<see cref="ShowSampleAsync"/>); around the full moon of December 2026: the day before (<c>eve</c>), its
/// night (<c>late</c>), the day itself (<c>full</c>), a week and two weeks on.</summary>
internal sealed partial class MoonMetricView
{
    protected override IReadOnlyList<string> OwnPreviewStates { get; } = ["sample", "eve", "late", "full", "week", "fortnight"];

    protected override Task ShowOwnPreviewStateAsync(string state)
        => state switch
        {
            "sample" => ShowSampleAsync(),
            "eve" => ShowAsync(new DateOnly(2026, 12, 23), 10),
            "late" => ShowAsync(new DateOnly(2026, 12, 23), 22),
            "full" => ShowAsync(new DateOnly(2026, 12, 24), 12),
            "week" => ShowAsync(new DateOnly(2026, 12, 30), 10),
            "fortnight" => ShowAsync(new DateOnly(2027, 1, 6), 10),
            _ => Task.CompletedTask,
        };

    /// <summary>The sample's place at an hour of a fixed day, so the picture is the same whenever it is drawn.</summary>
    private async Task ShowAsync(DateOnly day, int hour)
    {
        await ShowSampleAsync();
        _now = SampleDay.At(day, new TimeOnly(hour, 0), TimeZoneInfo.Local);
        Render();
    }
}
