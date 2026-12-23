using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.HabitTracker.Tests;

/// <summary>[S-20830] [S-20831] What the habit tracker shows at every size.</summary>
public sealed class HabitFormsTests
{
    [Theory]
    [InlineData(300, 180, HabitForm.Adding)]
    [InlineData(240, 120, HabitForm.Adding)]
    [InlineData(300, 100, HabitForm.Headed)]
    [InlineData(110, 100, HabitForm.Headed)]
    [InlineData(160, 60, HabitForm.Bare)]
    [InlineData(600, 20, HabitForm.Headline)]
    [InlineData(60, 160, HabitForm.Headline)]
    [InlineData(20, 20, HabitForm.Headline)]
    public void S20831_the_form_in_a_box(double width, double height, HabitForm form)
        => Assert.Equal(form, HabitForms.Of(new HabitTrackerConfig(), width, height));

    [Fact]
    public void S20831_growing_a_card_never_takes_a_form_back()
    {
        var config = new HabitTrackerConfig();
        for (var length = 20; length <= 900; length++)
        {
            foreach (var other in new[] { 20, 60, 100, 160, 800 })
            {
                Assert.True(HabitForms.Of(config, length + 1, other) <= HabitForms.Of(config, length, other), $"{length} x {other}");
                Assert.True(HabitForms.Of(config, other, length + 1) <= HabitForms.Of(config, other, length), $"{other} x {length}");
            }
        }
    }

    [Fact]
    public void S20830_the_headline_is_how_many_are_done_of_the_list()
    {
        var item = HabitHeadline.Item(Locale.En, "x", "Habits", "today", 3, 5);
        Assert.Equal(("Habits", "today", "Habits · today: 3/5"), (item.Title, item.Subtitle, item.Tooltip));
    }
}
