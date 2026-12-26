using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Readings;

namespace Themia.Widget.AirQuality;

/// <summary>[S-21239] The size a new air card has: a slim bar or a low arc under the title bar.</summary>
public static class AirLayout
{
    public static WidgetSizing Sizing(AirQualityConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HeadLayout.Over(config.Style == MeterStyle.Gauge ? MeterLayout.Low : MeterLayout.Slim, config.Head);
    }
}
