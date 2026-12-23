using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-21605] The graph under a list (<see cref="ItemList.Graph"/>): one line of Caption, what it shows at the left and its peak at the right, 4, and
/// the plot from edge to edge down to the card's foot. The kind hands the plot in; nothing else stands here.
/// [S-22481] Of two values the line is their key where it fits whole.
/// </summary>
public sealed partial class ListGraph : Grid
{
    private readonly TextBlock _shows = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly TextBlock _peak = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly StackPanel _keyLine = new() { Orientation = Orientation.Horizontal, Spacing = ListGraphKey.PartGap, Visibility = Visibility.Collapsed };
    private ListGraphKey? _key;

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
        _keyLine.Margin = _shows.Margin;
        Family.Figures(_peak);
        SetColumn(_peak, 1);
        SetRow(plot, 1);
        SetColumnSpan(plot, 2);
        Children.Add(_shows);
        Children.Add(_keyLine);
        Children.Add(_peak);
        Children.Add(plot);
    }

    /// <summary>
    /// What it shows ("Down and up, 1 hour") and its peak ("48 MB/s"; empty for none). [S-22481] A graph of two values gives its
    /// <paramref name="key"/> too, which stands in place of <paramref name="shows"/> where it fits whole; null for a graph of one.
    /// </summary>
    public void Say(string shows, string peak, ListGraphKey? key = null)
    {
        _shows.Text = shows ?? string.Empty;
        var top = peak ?? string.Empty;
        if (_peak.Text != top)
        {
            _peak.Text = top;

            // The key gives way to a longer peak.
            InvalidateMeasure();
        }

        if (_key == key)
        {
            return;
        }

        _key = key;
        _keyLine.Children.Clear();
        if (key is not null)
        {
            _keyLine.Children.Add(Series(key.First, 1));
            _keyLine.Children.Add(Series(key.Second, FamilyShape.SecondShade));
            if (!string.IsNullOrEmpty(key.Span))
            {
                _keyLine.Children.Add(Family.Text(FamilyType.Caption, ColourRole.TextSecondary, key.Span));
            }
        }

        InvalidateMeasure();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var keyed = _key?.Stands(availableSize.Width, _peak.Text, ItemRuler.Measure) == true;
        _keyLine.Visibility = keyed ? Visibility.Visible : Visibility.Collapsed;
        _shows.Visibility = keyed ? Visibility.Collapsed : Visibility.Visible;
        return base.MeasureOverride(availableSize);
    }

    /// <summary>A series' square, in the chart's colour at the shade the chart draws it in ([S-20103]), and its word.</summary>
    private static StackPanel Series(string word, double shade)
    {
        var part = new StackPanel { Orientation = Orientation.Horizontal, Spacing = ListGraphKey.WordGap };
        part.Children.Add(new Rectangle
        {
            Width = ListGraphKey.Square,
            Height = ListGraphKey.Square,
            Fill = Family.Brush(ColourRole.Accent),
            Opacity = shade,
            VerticalAlignment = VerticalAlignment.Center,
        });
        var name = Family.Text(FamilyType.Caption, ColourRole.TextSecondary, word);
        part.Children.Add(name);
        return part;
    }
}
