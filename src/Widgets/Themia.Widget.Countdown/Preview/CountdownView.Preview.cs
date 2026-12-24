using Themia.App.Shell.Gallery;

namespace Themia.App.Widgets;

/// <summary>Debug renders only ([S-1917]): <c>sample</c> is the countdown's sample (<see cref="ShowSampleAsync"/>), <c>far</c> one 191 days away, <c>hour</c> one within the hour, <c>past</c> one two days gone.</summary>
internal sealed partial class CountdownView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "far", "hour", "past"];

    public Task ShowPreviewStateAsync(string state)
    {
        switch (state)
        {
            case "far":
                Hold(now => (now.AddDays(191).AddHours(5), now.AddDays(-20)));
                break;
            case "hour":
                Hold(now => (now.AddMinutes(18).AddSeconds(20), now.AddHours(-2)));
                break;
            case "past":
                Hold(now => (now.AddDays(-2).AddHours(-3), now.AddDays(-9)));
                break;
            default:
                return ShowSampleAsync();
        }

        return Task.CompletedTask;
    }
}
