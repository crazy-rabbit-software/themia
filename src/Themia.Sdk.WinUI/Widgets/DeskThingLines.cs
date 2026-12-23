using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Sdk.WinUI;

/// <summary>[S-21767] "Show as desktop icon" in the menu of a list's drive or device: the one line every list of them has.</summary>
public static class DeskThingLines
{
    /// <summary>The line that puts <paramref name="thing"/> on the desktop <paramref name="host"/>'s card is on, as an icon.</summary>
    public static ItemMenuEntry Show(IWidgetHost host, DeskThing thing)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(thing);
        return Show(() => host.DesktopItems.ShowThing(thing));
    }

    /// <summary>The line with what it does given.</summary>
    public static ItemMenuEntry Show(Action show) => new(Glyphs.Pin, Str.Desktop_Thing_Show.Text(), show);
}
