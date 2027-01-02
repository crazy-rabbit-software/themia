using Themia.Core.Geometry;
using Themia.Core.Model;

namespace Themia.Core.Shell;

/// <summary>A key that shows another view: the <paramref name="Number"/>-th (1 to 9), or with none the one <paramref name="Step"/> away (-1 or 1).</summary>
public readonly record struct ViewKey(int Number, int Step);

/// <summary>[S-904] [S-25035] Which keys show another view, in edit mode and outside it: one map.</summary>
public static class ViewKeys
{
    private const int VkLeft = 0x25;
    private const int VkRight = 0x27;
    private const int Vk1 = 0x31;
    private const int Vk9 = 0x39;
    private const int VkNumpad1 = 0x61;
    private const int VkNumpad9 = 0x69;

    /// <summary>The view key a key press is, or null. Ctrl with Alt is AltGr, and Shift with either is somebody else's.</summary>
    public static ViewKey? Decide(int virtualKey, bool shift, bool ctrl, bool alt) => (shift, ctrl, alt, virtualKey) switch
    {
        (false, true, false, >= Vk1 and <= Vk9) => new ViewKey(virtualKey - Vk1 + 1, 0),
        (false, true, false, >= VkNumpad1 and <= VkNumpad9) => new ViewKey(virtualKey - VkNumpad1 + 1, 0),
        (false, false, true, VkLeft) => new ViewKey(0, -1),
        (false, false, true, VkRight) => new ViewKey(0, 1),
        _ => null,
    };
}

/// <summary>
/// [S-25037] A sideways wheel over the empty desktop read as swipes: a touchpad's two fingers, or a wheel that tilts. One swipe is one
/// view. What a touchpad goes on sending after the fingers left is the same swipe: it ends with a pause, by turning round, or
/// when it has died down and rises again, which is the next swipe.
/// </summary>
public sealed class ViewSwipe
{
    /// <summary>How far it goes before it counts: a tilt's one notch.</summary>
    private const double Far = ViewSwitchRules.WheelNotch;

    /// <summary>No event for this long (milliseconds) ends the swipe.</summary>
    private const double Quiet = 250;

    /// <summary>So many faint events in a row, and the swipe has died down.</summary>
    private const int Faded = 3;

    private double _along;
    private double _across;
    private double? _last;

    /// <summary>The way the swipe went that showed its view (-1 or 1); 0 while it has not.</summary>
    private int _spent;
    private double _peak;
    /// <summary>How many events in a row were faint: a touchpad's are uneven, so one alone says nothing.</summary>
    private int _faint;

    /// <summary>An event of the wheel. 1: the next view, -1: the one before, 0: none.</summary>
    /// <param name="delta">As Windows reports it: a sideways wheel is positive to the right.</param>
    /// <param name="sideways">Whether it is the sideways wheel; the other one says that the fingers scroll.</param>
    /// <param name="at">When, in milliseconds.</param>
    public int Wheel(double delta, bool sideways, double at)
    {
        if (!double.IsFinite(delta) || delta == 0)
        {
            return 0;
        }

        if (_last is not { } last || at < last || at - last > Quiet)
        {
            Start();
        }

        _last = at;
        if (!sideways)
        {
            _across += Math.Abs(delta);
            return 0;
        }

        var (way, size) = (Math.Sign(delta), Math.Abs(delta));
        if (_spent != 0)
        {
            if (way == _spent && !Again(size))
            {
                return 0;
            }

            Start();
        }

        _along = Math.Sign(_along) == way ? _along + delta : delta;
        if (Math.Abs(_along) < Far || Math.Abs(_along) <= 2 * _across)
        {
            return 0;
        }

        Start();
        (_spent, _peak) = (way, size);
        return way;
    }

    /// <summary>Whether an event of <paramref name="size"/> the same way is a new push, no longer the run-out of the last.</summary>
    private bool Again(double size)
    {
        if (_faint >= Faded)
        {
            return size >= _peak / 2;
        }

        _peak = Math.Max(_peak, size);
        _faint = size <= _peak / 4 ? _faint + 1 : 0;
        return false;
    }

