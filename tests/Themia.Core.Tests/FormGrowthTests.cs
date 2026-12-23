using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20767] The rule for a face whose card grows: a part joins and stays, and the main value never gets smaller for it.</summary>
public sealed class FormGrowthTests
{
    // A figure 20 wide and 20 tall, a line under it, the figure with a word after it.
    private static readonly GrowForm Alone = GrowForm.Of(0, new FormNeed(0, 20, 20, 20), 20);
    private static readonly GrowForm Under = GrowForm.Of(1, new FormNeed(0, 20, 30, 10), 20);
    private static readonly GrowForm After = GrowForm.Of(1, new FormNeed(0, 60, 20, 10), 20);

    [Fact]
    public void S20767_a_part_joins_where_it_is_legible_and_the_value_is_held_to_what_it_is_there()
    {
        GrowForm[] forms = [Alone, Under];
        var before = FormGrowth.Fit(forms, 25, 26, FormGrowth.NoInset);
        Assert.Equal((0, true), (before.Index, before.Held));
        Assert.Equal(18, before.Size, 6);

        var after = FormGrowth.Fit(forms, 25, 27, FormGrowth.NoInset);
        Assert.Equal((1, false), (after.Index, after.Held));
        Assert.Equal(18, after.Size, 6);
    }

    [Fact]
    public void S20767_a_part_that_joined_on_one_axis_stays_when_the_other_grows()
    {
        GrowForm[] forms = [Alone, Under, After];
        GrowthWalk.Over((width, height) =>
        {
            var grown = FormGrowth.Fit(forms, width, height, FormGrowth.InsetAt);
            return (0, grown.Size, forms[grown.Index].Level);
        });

        Assert.Equal(2, FormGrowth.Fit(forms, 60, 18, FormGrowth.NoInset).Index);
        Assert.Equal(1, FormGrowth.Fit(forms, 60, 90, FormGrowth.NoInset).Index);
    }

    [Fact]
    public void S20767_a_form_that_opens_nothing_is_drawn_where_another_opened_its_level()
    {
        GrowForm[] forms = [Alone, Under, After with { Opens = (double.PositiveInfinity, double.PositiveInfinity) }];
        Assert.Equal(0, FormGrowth.Fit(forms, 600, 20, FormGrowth.NoInset).Index);
        Assert.Equal(2, FormGrowth.Fit(forms, 600, 40, FormGrowth.NoInset).Index);
    }

    [Fact]
    public void S20767_the_inset_is_one_line_from_the_least_card_to_the_familys()
    {
        Assert.Equal(2, FormGrowth.InsetAt(20));
        Assert.Equal(4, FormGrowth.InsetAt(40));
        Assert.Equal(12, FormGrowth.InsetAt(74));
        Assert.Equal(12, FormGrowth.InsetAt(800));
        for (var length = 20.0; length < 120; length++)
        {
            Assert.True(FormGrowth.Within(length + 1, FormGrowth.InsetAt) >= FormGrowth.Within(length, FormGrowth.InsetAt));
        }
    }
}
