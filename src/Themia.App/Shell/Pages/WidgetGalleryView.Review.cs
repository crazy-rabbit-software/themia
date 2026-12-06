#if DEBUG
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.System;
using G = Themia.Sdk.Kit.ShellMetrics.WidgetGallery;

namespace Themia.App.Shell;

/// <summary>
/// [S-17240]..[S-17245] The owner's widget review, in Debug builds alone (owner, 2026-12-06: "implement this into the application
/// when i am developing, it does not have to edit anything of the app itself, just writes the notes somewhere for you to read"):
/// Review in the gallery's head turns it on; a widget clicked opens its notes in a panel at the well's right (its verdict,
/// priority, ready-made comments, every style and setting kept, refined or removed with a note, styles and settings to add, a
/// comment), each change written at once into the repo the build was made from (<see cref="WidgetReviews"/>); every widget
/// reviewed carries its verdict on its card. Nothing of the app changes.
/// </summary>
internal sealed partial class WidgetGalleryView
{
    /// <summary>[S-17245] Where a render's review is written instead of the repo (its own folder).</summary>
    internal static string? ReviewFolderForRender { get; set; }

    /// <summary>The panel's width, DIPs: the five verdicts on one line.</summary>
    private const double ReviewWidth = 460;

    private bool _reviewOn;
    private readonly ToggleButton _reviewToggle = new() { Content = "Review", VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _reviewCount = Fluent.Text(FamilyType.Caption, "TextFillColorSecondaryBrush");
    private readonly Border _reviewPanel = new() { Visibility = Visibility.Collapsed };
    private readonly StackPanel _reviewBody = new() { Spacing = Fluent.Space3 };
    private readonly Canvas _reviewMarks = new() { IsHitTestVisible = false };
    private readonly TextBlock _reviewStatus = Fluent.Text(FamilyType.Caption, "TextFillColorSecondaryBrush");

    /// <summary>The notes of the kind shown, as the panel holds them (written on every change, a text box's when it is left).</summary>
    private WidgetReview? _review;
    private string _reviewName = string.Empty;
    private WidgetConfig? _reviewConfig;

    /// <summary>The review file as last read or written, for the cards' marks and the count.</summary>
    private WidgetReviewBook _reviewBook = new();

    internal bool ReviewingForCheck => _reviewOn;

    private void BuildReview()
    {
        _reviewCount.VerticalAlignment = VerticalAlignment.Center;
        _editHead.Children.Insert(0, _reviewToggle);
        _editHead.Children.Insert(0, _reviewCount);
        _reviewToggle.Click += (_, _) => ToggleReviewing();
        ToolTipService.SetToolTip(_reviewToggle, "Review the widgets: click one to write notes for Claude (review/widgets.json)");

        _reviewPanel.Background = ShellBrush.Of(ShellRole.Flyout);
        _reviewPanel.BorderBrush = ShellBrush.Of(ShellRole.FlyoutStroke);
        _reviewPanel.BorderThickness = new Thickness(FamilyShape.Hairline);
        _reviewPanel.CornerRadius = new CornerRadius(FamilyShape.Radius);
        _reviewBody.Padding = new Thickness(Fluent.Space4);
        _reviewPanel.Child = new ScrollViewer { Content = _reviewBody, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        _stage.Children.Insert(_stage.Children.IndexOf(_editLayer) + 1, _reviewMarks);
        _stage.Children.Insert(_stage.Children.IndexOf(_reviewMarks) + 1, _reviewPanel);
    }

    /// <summary>[S-17240] Review on or off: on, the file is read and every reviewed card marked; off, the notes shown are written and the panel goes.</summary>
    internal void ToggleReviewing()
    {
        if (_reviewOn)
        {
            PersistReview();
        }

        _reviewOn = !_reviewOn;
        _reviewToggle.IsChecked = _reviewOn;
        _review = null;
        _reviewConfig = null;
        if (_reviewOn)
        {
            _reviewBook = WidgetReviews.Load(ReviewFolder()) ?? new WidgetReviewBook();
        }

        SyncReviewCount();
        ShareHead();
        PlaceReview();
        ReviewFollowPick();
    }

    /// <summary>[S-17240] The review's folder in the repo this build was compiled from (the compiler's path of this file).</summary>
    private static string ReviewFolder([CallerFilePath] string here = "")
        => ReviewFolderForRender ?? System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(here) ?? ".", "..", "..", "..", "..", WidgetReviews.Folder));

