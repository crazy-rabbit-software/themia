using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-7037] The check look: a Row block with the check as its lead (a 16 ring of stroke 2 in the item's tone when it is
/// late, else secondary; the accent's filled circle with the tick when done, [S-780]), the title as the name (BodyStrong
/// when emphasised and open; struck through and tertiary when done, [S-186]), the due as its value in the item's tone (a
/// reading in its place, [S-7072]), the subtitle on its second line where the plan gives two. The check is the one control that toggles the item ([S-597]); the list hears its click.
/// </summary>
public sealed class KitCheckLook : IKitLook
{
    /// <summary>[S-21592] What an item says on its lines in an item size, as the widget maps it; null: its subtitle the plainest way.</summary>
    public Func<KitItem, ItemDensity, ItemLines>? Lines { get; init; }

    public RowBlock Draw(KitItem item, KitDraw draw)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(draw);

        var plan = draw.Plan;
        var done = item.Lead.IsDone;

        // [S-17332] The row is the item base's: the check its lead, the words on its face.
        var density = plan.Density ?? throw new ArgumentException("A check list's rows are the item base's: they state a density.", nameof(draw));

        // The ring is 16 in every item size ([S-21591]); it stays at every width, so a task can always be ticked.
        var check = Marker(done, item.Lead.Tone);
        draw.Check(check);
        var subtitle = plan.Subtitle ? item.Subtitle : null;
        var lines = Lines?.Invoke(item, density) ?? ItemLines.Of(new Item(item.Id, draw.Title(item), Subtitle: subtitle ?? string.Empty), density, []) with { Lead = ItemLeadKind.Mark, KeepsLead = true };
        var end = plan.When ? item.Value ?? item.Due?.Short : null;

        // [S-186] Done is struck through, not merely dimmed: the one mark that says "done" without a legend and without
        // relying on colour. Late says so in words as well as in its tone, and only for open work.
        return KitItemFace.Draw(draw, density, check, new Item(
            item.Id,
            draw.Title(item),
            new ItemLead(Glyphs.File, ColourRole.TextSecondary, Key: $"{item.Lead.Value}|{item.Id}"),
            subtitle ?? string.Empty,
            end is { Length: > 0 } ? ItemEnd.Text(end, done ? ColourRole.TextSecondary : KitDraw.Tone(item.Tone, ColourRole.TextSecondary)) : null,
            Strong: item.Emphasis && !done)
        {
            Done = done,
            Lines = lines,
        });
    }

    public void Toggled(FrameworkElement check, KitItem item, bool done)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (check is Border marker)
        {
            Paint(marker, done, item.Lead.Tone);
        }
    }

    /// <summary>
    /// [S-780] The check: drawn rather than taken from the icon font (there is no hollow circle in it), one size
    /// in every row.
    /// </summary>
    private static Border Marker(bool done, KitTone tone)
    {
        var marker = new Border
        {
            Width = FamilyShape.Icon,
            Height = FamilyShape.Icon,
            CornerRadius = Family.Round(FamilyShape.Icon, FamilyShape.Icon),
            VerticalAlignment = VerticalAlignment.Center,
        };

        Paint(marker, done, tone);
        return marker;
    }

    private static void Paint(Border marker, bool done, KitTone tone)
    {
        marker.BorderBrush = Family.Brush(KitDraw.Tone(tone, ColourRole.TextSecondary));
        marker.BorderThickness = new Thickness(done ? 0 : FamilyShape.Stroke);
        marker.Background = Family.Brush(done ? ColourRole.Accent : ColourRole.Clear);
        marker.Child = done ? Family.Glyph(Glyphs.Done, FamilyShape.Icon, ColourRole.TextOnAccent) : null;
    }
}
