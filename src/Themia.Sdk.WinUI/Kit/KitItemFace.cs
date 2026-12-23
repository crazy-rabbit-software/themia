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
/// [S-17332] A kit item drawn as the item base's one row (owner, 2026-12-08: "One row component with two densities"): an
/// <see cref="ItemView"/> in the plan's density (Regular the List item, Dense the Dense list's row, Compact the Column list's row) standing as a
/// <see cref="RowBlock"/>'s face, so a kit list's row is pixel for pixel the item base's and the list keeps what it holds
/// (the row's keyboard ring, its divider, its pointer, menu and keys). The kit's lead (its glyph, the site's icon) or the
/// widget's own (a file's icon, the check) stands in the item's lead slot at the density's glyph size (28 in a Regular row's
/// 36, 16 in a Compact row), its texts and its time in the item's title, subtitle and end. A kit view builds no row of its
/// own: the looks draw this one.
/// </summary>
public static class KitItemFace
{
    /// <summary>
    /// A widget's own lead's drawn size in <paramref name="density"/> (a site's or file's icon, the check): a Regular row's
    /// glyph (28 in its 36), a Dense row's whole slot (24), a Compact row's (16).
    /// </summary>
    public static double LeadSize(ItemDensity density) => density == ItemDensity.Regular ? ItemLayout.LeadGlyph(density) : ItemLayout.LeadSide(density);

    /// <summary>The lead slot's side in <paramref name="density"/> (<see cref="ItemLayout.LeadSide"/>): 36, 24 or 16.</summary>
    public static double LeadSide(ItemDensity density) => ItemLayout.LeadSide(density);

    /// <summary>
    /// A row for <paramref name="item"/> in <paramref name="density"/>; <paramref name="own"/> draws a lead of the widget's (at
    /// the size it is given), else the kit's lead stands (its glyph, the site's icon).
    /// </summary>
    public static RowBlock Draw(KitItem item, KitDraw draw, ItemDensity density, Func<double, FrameworkElement?>? own)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(draw);

        // [S-17180] Built with its lead's column (the lead centred down the row, the texts and the end too): the row is one
        // height whatever its item has, so its parts stand centred in it.
        var view = new ItemView(draw.Host, ItemDensities.Style(density), ItemBarAt.Value);
        var block = new RowBlock(RowKind.List, 0) { Height = draw.Height };
        block.Face(view, view.TitleText, LeadSide(density));

        if (draw.Plan.Lead)
        {
            var size = LeadSize(density);
            Func<FrameworkElement?>? make = own is not null ? () => own(size)
                : item.Lead.Kind == KitLeadKind.SiteIcon && item.Lead.Value is { Length: > 0 } link ? () => draw.SiteIcon(link, size)
                : null;
            if (make is not null)
            {
                view.Lead.Own = (_, _) => Held(make());
            }
        }

        return block;
    }

    /// <summary>
    /// Show <paramref name="item"/> on <paramref name="block"/>'s face: its lead where the plan has one, its title (Strong,
    /// or in the secondary role where <paramref name="muted"/>), <paramref name="subtitle"/>, <paramref name="end"/> in
    /// <paramref name="role"/>. Returns the face, or null for a row of its own parts.
    /// </summary>
    public static ItemView? Show(RowBlock block, KitItem item, KitDraw draw, string? subtitle, string? end, ColourRole role, bool strong, bool muted)
    {
        ArgumentNullException.ThrowIfNull(block);
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(draw);
        var view = FaceOf(block);
        if (view is null)
        {
            return null;
        }

        block.Height = draw.Height;
        // The widget's own lead (or the site's icon) first, as the kit's rows ask it; else the kit's glyph.
        var lead = !draw.Plan.Lead ? null
            : view.Lead.Own is not null ? new ItemLead(Glyphs.File, ColourRole.TextSecondary, Key: LeadKey(item))
            : item.Lead.Kind == KitLeadKind.Icon && Enum.TryParse<KitIcon>(item.Lead.Value, out var icon) ? new ItemLead(KitIcons.Glyph(icon), KitDraw.Tone(item.Lead.Tone, ColourRole.TextSecondary))
            : null;
        var shown = new Item(
            item.Id,
            draw.Title(item),
            lead,
            subtitle ?? string.Empty,
            end is { Length: > 0 } ? ItemEnd.Text(end, role) : null,
            Strong: strong,
            Muted: muted)
        {
            SmallSubtitle = item.SmallSubtitle,
        };
        view.Show(shown, new ItemDraw([], default));
        return view;
    }

    /// <summary>The face standing on <paramref name="block"/>, or null.</summary>
    public static ItemView? FaceOf(RowBlock block)
        => block?.Children.OfType<ItemView>().FirstOrDefault();

    /// <summary>What the lead slot keeps a widget's picture by: the same lead is never drawn again.</summary>
    private static string LeadKey(KitItem item) => $"{item.Lead.Kind}|{item.Lead.Value}|{item.Id}";

    /// <summary>The lead in a holder the slot sizes to its side, the lead centred in it at its own size.</summary>
    private static Grid? Held(FrameworkElement? lead)
    {
        if (lead is null)
        {
            return null;
        }

        lead.HorizontalAlignment = HorizontalAlignment.Center;
        lead.VerticalAlignment = VerticalAlignment.Center;
        return new Grid { Children = { lead } };
    }
}
