using Themia.App.Shell;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-24621] The views as the display a card is on offers them: what the View switcher lists and asks for. Every view in the user's
/// order, whatever the display's view bar leaves out.
/// </summary>
public interface IDisplayViews
{
    /// <summary>The views now, the one this display shows marked.</summary>
    IReadOnlyList<ViewBarItem> Items { get; }

    /// <summary>The views, their looks or the one shown changed. On the UI thread.</summary>
    event Action? Changed;

    /// <summary>Show <paramref name="viewId"/> on this display, its animation from the last press as from the view bar.</summary>
    void Show(string viewId);

    /// <summary>Copy <paramref name="viewId"/> and show the copy here, as the view bar's menu does.</summary>
    void Duplicate(string viewId);

    /// <summary>The Views page at <paramref name="viewId"/>'s card.</summary>
    void OpenSettings(string viewId);
}

/// <summary>No display: a render's, a picture's or a placement's card. What it shows is its sample's.</summary>
public sealed class NoDisplayViews : IDisplayViews
{
    public static NoDisplayViews Instance { get; } = new();

    private NoDisplayViews()
    {
    }

    public IReadOnlyList<ViewBarItem> Items => [];

    public event Action? Changed
    {
        add
        {
            // ignore: nothing here ever changes
        }

        remove
        {
            // ignore: nothing was added
        }
    }

    public void Show(string viewId)
    {
        // ignore: there is no display to show it on
    }

    public void Duplicate(string viewId)
    {
        // ignore: there is no view to copy
    }

    public void OpenSettings(string viewId)
    {
        // ignore: a picture opens no page
    }
}
