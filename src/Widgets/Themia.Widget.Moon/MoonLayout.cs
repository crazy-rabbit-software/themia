using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Readings;

namespace Themia.Core.Widgets;

/// <summary>[S-21267] The moon's new card: the title bar over the phases, 300 by 100 in all.</summary>
public static class MoonLayout
{
    public static WidgetSizing Sizing(MoonConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HeadLayout.Over(MeterLayout.Low, config.Head);
    }
}
