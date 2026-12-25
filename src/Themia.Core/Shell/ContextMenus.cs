namespace Themia.Core.Shell;

/// <summary>The commands of the desktop surface's own menus: a widget's card, and empty surface in edit mode.</summary>
public enum ShellCommand
{
    /// <summary>A divider.</summary>
    Separator,

    /// <summary>Where the widget view's own commands go (refresh, pause); the view supplies them.</summary>
    WidgetActions,

    BringToFront,
    SendToBack,
    Cut,
    Copy,
    Paste,

    /// <summary>[S-65] Enter or leave edit mode: one line, "Edit mode", checked while on.</summary>
    ToggleEditMode,

    Delete,

    /// <summary>[S-1744] The picker, opened where the right-click was.</summary>
    AddWidget,

    /// <summary>[S-1744] The edit bar's View ▾ menu, opened on this display ([S-3540]).</summary>
    View,

    /// <summary>[S-1744] The edit bar's Display ▾ menu, opened on this display ([S-3540]).</summary>
    Display,

    /// <summary>[S-1582] Every widget on this display.</summary>
    SelectAll,

    /// <summary>[S-1744] The edit bar's settings, opened on this display ([S-3520]).</summary>
    Settings,

    /// <summary>
    /// [S-15830] The widget's own Refresh, pulled out of its view's commands (<see cref="WidgetActions"/>) into the icon row:
    /// only for one widget, whose Refresh it is ([S-15833]); the host supplies its words and what it does.
    /// </summary>
    Refresh,

    /// <summary>[S-23420] The widget's own Rename (its title bar's name), pulled out of its view's commands into the icon row as its Refresh is.</summary>
    Rename,

    /// <summary>
    /// [S-15832] The widget's settings outside edit mode: its page, edit mode entered for it; the icon row's Settings.
    /// </summary>
    WidgetSettings,

    /// <summary>
    /// [S-14321] Where the desktop's background menu goes on the card menu outside edit mode: its lines exactly as
    /// <see cref="Desktop.DesktopBackground.Menu"/> gives them (View, Sort by, Refresh, Paste, New, …, Edit mode,
    /// Add widget, Show more options); the host supplies them.
    /// </summary>
    DesktopMenu,
}

/// <summary>One line of a shell menu: what it does, whether it can be clicked, and a toggle's state.</summary>
public readonly record struct ShellMenuItem(ShellCommand Command, bool Enabled = true, bool? Checked = null)
{
    public bool IsSeparator => Command == ShellCommand.Separator;

    /// <summary>[S-1740] The icon-row command this line is, if any.</summary>
    public QuickCommand? Quick => Command switch
    {
        ShellCommand.Cut => QuickCommand.Cut,
        ShellCommand.Copy => QuickCommand.Copy,
        ShellCommand.Paste => QuickCommand.Paste,
        ShellCommand.Delete => QuickCommand.Delete,
        ShellCommand.Refresh => QuickCommand.Refresh,
        ShellCommand.Rename => QuickCommand.Rename,
        ShellCommand.WidgetSettings => QuickCommand.Settings,
        _ => null,
    };

    public MenuLine Line => IsSeparator ? MenuLine.Separator : MenuLine.Entry(Quick);

    internal static ShellMenuItem Divider => new(ShellCommand.Separator);
}

/// <summary>What a widget card's menu depends on, read when it opens.</summary>
/// <param name="EditMode">Whether the desktop is in edit mode.</param>
/// <param name="CanBringToFront">It is not already in front of everything it overlaps.</param>
/// <param name="CanSendToBack">It is not already behind everything it overlaps.</param>
/// <param name="SelectionCount">How many widgets the commands act on ([S-1592]); outside edit mode the one clicked.</param>
/// <param name="CanPaste">Themia's widget clipboard holds something.</param>
/// <param name="CanRefresh">[S-15830] The widget's view offers a Refresh now (a line with the refresh glyph among its commands).</param>
/// <param name="CanRename">[S-23420] The widget's view offers a Rename now (a line with the rename glyph among its commands).</param>
public readonly record struct CardMenuFacts(
    bool EditMode,
    bool CanBringToFront,
    bool CanSendToBack,
    int SelectionCount,
    bool CanPaste,
    bool CanRefresh = false,
    bool CanRename = false);

/// <summary>What the empty-surface menu depends on.</summary>
/// <param name="EditMode">Whether the desktop is in edit mode; outside it empty surface is the desktop, whose own background menu opens ([S-5548]).</param>
/// <param name="Placing">A placement is under way: then a right-click cancels it ([S-1587]) and opens nothing.</param>
/// <param name="CanPaste">Themia's widget clipboard holds something.</param>
/// <param name="HasWidgets">The display shows at least one widget.</param>
public readonly record struct SurfaceMenuFacts(bool EditMode, bool Placing, bool CanPaste, bool HasWidgets);

