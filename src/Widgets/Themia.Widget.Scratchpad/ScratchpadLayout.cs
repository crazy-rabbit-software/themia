using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;

namespace Themia.Core.Widgets;

/// <summary>[S-21717] The size a new scratchpad gets: as wide as its whole tool row, the pad and the row under the title bar.</summary>
public static class ScratchpadLayout
{
    /// <summary>A new pad with its tools, the title bar's band aside.</summary>
    public static readonly SizeDip Natural = new(300, 200);

    public static WidgetSizing Sizing(ScratchpadConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HeadLayout.Over(WidgetSizing.Of(Natural.Width, Natural.Height), config.Head);
    }
}
