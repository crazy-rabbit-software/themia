namespace Themia.Core.Shell;

/// <summary>The commands of the desktop surface's own menus: a widget's card, and empty surface in edit mode.</summary>
public enum ShellCommand
{
    /// <summary>A divider.</summary>
    Separator,

    /// <summary>Where the widget view's own commands go (refresh, pause); the view supplies them.</summary>
    WidgetActions,

    /// <summary>[S-25163] Create fence from selection, in edit mode: of the desktop icons among the selected.</summary>
    CreateFence,
    CombineFences,

    BringToFront,
    SendToBack,

    /// <summary>[S-24994] Take the widget's style, and give it to every widget clicked next.</summary>
    CopyStyle,

    /// <summary>[S-24994] Give the style taken to the selection.</summary>
    PasteStyle,

    Cut,
    Copy,
    Paste,

    /// <summary>[S-65] Enter or leave edit mode: one line, "Edit mode", under its pencil on and off ([S-23970]).</summary>
    ToggleEditMode,

    Delete,

    /// <summary>[S-1744] The picker, opened where the right-click was.</summary>
    AddWidget,

    /// <summary>[S-24160] The bar's Add icon, opened on this display: on empty surface alone, a card has it in its Desktop submenu.</summary>
    AddIcon,

    /// <summary>[S-1744] The edit bar's View ▾ menu, opened on this display ([S-3540]).</summary>
    View,

    /// <summary>[S-1744] The edit bar's Display ▾ menu, opened on this display ([S-3540]).</summary>
    Display,

    /// <summary>[S-1582] Every widget on this display.</summary>
    SelectAll,

    /// <summary>[S-1744] The edit bar's settings, opened on this display ([S-3520]).</summary>
    Settings,

    /// <summary>
    /// [S-23692] The widget's own Refresh, pulled out of its view's commands (<see cref="WidgetActions"/>) into the bar; the
    /// host supplies its words and what it does. Greyed for a widget that has none, and with several selected.
    /// </summary>
    Refresh,

    /// <summary>[S-23420] The widget's own Rename (its title bar's name), in the bar as its Refresh is.</summary>
    Rename,

    /// <summary>[S-15832] The widget's settings: its page, edit mode entered for it where it is off; the bar's gear.</summary>
    WidgetSettings,

    /// <summary>
    /// [S-23692] "Desktop": a submenu of what a right-click on empty desktop offers
    /// (<see cref="Desktop.DesktopBackground.OnWidget"/>), so a desktop full of widgets still has it; the host supplies it.
    /// </summary>
    DesktopMenu,
}

