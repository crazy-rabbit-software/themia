using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-21605] The graph under a list (<see cref="ItemList.Graph"/>): one line of Caption, what it shows at the left and its peak at the right, 4, and
/// the plot from edge to edge down to the card's foot. The kind hands the plot in; nothing else stands here.
/// </summary>
public sealed partial class ListGraph : Grid
{
    private readonly TextBlock _shows = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly TextBlock _peak = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);

    /// <param name="plot">The graph's own drawing (a chart of the family).</param>
    public ListGraph(FrameworkElement plot)
    {
        ArgumentNullException.ThrowIfNull(plot);
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _shows.Margin = new Thickness(FamilySpace.Inset, FamilySpace.S1, FamilySpace.ColumnGap, FamilySpace.S1);
        _peak.Margin = new Thickness(0, FamilySpace.S1, FamilySpace.Inset, FamilySpace.S1);
        Family.Figures(_peak);
        SetColumn(_peak, 1);
        SetRow(plot, 1);
        SetColumnSpan(plot, 2);
        Children.Add(_shows);
        Children.Add(_peak);
        Children.Add(plot);
    }

    /// <summary>What it shows ("Down and up, 1 hour") and its peak ("48 MB/s"; empty for none).</summary>
    public void Say(string shows, string peak)
    {
        _shows.Text = shows ?? string.Empty;
        _peak.Text = peak ?? string.Empty;
    }
}
