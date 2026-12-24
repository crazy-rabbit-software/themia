using Themia.App.Shell.Gallery;
using Themia.Core.Model;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917], [S-2050], [S-2051]): <c>sample</c> is the moon's sample (<see cref="ShowSampleAsync"/>);
/// <c>evening</c> ([S-21261]) an ordinary evening eight days before it, the waxing moon up; <c>south</c> the same moon seen from
/// the southern half ([S-169]).
/// </summary>
internal sealed partial class MoonView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "evening", "south"];

    public Task ShowPreviewStateAsync(string state)
    {
        if (state is "evening" or "south")
        {
            var config = (MoonConfig)_config.Clone();
            (config.Latitude, config.Longitude) = state == "evening" ? (SamplePlace.Latitude, SamplePlace.Longitude) : (-SamplePlace.Latitude, SamplePlace.Longitude);
            _now = SampleDay.Now.Date.AddDays(-8).AddHours(20);
            ApplyConfig(config);
            return Task.CompletedTask;
        }

        return state == "sample" ? ShowSampleAsync() : Task.CompletedTask;
    }
}
