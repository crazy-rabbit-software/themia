using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Desktop;

/// <summary>[S-5548] A command of the desktop's background menu.</summary>
public enum DesktopMenuCommand
{
    /// <summary>[S-65] "Edit mode": enter edit mode, as the card menu's line and Ctrl+Alt+W do.</summary>
    EditMode,

    /// <summary>[S-25085] "Show over windows": the desktop over the open windows, as its key does.</summary>
    Peek,

    /// <summary>[S-25085] "Back behind windows": the line in its place while the desktop is up.</summary>
    EndPeek,

    /// <summary>Enter edit mode and open Add widget ([S-11707]).</summary>
    AddWidget,

    /// <summary>[S-24160] Enter edit mode and open Add icon ([S-23460]).</summary>
    AddIcon,

    /// <summary>[S-5554] Sort by › Name: the display's items back into the grid in name order.</summary>
    SortByName,

    /// <summary>[S-5554] Sort by › Size.</summary>
    SortBySize,

    /// <summary>[S-5554] Sort by › Item type.</summary>
    SortByItemType,

    /// <summary>[S-5554] Sort by › Date modified.</summary>
    SortByDateModified,

    /// <summary>[S-5554] Refresh: read the desktop again, as F5 does ([S-5545]).</summary>
    Refresh,

    /// <summary>[S-24959] Find icon: a search over the icons of every view.</summary>
    FindIcon,

    /// <summary>[S-5593] View › Large icons.</summary>
    LargeIcons,

    /// <summary>[S-5593] View › Medium icons.</summary>
    MediumIcons,

    /// <summary>[S-5593] View › Small icons.</summary>
    SmallIcons,

    /// <summary>[S-13970] View › Text below icons.</summary>
    TextBelowIcons,

    /// <summary>[S-13970] View › Text beside icons.</summary>
    TextBesideIcons,

    /// <summary>[S-13970] View › Icons only.</summary>
    IconsOnly,

    /// <summary>[S-5594] View › Auto arrange icons: once, now: the icons packed from the top-left corner in column order.</summary>
    AutoArrangeIcons,

    /// <summary>[S-25100] View › Align icons to grid: the icons of the view in sight in the cells of an icon grid, or free.</summary>
    AlignIconsToGrid,

    /// <summary>[S-25101] View › Compact spacing.</summary>
    CompactSpacing,

    /// <summary>[S-25101] View › Normal spacing.</summary>
    NormalSpacing,

    /// <summary>[S-25101] View › Wide spacing.</summary>
    WideSpacing,

    /// <summary>[S-24803] View › Show desktop icons: all of them on this display, or none.</summary>
    ShowIcons,

    /// <summary>[S-24969] Everything a double-click hid on this display back, its first line while it is hidden.</summary>
    ShowEverything,

    /// <summary>The clipboard's files into the desktop folder, as Ctrl+V ([S-5545]).</summary>
    Paste,

    /// <summary>A shortcut to each of the clipboard's files (the shell's "pastelink").</summary>
    PasteShortcut,

    /// <summary>New › Folder.</summary>
    NewFolder,

    /// <summary>New › Shortcut: Windows' Create Shortcut wizard.</summary>
    NewShortcut,

    /// <summary>Windows Settings' Display page.</summary>
    DisplaySettings,

    /// <summary>Windows Settings' Personalisation page.</summary>
    Personalise,

    /// <summary>Windows Terminal in the desktop folder.</summary>
    OpenInTerminal,

    /// <summary>The shell's classic background menu.</summary>
    ShowMoreOptions,

    /// <summary>[S-13103] "Undo Rename" (Ctrl+Z): the desktop's own file step taken back, as Explorer's line.</summary>
    Undo,
}

/// <summary>[S-5548] The submenus of the desktop's background menu, each with its own title.</summary>
public enum DesktopMenuGroup
{
    /// <summary>View ›.</summary>
    View,

    /// <summary>Sort by ›.</summary>
    SortBy,

    /// <summary>New ›: Folder, Shortcut, then the shell's New file types, which the host appends.</summary>
    New,
}

/// <summary>
/// [S-5548] One line of the desktop's background menu: a command (with a check mark while
/// <see cref="Checked"/>, or with a radio's dot while <see cref="Chosen"/>: one of a set of which one
/// holds, as Explorer marks the icon size and the sort), a submenu (<see cref="Group"/>, its title) of
/// command lines (<see cref="Children"/>), or a separator (neither).
/// </summary>
public sealed record DesktopMenuEntry(DesktopMenuCommand? Command, DesktopMenuGroup? Group, IReadOnlyList<DesktopMenuEntry> Children, bool Checked)
{
    /// <summary>[S-5593] [S-5596] Null for a plain or checked line; for one of a set, whether it is the one that holds (it carries the dot).</summary>
    public bool? Chosen { get; init; }

