using Themia.Core.Habits;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11850] The habits' sample: five habits with a year of uneven history (<see cref="SampleHabits"/>), held in memory
/// (<see cref="MemoryHabitLists"/>), so nothing touches the user's own habits.
/// </summary>
internal sealed partial class HabitTrackerView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        ShowHabits(SampleHabits.Of(_config.Cadence, TimeZoneInfo.Local));
        return Task.CompletedTask;
    }

    /// <summary>Show <paramref name="habits"/> as a list held in memory.</summary>
    internal void ShowHabits(Habit[] habits)
    {
        if (_pool is not null)
        {
            _pool.Changed -= OnPoolChanged;
        }

        _pool = new MemoryHabitLists([new HabitList(SampleHabits.ListId, SampleHabits.ListName, habits)]);
        _pool.Changed += OnPoolChanged;
        _config.ListId = SampleHabits.ListId;
        ResolveList();
        Render();
    }
}
