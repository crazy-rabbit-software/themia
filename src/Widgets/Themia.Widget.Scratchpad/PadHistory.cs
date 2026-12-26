using Themia.Core.Model;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-24594] What was done on a pad, newest last, and how each step is taken back: a stroke drawn, one sweep of the eraser, everything cleared.
/// It works on the drawing's own list of strokes. Pure.
/// </summary>
public sealed class PadHistory
{
    /// <summary>How many steps back the pad remembers. Enough to undo a bad minute, not a session.</summary>
    public const int Depth = 32;

    /// <summary>One step: the strokes it took away with the index each came from, in the order they go back; none: a stroke was drawn.</summary>
    private readonly List<IReadOnlyList<(int Index, InkStroke Stroke)>> _steps = [];

    public bool CanUndo => _steps.Count > 0;

    /// <summary>The strokes an undo can bring back.</summary>
    public IEnumerable<InkStroke> Kept => _steps.SelectMany(step => step).Select(taken => taken.Stroke);

    /// <summary>Another drawing is on the pad.</summary>
    public void Forget() => _steps.Clear();

    /// <summary>A stroke was added at the end.</summary>
    public void Drew() => Remember([]);

    /// <summary>One sweep took <paramref name="taken"/> away, in this order, each from the index it then had.</summary>
    public void Erased(IReadOnlyList<(int Index, InkStroke Stroke)> taken)
    {
        ArgumentNullException.ThrowIfNull(taken);
        if (taken.Count > 0)
        {
            // Back in the opposite order, so each lands at the index it was taken from.
            Remember([.. taken.Reverse()]);
        }
    }

    /// <summary>Take every stroke off <paramref name="strokes"/>, as one step; false: there is none.</summary>
    public bool Clear(List<InkStroke> strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        if (strokes.Count == 0)
        {
            return false;
        }

        Remember([.. strokes.Select((stroke, index) => (index, stroke))]);
        strokes.Clear();
        return true;
    }

    /// <summary>Take the last step back in <paramref name="strokes"/>; false: there is none.</summary>
    public bool Undo(List<InkStroke> strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        if (_steps.Count == 0)
        {
            return false;
        }

        var step = _steps[^1];
        _steps.RemoveAt(_steps.Count - 1);
        if (step.Count == 0 && strokes.Count > 0)
        {
            strokes.RemoveAt(strokes.Count - 1);
        }

        foreach (var (index, stroke) in step)
        {
            strokes.Insert(Math.Clamp(index, 0, strokes.Count), stroke);
        }

        return true;
    }

    private void Remember(IReadOnlyList<(int Index, InkStroke Stroke)> step)
    {
        _steps.Add(step);
        if (_steps.Count > Depth)
        {
            _steps.RemoveAt(0);
        }
    }
}