    /// <summary>One of a set of which one holds: the dot while <paramref name="chosen"/>.</summary>
    public static DesktopMenuEntry Radio(DesktopMenuCommand command, bool chosen) => new(command, null, [], false) { Chosen = chosen };

    /// <summary>A divider between groups.</summary>
    public static DesktopMenuEntry Separator { get; } = new(null, null, [], false);

    /// <summary>Whether this is a divider.</summary>
    public bool IsSeparator => Command is null && Group is null;

    /// <summary>A plain command line.</summary>
    public static DesktopMenuEntry Of(DesktopMenuCommand command, bool @checked = false) => new(command, null, [], @checked);

    /// <summary>A submenu of command lines.</summary>
    public static DesktopMenuEntry Sub(DesktopMenuGroup group, params DesktopMenuEntry[] children) => new(null, group, children, false);
}

/// <summary>[S-5548] What the desktop's background menu depends on.</summary>
/// <param name="ClipboardHasFiles">Files are on the clipboard.</param>
/// <param name="HasTerminal">Windows Terminal is installed.</param>
/// <param name="IconSize">[S-5593] The view's icon size.</param>
/// <param name="Sort">[S-5596] What the icons were last sorted by.</param>
/// <param name="Undo">[S-13103] The desktop file step Ctrl+Z would take back, or null (<see cref="DesktopFileUndo.Offered"/>).</param>
/// <param name="IconLayout">[S-13970] The view's icon layout.</param>
/// <param name="IconsShown">[S-24803] The display shows the desktop's icons.</param>
/// <param name="MoreOptions">[S-24806] Windows' menus offer Show more options.</param>
/// <param name="ManyViews">[S-24959] There is a view besides the one in sight.</param>
/// <param name="EverythingHidden">[S-24969] A double-click hid everything on this display.</param>
/// <param name="Grid">[S-25100] The view's icon grid.</param>
/// <param name="Peeking">[S-25085] The desktop is up over the open windows.</param>
public readonly record struct DesktopBackgroundFacts(
    bool ClipboardHasFiles,
    bool HasTerminal,
    DesktopIconSize IconSize = DesktopIconSize.Medium,
    DesktopSortBy Sort = DesktopSortBy.Name,
    DesktopUndoName? Undo = null,
    DesktopIconLayout IconLayout = DesktopIconLayout.Below,
    bool IconsShown = true,
    bool MoreOptions = true,
    bool ManyViews = false,
    bool EverythingHidden = false,
    IconGrid Grid = default,
    bool Peeking = false)
{
    /// <summary>The facts of <paramref name="state"/> on the display <paramref name="displayId"/> the menu opens on, which shows <paramref name="view"/>: how its icons are drawn ([S-24430]) and the last sort.</summary>
    public static DesktopBackgroundFacts Of(AppState state, ViewState view, string displayId, bool clipboardHasFiles, bool hasTerminal, DesktopUndoName? undo = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(view);
        return new(clipboardHasFiles, hasTerminal, view.IconSize, state.Desktop.Sort, undo, view.IconLayout, DesktopViews.IconsOn(state, displayId), Grid: view.IconGrid);
    }
}

/// <summary>
/// [S-5548] [S-5552] The desktop's background menu as pure rules: which lines it holds, and whether a
/// command chosen in the shell's classic menu was one of New ›'s.
/// </summary>
public static class DesktopBackground
{
    /// <summary>The verb of New ›'s Folder line, which every New › holds.</summary>
    public const string NewFolderVerb = "NewFolder";

