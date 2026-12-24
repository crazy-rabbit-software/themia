using Themia.Sdk.Samples;

namespace Themia.Widget.SunTimes;

/// <summary>Debug renders only ([S-1917]): <c>sample</c> is the sample (<see cref="ShowSampleAsync"/>); before sunrise (<c>early</c>), after sunset (<c>late</c>), and a far northern place at the solstices, where the sun stays up or down.</summary>
internal sealed partial class SunMetricView
{
    protected override IReadOnlyList<string> OwnPreviewStates { get; } = ["sample", "early", "late", "polarDay", "polarNight"];

    /// <summary>Longyearbyen's latitude: inside the polar circle.</summary>
    private const double Far = 78.2;

    protected override Task ShowOwnPreviewStateAsync(string state)
        => state switch
        {
            "sample" => ShowSampleAsync(),
            "early" => ShowAsync(12, 23, 6),
            "late" => ShowAsync(12, 23, 18),
            "polarDay" => ShowAsync(6, 21, 12, Far),
            "polarNight" => ShowAsync(12, 21, 12, Far),
            _ => Task.CompletedTask,
        };

    /// <summary>The sample's place at an hour of a fixed day, so the picture is the same whenever it is drawn.</summary>
    private async Task ShowAsync(int month, int day, int hour, double? latitude = null)
    {
        await ShowSampleAsync();
        if (latitude is { } far)
        {
            _config.Latitude = far;
        }

        _now = SampleDay.At(new DateOnly(2026, month, day), new TimeOnly(hour, 0), TimeZoneInfo.Local);
        Render();
    }
}
