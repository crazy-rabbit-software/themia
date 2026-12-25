using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>
/// [S-5584] An own icon renamed, as a step of the undo log: its label is its widget's content, which no layout step restores
/// (<see cref="LayoutShape"/>), so the step carries the two names and sets them itself.
/// </summary>
/// <param name="Widget">The icon's widget.</param>
/// <param name="Before">The name it was drawn with; the target's own clears the label again.</param>
/// <param name="After">The name it was given.</param>
public sealed record OwnIconNameStep(string Widget, string Before, string After) : IUndoEffect
{
    /// <summary>Give the icon the name the undo (or the redo) wants; false when it is no longer there.</summary>
    public bool Apply(AppState state, bool undo)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Views.SelectMany(v => v.Widgets).FirstOrDefault(w => string.Equals(w.Id, Widget, StringComparison.Ordinal))?.Config is not IDesktopItemConfig config)
        {
            return false;
        }

        config.RenameOwn(undo ? Before : After);
        return true;
    }
}
