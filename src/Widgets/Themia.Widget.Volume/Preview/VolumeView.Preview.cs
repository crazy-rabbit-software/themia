using Themia.App.Shell.Gallery;
using Themia.App.Services;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917]): made-up snapshots, never this PC's. <c>level</c> is the sample
/// (<see cref="ShowSampleAsync"/>, 62 %); <c>zero</c>, <c>full</c> and <c>muted</c> its device at 0 and 100 % and muted at 62 %;
/// <c>unavailable</c> a PC with no output device ([S-1940]).
/// </summary>
internal sealed partial class VolumeView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "zero", "full", "muted", "unavailable"];

    public Task ShowPreviewStateAsync(string state)
    {
        switch (state)
        {
            case "sample":
                return ShowSampleAsync();

            case "zero":
                HoldSnapshot(new AudioSnapshot(AudioStatus.Ready, new AudioLevel("sample", "Speakers", 0, false), [], [], "sample", AudioTarget.Default));
                break;

            case "full":
                HoldSnapshot(new AudioSnapshot(AudioStatus.Ready, new AudioLevel("sample", "Speakers", 1, false), [], [], "sample", AudioTarget.Default));
                break;

            case "muted":
                HoldSnapshot(new AudioSnapshot(AudioStatus.Ready, new AudioLevel("sample", "Speakers", 0.62, true), [], [], "sample", AudioTarget.Default));
                break;

            case "unavailable":
                HoldSnapshot(new AudioSnapshot(AudioStatus.NoDevice, null, [], [], null, AudioTarget.Default));
                break;
        }

        return Task.CompletedTask;
    }
}
