namespace Themia.Core.Widgets;

/// <summary>
/// [S-13060] When a press is a drag: the one threshold of the card's move and of the parts that wait for the release to tell a
/// click from a drag (a slider's track).
/// </summary>
public static class PressGesture
{
    /// <summary>DIPs the pointer must travel, on either axis, before a press is a drag rather than a click.</summary>
    public const double DragThreshold = 3;

    /// <summary>Whether the pointer has travelled far enough from the press to be a drag.</summary>
    public static bool Travelled(double dx, double dy)
        => !double.IsFinite(dx) || !double.IsFinite(dy) || Math.Abs(dx) >= DragThreshold || Math.Abs(dy) >= DragThreshold;
}

/// <summary>
/// [S-5530] A double-click by its presses alone, as Windows tells one: the second press on the same thing within Windows' double-click
/// time, near the first. Never by the framework's tap gestures: those end when the hand moves a hair, the pressed picture is
/// drawn anew or the window is activated between press and release, and the double-click then does nothing. The times are the
/// pointer events' own, so a press that waited for a busy thread still counts. Pure; one per thing.
/// </summary>
public sealed class DoublePress
{
    /// <summary>DIPs the second press may be from the first, on either axis, with the mouse.</summary>
    public const double Near = 8;

    /// <summary>The same for a finger or a pen.</summary>
    public const double NearTouch = 24;

    private ulong? _first;
    private double _x;
    private double _y;

    /// <summary>
    /// A press at (<paramref name="x"/>, <paramref name="y"/>), <paramref name="at"/> microseconds on the pointer's clock: true for the
    /// second of two, within <paramref name="within"/> milliseconds. A third is a first again.
    /// </summary>
    public bool Press(ulong at, double x, double y, uint within, bool touch)
    {
        var near = touch ? NearTouch : Near;
        var second = _first is { } first && at >= first && at - first <= within * 1000UL
            && Math.Abs(x - _x) <= near && Math.Abs(y - _y) <= near;
        (_first, _x, _y) = (second ? null : at, x, y);
        return second;
    }
}

/// <summary>What a track does with a pointer step (<see cref="TrackPress"/>).</summary>
public enum TrackStep
{
    /// <summary>Nothing yet: the press may still be a click.</summary>
    Wait,

    /// <summary>A click: the value jumps to where the track was pressed.</summary>
    Click,

    /// <summary>The track follows the pointer.</summary>
    Follow,
}

/// <summary>
/// [S-13060] A press on a slider's track, outside its thumb: let go without moving, it is a click that jumps to where it was
/// pressed; moved past <see cref="PressGesture.DragThreshold"/>, the track follows the pointer. Pure; one per track.
/// </summary>
public sealed class TrackPress
{
    private double _x;
    private double _y;

    /// <summary>Whether a press on the track waits for its release or its drag.</summary>
    public bool Pending { get; private set; }

    /// <summary>Whether the track follows the pointer.</summary>
    public bool Following { get; private set; }

    /// <summary>Where the waiting press was, in the track's own coordinates.</summary>
    public (double X, double Y) At => (_x, _y);

    /// <summary>A left press on the track at (<paramref name="x"/>, <paramref name="y"/>): it waits.</summary>
    public void Press(double x, double y)
    {
        (_x, _y) = (x, y);
        Pending = true;
        Following = false;
    }

    /// <summary>A move the track still holds.</summary>
    public TrackStep Move(double x, double y)
    {
        Following |= Pending && PressGesture.Travelled(x - _x, y - _y);
        return Following ? TrackStep.Follow : TrackStep.Wait;
    }

    /// <summary>The release reached the track: a click where it was pressed, or the end of a drag the track followed (its last point).</summary>
    public TrackStep Release()
    {
        var step = !Pending ? TrackStep.Wait : Following ? TrackStep.Follow : TrackStep.Click;
        Lost();
        return step;
    }

    /// <summary>The track lost the pointer (the window went): nothing happens.</summary>
    public void Lost()
    {
        Pending = false;
        Following = false;
    }
}

/// <summary>[S-13060] Where on a slider's track a point falls, as WinUI's slider places its thumb at a click (its <c>MoveThumbToPoint</c>).</summary>
public static class SliderTrack
{
    /// <summary>
    /// The value at <paramref name="offset"/> along a track <paramref name="length"/> long whose thumb is
    /// <paramref name="thumb"/> long (the thumb's middle never comes nearer an end than half of it), from
    /// <paramref name="minimum"/> to <paramref name="maximum"/>, on the nearest whole <paramref name="step"/>;
    /// <paramref name="reversed"/> runs it the other way.
    /// </summary>
    public static double ValueAt(double offset, double length, double thumb, double minimum, double maximum, double step, bool reversed = false)
    {
        if (!double.IsFinite(offset) || !double.IsFinite(length) || maximum <= minimum)
        {
            return minimum;
        }

        var clickable = Math.Max(length - thumb, 1);
        var fraction = Math.Clamp((offset - (thumb / 2)) / clickable, 0, 1);
        if (reversed)
        {
            fraction = 1 - fraction;
        }

        var value = minimum + (fraction * (maximum - minimum));
        if (!(step > 0))
        {
            return value;
        }

        var steps = value / step;
        var next = Math.Min(maximum, Math.Ceiling(steps) * step);
        var previous = Math.Max(minimum, Math.Floor(steps) * step);
        return next - value < value - previous ? next : previous;
    }
}
