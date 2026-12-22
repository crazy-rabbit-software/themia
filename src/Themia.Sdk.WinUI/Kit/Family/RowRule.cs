using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>[S-2139] A row that may have a divider over it: it draws it again when the design's dividers change.</summary>
internal interface IRuledRow
{
    void Rule();
}

/// <summary>
/// [S-2139] [S-20495] The one drawing of a row's divider (<see cref="RowDividers"/> says where): a hairline in the track's role at the
/// row's top edge, laid over the row's padding, in no column's or line's way, so the row's size never changes. Hidden by its
/// opacity, so a list that scrolls lays nothing again. UI thread only.
/// </summary>
internal static class RowRule
{
    /// <summary>Every live row, so a change of the design's dividers reaches the rows already drawn.</summary>
    private static readonly ConditionalWeakTable<IRuledRow, object> Live = [];

    /// <summary>Have <paramref name="row"/> told when the dividers change (<see cref="Restyle"/>).</summary>
    public static void Track(IRuledRow row) => Live.AddOrUpdate(row, row);

    /// <summary>Bring every live row to the dividers now in force: the host calls it once when they change.</summary>
    public static void Restyle()
    {
        foreach (var (row, _) in Live)
        {
            row.Rule();
        }
    }

    /// <summary>Draw <paramref name="row"/>'s divider where it <paramref name="follows"/> another, its text starting at <paramref name="text"/> from its start edge.</summary>
    public static void Draw(Grid row, ref Rectangle? line, bool follows, double text)
    {
        if (!follows || RowDividers.Ends(FamilyLook.Rows, text) is not { } ends)
        {
            if (line is not null)
            {
                line.Opacity = 0;
            }

            return;
        }

        if (line is null)
        {
            line = new Rectangle
            {
                Height = FamilyShape.Hairline,
                VerticalAlignment = VerticalAlignment.Top,
                IsHitTestVisible = false,
                Fill = Family.Brush(ColourRole.Track),
            };
            row.Children.Add(line);
        }

        Grid.SetColumnSpan(line, Math.Max(1, row.ColumnDefinitions.Count));
        Grid.SetRowSpan(line, Math.Max(1, row.RowDefinitions.Count));
        var margin = new Thickness(ends.Start - row.Padding.Left, -row.Padding.Top, ends.End - row.Padding.Right, 0);
        if (line.Margin != margin)
        {
            line.Margin = margin;
        }

        line.Opacity = 1;
    }
}
