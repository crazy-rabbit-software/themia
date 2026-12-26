using Themia.App.Shell.Gallery;
using Themia.App.Services;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917]): made-up snapshots, never this PC's. <c>level</c> is the sample
/// (<see cref="ShowSampleAsync"/>, 62 %); <c>zero</c>, <c>full</c> and <c>muted</c> its device at 0 and 100 % and muted at 62 %;
/// <c>one</c> one output connected; <c>quiet</c> nothing playing; <c>fixed</c> changes not allowed; <c>missing</c> the chosen
/// device not connected; <c>pending</c> before the first answer; <c>unavailable</c> a PC with no output device ([S-1940]).
/// </summary>
internal sealed partial class VolumeView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "zero", "full", "muted", "one", "quiet", "fixed", "missing", "unavailable", "pending"];

    public Task ShowPreviewStateAsync(string state)
    {
        switch (state)
        {
            case "sample":
                return ShowSampleAsync();

            case "zero":
                HoldSnapshot(Sample(0));
                break;

            case "full":
                HoldSnapshot(Sample(1));
                break;

            case "muted":
                HoldSnapshot(Sample(0.62, muted: true));
                break;

            case "one":
                HoldSnapshot(Sample(0.62, outputs: 1));
                break;

            case "quiet":
                HoldSnapshot(Sample(0.62, apps: 0));
                break;

            case "fixed":
                _config.AllowControl = false;
                HoldSnapshot(Sample(0.62));
                break;

            case "missing":
                (_config.DeviceId, _config.DeviceName) = ("gone", "Surface Headphones 2");
                HoldSnapshot(new AudioSnapshot(AudioStatus.DeviceMissing, null, [], SampleOutputs[..1], "sample", AudioTarget.Missing));
                break;

            case "pending":
                _frozen = true;
                _feed.Dispose();
                _snapshot = null;
                Lay();
                break;

            case "unavailable":
                HoldSnapshot(new AudioSnapshot(AudioStatus.NoDevice, null, [], [], null, AudioTarget.Default));
                break;
        }

        return Task.CompletedTask;
    }
}
