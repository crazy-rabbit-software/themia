#if DEBUG
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Windows.System;
using G = Themia.Sdk.Kit.ShellMetrics.WidgetGallery;

namespace Themia.App.Shell;

/// <summary>
/// [S-17240]..[S-17248] The owner's widget review, in Debug builds alone (owner, 2026-12-06: "implement this into the application
/// when i am developing, it does not have to edit anything of the app itself, just writes the notes somewhere for you to read";
/// then: "for review i just want a full blown table with all the widgets and their review status. the table should be grouped by
/// review status. the table should also show the different styles of a widget as subitems and i should be able to do actions
/// there as well. when clicking one i should also see the preview of it"): Review in the gallery's head turns the well into the
/// review: a table of every widget grouped by its verdict, its styles as rows under it, each row's verdict (and a widget's
/// priority) set in the row; the row clicked shows its preview (the widget's sample card, in that style) and its notes in full
/// (<see cref="BuildReviewPanel"/>), each change written at once into the repo the build was made from (<see cref="WidgetReviews"/>).
/// Nothing of the app changes.
/// </summary>
internal sealed partial class WidgetGalleryView
{
    /// <summary>[S-17245] Where a render's review is written instead of the repo (its own folder).</summary>
    internal static string? ReviewFolderForRender { get; set; }

    /// <summary>The notes panel's least width, DIPs: the five verdicts on one line.</summary>
    private const double ReviewWidth = 460;

    /// <summary>The notes and preview column's share of the well, and its most, DIPs.</summary>
    private const double ReviewSideShare = 0.36;
    private const double ReviewSideMost = 640;

    /// <summary>The preview's share of that column's height, and its most, DIPs.</summary>
    private const double ReviewPreviewShare = 0.42;
    private const double ReviewPreviewMost = 420;

    /// <summary>Below this width the table leaves out its Kind and Tab columns, DIPs.</summary>
    private const double ReviewTableWide = 880;

    /// <summary>The table's fixed columns, DIPs: the chevron, a verdict, a priority, handled.</summary>
    private const double ReviewChevron = 32;
    private const double ReviewVerdictColumn = 132;
    private const double ReviewPriorityColumn = 96;
    private const double ReviewHandledColumn = 84;

    /// <summary>The selected row's accent mark, DIPs.</summary>
    private const double ReviewMarkWidth = 3;
    private const double ReviewMarkHeight = 16;
    private const double ReviewMarkRound = 1.5;

