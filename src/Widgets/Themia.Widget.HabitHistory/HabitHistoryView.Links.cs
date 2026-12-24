using Microsoft.UI.Xaml;
using Themia.Core.Links;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// [S-19225] [S-11924] [S-11965] The habit history's place on its view's links: a cell of the list's one heatmap is its day
/// (<see cref="HabitPeriods.Day"/>, under a daily cadence; an hour, a week or a month is not one day and takes no part).
/// The pointer on one publishes that day (<see cref="LinkTopics.HoveredDate"/>) and keeps that cell whole, the others at
/// the links' 0.6; while a day is pointed at elsewhere on the view, its cell stays whole the same way. A habit's dot or
/// a cell of a habit's own grid is that habit's day, one of several on the same day, and takes no part.
/// </summary>
internal sealed partial class HabitHistoryView
{
    private readonly WidgetLinks _links = new();

    /// <summary>[S-11924] The list's heatmap cells drawn now, as marks of their day.</summary>
    private LinkLights<DateLink>? _dayMarks;

    private LinkLights<DateLink> DayMarks => _dayMarks ??= new LinkLights<DateLink>(_links, LinkTopics.HoveredDate);

    /// <summary>
    /// [S-11924] [S-11965] A square of the list's grid, drawn at <paramref name="strength"/>: a mark of its day when its <paramref name="period"/>
    /// is one. A habit's own squares never come here.
    /// </summary>
    private void MarkDay(UIElement mark, HabitBucket period, double strength)
        => DayMarks.Mark(mark, HabitPeriods.Day(period, _config.Cadence.Period) is { } day ? new DateLink(day) : null, opacity: strength);

    /// <summary>A cell taken down.</summary>
    private void ForgetDay(UIElement mark) => DayMarks.Remove(mark);
}
