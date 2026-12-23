using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;

namespace Themia.Widget.AirQuality;

/// <summary>[S-21239] The size a new air card has: the answer over the curve, with the title bar over both.</summary>
public static class AirLayout
{
    /// <summary>300 x 130, and the title bar over it.</summary>
    public static WidgetSizing Sizing(AirQualityConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HeadLayout.Over(WidgetSizing.Of(300, 130), config.Head);
    }
}
