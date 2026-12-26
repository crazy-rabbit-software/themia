using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;

namespace Themia.Core.Desktop;

/// <summary>[S-23460] What an icon of Add icon is of, in the order the groups stand.</summary>
public enum IconGroup
{
    /// <summary>[S-13700] An item of the desktop the view does not place: the Not on tab's one group, under no heading.</summary>
    Desktop = 0,

    /// <summary>An icon the user points at a file, an app, a folder or a website.</summary>
    Own = 1,

    Drives = 2,

    Devices = 3,

    Wifi = 4,

    Adapters = 5,
}

/// <summary>
/// [S-23460] One icon Add icon offers, ready to be placed. Neither an <see cref="Item"/> nor a <see cref="Thing"/>: a new shortcut,
/// which asks what it opens once it is placed.
/// </summary>
/// <param name="Key">Its selection key on the page (<see cref="DesktopItemKeys"/>), the same at every read.</param>
/// <param name="Placed">[S-23461] The view has an icon of it already.</param>
public sealed record IconOffer(string Key, string Name, IconGroup Group, bool Placed = false)
{
    /// <summary>The desktop's item it is of; null for an own icon.</summary>
    public DesktopItem? Item { get; init; }

    /// <summary>The thing of this PC it stands for; null for any other.</summary>
    public DeskThing? Thing { get; init; }

    /// <summary>Whether it is a new shortcut, waiting for what it opens.</summary>
    public bool Waits => Item is null && Thing is null;

    /// <summary>[S-13700] A desktop item as an offer.</summary>
    public static IconOffer Of(DesktopItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new IconOffer(item.Key, item.Name, IconGroup.Desktop) { Item = item };
    }
}

/// <summary>[S-23462] Where the icons and the headings of a page stand, DIPs from its corner, and how tall they are together.</summary>
public sealed record IconSheet(IReadOnlyList<DipRect> Cells, IReadOnlyList<(IconGroup Group, DipRect Box)> Headings, double Height)
{
    /// <summary>
    /// [S-23462] The icon an arrow up or down goes to from <paramref name="at"/>: the nearest across in the next row that way,
    /// over a heading too; <paramref name="at"/> itself at the first and the last row.
    /// </summary>
    public int Beside(int at, bool down)
    {
        if (at < 0 || at >= Cells.Count)
        {
            return at;
        }

        var from = Cells[at];
        var rows = Cells.Select(c => c.Y).Where(y => down ? y > from.Y : y < from.Y).ToList();
        if (rows.Count == 0)
        {
            return at;
        }

        var row = down ? rows.Min() : rows.Max();
        return Enumerable.Range(0, Cells.Count).Where(i => Cells[i].Y == row).MinBy(i => Math.Abs(Cells[i].X - from.X));
    }

    /// <summary>
    /// [S-24042] The first icon of the topmost row in sight with the sheet scrolled <paramref name="offset"/> down; null at its top
    /// (and past every icon).
    /// </summary>
    public int? TopAt(double offset)
    {
        for (var i = 0; offset > 0 && i < Cells.Count; i++)
        {
            if (Cells[i].Y + Cells[i].Height > offset)
            {
                return i;
            }
        }

        return null;
    }

    /// <summary>[S-24042] Where the row of the icon <paramref name="at"/> starts, its group's heading over it counted in; the sheet's top for none.</summary>
    public double RowOf(int? at)
    {
        if (at is not { } i || i < 0 || i >= Cells.Count)
        {
            return 0;
        }

        var y = Cells[i].Y;
        return Headings.Where(h => h.Box.Y < y && h.Box.Y + h.Box.Height >= y).Select(h => h.Box.Y).DefaultIfEmpty(y).First();
    }
}

/// <summary>
/// [S-23460]..[S-23462] Add icon's own rules (owner, 2026-12-25: "there should be a new add entry in the menu topbar ... newly we also
/// have the desktop icons that we can add, so create a separate top menu entry for those, same gallery style though"): what of this
/// PC it offers, which of it the view has, and how the icons stand under their headings. Pure: the reads are handed in.
/// </summary>
public static class IconOffers
{
    /// <summary>The new shortcut's id.</summary>
    private const string ShortcutId = "shortcut";

