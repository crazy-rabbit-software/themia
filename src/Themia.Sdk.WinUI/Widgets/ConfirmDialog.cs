using Microsoft.UI;
using Microsoft.UI.Xaml;
using Themia.Core.Diagnostics;

namespace Themia.App.Widgets;

/// <summary>
/// [S-1500] [S-3727] The one "are you sure?" of Themia, a widget's and a settings page's alike: Windows' own dialog over the window
/// that asks (owner, 2026-12-25: "these kinds of confirmations should be done via system modals"), with the action and Cancel, the
/// default. Cancel, Escape, a closed dialog and one that could not be shown are all "no".
/// </summary>
public static class ConfirmDialog
{
    private const string Scope = "confirm";

    /// <summary>Shows the dialog over a window (its handle, the question, what goes with it, the action's words); the host's, installed as it starts.</summary>
    public static Func<nint, string, string?, string, Task<bool>>? Shown { get; set; }

    /// <summary>Ask over the window <paramref name="asking"/> stands in: true on <paramref name="action"/> alone. Never throws.</summary>
    public static async Task<bool> AskAsync(UIElement asking, string question, string action, string? detail = null)
    {
        ArgumentNullException.ThrowIfNull(asking);
        if (asking.XamlRoot?.ContentIslandEnvironment is { } island)
        {
            return await OverAsync(Win32Interop.GetWindowFromWindowId(island.AppWindowId), question, detail, action).ConfigureAwait(true);
        }

        Log.Warn(Scope, $"no window to ask '{action}' over; nothing was changed");
        return false;
    }

    /// <summary>Ask over a window by its handle, as <see cref="AskAsync"/> does. Never throws.</summary>
    public static async Task<bool> OverAsync(nint owner, string question, string? detail, string action)
    {
        try
        {
            if (Shown is { } shown)
            {
                return await shown(owner, question, detail, action).ConfigureAwait(true);
            }

            // Refusing beats destroying something unasked.
            Log.Warn(Scope, $"nothing to ask '{action}' with; nothing was changed");
            return false;
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"the question before '{action}' could not be shown; nothing was changed", ex);
            return false;
        }
    }
}
