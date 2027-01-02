using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Bases.Head;

/// <summary>[S-25057] One tab of a title bar: what it is asked by, its words, the icon picked for it, its colour (#RRGGBB) and, while the bar searches, how many of its items the search finds.</summary>
public sealed record HeadTab(string Id, string Title, string Icon, string? Colour, bool Shown, int? Found = null);

/// <summary>
/// [S-25057] The tabs in a title bar, in the title's place: the shown one in the title's type, the others in the body's, each marked at the bar's
/// edge, in its own colour where it has one. Which stand and how wide is <see cref="HeadTabFit"/>'s; the button after them lists them all.
/// To a screen reader it is a tab list ([S-25061]). It decides nothing: what a click or a drag asks for it hands on.
/// </summary>
public sealed partial class HeadTabs : Panel
{
    private readonly List<HeadTabItem> _items = [];
    private readonly Border _more;

    /// <summary>[S-25054] Where a tab let go now would stand.</summary>
    private readonly Border _gap = new() { Width = FamilyShape.Stroke, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    private HeadTabLine _line = new(0, [], false);
    private int? _gapAt;
    private bool _dragging;
    private (string Id, Point At)? _pressed;

    /// <param name="list">What the button after the tabs says: "All tabs".</param>
    public HeadTabs(Func<string> list)
    {
        ArgumentNullException.ThrowIfNull(list);
        _list = list;
        _more = ToolLine.Button(Glyphs.More, list(), OpenList);
        _more.Margin = default;
        _gap.Background = Family.Brush(ColourRole.Accent);
        Children.Add(_more);
        Children.Add(_gap);
        Background = Family.Brush(ColourRole.Clear);
        PointerMoved += OnMoved;
        PointerReleased += (_, e) => LetGo(e, moved: true);
        PointerCaptureLost += (_, e) => LetGo(e, moved: false);
    }

    private readonly Func<string> _list;

    /// <summary>A tab that is not shown was clicked, or chosen from the list.</summary>
    public Action<string>? Picked { get; set; }

    /// <summary>[S-25054] A tab was dragged to another place among them. Null: they are not dragged.</summary>
    public Action<string, int>? Moved { get; set; }

    /// <summary>A right-click on a tab, at a point of this line.</summary>
    public Action<string, Point>? Menu { get; set; }

    /// <summary>Whether clicks act now (never in edit mode or a picture, where the card has them).</summary>
    public Func<bool> Acts { get; set; } = static () => true;

    /// <summary>The tabs as they stand now.</summary>
    public IReadOnlyList<HeadTab> Tabs { get; private set; } = [];

    /// <summary>[S-25057] The bar stands at the card's foot: the marks are on its upper edge.</summary>
    public bool AtFoot
    {
        set => _items.ForEach(i => i.AtFoot = _atFoot = value);
    }

    private bool _atFoot;

    /// <summary>[S-25066] The names as the title is dressed: its own font and colour, or null for the card's and the theme's.</summary>
    internal TitleDress Look { get; private set; } = TitleDress.Plain;

    internal void Dress(TitleDress look)
    {
        if (Look != look)
        {
            Look = look;
            _items.ForEach(i => i.Dress());
            InvalidateMeasure();
        }
    }

    /// <summary>Show <paramref name="tabs"/>. A tab that stays keeps its element, so a click that shows it can become the double-click that renames it.</summary>
    public void Show(IReadOnlyList<HeadTab> tabs)
    {
        ArgumentNullException.ThrowIfNull(tabs);
        if (Tabs.SequenceEqual(tabs))
        {
            return;
        }

        Tabs = tabs;
        var old = _items.ToDictionary(i => i.Tab.Id, StringComparer.Ordinal);
        _items.Clear();
        foreach (var tab in tabs)
        {
            if (!old.Remove(tab.Id, out var item))
            {
                item = new HeadTabItem(this, tab) { AtFoot = _atFoot };
                item.Dress();
                item.Tapped += OnTapped;
                item.PointerPressed += OnPressed;
                item.RightTapped += OnRightTapped;
                Children.Insert(0, item);
            }

            item.Show(tab, tabs.Count, _items.Count);
            _items.Add(item);
        }

        foreach (var gone in old.Values)
        {
            Children.Remove(gone);
        }

        InvalidateMeasure();
    }

    /// <summary>The words again in the language now current.</summary>
    public void Relabel() => ToolLine.Retip(_more, _list());

    /// <summary>What the line of them takes with room to spare.</summary>
    public double Natural => Widths().Sum(w => Math.Min(w, HeadTabFit.Most));

    /// <summary>What they take of <paramref name="room"/>.</summary>
    public double Needed(double room) => Line(room).Width;

    private double[] Widths() => [.. _items.Select(i => i.Natural)];

    private HeadTabLine Line(double room) => HeadTabFit.Of(Widths(), Math.Max(0, _items.FindIndex(i => i.Tab.Shown)), room);

    // ---- what the host asks ([S-25058]) ------------------------------------------------------------

    /// <summary>The tab at <paramref name="at"/> of this line, or null.</summary>
    public HeadTab? At(Point at)
    {
        if (at.Y < 0 || at.Y > ActualHeight || at.X < 0)
        {
            return null;
        }

        var x = 0.0;
        for (var i = 0; i < _line.Widths.Count; i++)
        {
            if (at.X < x + _line.Widths[i])
            {
                return _items[_line.First + i].Tab;
            }

            x += _line.Widths[i];
        }

        return null;
    }

    /// <summary>[S-25054] Where among the tabs something let go at <paramref name="at"/> stands.</summary>
    public int Gap(Point at) => HeadTabFit.Gap(_line, at.X);

    /// <summary>[S-25054] Mark the place <paramref name="index"/> among the tabs; null: none.</summary>
    public void MarkGap(int? index)
    {
        if (_gapAt != index)
        {
            _gapAt = index;
            _gap.Visibility = index is null ? Visibility.Collapsed : Visibility.Visible;
            InvalidateArrange();
        }
    }

    /// <summary>[S-25058] Light the tab <paramref name="id"/> as what takes a drop; null: none.</summary>
    public void Light(string? id) => _items.ForEach(i => i.Lit = id is not null && string.Equals(i.Tab.Id, id, StringComparison.Ordinal));

    /// <summary>The list of them all, the shown one checked, under the button after them.</summary>
    public void OpenList()
        => ItemMenu.Open(_more, [.. Tabs.Select(tab => new ItemMenuEntry(
            tab.Icon.Length > 0 ? tab.Icon : null, tab.Title, () => Pick(tab), Checked: tab.Shown, Detail: tab.Found is { } found ? LocaleFormat.Integer(found) : null))]);

    internal void Pick(HeadTab tab)
    {
        if (!tab.Shown)
        {
            Picked?.Invoke(tab.Id);
        }
    }

    // ---- the pointer -------------------------------------------------------------------------------

    /// <summary>A click on another tab shows it; one on the shown tab is the title bar's own.</summary>
    private void OnTapped(object sender, TappedRoutedEventArgs e)
    {
        if (Acts() && sender is HeadTabItem { Tab: { Shown: false } tab })
        {
            e.Handled = true;
            Pick(tab);
        }
    }

    private void OnRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (Menu is { } menu && Acts() && sender is HeadTabItem item)
        {
            e.Handled = true;
            menu(item.Tab.Id, e.GetPosition(this));
        }
    }

