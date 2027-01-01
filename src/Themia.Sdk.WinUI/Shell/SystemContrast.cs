using Windows.UI.ViewManagement;

namespace Themia.App.Shell;

/// <summary>[S-24941] The one answer to whether Windows' contrast theme is on: no shadow is drawn then, a line stands in its place.</summary>
public static class SystemContrast
{
    private static readonly AccessibilitySettings Settings = new();

    public static bool On => Held ?? Settings.HighContrast;

    /// <summary>Renders: held on or off, whatever Windows says.</summary>
    internal static bool? Held { get; set; }
}
