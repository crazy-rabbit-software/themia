using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell;

/// <summary>
/// [S-1412] [S-1413] The app-layout editor's picture of the display: the layout's panes in the display's shape, their dividers
/// dragged, a pane chosen by a click, split and removed by the buttons at its top. It holds no input: what the chosen pane
/// opens stands in the page's rows under it ([S-20485]). It stands on the page as a preview does: drawn once and told to look
/// again, it draws the panes anew only where something it shows changed, so an unrelated save never ends a drag.
/// </summary>
internal sealed partial class LayoutPicture : ContentControl, IPagePreview
{
    private const string Scope = "layout-editor";

    /// <summary>The gap between panes, which is also the divider's grab area.</summary>
    private const double DividerSize = ShellMetrics.LayoutEditor.Divider;

    private readonly double _aspect;
    private readonly Func<(LayoutNode Layout, string Chosen)?> _read;
    private readonly Action<string> _choose;
    private readonly Action<Func<LayoutNode, LayoutNode?>> _edit;
    private readonly Border _canvas = new()
    {
        Background = ShellBrush.Of(ShellRole.CardFill),
        BorderBrush = ShellBrush.Of(ShellRole.CardStroke),
        BorderThickness = new Thickness(FamilyShape.Hairline),
        CornerRadius = new CornerRadius(ShellMetrics.Page.CardRadius),
        Padding = new Thickness(FamilySpace.S3),
    };

    private string _drawn = string.Empty;

    /// <param name="aspect">The display's width over its height.</param>
    /// <param name="read">The layout as it is now and the chosen pane's id; null when it is gone.</param>
    /// <param name="choose">A pane is clicked.</param>
    /// <param name="edit">The layout changed: what it becomes, or null for no change.</param>
    public LayoutPicture(double aspect, Func<(LayoutNode Layout, string Chosen)?> read, Action<string> choose, Action<Func<LayoutNode, LayoutNode?>> edit)
    {
        _aspect = aspect;
        _read = read ?? throw new ArgumentNullException(nameof(read));
        _choose = choose ?? throw new ArgumentNullException(nameof(choose));
        _edit = edit ?? throw new ArgumentNullException(nameof(edit));
        IsTabStop = false;
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        Content = _canvas;
        _canvas.SizeChanged += (_, e) => FitCanvas(e.NewSize.Width);
    }

    /// <inheritdoc/>
    public void Refresh()
    {
        if (_read() is not var (layout, chosen))
        {
            _canvas.Child = null;
            _drawn = string.Empty;
            return;
        }

        var now = $"{Strings.Current}|{chosen}|{Fingerprint(layout)}";
        if (now == _drawn)
        {
            return;
        }

        _drawn = now;
        var host = new Grid { Height = ShellMetrics.LayoutEditor.MaxCanvasHeight };
        host.Children.Add(Build(layout, layout.Kind == LayoutNodeKind.Pane, chosen));
        _canvas.Child = host;
        FitCanvas(_canvas.ActualWidth);
    }

    /// <summary>The page let it go: nothing of it holds anything; shown again, it draws anew.</summary>
    public void Dispose() => _drawn = string.Empty;

    /// <summary>
    /// The picture keeps the display's shape: as wide as the card, unless that would make it taller
    /// than <see cref="ShellMetrics.LayoutEditor.MaxCanvasHeight"/>, when it is that tall and centred — the picture
    /// and the chosen pane's rows then fit the window as it opens.
    /// </summary>
    private void FitCanvas(double width)
    {
        var inner = Math.Max(200, width - _canvas.Padding.Left - _canvas.Padding.Right);
        var height = Math.Round(inner / _aspect);
        var wide = inner;

        if (height > ShellMetrics.LayoutEditor.MaxCanvasHeight)
        {
            height = ShellMetrics.LayoutEditor.MaxCanvasHeight;
            wide = Math.Round(height * _aspect);
        }

        // Panes just drawn have no width yet (NaN), which no difference is greater than.
        if (_canvas.Child is FrameworkElement child && !(Math.Abs(child.Height - height) <= 0.5 && Math.Abs(child.Width - wide) <= 0.5))
        {
            child.Height = height;
            child.Width = wide;
            child.HorizontalAlignment = HorizontalAlignment.Center;
        }
    }

    private static string Fingerprint(LayoutNode node) => node.Kind == LayoutNodeKind.Split
        ? $"S{node.Id}:{node.Direction}:{node.Ratio:0.####}({(node.A is null ? "-" : Fingerprint(node.A))},{(node.B is null ? "-" : Fingerprint(node.B))})"
        : $"P{node.Id}:{node.Assignment?.Source}:{node.Assignment?.Target}:{node.Assignment?.Label}";