    /// <summary>
    /// [S-5548] [S-5551] [S-5554] [S-5557] The background menu, as Windows 11's desktop shows it:
    /// **View ›** ([S-5593], [S-5594]: Large, Medium and Small icons, the one in force carrying the dot; [S-13970] Text
    /// below icons, Text beside icons and Icons only, a set of their own after a separator, as File Explorer's View
    /// lists its layouts after its sizes; Auto arrange icons, which packs the icons once, now: no setting, no check mark; [S-24803] Show desktop icons,
    /// checked while this display shows them; before it [S-25100] Align icons to grid, checked while the view has its icon grid on, and then the space it keeps, a set), **Sort by ›** (Name, Size, Item type, Date
    /// modified, the last sort carrying the dot, [S-5596]) and
    /// **Refresh**, before it [S-24959] **Find icon** while there are several views; **Paste** and **Paste shortcut** while the clipboard holds files, and **New ›**
    /// (Folder, Shortcut; the host appends the shell's file types); **Display settings**,
    /// **Personalise** and, where Windows Terminal is installed, **Open in Terminal**; Themia's own
    /// **Show over windows** ([S-25085]; while it is, Back behind windows), **Edit mode** and **Add widget**, where an app's lines go; **Show more options** last. One
    /// separator between the groups, never two in a row and none at an end. [S-13103] **Undo …** after Paste shortcut
    /// while Ctrl+Z would take back one of the desktop's file steps (a delete, a copy, a move, a new folder, a shortcut,
    /// a rename), as Explorer's own line ("Undo Delete"). [S-24969] Over them all Show icons and widgets, while everything on the display is hidden.
    /// </summary>
    public static IReadOnlyList<DesktopMenuEntry> Menu(DesktopBackgroundFacts facts)
    {
        var lines = new List<DesktopMenuEntry>
        {
            DesktopMenuEntry.Sub(
                DesktopMenuGroup.View,
                [
                DesktopMenuEntry.Radio(DesktopMenuCommand.LargeIcons, facts.IconSize == DesktopIconSize.Large),
                DesktopMenuEntry.Radio(DesktopMenuCommand.MediumIcons, facts.IconSize == DesktopIconSize.Medium),
                DesktopMenuEntry.Radio(DesktopMenuCommand.SmallIcons, facts.IconSize == DesktopIconSize.Small),
                DesktopMenuEntry.Separator,
                DesktopMenuEntry.Radio(DesktopMenuCommand.TextBelowIcons, facts.IconLayout == DesktopIconLayout.Below),
                DesktopMenuEntry.Radio(DesktopMenuCommand.TextBesideIcons, facts.IconLayout == DesktopIconLayout.Beside),
                DesktopMenuEntry.Radio(DesktopMenuCommand.IconsOnly, facts.IconLayout == DesktopIconLayout.IconOnly),
                DesktopMenuEntry.Separator,
                DesktopMenuEntry.Of(DesktopMenuCommand.AutoArrangeIcons),
                DesktopMenuEntry.Of(DesktopMenuCommand.AlignIconsToGrid) with { Checked = facts.Grid.On },
                .. Spacing(facts.Grid),
                DesktopMenuEntry.Of(DesktopMenuCommand.ShowIcons) with { Checked = facts.IconsShown },
                ]),
            DesktopMenuEntry.Sub(
                DesktopMenuGroup.SortBy,
                DesktopMenuEntry.Radio(DesktopMenuCommand.SortByName, facts.Sort == DesktopSortBy.Name),
                DesktopMenuEntry.Radio(DesktopMenuCommand.SortBySize, facts.Sort == DesktopSortBy.Size),
                DesktopMenuEntry.Radio(DesktopMenuCommand.SortByItemType, facts.Sort == DesktopSortBy.ItemType),
                DesktopMenuEntry.Radio(DesktopMenuCommand.SortByDateModified, facts.Sort == DesktopSortBy.DateModified)),
        };

        if (facts.EverythingHidden)
        {
            lines.InsertRange(0, [DesktopMenuEntry.Of(DesktopMenuCommand.ShowEverything), DesktopMenuEntry.Separator]);
        }

        if (facts.ManyViews)
        {
            lines.Add(DesktopMenuEntry.Of(DesktopMenuCommand.FindIcon));
        }

        lines.Add(DesktopMenuEntry.Of(DesktopMenuCommand.Refresh));
        lines.Add(DesktopMenuEntry.Separator);
        if (facts.ClipboardHasFiles)
        {
            lines.Add(DesktopMenuEntry.Of(DesktopMenuCommand.Paste));
            lines.Add(DesktopMenuEntry.Of(DesktopMenuCommand.PasteShortcut));
        }

        if (facts.Undo is not null)
        {
            lines.Add(DesktopMenuEntry.Of(DesktopMenuCommand.Undo));
        }

        lines.Add(DesktopMenuEntry.Sub(
            DesktopMenuGroup.New,
            DesktopMenuEntry.Of(DesktopMenuCommand.NewFolder),
            DesktopMenuEntry.Of(DesktopMenuCommand.NewShortcut)));
        lines.Add(DesktopMenuEntry.Separator);
        lines.Add(DesktopMenuEntry.Of(DesktopMenuCommand.DisplaySettings));
        lines.Add(DesktopMenuEntry.Of(DesktopMenuCommand.Personalise));
        if (facts.HasTerminal)
        {
            lines.Add(DesktopMenuEntry.Of(DesktopMenuCommand.OpenInTerminal));
        }

        lines.Add(DesktopMenuEntry.Separator);
        lines.Add(DesktopMenuEntry.Of(facts.Peeking ? DesktopMenuCommand.EndPeek : DesktopMenuCommand.Peek));
        lines.Add(DesktopMenuEntry.Of(DesktopMenuCommand.EditMode));
        lines.Add(DesktopMenuEntry.Of(DesktopMenuCommand.AddWidget));
        lines.Add(DesktopMenuEntry.Of(DesktopMenuCommand.AddIcon));
        if (facts.MoreOptions)
        {
            lines.Add(DesktopMenuEntry.Separator);
            lines.Add(DesktopMenuEntry.Of(DesktopMenuCommand.ShowMoreOptions));
        }

        return lines;
    }