/// <summary>[S-1743]..[S-1745] Which commands the shell's menus offer, and in what order.</summary>
public static class ShellMenus
{
    /// <summary>
    /// [S-1743] A widget card's menu in edit mode (outside it, [S-1758]). The icon row is Cut, Copy, Paste and Delete
    /// ([S-1740]), and the widget's Rename and Refresh before Delete when one widget is selected and its view offers them
    /// ([S-23420], [S-15830]);
    /// there is no Duplicate, Copy then Paste does that. The list holds the view's own
    /// commands, the layering pair, and entering or leaving edit mode. Nothing on it changes how the
    /// widget looks: that is its page's ([S-1746], [S-6536]), so there is no Settings.
    /// </summary>
    public static IReadOnlyList<ShellMenuItem> ForCard(CardMenuFacts facts)
    {
        if (!facts.EditMode)
        {
            return ForCardInUse(facts);
        }

        var many = facts.SelectionCount > 1;
        var items = new List<ShellMenuItem>
        {
            new(ShellCommand.Cut),
            new(ShellCommand.Copy),
            new(ShellCommand.Paste, Enabled: facts.CanPaste),
            new(ShellCommand.Delete),
        };

        items.AddRange(OwnInRow(facts));

        items.Add(new(ShellCommand.WidgetActions));
        items.Add(ShellMenuItem.Divider);
        items.Add(new(ShellCommand.BringToFront, Enabled: many || facts.CanBringToFront));
        items.Add(new(ShellCommand.SendToBack, Enabled: many || facts.CanSendToBack));

        items.Add(ShellMenuItem.Divider);
        items.Add(new(ShellCommand.ToggleEditMode));
        return items;
    }

    /// <summary>
    /// [S-1758] [S-14321] A widget card's menu outside edit mode, while the widget is being used rather than arranged
    /// (owner, 2026-11-20: "the right click menu that appears when over a widget should be extended and look (in terms of
    /// style) the same as the one on the desktop"; asked, "Widget + desktop menu"): the view's own commands, then the
    /// desktop's background menu whole ([S-5548]), so a right-click on a widget never loses the desktop's menu. Its Edit
    /// mode and Add widget are the desktop menu's, once. [S-12950] No Delete, no Cut, Copy or Paste of widgets and no layering:
    /// those arrange the desktop, and outside edit mode the widget is held where it is.
    /// <para>
    /// [S-15830]..[S-15832] (owner, 2026-11-21: "add a top row for the right click menus on the widgets if it makes sense. for
    /// example for the delete button or the refresh button") The widget's own commands that are short, frequent and have a
    /// clear picture stand in Windows' icon row: its Rename and Refresh ([S-23420]), then Widget settings; the rest of its commands and the desktop's
    /// menu are the list. A widget with neither has one such command, a labelled line, and no row ([S-1741]).
    /// </para>
    /// </summary>
    private static List<ShellMenuItem> ForCardInUse(CardMenuFacts facts)
    {
        var items = new List<ShellMenuItem>();
        items.AddRange(OwnInRow(facts));

        items.Add(new(ShellCommand.WidgetActions));
        items.Add(new(ShellCommand.WidgetSettings));
        items.Add(ShellMenuItem.Divider);
        items.Add(new(ShellCommand.DesktopMenu));
        return items;
    }

    /// <summary>
    /// [S-15830] [S-15833] [S-23420] The widget's own commands that go to the row, its Rename and its Refresh: where its view
    /// offers them and the menu is for that widget alone. With several selected they stay lines among the widget's own
    /// commands, since they act on the one clicked, not on all of them (the row holds what acts on the whole selection).
    /// </summary>
    private static IEnumerable<ShellMenuItem> OwnInRow(CardMenuFacts facts)
    {
        if (facts.SelectionCount > 1)
        {
            yield break;
        }

        if (facts.CanRename)
        {
            yield return new(ShellCommand.Rename);
        }

        if (facts.CanRefresh)
        {
            yield return new(ShellCommand.Refresh);
        }
    }

    /// <summary>
    /// [S-14321] A widget's own line on the card menu outside edit mode, worded beside the desktop's: a line that reads
    /// exactly as the desktop menu's Refresh (<paramref name="desktopRefresh"/>, which reads the desktop again) says it is
    /// the widget's (<paramref name="widgetRefresh"/>, "Refresh widget"); any other line keeps its words (a kit's
    /// "Refresh · updated 5 min ago" already differs).
    /// </summary>
    public static string WidgetLine(string text, string desktopRefresh, string widgetRefresh)
    {
        ArgumentNullException.ThrowIfNull(text);
        return string.Equals(text, desktopRefresh, StringComparison.Ordinal) ? widgetRefresh : text;
    }

