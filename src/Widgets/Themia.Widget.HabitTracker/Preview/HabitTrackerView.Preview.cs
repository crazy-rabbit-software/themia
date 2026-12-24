using Themia.App.Shell.Gallery;
using Themia.Core.Habits;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only: <c>sample</c> is the habits' sample (<see cref="ShowSampleAsync"/>); the rest a
/// habit list held in memory, so the rows and the add footer ([S-1427], [S-3850]) can be looked at
/// without touching the user's own habits.
/// </summary>
internal sealed partial class HabitTrackerView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "habits", "few", "done", "empty", "adding", "typing", "renaming", "fixedDay", "many"];

    /// <summary>Words wider than any row, typed into a box: they scroll in it, never wrap it taller.</summary>
    private const string LongWords = "Practise the piano for half an hour before dinner every day";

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

        // [S-13950] The inline boxes over the sample: the add row open (empty, then with words longer than
        // the row), a habit's name renamed in place.
        if (state is "adding" or "typing" or "renaming")
        {
            _ = ShowSampleAsync();
            if (state == "renaming" && _list.Items.Count > 0)
            {
                BeginRename(_list.Items[0]);
            }
            else
            {
                _list.BeginAdd(state == "typing" ? LongWords : string.Empty);
            }

            return Task.CompletedTask;
        }

        var today = Bucket(SampleDay.Now).Key;
        Habit[]? habits = state switch
        {
            "habits" =>
            [
                new("h1", "Drink water", [today]),
                new("h2", "Read 20 pages", []),
                new("h3", "Stretch", [today]),
                new("h4", "Walk 8000 steps", []),
                new("h5", "No phone after 22:00", []),
                new("h6", "Practise Spanish", [today]),
                new("h7", "Journal", []),
                new("h8", "Meditate", []),
                new("h9", "Floss", []),
                new("h10", "Tidy the desk", []),
            ],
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
