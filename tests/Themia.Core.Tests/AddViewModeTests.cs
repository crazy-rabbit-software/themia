using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24390]..[S-24393] Add-view mode: which views, which is chosen, what the keys do, and that it ends once.</summary>
public class AddViewModeTests
{
    private static AddViewMode Mode() => new([.. ViewTemplates.All.Take(3)]);

    [Fact]
    public void S24391_the_prefilled_views_in_their_order_then_the_empty_one_and_the_first_is_shown()
    {
        var mode = Mode();

        Assert.Equal([.. ViewTemplates.All.Take(3).Select(t => t.Id), AddViewMode.Empty], mode.Tiles.Select(t => t.Id));
        Assert.Equal(0, mode.Index);
        Assert.NotNull(mode.Chosen.Template);
        Assert.Null(mode.Tiles[^1].Template);
        Assert.Equal(Str.ViewTemplates_Empty.Text(), mode.Tiles[^1].Name);

        // Core has no widget: a build without the templates' kinds offers the empty view alone, and shows it.
        Assert.Equal(AddViewMode.Empty, new AddViewMode().Chosen.Id);
    }

    [Fact]
    public void S24392_choosing_the_one_shown_or_one_that_is_not_there_changes_nothing()
    {
        var mode = Mode();

        Assert.True(mode.Choose(2));
        Assert.False(mode.Choose(2));
        Assert.False(mode.Choose(-1));
        Assert.False(mode.Choose(4));
        Assert.Equal(2, mode.Index);
    }

    [Fact]
    public void S24393_the_arrows_go_along_the_row_and_stop_at_its_ends()
    {
        var mode = Mode();

        Assert.Equal(AddViewKey.None, mode.Press(WidgetKey.Left));
        Assert.Equal(AddViewKey.Chosen, mode.Press(WidgetKey.Right));
        Assert.Equal(1, mode.Index);
        Assert.Equal(AddViewKey.Chosen, mode.Press(WidgetKey.End));
        Assert.Equal(AddViewMode.Empty, mode.Chosen.Id);
        Assert.Equal(AddViewKey.None, mode.Press(WidgetKey.Right));
        Assert.Equal(AddViewKey.Chosen, mode.Press(WidgetKey.Home));

        // The row runs from the right in Arabic: the left arrow goes on.
        Assert.Equal(AddViewKey.Chosen, mode.Press(WidgetKey.Left, mirrored: true));
        Assert.Equal(1, mode.Index);
    }

    [Theory]
    [InlineData(WidgetKey.Enter, false, AddViewKey.Add)]
    [InlineData(WidgetKey.Enter, true, AddViewKey.Bar)]
    [InlineData(WidgetKey.Space, true, AddViewKey.Bar)]
    [InlineData(WidgetKey.Space, false, AddViewKey.None)]
    [InlineData(WidgetKey.Escape, true, AddViewKey.Cancel)]
    [InlineData(WidgetKey.Tab, false, AddViewKey.Bar)]
    [InlineData(WidgetKey.ShiftTab, true, AddViewKey.Bar)]
    [InlineData(WidgetKey.Delete, false, AddViewKey.None)]
    [InlineData(null, false, AddViewKey.None)]
    public void S24393_enter_adds_escape_cancels_a_button_with_the_keyboard_keeps_its_keys_and_the_rest_do_nothing(WidgetKey? key, bool onButton, AddViewKey does)
        => Assert.Equal(does, Mode().Press(key, onButton: onButton));

    [Fact]
    public void S24399_it_ends_once_and_does_nothing_after()
    {
        var mode = Mode();

        Assert.True(mode.End());
        Assert.False(mode.End());
        Assert.False(mode.Choose(1));
        Assert.Equal(AddViewKey.None, mode.Press(WidgetKey.Enter));
        Assert.Equal(AddViewKey.None, mode.Press(WidgetKey.Escape));
    }
}
