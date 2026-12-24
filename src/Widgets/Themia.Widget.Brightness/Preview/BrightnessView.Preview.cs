using Themia.App.Services.Brightness;
using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>Debug renders only ([S-1917]): made-up displays, never this PC's; <c>sample</c> is the sample (<see cref="ShowSampleAsync"/>); <c>zero</c>, <c>mid</c> and <c>full</c> one display at 0, 62 and 100 %; <c>same</c> two at one level; <c>three</c> three.</summary>
internal sealed partial class BrightnessView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "zero", "mid", "full", "dim", "same", "three", "unavailable", "pending"];

    public Task ShowPreviewStateAsync(string state)
    {
        if (state == "sample")
        {
            return ShowSampleAsync();
        }

        _preview = state switch
        {
            "zero" => new BrightnessSnapshot(true, [new(@"\\.\SAMPLE1", BrightnessPath.BuiltIn, 0)]),
            "mid" => new BrightnessSnapshot(true, [new(@"\\.\SAMPLE1", BrightnessPath.BuiltIn, 62)]),
            "full" => new BrightnessSnapshot(true, [new(@"\\.\SAMPLE1", BrightnessPath.BuiltIn, 100)]),
            "dim" => new BrightnessSnapshot(true, [new(@"\\.\SAMPLE1", BrightnessPath.Ddc, 12)]),
            "same" => new BrightnessSnapshot(true, [new(@"\\.\SAMPLE1", BrightnessPath.BuiltIn, 70), new(@"\\.\SAMPLE2", BrightnessPath.Ddc, 70)]),
            "three" => new BrightnessSnapshot(true, [new(@"\\.\SAMPLE1", BrightnessPath.BuiltIn, 70), new(@"\\.\SAMPLE2", BrightnessPath.Ddc, 45), new(@"\\.\SAMPLE3", BrightnessPath.Ddc, 100)]),
            "unavailable" => new BrightnessSnapshot(true, []),
            "pending" => BrightnessSnapshot.Pending,
            _ => _preview,
        };

        _sample = SampleFacts;
        Lay();
        return Task.CompletedTask;
    }
}