/// <summary>One line of a shell menu: what it does, whether it can be clicked, and a toggle's state.</summary>
public readonly record struct ShellMenuItem(ShellCommand Command, bool Enabled = true, bool? Checked = null)
{
    public bool IsSeparator => Command == ShellCommand.Separator;

    /// <summary>[S-23691] Where the line stands under the bar, on a card's menu.</summary>
    public MenuSection? Section => Command switch
    {
        ShellCommand.CreateFence or ShellCommand.CombineFences or ShellCommand.BringToFront or ShellCommand.SendToBack or ShellCommand.CopyStyle or ShellCommand.PasteStyle => MenuSection.Arrange,
        ShellCommand.ToggleEditMode or ShellCommand.AddWidget or ShellCommand.DesktopMenu => MenuSection.Themia,
        _ => null,
    };

    /// <summary>[S-1740] The bar command this line is, if any.</summary>
    public QuickCommand? Quick => Command switch
    {
        ShellCommand.Cut => QuickCommand.Cut,
        ShellCommand.Copy => QuickCommand.Copy,
        ShellCommand.Paste => QuickCommand.Paste,
        ShellCommand.Delete => QuickCommand.Delete,
        ShellCommand.Refresh => QuickCommand.Refresh,
        ShellCommand.Rename => QuickCommand.Rename,
        ShellCommand.WidgetSettings or ShellCommand.Settings => QuickCommand.Settings,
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
/// <param name="HoldsStyle">[S-24994] A style was taken in this session.</param>
/// <param name="SelectedIcons">[S-25163] How many of the selected are desktop icons a fence can hold.</param>
/// <param name="SelectedFences">[S-25052] How many of the selected are fences.</param>
public readonly record struct CardMenuFacts(
    bool EditMode,
    bool CanBringToFront,
    bool CanSendToBack,
    int SelectionCount,
    bool CanPaste,
    bool CanRefresh = false,
    bool CanRename = false,
    bool HoldsStyle = false,
    int SelectedIcons = 0,
    int SelectedFences = 0);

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
    /// [S-23692] A widget card's menu, the same on every widget: its bar, the widget's own few lines, then the shared ones.
    /// <para>
    /// **Outside edit mode** the widget is used, not arranged ([S-1758], [S-12950]: no Cut, Delete or layering there). The bar is
    /// Rename, Refresh, Settings, each always in its place: a widget with no name to change or nothing to refresh shows that one
    /// greyed. Then the view's own commands, then Edit mode, Add widget and Desktop.
    /// </para>
    /// <para>
    /// **In edit mode** it is arranged ([S-1743]): the bar is Cut, Copy, Rename, Delete, Settings, acting on the
    /// selection, with Paste and Refresh the list's first lines ([S-25160]); with several selected Rename and Refresh, one widget's each, are
    /// greyed ([S-15833]). Then, with several desktop icons selected, Create fence from selection ([S-25163]), with several fences Combine as tabs ([S-25052]), Bring to front and
    /// Send to back, [S-24994] Copy style (one widget's) and Paste style (greyed until one was taken), then Edit mode and Add widget. The view's own commands are for using it: not here.
    /// </para>
    /// </summary>
    public static IReadOnlyList<ShellMenuItem> ForCard(CardMenuFacts facts)
    {
        var many = facts.SelectionCount > 1;
        ShellMenuItem rename = new(ShellCommand.Rename, Enabled: facts.CanRename && !many);
        ShellMenuItem refresh = new(ShellCommand.Refresh, Enabled: facts.CanRefresh && !many);
        return facts.EditMode
            ?
            [
                new(ShellCommand.Cut),
                new(ShellCommand.Copy),
                new(ShellCommand.Paste, Enabled: facts.CanPaste),
                rename,
                new(ShellCommand.Delete),
                refresh,
                new(ShellCommand.WidgetSettings),
                .. facts.SelectedIcons > 1 ? [new ShellMenuItem(ShellCommand.CreateFence)] : Array.Empty<ShellMenuItem>(),
                .. facts.SelectedFences > 1 ? [new ShellMenuItem(ShellCommand.CombineFences)] : Array.Empty<ShellMenuItem>(),
                new(ShellCommand.BringToFront, Enabled: many || facts.CanBringToFront),
                new(ShellCommand.SendToBack, Enabled: many || facts.CanSendToBack),
                new(ShellCommand.CopyStyle, Enabled: !many),
                new(ShellCommand.PasteStyle, Enabled: facts.HoldsStyle),
                new(ShellCommand.ToggleEditMode),
                new(ShellCommand.AddWidget),
            ]
            :
            [
                rename,
                refresh,
                new(ShellCommand.WidgetSettings),
                new(ShellCommand.WidgetActions),
                new(ShellCommand.ToggleEditMode),
                new(ShellCommand.AddWidget),
                new(ShellCommand.DesktopMenu),
            ];
    }

    /// <summary>
    /// [S-1744] The menu of empty surface, in edit mode and not while placing: what is done there —
    /// Add widget (the picker at the click), Add icon ([S-24160]), Paste and Select all — then the ways into the bar's menus
    /// in the bar's order (Display, View, Settings: each under its button), then Edit mode (checked). An
    /// action menu: it holds no setting ([S-3590]; Snap is the bar's alone, [S-3516]). [S-23690] Its bar holds Paste and
    /// Settings, in the places a widget's menu has them. Outside edit mode, or while placing, there is none.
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
            new(ShellCommand.AddIcon),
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
    /// [S-23754] Whether a press in edit mode has become a move or a resize: half a grid cell on either axis, the first distance at
    /// which anything lands elsewhere ([S-06]). Under it nothing moves, so it is a click however unsteady the hand; at
    /// <see cref="DragThreshold"/> such a click selected and opened nothing.
    /// </summary>
    public static bool MovesInEdit(double dx, double dy)
        => Math.Abs(dx) >= Geometry.GridGeometry.CellDip / 2 || Math.Abs(dy) >= Geometry.GridGeometry.CellDip / 2;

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