    /// <summary>
    /// [S-23460] The This PC tab: a new shortcut, then what the feeds know of this PC: its drives, its devices, the Wi-Fi networks
    /// it has saved and its network adapters. [S-23461] Those <paramref name="layout"/> has an icon of are marked.
    /// </summary>
    public static IReadOnlyList<IconOffer> ThisPc(
        Locale locale, string shortcut, IReadOnlyList<DriveEntry> drives, BluetoothSnapshot paired, DeviceBatterySnapshot batteries, NetworkLinksSnapshot networks, Arrangement? layout)
    {
        ArgumentNullException.ThrowIfNull(shortcut);
        List<DeskThing> placed = [.. (layout?.Widgets ?? []).Select(w => (w.Config as IDesktopItemConfig)?.Thing).OfType<DeskThing>().Where(t => t.Chosen)];
        IEnumerable<IconOffer> Group(IconGroup group, IReadOnlyList<DeskThing> things) => things.Select(thing =>
            new IconOffer(DesktopItemKeys.Own(DeskThings.OfferId(thing)), DeskThings.Called(locale, thing), group, placed.Exists(p => DeskThings.Same(p, thing))) { Thing = thing });

        return
        [
            new IconOffer(DesktopItemKeys.Own(ShortcutId), shortcut, IconGroup.Own),
            .. Group(IconGroup.Drives, DeskThings.Drives(locale, drives)),
            .. Group(IconGroup.Devices, DeskThings.Devices(locale, paired, batteries)),
            .. Group(IconGroup.Wifi, DeskThings.Networks(DeskThingKind.Wifi, networks)),
            .. Group(IconGroup.Adapters, DeskThings.Networks(DeskThingKind.Adapter, networks)),
        ];
    }

    /// <summary>The words over a group; null for the one that has none.</summary>
    public static string? Heading(IconGroup group) => group switch
    {
        IconGroup.Desktop => null,
        IconGroup.Own => Str.IconGallery_Own.Text(),
        IconGroup.Drives => Str.IconGallery_Drives.Text(),
        IconGroup.Devices => Str.IconGallery_Devices.Text(),
        IconGroup.Wifi => Str.IconGallery_Wifi.Text(),
        IconGroup.Adapters => Str.IconGallery_Adapters.Text(),
        _ => throw new ArgumentOutOfRangeException(nameof(group), group, "no heading"),
    };

    /// <summary>
    /// [S-13702] The icons whose name, or whose group's words, hold every word of <paramref name="query"/> (any case, any order);
    /// all of them for a query of nothing but spaces. The order stays.
    /// </summary>
    public static IReadOnlyList<IconOffer> Matching(IReadOnlyList<IconOffer> icons, string? query)
    {
        ArgumentNullException.ThrowIfNull(icons);
        var words = (query ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return words.Length == 0
            ? icons
            : [.. icons.Where(icon => words.All(word => icon.Name.Contains(word, StringComparison.OrdinalIgnoreCase)
                || Heading(icon.Group)?.Contains(word, StringComparison.OrdinalIgnoreCase) == true))];
    }

    /// <summary>
    /// [S-13707] [S-23462] Where the icons of <paramref name="groups"/> (one entry an icon, each group's together) stand in
    /// <paramref name="width"/>: box against box in rows as the desktop lays icons, each group from a row of its own under its
    /// heading, <paramref name="heading"/> tall; a group with none has no heading.
    /// </summary>
    public static IconSheet Lay(IReadOnlyList<IconGroup> groups, double width, SizeDip box, double heading)
    {
        ArgumentNullException.ThrowIfNull(groups);
        var columns = UnplacedItems.Columns(width, box.Width);
        var cells = new List<DipRect>(groups.Count);
        var headings = new List<(IconGroup, DipRect)>();
        var y = 0.0;
        for (var i = 0; i < groups.Count;)
        {
            var group = groups[i];
            if (Heading(group) is not null)
            {
                headings.Add((group, new DipRect(0, y, Math.Max(0, width), heading)));
                y += heading;
            }

            var from = i;
            for (; i < groups.Count && groups[i] == group; i++)
            {
                cells.Add(new DipRect((i - from) % columns * box.Width, y + ((i - from) / columns * box.Height), box.Width, box.Height));
            }

            y += UnplacedItems.Height(i - from, width, box);
        }

        return new IconSheet(cells, headings, y);
    }
}
