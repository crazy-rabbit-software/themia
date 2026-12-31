using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Shell;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell;

/// <summary>
/// [S-24391] [S-24392] Add-view mode's bar at the bottom of the display, in the edit bar's look: the views in one row, each a small
/// picture (<see cref="ViewPictures"/>) over its name, scrolled sideways where they do not fit, then Add and Cancel, always in sight.
/// It only draws and says what was pressed; the surface owns the mode.
/// </summary>
internal sealed partial class AddViewBar : Grid
{
    /// <summary>A picture's width, a small desktop of 16:9.</summary>
    private const double PictureWidth = 144;

    private const double PictureHeight = 81;

    /// <summary>The room under the names for the scroll bar, where there is one.</summary>
    private const double ScrollRoom = Fluent.Space3;

    /// <summary>How far a notch of the wheel scrolls: one view.</summary>
    private const double Notch = PictureWidth + (2 * Fluent.Space1) + Fluent.Space1;

    private readonly AddViewMode _mode;
    private readonly List<Button> _tiles = [];
    private readonly List<Border> _rings = [];
    private readonly List<(string Id, Action<ImageSource> Ready)> _pictures = [];
    private readonly ViewPictures _drawn;
    private readonly StackPanel _row = new() { Orientation = Orientation.Horizontal, Spacing = Fluent.Space1 };
    private readonly ScrollViewer _scroll;
    private readonly Button _add;
    private readonly Button _cancel;
    private readonly TranslateTransform _slide = new();

    /// <param name="mode">Which views, and the one chosen.</param>
    /// <param name="desk">The display's wallpaper, under the pictures.</param>
    /// <param name="choose">A view was clicked, by its place.</param>
    /// <param name="add">Add was pressed.</param>
    /// <param name="cancel">Cancel was pressed.</param>
    public AddViewBar(AddViewMode mode, Backdrop? desk, Action<int> choose, Action add, Action cancel)
    {
        ArgumentNullException.ThrowIfNull(mode);
        _mode = mode;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Bottom;
        RenderTransform = _slide;

        // The views stand here while their pictures are drawn: laid out, never seen.
        var stage = new Canvas { IsHitTestVisible = false, Clip = new RectangleGeometry() };
        Children.Add(stage);
        _drawn = new ViewPictures(stage, desk);

        for (var i = 0; i < mode.Tiles.Count; i++)
        {
            var at = i;
            _row.Children.Add(Tile(mode.Tiles[i], () => choose(at)));
        }

        _scroll = new ScrollViewer
        {
            Content = _row,
            HorizontalScrollMode = ScrollMode.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollMode = ScrollMode.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            IsTabStop = false,
        };
        _row.PointerWheelChanged += OnWheel;
        _scroll.SizeChanged += (_, _) => Room();
        _row.SizeChanged += (_, _) => Room();

        _add = Command(Str.Common_Add.Text(), "AccentButtonStyle", add);
        _cancel = Command(Str.Common_Cancel.Text(), "SubtleButtonStyle", cancel);
        var commands = new StackPanel
        {
            Spacing = Fluent.Space2,
            VerticalAlignment = VerticalAlignment.Center,
            MinWidth = ShellMetrics.Bar.DoneLeast,
            Margin = new Thickness(Fluent.Space3, 0, Fluent.Space1, 0),
            Children = { _add, _cancel },
        };

        var inside = new Grid { ColumnDefinitions = { new ColumnDefinition(), new ColumnDefinition { Width = GridLength.Auto } }, Children = { _scroll, commands } };
        SetColumn(commands, 1);
        var frame = new Border { Child = inside, Padding = new Thickness(ShellMetrics.Bar.Pad) };
        var rim = new MeltedRim(frame, new Themia.Core.Widgets.EdgeMelt(Left: false, Top: false, Right: false, Bottom: true));
        Children.Add(frame);
        Children.Add(rim);
        UiLanguage.ApplyFlow(this);

        // A press on the bar's ground is the bar's.
        frame.PointerPressed += (_, e) => e.Handled = true;
        Loaded += (_, _) => Reveal(glide: false);
        ShowChosen();
        Stand(0);
    }

    /// <summary>Whether Add or Cancel has the keyboard: Enter and Space are theirs then.</summary>
    public bool CommandFocused
        => XamlRoot is { } root && FocusManager.GetFocusedElement(root) is { } focused && (ReferenceEquals(focused, _add) || ReferenceEquals(focused, _cancel));

    /// <summary>Draw the pictures that are missing, once the view shown is built; asked again after <see cref="Rest"/> it goes on.</summary>
    public void Draw() => _ = _drawn.ShowAsync(_pictures, PictureWidth);

    /// <summary>No picture is drawn from now on: a view is being built, or the bar goes.</summary>
    public void Rest() => _drawn.Stop();

    /// <summary>The bar at strength <paramref name="strength"/>: below the screen's foot at 0, in its place at 1, as the edit bar goes and comes at the top.</summary>
    public void Stand(double strength)
    {
        Opacity = strength;
        _slide.Y = -EditChrome.Lift(strength, (ActualHeight > 0 ? ActualHeight : ShellMetrics.Bar.Height) + ShellMetrics.Bar.Side);
    }

