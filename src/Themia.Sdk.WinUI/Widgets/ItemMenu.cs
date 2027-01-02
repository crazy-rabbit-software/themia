using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Shell.Motion;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.App.Widgets;

/// <summary>
/// One line of a context menu: a command, a checkable command, a submenu, or a separator. Context menus only: a
/// settings page's line, a widget's own included, is a <see cref="Themia.Core.Settings.SettingsLine"/>.
/// </summary>
/// <param name="Glyph">Segoe Fluent glyph, or null for none.</param>
/// <param name="Text">The label; on an icon-row command it is the tooltip and the accessible name.</param>
/// <param name="Action">What a click does; null makes this entry a separator.</param>
/// <param name="Danger">Destructive (delete, clear): drawn in the critical colour in the list.</param>
/// <param name="Disabled">Shown but not clickable, e.g. "Move up" on the first row.</param>
/// <param name="Checked">Non-null makes the entry a toggle showing this state.</param>
/// <param name="Children">
/// [S-1456] Non-null makes the entry a submenu of these entries (its own <paramref name="Action"/>
/// is ignored) — e.g. a destructive command one level down, so a stray click cannot reach it.
/// </param>
/// <param name="Quick">
/// [S-1740] The Windows 11 icon-row command this entry is (Cut, Copy, Paste, Rename, Share,
/// Duplicate, Refresh, Settings, Delete). <see cref="ContextMenuLayout"/> decides whether it goes to the row.
/// </param>
/// <param name="Section">[S-23691] Where the line stands under the bar; a menu none of whose lines says one keeps its order.</param>
/// <param name="Shortcut">
/// [S-1753] The key that does the same, shown beside the label as Windows writes it ("Ctrl+C",
/// <see cref="KeyChordText"/>); shown only, never registered.
/// </param>
/// <param name="IconFile">
/// [S-6416] A file whose shell icon is the line's icon, in place of <paramref name="Glyph"/> (an app in
/// "Open with", as Explorer draws it).
/// </param>
/// <param name="Group">
/// [S-3718] With <paramref name="Checked"/>, the entry is one of a set of choices of which one holds
/// (Windows draws a dot, not a tick): the entries of one group sharing this name.
/// </param>
/// <param name="Detail">[S-21724] A few words about the entry at the line's end, where another has its key ("3h"); none on an entry with one.</param>
/// <param name="Word">[S-25162] What a bar command says under its icon where <paramref name="Text"/> says more ("Cut" of "Cut 3 widgets").</param>
public readonly record struct ItemMenuEntry(
    string? Glyph,
    string Text,
    Action? Action,
    bool Danger = false,
    bool Disabled = false,
    bool? Checked = null,
    IReadOnlyList<ItemMenuEntry>? Children = null,
    QuickCommand? Quick = null,
    KeyChord? Shortcut = null,
    string? IconFile = null,
    string? Group = null,
    string? Detail = null,
    MenuSection? Section = null,
    string? Word = null)
{
    /// <summary>[S-25017] The tone <see cref="IconFile"/>'s icon is drawn in: a desktop icon the line stands for; null for a menu's own.</summary>
    public IconTint? IconTint { get; init; }

    /// <summary>A divider between groups. Leading, trailing and doubled separators are dropped.</summary>
    public static ItemMenuEntry Separator => new(null, string.Empty, null);

    public bool IsSeparator => Action is null && Children is null;

    /// <summary>
    /// [S-1740] Toggles and submenus never go to the icon row: an icon cannot show a check or an arrow. [S-14772] A text
    /// format does, its state lit as Windows' text menu lights it (<see cref="ContextMenuLayout.IsFormat"/>).
    /// </summary>
    internal MenuLine Line => IsSeparator ? MenuLine.Separator
        : MenuLine.Entry(Children is null && (Checked is null || Quick is { } quick && ContextMenuLayout.IsFormat(quick)) ? Quick : null, Section);
}

/// <summary>
/// [S-23693] What an item's menu opens in, a widget's card: the bar commands that are the widget's whatever was right-clicked in it.
/// </summary>
public interface IMenuHome
{
    /// <summary>Its Refresh, where it has one, and its Settings: read as a menu opens.</summary>
    IReadOnlyList<ItemMenuEntry> MenuBar { get; }
}

/// <summary>
/// Every context menu in Themia: a widget card's, an item's inside a widget (a row, a file, a day),
/// the empty desktop's in edit mode, and a view chip's.
/// <para>
/// [S-1740] Drawn the way Windows 11's File Explorer draws its menu: a <see cref="CommandBarFlyout"/>,
/// always expanded, with the common commands as a bar of icons on top and the labelled list below
/// (a plain <see cref="MenuFlyout"/> of the same list when there is no bar: a submenu, Windows' own background menu, [S-1741]).
/// Which entry goes where is <see cref="ContextMenuLayout"/>'s, tested in Core. This is the one place
/// that builds a menu, so they all look and behave alike: shown at the pointer, the event marked
/// handled so the card's menu does not open on top of it, and a click that throws is logged instead
/// of taking the process down from inside a XAML event.
/// </para>
/// </summary>
public static partial class ItemMenu
{
    private const string Scope = "item-menu";

