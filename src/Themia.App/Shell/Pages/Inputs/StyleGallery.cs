using System.Text.Json;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Storage;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>
/// [S-2380] What the Layout tab's pictures are drawn on: the display's size (the cards are sized on its grid) and the design as
/// it stands (the cards are drawn in it). Null on a page built without a display (a test's): the looks are named, not pictured.
/// </summary>
internal sealed record StyleGround(ScreenMetrics Metrics, Func<DesignState> Design);

/// <summary>
/// [S-2378] [S-2380] The Layout tab's pictures (owner, 2026-12-11, WR-74: "should show a preview of how the style would look for
/// the specific widget"): every look the widget offers as a real card of it (<see cref="WidgetCard"/> on a
/// <see cref="PreviewCardHost"/>, its sample shown by <see cref="SampleCards"/>, the sample PC's readings through its own
/// <see cref="SampleWorld"/>), each at its look's natural size on the display's grid, scaled down as one into a fixed cell
/// (never up, never stretched), its name under it, the look held with the accent's rim. A cell is a button: a click, Enter or
/// Space picks the look through its option's row (bound late, [S-2361]: the newest model's write), the arrows move between
/// cells. Built when the tab is drawn, gone (cards detached, samples and ticker disposed) when it is not ([S-2380], the page's
/// <c>DropUndrawnPreview</c>). The cards never tick once their samples show, take no pointer or keys, and write nothing.
/// </summary>
internal sealed partial class StyleGallery : StackPanel, IPagePreview
{
    private const string Scope = "style-gallery";

    private readonly StyleGround? _ground;
    private readonly Services.Ticker? _ticker;
    private readonly SampleWorld? _samples;
    private readonly List<Cell> _cells = [];
    private PageRow _row;
    private bool _disposed;

    public StyleGallery(PageRow row, StyleGround? ground)
    {
        _row = row ?? throw new ArgumentNullException(nameof(row));
        _ground = ground;
        Spacing = P.StyleGap;
        XYFocusKeyboardNavigation = XYFocusKeyboardNavigationMode.Enabled;
        TabFocusNavigation = KeyboardNavigationMode.Once;
        AutomationProperties.SetName(this, row.Text);
        if (ground is not null)
        {
            var dispatcher = DispatcherQueue.GetForCurrentThread() ?? throw new InvalidOperationException("the style pictures are built on the UI thread");
            _ticker = new Services.Ticker(dispatcher);
            _samples = new SampleWorld(_ticker, dispatcher);
        }

        Build();
    }

    /// <summary>[S-24106] A look was picked: the dropdown the pictures stand in shuts.</summary>
    public event Action? Picked;

    /// <summary>The pictured cards, in the looks' order (a render's measure).</summary>
    internal IReadOnlyList<WidgetCard> Cards => [.. _cells.Select(c => c.Card).OfType<WidgetCard>()];

    public void Refresh() => Show(_row);

    /// <summary>
    /// [S-2380] The newest row: the same looks have their marks and words said again and a card drawn anew only where its widget
    /// changed (another setting of it); other looks build the cells again.
    /// </summary>
    public void Show(PageRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (_disposed)
        {
            return;
        }

        var keys = Looks(row).Select(l => l.Key);
        var same = keys.SequenceEqual(_cells.Select(c => c.Key), StringComparer.Ordinal);
        _row = row;
        if (!same)
        {
            Build();
            return;
        }

        var looks = Looks(row);
        var fresh = new List<WidgetCard>();
        for (var i = 0; i < _cells.Count; i++)
        {
            var cell = _cells[i];
            var signature = Signature(looks[i].Widget);
            if (!string.Equals(signature, cell.Signature, StringComparison.Ordinal))
            {
                Picture(cell, looks[i].Widget, signature);
                if (cell.Card is { } card)
                {
                    fresh.Add(card);
                }
            }

            Mark(cell, Option(row, cell.Key));
        }

        ShowSamples(fresh);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Clear();
        _samples?.Dispose();
        _ticker?.Dispose();
    }

    private static IReadOnlyList<StyleLook> Looks(PageRow row) => row.Looks ?? [];