    /// <summary>[S-852] [S-24882] On the foot of <paramref name="work"/>, the display's own work area, on a display of <paramref name="metrics"/>.</summary>
    public void Place(DipRect work, ScreenMetrics metrics)
    {
        Margin = new Thickness(
            work.X + ShellMetrics.Bar.Side,
            0,
            Math.Max(0, metrics.Display.Width - (work.X + work.Width)) + ShellMetrics.Bar.Side,
            Math.Max(0, metrics.Display.Height - (work.Y + work.Height)));
    }

    /// <summary>The view chosen now wears the ring and is scrolled into sight; <paramref name="focus"/>: it takes the keyboard too.</summary>
    public void ShowChosen(FocusState? focus = null)
    {
        for (var i = 0; i < _tiles.Count; i++)
        {
            var chosen = i == _mode.Index;
            _rings[i].Visibility = chosen ? Visibility.Visible : Visibility.Collapsed;

            // One stop of the Tab key for the row: the arrows go through it.
            _tiles[i].IsTabStop = chosen;
            AutomationProperties.SetItemStatus(_tiles[i], chosen ? Str.ViewTemplates_Chosen.Text() : string.Empty);
        }

        if (focus is { } state)
        {
            _ = _tiles[_mode.Index].Focus(state); // ignore: a bar not laid out yet takes it as it loads
        }

        Reveal(glide: true);
    }

    private void Reveal(bool glide)
    {
        if (!IsLoaded)
        {
            return;
        }

        var step = PictureWidth + (2 * Fluent.Space1) + _row.Spacing;
        var middle = (_mode.Index * step) + ((step - _row.Spacing) / 2);
        _ = _scroll.ChangeView(middle - (_scroll.ViewportWidth / 2), null, null, !glide || !Motion.SystemMotion.AnimationsEnabled); // ignore: nothing to scroll
    }

    private void Room()
    {
        var scrolls = _row.ActualWidth - _scroll.ActualWidth > 0.5;
        _row.Margin = new Thickness(0, 0, 0, scrolls ? ScrollRoom : 0);
    }

    private void OnWheel(object sender, PointerRoutedEventArgs e)
    {
        var turned = e.GetCurrentPoint(_row).Properties;
        var notches = turned.MouseWheelDelta / 120.0 * (turned.IsHorizontalMouseWheel ? 1 : -1);
        _ = _scroll.ChangeView(_scroll.HorizontalOffset + (notches * Notch), null, null); // ignore: at an end already
        e.Handled = true;
    }

    private Button Tile(AddViewTile tile, Action choose)
    {
        var picture = new Border
        {
            Width = PictureWidth,
            Height = PictureHeight,
            Background = ShellBrush.Of(ShellRole.CardSecondary),
            BorderBrush = ShellBrush.Of(ShellRole.CardStroke),
            BorderThickness = new Thickness(FamilyShape.Hairline),
            CornerRadius = new CornerRadius(ShellMetrics.Page.CardRadius),
            Child = new FontIcon { Glyph = tile.Glyph, FontSize = Fluent.IconSize, Foreground = Family.Brush(ColourRole.TextSecondary) },
        };
        _pictures.Add((tile.Id, image =>
        {
            picture.Child = null;
            picture.Background = new ImageBrush { ImageSource = image, Stretch = Stretch.UniformToFill };
#if DEBUG
            _ = _shown.Add(tile.Id);
#endif
        }));

        var ring = new Border
        {
            Margin = new Thickness(-RingWidth),
            BorderBrush = Family.Brush(ColourRole.Accent),
            BorderThickness = new Thickness(RingWidth),
            CornerRadius = new CornerRadius(ShellMetrics.Page.CardRadius + RingWidth),
            IsHitTestVisible = false,
        };
        _rings.Add(ring);

        var name = Fluent.Text(FamilyType.Body, "TextFillColorPrimaryBrush");
        name.Text = tile.Name;
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        name.HorizontalAlignment = HorizontalAlignment.Center;
        name.MaxWidth = PictureWidth;
        var button = new Button
        {
            Content = new StackPanel { Spacing = Fluent.Space1, Children = { new Grid { Children = { picture, ring } }, name } },
            Padding = new Thickness(Fluent.Space1),
        };
        Fluent.ApplyStyle(button, "SubtleButtonStyle");
        AutomationProperties.SetName(button, tile.Name);
        AutomationProperties.SetHelpText(button, tile.About);
        ToolTipService.SetToolTip(button, tile.About);
        button.Click += (_, _) => RowFrame.Do(choose);
        _tiles.Add(button);
        return button;
    }

    /// <summary>The chosen view's ring, round its picture.</summary>
    private const double RingWidth = 2;

    private static Button Command(string words, string style, Action run)
    {
        var button = new Button
        {
            Content = words,
            Height = ShellMetrics.Bar.Control,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Padding = new Thickness(Fluent.Space3, 0, Fluent.Space3, 0),
        };
        Fluent.ApplyStyle(button, style);
        button.Click += (_, _) => RowFrame.Do(run);
        return button;
    }

#if DEBUG
    private readonly HashSet<string> _shown = [];

    /// <summary>Debug checks: how many views show their picture, of all.</summary>
    internal (int Drawn, int All) DebugDrawn => (_shown.Count, _pictures.Count);

    internal ScrollViewer DebugScroll => _scroll;

    internal (Button Add, Button Cancel) DebugCommands => (_add, _cancel);

    internal IReadOnlyList<Button> DebugTiles => _tiles;
#endif
}