    /// <summary>The shell icon of a file at a pixel size (the host's icon cache), for a line with an <see cref="ItemMenuEntry.IconFile"/>.</summary>
    private static Func<string, int, Task<ImageSource?>>? _fileIcons;

    /// <summary>The host's shell-icon reader. Once per process, before any menu is shown.</summary>
    internal static void InstallFileIcons(Func<string, int, Task<ImageSource?>> icons)
    {
        ArgumentNullException.ThrowIfNull(icons);
        if (Interlocked.CompareExchange(ref _fileIcons, icons, null) is not null)
        {
            throw new InvalidOperationException("the file icons are installed once per process");
        }
    }

    /// <summary>[S-24536] The host's: a menu opens.</summary>
    internal static Action? Opened { get; set; }

    /// <summary>[S-24806] How the user has Windows draw a right-click menu, asked as each menu is built. The host's; Windows' own look until it is given.</summary>
    public static Func<ExplorerMenu> Explorer { get; internal set; } = static () => ExplorerMenu.Standard;

#if DEBUG
    /// <summary>Debug checks only (<c>--check menus</c>): takes a menu's entries in place of opening it.</summary>
    internal static Action<IReadOnlyList<ItemMenuEntry>>? Reader { get; set; }
#endif

    /// <summary>[S-7011] A kit item's line as an entry: its words, its glyph, its key and its place are the kit's; <paramref name="run"/> carries it out.</summary>
    public static ItemMenuEntry Entry(KitMenuLine line, Action run)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(run);
        var action = line.Action;
        return new ItemMenuEntry(
            KitIcons.Glyph(action),
            action.Label,
            run,
            Danger: action.Kind == KitActionKind.Delete,
            Disabled: action.Disabled,
            Checked: action.Kind == KitActionKind.Toggle ? action.Checked : null,
            Quick: line.Quick,
            Shortcut: line.Shortcut,
            Section: line.Section);
    }

    /// <summary>
    /// [S-23693] The entries of an item's menu with its widget's own bar commands after them (<see cref="IMenuHome"/>: Refresh,
    /// Settings), so every menu opened in a widget has the bar, those two at its end. One the entries hold already is not added
    /// twice; a menu outside a widget (a desktop icon's) and an empty one stay as they are.
    /// </summary>
    internal static IReadOnlyList<ItemMenuEntry> InWidget(DependencyObject target, IEnumerable<ItemMenuEntry> entries)
    {
        // A menu with Cut is a file's or a text's: Windows' own bar, which has neither.
        List<ItemMenuEntry> list = [.. entries];
        if (list.Count == 0 || list.Exists(e => e.Quick == QuickCommand.Cut))
        {
            return list;
        }

        for (var node = target; node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (node is IMenuHome home)
            {
                list.AddRange(home.MenuBar.Where(own => list.TrueForAll(e => e.Quick != own.Quick)));
                break;
            }
        }

        return list;
    }

    /// <summary>How the entries of a menu are laid: <paramref name="laid"/> the entries, the split their bar and list.</summary>
    internal static MenuSplit Laid(IEnumerable<ItemMenuEntry> entries, out IReadOnlyList<ItemMenuEntry> laid)
    {
        laid = [.. entries];
        return Split(laid);
    }

    /// <summary>
    /// Build a menu of <paramref name="entries"/>, or null when there is nothing in it.
    /// <para>
    /// [S-1740] With an icon row it is a <see cref="CommandBarFlyout"/>; without one ([S-1741]) a
    /// <see cref="MenuFlyout"/>, because a command bar flyout with no row still draws an empty bar
    /// above its list. The two lists look the same (both are the Windows 11 menu), and both are built
    /// here from the same split, so every menu still has one shape.
    /// </para>
    /// </summary>
    public static FlyoutBase? Build(IEnumerable<ItemMenuEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var list = entries.ToList();
        var split = Split(list);

        if (split.Row.Count == 0 && split.List.Count == 0)
        {
            return null;
        }

        if (split.Row.Count == 0)
        {
            // [S-1500] Said rather than left to the default: a widget's menu is always a popup of its
            // own, which the framework keeps in the display's work area.
            var plain = StillParts.Flyout(new MenuFlyout { ShouldConstrainToRootBounds = false });
            FillList(plain.Items, list, split);
            return plain;
        }

        var menu = new BarMenu { AlwaysExpanded = true, ShouldConstrainToRootBounds = false, AreOpenCloseAnimationsEnabled = false };
        Fill(menu, list, split);
        return menu;
    }

    /// <summary>
    /// Replace what <paramref name="menu"/> holds with <paramref name="entries"/> — for a menu that
    /// lives on a control (a <c>ContextFlyout</c>) and is refilled each time it opens. Meant for a
    /// menu that always has an icon row (a text box's Cut / Copy / Paste).
    /// </summary>
    public static void Fill(CommandBarFlyout menu, IEnumerable<ItemMenuEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(entries);

        var list = entries.ToList();
        Fill(menu, list, Split(list));
    }

    private static MenuSplit Split(IReadOnlyList<ItemMenuEntry> list) => ContextMenuLayout.Split([.. list.Select(e => e.Line)], Explorer().CommandsInList);

    /// <param name="taken">What something else in the bar takes of its room.</param>
    private static void Fill(CommandBarFlyout menu, List<ItemMenuEntry> list, MenuSplit split, double taken = 0)
    {
        menu.PrimaryCommands.Clear();
        menu.SecondaryCommands.Clear();

        var named = !ContextMenuLayout.HasFormats([.. list.Select(e => e.Line)]);
        IReadOnlyList<double> widths = named ? MenuRowWidths.Of([.. split.Row.Select(index => WordWidth(QuickName(list[index])))], MenuRowWidths.RoomAt(TextScale) - taken) : [];
        for (var i = 0; i < split.Row.Count; i++)
        {
            menu.PrimaryCommands.Add(CreateQuick(menu, list[split.Row[i]], named ? widths[i] : null));
        }

        foreach (var index in split.List)
        {
            menu.SecondaryCommands.Add(index == MenuSplit.SeparatorIndex ? new AppBarSeparator() : CreateItem(menu, list[index]));
        }
    }

    /// <summary>
    /// [S-3718] Add <paramref name="entries"/> to a menu the caller built (a properties-menu
    /// submenu that starts with choices of its own), as the lines of a menu with no icon row.
    /// </summary>
    public static void AddTo(MenuFlyout menu, IEnumerable<ItemMenuEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(entries);

        var list = entries.ToList();
        FillList(menu.Items, list, ContextMenuLayout.Split([.. list.Select(e => e.IsSeparator ? MenuLine.Separator : MenuLine.Entry())]));
    }

    /// <summary>[S-1741] The list alone, as a <see cref="MenuFlyout"/>: plain lines, toggles and submenus.</summary>
    private static void FillList(IList<MenuFlyoutItemBase> items, List<ItemMenuEntry> list, MenuSplit split)
    {
        foreach (var index in split.List)
        {
            if (index == MenuSplit.SeparatorIndex)
            {
                items.Add(new MenuFlyoutSeparator());
                continue;
            }

            var entry = list[index];
            if (entry.Children is { } children)
            {
                var sub = new MenuFlyoutSubItem { Text = entry.Text, IsEnabled = !entry.Disabled };
                sub.Icon = IconFor(entry, icon => sub.Icon = icon);

                var inner = children.ToList();

                FillList(sub.Items, inner, ContextMenuLayout.Split([.. inner.Select(e => e.IsSeparator ? MenuLine.Separator : MenuLine.Entry())]));
                items.Add(sub);
                continue;
            }

            // [S-12952] One leading column: a toggle or one of a set is a plain line whose mark is its icon, never a
            // ToggleMenuFlyoutItem or RadioMenuFlyoutItem (each adds a check column beside the icons).
            var item = new MenuFlyoutItem
            {
                Text = entry.Text,
                IsEnabled = !entry.Disabled,
            };
            item.Icon = Marked(entry) ? MarkIcon(entry) : IconFor(entry, icon => item.Icon = icon);

            if (End(entry) is { } end)
            {
                item.KeyboardAcceleratorTextOverride = end;
            }

            if (Red(entry))
            {
                var critical = ThemeBrush.Of("SystemFillColorCriticalBrush", Colors.IndianRed);
                item.Foreground = critical;
                if (item.Icon is not null)
                {
                    item.Icon.Foreground = critical;
                }
            }

            var action = entry.Action;
            item.Click += (_, _) => Run(action);
            items.Add(item);
        }
    }

    /// <summary>
    /// Show the menu at the pointer for a right-tap on <paramref name="target"/>. An empty list
    /// leaves the event unhandled, so the card's own menu opens instead.
    /// </summary>
    public static void Show(UIElement target, RightTappedRoutedEventArgs args, IEnumerable<ItemMenuEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(args);

        if (ShowAt(target, args.GetPosition(target), entries))
        {
            args.Handled = true;
        }
    }

    /// <summary>
    /// Open the menu at a point of <paramref name="target"/> (or against its edge when null, for a
    /// menu opened from the keyboard). False, and nothing shown, when there is nothing in it.
    /// <paramref name="closed"/> runs once when the menu closes, for an anchor that must stay while it is open; where Windows never opens it ([S-25165]) too.
    /// <paramref name="shown"/> gets a menu that is a plain list once it stands ([S-25125]).
    /// </summary>
    public static bool ShowAt(DependencyObject target, Point? at, IEnumerable<ItemMenuEntry> entries, Action? closed = null, Action<ShownMenu>? shown = null)
    {
        ArgumentNullException.ThrowIfNull(target);
#if DEBUG
        if (Reader is { } reader)
        {
            var read = InWidget(target, entries);
            if (read.Count > 0)
            {
                reader(read);
            }

            return read.Count > 0;
        }
#endif

        if (Build(InWidget(target, entries)) is not { } menu)
        {
            return false;
        }

        if (closed is not null)
        {
            menu.Closed += (_, _) => Run(closed);
        }

        if (shown is not null && menu is MenuFlyout list)
        {
            list.Opened += (_, _) => Run(() =>
            {
                DependencyObject? at = list.Items.FirstOrDefault();
                while (at is not null and not MenuFlyoutPresenter)
                {
                    at = VisualTreeHelper.GetParent(at);
                }

                if (at is MenuFlyoutPresenter ground)
                {
                    shown(new ShownMenu(ground, list.Hide));
                }
            });
        }

        // Standard, not transient: the menu takes the keyboard, so arrows, Enter and Escape work in
        // it whether it was opened by the mouse or by the Menu key.
        // [S-1748] Down and to the right of the pointer, as Explorer's menu opens. A CommandBarFlyout
        // left on Auto treats the point like a text selection and opens above it, centred, which
        // put the menu away from the pointer. Near a screen edge the flyout still flips to fit.
        var options = new FlyoutShowOptions
        {
            ShowMode = FlyoutShowMode.Standard,
            Placement = FlyoutPlacementMode.BottomEdgeAlignedLeft,
        };
        if (at is { } point)
        {
            options.Position = point;
        }

        Opened?.Invoke();
        FlyoutShow.At(menu, target, options, gaveUp: () => Run(closed));
        return true;
    }

    /// <summary>Open the menu against <paramref name="anchor"/>, as the Menu key or Shift+F10 does.</summary>
    public static bool Open(FrameworkElement anchor, IEnumerable<ItemMenuEntry> entries, Action? closed = null) => ShowAt(anchor, null, entries, closed);

    /// <summary>
    /// [S-24561] The menu against <paramref name="anchor"/> with a search box in its bar, which has the keys as it opens: the lines
    /// follow the words as typed (<paramref name="kept"/>, one answer an entry), Down goes to them, Enter runs the first
    /// (<paramref name="first"/>, its index or -1). <paramref name="keys"/> asks the surface for the keys while the menu is open; <paramref name="typed"/> gives the words it opens with (a render's, or what was typed on the desktop up to then).
    /// [S-24959] <paramref name="at"/>: a point of the anchor it opens at; <paramref name="prompt"/>: what the empty box says.
    /// </summary>
    public static bool OpenSearched(FrameworkElement anchor, IReadOnlyList<ItemMenuEntry> entries, Func<string, IReadOnlyList<bool>> kept, Func<string, int> first, Action<bool> keys, Func<string>? typed = null, Windows.Foundation.Point? at = null, string? prompt = null)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(kept);
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(keys);
#if DEBUG
        if (Reader is not null)
        {
            return ShowAt(anchor, null, entries);
        }
