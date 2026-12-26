using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Widget.Scratchpad.Tests;

/// <summary>[S-24594] Clear everything asks nothing, so an undo must bring back every stroke, in its order.</summary>
public sealed class PadHistoryTests
{
    private static InkStroke Stroke(int at) => new() { Points = [at / 10d, 0.5] };

    private static List<InkStroke> Drawing(int count) => [.. Enumerable.Range(0, count).Select(Stroke)];

    [Fact]
    public void S24594_undo_brings_back_everything_that_was_cleared()
    {
        var strokes = Drawing(5);
        List<InkStroke> before = [.. strokes];
        var history = new PadHistory();

        Assert.True(history.Clear(strokes));
        Assert.Empty(strokes);
        Assert.Equal(before, history.Kept);
        Assert.True(history.Undo(strokes));
        Assert.Equal(before, strokes);
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void S24594_an_empty_pad_has_nothing_to_clear_nor_to_undo()
    {
        var history = new PadHistory();
        Assert.False(history.Clear([]));
        Assert.False(history.CanUndo);
        Assert.False(history.Undo([]));
    }

    [Fact]
    public void S24594_what_was_drawn_after_a_clear_goes_first_then_the_drawing_is_back()
    {
        var strokes = Drawing(3);
        List<InkStroke> before = [.. strokes];
        var history = new PadHistory();
        history.Clear(strokes);
        strokes.Add(Stroke(9));
        history.Drew();

        history.Undo(strokes);
        Assert.Empty(strokes);
        history.Undo(strokes);
        Assert.Equal(before, strokes);
    }

    [Fact]
    public void S24594_a_sweep_of_the_eraser_is_one_step_and_each_stroke_returns_to_its_place()
    {
        var strokes = Drawing(6);
        List<InkStroke> before = [.. strokes];
        var history = new PadHistory();
        List<(int, InkStroke)> taken = [];
        // As a drag meets them: not in the drawing's order, and each from the index it then has.
        foreach (var index in new[] { 4, 1, 1, 2 })
        {
            taken.Add((index, strokes[index]));
            strokes.RemoveAt(index);
        }

        history.Erased(taken);
        Assert.True(history.Undo(strokes));
        Assert.Equal(before, strokes);
        history.Erased([]);
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void S24594_only_the_last_steps_are_kept()
    {
        var strokes = new List<InkStroke>();
        var history = new PadHistory();
        for (var i = 0; i < PadHistory.Depth + 5; i++)
        {
            strokes.Add(Stroke(i));
            history.Drew();
        }

        while (history.Undo(strokes))
        {
        }

        Assert.Equal(5, strokes.Count);
    }
}
