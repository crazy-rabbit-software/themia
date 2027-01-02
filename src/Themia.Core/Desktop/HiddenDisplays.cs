using Themia.Core.Model;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-24969] The displays a double-click emptied, each with the view it showed then. Never stored: Themia started again shows
/// everything. A display that shows another view shows it whole. Pure; the host's one.
/// </summary>
public sealed class HiddenDisplays
{
    private readonly Dictionary<string, string> _views = new(StringComparer.Ordinal);

    /// <summary>Whether <paramref name="displayId"/> shows nothing of <paramref name="viewId"/>, the view on it now.</summary>
    public bool Hides(string displayId, string viewId) => _views.TryGetValue(displayId, out var view) && view == viewId;

    public void Hide(string displayId, string viewId) => _views[displayId] = viewId;

    /// <summary>The display shows everything again. Whether it did not.</summary>
    public bool Show(string displayId) => _views.Remove(displayId);

    /// <summary>Something is put on <paramref name="viewId"/>: every display that hides it shows it again ([S-24804]). Whether one did.</summary>
    public bool ShowView(string viewId)
    {
        var hiding = _views.Where(v => v.Value == viewId).Select(v => v.Key).ToList();
        hiding.ForEach(id => _views.Remove(id));
        return hiding.Count > 0;
    }

    /// <summary>Whether a display shows nothing.</summary>
    public bool Any => _views.Count > 0;

    /// <summary>Every display shows everything again. Whether one did not.</summary>
    public bool ShowAll()
    {
        var any = _views.Count > 0;
        _views.Clear();
        return any;
    }

    /// <summary>After a change: a display that shows another view than the hidden one is forgotten, so that going back to it shows it whole.</summary>
    public void Follow(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        foreach (var (display, view) in _views.ToList())
        {
            if (state.ViewForMonitor(display).Id != view)
            {
                _views.Remove(display);
            }
        }
    }
}
