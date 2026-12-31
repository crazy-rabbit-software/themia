using Themia.Core.Widgets;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-24893] The apps this PC has, as Start lists them (<see cref="IWidgetHost.InstalledApps"/>): what the apps widget shows and what a
/// Start-menu app dropped on a widget is matched against. The walk stays host code.
/// </summary>
public interface IInstalledApps
{
    /// <summary>At most <paramref name="maxCount"/> apps. <b>Background work</b>: two directory trees, never on the UI thread.</summary>
    IReadOnlyList<InstalledApp> Read(int maxCount, CancellationToken token);

    /// <summary>The list every widget shares, by name; null before its first read. UI thread.</summary>
    IReadOnlyList<InstalledApp>? Current { get; }

    /// <summary>Listen to that list: <paramref name="changed"/> runs after each read, at once where there is one, and again as an app comes or goes. Dispose to stop. UI thread.</summary>
    IDisposable Subscribe(Action changed);

    /// <summary>Read it again. UI thread.</summary>
    void Refresh();
}