    /// <summary>The option row of <paramref name="key"/>: its words, whether it holds and what a pick does.</summary>
    private static PageRow? Option(PageRow row, string key) => row.Rows?.FirstOrDefault(r => string.Equals(r.Key, key, StringComparison.Ordinal));

    /// <summary>The cells made again for the row's looks: a fixed cell each, two to a line, a short line's gap at its end.</summary>
    private void Build()
    {
        Clear();
        var looks = Looks(_row);
        StackPanel? line = null;
        var fresh = new List<WidgetCard>();
        for (var i = 0; i < looks.Count; i++)
        {
            if (i % P.StyleColumns == 0)
            {
                line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = P.StyleGap };
                Children.Add(line);
            }

            var cell = MakeCell(looks[i].Key);
            Picture(cell, looks[i].Widget, Signature(looks[i].Widget));
            Mark(cell, Option(_row, cell.Key));
            line!.Children.Add(cell.Button);
            _cells.Add(cell);
            if (cell.Card is { } card)
            {
                fresh.Add(card);
            }
        }

        ShowSamples(fresh);
    }

    /// <summary>A look's cell: Windows' secondary card fill and stroke, the picture's box, its name, the held look's rim over all.</summary>
    private Cell MakeCell(string key)
    {
        var picture = new Border
        {
            Height = P.StylePicture,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsHitTestVisible = false,
        };
        AutomationProperties.SetAccessibilityView(picture, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);
        var name = Fluent.Text(FamilyType.Body);
        name.HorizontalAlignment = HorizontalAlignment.Center;
        name.VerticalAlignment = VerticalAlignment.Center;
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        name.TextWrapping = TextWrapping.NoWrap;
        name.MaxLines = 1;
        var nameLine = new Border { Height = P.StyleName, Child = name, Margin = new Thickness(0, P.StyleGap, 0, 0) };
        var rim = new Border
        {
            BorderBrush = Family.Brush(ColourRole.Accent),
            BorderThickness = new Thickness(P.StyleRim),
            CornerRadius = new CornerRadius(P.CardRadius),
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed,
        };
        var body = new StackPanel { Padding = new Thickness(P.StylePad), Children = { picture, nameLine } };
        var button = new Button
        {
            Width = P.StyleCell,
            Height = P.StyleCellHeight,
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            CornerRadius = new CornerRadius(P.CardRadius),
            BorderThickness = new Thickness(FamilyShape.Hairline),
            Content = new Grid { Children = { body, rim } },
            Tag = key + "#look",
        };
        Ground(button);
        var cell = new Cell(key, button, picture, name, rim);
        button.Click += (_, _) => Pick(cell);
        return cell;
    }

    /// <summary>The cell's ground, Windows' card's: its fill at rest, the control fills under the pointer and pressed, the card's stroke.</summary>
    private static void Ground(Button button)
    {
        button.Resources["ButtonBackground"] = ShellBrush.Of(ShellRole.CardSecondary);
        button.Resources["ButtonBackgroundPointerOver"] = ShellBrush.Of(ShellRole.ControlHover);
        button.Resources["ButtonBackgroundPressed"] = ShellBrush.Of(ShellRole.ControlHover);
        var rim = "Button" + nameof(Control.BorderBrush);
        button.Resources[rim] = ShellBrush.Of(ShellRole.CardStroke);
        button.Resources[rim + "PointerOver"] = ShellBrush.Of(ShellRole.CardStroke);
        button.Resources[rim + "Pressed"] = ShellBrush.Of(ShellRole.CardStroke);
    }

    /// <summary>A look picked: its option's row runs (the newest model's, bound late); the one held already changes nothing.</summary>
    private void Pick(Cell cell)
    {
        if (Option(_row, cell.Key) is { Holds: false, Run: { } run })
        {
            run();
        }

        Picked?.Invoke();
    }

    /// <summary>The look's words and whether it holds: the accent's rim round the cell, its name strong.</summary>
    private static void Mark(Cell cell, PageRow? option)
    {
        var holds = option?.Holds == true;
        cell.Name.Text = option?.Text ?? string.Empty;
        cell.Name.FontWeight = holds ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal;
        cell.Rim.Visibility = holds ? Visibility.Visible : Visibility.Collapsed;
        AutomationProperties.SetName(cell.Button, cell.Name.Text);
        AutomationProperties.SetItemStatus(cell.Button, holds ? "selected" : string.Empty);
    }

    /// <summary>
    /// The look's card in the cell's box: at its natural size on the display's grid (<see cref="SizeFit"/>, whole cells as on
    /// the desktop), scaled down as one to fit the box and centred in it (<see cref="Viewbox"/>, down only).
    /// </summary>
    private void Picture(Cell cell, WidgetInstance widget, string signature)
    {
        Let(cell);
        cell.Signature = signature;
        if (_ground is not { } ground || _ticker is null)
        {
            return;
        }

        try
        {
            var metrics = ground.Metrics;
            var sizing = SizeFit.Of(widget);
            var natural = new FracRect(0, 0, sizing.Natural.Width / metrics.Width, sizing.Natural.Height / metrics.Height);
            var rect = SizeFit.Shown(natural, SizeFit.Limits(sizing, metrics, 1), metrics) with { X = 0, Y = 0 };
            widget.Rect = rect;
            var box = GridGeometry.PaintedCell(rect, metrics, 1);
            var host = new PreviewCardHost(_ticker) { Metrics = metrics, Design = ground.Design(), Samples = _samples };
            var card = new WidgetCard(host, widget) { Width = box.Width, Height = box.Height, IsHitTestVisible = false };
            card.SetLiveRect(rect);
            card.ApplyEditMode(false);
            card.ApplyDesign();
            WidgetCard.Join([card], metrics, 1, editMode: false, _ => 0);
            cell.Card = card;
            cell.Picture.Child = new Viewbox
            {
                Stretch = Stretch.Uniform,
                StretchDirection = StretchDirection.DownOnly,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = card,
            };
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, $"the {widget.Kind} card of the look '{cell.Key}' could not be built; its cell shows its name alone", ex);
        }
    }

    /// <summary>
    /// The new cards' samples shown, then the ticker held: a picture is still ([S-2380]: it never animates), and nothing in it
    /// takes the keyboard from the cells.
    /// </summary>
    private void ShowSamples(List<WidgetCard> cards)
    {
        if (cards.Count == 0 || _ticker is null)
        {
            return;
        }

        _ticker.SetPaused(false);
        _ = Settle(cards);
    }

    private async Task Settle(List<WidgetCard> cards)
    {
        try
        {
            await SampleCards.ShowAsync(cards, () => _disposed, Scope).ConfigureAwait(true);
        }
        finally
        {
            if (!_disposed)
            {
                _ticker?.SetPaused(true);
                foreach (var card in cards)
                {
                    Untabbed(card);
                }
            }
        }
    }

    /// <summary>Every control inside a picture out of the Tab order: the cells are what the keys move between.</summary>
    private static void Untabbed(DependencyObject element)
    {
        if (element is Control control)
        {
            control.IsTabStop = false;
        }

        for (var i = VisualTreeHelper.GetChildrenCount(element) - 1; i >= 0; i--)
        {
            Untabbed(VisualTreeHelper.GetChild(element, i));
        }
    }

    /// <summary>What a look's widget draws, as a key: the same key draws the same card.</summary>
    private static string Signature(WidgetInstance widget) => JsonSerializer.Serialize(widget, StateJson.WidgetInstance);

    private static void Let(Cell cell)
    {
        if (cell.Card is { } card)
        {
            card.Detach();
            cell.Card = null;
        }

        cell.Picture.Child = null;
    }

    private void Clear()
    {
        foreach (var cell in _cells)
        {
            Let(cell);
        }

        _cells.Clear();
        Children.Clear();
    }

    /// <summary>One look's cell and what it shows now.</summary>
    private sealed class Cell(string key, Button button, Border picture, TextBlock name, Border rim)
    {
        public string Key { get; } = key;

        public Button Button { get; } = button;

        public Border Picture { get; } = picture;

        public TextBlock Name { get; } = name;

        public Border Rim { get; } = rim;

        public WidgetCard? Card { get; set; }

        public string Signature { get; set; } = string.Empty;
    }
}
