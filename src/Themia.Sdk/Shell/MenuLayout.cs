namespace Themia.Core.Shell;

/// <summary>
/// [S-23690] The slots of a menu's top bar, in the one order every bar shows them, whatever the menu: Windows 11's own first
/// (Cut, Copy, Paste, Rename, Share, Delete, as File Explorer's), a text's formats after Paste ([S-14772], as Windows' text
/// menus put Bold and Italic there; <see cref="ContextMenuLayout.IsFormat"/>), Duplicate (a view's); then the two that are the
/// widget's whatever was right-clicked in it: Refresh and Settings, the gear always last.
/// </summary>
public enum QuickCommand
{
    Cut,
    Copy,
    Paste,
    Bold,
    Italic,
    Strikethrough,
    Code,
    Heading,
    BulletList,
    NumberedList,
    Checklist,
    Quote,
    Rename,
    Share,
    Duplicate,
    Delete,
    Refresh,
    Settings,
}

/// <summary>
/// [S-23691] What a line under the bar is for, in the one order every widget's menus list them: first the lines that are this
/// widget's or this item's own (<see cref="Open"/>, <see cref="Act"/>, <see cref="Copy"/>, one block; what takes something away
/// for good, <see cref="Remove"/>, a block of its own under them), then the shared ones (<see cref="Arrange"/>, edit mode's;
/// <see cref="Themia"/>, every card's).
/// </summary>
public enum MenuSection
{
    /// <summary>Opens or starts something: a link, a page, a person's mail.</summary>
    Open,

    /// <summary>Does something here, now: pause, mark as read, eject.</summary>
    Act,

    /// <summary>Copies something beside what the bar's Copy copies.</summary>
    Copy,

    /// <summary>Takes something away: clear a history, end a task.</summary>
    Remove,

    /// <summary>Bring to front, Send to back.</summary>
    Arrange,

    /// <summary>Edit mode, Add widget, Desktop.</summary>
    Themia,
}

/// <summary>
/// One line of a context menu, as far as its layout cares: a separator, or an entry that may be a bar command and may say its
/// <paramref name="Section"/>.
/// </summary>
public readonly record struct MenuLine(bool IsSeparator, QuickCommand? Quick = null, MenuSection? Section = null)
{
    public static MenuLine Separator => new(true);

    public static MenuLine Entry(QuickCommand? quick = null, MenuSection? section = null) => new(false, quick, section);
}

/// <summary>
/// Where each line of a menu goes: indexes into the lines it was made from. <see cref="Row"/> is the
/// icon row in <see cref="QuickCommand"/> order; <see cref="List"/> is the labelled list in the
/// lines' own order, with <see cref="SeparatorIndex"/> where a divider goes.
/// </summary>
public sealed record MenuSplit(IReadOnlyList<int> Row, IReadOnlyList<int> List)
{
    /// <summary>A divider in <see cref="List"/>.</summary>
    public const int SeparatorIndex = -1;
}

/// <summary>
/// [S-1740]..[S-1742] [S-23690]..[S-23692] How a context menu is laid out: the Windows 11 icon bar on top, the labelled
/// list below. Every menu Themia shows (a widget's card, an item inside a widget, the empty desktop
/// in edit mode) goes through this one rule, so they all look and order alike.
/// </summary>
public static class ContextMenuLayout
{
    /// <summary>
    /// [S-14772] A text format in the row (Bold .. Quote): the one kind of row command that may say whether it is in force
    /// (a toggle stays in the list otherwise, [S-1740]: an icon cannot show a check), lit as Windows' text menu lights its
    /// Bold while the selection is bold.
    /// </summary>
    public static bool IsFormat(QuickCommand quick) => quick is >= QuickCommand.Bold and <= QuickCommand.Quote;

    /// <summary>[S-25160] The most commands a menu's bar holds, whatever the menu: what stays beside them is a line of the list.</summary>
    public const int MostInRow = 5;

    /// <summary>
    /// [S-25161] Which commands keep their place in the bar when a menu has more than <see cref="MostInRow"/>, the first before all others: what
    /// a file's bar has in Explorer, then the gear, then what has a key everybody knows or is done less often. Every command is in it; where each
    /// stands is the order of <see cref="QuickCommand"/> alone.
    /// </summary>
    public static IReadOnlyList<QuickCommand> Importance { get; } =
    [
        QuickCommand.Cut, QuickCommand.Copy, QuickCommand.Delete, QuickCommand.Rename, QuickCommand.Settings, QuickCommand.Paste,
        QuickCommand.Bold, QuickCommand.Italic, QuickCommand.Share, QuickCommand.Refresh, QuickCommand.Duplicate,
        QuickCommand.Strikethrough, QuickCommand.Heading, QuickCommand.BulletList, QuickCommand.Checklist, QuickCommand.NumberedList, QuickCommand.Code, QuickCommand.Quote,
    ];