    private void Start() => (_along, _across, _spent, _peak, _faint) = (0, 0, 0, 0, 0);
}

/// <summary>
/// [S-25038] Two fingers on the empty desktop, moved sideways together: one view. One finger draws the selection rectangle there, as
/// the mouse does ([S-5544]), so it is no swipe.
/// </summary>
public sealed class TouchSwipe
{
    /// <summary>How far each finger goes (DIPs).</summary>
    private const double Far = 48;

    private readonly Dictionary<uint, (double FromX, double FromY, double X, double Y)> _fingers = [];
    private bool _over;

    /// <summary>A finger came down. True when there are two or more: what the first one began is no selection.</summary>
    public bool Press(uint finger, double x, double y)
    {
        _fingers[finger] = (x, y, x, y);

        // Both count from here: what the first did alone before is no part of it.
        foreach (var (id, at) in _fingers.ToList())
        {
            _fingers[id] = (at.X, at.Y, at.X, at.Y);
        }

        _over |= _fingers.Count > 2;
        return _fingers.Count > 1;
    }

    /// <summary>A finger moved. 1: the next view (the fingers go left, as a page is turned), -1: the one before, 0: none.</summary>
    public int Move(uint finger, double x, double y)
    {
        if (!_fingers.TryGetValue(finger, out var was))
        {
            return 0;
        }

        _fingers[finger] = was with { X = x, Y = y };
        if (_over || _fingers.Count != 2)
        {
            return 0;
        }

        var moved = _fingers.Values.Select(f => (X: f.X - f.FromX, Y: f.Y - f.FromY)).ToList();
        var way = Math.Sign(moved[0].X);
        if (!moved.TrueForAll(m => Math.Sign(m.X) == way && Math.Abs(m.X) >= Far && Math.Abs(m.X) > 2 * Math.Abs(m.Y)))
        {
            return 0;
        }

        _over = true;
        return -way;
    }

    /// <summary>A finger went up, or its touch was taken away. The next swipe begins once all of them are gone.</summary>
    public void Release(uint finger)
    {
        _ = _fingers.Remove(finger); // ignore: one that came down elsewhere
        _over = _fingers.Count > 0;
    }
}

/// <summary>[S-25039] The side edges of a display, where a widget or an icon held for a moment goes on to another view.</summary>
public static class ViewEdge
{
    /// <summary>How near the edge counts (DIPs).</summary>
    public const double Near = 12;

    /// <summary>How long it is held there before the first view comes.</summary>
    public static readonly TimeSpan First = TimeSpan.FromMilliseconds(650);

    /// <summary>And before each one after it, held on: long enough to let go on the view that came.</summary>
    public static readonly TimeSpan Next = TimeSpan.FromMilliseconds(1200);

    /// <summary>
    /// The edge the pointer is at (all in physical pixels): -1 left, 1 right, 0 none. An edge another display stands beside at the
    /// pointer's height is the way to that display, never a view's.
    /// </summary>
    /// <param name="workArea">The edges are the visible desktop's: a taskbar standing at a side is no part of it.</param>
    /// <param name="displays">Every display, this one too.</param>
    public static int Side(DeviceRect display, DeviceRect workArea, IEnumerable<DeviceRect> displays, double x, double y, double scale)
    {
        ArgumentNullException.ThrowIfNull(displays);
        static bool Holds(DeviceRect r, double x, double y) => x >= r.X && x < r.X + r.Width && y >= r.Y && y < r.Y + r.Height;
        if (!Holds(display, x, y))
        {
            return 0;
        }

        var near = Near * (double.IsFinite(scale) && scale > 0 ? scale : 1);
        var side = x < workArea.X + near ? -1 : x >= workArea.X + workArea.Width - near ? 1 : 0;
        var beside = side < 0 ? display.X - 1 : display.X + display.Width;
        return side == 0 || displays.Any(d => Holds(d, beside, y)) ? 0 : side;
    }
}