    private bool _reviewOn;
    private readonly ToggleButton _reviewToggle = new() { Content = "Review", VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _reviewCount = Fluent.Text(FamilyType.Caption, "TextFillColorSecondaryBrush");

    /// <summary>[S-17246] The table: its head and its rows, which scroll.</summary>
    private readonly Border _reviewTableBox = new() { Visibility = Visibility.Collapsed };
    private readonly Grid _reviewTableHead = new();
    private readonly StackPanel _reviewRows = new();
    private readonly ScrollViewer _reviewScroll = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

    /// <summary>[S-17248] The preview: the row's widget on the well's wallpaper.</summary>
    private readonly Border _reviewPreviewBox = new() { Visibility = Visibility.Collapsed };
    private readonly Canvas _reviewPreview = new();
    private WidgetCard? _reviewCard;
    private DipRect _reviewPreviewRoom;

    /// <summary>[S-17240] The notes of the widget picked, in full.</summary>
    private readonly Border _reviewPanel = new() { Visibility = Visibility.Collapsed };
    private readonly StackPanel _reviewBody = new() { Spacing = Fluent.Space3 };
    private readonly ScrollViewer _reviewPanelScroll = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private TextBlock _reviewStatus = Fluent.Text(FamilyType.Caption, "TextFillColorSecondaryBrush");

    /// <summary>The notes of the kind picked, as the panel holds them (written on every change, a text box's when it is left).</summary>
    private WidgetReview? _review;
    private string _reviewName = string.Empty;
    private WidgetConfig? _reviewConfig;

    /// <summary>[S-17247] The style row picked (its wire name); null: the widget's own row.</summary>
    private string? _reviewStyle;

    /// <summary>The review file as last read or written, for the table and the count.</summary>
    private WidgetReviewBook _reviewBook = new();

    /// <summary>[S-17246] The table as laid: its groups, each kind's group, the rows in their order (for the keys), each row's view.</summary>
    private IReadOnlyList<ReviewGroup> _reviewGroups = [];
    private readonly Dictionary<string, ReviewVerdict> _reviewGroupOf = new(StringComparer.Ordinal);
    private readonly List<(string Kind, string? Style)> _reviewOrder = [];
    private readonly Dictionary<(string Kind, string? Style), (Border Row, UIElement Mark)> _reviewRowViews = [];
    private readonly Dictionary<string, List<Action<WidgetReview>>> _reviewRefresh = new(StringComparer.Ordinal);

    /// <summary>[S-17247] Widgets whose styles are folded away, and groups folded away.</summary>
    private readonly HashSet<string> _reviewFolded = new(StringComparer.Ordinal);
    private readonly HashSet<ReviewVerdict> _reviewGroupsFolded = [];
    private bool _reviewWide = true;

    internal bool ReviewingForCheck => _reviewOn;

    private void BuildReview()
    {
        _reviewCount.VerticalAlignment = VerticalAlignment.Center;
        _editHead.Children.Insert(0, _reviewToggle);
        _editHead.Children.Insert(0, _reviewCount);
        _reviewToggle.Click += (_, _) => ToggleReviewing();
        ToolTipService.SetToolTip(_reviewToggle, "Review the widgets: a table of all of them, notes for Claude (review/widgets.json)");

        foreach (var box in new[] { _reviewTableBox, _reviewPanel })
        {
            box.Background = ShellBrush.Of(ShellRole.Flyout);
            box.BorderBrush = ShellBrush.Of(ShellRole.FlyoutStroke);
            box.BorderThickness = new Thickness(FamilyShape.Hairline);
            box.CornerRadius = new CornerRadius(FamilyShape.Radius);
        }

        // The table: its head over its rows.
        var table = new Grid();
        table.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        table.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _reviewTableHead.Padding = new Thickness(Fluent.Space2, Fluent.Space2, Fluent.Space2, Fluent.Space2);
        _reviewTableHead.BorderBrush = ShellBrush.Of(ShellRole.FlyoutStroke);
        _reviewTableHead.BorderThickness = new Thickness(0, 0, 0, FamilyShape.Hairline);
        table.Children.Add(_reviewTableHead);
        _reviewRows.Padding = new Thickness(Fluent.Space1, Fluent.Space1, Fluent.Space1, Fluent.Space3);
        _reviewScroll.Content = _reviewRows;
        Grid.SetRow(_reviewScroll, 1);
        table.Children.Add(_reviewScroll);
        _reviewTableBox.Child = table;

        // The preview: its rim alone, the wallpaper through it.
        _reviewPreviewBox.BorderBrush = ShellBrush.Of(ShellRole.CardStroke);
        _reviewPreviewBox.BorderThickness = new Thickness(FamilyShape.Hairline);
        _reviewPreviewBox.CornerRadius = new CornerRadius(FamilyShape.Radius);
        _reviewPreviewBox.Child = _reviewPreview;

        _reviewBody.Padding = new Thickness(Fluent.Space4);
        _reviewPanelScroll.Content = _reviewBody;
        _reviewPanel.Child = _reviewPanelScroll;

        var at = _stage.Children.IndexOf(_editLayer) + 1;
        _stage.Children.Insert(at, _reviewTableBox);
        _stage.Children.Insert(at + 1, _reviewPreviewBox);
        _stage.Children.Insert(at + 2, _reviewPanel);
    }

    /// <summary>
    /// [S-17240] Review on or off: on, the file is read, the well holds the table (the cards step aside) and its first row is
    /// picked; off, the notes shown are written and the tab's cards are back.
    /// </summary>
    internal void ToggleReviewing()
    {
        if (_reviewOn)
        {
            EndReviewing();
            return;
        }

        if (Editing)
        {
            ToggleEditing();
        }

        if (_unplaced is not null)
        {
            Show(_at);
        }

        _reviewOn = true;
        _reviewToggle.IsChecked = true;
        _reviewBook = WidgetReviews.Load(ReviewFolder()) ?? new WidgetReviewBook();
        _review = null;
        _reviewStyle = null;
        _selection.Clear();
        _selected.Clear();
        Sync();
        SyncReviewCount();
        ShareHead();
        ShowWell(false);
        ChooseTabs();
        BuildReviewTable();
        PlaceReview();
        if (_reviewOrder.Count > 0)
        {
            ReviewSelect(_reviewOrder[0].Kind, null);
        }
    }

    /// <summary>[S-17240] Review off: the notes shown written, the table and its preview gone, the cards back.</summary>
    private void EndReviewing()
    {
        if (!_reviewOn)
        {
            return;
        }

        PersistReview();
        _reviewOn = false;
        _reviewToggle.IsChecked = false;
        _review = null;
        _reviewConfig = null;
        _reviewStyle = null;
        DropReviewCard();
        _reviewRows.Children.Clear();
        _reviewRowViews.Clear();
        _reviewRefresh.Clear();
        _reviewOrder.Clear();
        SyncReviewCount();
        ShareHead();
        PlaceReview();
        ShowWell(true);
        ChooseTabs();
    }

    /// <summary>[S-17246] No tab chosen while the table (every widget of every tab) is shown; the tab shown chosen again after.</summary>
    private void ChooseTabs()
    {
        for (var i = 0; i < _categories.Count && i < _tabs.Children.Count; i++)
        {
            ((PageTabButton)_tabs.Children[i]).Chosen = !_reviewOn && !Searching && i == _at && _unplaced is null;
        }
    }

    /// <summary>The tab's own parts of the well (cards, their grid, the press room, the scroll bars), shown or stepped aside.</summary>
    private void ShowWell(bool on)
    {
        var shown = on ? Visibility.Visible : Visibility.Collapsed;
        _cardLayer.Visibility = shown;
        _markPlates.Visibility = shown;
        _input.Visibility = shown;
        _grid.Visibility = shown;
        if (on)
        {
            ShowScroll();
        }
        else
        {
            _scrollBar.Visibility = Visibility.Collapsed;
            _scrollBarX.Visibility = Visibility.Collapsed;
        }
    }

    /// <summary>[S-17240] The review's folder in the repo this build was compiled from (the compiler's path of this file).</summary>
    private static string ReviewFolder([CallerFilePath] string here = "")
        => ReviewFolderForRender ?? System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(here) ?? ".", "..", "..", "..", "..", WidgetReviews.Folder));

    /// <summary>[S-17245] A widget's row (or one of its styles' rows) picked, for a render.</summary>
    internal void ReviewForCheck(string kind, string? style = null) => ReviewSelect(kind, style);

    // ---- [S-17246] the table ----------------------------------------------------------------------------------------------

    /// <summary>[S-17246] Every widget the gallery shows, once, with the tab it first stands on.</summary>
    private List<ReviewEntry> ReviewEntries()
    {
        var entries = new List<ReviewEntry>();
        foreach (var category in _categories)
        {
            foreach (var piece in category.Pieces)
            {
                if (piece.Group is null && piece.Kind is { } kind)
                {
                    entries.Add(new ReviewEntry(kind.Value, KindName(kind), category.Title.Text()));
                }
            }
        }

        return entries;
    }

    private static string KindName(WidgetId kind) => ModuleCatalog.TryGet(kind, out var descriptor) ? descriptor.Name : kind.Value;

    /// <summary>[S-17246] The table laid again from the book: its head, every group with its widgets and their styles.</summary>
    private void BuildReviewTable()
    {
        var offset = _reviewScroll.VerticalOffset;
        _reviewGroups = WidgetReviews.Table(_reviewBook, ReviewEntries());
        _reviewRows.Children.Clear();
        _reviewRowViews.Clear();
        _reviewRefresh.Clear();
        _reviewOrder.Clear();
        _reviewGroupOf.Clear();

        _reviewTableHead.Children.Clear();
        _reviewTableHead.ColumnDefinitions.Clear();
        ReviewColumns(_reviewTableHead);
        string[] heads = ["", "Widget", "Kind", "Tab", "Verdict", "Priority", "Notes", "Handled"];
        for (var c = 1; c < heads.Length; c++)
        {
            var words = Fluent.Text(FamilyType.Caption, "TextFillColorSecondaryBrush");
            words.Text = heads[c];
            words.Margin = new Thickness(Fluent.Space1, 0, Fluent.Space1, 0);
            Grid.SetColumn(words, c);
            _reviewTableHead.Children.Add(words);
        }

        foreach (var group in _reviewGroups)
        {
            foreach (var row in group.Rows)
            {
                _reviewGroupOf[row.Entry.Kind] = group.Verdict;
            }

            _reviewRows.Children.Add(GroupRow(group));
            if (_reviewGroupsFolded.Contains(group.Verdict))
            {
                continue;
            }

            foreach (var row in group.Rows)
            {
                _reviewRows.Children.Add(WidgetRow(row));
                _reviewOrder.Add((row.Entry.Kind, null));
                if (_reviewFolded.Contains(row.Entry.Kind))
                {
                    continue;
                }

                foreach (var style in WidgetStyles.For(new WidgetId(row.Entry.Kind)))
                {
                    _reviewRows.Children.Add(StyleRow(row.Entry, style, row.Review));
                    _reviewOrder.Add((row.Entry.Kind, style.Name));
                }
            }
        }

        SyncReviewHighlight();
        _reviewScroll.UpdateLayout();
        _reviewScroll.ChangeView(null, offset, null, disableAnimation: true);
    }

    /// <summary>The table's columns, the same on its head and every row: Kind and Tab left out on a narrow table.</summary>
    private void ReviewColumns(Grid grid)
    {
        GridLength Fixed(double width) => new(width);
        GridLength Star(double share) => new(share, GridUnitType.Star);
        GridLength None() => new(0);
        foreach (var width in new[]
        {
            Fixed(ReviewChevron), Star(2), _reviewWide ? Star(1.2) : None(), _reviewWide ? Star(1) : None(),
            Fixed(ReviewVerdictColumn), Fixed(ReviewPriorityColumn), Star(3), Fixed(ReviewHandledColumn),
        })
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = width });
        }
    }

    /// <summary>[S-17246] A group's head: its verdict and how many, folded away by a click.</summary>
    private Border GroupRow(ReviewGroup group)
    {
        var folded = _reviewGroupsFolded.Contains(group.Verdict);
        var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space2 };
        line.Children.Add(Fluent.Icon(folded ? Glyphs.ChevronRight : Glyphs.ChevronDown));
        line.Children.Add(VerdictPill(WidgetReviews.Words(group.Verdict), group.Verdict));
        var count = Fluent.Text(FamilyType.BodyStrong);
        count.Text = group.Rows.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        count.VerticalAlignment = VerticalAlignment.Center;
        line.Children.Add(count);
        var head = new Border
        {
            Child = line,
            Background = Fluent.Clear(),
            Padding = new Thickness(Fluent.Space2, Fluent.Space3, Fluent.Space2, Fluent.Space1),
        };
        head.Tapped += (_, _) =>
        {
            if (!_reviewGroupsFolded.Remove(group.Verdict))
            {
                _reviewGroupsFolded.Add(group.Verdict);
            }

            BuildReviewTable();
        };
        return head;
    }

    /// <summary>[S-17246] A widget's row: its styles' chevron, name, kind, tab, verdict, priority, notes in a line, handled.</summary>
    private Border WidgetRow(ReviewRow row)
    {
        var kind = row.Entry.Kind;
        var grid = new Grid { MinHeight = Fluent.Space6 + Fluent.Space4 };
        ReviewColumns(grid);
        var styles = WidgetStyles.For(new WidgetId(kind));
        if (styles.Count > 0)
        {
            var fold = new Button
            {
                Content = Fluent.Icon(_reviewFolded.Contains(kind) ? Glyphs.ChevronRight : Glyphs.ChevronDown),
                Background = Fluent.Clear(),
                BorderThickness = new Thickness(0),
                Padding = new Thickness(Fluent.Space1),
                MinWidth = 0,
                MinHeight = 0,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            ToolTipService.SetToolTip(fold, $"{styles.Count} styles");
            fold.Click += (_, _) => FoldStyles(kind);
            Grid.SetColumn(fold, 0);
            grid.Children.Add(fold);
        }

        Cell(grid, 1, row.Entry.Name, FamilyType.Body, "TextFillColorPrimaryBrush");
        Cell(grid, 2, kind, FamilyType.Caption, "TextFillColorSecondaryBrush");
        Cell(grid, 3, row.Entry.Tab ?? "-", FamilyType.Caption, "TextFillColorSecondaryBrush");

        var verdict = new ContentControl { VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(verdict, 4);
        grid.Children.Add(verdict);
        var priority = new ContentControl { VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(priority, 5);
        grid.Children.Add(priority);
        var notes = Cell(grid, 6, string.Empty, FamilyType.Caption, "TextFillColorSecondaryBrush");
        var handled = Cell(grid, 7, string.Empty, FamilyType.Caption, "TextFillColorSecondaryBrush");

        void Refresh(WidgetReview review)
        {
            verdict.Content = Choice(WidgetReviews.Words(review.Verdict), VerdictPill(WidgetReviews.Words(review.Verdict), review.Verdict), Enum.GetValues<ReviewVerdict>(), review.Verdict, WidgetReviews.Words,
                v => ReviewAct(kind, null, r => r with { Verdict = v }));
            priority.Content = Choice(WidgetReviews.Words(review.Priority), PriorityWords(review.Priority), [ReviewPriority.Low, ReviewPriority.Normal, ReviewPriority.High], review.Priority, WidgetReviews.Words,
                p => ReviewAct(kind, null, r => r with { Priority = p }));
            notes.Text = WidgetReviews.Summary(review);
            ToolTipService.SetToolTip(notes, notes.Text.Length > 0 ? notes.Text : null);
            handled.Text = review.Handled is null ? string.Empty : "✓ Handled";
            ToolTipService.SetToolTip(handled, review.Handled);
        }

        Refresh(row.Review);
        Refreshes(kind).Add(Refresh);
        return Row(grid, kind, null, Fluent.Space1);
    }

    /// <summary>[S-17247] A style's row under its widget: its name, its wire name, Keep / Refine / Remove, its note.</summary>
    private Border StyleRow(ReviewEntry entry, StyleOption style, WidgetReview stored)
    {
        var kind = entry.Kind;
        var grid = new Grid { MinHeight = Fluent.Space6 + Fluent.Space2 };
        ReviewColumns(grid);
        var name = Cell(grid, 1, style.Label.Text(), FamilyType.Body, "TextFillColorPrimaryBrush");
        name.Margin = new Thickness((Fluent.Space4 + Fluent.Space2), 0, Fluent.Space1, 0);
        Cell(grid, 2, style.Name, FamilyType.Caption, "TextFillColorSecondaryBrush");
        Cell(grid, 3, "Style", FamilyType.Caption, "TextFillColorSecondaryBrush");
        var verdict = new ContentControl { VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(verdict, 4);
        grid.Children.Add(verdict);
        var note = Cell(grid, 6, string.Empty, FamilyType.Caption, "TextFillColorSecondaryBrush");

        void Refresh(WidgetReview review)
        {
            var item = WidgetReviews.ItemOf(review.Styles, style.Name);
            var now = item?.Verdict ?? ReviewItemVerdict.Keep;
            verdict.Content = Choice(WidgetReviews.Words(now), ItemPill(now), Enum.GetValues<ReviewItemVerdict>(), now, WidgetReviews.Words,
                v => ReviewAct(kind, style.Name, r => r with { Styles = WidgetReviews.WithItem(r.Styles, style.Name, style.Label.Text(), i => i with { Verdict = v }) }));
            note.Text = item?.Note ?? string.Empty;
            ToolTipService.SetToolTip(note, item?.Note);
        }

        Refresh(stored);
        Refreshes(kind).Add(Refresh);
        return Row(grid, kind, style.Name, 0);
    }

    private List<Action<WidgetReview>> Refreshes(string kind)
    {
        if (!_reviewRefresh.TryGetValue(kind, out var list))
        {
            _reviewRefresh[kind] = list = [];
        }

        return list;
    }

    /// <summary>A row: hovered and picked as Windows' lists are (a fill, the accent's mark at its start), picked by a click.</summary>
    private Border Row(Grid grid, string kind, string? style, double pad)
    {
        var mark = new Border
        {
            Width = ReviewMarkWidth,
            Height = ReviewMarkHeight,
            CornerRadius = new CornerRadius(ReviewMarkRound),
            Background = Family.Brush(ColourRole.Accent),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = Visibility.Collapsed,
        };
        Grid.SetColumn(mark, 0);
        grid.Children.Insert(0, mark);
        var row = new Border
        {
            Child = grid,
            Background = Fluent.Clear(),
            CornerRadius = new CornerRadius(FamilyShape.Radius),
            Padding = new Thickness(0, pad, Fluent.Space1, pad),
        };
        var key = (kind, style);
        row.PointerEntered += (_, _) => Paint(row, key, hovered: true);
        row.PointerExited += (_, _) => Paint(row, key, hovered: false);
        row.Tapped += (_, _) => ReviewSelect(kind, style);
        _reviewRowViews[key] = (row, mark);
        return row;
    }

    private void Paint(Border row, (string Kind, string? Style) key, bool hovered)
    {
        var picked = IsPicked(key);
        row.Background = picked || hovered ? ShellBrush.Of(ShellRole.ControlHover) : Fluent.Clear();
    }

    private bool IsPicked((string Kind, string? Style) key)
        => _review is { } review && string.Equals(review.Kind, key.Kind, StringComparison.Ordinal) && string.Equals(_reviewStyle, key.Style, StringComparison.Ordinal);

    /// <summary>[S-17246] The row picked filled and marked, the rest plain.</summary>
    private void SyncReviewHighlight()
    {
        foreach (var (key, (row, mark)) in _reviewRowViews)
        {
            Paint(row, key, hovered: false);
            mark.Visibility = IsPicked(key) ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private static TextBlock Cell(Grid grid, int column, string text, TypeStep type, string brush)
    {
        var words = Fluent.Text(type, brush);
        words.Text = text;
        words.TextTrimming = TextTrimming.CharacterEllipsis;
        words.TextWrapping = TextWrapping.NoWrap;
        words.VerticalAlignment = VerticalAlignment.Center;
        words.Margin = new Thickness(Fluent.Space1, 0, Fluent.Space1, 0);
        Grid.SetColumn(words, column);
        grid.Children.Add(words);
        return words;
    }

    /// <summary>[S-17246] A choice in a cell: what it is now, a menu of the rest (the chosen line's dot in its one slot, [S-12952]).</summary>
    private static Button Choice<T>(string name, UIElement shown, IReadOnlyList<T> values, T current, Func<T, string> words, Action<T> pick)
        where T : struct, Enum
    {
        var menu = new MenuFlyout();
        foreach (var value in values)
        {
            var item = new MenuFlyoutItem { Text = words(value) };
            if (MenuMarks.Slot(value.Equals(current), choice: true, null) is { } slot)
            {
                item.Icon = new FontIcon { Glyph = slot };
            }

            item.Click += (_, _) => pick(value);
            menu.Items.Add(item);
        }

        var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space1 };
        line.Children.Add(shown);
        line.Children.Add(Fluent.Icon(Glyphs.ChevronDown));
        var button = new Button
        {
            Content = line,
            Flyout = menu,
            Background = Fluent.Clear(),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(Fluent.Space1),
            MinWidth = 0,
            MinHeight = 0,
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, name);
        return button;
    }

    /// <summary>A verdict as a pill in its colour: Good the accent, Needs work caution, Rethink critical, the rest plain.</summary>
    private static Border VerdictPill(string text, ReviewVerdict verdict) => Pill(text, verdict switch
    {
        ReviewVerdict.Good => (ColourRole.Accent, ColourRole.TextOnAccent),
        ReviewVerdict.NeedsWork => (ColourRole.Caution, ColourRole.TextOnAccent),
        ReviewVerdict.Rethink => (ColourRole.Critical, ColourRole.TextOnAccent),
        _ => (ColourRole.Solid, ColourRole.TextPrimary),
    });

    /// <summary>A style's or setting's verdict: Refine caution, Remove critical, Keep plain.</summary>
    private static Border ItemPill(ReviewItemVerdict verdict) => Pill(WidgetReviews.Words(verdict), verdict switch
    {
        ReviewItemVerdict.Refine => (ColourRole.Caution, ColourRole.TextOnAccent),
        ReviewItemVerdict.Remove => (ColourRole.Critical, ColourRole.TextOnAccent),
        _ => (ColourRole.Solid, ColourRole.TextPrimary),
    });

    private static Border Pill(string text, (ColourRole Fill, ColourRole Ink) look)
    {
        var words = Fluent.Text(FamilyType.Caption);
        words.Text = text;
        words.Foreground = Family.Brush(look.Ink);
        return new Border
        {
            Child = words,
            Background = Family.Brush(look.Fill),
            CornerRadius = new CornerRadius(FamilyShape.Radius),
            Padding = new Thickness(Fluent.Space2, 0, Fluent.Space2, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    private static TextBlock PriorityWords(ReviewPriority priority)
    {
        var words = Fluent.Text(priority == ReviewPriority.High ? FamilyType.BodyStrong : FamilyType.Body, priority == ReviewPriority.Low ? "TextFillColorSecondaryBrush" : "TextFillColorPrimaryBrush");
        words.Text = WidgetReviews.Words(priority);
        return words;
    }

    /// <summary>[S-17247] A widget's styles folded away or back.</summary>
    private void FoldStyles(string kind)
    {
        if (!_reviewFolded.Remove(kind))
        {
            _reviewFolded.Add(kind);
            if (_review is { } shown && string.Equals(shown.Kind, kind, StringComparison.Ordinal) && _reviewStyle is not null)
            {
                ReviewSelect(kind, null);
            }
        }

        BuildReviewTable();
    }

    /// <summary>[S-17246] [S-17247] An action in a row: the row picked, the change made and written, the notes panel showing it.</summary>
    private void ReviewAct(string kind, string? style, Func<WidgetReview, WidgetReview> change)
    {
        ReviewSelect(kind, style);
        ChangeReview(change);
        BuildReviewPanel();
    }

    // ---- [S-17248] picking a row: its preview and its notes -----------------------------------------------------------------

    /// <summary>[S-17248] A row picked: the notes shown before written, its widget's notes in the panel and its preview (in the style picked).</summary>
    private void ReviewSelect(string kind, string? style)
    {
        if (!_reviewOn || (_review is { } shown && string.Equals(shown.Kind, kind, StringComparison.Ordinal) && string.Equals(_reviewStyle, style, StringComparison.Ordinal)))
        {
            return;
        }

        PersistReview();
        var id = new WidgetId(kind);
        var widget = WidgetInstance.Create(id, new FracRect(0, 0, 0, 0));
        if (style is not null && WidgetStyles.For(id).FirstOrDefault(s => string.Equals(s.Name, style, StringComparison.Ordinal)) is { Name: not null } look)
        {
            WidgetStyles.Set(widget.Config, look.Value);
        }

        _reviewBook = WidgetReviews.Load(ReviewFolder()) ?? _reviewBook;
        _reviewConfig = widget.Config;
        _reviewName = KindName(id);
        _reviewStyle = style;
        _review = _reviewBook.Widgets.TryGetValue(kind, out var stored) ? stored : new WidgetReview { Kind = kind };
        BuildReviewPanel();
        ShowReviewPreview(widget);
        SyncReviewHighlight();
        if (_reviewRowViews.TryGetValue((kind, style), out var view))
        {
            view.Row.StartBringIntoView(new BringIntoViewOptions { AnimationDesired = false });
        }
    }

    /// <summary>
    /// [S-17248] The widget picked as its card on the well's wallpaper, on its sample, at its natural size on this display's grid
    /// (scaled down as one where the preview is smaller), in the middle of the preview.
    /// </summary>
    private void ShowReviewPreview(WidgetInstance widget)
    {
        DropReviewCard();
        var room = _reviewPreviewRoom;
        if (!_metrics.IsUsable || room.Width <= 0 || room.Height <= 0)
        {
            return;
        }

        try
        {
            var (cols, rows) = GridGeometry.GridDims(_metrics);
            var natural = SizeFit.Of(widget).Natural;
            var cellW = _metrics.Width / cols;
            var cellH = _metrics.Height / rows;
            var want = new CellBox(0, 0, Math.Max(1, (int)Math.Ceiling((natural.Width * _contentScale / cellW) - 1e-6)), Math.Max(1, (int)Math.Ceiling((natural.Height * _contentScale / cellH) - 1e-6)));
            var held = Held(widget, want);
            widget.Rect = new FracRect(room.X / _metrics.Width, room.Y / _metrics.Height, held.W / (double)cols, held.H / (double)rows);
            var cell = GridGeometry.PaintedCell(widget.Rect, _metrics, _raster);
            var card = new WidgetCard(_host, widget) { Width = cell.Width, Height = cell.Height };
            card.SetLiveRect(widget.Rect);
            card.ApplyEditMode(false);
            card.ApplyContentScale(_contentScale);
            var fit = Math.Min(1, Math.Min((room.Width - (2 * Fluent.Space4)) / cell.Width, (room.Height - (2 * Fluent.Space4)) / cell.Height));
            card.RenderTransform = new ScaleTransform { ScaleX = fit, ScaleY = fit };
            Canvas.SetLeft(card, Math.Round((room.Width - (cell.Width * fit)) / 2));
            Canvas.SetTop(card, Math.Round((room.Height - (cell.Height * fit)) / 2));
            _reviewPreview.Children.Add(card);
            _reviewCard = card;
            if (!Live(card))
            {
                _ = SampleCards.ShowAsync([card], () => _disposed || !ReferenceEquals(_reviewCard, card), Scope);
            }
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, $"the review's {widget.Kind} preview could not be built; the notes show without it", ex);
        }
    }

    private void DropReviewCard()
    {
        _reviewCard?.Detach();
        _reviewCard = null;
        _reviewPreview.Children.Clear();
    }

    // ---- the notes panel ----------------------------------------------------------------------------------------------------

    private void BuildReviewPanel()
    {
        _reviewBody.Children.Clear();
        if (_review is not { } review || _reviewConfig is not { } config)
        {
            return;
        }

        var kind = new WidgetId(review.Kind);

        // The head: the widget's name and kind (and the style picked), and the next widget not reviewed.
        var head = new Grid { ColumnSpacing = Fluent.Space2 };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var names = new StackPanel();
        var title = Fluent.Text(FamilyType.Title);
        title.Text = _reviewName;
        names.Children.Add(title);
        var id = Fluent.Text(FamilyType.Caption, "TextFillColorSecondaryBrush");
        id.Text = _reviewStyle is { } picked && WidgetStyles.For(kind).FirstOrDefault(s => string.Equals(s.Name, picked, StringComparison.Ordinal)) is { Name: not null } look
            ? $"{review.Kind} · style {look.Label.Text()}"
            : review.Kind;
        names.Children.Add(id);
        head.Children.Add(names);
        var next = Worded("Next not reviewed", NextUnreviewed);
        Grid.SetColumn(next, 1);
        head.Children.Add(next);
        _reviewBody.Children.Add(head);

        if (review.Handled is { } handled)
        {
            var done = Fluent.Text(FamilyType.Caption, "TextFillColorSecondaryBrush");
            done.Text = "Claude handled these notes: " + handled + ". Any change opens them again.";
            done.TextWrapping = TextWrapping.Wrap;
            _reviewBody.Children.Add(done);
        }

        _reviewBody.Children.Add(Section("Verdict", Segments(Enum.GetValues<ReviewVerdict>(), review.Verdict, WidgetReviews.Words, v => ChangeReview(r => r with { Verdict = v }))));
        _reviewBody.Children.Add(Section("Priority", Segments([ReviewPriority.Low, ReviewPriority.Normal, ReviewPriority.High], review.Priority, WidgetReviews.Words, p => ChangeReview(r => r with { Priority = p }))));

        // [S-17241] The ready-made comments, two columns a group.
        foreach (var (group, tags) in WidgetReviews.Groups)
        {
            var grid = new Grid { ColumnSpacing = Fluent.Space2 };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (var i = 0; i < tags.Count; i++)
            {
                if (i % 2 == 0)
                {
                    grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                }

                var tag = tags[i];
                var box = new CheckBox { Content = WidgetReviews.Words(tag), IsChecked = review.Tags.Contains(tag), MinWidth = 0 };
                box.Click += (_, _) => ChangeReview(r => r with { Tags = box.IsChecked == true ? [.. r.Tags, tag] : [.. r.Tags.Where(t => t != tag)] });
                Grid.SetRow(box, i / 2);
                Grid.SetColumn(box, i % 2);
                grid.Children.Add(box);
            }

            _reviewBody.Children.Add(Section(group, grid));
        }

        // [S-17242] Its styles and settings, each kept, refined or removed with a note; those to add. The style picked in the
        // table is scrolled to.
        var styles = WidgetStyles.For(kind);
        var list = new StackPanel { Spacing = Fluent.Space2 };
        FrameworkElement? pickedRow = null;
        foreach (var style in styles)
        {
            var row = ItemRow(style.Name, style.Label.Text(), r => r.Styles, (r, items) => r with { Styles = items });
            list.Children.Add(row);
            if (string.Equals(style.Name, _reviewStyle, StringComparison.Ordinal))
            {
                pickedRow = row;
            }
        }

        list.Children.Add(Asked("A style to add", r => r.AddStyles, (r, asked) => r with { AddStyles = asked }));
        _reviewBody.Children.Add(Section("Styles", list));

        var settings = new StackPanel { Spacing = Fluent.Space2 };
        var lines = Services.ModuleHost.MenuLines(kind, config.Clone(), save: () => { });
        foreach (var (key, text) in lines is null ? [] : WidgetReviews.SettingRows([.. lines.Lines, .. lines.StyleLines]))
        {
            settings.Children.Add(ItemRow(key, text, r => r.Settings, (r, items) => r with { Settings = items }));
        }

        settings.Children.Add(Asked("A setting to add", r => r.AddSettings, (r, asked) => r with { AddSettings = asked }));
        _reviewBody.Children.Add(Section("Settings", settings));

        var comment = Note(review.Comment, "Anything else for Claude", (r, text) => r with { Comment = text });
        comment.AcceptsReturn = true;
        comment.MinHeight = Fluent.Space6 * 4;
        _reviewBody.Children.Add(Section("Comment", comment));

        var foot = new Grid { ColumnSpacing = Fluent.Space2 };
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        // A status line of its own for every panel built (the one before stays in the foot it was built into).
        _reviewStatus = Fluent.Text(FamilyType.Caption, "TextFillColorSecondaryBrush");
        _reviewStatus.TextWrapping = TextWrapping.Wrap;
        _reviewStatus.VerticalAlignment = VerticalAlignment.Center;
        _reviewStatus.Text = "Saved as you go: " + WidgetReviews.Folder + "/" + WidgetReviews.FileName;
        foot.Children.Add(_reviewStatus);
        var clear = Worded("Clear", () =>
        {
            ChangeReview(r => new WidgetReview { Kind = r.Kind });
            BuildReviewPanel();
        });
        Grid.SetColumn(clear, 1);
        foot.Children.Add(clear);
        _reviewBody.Children.Add(foot);

        if (pickedRow is not null)
        {
            _reviewPanelScroll.UpdateLayout();
            pickedRow.StartBringIntoView(new BringIntoViewOptions { AnimationDesired = false, VerticalAlignmentRatio = 0 });
        }
        else
        {
            _reviewPanelScroll.ChangeView(null, 0, null, disableAnimation: true);
        }
    }

    private static StackPanel Section(string title, UIElement content)
    {
        var section = new StackPanel { Spacing = Fluent.Space1 };
        var head = Fluent.Text(FamilyType.BodyStrong);
        head.Text = title;
        section.Children.Add(head);
        section.Children.Add(content);
        return section;
    }

    /// <summary>One of several, as a row of toggles of which one is on.</summary>
    private static StackPanel Segments<T>(IReadOnlyList<T> values, T current, Func<T, string> words, Action<T> pick)
        where T : struct, Enum
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space1 };
        var buttons = new List<ToggleButton>();
        foreach (var value in values)
        {
            var button = new ToggleButton { Content = words(value), IsChecked = value.Equals(current), MinWidth = 0, Padding = new Thickness(Fluent.Space2, Fluent.Space1, Fluent.Space2, Fluent.Space1) };
            button.Click += (_, _) =>
            {
                foreach (var other in buttons)
                {
                    other.IsChecked = ReferenceEquals(other, button);
                }

                pick(value);
            };
            buttons.Add(button);
            row.Children.Add(button);
        }

        return row;
    }

    /// <summary>[S-17242] A style or setting: its words, Keep / Refine / Remove, and a note.</summary>
    private StackPanel ItemRow(string key, string text, Func<WidgetReview, IReadOnlyList<ReviewItem>> get, Func<WidgetReview, IReadOnlyList<ReviewItem>, WidgetReview> set)
    {
        var stored = _review is { } review ? WidgetReviews.ItemOf(get(review), key) : null;
        WidgetReview With(WidgetReview r, Func<ReviewItem, ReviewItem> change) => set(r, WidgetReviews.WithItem(get(r), key, text, change));

        var row = new StackPanel { Spacing = Fluent.Space1 };
        var line = new Grid { ColumnSpacing = Fluent.Space2 };
        line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var name = Fluent.Text(FamilyType.Body);
        name.Text = text;
        name.TextWrapping = TextWrapping.Wrap;
        name.VerticalAlignment = VerticalAlignment.Center;
        line.Children.Add(name);
        var verdicts = Segments(Enum.GetValues<ReviewItemVerdict>(), stored?.Verdict ?? ReviewItemVerdict.Keep, WidgetReviews.Words, v => ChangeReview(r => With(r, i => i with { Verdict = v })));
        Grid.SetColumn(verdicts, 1);
        line.Children.Add(verdicts);
        row.Children.Add(line);
        row.Children.Add(Note(stored?.Note, "Note", (r, note) => With(r, i => i with { Note = note })));
        return row;
    }

    /// <summary>A text box whose words go into the notes as they are typed and are written when it is left.</summary>
    private TextBox Note(string? initial, string placeholder, Func<WidgetReview, string?, WidgetReview> set)
    {
        var box = new TextBox { Text = initial ?? string.Empty, PlaceholderText = placeholder, TextWrapping = TextWrapping.Wrap };
        box.TextChanged += (_, _) => ChangeReview(r => set(r, box.Text), persist: false);
        box.LostFocus += (_, _) => PersistReview();
        return box;
    }

    /// <summary>[S-17242] What to add: typed and added (Enter or Add), each removable.</summary>
    private StackPanel Asked(string placeholder, Func<WidgetReview, IReadOnlyList<string>> get, Func<WidgetReview, IReadOnlyList<string>, WidgetReview> set)
    {
        var part = new StackPanel { Spacing = Fluent.Space1 };
        var list = new StackPanel { Spacing = Fluent.Space1 };
        void Fill()
        {
            list.Children.Clear();
            foreach (var asked in _review is { } review ? get(review) : [])
            {
                var entry = new Grid { ColumnSpacing = Fluent.Space2 };
                entry.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                entry.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var words = Fluent.Text(FamilyType.Body);
                words.Text = "+ " + asked;
                words.TextWrapping = TextWrapping.Wrap;
                words.VerticalAlignment = VerticalAlignment.Center;
                entry.Children.Add(words);
                var remove = Tool(Glyphs.Delete, "Remove", () =>
                {
                    ChangeReview(r => set(r, [.. get(r).Where(a => !string.Equals(a, asked, StringComparison.Ordinal))]));
                    Fill();
                });
                Grid.SetColumn(remove, 1);
                entry.Children.Add(remove);
                list.Children.Add(entry);
            }
        }

        var add = new Grid { ColumnSpacing = Fluent.Space2 };
        add.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        add.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var box = new TextBox { PlaceholderText = placeholder, TextWrapping = TextWrapping.Wrap };
        void Add()
        {
            var text = (box.Text ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return;
            }

            box.Text = string.Empty;
            ChangeReview(r => set(r, [.. get(r), text]));
            Fill();
        }

        box.KeyDown += (_, e) =>
        {
            if (e.Key == VirtualKey.Enter)
            {
                e.Handled = true;
                Add();
            }
        };
        add.Children.Add(box);
        var button = Worded("Add", Add);
        Grid.SetColumn(button, 1);
        add.Children.Add(button);
        part.Children.Add(list);
        part.Children.Add(add);
        Fill();
        return part;
    }

    // ---- the notes ---------------------------------------------------------------------------------------------------------

    private void ChangeReview(Func<WidgetReview, WidgetReview> change, bool persist = true)
    {
        if (_review is not { } review)
        {
            return;
        }

        _review = change(review);
        if (persist)
        {
            PersistReview();
        }
    }

    /// <summary>
    /// [S-17243] The notes shown written into the file (read again first: Claude may have set what it handled meanwhile); the
    /// table follows: the widget's rows in place, or laid again where its verdict moved it to another group.
    /// </summary>
    private void PersistReview()
    {
        if (_review is not { } review)
        {
            return;
        }

        var folder = ReviewFolder();
        var stored = _reviewBook.Widgets.TryGetValue(review.Kind, out var was) ? was : new WidgetReview { Kind = review.Kind };
        if (WidgetReviews.Write(WidgetReviews.Set(new WidgetReviewBook(), stored, default)) == WidgetReviews.Write(WidgetReviews.Set(new WidgetReviewBook(), review, default)))
        {
            return;
        }

        if (WidgetReviews.Load(folder) is not { } book)
        {
            _reviewStatus.Text = "The review file is not a review: fix or remove " + WidgetReviews.FileName + " first.";
            return;
        }

        book = WidgetReviews.Set(book, review with { Name = _reviewName }, DateTimeOffset.Now);
        if (WidgetReviews.Save(folder, book))
        {
            _reviewBook = book;
            _review = review with { Handled = null };
            _reviewStatus.Text = "Saved: " + WidgetReviews.Folder + "/" + WidgetReviews.FileName + " and " + WidgetReviews.DigestName;
            Log.Info(Scope, $"the review of {review.Kind} saved");
        }
        else
        {
            _reviewStatus.Text = "Could not save the review (see the log).";
        }

        SyncReviewCount();
        var now = _reviewBook.Widgets.TryGetValue(review.Kind, out var saved) ? saved : new WidgetReview { Kind = review.Kind };
        if (!_reviewGroupOf.TryGetValue(review.Kind, out var group) || group != now.Verdict)
        {
            BuildReviewTable();
        }
        else if (_reviewRefresh.TryGetValue(review.Kind, out var refreshes))
        {
            foreach (var refresh in refreshes)
            {
                refresh(now);
            }
        }
    }

    /// <summary>[S-17246] The table's next widget not reviewed, picked.</summary>
    private void NextUnreviewed()
    {
        PersistReview();
        if (WidgetReviews.NextUnreviewed(_reviewGroups, _review?.Kind) is { } kind)
        {
            if (_reviewGroupsFolded.Remove(ReviewVerdict.Unreviewed))
            {
                BuildReviewTable();
            }

            ReviewSelect(kind, null);
        }
        else
        {
            _reviewStatus.Text = "Every widget has a verdict.";
        }
    }

    private void SyncReviewCount()
    {
        if (!_reviewOn)
        {
            _reviewCount.Text = string.Empty;
            return;
        }

        var counts = WidgetReviews.Counts(_reviewBook);
        var total = ReviewEntries().Select(e => e.Kind).Concat(_reviewBook.Widgets.Keys).Distinct(StringComparer.Ordinal).Count();
        var parts = Enum.GetValues<ReviewVerdict>().Where(v => v != ReviewVerdict.Unreviewed && counts.ContainsKey(v)).Select(v => $"{WidgetReviews.Words(v)} {counts[v]}");
        var judged = _reviewBook.Widgets.Values.Count(r => r.Verdict != ReviewVerdict.Unreviewed);
        _reviewCount.Text = $"{judged} of {total} reviewed" + (parts.Any() ? " · " + string.Join(" · ", parts) : string.Empty);
    }

    // ---- placing -----------------------------------------------------------------------------------------------------------

    /// <summary>[S-17246] [S-17248] The table over the well's left, the preview and the notes down its right, while reviewing.</summary>
    private void PlaceReview()
    {
        var on = _reviewOn && _frame is not null && _unplaced is null;
        var shown = on ? Visibility.Visible : Visibility.Collapsed;
        _reviewTableBox.Visibility = shown;
        _reviewPreviewBox.Visibility = shown;
        _reviewPanel.Visibility = shown;
        if (!on)
        {
            return;
        }

        // A tab laid again under the table (the display changed) keeps its cards and scroll bars aside.
        ShowWell(false);
        var well = _frame!.Well;
        var pad = G.WellPad;
        var inner = new DipRect(well.X + pad, well.Y + pad, Math.Max(0, well.Width - (2 * pad)), Math.Max(0, well.Height - (2 * pad)));
        var side = Math.Min(inner.Width, Math.Max(ReviewWidth, Math.Min(ReviewSideMost, inner.Width * ReviewSideShare)));
        var tableWidth = Math.Max(0, inner.Width - side - pad);
        var previewHeight = Math.Min(ReviewPreviewMost, inner.Height * ReviewPreviewShare);
        SetBox(_reviewTableBox, new DipRect(inner.X, inner.Y, tableWidth, inner.Height));
        var preview = new DipRect(inner.X + tableWidth + pad, inner.Y, side, previewHeight);
        SetBox(_reviewPreviewBox, preview);
        _reviewPreview.Clip = new RectangleGeometry { Rect = new Rect(0, 0, preview.Width, preview.Height) };
        SetBox(_reviewPanel, new DipRect(preview.X, inner.Y + previewHeight + pad, side, Math.Max(0, inner.Height - previewHeight - pad)));

        var wide = tableWidth >= ReviewTableWide;
        var moved = preview != _reviewPreviewRoom;
        _reviewPreviewRoom = preview;
        if (wide != _reviewWide)
        {
            _reviewWide = wide;
            BuildReviewTable();
        }

        if (moved && _reviewCard is { } card)
        {
            ShowReviewPreview(card.Model);
        }
    }

    /// <summary>
    /// [S-17246] The keys while reviewing: a box of the notes keeps them (Escape gives them back); otherwise Up and Down move the
    /// pick through the table's rows, Left folds a widget's styles away and Right opens them, Escape ends the review.
    /// </summary>
    private bool? ReviewKey(VirtualKey key)
    {
        if (!_reviewOn)
        {
            return null;
        }

        if (XamlRoot is { } root && FocusManager.GetFocusedElement(root) is DependencyObject focused && Within(focused, _reviewPanel))
        {
            if (key == VirtualKey.Escape)
            {
                PersistReview();
                _commands.TakeKeys();
                return true;
            }

            return false;
        }

        var at = _review is { } shown ? _reviewOrder.IndexOf((shown.Kind, _reviewStyle)) : -1;
        switch (key)
        {
            case VirtualKey.Down or VirtualKey.Up when _reviewOrder.Count > 0:
                var to = Math.Clamp(at + (key == VirtualKey.Down ? 1 : -1), 0, _reviewOrder.Count - 1);
                ReviewSelect(_reviewOrder[to].Kind, _reviewOrder[to].Style);
                return true;
            case VirtualKey.Left when _review is { } open && !_reviewFolded.Contains(open.Kind) && WidgetStyles.For(new WidgetId(open.Kind)).Count > 0:
            case VirtualKey.Right when _review is { } shut && _reviewFolded.Contains(shut.Kind):
                FoldStyles(_review!.Kind);
                return true;
            case VirtualKey.Escape:
                EndReviewing();
                return true;
            default:
                return false;
        }
    }

    private static bool Within(DependencyObject element, DependencyObject root)
    {
        for (var at = element; at is not null; at = VisualTreeHelper.GetParent(at))
        {
            if (ReferenceEquals(at, root))
            {
                return true;
            }
        }

        return false;
    }
}
#endif
