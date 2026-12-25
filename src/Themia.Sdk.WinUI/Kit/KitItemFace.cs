using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-17332] A check list's item drawn as the item base's one row (owner, 2026-12-08: "One row component with two densities"): an
/// <see cref="ItemView"/> in the plan's density standing as a <see cref="RowBlock"/>'s face, so the row is pixel for pixel the
/// item base's and the list keeps what it holds (the row's keyboard ring, its divider, its pointer, menu and keys).
/// </summary>
public static class KitItemFace
{
    /// <summary>A row in <paramref name="density"/> saying <paramref name="item"/>, led by <paramref name="lead"/> at its own size ([S-21591]).</summary>
    public static RowBlock Draw(KitDraw draw, ItemDensity density, FrameworkElement lead, Item item)
    {
        ArgumentNullException.ThrowIfNull(draw);
        ArgumentNullException.ThrowIfNull(lead);
        ArgumentNullException.ThrowIfNull(item);

        var view = new ItemView(draw.Host, ItemDensities.Style(density), listed: true);
        var block = new RowBlock(RowKind.List, 0) { Height = draw.Plan.RowHeight };
        block.Face(view, view.TitleText, ItemLeads.Side(ItemLeadKind.Mark, density));

        // The lead in a holder the slot sizes to its side, centred in it.
        lead.HorizontalAlignment = HorizontalAlignment.Center;
        lead.VerticalAlignment = VerticalAlignment.Center;
        var held = new Grid { Children = { lead } };
        view.Lead.Own = (_, _) => held;
        view.Show(item, new ItemDraw([], default));
        return block;
    }

    /// <summary>The face standing on <paramref name="block"/>, or null.</summary>
    public static ItemView? FaceOf(RowBlock block)
        => block?.Children.OfType<ItemView>().FirstOrDefault();
}
