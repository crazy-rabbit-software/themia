using System.Text.Json;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.ViewSwitcher.Tests;

/// <summary>[S-24610]..[S-24616] The view switcher's config and how its card is laid.</summary>
public sealed class ViewSwitcherTests
{
    /// <summary>A part with a name of 60 at the step, or an icon's square.</summary>
    private static double Longest(ViewBarSize size, ViewBarLabels labels) => Named(60)(size, labels);

    private static Func<ViewBarSize, ViewBarLabels, double> Named(double name) => (size, labels)
        => labels == ViewBarLabels.IconOnly ? ViewSwitchRules.Square(size) : name + 40 + (20 * (int)size);

    [Fact]
    public void S24610_every_style_of_the_bar_is_one_of_the_switcher_and_a_config_comes_back_as_stored()
    {
        Assert.Equal(Enum.GetValues<ViewBarType>().Select(t => (int)t), WidgetStyles.For(new WidgetId("viewSwitcher")).Select(s => s.Value));

        var config = new ViewSwitcherConfig { Style = ViewBarType.Arrows, Labels = ViewBarLabels.TextOnly, EveryView = false };
        foreach (var same in (WidgetConfig[])[config.Clone(), JsonSerializer.Deserialize(JsonSerializer.Serialize(config, StateJson.WidgetConfig), StateJson.WidgetConfig)!])
        {
            var read = Assert.IsType<ViewSwitcherConfig>(same);
            Assert.Equal((ViewBarType.Arrows, ViewBarLabels.TextOnly, false), (read.Style, read.Labels, read.EveryView));
        }
    }

    [Fact]
    public void S24610_labels_that_are_none_are_repaired()
    {
        var config = new ViewSwitcherConfig { Labels = (ViewBarLabels)99 };
        Assert.Single(config.Repair());
        Assert.Equal(ViewBarLabels.IconAndText, config.Labels);
        Assert.Empty(config.Repair());
    }

    [Fact]
    public void S24613_a_new_one_stands_on_every_view() => Assert.True(new ViewSwitcherConfig { }.EveryView);

    [Theory]
    [InlineData(320, 32, 3, 1)]
    [InlineData(120, 120, 1, 3)]
    [InlineData(312, 112, 1, 3)]
    public void S24614_the_views_stand_in_a_row_a_column_or_a_grid_by_the_box(double width, double height, int cols, int rows)
    {
        var plan = SwitcherLayout.Inline(width, height, 3, 0, ViewBarLabels.IconAndText, Longest);
        Assert.Equal((cols, rows, ViewBarLabels.IconAndText, false), (plan.Cols, plan.Rows, plan.Labels, plan.Overflow));
        Assert.Equal(cols == 1, plan.Vertical);
        Assert.Equal([0, 1, 2], plan.Shown);
        Assert.Equal(width, (plan.CellW * cols) + ((cols - 1) * SwitcherLayout.Pad), 6);
        Assert.Equal(height, (plan.CellH * rows) + ((rows - 1) * SwitcherLayout.Pad), 6);
    }

    [Fact]
    public void S24614_four_views_make_a_grid_whose_names_start_on_one_line()
    {
        var plan = SwitcherLayout.Inline(312, 112, 4, 0, ViewBarLabels.IconAndText, Longest);
        Assert.Equal((2, 2, true), (plan.Cols, plan.Rows, plan.Vertical));
    }

    [Fact]
    public void S24614_names_are_cut_before_they_go_and_icons_go_last()
    {
        var cut = SwitcherLayout.Inline(320, 32, 3, 0, ViewBarLabels.IconAndText, Named(400));
        Assert.Equal((ViewBarLabels.IconAndText, ViewBarSize.Medium), (cut.Labels, cut.Size));

        var icons = SwitcherLayout.Inline(150, 32, 3, 0, ViewBarLabels.IconAndText, Longest);
        Assert.Equal((ViewBarLabels.IconOnly, false), (icons.Labels, icons.Overflow));

        // One part alone is the shown view, never it and the "…" on each other.
        var one = SwitcherLayout.Inline(52, 32, 12, 9, ViewBarLabels.IconAndText, Longest);
        Assert.Equal((1, false), (one.Shown.Count, one.Overflow));
        Assert.Equal([9], one.Shown);

        // Ten are left out; the shown one is not.
        var few = SwitcherLayout.Inline(92, 28, 12, 9, ViewBarLabels.IconAndText, Longest);
        Assert.Equal((3, 1, true), (few.Cols, few.Rows, few.Overflow));
        Assert.Equal([0, 9], few.Shown);
    }

