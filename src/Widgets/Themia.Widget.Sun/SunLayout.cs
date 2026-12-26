using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Readings;

namespace Themia.Core.Widgets;

/// <summary>[S-21257] The sun's new card: the title bar over the arc, 300 by 100 in all.</summary>
public static class SunLayout
{
    public static WidgetSizing Sizing(SunConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HeadLayout.Over(MeterLayout.Low, config.Head);
    }
}
