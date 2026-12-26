using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;

namespace Themia.Core.Desktop;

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

    /// <summary>Whether it has to be told what it is of once it is placed: a new shortcut, [S-24074] the weather of a place.</summary>
    public bool Waits => Item is null && Thing is not { Chosen: true };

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
    /// [S-24027] The icon an arrow up or down goes to from <paramref name="at"/>: the nearest one above or under it, over a heading too;
    /// <paramref name="at"/> itself where none stands that way.
    /// </summary>
    public int Beside(int at, bool down) => Nearest(at, i => Overlap(Cells[i].X, Cells[i].Width, Cells[at].X, Cells[at].Width), i => (down ? 1 : -1) * (Cells[i].Y - Cells[at].Y), i => Math.Abs(Cells[i].X - Cells[at].X));

    /// <summary>[S-24027] The icon an arrow left or right goes to: the nearest across of the ones level with it, in the next column of its group or of the next group.</summary>
    public int Across(int at, bool right) => Nearest(at, i => Overlap(Cells[i].Y, Cells[i].Height, Cells[at].Y, Cells[at].Height), i => (right ? 1 : -1) * (Cells[i].X - Cells[at].X), i => Math.Abs(Cells[i].Y - Cells[at].Y));

    private static bool Overlap(double from, double size, double other, double otherSize) => from < other + otherSize - Lattice.Epsilon && other < from + size - Lattice.Epsilon;

    private int Nearest(int at, Func<int, bool> meets, Func<int, double> ahead, Func<int, double> aside)
        => at < 0 || at >= Cells.Count
            ? at
            : Enumerable.Range(0, Cells.Count).Where(i => ahead(i) > Lattice.Epsilon && meets(i)).OrderBy(ahead).ThenBy(aside).Select(i => (int?)i).FirstOrDefault() ?? at;

    /// <summary>
    /// [S-24042] The first icon of the topmost row in sight with the sheet scrolled <paramref name="offset"/> down; null at its top
    /// (and past every icon).
    /// </summary>
    public int? TopAt(double offset)
        => offset <= 0 ? null
            : Enumerable.Range(0, Cells.Count).Where(i => Cells[i].Bottom > offset).OrderBy(i => Cells[i].Y).ThenBy(i => i).Select(i => (int?)i).FirstOrDefault();

    /// <summary>[S-24042] Where the row of the icon <paramref name="at"/> starts, its group's heading over it counted in; the sheet's top for none.</summary>
    public double RowOf(int? at)
    {
        if (at is not { } i || i < 0 || i >= Cells.Count)
        {
            return 0;
        }

        var cell = Cells[i];
        return Headings.Where(h => h.Box.Y < cell.Y && h.Box.Bottom >= cell.Y && h.Box.X <= cell.X && h.Box.Right > cell.X).Select(h => h.Box.Y).DefaultIfEmpty(cell.Y).First();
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
    /// [S-23460] What of this PC the page offers: a new shortcut, then what the feeds know of this PC: its drives, its devices, the Wi-Fi networks
    /// it has saved and its network adapters. [S-23461] Those <paramref name="layout"/> has an icon of are marked.
    /// </summary>
    public static IReadOnlyList<IconOffer> ThisPc(Locale locale, string shortcut, DeskThingPc pc, Arrangement? layout)
    {
        ArgumentNullException.ThrowIfNull(shortcut);
        ArgumentNullException.ThrowIfNull(pc);
        List<DeskThing> placed = [.. (layout?.Widgets ?? []).Select(w => (w.Config as IDesktopItemConfig)?.Thing).OfType<DeskThing>().Where(t => t.Chosen)];
        return
        [
            new IconOffer(DesktopItemKeys.Own(ShortcutId), shortcut, IconGroup.Own),
            .. DeskThingRules.All.SelectMany(kind => kind.Offers(locale, pc).Select(thing => (kind.Group, Thing: thing))).OrderBy(o => o.Group).Select(o =>
                new IconOffer(DesktopItemKeys.Own(DeskThings.OfferId(o.Thing)), DeskThings.Called(locale, o.Thing), o.Group, placed.Exists(p => DeskThings.Same(p, o.Thing))) { Thing = o.Thing }),
        ];
    }

    /// <summary>The words over a group; [S-24145] over the desktop's own icons "Not on" the <paramref name="view"/> they are not on.</summary>
    public static string Heading(IconGroup group, string? view) => group switch
    {
        IconGroup.Desktop => UnplacedItems.Title(view),
        IconGroup.Own => Str.IconGallery_Own.Text(),
        IconGroup.Drives => Str.IconGallery_Drives.Text(),
        IconGroup.Devices => Str.IconGallery_Devices.Text(),
        IconGroup.Wifi => Str.IconGallery_Wifi.Text(),
        IconGroup.Adapters => Str.IconGallery_Adapters.Text(),
        IconGroup.System => Str.IconGallery_System.Text(),
        IconGroup.QuickSettings => Str.IconGallery_QuickSettings.Text(),
        IconGroup.Power => Str.IconGallery_Power.Text(),
        IconGroup.Weather => Str.IconGallery_Weather.Text(),
        IconGroup.Markets => Str.IconGallery_Markets.Text(),
        IconGroup.CalendarMail => Str.IconGallery_CalendarMail.Text(),
        IconGroup.Music => Str.IconGallery_Music.Text(),
        _ => throw new ArgumentOutOfRangeException(nameof(group), group, "no heading"),
    };

    /// <summary>
    /// [S-13702] The icons whose name, or whose group's words, hold every word of <paramref name="query"/> (any case, any order);
    /// all of them for a query of nothing but spaces. The order stays.
    /// </summary>
    public static IReadOnlyList<IconOffer> Matching(IReadOnlyList<IconOffer> icons, string? query, string? view)
    {
        ArgumentNullException.ThrowIfNull(icons);
        var words = (query ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return words.Length == 0
            ? icons
            : [.. icons.Where(icon => words.All(word => icon.Name.Contains(word, StringComparison.OrdinalIgnoreCase)
                || Heading(icon.Group, view).Contains(word, StringComparison.OrdinalIgnoreCase)))];
    }

    /// <summary>[S-24150] The least that stands between two groups side by side, and the most a page with room to spare puts there.</summary>
    public const double Apart = FamilySpace.S6, Widest = 2 * FamilySpace.S6;

    /// <summary>[S-24150] What stands between two groups under one another.</summary>
    public const double Under = FamilySpace.S4;

    /// <summary>[S-24150] A group of no more icons than this stands in one column wherever the page is that tall.</summary>
    private const int Column = 6;

    /// <summary>[S-24150] A group taller than this many times what is in sight is read across.</summary>
    private const int Far = 2;

    /// <summary>A group's icons, the width its heading asks, and the icons in the order of the page.</summary>
    private readonly record struct Kind(IconGroup Group, int From, int Count, double Words);

    /// <summary>Kinds under one another, and the columns each takes.</summary>
    private sealed record Stack(List<(Kind Kind, int Columns)> Kinds, double Width);

    /// <summary>
    /// [S-24150] Where the icons of <paramref name="groups"/> (one entry an icon, each group's together) stand on a page
    /// <paramref name="width"/> wide of which <paramref name="page"/> is in sight: each group a column of its own under its heading, <paramref name="heading"/>
    /// tall, box against box as the desktop lays icons, in as many columns as it takes to be no taller than the rest. Where the
    /// columns do not all fit across, short groups stand under one another; the page grows taller than what is in sight only when that is not enough either.
    /// The groups keep their order, down and then across, the same room between all of them.
    /// </summary>
    /// <param name="words">How wide a group's heading is.</param>
    public static IconSheet Lay(IReadOnlyList<IconGroup> groups, double width, double page, SizeDip box, double heading, Func<IconGroup, double> words)
    {
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(words);
        if (groups.Count == 0)
        {
            return new IconSheet([], [], 0);
        }

        // One column always stands, on a page narrower than an icon too.
        width = Math.Max(width, box.Width);
        var kinds = new List<Kind>();
        for (var i = 0; i < groups.Count; i++)
        {
            if (i == 0 || groups[i] != groups[i - 1])
            {
                kinds.Add(new Kind(groups[i], i, 0, Math.Min(width, words(groups[i]))));
            }

            kinds[^1] = kinds[^1] with { Count = kinds[^1].Count + 1 };
        }

        var most = UnplacedItems.Columns(width, box.Width);
        double Tall(int rows) => heading + (rows * box.Height);
        double High((Kind Kind, int Columns) of) => Tall((int)Math.Ceiling(of.Kind.Count / (double)of.Columns));

        // The stacks no taller than a limit; null: they do not all stand in the width.
        List<Stack>? Within(double limit, bool stacked)
        {
            var rows = Math.Max(1, (int)((limit - heading + Lattice.Epsilon) / box.Height));
            var stacks = new List<Stack>();
            var foot = 0.0;
            foreach (var kind in kinds)
            {
                var one = (kind, Math.Min(most, (int)Math.Ceiling(kind.Count / (double)rows)));
                var wide = Math.Max(one.Item2 * box.Width, kind.Words);
                if (stacked && stacks.Count > 0 && foot + Under + High(one) <= limit + Lattice.Epsilon)
                {
                    stacks[^1].Kinds.Add(one);
                    stacks[^1] = stacks[^1] with { Width = Math.Max(stacks[^1].Width, wide) };
                    foot += Under + High(one);
                }
                else
                {
                    stacks.Add(new Stack([one], wide));
                    foot = High(one);
                }
            }

            return stacks.Sum(s => s.Width) + (Math.Max(0, stacks.Count - 1) * Apart) <= width + Lattice.Epsilon ? stacks : null;
        }

        var inSight = Math.Max(1, (int)((page - heading + Lattice.Epsilon) / box.Height));
        var found = Enumerable.Range(Math.Min(Column, inSight), Math.Max(1, inSight - Column + 1)).Select(rows => Within(Tall(rows), stacked: false)).FirstOrDefault(s => s is not null);
        for (var limit = Tall(Math.Min(Column, inSight)); found is null; limit += box.Height / 4)
        {
            found = Within(limit > page && limit - (box.Height / 4) < page ? page : limit, stacked: true);
        }

        return Placed(found, groups.Count, width, page, box, heading);
    }

    private static IconSheet Placed(List<Stack> stacks, int count, double width, double page, SizeDip box, double heading)
    {
        var cells = new DipRect[count];
        var headings = new List<(IconGroup, DipRect)>();
        var spare = width - stacks.Sum(s => s.Width);
        var apart = stacks.Count > 1 ? Math.Floor(Math.Min(Widest, spare / (stacks.Count - 1))) : 0;
        var (x, foot) = (0.0, 0.0);
        foreach (var stack in stacks)
        {
            var y = 0.0;
            foreach (var (kind, columns) in stack.Kinds)
            {
                y += y > 0 ? Under : 0;
                headings.Add((kind.Group, new DipRect(x, y, stack.Width, heading)));
                var rows = (int)Math.Ceiling(kind.Count / (double)columns);

                // A group far taller than what is in sight is read across: down a column its next ones would be pages away.
                var across = heading + (rows * box.Height) > (Far * page) + Lattice.Epsilon;
                for (var n = 0; n < kind.Count; n++)
                {
                    var (column, row) = across ? (n % columns, n / columns) : (n / rows, n % rows);
                    cells[kind.From + n] = new DipRect(x + (column * box.Width), y + heading + (row * box.Height), box.Width, box.Height);
                }

                y += heading + (rows * box.Height);
            }

            foot = Math.Max(foot, y);
            x += stack.Width + apart;
        }

        return new IconSheet(cells, headings, foot);
    }
}