    private FrameworkElement Build(LayoutNode node, bool single, string chosen)
    {
        if (node.Kind == LayoutNodeKind.Pane || node.A is null || node.B is null)
        {
            return BuildPane(node, single, node.Id == chosen);
        }

        var grid = new Grid();
        var vertical = node.Direction == SplitDirection.Vertical;
        var ratio = LayoutTree.ClampRatio(node.Ratio);

        var first = new GridLength(ratio, GridUnitType.Star);
        var second = new GridLength(1 - ratio, GridUnitType.Star);

        if (vertical)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = first });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(DividerSize) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = second });
        }
        else
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = first });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(DividerSize) });
            grid.RowDefinitions.Add(new RowDefinition { Height = second });
        }

        var a = Build(node.A, single: false, chosen);
        var b = Build(node.B, single: false, chosen);
        var divider = BuildDivider(node, grid, vertical);

        Place(a, 0, vertical);
        Place(divider, 1, vertical);
        Place(b, 2, vertical);

        grid.Children.Add(a);
        grid.Children.Add(divider);
        grid.Children.Add(b);
        return grid;
    }

    private static void Place(FrameworkElement element, int index, bool vertical)
    {
        if (vertical)
        {
            Grid.SetColumn(element, index);
        }
        else
        {
            Grid.SetRow(element, index);
        }
    }

    /// <summary>
    /// [S-1412] A divider: drags to set the split's share (held to 5–95 %), live while dragging and
    /// saved once on release.
    /// </summary>
    private FrameworkElement BuildDivider(LayoutNode split, Grid grid, bool vertical)
    {
        var grip = new FontIcon
        {
            Glyph = vertical ? Glyphs.GripperVertical : Glyphs.GripperHorizontal,
            FontSize = ShellMetrics.LayoutEditor.Grip,
            Foreground = Family.Brush(ColourRole.TextTertiary),
        };

        var divider = new Border
        {
            Background = ThemeBrush.Of("SubtleFillColorTransparentBrush", Colors.Transparent),
            CornerRadius = Family.Radius,
            Child = grip,
        };

        ToolTipService.SetToolTip(divider, Str.LayoutEditor_DragResize.Text());
        var dragging = false;
        var ratio = LayoutTree.ClampRatio(split.Ratio);

        divider.PointerEntered += (_, _) => divider.Background = ThemeBrush.Of("SubtleFillColorSecondaryBrush", Colors.Gray);
        divider.PointerExited += (_, _) =>
        {
            if (!dragging)
            {
                divider.Background = ThemeBrush.Of("SubtleFillColorTransparentBrush", Colors.Transparent);
            }
        };

        divider.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(divider).Properties.IsLeftButtonPressed && divider.CapturePointer(e.Pointer))
            {
                dragging = true;
                e.Handled = true;
            }
        };

        divider.PointerMoved += (_, e) =>
        {
            if (!dragging)
            {
                return;
            }

            var point = e.GetCurrentPoint(grid).Position;
            var total = (vertical ? grid.ActualWidth : grid.ActualHeight) - DividerSize;

            if (total <= 0)
            {
                return;
            }

            ratio = LayoutTree.ClampRatio(((vertical ? point.X : point.Y) - DividerSize / 2) / total);

            if (vertical)
            {
                grid.ColumnDefinitions[0].Width = new GridLength(ratio, GridUnitType.Star);
                grid.ColumnDefinitions[2].Width = new GridLength(1 - ratio, GridUnitType.Star);
            }
            else
            {
                grid.RowDefinitions[0].Height = new GridLength(ratio, GridUnitType.Star);
                grid.RowDefinitions[2].Height = new GridLength(1 - ratio, GridUnitType.Star);
            }

            e.Handled = true;
        };

        void Release()
        {
            if (!dragging)
            {
                return;
            }

            dragging = false;
            divider.ReleasePointerCaptures();
            divider.Background = ThemeBrush.Of("SubtleFillColorTransparentBrush", Colors.Transparent);
            var id = split.Id;
            _edit(root => LayoutTree.SetRatio(root, id, ratio) ? root : null);
        }

        divider.PointerReleased += (_, _) => Release();
        divider.PointerCaptureLost += (_, _) => Release();

        return divider;
    }

    /// <summary>
    /// [S-1413] One pane: the whole of it chooses it (ringed in the accent while it is the chosen one), its icon and name in its
    /// middle, and at its top right split and remove.
    /// </summary>
    private Border BuildPane(LayoutNode pane, bool single, bool chosen)
    {
        var tools = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(FamilySpace.S1),
            Spacing = FamilySpace.S1,
        };
        void Tool(string key, string glyph, string words, Func<LayoutNode, LayoutNode?> change)
            => tools.Children.Add(RowFrame.IconButton("pane/" + pane.Id, new PageTool(key, glyph, words, null, () => { }), () => _edit(change)));

        Tool("beside", Glyphs.SplitSideBySide, Str.LayoutEditor_SplitVertical.Text(), root => Split(root, pane.Id, SplitDirection.Vertical));
        Tool("stacked", Glyphs.SplitStacked, Str.LayoutEditor_SplitHorizontal.Text(), root => Split(root, pane.Id, SplitDirection.Horizontal));
        if (!single)
        {
            Tool("remove", Glyphs.Dismiss, Str.LayoutEditor_RemovePane.Text(), root => LayoutTree.Remove(root, pane.Id).Root);
        }

        var title = AppLayoutPane.Title(pane);
        var button = RowFrame.Plain(new ToggleButton
        {
            Content = Middle(pane.Assignment, title),
            IsChecked = chosen,
            Tag = $"pane/{pane.Id}#head",
        });
        button.VerticalAlignment = VerticalAlignment.Stretch;
        AutomationProperties.SetName(button, title);
        button.Click += (_, _) =>
        {
            // One pane is always the chosen one: a click on it again leaves it so.
            button.IsChecked = true;
            _choose(pane.Id);
        };

        return new Border
        {
            Child = new Grid { Children = { button, tools } },
            CornerRadius = new CornerRadius(ShellMetrics.OverlayRadius),
            BorderThickness = new Thickness(chosen ? ShellMetrics.LayoutEditor.ChosenRing : FamilyShape.Hairline),
            BorderBrush = chosen ? Family.Brush(ColourRole.Accent) : ShellBrush.Of(ShellRole.CardStroke),
            Background = pane.Assignment is null ? Family.Brush(ColourRole.Subtle) : ShellBrush.Of(ShellRole.Layer),
        };
    }

    private static LayoutNode? Split(LayoutNode root, string paneId, SplitDirection direction)
    {
        var (next, changed) = LayoutTree.Split(root, paneId, direction);

        if (!changed)
        {
            Log.Info(Scope, "a pane at the nesting limit was not split");
        }

        return changed ? next : null;
    }

    /// <summary>What a pane opens, in its middle: the icon over the name; an empty pane says that something is to be chosen.</summary>
    private static StackPanel Middle(LayoutAssignment? assignment, string title)
    {
        var name = Fluent.Text(assignment is null ? FamilyType.Body : FamilyType.BodyStrong, assignment is null ? "TextFillColorSecondaryBrush" : "TextFillColorPrimaryBrush");
        name.Text = title;
        name.TextAlignment = TextAlignment.Center;
        var stack = new StackPanel { Spacing = FamilySpace.S1, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(FamilySpace.S3, 0, FamilySpace.S3, 0) };
        if (assignment is null)
        {
            name.TextWrapping = TextWrapping.WrapWholeWords;
            stack.Children.Add(name);
            return stack;
        }

        var glyph = Fluent.Icon(AppLayoutPane.KindGlyph(assignment.Source), "TextFillColorSecondaryBrush", ShellMetrics.LayoutEditor.PaneGlyph);
        var image = new Image { Width = FamilyShape.IconLarge, Height = FamilyShape.IconLarge, Visibility = Visibility.Collapsed };
        stack.Children.Add(new Grid { Width = FamilyShape.IconLarge, Height = FamilyShape.IconLarge, HorizontalAlignment = HorizontalAlignment.Center, Children = { glyph, image } });
        stack.Children.Add(name);
        if (assignment.Source != LayoutSource.Url && LaunchTargets.Classify(assignment.Target) is { Kind: LaunchKind.LocalPath } local
            && LaunchTargets.MayProbe(local))
        {
            _ = LoadIconAsync(local.Value, image, glyph);
        }

        return stack;
    }

    private static async Task LoadIconAsync(string path, Image image, FontIcon glyph)
    {
        try
        {
            if (await AppIcons.GetAsync(path, 64, AppIcons.ThemeOf(image)).ConfigureAwait(true) is { } source)
            {
                image.Source = source;
                image.Visibility = Visibility.Visible;
                glyph.Visibility = Visibility.Collapsed;
            }
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "could not load a pane's icon", ex);
        }
    }
}
