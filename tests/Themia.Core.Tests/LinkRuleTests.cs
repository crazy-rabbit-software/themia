using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-24530]..[S-24536] What the pointer on one widget means in the others (owner, 2026-12-26: "it should not highlight it in the same way as if i
/// hover over but it should highlight the event / day in question or darken the others"): which value means what, how the rest stands, and when.
/// </summary>
public sealed class LinkRuleTests
{
    private static readonly DateOnly Friday = new(2026, 12, 25);
    private static readonly DateOnly Saturday = new(2026, 12, 26);
    private static readonly EventLink Lunch = new("a", null, "lunch");
    private static readonly EventLink Call = new("a", null, "call");

    private static IReadOnlyList<LinkTie> Day(DateOnly day) => LinkTie.All([LinkTie.It(LinkTopics.HoveredDate, new DateLink(day))]);

    private static IReadOnlyList<LinkTie> Event(EventLink item, DateOnly day)
        => LinkTie.All([LinkTie.It(LinkTopics.HoveredEvent, item), LinkTie.Of(LinkTopics.HoveredDate, new DateLink(day))]);

    /// <summary>A widget drawing one part per entry of <paramref name="parts"/>, each keyed by its ties.</summary>
    private static LinkPartsState<IReadOnlyList<LinkTie>> Widget(LinkBoard board, params IReadOnlyList<LinkTie>[] parts)
    {
        var member = board.Join();
        var state = new LinkPartsState<IReadOnlyList<LinkTie>>(member.Elsewhere, member.Point, member.Picked);
        foreach (var topic in LinkTopics.All.Where(t => t.Lifetime == LinkLifetime.Hover))
        {
            member.Watch(topic, () => state.Heard());
        }

        foreach (var part in parts)
        {
            state.Set(part, part);
        }

        return state;
    }

    [Fact]
    public void S24531_a_day_keeps_the_day_whole_elsewhere_and_the_other_days_step_back()
    {
        var board = new LinkBoard();
        var (month, forecast) = (Day(Saturday), new[] { Day(Friday), Day(Saturday) });
        var calendar = Widget(board, month);
        var weather = Widget(board, forecast);

        calendar.Enter(month);

        Assert.True(weather.Meets);
        Assert.Equal((LinkLight.Meant, 1.0), (weather.Light(forecast[1]), weather.Strength(forecast[1])));
        Assert.Equal((LinkLight.None, FamilyShape.LinkPointed), (weather.Light(forecast[0]), weather.Strength(forecast[0])));

        calendar.Leave(month);

        Assert.False(weather.Meets);
        Assert.All(forecast, day => Assert.Equal((LinkLight.None, 1.0), (weather.Light(day), weather.Strength(day))));
    }

    [Fact]
    public void S24531_a_day_means_every_event_of_it_and_an_event_itself_alone()
    {
        var board = new LinkBoard();
        var cells = new[] { Day(Friday), Day(Saturday) };
        var events = new[] { Event(Lunch, Saturday), Event(Call, Saturday), Event(new EventLink("a", null, "carols"), Friday) };
        var month = Widget(board, cells);
        var agenda = Widget(board, events);
        var copies = new[] { Event(Lunch, Saturday), Event(Call, Saturday) };
        var next = Widget(board, copies);

        month.Enter(cells[1]);
        Assert.Equal([1, 1, FamilyShape.LinkPointed], events.Select(agenda.Strength));
        month.Leave(cells[1]);

        // Owner, 2026-11-19: "it should only highlight exactly the same item": the other events of its day step back; the day itself is marked.
        agenda.Enter(events[0]);
        Assert.Equal([FamilyShape.LinkPointed, 1], cells.Select(month.Strength));
        Assert.Equal([1, FamilyShape.LinkPointed], copies.Select(next.Strength));
    }

    [Fact]
    public void S11900_a_widget_with_nothing_of_the_day_changes_nothing()
    {
        var board = new LinkBoard();
        var cell = Day(Saturday);
        var calendar = Widget(board, cell);
        var parts = new[] { Event(Lunch, Friday), LinkTie.All([]) };
        var tasks = Widget(board, parts);

        calendar.Enter(cell);

        Assert.All(parts, part => Assert.Equal((LinkLight.None, 1.0), (tasks.Light(part), tasks.Strength(part))));
    }

    [Fact]
    public void S24531_a_part_that_is_nothing_steps_back_beside_one_that_is_meant()
    {
        var board = new LinkBoard();
        var cell = Day(Saturday);
        var calendar = Widget(board, cell);
        var parts = new[] { Event(Lunch, Saturday), LinkTie.All([]) };
        var tasks = Widget(board, parts);

        calendar.Enter(cell);

        Assert.Equal([1, FamilyShape.LinkPointed], parts.Select(tasks.Strength));
    }

    [Fact]
    public void S24531_a_part_drawn_while_the_day_is_pointed_at_says_whether_the_ones_before_it_change()
    {
        var board = new LinkBoard();
        var cell = Day(Saturday);
        Widget(board, cell).Enter(cell);
        var weather = Widget(board);

        Assert.False(weather.Set(Day(Friday), Day(Friday)));
        Assert.True(weather.Set(cell, cell));
        Assert.False(weather.Set(Event(Lunch, Saturday), Event(Lunch, Saturday)));
    }

    [Fact]
    public void S24530_the_next_thing_pointed_at_takes_the_last_ones_other_topics_away()
    {
        var board = new LinkBoard();
        var events = Event(Lunch, Saturday);
        var cell = Day(Friday);
        Widget(board, events).Enter(events);
        Widget(board, cell).Enter(cell);

        Assert.Null(board.Peek(LinkTopics.HoveredEvent));
        Assert.Equal(new DateLink(Friday), board.Peek(LinkTopics.HoveredDate));
    }

    [Fact]
    public void S24535_the_others_hear_of_a_hover_once_the_pointer_rests()
    {
        var asked = 0;
        var board = new LinkBoard(() => asked++);
        var cells = Enumerable.Range(0, 7).Select(i => Day(Friday.AddDays(i))).ToArray();
        var calendar = Widget(board, cells);
        var weather = Widget(board, cells);
        var told = 0;
        board.Join().Watch(LinkTopics.HoveredDate, () => told++);

        // Across a week and out again without resting: nobody hears a thing, the cells under the pointer light at once.
        foreach (var cell in cells)
        {
            calendar.Enter(cell);
            Assert.Equal(LinkLight.Pointed, calendar.Light(cell));
            Assert.False(weather.Meets);
        }

        calendar.Leave(cells[^1]);
        board.Settle();
        Assert.Equal((8, 0), (asked, told));

        // It rests on one: told once.
        calendar.Enter(cells[2]);
        board.Settle();
        Assert.Equal(1, told);
        Assert.Equal(1, weather.Strength(cells[2]));
        Assert.Equal(FamilyShape.LinkPointed, weather.Strength(cells[3]));

        // On to the next: the old one stands until it rests again, so nothing flashes between.
        calendar.Leave(cells[2]);
        calendar.Enter(cells[3]);
        Assert.Equal(1, weather.Strength(cells[2]));
        board.Settle();
        Assert.Equal((2, 1.0), (told, weather.Strength(cells[3])));
    }

    [Fact]
    public void S24536_a_menu_lets_go_of_the_hover_at_once_and_keeps_the_pick()
    {
        var board = new LinkBoard(static () => { });
        var cells = new[] { Day(Friday), Day(Saturday) };
        var calendar = Widget(board, cells);
        var weather = Widget(board, cells);
        board.Join().Set(LinkTopics.SelectedDate, new DateLink(Friday));
        calendar.Enter(cells[1]);
        board.Settle();
        Assert.True(weather.Meets);

        board.LetGo();

        Assert.False(weather.Meets);
        Assert.Equal(LinkLight.None, calendar.Light(cells[1]));
        Assert.Equal(LinkLight.Picked, weather.Light(cells[0]));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S11964_a_part_drawn_again_under_the_pointer_leaves_nothing_pointed_at(bool all)
    {
        var board = new LinkBoard();
        var cell = Day(Saturday);
        var (list, weather) = (Widget(board, cell), Widget(board, Day(Friday), cell));
        list.Enter(cell);
        Assert.True(weather.Meets);

        // A list that refreshes takes its rows down: the one under the pointer never hears it leave.
        if (all)
        {
            list.ForgetAll();
        }
        else
        {
            list.Forget(cell);
        }

        Assert.False(weather.Meets);
        Assert.Null(board.Peek(LinkTopics.HoveredDate));
    }

    [Fact]
    public void S24530_an_event_is_itself_and_belongs_to_each_of_its_days_and_its_organiser()
    {
        var trip = new CalendarEvent
        {
            Id = "trip",
            AccountId = "a",
            Start = new DateTimeOffset(2026, 12, 25, 22, 0, 0, TimeSpan.Zero),
            End = new DateTimeOffset(2026, 12, 27, 0, 0, 0, TimeSpan.Zero),
        };

        // To midnight: the 27th is not one of its days.
        var ties = CalendarShare.Ties(trip, TimeZoneInfo.Utc);
        Assert.Equal([Friday, Saturday], ties.Where(t => t.Topic == LinkTopicId.HoveredDate).Select(t => ((DateLink)t.Value).Date));
        Assert.True(ties.Single(t => t.Topic == LinkTopicId.HoveredEvent).Is);
        Assert.All(ties.Where(t => t.Topic == LinkTopicId.HoveredDate), t => Assert.False(t.Is));

        // Drawn on its second day it tells that one.
        Assert.Equal(new DateLink(Saturday), CalendarShare.Ties(trip, TimeZoneInfo.Utc, Saturday).First(t => t.Topic == LinkTopicId.HoveredDate).Value);
    }
}
