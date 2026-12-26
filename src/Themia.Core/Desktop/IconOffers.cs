using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;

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
    /// [S-24027] The icon an arrow up or down goes to from <paramref name="at"/>: the nearest across in the next row that way that has one
    /// within a box of it, over a heading too, else in the next row whatever stands there; <paramref name="at"/> itself at the
    /// first and the last row.
    /// </summary>
    public int Beside(int at, bool down)
    {
        if (at < 0 || at >= Cells.Count)
        {
            return at;
        }

        var from = Cells[at];
        double Across(int i) => Math.Abs(Cells[i].X - from.X);
        List<int> ahead = [.. Enumerable.Range(0, Cells.Count).Where(i => down ? Cells[i].Y > from.Y : Cells[i].Y < from.Y)];
        List<int> under = [.. ahead.Where(i => Across(i) < from.Width)];
        return (under.Count > 0 ? under : ahead).OrderBy(i => Math.Abs(Cells[i].Y - from.Y)).ThenBy(Across).Select(i => (int?)i).FirstOrDefault() ?? at;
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

    /// <summary>[S-24026] What stands between two groups side by side.</summary>
    public const double Apart = FamilySpace.S6;

    /// <summary>[S-24026] What stands between a row of groups and the next.</summary>
    public const double Under = FamilySpace.S3;

    /// <summary>
    /// [S-13707] [S-24026] Where the icons of <paramref name="groups"/> (one entry an icon, each group's together) stand in
    /// <paramref name="width"/>: the groups side by side, each as wide as its icons (or its heading, where that is wider), one that no
    /// longer fits beside the last at the start of the next row of groups; one of more icons than a row holds takes the
    /// width in rows of its own. Within a group box against box, as the desktop lays icons, under a heading <paramref name="heading"/> tall.
    /// </summary>
    /// <param name="words">How wide a group's heading is.</param>
    public static IconSheet Lay(IReadOnlyList<IconGroup> groups, double width, SizeDip box, double heading, Func<IconGroup, double> words)
    {
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(words);
        var most = UnplacedItems.Columns(width, box.Width);
        var cells = new List<DipRect>(groups.Count);
        var headings = new List<(IconGroup, DipRect)>();
        var (x, top, foot) = (0.0, 0.0, 0.0);
        for (var i = 0; i < groups.Count;)
        {
            var group = groups[i];
            var from = i;
            while (i < groups.Count && groups[i] == group)
            {
                i++;
            }

            var columns = Math.Min(most, i - from);
            var headed = Heading(group) is not null;
            var wide = Math.Max(columns * box.Width, headed ? Math.Min(width, words(group)) : 0);
            if (x > 0 && x + wide > width + Lattice.Epsilon)
            {
                (x, top) = (0, foot + Under);
            }

            var y = top + (headed ? heading : 0);
            if (headed)
            {
                headings.Add((group, new DipRect(x, top, wide, heading)));
            }

            for (var n = 0; n < i - from; n++)
            {
                cells.Add(new DipRect(x + (n % columns * box.Width), y + (n / columns * box.Height), box.Width, box.Height));
            }

            foot = Math.Max(foot, y + (Math.Ceiling((i - from) / (double)columns) * box.Height));
            x += wide + Apart;
        }

        return new IconSheet(cells, headings, foot);
    }
}
