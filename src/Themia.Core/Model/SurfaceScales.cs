namespace Themia.Core.Model;

/// <summary>What a display pass does about the scale one surface's window stands at.</summary>
public enum ScaleStep
{
    /// <summary>Nothing: it is the display's, or one of them is not known, or it is given up on already.</summary>
    None,

    /// <summary>Another than the display's: what Windows sent the window may still be waiting. One more pass, behind it, looks again.</summary>
    LookAgain,

    /// <summary>Still the same wrong one after that: the surface is closed and the pass makes it anew.</summary>
    MakeAnew,

    /// <summary>The one made for this scale stands at another too: said once and left.</summary>
    GiveUp,
}

/// <summary>
/// [S-24845] Whether each surface's window follows its display's scale (issue 220: two changes of it in quick succession, 250 %
/// and then 225 %, left the window at 240 DPI on a display at 216, and what it draws over the wallpaper was black until the app
/// ended). A window made anew is made at the display's scale. Never on the first look: a window that is only not told yet keeps
/// its cards. Once for a scale: where a new window does not follow either, the next pass would find the same again, for ever.
/// </summary>
public sealed class SurfaceScales
{
    private readonly Dictionary<string, (uint Display, uint Window)> _seen = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (uint Display, bool Said)> _remade = new(StringComparer.Ordinal);

    /// <summary>One surface in a display pass.</summary>
    /// <param name="id">Its display ([S-842]).</param>
    /// <param name="display">The DPI Windows reports for the display; 0 when it could not be read.</param>
    /// <param name="window">The DPI Windows reports for the surface's window; 0 when it could not be read.</param>
    public ScaleStep Judge(string id, uint display, uint window)
    {
        ArgumentNullException.ThrowIfNull(id);

        if (display == 0 || window == 0)
        {
            return ScaleStep.None;
        }

        if (display == window)
        {
            _seen.Remove(id);
            _remade.Remove(id);
            return ScaleStep.None;
        }

        if (_remade.TryGetValue(id, out var remade) && remade.Display == display)
        {
            _remade[id] = (display, true);
            return remade.Said ? ScaleStep.None : ScaleStep.GiveUp;
        }

        if (!_seen.TryGetValue(id, out var seen) || seen != (display, window))
        {
            _seen[id] = (display, window);
            return ScaleStep.LookAgain;
        }

        _seen.Remove(id);
        _remade[id] = (display, false);
        return ScaleStep.MakeAnew;
    }
}
