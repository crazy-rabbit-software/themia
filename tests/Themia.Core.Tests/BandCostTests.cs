using Themia.Core.Desktop;
using Themia.Core.Widgets;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-25156] What a move of the pointer costs while a selection rectangle is drawn: the icons it took or let go, and nothing where it
/// covers what it covered. Counted, never timed: these hold on a busy machine.
/// </summary>
public sealed class BandCostTests
{
    private static DesktopSelection Laid(int count)
    {
        var selection = new DesktopSelection();
        selection.SetLayout(
            Enumerable.Range(0, count).Select(i => new DesktopBox($@"C:\d\{i:000}.txt", 0, i / 10 * 100, i % 10 * 100, 80, 80)),
            key => key);
        return selection;
    }

    private static string Key(int i) => $@"C:\d\{i:000}.txt";

    [Fact]
    public void S25156_the_band_names_the_icons_it_took_or_let_go_and_no_other()
    {
        var selection = Laid(300);
        selection.BeginBand(ctrl: false, shift: false);

        Assert.Equal([Key(0), Key(1)], selection.Band(DesktopBand.Hits(new BandRect(0, 0, 50, 150), selection.Boxes)).Order());

        // One more: it, and the one the focus left.
        Assert.Equal([Key(1), Key(2)], selection.Band(DesktopBand.Hits(new BandRect(0, 0, 50, 250), selection.Boxes)).Order());

        // Drawn back to the first: the two let go and the one the focus went to.
        Assert.Equal([Key(0), Key(1), Key(2)], selection.Band(DesktopBand.Hits(new BandRect(0, 0, 50, 50), selection.Boxes)).Order());
        Assert.Equal([Key(0)], selection.Selected);

        // Off all of them.
        Assert.Equal([Key(0)], selection.Band([]));
        Assert.Empty(selection.Selected);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(300)]
    public void S25156_a_move_that_touches_nothing_new_changes_nothing_and_allocates_nothing(int count)
    {
        var selection = Laid(count);
        var hits = new List<string>();
        selection.BeginBand(ctrl: false, shift: false);
        var all = new BandRect(0, 0, 5000, 5000);
        Assert.Equal(count, selection.Band(DesktopBand.Hits(all, selection.Boxes, hits)).Count);
        Assert.Empty(selection.Band(DesktopBand.Hits(all, selection.Boxes, hits)));

        // A collection another test sets off meanwhile counts what was left of this thread's buffer: the best of a few runs is its own.
        var changed = 0;
        var least = long.MaxValue;
        for (var run = 0; run < 5 && least > 0; run++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1000; i++)
            {
                changed += selection.Band(DesktopBand.Hits(all with { X2 = 5000 + i }, selection.Boxes, hits)).Count;
            }

            least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        Assert.Equal(0, least);
        Assert.Equal(0, changed);
        Assert.Equal(count, selection.Count);
    }

    /// <summary>What the band covers is the same, but something else changed the selection meanwhile: the next move puts it right, as each move did before.</summary>
    [Fact]
    public void S25156_a_selection_changed_under_the_band_is_put_right_by_its_next_move()
    {
        var selection = Laid(20);
        selection.BeginBand(ctrl: false, shift: false);
        var over = new BandRect(0, 0, 50, 150);
        selection.Band(DesktopBand.Hits(over, selection.Boxes));
        Assert.True(selection.Key(WidgetKey.SelectAll, shift: false));
        Assert.Equal(20, selection.Count);

        Assert.Equal(18, selection.Band(DesktopBand.Hits(over, selection.Boxes)).Count(k => !selection.IsSelected(k)));
        Assert.Equal([Key(0), Key(1)], selection.Selected);

        // Laid out again, with an icon less: the boxes are others, the band is asked anew.
        selection.SetLayout(selection.Boxes.Where(b => b.Key != Key(1)).ToList(), key => key);
        Assert.Equal([Key(0)], selection.Selected);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void S25156_with_shift_or_ctrl_only_what_changed_is_named(bool ctrl, bool shift)
    {
        var selection = Laid(20);
        selection.Press(Key(0), ctrl: false, shift: false);
        selection.BeginBand(ctrl, shift);

        var changed = selection.Band(DesktopBand.Hits(new BandRect(0, 0, 50, 150), selection.Boxes));

        // Shift keeps the first, so it changes with the focus alone; Ctrl lets it go.
        Assert.Equal([Key(0), Key(1)], changed.Order());
        Assert.Equal(shift ? [Key(0), Key(1)] : [Key(1)], selection.Selected);
    }

    /// <summary>
    /// The desktop's whole repaint (every icon's picture asked for again, every fence drawn, the layout read) ran at each move of the
    /// pointer: a move of the band reaches neither it nor the layout.
    /// </summary>
    [Fact]
    public void S25156_a_move_of_the_band_repaints_and_lays_out_no_desktop()
    {
        var source = File.ReadAllText(RepoFiles.At("src", "Themia.App", "Services", "AppHost.DesktopDesk.cs"));
        var from = source.IndexOf("public void DesktopBand(", StringComparison.Ordinal);
        var body = source[from..source.IndexOf("public void DesktopBandEnd(", from, StringComparison.Ordinal)];

        Assert.Contains("RepaintPicked(", body, StringComparison.Ordinal);
        Assert.DoesNotContain("RepaintDesk(", body, StringComparison.Ordinal);
        Assert.DoesNotContain("LayoutDesk(", body, StringComparison.Ordinal);
    }
}