#endif

        var menu = new BarMenu { AlwaysExpanded = true, ShouldConstrainToRootBounds = false, AreOpenCloseAnimationsEnabled = false };
        List<ItemMenuEntry> list = [.. InWidget(anchor, entries)];
        // Its search box stands in the bar, so the bar stays.
        var split = ContextMenuLayout.Split([.. list.Select(e => e.Line)]);
        Fill(menu, list, split, SearchWidth + FamilySpace.S3 + FamilySpace.S2);

        // What each line of the menu is: its entry, or the divider standing over the entry after it.
        var lines = new List<(UIElement Element, int Entry)>();
        for (var i = 0; i < split.List.Count; i++)
        {
            var index = split.List[i];
            lines.Add(((UIElement)menu.SecondaryCommands[i], index != MenuSplit.SeparatorIndex ? index : list.FindLastIndex(split.List[i + 1], static e => e.IsSeparator)));
        }

        var words = Family.Text(FamilyType.Body);
        words.VerticalAlignment = VerticalAlignment.Center;
        var box = new InlineBox(words, string.Empty) { IsSpellCheckEnabled = false, PlaceholderText = prompt ?? Str.Kit_HeadSearch.Text() };
        AutomationProperties.SetName(box, prompt ?? Str.Kit_HeadSearch.Text());
        var icon = Family.Glyph(Glyphs.Search);
        icon.VerticalAlignment = VerticalAlignment.Center;
        var room = new Grid
        {
            Width = SearchWidth,
            Height = FamilyShape.LineButton,
            Margin = new Thickness(FamilySpace.S3, 0, FamilySpace.S2, 0),
            VerticalAlignment = VerticalAlignment.Center,
            ColumnSpacing = FamilySpace.S2,
            ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition() },
            Children = { icon, words },
        };
        Grid.SetColumn(words, 1);
        box.StandIn();
        menu.PrimaryCommands.Insert(0, new AppBarElementContainer { Content = room, VerticalContentAlignment = VerticalAlignment.Center, IsTabStop = false });

        // TextChanging: the lines follow in the very frame the letter is drawn in.
        void Follow()
        {
            var stand = kept(box.Text);
            foreach (var (element, entry) in lines)
            {
                element.Visibility = entry < 0 || entry >= stand.Count || stand[entry] ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        box.TextChanging += (_, _) => Follow();
        Follow();
        box.KeyDown += (_, args) =>
        {
            switch (args.Key)
            {
                case Windows.System.VirtualKey.Enter:
                    args.Handled = true;
                    if (first(box.Text) is >= 0 and var index)
                    {
                        menu.Hide();
                        Run(list[index].Action);
                    }

                    break;
                case Windows.System.VirtualKey.Down:
                    args.Handled = true;
                    _ = lines.Select(l => l.Element).OfType<AppBarButton>().FirstOrDefault(b => b.Visibility == Visibility.Visible && b.IsEnabled)?.Focus(FocusState.Keyboard);
                    break;
            }
        };
        menu.Opened += (_, _) => Run(() =>
        {
            box.Text = typed?.Invoke() ?? string.Empty;
            keys(true);
            box.TakeKeys();
        });
        menu.Closed += (_, _) => Run(() => keys(false));
        FlyoutShow.At(menu, anchor, new FlyoutShowOptions { ShowMode = FlyoutShowMode.Standard, Placement = FlyoutPlacementMode.BottomEdgeAlignedLeft, Position = at }, gaveUp: () => Run(() => keys(false)));
        return true;
    }

    /// <summary>[S-24561] The search box's room in a menu's bar, its glyph with it: a list's name and a half.</summary>
    private const double SearchWidth = 200;

    /// <summary>
    /// Give <paramref name="target"/> a menu whose entries are read fresh on every right-tap (so a
    /// "Mark as done" can follow the item's state). Dispose the result to unsubscribe — on
    /// <c>Detach</c>, or when the row is recycled.
    /// </summary>
    public static IDisposable Attach(UIElement target, Func<IEnumerable<ItemMenuEntry>> entries)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(entries);

        void OnRightTapped(object sender, RightTappedRoutedEventArgs args)
        {
            try
            {
                Show(target, args, entries());
            }
            catch (Exception ex)
            {
                Log.Error(Scope, "could not open an item menu", ex);
            }
        }

        target.RightTapped += OnRightTapped;
        return new Subscription(() => target.RightTapped -= OnRightTapped);
    }

    /// <summary>[S-25162] Windows' text size (Settings, Accessibility), which a bar's words grow with.</summary>
    private static double TextScale
    {
        get
        {
#if DEBUG
            if (TextScaleForCheck is { } asked)
            {
                return asked;
            }
#endif
            try
            {
                return (_ui ??= new Windows.UI.ViewManagement.UISettings()).TextScaleFactor;
            }
            catch (Exception ex)
            {
                Log.Warn(Scope, "Windows' text size could not be read", ex);
                return 1;
            }
        }
    }

    private static Windows.UI.ViewManagement.UISettings? _ui;

