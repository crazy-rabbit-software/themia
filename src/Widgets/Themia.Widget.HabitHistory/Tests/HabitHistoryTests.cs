using System.Text.Json;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.HabitHistory.Tests;

/// <summary>
/// [S-19220]..[S-19227] The habit history: its config, its page, its empty states. Its graphs are <see cref="HabitHistoryFactsTests"/>'.
/// </summary>
public sealed class HabitHistoryTests
{
    [Fact]
    public void S19220_a_config_round_trips_through_its_json_and_a_copy_keeps_every_setting()
    {
        var config = new HabitHistoryConfig { ListId = "list-a", Period = HabitPeriod.Custom, CustomMinutes = 45, Style = HabitHistoryStyle.Blocks };
        var json = JsonSerializer.Serialize(config, HabitHistoryJsonContext.Default.HabitHistoryConfig);
        var back = JsonSerializer.Deserialize(json, HabitHistoryJsonContext.Default.HabitHistoryConfig)!;
        Assert.Equal(("list-a", HabitPeriod.Custom, 45, HabitHistoryStyle.Blocks), (back.ListId, back.Period, back.CustomMinutes, back.Style));

        var copy = (HabitHistoryConfig)config.Clone();
        Assert.NotSame(config, copy);
        Assert.Equal(("list-a", HabitPeriod.Custom, 45, HabitHistoryStyle.Blocks), (copy.ListId, copy.Period, copy.CustomMinutes, copy.Style));
    }

    [Theory]
    [InlineData("""{"listId":"a"}""", HabitHistoryStyle.Squares)]
    [InlineData("""{"listId":"a","style":"rows"}""", HabitHistoryStyle.Rows)]
    [InlineData("""{"listId":"a","style":"blocks"}""", HabitHistoryStyle.Blocks)]
    public void S21170_a_new_card_is_squares_and_a_stored_style_opens(string saved, HabitHistoryStyle style)
        => Assert.Equal(style, JsonSerializer.Deserialize(saved, HabitHistoryJsonContext.Default.HabitHistoryConfig)!.Style);

    [Fact]
    public void S19220_a_hand_edited_config_is_repaired_to_its_ranges()
    {
        var config = new HabitHistoryConfig { Period = (HabitPeriod)99, CustomMinutes = 0 };
        Assert.Equal(2, config.Repair().Count);
        Assert.Equal((HabitPeriod.Daily, HabitCadence.MinCustomMinutes), (config.Period, config.CustomMinutes));
    }

    [Fact]
    public void S19226_the_list_then_the_resets()
    {
        var pool = new MemoryHabitLists([new HabitList("a", "Gym", [new Habit("h1", "Run", [])])]);
        string[] Texts(HabitHistoryConfig config)
        {
            var menu = new WidgetMenuLines(() => { });
            HabitHistoryMenu.Lines(menu, config, pool);
            return [.. menu.Lines.Select(l => l.IsSeparator ? "|" : l.Text)];
        }

        var list = Str.WidgetsB_Settings_Habits_List.Text();
        var resets = Str.WidgetsB_Settings_Habits_Resets_Label.Text();
        Assert.Equal([list, "|", resets], Texts(new HabitHistoryConfig { ListId = "a" }));
        Assert.Equal([list, "|", resets, Str.WidgetsB_Settings_Habits_IntervalLabel.Text()],
            Texts(new HabitHistoryConfig { ListId = "a", Style = HabitHistoryStyle.Blocks, Period = HabitPeriod.Custom }));
    }

    [Fact]
    public void S19227_no_pool_no_list_or_no_habit_say_why_in_the_habit_widgets_one_sentence()
    {
        var pool = new MemoryHabitLists([new HabitList("a", "Gym", [])]);
        Assert.Equal((false, Str.WidgetsB_Habits_Unavailable.Text(), null), HabitStates.Empty(null, null, "a"));
        Assert.Equal((true, Str.WidgetsB_Habits_ListDeleted.Text().Replace('\n', ' '), null), HabitStates.Empty(pool, null, "gone"));
        Assert.Equal((false, Str.WidgetsB_Habits_Empty.Text(), Str.WidgetsB_Habits_EmptyShort.Text()), HabitStates.Empty(pool, pool.Find("a"), "a"));
    }

    /// <summary>[S-19227] A message of one sentence has no closing stop, in any language.</summary>
    [Fact]
    public void S19227_a_message_of_one_sentence_has_no_closing_stop()
        => Assert.All(LanguageResolver.All, locale => Assert.All(
            new[] { Str.WidgetsB_Habits_Empty, Str.WidgetsB_Habits_EmptyShort, Str.WidgetsB_Habits_Unavailable, Str.WidgetsB_Habits_Unreadable },
            text => Assert.DoesNotContain(Strings.Get(locale, text)[^1], ".。।۔။")));
}
