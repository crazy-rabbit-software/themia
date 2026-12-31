using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-6752] The line every graph widget's page has under its Style picker, the same on every graph kind: Chart type (the
/// types the kind offers side by side in its row, [S-24836], where it offers a choice), a shared setting ([S-11750]): several graphs selected set it once.
/// </summary>
public static class ChartMenuLines
{
    /// <summary>Add the chart type's line to the page's style lines, where the kind offers two or more and draws the graph now.</summary>
    public static void Add(WidgetMenuLines menu, IChartLooks looks)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(looks);
        if (looks.ChartTypes.Count > 1 && looks is not IGraphLook { DrawsGraph: false })
        {
            menu.StyleLines.Add(WidgetMenuLines.Shared(SharedSettings.ChartType, menu.Choice(Glyphs.ChartType, Str.Chart_Type.Text(),
                [.. looks.ChartTypes.Select(type => (type, Label(type)))],
                ChartLooks.Effective(looks),
                type => looks.Chart = type) with { Look = ChoiceLook.Buttons }));
        }
    }

    /// <summary>A type's name on the page.</summary>
    public static string Label(ChartType type) => type switch
    {
        ChartType.Line => Str.Chart_Type_Line.Text(),
        ChartType.Bars => Str.Chart_Type_Bars.Text(),
        ChartType.Candles => Str.Chart_Type_Candles.Text(),
        _ => Str.Chart_Type_Area.Text(),
    };
}
