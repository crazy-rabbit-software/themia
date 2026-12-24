using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;

namespace Themia.Core.Widgets;

/// <summary>[S-21257] The sun's new card: the title bar over the answer and its path, 300 by 160 in all.</summary>
public static class SunLayout
{
    /// <summary>Under the title bar: the answer and the path's 74.</summary>
    private const double CardWidth = 300, Body = 130;

    public static WidgetSizing Sizing(SunConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HeadLayout.Over(WidgetSizing.Of(CardWidth, Body), config.Head);
    }
}
