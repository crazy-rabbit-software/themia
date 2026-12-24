using Themia.App.Shell.Gallery;
using Themia.Core.Habits;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only: <c>sample</c> is the habit history's sample (<see cref="ShowSampleAsync"/>); <c>few</c> two habits
/// ticked today alone, <c>done</c> all of them done today, <c>empty</c> a list with no habit ([S-19227]), each held in memory, never the user's own habits.
/// </summary>
internal sealed partial class HabitHistoryView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "few", "done", "empty", "fixedDay", "many"];

    /// <summary>A Thursday in the middle of a month, the day <c>fixedDay</c> and <c>many</c> are drawn on whatever day it is.</summary>
    private static readonly DateOnly Thursday = new(2026, 10, 15);

    /// <summary>Draw habits as they stand on <see cref="Thursday"/>: the five of the sample, or twelve of them, the first with a name longer than most cards and a run of a year.</summary>
    private void ShowThursday(bool many)
    {
        var moment = SampleDay.On(Thursday, TimeZoneInfo.Local);
        _clock = () => moment;
        string[] names =
        [
            "Practise the piano for half an hour before dinner", "Read 20 pages", "Stretch", "Walk 8000 steps", "No phone after 22:00", "Practise Spanish",
            "Journal", "Meditate", "Floss", "Tidy the desk", "Water the plants", "Go to bed before eleven",
        ];
        ShowHabits(many
            ? [.. names.Select((name, i) => new Habit($"h{i}", name, SampleHabits.History(_config.Cadence, TimeZoneInfo.Local, moment, i, i == 0 ? 10 : (i * 3) % 9, 10)))]
            : SampleHabits.Of(_config.Cadence, TimeZoneInfo.Local, moment));
    }

    public Task ShowPreviewStateAsync(string state)
    {
        if (state is "fixedDay" or "many")
        {
            ShowThursday(state == "many");
            return Task.CompletedTask;
        }

        if (state == "sample")
        {
            return ShowSampleAsync();
        }

        var today = Bucket(SampleDay.Now).Key;
        Habit[]? habits = state switch
        {
            "few" => [new("h1", "Drink water", [today]), new("h2", "Read 20 pages", [])],
            "done" => [new("h1", "Drink water", [today]), new("h2", "Read 20 pages", [today]), new("h3", "Stretch", [today])],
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
