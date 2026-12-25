using System.Diagnostics;
using Microsoft.UI.Xaml.Media;

namespace Themia.App.Shell;

/// <summary>
/// [S-23502] [S-23864] Cards built a few a frame: every frame gives <see cref="SliceMs"/> to building, at least one card, and then draws, so
/// a press is answered by the next frame however many cards follow it. The one such loop: a view's cards
/// (<c>DesktopWindow.Build</c>) and a gallery's (<c>WidgetGalleryView</c>).
/// </summary>
/// <param name="build">Builds one. It catches what a card throws: no exception leaves a frame's callback.</param>
/// <param name="sliced">After each frame's share: those built, and whether they were the last.</param>
/// <param name="ready">Asked before each frame's share: false, and nothing is built in it (the caller took the build over).</param>
internal sealed class FrameBuild<T>(Action<T> build, Action<IReadOnlyList<T>, bool> sliced, Func<bool>? ready = null)
{
    /// <summary>What one frame gives to building: with the cards' layout and drawing after it the frame stays near the display's pace.</summary>
    public const double SliceMs = 10;

    private List<T> _left = [];
    private bool _skip;

    /// <summary>What is still to be built, the next one first.</summary>
    public IReadOnlyList<T> Left => _left;

    public bool Busy { get; private set; }

    /// <summary>Build <paramref name="items"/> from the next frame on; <paramref name="afterFrame"/>: that frame is drawn first, without any.</summary>
    public void Start(IEnumerable<T> items, bool afterFrame = false)
    {
        Drop();
        _left = [.. items];
        if (_left.Count == 0)
        {
            return;
        }

        _skip = afterFrame;
        Busy = true;
        CompositionTarget.Rendering += OnFrame;
    }

    /// <summary>What is left in another order, those that matter most first.</summary>
    public void Order(Func<T, int> rank) => _left = [.. _left.OrderBy(rank)];

    /// <summary>Build no further.</summary>
    public void Drop()
    {
        if (Busy)
        {
            Busy = false;
            CompositionTarget.Rendering -= OnFrame;
        }

        _left = [];
    }

    /// <summary>Build all that is left now.</summary>
    public void Finish()
    {
        if (Busy)
        {
            Slice(double.PositiveInfinity);
        }
    }

    private void OnFrame(object? sender, object args)
    {
        if (_skip)
        {
            _skip = false;
            return;
        }

        if (Busy && (ready?.Invoke() ?? true))
        {
            Slice(SliceMs);
        }
    }

    private void Slice(double most)
    {
        var from = Stopwatch.GetTimestamp();
        var left = _left;
        var built = 0;
        while (built < left.Count && ReferenceEquals(left, _left) && (built == 0 || Stopwatch.GetElapsedTime(from).TotalMilliseconds < most))
        {
            build(left[built]);
            built++;
        }

        if (!ReferenceEquals(left, _left))
        {
            // What one of them did ended this build (its gallery closed), or began another.
            return;
        }

        var these = _left.GetRange(0, built);
        _left.RemoveRange(0, built);
        var last = _left.Count == 0;
        if (last)
        {
            Drop();
        }

        sliced(these, last);
    }
}
