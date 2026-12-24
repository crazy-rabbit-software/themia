using Themia.Core.Model;
using Themia.Sdk.WinUI;
using Themia.Widget.Ping;

namespace Themia.App.Shell.Config;

/// <summary>[S-1175] The ping meter's options, all on its page ([S-3719]): the host ([S-109]), the time span ([S-20965]). It has no settings page.</summary>
internal static class PingMenu
{
    public static void Lines(WidgetMenuLines menu, PingConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        menu.Lines.Add(PingHostLine.Line(menu, config.Host, value => config.Host = value));
        MeterMenuLines.Span(menu, config);
    }
}