    /// <summary>
    /// [S-1744] The menu of empty surface, in edit mode and not while placing: what is done there —
    /// Add widget (the picker at the click), Paste and Select all — then the ways into the bar's menus
    /// in the bar's order (Display, View, Settings: each under its button), then Edit mode (checked). An
    /// action menu: it holds no setting ([S-3590]; Snap is the bar's alone, [S-3516]). A list alone,
    /// as Windows' own desktop menu is: Paste is the only icon-row command, and one icon is no row
    /// ([S-1741]). Outside edit mode, or while placing, there is none.
    /// </summary>
    public static IReadOnlyList<ShellMenuItem> ForSurface(SurfaceMenuFacts facts)
    {
        if (!facts.EditMode || facts.Placing)
        {
            return [];
        }

        return
        [
            new(ShellCommand.AddWidget),
            new(ShellCommand.Paste, Enabled: facts.CanPaste),
            new(ShellCommand.SelectAll, Enabled: facts.HasWidgets),
            ShellMenuItem.Divider,
            new(ShellCommand.Display),
            new(ShellCommand.View),
            new(ShellCommand.Settings),
            ShellMenuItem.Divider,
            new(ShellCommand.ToggleEditMode),
        ];
    }
}

/// <summary>What a left-button press on a widget card in edit mode starts.</summary>
public enum CardPress
{
    /// <summary>Nothing: not edit mode, or not the left button.</summary>
    None,

    /// <summary>[S-1580] Ctrl+click: in or out of the selection, and nothing else.</summary>
    ToggleSelect,

    /// <summary>A press on a resize handle.</summary>
    Resize,

    /// <summary>A press on the card itself: a move if it travels, a click if it does not.</summary>
    Move,
}

/// <summary>[S-1745] Telling a click on a card from a drag and from selecting, as pure rules.</summary>
public static class CardGestures
{
    /// <summary>
    /// DIPs the pointer must travel, on either axis, before a press is a drag rather than a click: [S-13060] the one
    /// threshold, the parts' that wait for the release (a slider's track) too.
    /// </summary>
    public const double DragThreshold = Widgets.PressGesture.DragThreshold;

    /// <summary>What a press starts.</summary>
    public static CardPress Press(bool editMode, bool leftButton, bool ctrl, bool onHandle)
    {
        if (!editMode || !leftButton)
        {
            return CardPress.None;
        }

        if (ctrl)
        {
            return CardPress.ToggleSelect;
        }

        return onHandle ? CardPress.Resize : CardPress.Move;
    }

    /// <summary>Whether the pointer has travelled far enough from the press to be a drag.</summary>
    public static bool Travelled(double dx, double dy) => Widgets.PressGesture.Travelled(dx, dy);

    /// <summary>
    /// [S-1751] Whether the widget's own content (header and view) takes pointer input. In edit mode
    /// it does not: a press, right-click or hover is the card's (select, drag, the card menu), never
    /// a row's, a button's or an item menu's.
    /// </summary>
    public static bool ContentTakesInput(bool editMode) => !editMode;

    /// <summary>
    /// [S-2008] [S-13060] Whether a left press on a card outside edit mode that travels past <see cref="DragThreshold"/> moves
    /// it (with the selection it is in, [S-11879]): a desktop icon on a real desktop, pressed anywhere but in its rename box
    /// (<paramref name="typing"/>: the drag selects its text). [S-12950] No other widget moves there
    /// (<see cref="Desktop.WidgetLock"/>): the press stays its own. The move never turns edit mode on (owner, 2026-11-15:
    /// "when dragging widgets it goes into full edit mode, i dont want that").
    /// </summary>
    public static bool MovesLocked(bool editMode, bool preview, bool leftButton, bool isIcon, bool typing)
        => !editMode && !preview && leftButton && !typing && !Desktop.WidgetLock.Holds(editMode, isIcon);

    /// <summary>
    /// [S-2000] Whether a click on the card (one no child of the view took) opens what the widget is
    /// about: a plain left click (no Ctrl, Shift or Alt) outside edit mode, on a real desktop card (never a
    /// debug render's preview, [S-1251]) that is not showing its Set up button ([S-1862]). In edit mode
    /// a click selects ([S-1745]). At once: a double-click is nothing of the card's ([S-65]), so
    /// there is nothing to wait for.
    /// </summary>
    public static bool Opens(bool editMode, bool preview, bool leftButton, bool modifier, bool showsSetup)
        => !editMode && !preview && leftButton && !modifier && !showsSetup;
}