    /// <summary>[S-25101] The space the icon grid keeps, a set of its own between separators; none with the grid off, where there is nothing to space.</summary>
    private static DesktopMenuEntry[] Spacing(IconGrid grid)
        => !grid.On ? [] :
        [
            DesktopMenuEntry.Separator,
            DesktopMenuEntry.Radio(DesktopMenuCommand.CompactSpacing, grid.Spacing == IconSpacing.Compact),
            DesktopMenuEntry.Radio(DesktopMenuCommand.NormalSpacing, grid.Spacing == IconSpacing.Normal),
            DesktopMenuEntry.Radio(DesktopMenuCommand.WideSpacing, grid.Spacing == IconSpacing.Wide),
            DesktopMenuEntry.Separator,
        ];

    /// <summary>
    /// [S-23692] The background menu as the Desktop submenu of a widget's menu holds it: without Edit mode and Add widget, which
    /// that menu has itself, and without Show more options, which is Windows' classic menu of a file, a folder or the empty
    /// desktop, never a widget's.
    /// </summary>
    public static IReadOnlyList<DesktopMenuEntry> OnWidget(DesktopBackgroundFacts facts)
        => [.. Menu(facts).Where(line => line.Command is not (DesktopMenuCommand.EditMode or DesktopMenuCommand.AddWidget or DesktopMenuCommand.ShowMoreOptions))];

    /// <summary>[S-5554] The criterion a Sort by line sorts by; null for any other command.</summary>
    public static DesktopSortBy? SortOf(DesktopMenuCommand command) => command switch
    {
        DesktopMenuCommand.SortByName => DesktopSortBy.Name,
        DesktopMenuCommand.SortBySize => DesktopSortBy.Size,
        DesktopMenuCommand.SortByItemType => DesktopSortBy.ItemType,
        DesktopMenuCommand.SortByDateModified => DesktopSortBy.DateModified,
        _ => null,
    };

    /// <summary>[S-5593] The icon size a View › size line sets; null for any other command.</summary>
    public static DesktopIconSize? SizeOf(DesktopMenuCommand command) => command switch
    {
        DesktopMenuCommand.LargeIcons => DesktopIconSize.Large,
        DesktopMenuCommand.MediumIcons => DesktopIconSize.Medium,
        DesktopMenuCommand.SmallIcons => DesktopIconSize.Small,
        _ => null,
    };

    /// <summary>[S-13970] The icon layout a View › layout line sets; null for any other command.</summary>
    public static DesktopIconLayout? LayoutOf(DesktopMenuCommand command) => command switch
    {
        DesktopMenuCommand.TextBelowIcons => DesktopIconLayout.Below,
        DesktopMenuCommand.TextBesideIcons => DesktopIconLayout.Beside,
        DesktopMenuCommand.IconsOnly => DesktopIconLayout.IconOnly,
        _ => null,
    };

    /// <summary>[S-25101] The space between icons a View › spacing line sets; null for any other command.</summary>
    public static IconSpacing? SpacingOf(DesktopMenuCommand command) => command switch
    {
        DesktopMenuCommand.CompactSpacing => IconSpacing.Compact,
        DesktopMenuCommand.NormalSpacing => IconSpacing.Normal,
        DesktopMenuCommand.WideSpacing => IconSpacing.Wide,
        _ => null,
    };

    /// <summary>
    /// [S-5552] Whether the command chosen in the shell's classic menu (Show more options) is one of
    /// New ›'s: its submenu (the verbs of the lines beside it, <paramref name="siblingVerbs"/>) holds
    /// New › Folder. A top-level command has no siblings here. The modern menu's New › knows its own lines.
    /// </summary>
    public static bool IsNewCommand(IReadOnlyList<string?>? siblingVerbs)
        => siblingVerbs is not null && siblingVerbs.Any(v => string.Equals(v, NewFolderVerb, StringComparison.OrdinalIgnoreCase));
}
