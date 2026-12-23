using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;

namespace Themia.Widget.AirQuality;

/// <summary>[S-21239] The size a new air card has: the answer over the curve, with the title bar over both.</summary>
public static class AirLayout
{
    /// <summary>The card without its title bar.</summary>
    public const double Width = 300, Body = 130;

    public static WidgetSizing Sizing(AirQualityConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HeadLayout.Over(WidgetSizing.Of(Width, Body), config.Head);
    }
}
