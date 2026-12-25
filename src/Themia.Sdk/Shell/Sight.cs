using Themia.Core.Diagnostics;

namespace Themia.Core.Shell;

/// <summary>
/// [S-23906] Whether anybody can see a surface's widgets. What is drawn many times a minute (a second hand, a meter) is not drawn while a
/// window covers the display, and once, with what is true by then, when it is in sight again.
/// <para>
/// It is asked by those who would draw, so nothing wakes to find out: with nobody drawing there is nothing to save. UI thread only.
/// </para>
/// </summary>
/// <param name="look">Whether the surface can be seen now; asked before every draw, so cheap.</param>
public sealed class Sight(Func<bool> look)
{
    private const string Scope = "sight";

    private readonly Dictionary<object, Action> _missed = [];

    /// <summary>Whether it could be seen at the last look.</summary>
    public bool Seen { get; private set; } = true;

    /// <summary>
    /// Whether <paramref name="who"/> is to leave its drawing out now: nobody sees it. <paramref name="again"/> draws it once the surface is
    /// in sight again, the last one given alone.
    /// </summary>
    public bool Misses(object who, Action again)
    {
        ArgumentNullException.ThrowIfNull(who);
        ArgumentNullException.ThrowIfNull(again);
        if (Look())
        {
            return false;
        }

        _missed[who] = again;
        return true;
    }

    /// <summary>Look now: something happened that may have covered or uncovered the surface. Back in sight, what was missed is drawn before this returns.</summary>
    public bool Look()
    {
        var before = Seen;
        Seen = look();
        if (Seen && !before)
        {
            var missed = _missed.Values.ToArray();
            _missed.Clear();
            foreach (var again in missed)
            {
                try
                {
                    again();
                }
                catch (Exception ex)
                {
                    // One widget that cannot draw must not keep the others at what they showed.
                    Log.Error(Scope, "drawing what was missed while covered failed", ex);
                }
            }
        }

        return Seen;
    }

    /// <summary><paramref name="who"/> is gone: nothing is drawn for it any more.</summary>
    public void Forget(object who) => _missed.Remove(who);
}
