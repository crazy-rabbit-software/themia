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
/// widget's own (a file's icon, the check) leads at the side its class has ([S-21591]), its texts and its time in the item's title, subtitle and end. A kit view builds no row of its
/// own: the looks draw this one. What the item says on its lines is the widget's (<c>Lines</c> of its look, [S-21592]), else its subtitle and
/// preview the plainest way.
/// </summary>
public static class KitItemFace
{
    /// <summary>
    /// A row for <paramref name="item"/> in <paramref name="density"/>; <paramref name="own"/> draws a lead of the widget's (at
    /// the size it is given), else the kit's lead stands (its glyph, the site's icon).
    /// </summary>
    public static RowBlock Draw(KitItem item, KitDraw draw, ItemDensity density, Func<double, FrameworkElement?>? own, ItemLeadKind lead)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(draw);

        var view = new ItemView(draw.Host, ItemDensities.Style(density), listed: true);
        var block = new RowBlock(RowKind.List, 0) { Height = draw.Height };
        block.Face(view, view.TitleText, ItemLeads.Side(lead, density));

        if (draw.Plan.Lead)
        {
            Func<double, FrameworkElement?>? make = own is not null ? own
                : item.Lead.Kind == KitLeadKind.SiteIcon && item.Lead.Value is { Length: > 0 } link ? size => draw.SiteIcon(link, size)
                : null;
            if (make is not null)
            {
                view.Lead.Own = (_, size) => Held(make(size));
            }
        }

        return block;
    }

    /// <summary>
    /// Show <paramref name="item"/> on <paramref name="block"/>'s face: its lead where the plan has one, its title (Strong,
    /// or in the secondary role where <paramref name="muted"/>), <paramref name="subtitle"/>, <paramref name="note"/>, <paramref name="end"/> in
    /// <paramref name="role"/>, and its <paramref name="lines"/> where the widget states them. Returns the face, or null for a row of its own parts.
    /// </summary>
    public static ItemView? Show(RowBlock block, KitItem item, KitDraw draw, string? subtitle, string? note, string? end, ColourRole role, bool strong, bool muted, bool done, ItemLeadKind leads, ItemLines? lines)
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
        var density = ItemDensities.Of(view.Arrangement);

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
            Note: note ?? string.Empty,
            Strong: strong,
            Muted: muted)
        {
            Done = done,
            Lines = lines ?? ItemLines.Of(new Item(item.Id, draw.Title(item), Subtitle: subtitle ?? string.Empty, Note: note ?? string.Empty), density, []) with { Lead = lead is null ? ItemLeadKind.None : leads },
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
