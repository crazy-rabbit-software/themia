using System.Text.RegularExpressions;
using System.Text.Json;
using Themia.Core.Accounts;
using Themia.Core.Geometry;
using Themia.Core.Mail;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-1281] [S-1288] The shared list keys and fade (the mail widget's own ladder is its module's).</summary>
public sealed class MailDriveLayoutTests
{
    // ---- [S-1288] list keys ------------------------------------------------------------------------

    [Theory]
    [InlineData(WidgetKey.Down, 3, 10, ListCommand.Focus, 4)]
    [InlineData(WidgetKey.Down, 9, 10, ListCommand.Focus, 9)]
    [InlineData(WidgetKey.Up, 0, 10, ListCommand.Focus, 0)]
    [InlineData(WidgetKey.Up, 5, 10, ListCommand.Focus, 4)]
    [InlineData(WidgetKey.PageDown, 3, 25, ListCommand.Focus, 13)]
    [InlineData(WidgetKey.PageDown, 20, 25, ListCommand.Focus, 24)]
    [InlineData(WidgetKey.PageUp, 4, 25, ListCommand.Focus, 0)]
    [InlineData(WidgetKey.Home, 7, 10, ListCommand.Focus, 0)]
    [InlineData(WidgetKey.End, 2, 10, ListCommand.Focus, 9)]
    [InlineData(WidgetKey.Enter, 2, 10, ListCommand.Open, 2)]
    [InlineData(WidgetKey.Delete, 2, 10, ListCommand.Delete, 2)]
    [InlineData(WidgetKey.Rename, 2, 10, ListCommand.Rename, 2)]
    [InlineData(WidgetKey.Menu, 2, 10, ListCommand.Menu, 2)]
    public void S1288_keys_move_and_act_on_the_focused_row(WidgetKey key, int index, int count, ListCommand command, int target)
        => Assert.Equal(new ListKeyResult(command, target), ListKeys.Decide(key, index, count));

    [Fact]
    public void S1288_with_no_focus_movement_lands_on_an_end_and_actions_do_nothing()
    {
        Assert.Equal(new ListKeyResult(ListCommand.Focus, 0), ListKeys.Decide(WidgetKey.Down, -1, 5));
        Assert.Equal(new ListKeyResult(ListCommand.Focus, 0), ListKeys.Decide(WidgetKey.Up, -1, 5));
        Assert.Equal(new ListKeyResult(ListCommand.Focus, 4), ListKeys.Decide(WidgetKey.End, -1, 5));
        Assert.Equal(ListCommand.None, ListKeys.Decide(WidgetKey.Enter, -1, 5).Command);
        Assert.Equal(ListCommand.None, ListKeys.Decide(WidgetKey.Delete, -1, 5).Command);
    }

    [Theory]
    [InlineData(WidgetKey.Left)]
    [InlineData(WidgetKey.Right)]
    [InlineData(WidgetKey.Tab)]
    [InlineData(WidgetKey.ShiftTab)]
    [InlineData(WidgetKey.Space)]
    public void S1560_keys_a_list_has_no_use_for_go_on_to_the_surface(WidgetKey key)
    {
        Assert.Equal(ListCommand.None, ListKeys.Decide(key, 2, 10).Command);
        Assert.Equal(ListCommand.None, ListKeys.Decide(key, -1, 10).Command);
    }

    [Fact]
    public void S1560_the_menu_key_needs_a_focused_row()
        => Assert.Equal(ListCommand.None, ListKeys.Decide(WidgetKey.Menu, -1, 5).Command);

    [Fact]
    public void S1288_escape_releases_even_an_empty_list_and_a_shrunk_list_acts_on_its_last_row()
    {
        Assert.Equal(ListCommand.Release, ListKeys.Decide(WidgetKey.Escape, 3, 0).Command);
        Assert.Equal(ListCommand.None, ListKeys.Decide(WidgetKey.Down, 0, 0).Command);
        Assert.Equal(new ListKeyResult(ListCommand.Open, 2), ListKeys.Decide(WidgetKey.Enter, 7, 3));

        Assert.Equal(2, ListKeys.AfterRemoval(2, 5));
        Assert.Equal(3, ListKeys.AfterRemoval(4, 4));
        Assert.Equal(-1, ListKeys.AfterRemoval(0, 0));
    }

    // ---- [S-1281] fade -----------------------------------------------------------------------------