    /// <summary>[S-17240] One widget picked while reviewing: its notes in the panel (the notes shown before written first).</summary>
    private void ReviewFollowPick()
    {
        if (!_reviewOn || _selection.Ids.Count != 1 || CardOf(_selection.Ids[0]) is not { } card)
        {
            return;
        }

        var kind = card.Model.Kind;
        if (_review is { } shown && string.Equals(shown.Kind, kind.Value, StringComparison.Ordinal))
        {
            return;
        }

        PersistReview();
        _reviewBook = WidgetReviews.Load(ReviewFolder()) ?? _reviewBook;
        _reviewConfig = card.Model.Config;
        _reviewName = ModuleCatalog.TryGet(kind, out var descriptor) ? descriptor.Name : kind.Value;
        _review = _reviewBook.Widgets.TryGetValue(kind.Value, out var stored) ? stored : new WidgetReview { Kind = kind.Value };
        BuildReviewPanel();
        PlaceReview();
    }

    /// <summary>[S-17245] A kind's notes shown, for a render (its first card picked).</summary>
    internal void ReviewForCheck(string id)
    {
        Pick([id]);
    }

    // ---- the panel ---------------------------------------------------------------------------------------------------------

    private void BuildReviewPanel()
    {
        _reviewBody.Children.Clear();
        if (_review is not { } review || _reviewConfig is not { } config)
        {
            return;
        }

        var kind = new WidgetId(review.Kind);

        // The head: the widget's name and kind, and the panel closed (the pick dropped).
        var head = new Grid { ColumnSpacing = Fluent.Space2 };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var names = new StackPanel();
        names.Children.Add(Fluent.Text(FamilyType.Title));
        ((TextBlock)names.Children[0]).Text = _reviewName;
        var id = Fluent.Text(FamilyType.Caption, "TextFillColorSecondaryBrush");
        id.Text = review.Kind;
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

        // [S-17242] Its styles and settings, each kept, refined or removed with a note; those to add.
        var styles = WidgetStyles.For(kind);
        if (styles.Count > 0)
        {
            var list = new StackPanel { Spacing = Fluent.Space2 };
            foreach (var style in styles)
            {
                list.Children.Add(ItemRow(style.Name, style.Label.Text(), r => r.Styles, (r, items) => r with { Styles = items }));
            }

            list.Children.Add(Asked("A style to add", r => r.AddStyles, (r, asked) => r with { AddStyles = asked }));
            _reviewBody.Children.Add(Section("Styles", list));
        }
        else
        {
            _reviewBody.Children.Add(Section("Styles", Asked("A style to add", r => r.AddStyles, (r, asked) => r with { AddStyles = asked })));
        }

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
        var stored = _review is { } review ? get(review).FirstOrDefault(i => string.Equals(i.Key, key, StringComparison.Ordinal)) : null;
        WidgetReview With(WidgetReview r, Func<ReviewItem, ReviewItem> change)
        {
            var items = get(r).ToList();
            var at = items.FindIndex(i => string.Equals(i.Key, key, StringComparison.Ordinal));
            var item = change(at >= 0 ? items[at] : new ReviewItem { Key = key, Text = text });
            if (at >= 0)
            {
                items[at] = item;
            }
            else
            {
                items.Add(item);
            }

            return set(r, items);
        }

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

    /// <summary>[S-17243] The notes shown written into the file (read again first: Claude may have set what it handled meanwhile).</summary>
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
        PlaceReviewMarks();
    }

    /// <summary>[S-17244] The next widget of the tab with no notes, picked.</summary>
    private void NextUnreviewed()
    {
        PersistReview();
        var widgets = _screen.Widgets;
        var from = _review is { } shown ? widgets.ToList().FindIndex(w => string.Equals(w.Kind.Value, shown.Kind, StringComparison.Ordinal)) : -1;
        for (var step = 1; step <= widgets.Count; step++)
        {
            var w = widgets[(from + step + widgets.Count) % widgets.Count];
            if (!_reviewBook.Widgets.ContainsKey(w.Kind.Value) && (_review is null || !string.Equals(w.Kind.Value, _review.Kind, StringComparison.Ordinal)))
            {
                Pick([w.Id]);
                return;
            }
        }

        _reviewStatus.Text = "Every widget of this tab has notes.";
    }