#if DEBUG
    /// <summary>Debug checks only (<c>--check menu-row</c>): the bar's words drawn as at this text size of Windows.</summary>
    internal static double? TextScaleForCheck { get; set; }
#endif

    /// <summary>[S-25162] How wide a bar's word is, in the face and size its button writes it in.</summary>
    private static double WordWidth(string word)
    {
        var text = new TextBlock { Text = word, TextWrapping = TextWrapping.NoWrap };
        Fluent.ApplyStyle(text, "CaptionTextBlockStyle");
        ScaleForCheck(text);
        text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return text.DesiredSize.Width;
    }

    [System.Diagnostics.Conditional("DEBUG")]
    private static void ScaleForCheck(TextBlock text)
    {
#if DEBUG
        if (TextScaleForCheck is { } scale)
        {
            text.IsTextScaleFactorEnabled = false;
            text.FontSize *= scale;
        }
#endif
    }

    /// <summary>
    /// [S-1740] An icon-row command: its icon over its name, as Explorer's; the whole label is the tooltip (with the shortcut,
    /// when there is one) and the name a screen reader reads. With no <paramref name="width"/>, in a text's bar, it is the icon alone.
    /// </summary>
    private static RowButton CreateQuick(CommandBarFlyout menu, ItemMenuEntry entry, double? width)
    {
        var button = new RowButton(width)
        {
            Label = QuickName(entry),
            LabelPosition = width is not null ? CommandBarLabelPosition.Default : CommandBarLabelPosition.Collapsed,
            Icon = IconFor(entry with { Glyph = QuickGlyph(entry.Quick) ?? entry.Glyph }),
            IsEnabled = !entry.Disabled,
        };

        // [S-24265] The flyout gives its buttons a style of its own, in place of the watched one.
        StillParts.Watch(button);

        ToolTipService.SetToolTip(button, Tip(entry));
        AutomationProperties.SetName(button, entry.Text);

        if (entry.Shortcut is { } chord)
        {
            AutomationProperties.SetAcceleratorKey(button, KeyChordText.Format(chord));
        }

        // [S-14772] A text format in force (the selection is bold): lit as Windows lights a checked command of its row,
        // still a plain button ([S-12952]); its state is said to a screen reader too.
        if (entry.Checked is true)
        {
            button.Background = ThemeBrush.Of("AppBarToggleButtonBackgroundChecked", Colors.SteelBlue);
            button.Foreground = ThemeBrush.Of("AppBarToggleButtonForegroundChecked", Colors.White);
            AutomationProperties.SetItemStatus(button, Str.Toggle_On.Text());
        }

        Wire(menu, button, entry.Action);
        return button;
    }

    /// <summary>
    /// [S-1740] The word under a bar's icon: the command's own for the ones a caller words at length ("Widget settings", "Refresh · updated 5 min
    /// ago", "Rename fence"), the caller's for the rest, which say what is copied or taken away ("Copy subject", "Dismiss"), or the one word it gives for it.
    /// </summary>
    private static string QuickName(ItemMenuEntry entry) => entry.Word ?? entry.Quick switch
    {
        QuickCommand.Rename => Str.Common_Rename.Text(),
        QuickCommand.Refresh => Str.Common_Refresh.Text(),
        QuickCommand.Settings => Str.Common_Settings.Text(),
        _ => entry.Text,
    };

    /// <summary>What an icon alone says of itself: its label, with its key.</summary>
    internal static string Tip(ItemMenuEntry entry) => entry.Shortcut is { } chord
        ? Str.Shell_Menu_LabelWithShortcut.Format(("label", entry.Text), ("shortcut", KeyChordText.Format(chord)))
        : entry.Text;

    /// <summary>A bar command's icon as a plain glyph, never Explorer's picture of it: what stands on a colour takes its colour.</summary>
    internal static FontIcon GlyphFor(ItemMenuEntry entry)
    {
        var glyph = QuickGlyph(entry.Quick) ?? entry.Glyph ?? string.Empty;
        return Lettered(glyph) ? Letters(glyph) : new FontIcon { Glyph = glyph, FontSize = FamilyShape.Icon };
    }

    /// <summary>A command in the labelled list: a plain one, a toggle, or a submenu.</summary>
    private static ICommandBarElement CreateItem(CommandBarFlyout menu, ItemMenuEntry entry)
    {
        // [S-12952] One leading column: a toggle is a plain button whose mark is its icon, never an
        // AppBarToggleButton (the overflow then adds a check column beside the icons).
        var button = new AppBarButton { Label = entry.Text, IsEnabled = !entry.Disabled };
        StillParts.Watch(button);
        if (Marked(entry))
        {
            if (MarkIcon(entry) is { } mark)
            {
                button.Icon = mark;
            }
        }
        else if (IconFor(entry, shown => button.Icon = shown) is { } icon)
        {
            button.Icon = icon;
        }

        if (End(entry) is { } end)
        {
            button.KeyboardAcceleratorTextOverride = end;
        }

        if (Red(entry))
        {
            button.Foreground = ThemeBrush.Of("SystemFillColorCriticalBrush", Colors.IndianRed);
        }

        if (entry.Children is { } children)
        {
            // [S-1456] One level down, opened beside the line like a Windows submenu.
            // [S-23690] The bar is the menu's, once: a submenu is a list.
            if (Build(children.Select(e => e with { Quick = null })) is { } sub)
            {
                sub.Placement = FlyoutPlacementMode.RightEdgeAlignedTop;
                button.Flyout = sub;
            }
            else
            {
                button.IsEnabled = false;
            }

            return button;
        }

        Wire(menu, button, entry.Action);
        return button;
    }

    /// <summary>[S-24806] Whether a line is written in red: one that takes something away, but not the bar's Delete where it stands in the list, as in Explorer's.</summary>
    private static bool Red(ItemMenuEntry entry) => entry.Danger && entry.Quick is null;

    /// <summary>
    /// What a line says at its end: its key, else its few words (<see cref="ItemMenuEntry.Detail"/>). Text only: the accelerators are handled
    /// where the menu's owner listens for keys, so registering real KeyboardAccelerators here would double-fire them.
    /// </summary>
    private static string? End(ItemMenuEntry entry) => entry.Shortcut is { } chord ? KeyChordText.Format(chord) : entry.Detail;

    /// <summary>Whether a line's slot is its mark's: a toggle's, but for a bar command that stands in the list, which shows its icon while off ([S-25160]).</summary>
    private static bool Marked(ItemMenuEntry entry) => entry.Checked is { } on && (on || entry.Quick is null);

    /// <summary>
    /// [S-12952] A toggle line's icon: its mark in the one leading slot (<see cref="MenuMarks.Slot"/>: the check while on,
    /// the dot for one of a set), nothing while off.
    /// </summary>
    private static FontIcon? MarkIcon(ItemMenuEntry entry)
        => MenuMarks.Slot(entry.Checked, entry.Group is not null, entry.Glyph) is { } mark ? new FontIcon { Glyph = mark } : null;

    private static void Wire(CommandBarFlyout menu, ButtonBase button, Action? action)
    {
        button.Click += (_, _) =>
        {
            // Closed first: a command that opens something of its own (the picker, a rename box, a
            // confirmation) must not have the menu still standing over it.
            menu.Hide();
            Run(action);
        };
    }

    /// <summary>Run a command from inside a XAML event: a throw is logged, never left to escape.</summary>
    private static void Run(Action? action)
    {
        try
        {
            action?.Invoke();
        }
        catch (Exception ex)
        {
            // The label is not logged: it can carry user content (a file or task name).
            Log.Error(Scope, "a menu command failed", ex);
        }
    }

    /// <summary>
    /// [S-2302] A settings page's widget line's icon, drawn as its item menu draws one: its glyph (or Explorer's picture of
    /// it), greyed where <paramref name="disabled"/>, or the shell icon of <paramref name="iconFile"/>.
    /// </summary>
    internal static IconElement? IconFor(string? glyph, bool disabled, string? iconFile)
        => IconFor(new ItemMenuEntry(glyph, string.Empty, null, Disabled: disabled, IconFile: iconFile));

    /// <summary>
    /// A line's icon: the shell icon of its <see cref="ItemMenuEntry.IconFile"/>; else, for a line that
    /// can be clicked, File Explorer's two-tone picture of its glyph ([S-1754]); else the glyph
    /// itself (greyed by the menu when disabled); else none.
    /// <para>
    /// [S-5559] A file's icon never delays the menu: one the host already holds is the icon at once; one
    /// still being read shows the line's glyph (or an empty slot) until it arrives and is then put in its
    /// place through <paramref name="replace"/>; one the shell has none for keeps the glyph.
    /// </para>
    /// </summary>
    internal static IconElement? IconFor(ItemMenuEntry entry, Action<IconElement>? replace = null)
    {
        // [S-24806] A bar command that stands in the list may come without a glyph: the bar has one for it.
        var glyph = (entry.Glyph ?? QuickGlyph(entry.Quick)) is not { } sign ? null
            : Lettered(sign) ? Letters(sign)
            : entry.Disabled ? UiLanguage.Mirrored(new FontIcon { Glyph = sign }) : MenuArtIcons.IconOrGlyph(sign);
        if (entry.IconFile is not { } file)
        {
            return glyph;
        }

        Task<ImageSource?> load;
        try
        {
            var icons = Volatile.Read(ref _fileIcons) ?? throw new InvalidOperationException("no file icons installed: the host installs them before any menu is shown");
            load = icons(file, IconPixels);
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "a menu line's icon could not be asked for", ex);
            return glyph;
        }

        if (load.IsCompletedSuccessfully)
        {
            return load.Result is { } held ? FileIcon(TintedIcons.Of(held, entry.IconTint)) : glyph;
        }

        if (glyph is null || replace is null)
        {
            var image = FileIcon(null);
            _ = LoadIconAsync(load, source => image.Source = TintedIcons.Of(source, entry.IconTint));
            return image;
        }

        _ = LoadIconAsync(load, source => replace(FileIcon(TintedIcons.Of(source, entry.IconTint))));
        return glyph;
    }

    /// <summary>
    /// The pixels a file's icon is asked at: the 16-DIP slot at 150 %, the scale most displays run, so one
    /// bitmap serves a line wherever its menu opens (its popup, and so its display, is not known while it is built).
    /// </summary>
    private const int IconPixels = 24;

    private static ImageIcon FileIcon(ImageSource? source) => new() { Width = FamilyShape.Icon, Height = FamilyShape.Icon, Source = source };

    /// <summary>The file's icon handed to <paramref name="show"/> when it arrives; a file with none keeps what the line shows.</summary>
    private static async Task LoadIconAsync(Task<ImageSource?> load, Action<ImageSource> show)
    {
        try
        {
            if (await load.ConfigureAwait(true) is { } source)
            {
                show(source);
            }
        }
        catch (Exception ex)
        {
            // Fire-and-forget from a menu being built: nothing may escape.
            Log.Warn(Scope, "a menu line's icon could not be loaded", ex);
        }
    }

    /// <summary>
    /// [S-1365] [S-14772] A glyph that is letters, not the icon font's (its private-use area): the note's "H" and "1.", which
    /// Segoe Fluent Icons has no picture for. Drawn in the text's face, semibold, as the letters they are.
    /// </summary>
    private static bool Lettered(string glyph) => glyph.Length > 0 && !glyph.Any(c => c is >= '\uE000' and <= '\uF8FF');

    private static FontIcon Letters(string letters)
    {
        var icon = new FontIcon { Glyph = letters, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
        if (Application.Current?.Resources.TryGetValue("ContentControlThemeFontFamily", out var face) == true && face is FontFamily family)
        {
            icon.FontFamily = family;
        }

        return icon;
    }

    /// <summary>[S-23690] The one icon of a bar command, whatever its caller calls it ("Dismiss", "Remove from history"); null for one that brings its own (a heading's letter).</summary>
    internal static string? QuickGlyph(QuickCommand? quick) => quick switch
    {
        QuickCommand.Cut => Glyphs.Cut,
        QuickCommand.Copy => Glyphs.Copy,
        QuickCommand.Paste => Glyphs.Paste,
        QuickCommand.Bold => Glyphs.Bold,
        QuickCommand.Italic => Glyphs.Italic,
        QuickCommand.Strikethrough => Glyphs.Strikethrough,
        QuickCommand.Code => Glyphs.Code,
        QuickCommand.BulletList => Glyphs.BulletList,
        QuickCommand.Checklist => Glyphs.Checklist,
        QuickCommand.Quote => Glyphs.Quote,
        QuickCommand.Rename => Glyphs.Rename,
        QuickCommand.Share => Glyphs.Share,
        QuickCommand.Duplicate => Glyphs.Duplicate,
        QuickCommand.Refresh => Glyphs.Refresh,
        QuickCommand.Settings => Glyphs.Settings,
        QuickCommand.Delete => Glyphs.Delete,
        _ => null,
    };

    /// <summary>
    /// [S-24598] A menu with a bar, there whole from its first picture. Its bar and its list are two windows: Windows' own slides the list out from
    /// under the bar for a quarter of a second, the line between the two last, and moves the bar alone in as the menu opens. Neither is shown.
    /// </summary>
    private sealed partial class BarMenu : CommandBarFlyout
    {
        /// <summary>What Windows' bar has beside its buttons: their margin, the strip its "…" stands in, its outline.</summary>
        private const double BarEdges = 12;

        /// <summary>
        /// [S-25166] Closed, it lets its lines go: each holds the menu it closes, and Windows holds the lines for the menu, so the two kept each
        /// other and the two windows they stood in for as long as Themia ran.
        /// </summary>
        public BarMenu() => Closed += static (sender, _) =>
        {
            if (sender is BarMenu closed)
            {
                closed.PrimaryCommands.Clear();
                closed.SecondaryCommands.Clear();
            }
        };

        protected override Control CreatePresenter()
        {
            var presenter = base.CreatePresenter();
            if (Under(presenter) is { } bar)
            {
                // [S-24779] Its words are coloured as its template is made, before it stands under what it was opened on: told
                // Themia's theme first, or they are Windows' app mode's (black on the dark theme's ground).
                presenter.RequestedTheme = bar.RequestedTheme = ThemeBrush.Theme;

                // [S-25162] A bar that is narrower than its buttons moves the last ones into the list: it has their room and its edges'. [S-25164] The list may be wider.
                bar.MaxWidth = Math.Max(MenuRowWidths.RoomAt(TextScale) + BarEdges, MenuRowWidths.ListAt(TextScale));
                // Its template is made now, not as it comes on screen: by then the slide has begun.
                bar.Style ??= Application.Current.Resources[typeof(CommandBarFlyoutCommandBar)] as Style;

                // [S-25164] Windows' list ends at 440, which cut the longest lines.
                bar.CommandBarOverflowPresenterStyle = new Style(typeof(CommandBarOverflowPresenter))
                {
                    BasedOn = bar.CommandBarOverflowPresenterStyle,
                    Setters = { new Setter(FrameworkElement.MaxWidthProperty, bar.MaxWidth) },
                };
                _ = bar.ApplyTemplate(); // ignore: false where it is made already
                if (VisualTreeHelper.GetChildrenCount(bar) > 0 && VisualTreeHelper.GetChild(bar, 0) is FrameworkElement root)
                {
                    foreach (var group in VisualStateManager.GetVisualStateGroups(root))
                    {
                        group.Transitions.Clear();
                    }

                    return presenter;
                }
            }

            Log.Warn(Scope, "Windows' menu bar has another template than known: its list slides out");
            return presenter;
        }

        private static CommandBarFlyoutCommandBar? Under(DependencyObject? at) => at switch
        {
            CommandBarFlyoutCommandBar bar => bar,
            ContentControl { Content: DependencyObject content } => Under(content),
            _ => null,
        };
    }

    /// <summary>
    /// [S-25162] A bar's button whose word stands on one line, an ellipsis where it is cut. Windows' own is 60 wide whatever its word and breaks it
    /// onto a second and a third line, in the middle of a word where it must ("Ausschnei-den").
    /// </summary>
    private sealed partial class RowButton : AppBarButton
    {
        private readonly double? _width;

        public RowButton(double? width)
        {
            _width = width;

            // A bar styles Windows' own type alone: the same style, by its name.
            Fluent.ApplyStyle(this, "CommandBarFlyoutAppBarButtonStyle");
        }

        protected override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            if (_width is not { } width)
            {
                return;
            }

            if (GetTemplateChild("IconAndLabelPanel") is Grid panel && GetTemplateChild("TextLabel") is TextBlock word)
            {
                // Its state sets Width, which a least width goes before.
                panel.MinWidth = width;
                word.TextWrapping = TextWrapping.NoWrap;
                word.TextTrimming = TextTrimming.CharacterEllipsis;
                ScaleForCheck(word);
            }
            else
            {
                Log.Warn(Scope, "Windows' menu button has another template than known: a long word may take two lines");
            }
        }
    }

    private sealed class Subscription(Action dispose) : IDisposable
    {
        private Action? _dispose = dispose;

        public void Dispose()
        {
            _dispose?.Invoke();
            _dispose = null;
        }
    }
}

/// <summary>A menu as it stands open ([S-25125]): what it is drawn on, with everything in it, and how to close it.</summary>
public sealed record ShownMenu(FrameworkElement Ground, Action Hide);