    private void OnPressed(object sender, PointerRoutedEventArgs e)
    {
        var at = e.GetCurrentPoint(this);
        _pressed = Moved is not null && Acts() && at.Properties.IsLeftButtonPressed && sender is HeadTabItem item ? (item.Tab.Id, at.Position) : null;
    }

    private void OnMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_pressed is not { } pressed)
        {
            return;
        }

        var at = e.GetCurrentPoint(this);
        if (!at.Properties.IsLeftButtonPressed)
        {
            _pressed = null;
            return;
        }

        if (!_dragging)
        {
            if (!PressGesture.Travelled(at.Position.X - pressed.At.X, at.Position.Y - pressed.At.Y) || !CapturePointer(e.Pointer))
            {
                return;
            }

            _dragging = true;
        }

        e.Handled = true;
        MarkGap(Gap(at.Position));
    }

    private void LetGo(PointerRoutedEventArgs e, bool moved)
    {
        var (pressed, dragged, to) = (_pressed, _dragging, _gapAt);
        (_pressed, _dragging) = (null, false);
        if (!dragged)
        {
            return;
        }

        e.Handled = true;
        MarkGap(null);
        ReleasePointerCaptures();
        if (moved && pressed is { } tab && to is { } gap)
        {
            Moved?.Invoke(tab.Id, Place(tab.Id, gap));
        }
    }

    /// <summary>[S-25054] The place the tab <paramref name="id"/> has once it stands at <paramref name="gap"/>: the gaps past its own are one fewer without it.</summary>
    public int Place(string id, int gap)
    {
        var from = _items.FindIndex(i => string.Equals(i.Tab.Id, id, StringComparison.Ordinal));
        return from >= 0 && gap > from ? gap - 1 : gap;
    }

    // ---- the line ----------------------------------------------------------------------------------

    protected override Size MeasureOverride(Size availableSize)
    {
        _line = Line(availableSize.Width);
        var height = double.IsFinite(availableSize.Height) ? availableSize.Height : HeadLayout.NaturalBand;
        for (var i = 0; i < _items.Count; i++)
        {
            _items[i].Measure(new Size(_line.Holds(i) ? _line.Widths[i - _line.First] : 0, height));
        }

        _more.Measure(new Size(HeadTabFit.Button, height));
        _gap.Measure(new Size(FamilyShape.Stroke, height));
        return new Size(_line.Width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var x = 0.0;
        var gapAt = 0.0;
        for (var i = 0; i < _items.Count; i++)
        {
            if (i == _gapAt)
            {
                gapAt = x;
            }

            // One that does not stand is off the card, still there for a screen reader to choose.
            var width = _line.Holds(i) ? _line.Widths[i - _line.First] : 0;
            _items[i].Opacity = width > 0 ? 1 : 0;
            _items[i].Arrange(new Rect(width > 0 ? x : 0, 0, width, finalSize.Height));
            x += width;
        }

        if (_gapAt >= _items.Count)
        {
            gapAt = x;
        }

        _more.Arrange(_line.More ? new Rect(x, Math.Max(0, (finalSize.Height - HeadTabFit.Button) / 2), HeadTabFit.Button, HeadTabFit.Button) : default);
        var inset = Math.Min(FamilySpace.S2, finalSize.Height / 4);
        _gap.Arrange(new Rect(Math.Clamp(gapAt - (FamilyShape.Stroke / 2), 0, Math.Max(0, finalSize.Width - FamilyShape.Stroke)), inset, FamilyShape.Stroke, Math.Max(0, finalSize.Height - (2 * inset))));
        return finalSize;
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new HeadTabsAutomationPeer(this);

    /// <summary>The button that lists them all.</summary>
    internal FrameworkElement ListButton => _more;

    /// <summary>What the list of them is called.</summary>
    internal string ListName => _list();

    internal IEnumerable<HeadTabItem> Items => _items;
}

/// <summary>[S-25057] One tab in the line: its icon and name, how many the search finds, and its mark at the bar's edge.</summary>
internal sealed partial class HeadTabItem : Grid
{
    private readonly TextBlock _name = Family.Text(FamilyType.Body);
    private readonly TextBlock _found = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly Border _mark = new() { Height = FamilyShape.Stroke, IsHitTestVisible = false };
    private ((string Title, bool Shown, string? Font, object? Type) Of, double Width)? _wide;
    private FontIcon? _icon;
    private bool _over;
    private bool _lit;

    public HeadTabItem(HeadTabs line, HeadTab tab)
    {
        Line = line;
        Tab = tab;
        Padding = new Thickness(FamilySpace.S2, 0, FamilySpace.S2, 0);
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Background = Family.Brush(ColourRole.Clear);
        _name.VerticalAlignment = VerticalAlignment.Center;
        Family.Name(_name);
        SetColumn(_name, 1);
        Children.Add(_name);
        _found.VerticalAlignment = VerticalAlignment.Center;
        _found.Margin = new Thickness(FamilySpace.S1, 0, 0, 0);
        SetColumn(_found, 2);
        Children.Add(_found);
        SetColumnSpan(_mark, 3);
        Children.Add(_mark);
        PointerEntered += (_, _) => Hover(true);
        PointerExited += (_, _) => Hover(false);
    }

    public HeadTabs Line { get; }

    public HeadTab Tab { get; private set; }

    public int Index { get; private set; }

    public int Count { get; private set; }

    public bool AtFoot
    {
        set => _mark.VerticalAlignment = value ? VerticalAlignment.Top : VerticalAlignment.Bottom;
    }

    /// <summary>[S-25058] What is held is let go into this tab.</summary>
    public bool Lit
    {
        set
        {
            if (_lit != value)
            {
                _lit = value;
                Paint();
            }
        }
    }

    /// <summary>How wide it is with its name whole.</summary>
    public double Natural
    {
        get
        {
            // Kept while nothing of it changes: the bar is measured with every change in it.
            var of = (Tab.Title, Tab.Shown, Line.Look.Font?.Source, FamilyLook.Type);
            if (_wide is not var (known, width) || known != of)
            {
                width = HeadView.Wide(Tab.Title, Tab.Shown ? FamilyType.BodyStrong : FamilyType.Body, Line.Look.Font);
                _wide = (of, width);
            }

            var found = Tab.Found is { } count ? ItemRuler.Measure.Wide(LocaleFormat.Integer(count), FamilyType.Caption) + FamilySpace.S1 : 0;
            return Math.Ceiling(Padding.Left + Padding.Right + width + found + (Tab.Icon.Length > 0 ? HeadForms.LeadRoom : 0)) + 1;
        }
    }

    public void Show(HeadTab tab, int count, int index)
    {
        var was = Tab.Shown;
        (Tab, Count, Index) = (tab, count, index);
        _name.Text = tab.Title;
        Family.Step(_name, tab.Shown ? FamilyType.BodyStrong : FamilyType.Body);
        ToolTipService.SetToolTip(this, tab.Title);
        AutomationProperties.SetName(this, tab.Title);
        if (!string.Equals(_icon?.Glyph ?? string.Empty, tab.Icon, StringComparison.Ordinal))
        {
            if (_icon is { } old)
            {
                Children.Remove(old);
            }

            _icon = tab.Icon.Length == 0 ? null : Family.Glyph(tab.Icon, FamilyShape.Icon, ColourRole.TextPrimary);
            if (_icon is { } icon)
            {
                icon.VerticalAlignment = VerticalAlignment.Center;
                icon.Margin = new Thickness(0, 0, HeadForms.LeadRoom - FamilyShape.Icon, 0);
                Children.Add(icon);
            }
        }

        _found.Text = tab.Found is { } found ? LocaleFormat.Integer(found) : string.Empty;
        _found.Visibility = tab.Found is null ? Visibility.Collapsed : Visibility.Visible;
        Paint();
        if (was != tab.Shown && FrameworkElementAutomationPeer.FromElement(this) is HeadTabItemAutomationPeer peer)
        {
            peer.Shown(tab.Shown);
        }
    }

    /// <summary>[S-25066] The name in the font the title is set to, or the card's again.</summary>
    public void Dress()
    {
        if (Line.Look.Font is { } font)
        {
            _name.FontFamily = font;
        }
        else
        {
            _name.ClearValue(TextBlock.FontFamilyProperty);
        }

        Paint();
    }

    private void Hover(bool over)
    {
        _over = over && Line.Acts();
        Paint();
    }

    /// <summary>The shown one by its type and a whole mark; another by its own colour's mark alone, if it has one; the fill only under the pointer or for a drop. [S-25066] The title's own colour is every name's.</summary>
    private void Paint()
    {
        // While the bar searches, a tab that holds nothing found steps back.
        var none = Tab.Found == 0;
        var ink = none ? ColourRole.TextTertiary : Tab.Shown ? ColourRole.TextPrimary : ColourRole.TextSecondary;
        var words = none ? null : Line.Look.Colour;
        _name.Foreground = words ?? Family.Brush(ink);
        if (_icon is { } icon)
        {
            icon.Foreground = _name.Foreground;
        }

        _mark.Background = Tab.Colour is { Length: > 0 } colour ? Family.Data(colour) : Tab.Shown ? Line.Look.Colour ?? Family.Brush(ColourRole.TextPrimary) : Family.Brush(ColourRole.Clear);
        _mark.Opacity = Tab.Shown ? 1 : 0.6;
        Background = Family.Brush(_lit ? ColourRole.SubtlePressed : _over && !Tab.Shown ? ColourRole.Subtle : ColourRole.Clear);
        if (_lit != (_ring is not null))
        {
            if (_lit)
            {
                _ring = new Border { IsHitTestVisible = false, BorderThickness = new Thickness(SelectionLook.Rows.Border), CornerRadius = Family.Radius, Margin = new Thickness(-FamilySpace.S2, 0, -FamilySpace.S2, 0) };
                SelectionChrome.Paint(_ring, new SelectionCue(Selected: false, Hovered: false, DropTarget: true));
                SetColumnSpan(_ring, 3);
                Children.Add(_ring);
            }
            else
            {
                Children.Remove(_ring);
                _ring = null;
            }
        }
    }

    private Border? _ring;

    protected override AutomationPeer OnCreateAutomationPeer() => new HeadTabItemAutomationPeer(this);
}
