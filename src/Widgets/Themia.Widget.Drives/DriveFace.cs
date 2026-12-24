using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;

namespace Themia.Widget.Drives;

/// <summary>[S-22166] What a drive list says in a card too small for its title bar and items ([S-22110]). Pure.</summary>
public static class DriveFace
{
    /// <summary>
    /// The first drive's reading: its name (its letter where that does not fit), how full it is with its bar, at Regular "full" under it, as its item says. One without
    /// figures is named with the reason it has none.
    /// </summary>
    /// <param name="drives">The drives shown, in the list's order; at least one.</param>
    /// <param name="style">The arrangement they stand in.</param>
    /// <param name="glyph">The list's own glyph.</param>
    public static ListFace Of(Locale locale, IReadOnlyList<DriveEntry> drives, ItemStyle style, string? glyph = null)
    {
        ArgumentNullException.ThrowIfNull(drives);
        var (drive, first) = (drives[0], DriveRows.Of(locale, drives[0], style));
        var face = new ListFace { Others = [.. drives.Skip(1).Select(d => DeviceItems.Drive(locale, d).Title)], Row = ItemLayout.RowNatural(ItemLayout.ValueDensity(style)), Glyph = glyph };
        if (drive.UsedFraction is not { } share || first.Bar is not { } bar)
        {
            return face with { First = new ListFaceItem(first.Title) { Short = [drive.Letter], End = ItemFact.Of(first.End?.Value), EndFrom = style == ItemStyle.ColumnList ? ItemRows.Narrow : ItemRows.Slim } };
        }

        var percent = Formatting.Percent(locale, share);
        return face with
        {
            Reading = new ListReading(first.Title, percent, ReadoutRules.Split(percent).Value, ItemRows.EndOf(first, [])?.Role ?? ColourRole.TextPrimary)
            {
                Short = [drive.Letter],
                Hold = Formatting.Percent(locale, 1),
                Level = share,
                LevelRole = bar.Role,
                Note = style != ItemStyle.List ? null : DrivesStr.Drives_Row_Full.Format(locale, ("percent", string.Empty)).Trim(),
            },
        };
    }
}