    [Fact]
    public void S24614_the_step_follows_the_box_and_never_cuts_a_name_a_smaller_one_holds()
    {
        ViewBarSize Step(double width, double height) => SwitcherLayout.Inline(width, height, 2, 0, ViewBarLabels.IconAndText, Longest).Size;
        Assert.Equal(ViewBarSize.Medium, Step(400, 28));
        Assert.Equal(ViewBarSize.Large, Step(400, 40));
        Assert.Equal(ViewBarSize.ExtraLarge, Step(400, 80));
        Assert.Equal(ViewBarSize.Medium, Step(110, 160));
    }

    [Fact]
    public void S24614_a_button_loses_its_name_then_all_but_its_icon()
    {
        Func<ViewBarSize, ViewBarLabels, double> whole = (_, labels) => labels == ViewBarLabels.IconOnly ? 50 : 120;
        (ViewBarLabels, bool) At(double width)
        {
            var plan = SwitcherLayout.Button(width, 32, ViewBarLabels.IconAndText, whole);
            return (plan.Labels, plan.Label);
        }

        Assert.Equal((ViewBarLabels.IconAndText, true), At(120));
        Assert.Equal((ViewBarLabels.IconAndText, true), At(90));
        Assert.Equal((ViewBarLabels.IconOnly, true), At(60));
        Assert.Equal((ViewBarLabels.IconOnly, false), At(32));
    }

    [Fact]
    public void S24614_one_view_fills_the_card_and_no_box_throws()
    {
        var one = SwitcherLayout.Inline(300, 200, 1, 0, ViewBarLabels.IconAndText, Longest);
        Assert.Equal((1, 1, false), (one.Cols, one.Rows, one.Vertical));

        foreach (var (w, h) in ((double, double)[])[(1, 1), (12, 400), (400, 12), (3832, 3832)])
        {
            foreach (var count in (int[])[1, 3, 12, 40])
            {
                Assert.NotEmpty(SwitcherLayout.Inline(w, h, count, count - 1, ViewBarLabels.IconAndText, Longest).Shown);
                Assert.Contains(count - 1, SwitcherLayout.Dots(w, h, count, count - 1, (step, shown) => shown ? 40 : 20).Shown);
                Assert.True(SwitcherLayout.Arrows(w, h, ViewBarLabels.IconAndText, Longest).CellW >= 0);
                Assert.Equal(w, SwitcherLayout.Button(w, h, ViewBarLabels.IconAndText, Longest).CellW);
            }
        }
    }

    [Fact]
    public void S24614_the_dots_run_the_long_way_and_the_arrows_too()
    {
        Assert.False(SwitcherLayout.Dots(100, 32, 3, 0, (_, shown) => shown ? 40 : 20).Vertical);
        Assert.True(SwitcherLayout.Dots(32, 100, 3, 0, (_, shown) => shown ? 40 : 20).Vertical);
        Assert.True(SwitcherLayout.Dots(60, 32, 12, 8, (_, shown) => shown ? 40 : 20).Overflow);

        var row = SwitcherLayout.Arrows(212, 32, ViewBarLabels.IconAndText, Longest);
        Assert.Equal((false, true, ViewBarLabels.IconAndText), (row.Vertical, row.Label, row.Labels));
        Assert.True(SwitcherLayout.Arrows(60, 160, ViewBarLabels.IconAndText, Longest).Vertical);
        Assert.False(SwitcherLayout.Arrows(70, 32, ViewBarLabels.IconAndText, Longest).Label);

        // Too small for the two arrows, the shown view stands alone.
        var least = SwitcherLayout.Arrows(12, 12, ViewBarLabels.IconAndText, Longest);
        Assert.Equal((1, 1, true, ViewBarLabels.IconOnly), (least.Cols, least.Rows, least.Label, least.Labels));
    }
}
