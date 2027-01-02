using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-24956] The places of files that went from the desktop a moment ago, for one that comes back under its name. Many programs save by
/// writing a new file and putting it in the old one's place, which the desktop may be read in the middle of: the file is gone in one
/// read and new in the next. Its icon goes back where it stood, on its view, in its fence. A file the user deleted here is none.
/// Nothing waits on a clock: the user's next gesture on the desktop ends it (<see cref="Clear"/>), and what comes after that is new.
/// </summary>
public sealed class DesktopReturns
{
    private readonly Dictionary<string, (DesktopHome Home, string? Now)> _left = new(DesktopItemKeys.Comparer);

    /// <summary>Whether a place is kept for <paramref name="key"/>.</summary>
    public bool Holds(string key) => _left.ContainsKey(key);

    /// <summary>The name the file <paramref name="key"/> was given when it went (a program's own copy of the old one), or null.</summary>
    public string? RenamedTo(string key) => _left.GetValueOrDefault(key).Now;

    /// <summary>Where the icon of <paramref name="key"/> goes back to, or null.</summary>
    public DesktopLandingSpot? Of(AppState state, string key)
    {
        ArgumentNullException.ThrowIfNull(state);
        return _left.TryGetValue(key, out var left) && state.FindView(left.Home.ViewId) is not null ? DesktopHomes.Back(left.Home) : null;
    }

    /// <summary>
    /// Before <paramref name="plan"/> is carried out: the places of what it takes from <paramref name="state"/> or gives another name,
    /// but of the keys <paramref name="deleted"/> here by the user.
    /// </summary>
    public void Note(AppState state, DesktopPlan plan, IReadOnlySet<string>? deleted = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(plan);
        var renamed = new Dictionary<string, string>(DesktopItemKeys.Comparer);
        foreach (var (before, after) in plan.Renames)
        {
            renamed.TryAdd(before, after);
        }

        foreach (var (key, home) in state.Views.SelectMany(DesktopHomes.On).ToList())
        {
            var gone = home.Widget is { } widget && plan.Gone.Contains(widget.Id);
            var moves = renamed.TryGetValue(key, out var now);

            // The icon goes back to the file it was of: the program's copy of it leaves no place of its own.
            var back = now is not null && DesktopItemKeys.Comparer.Equals(RenamedTo(now), key);
            if ((moves || gone) && !back && deleted?.Contains(key) != true)
            {
                _left[key] = (home, now);
            }
        }
    }

    /// <summary>Once <paramref name="plan"/> is carried out: what came back is waited for no longer.</summary>
    public void Done(DesktopPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        foreach (var key in plan.Arrivals.Select(item => item.Key).Concat(plan.Renames.Select(r => r.New)))
        {
            _ = _left.Remove(key); // ignore: most arrivals are new
        }
    }

    /// <summary>The user went on: nothing that comes now is a file coming back.</summary>
    public void Clear() => _left.Clear();
}