    [Fact]
    public void S20846_the_one_row_a_small_card_shows_is_not_dimmed()
    {
        Assert.Equal(1, ListFade.Opacity(0, 30, 30, moreBelow: true, ListFade.DepthIn(30)));
        Assert.Equal(ListFade.Depth, ListFade.DepthIn(144));
        Assert.Equal(ListFade.Depth, ListFade.DepthIn(double.PositiveInfinity));
    }

    [Fact]
    public void S20852_a_third_of_a_row_or_less_is_not_drawn_and_more_of_it_is()
    {
        Assert.Equal(0, ListFade.Opacity(190, 220, 200, moreBelow: true));
        Assert.True(ListFade.Opacity(188, 218, 200, moreBelow: true) > 0);
        Assert.Equal(1, ListFade.Opacity(190, 220, 200, moreBelow: false));
    }

    [Fact]
    public void S21608_a_last_row_that_stands_whole_is_plain_though_more_follow()
    {
        // A card of 90 under its title bar: three rows of 30, the third on the edge.
        foreach (var view in new[] { 30.0, 60, 90, 200 })
        {
            Assert.Equal(1, ListFade.Opacity(view - 30, view, view, moreBelow: true, ListFade.DepthIn(view)));
            Assert.InRange(ListFade.Opacity(view - 20, view + 10, view, moreBelow: true, ListFade.DepthIn(view)), ListFade.Floor, 0.99);
        }
    }

    [Fact]
    public void S21608_whatever_the_edge_cuts_fades_by_a_line_of_caption_at_least_and_a_whole_row_never()
    {
        Assert.Equal([0.0, 16, 16, 16, 20], new[] { 0.0, 1, 2, 8, 20 }.Select(ListFade.Reach));
        foreach (var row in new[] { 30.0, 60, 110, 150 })
        {
            Assert.Equal((1, 1), (ListFade.Opacity(300 - row, 300, 300, moreBelow: true), ListFade.Cut(300, 300)));
            foreach (var hidden in new[] { 1.0, 2, 8, 20 }.Where(h => !ItemSize.IsSliver(row - h, row)))
            {
                var bottom = 300 + hidden;
                Assert.InRange(ListFade.Opacity(bottom - row, bottom, 300, moreBelow: true), ListFade.Floor, 0.79);
                Assert.InRange(ListFade.Cut(bottom, 300), 0.7, 0.79);
            }
        }
    }

    [Fact]
    public void S1281_rows_fade_toward_the_bottom_only_while_more_is_below()
    {
        Assert.Equal(1, ListFade.Opacity(0, 40, 200, moreBelow: true));
        Assert.Equal(1, ListFade.Opacity(160, 200, 200, moreBelow: false));
        Assert.Equal(ListFade.Floor, ListFade.Opacity(200, 240, 200, moreBelow: true));

        var near = ListFade.Opacity(170, 210, 200, moreBelow: true);
        var nearer = ListFade.Opacity(180, 220, 200, moreBelow: true);
        Assert.InRange(near, ListFade.Floor, 1);
        Assert.True(nearer < near);

        Assert.True(ListFade.MoreBelow(200, 400));
        Assert.False(ListFade.MoreBelow(400.2, 400));
    }

    [Fact]
    public void S20852_the_fade_hides_exactly_what_the_one_rule_calls_a_sliver()
    {
        foreach (var length in new[] { 28.0, 30, 44, 60, 90, 150 })
        {
            for (var shows = 0.25; shows < length; shows += 0.25)
            {
                Assert.Equal(ItemSize.IsSliver(shows, length), ListFade.Opacity(100, 100 + length, 100 + shows, moreBelow: true) == 0);
            }
        }
    }

    [Fact]
    public void S20852_no_second_threshold_for_a_sliver_stands_in_the_source()
    {
        var found = RepoFiles.CSharp(RepoFiles.Src)
            .Where(file => Path.GetFileName(file) != "ItemSize.cs" && Regex.IsMatch(File.ReadAllText(file), @"/ 3(?:\.0)?\)* \+ LayoutMath\.Tolerance"))
            .Select(Path.GetFileName)
            .ToList();
        Assert.True(found.Count == 0, $"ask ItemSize.IsSliver ([S-20795]): {string.Join(", ", found)}");
        Assert.Matches(@"/ 3\) \+ LayoutMath\.Tolerance", File.ReadAllText(Path.Combine(RepoFiles.Src, "Themia.Sdk", "Widgets", "ItemSize.cs")));
    }
}