    private void SyncReviewCount()
    {
        if (!_reviewOn)
        {
            _reviewCount.Text = string.Empty;
            return;
        }

        var counts = WidgetReviews.Counts(_reviewBook);
        var total = ModuleCatalog.Widgets.Count;
        var parts = Enum.GetValues<ReviewVerdict>().Where(v => v != ReviewVerdict.Unreviewed && counts.ContainsKey(v)).Select(v => $"{WidgetReviews.Words(v)} {counts[v]}");
        _reviewCount.Text = $"{_reviewBook.Widgets.Count} of {total} reviewed" + (parts.Any() ? " · " + string.Join(" · ", parts) : string.Empty);
    }

    // ---- placing -----------------------------------------------------------------------------------------------------------

    /// <summary>[S-17240] The panel at the well's right (while a widget's notes are shown), the cards' marks.</summary>
    private void PlaceReview()
    {
        var on = _reviewOn && _review is not null && _frame is not null && _unplaced is null;
        _reviewPanel.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        if (on)
        {
            var well = _frame!.Well;
            var height = Math.Max(0, well.Height - (2 * G.WellPad) - G.ScrollBar);
            Canvas.SetLeft(_reviewPanel, well.X + well.Width - ReviewWidth - G.WellPad - G.ScrollBar);
            Canvas.SetTop(_reviewPanel, well.Y + G.WellPad);
            _reviewPanel.Width = Math.Min(ReviewWidth, Math.Max(0, well.Width - (2 * G.WellPad)));
            _reviewPanel.Height = height;
        }

        PlaceReviewMarks();
    }

    /// <summary>[S-17244] Every reviewed card's verdict on its top left (handled ones with a tick), while reviewing.</summary>
    private void PlaceReviewMarks()
    {
        _reviewMarks.Children.Clear();
        if (!_reviewOn || _unplaced is not null)
        {
            return;
        }

        _reviewMarks.Clip = new RectangleGeometry { Rect = _clip };
        foreach (var card in _cards)
        {
            if (!_reviewBook.Widgets.TryGetValue(card.Model.Kind.Value, out var review))
            {
                continue;
            }

            var (fill, ink) = review.Verdict switch
            {
                ReviewVerdict.Good => (ColourRole.Accent, ColourRole.TextOnAccent),
                ReviewVerdict.NeedsWork => (ColourRole.Caution, ColourRole.TextOnAccent),
                ReviewVerdict.Rethink => (ColourRole.Critical, ColourRole.TextOnAccent),
                _ => (ColourRole.Solid, ColourRole.TextPrimary),
            };
            var words = Fluent.Text(FamilyType.Caption);
            words.Text = (review.Handled is null ? string.Empty : "✓ ") + (review.Verdict == ReviewVerdict.Unreviewed ? "Notes" : WidgetReviews.Words(review.Verdict));
            words.Foreground = Family.Brush(ink);
            var pill = new Border
            {
                Child = words,
                Background = Family.Brush(fill),
                CornerRadius = new CornerRadius(FamilyShape.Radius),
                Padding = new Thickness(Fluent.Space1, 0, Fluent.Space1, 0),
            };
            Canvas.SetLeft(pill, Canvas.GetLeft(card) + Fluent.Space1);
            Canvas.SetTop(pill, Canvas.GetTop(card) + Fluent.Space1);
            _reviewMarks.Children.Add(pill);
        }
    }

    /// <summary>[S-17240] The keys while a box of the panel has them are the box's (Escape gives them back to the gallery).</summary>
    private bool? ReviewKey(VirtualKey key)
    {
        if (!_reviewOn || XamlRoot is not { } root || FocusManager.GetFocusedElement(root) is not DependencyObject focused || !Within(focused, _reviewPanel))
        {
            return null;
        }

        if (key == VirtualKey.Escape)
        {
            PersistReview();
            _commands.TakeKeys();
            return true;
        }

        return false;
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