    /// <summary>
    /// [S-1740]..[S-1742] Split <paramref name="lines"/> into the icon bar and the list.
    /// <list type="bullet">
    /// <item>A bar command goes to the bar, in <see cref="QuickCommand"/> order whatever order the caller listed it in, one
    /// alone too ([S-23690]); a second entry claiming the same command stays in the list.</item>
    /// <item>[S-25160] The bar holds <see cref="MostInRow"/> at most, the first by <see cref="Importance"/>; the others are lines of the list.</item>
    /// <item>[S-23691] Lines that say their section stand in <see cref="MenuSection"/> order (the caller's within one), a divider
    /// between the blocks. A menu none of whose lines says one (a file's, the desktop's: Windows' own menus) keeps its order.</item>
    /// <item>Separators collapse: none leading, trailing or doubled, so callers can add groups conditionally.</item>
    /// </list>
    /// [S-24806] With <paramref name="commandsInList"/> (Windows' setting, <see cref="ExplorerMenu.CommandsInList"/>) there is no bar: its commands
    /// are the list's first lines, in the same order, a divider under them. A text's menu, which has formats, keeps its bar: it is not Explorer's.
    /// </summary>
    public static MenuSplit Split(IReadOnlyList<MenuLine> lines, bool commandsInList = false)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var firstOf = new Dictionary<QuickCommand, int>();
        for (var i = 0; i < lines.Count; i++)
        {
            if (!lines[i].IsSeparator && lines[i].Quick is { } quick)
            {
                firstOf.TryAdd(quick, i);
            }
        }

        var inList = commandsInList && firstOf.Count > 0 && !HasFormats(lines);
        if (!inList && firstOf.Count > MostInRow)
        {
            foreach (var quick in Importance.Where(firstOf.ContainsKey).Skip(MostInRow).ToList())
            {
                firstOf.Remove(quick);
            }
        }

        var row = firstOf.OrderBy(pair => pair.Key).Select(pair => pair.Value).ToList();
        var inRow = new HashSet<int>(row);
        var listed = Enumerable.Range(0, lines.Count).Where(i => !inRow.Contains(i)).ToList();
        var list = listed.Exists(i => lines[i].Section is not null) ? InSections(lines, listed) : AsGiven(lines, listed);
        return inList
            ? new MenuSplit([], list.Count == 0 ? row : [.. row, MenuSplit.SeparatorIndex, .. list])
            : new MenuSplit(row, list);
    }

    /// <summary>[S-14772] Whether a menu is a text's: one with Bold, Italic and their like in its bar.</summary>
    public static bool HasFormats(IReadOnlyList<MenuLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        return lines.Any(line => line.Quick is { } quick && IsFormat(quick));
    }

    /// <summary>The lines in their caller's order, the separators collapsed.</summary>
    private static List<int> AsGiven(IReadOnlyList<MenuLine> lines, List<int> listed)
    {
        var list = new List<int>();
        var pendingSeparator = false;
        foreach (var i in listed)
        {
            if (lines[i].IsSeparator)
            {
                pendingSeparator = list.Count > 0;
                continue;
            }

            if (pendingSeparator)
            {
                list.Add(MenuSplit.SeparatorIndex);
                pendingSeparator = false;
            }

            list.Add(i);
        }

        return list;
    }

    /// <summary>[S-23691] The lines by section, a divider where the block changes; a line that says none acts.</summary>
    private static List<int> InSections(IReadOnlyList<MenuLine> lines, List<int> listed)
    {
        var list = new List<int>();
        int? block = null;
        foreach (var i in listed.Where(i => !lines[i].IsSeparator).OrderBy(i => lines[i].Section ?? MenuSection.Act))
        {
            var here = Block(lines[i].Section ?? MenuSection.Act);
            if (block is { } above && above != here)
            {
                list.Add(MenuSplit.SeparatorIndex);
            }

            block = here;
            list.Add(i);
        }

        return list;
    }

    /// <summary>[S-23691] The block a section stands in: opening, acting and copying are one.</summary>
    private static int Block(MenuSection section) => section <= MenuSection.Copy ? 0 : (int)section;
}

/// <summary>
/// [S-25162] How wide each button of a menu's bar is, so that every word stands on one line: as wide as its word where all fit beside each other,
/// Windows' own width at least. Where they do not, the longest give way first and end in an ellipsis, all short ones staying whole.
/// </summary>
public static class MenuRowWidths
{
    /// <summary>A button's width in Windows' own bar, whatever its word.</summary>
    public const double Least = 60;

    /// <summary>Between two words, half of it on each side.</summary>
    public const double Gap = 8;

    /// <summary>What the buttons of a bar share, at Windows' normal text size: five of the longest words of any language Themia has (Malayalam).</summary>
    public const double Room = 460;

    /// <summary>[S-25164] The widest a menu's list may be, at Windows' normal text size: the longest line of any language Themia has (Malayalam) with its icon and key.</summary>
    public const double List = 600;

    /// <summary>[S-25164] The same at Windows' text size <paramref name="textScale"/>, as <see cref="RoomAt"/>.</summary>
    public static double ListAt(double textScale) => List / Room * RoomAt(textScale);

    /// <summary>The room at Windows' text size <paramref name="textScale"/> (1 to 2.25): it grows with the words, to half as much again.</summary>
    public static double RoomAt(double textScale) => Room * Math.Clamp(double.IsFinite(textScale) ? textScale : 1, 1, 1.5);

    /// <summary>The widths of buttons whose words are <paramref name="words"/> wide, at most <paramref name="room"/> together where <see cref="Least"/> each allows it.</summary>
    public static IReadOnlyList<double> Of(IReadOnlyList<double> words, double room)
    {
        ArgumentNullException.ThrowIfNull(words);
        var wanted = words.Select(word => Math.Max(Least, Math.Ceiling(word) + Gap)).ToList();
        if (wanted.Sum() <= room)
        {
            return wanted;
        }

        // The widest any may be: what is left is shared by those that would take more.
        var left = room;
        var most = Least;
        var open = wanted.Count;
        foreach (var width in wanted.Order())
        {
            most = Math.Max(Least, left / open);
            if (width > most)
            {
                break;
            }

            left -= width;
            open--;
        }

        return [.. wanted.Select(width => Math.Min(width, Math.Floor(most)))];
    }
}
