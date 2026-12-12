using Themia.App.Shell.Gallery;
using Themia.Core.Habits;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only: <c>sample</c> is the habit history's sample (<see cref="ShowSampleAsync"/>); <c>few</c> two habits
/// ticked today alone, <c>empty</c> a list with no habit ([S-19227]), each held in memory, never the user's own habits.
/// </summary>
internal sealed partial class HabitHistoryView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "few", "empty"];

    public Task ShowPreviewStateAsync(string state)
    {
        if (state == "sample")
        {
            return ShowSampleAsync();
        }

        var today = Bucket(SampleDay.Now).Key;
        Habit[]? habits = state switch
        {
            "few" => [new("h1", "Drink water", [today]), new("h2", "Read 20 pages", [])],
            "empty" => [],
            _ => null,
        };

        if (habits is not null)
        {
            ShowHabits(habits);
        }

        return Task.CompletedTask;
    }
}
