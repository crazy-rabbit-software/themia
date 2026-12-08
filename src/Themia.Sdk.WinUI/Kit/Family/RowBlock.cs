using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-6711] The Row block: [lead] 8 [name, Body] 12 [inline meter] 12 [value, Body, end-aligned], a
/// second line in Caption secondary and a third in Caption tertiary under the name; 28, 40 or 56
/// tall by its lines ([S-6712]), never by the tier; in a box with room to spare as tall as its list gives it, the
/// rows touching ([S-12807]), its texts centred. What is read is primary (<see cref="RowRules.Roles"/>):
/// a fact's value, a list item's name. The row carries the card's side inset as its own padding, so
/// it and its hover reach both edges and its name stands at the widget's one text edge (40 with a
/// 16 lead, 16 without). No divider. Hover and selection are the item layer's (<see cref="ItemFill"/>)
/// when the row is <see cref="Interactive"/>.
/// </summary>
public sealed partial class RowBlock : Grid, IInked
{
    private readonly Border _lead;
    private readonly ContentPresenter _meter;
    private readonly StackPanel _texts;
    private Border? _ring;
    private bool _interactive;
    private RowKind _kind;
    private int _lines = 1;
    private bool _strong;
    private bool _available = true;

    public RowBlock(RowKind kind = RowKind.List, double lead = FamilyShape.Icon)
    {
        _kind = kind;

        _lead = new Border
        {
            Width = lead,
            Height = lead,
            Margin = new Thickness(0, 0, lead > 0 ? FamilySpace.GlyphGap : 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = lead > 0 ? Visibility.Visible : Visibility.Collapsed,
        };

        NameText = Family.Text(FamilyType.Body);
        Second = Family.Text(FamilyType.Caption);
        Third = Family.Text(FamilyType.Caption);
        ValueText = Family.Text(FamilyType.Body);
        ValueText.TextAlignment = TextAlignment.Right;
        ValueText.VerticalAlignment = VerticalAlignment.Center;
        ValueText.Margin = new Thickness(FamilySpace.ColumnGap, 0, 0, 0);

        var lines = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { NameText, Second, Third } };
        _texts = lines;
        _meter = new ContentPresenter { VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed };

        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        SetColumn(lines, 1);
        SetColumn(_meter, 2);
        SetColumn(ValueText, 3);
        Children.Add(_lead);
        Children.Add(lines);
        Children.Add(_meter);
        Children.Add(ValueText);

        Padding = Family.SideInset;
        Background = Family.Brush(ColourRole.Clear);
        ItemMark.Mark(this);
        Apply();

        // [S-2139] Whether it follows another row is known once it stands in its list (a change of the design's
        // dividers reaches the rows already standing through RestyleRows).
        Live.Add(this, this);
        if (FamilyLook.Rows != RowDivider.None)
        {
            Loaded += (_, _) => ApplyDivider();
        }
    }

    /// <summary>The name (the first line).</summary>
    public TextBlock NameText { get; }

    /// <summary>The value at the row's end.</summary>
    public TextBlock ValueText { get; }

    /// <summary>The second line (Caption, secondary).</summary>
    public TextBlock Second { get; }

    /// <summary>The third line (Caption, tertiary).</summary>
    public TextBlock Third { get; }

    /// <summary>Fill the row's texts; a value, second or third line that is null or empty takes no room.</summary>
    public void Show(string name, string? value = null, string? second = null, string? third = null)
    {
        NameText.Text = name;
        ValueText.Text = value ?? string.Empty;
        ValueText.Visibility = string.IsNullOrEmpty(value) ? Visibility.Collapsed : Visibility.Visible;
        Second.Text = second ?? string.Empty;
        Third.Text = third ?? string.Empty;
        Apply();
    }

    /// <summary>
    /// [S-6712] How many lines the row shows (1 to 3, as its widget's config states): its height
    /// follows, 28, 40 or 56, and the lines it does not show take no room.
    /// </summary>
    public int Lines
    {
        get => _lines;
        set
        {
            _lines = Math.Clamp(value, 1, 3);
            Apply();
        }
    }

    /// <summary>Whether the row's text is a fact's (value primary) or a list item's (name primary).</summary>
    public RowKind Kind
    {
        get => _kind;
        set
        {
            _kind = value;
            Apply();
        }
    }

    /// <summary>The one emphasised row of a list (today, unread): its name in BodyStrong.</summary>
    public bool Strong
    {
        get => _strong;
        set
        {
            _strong = value;
            Apply();
        }
    }

    /// <summary>[S-2270] A read row of a list that tells unread from read by its names: its name in the secondary role.</summary>
    public bool Quiet
    {
        get => _quiet;
        set
        {
            _quiet = value;
            Apply();
        }
    }

    private bool _quiet;

    /// <summary>Lead the row with a 16 glyph in the lead's role.</summary>
    public void LeadGlyph(string glyph)
    {
        if (_lead.Child is FontIcon icon)
        {
            icon.Glyph = glyph;
            return;
        }

        _lead.Child = Family.Glyph(glyph, _lead.Width, RowRules.Roles(_kind, _available).Lead);
    }

    /// <summary>[S-1940] A row of a part missing on this PC: every text and its lead in the disabled role.</summary>
    public bool Available
    {
        get => _available;
        set
        {
            if (value != _available)
            {
                _available = value;
                Apply();
            }
        }
    }

    /// <summary>What stands in the lead (a glyph, an icon), or null.</summary>
    public UIElement? LeadElement => _lead.Child;

    /// <summary>[S-17332] The lead column's width (its element keeps its own size, centred in it).</summary>
    public double LeadWidth
    {
        get => _lead.Width;
        set => _lead.Width = value;
    }

    /// <summary>Lead the row with an element of the lead's size (an avatar, an app or file icon, a check).</summary>
    public void Lead(FrameworkElement element) => _lead.Child = element;

    /// <summary>
    /// An inline meter between the name and the value (a <see cref="ChartBar"/>, 12 either side), of
    /// <paramref name="width"/>; <see cref="double.NaN"/> lets it take all the room the name and the
    /// value leave (a meter's own rows: the bar is what they show), the name then as wide as its text.
    /// </summary>
    public void Meter(FrameworkElement? meter, double width)
    {
        _meter.Content = meter;
        var fills = double.IsNaN(width) && meter is not null;
        _meter.Width = fills ? double.NaN : width;
        _meter.HorizontalAlignment = HorizontalAlignment.Stretch;
        _meter.Margin = new Thickness(FamilySpace.ColumnGap, 0, 0, 0);
        _meter.Visibility = meter is null ? Visibility.Collapsed : Visibility.Visible;
        ColumnDefinitions[1].Width = fills ? GridLength.Auto : new GridLength(1, GridUnitType.Star);
        ColumnDefinitions[2].Width = fills ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;
    }

    /// <summary>
    /// [S-15771] The value's column kept <paramref name="width"/> wide (its gap before it added) whether the row has a value
    /// or not, so a part between the name and the value (a habit's history dots) stands in the same column in every row of
    /// its list (WR-11: rows look like rows everywhere); <see cref="double.NaN"/> or 0: the value takes its own width and
    /// none when it is empty.
    /// </summary>
    public void ValueColumn(double width)
        => ColumnDefinitions[3].Width = double.IsFinite(width) && width > 0
            ? new GridLength(width + FamilySpace.ColumnGap)
            : GridLength.Auto;

    /// <summary>
    /// [S-7034] Columns in the place of the name and the meter (a table's: its cells, 12 apart, at the
    /// text edge), one line; null gives the row its name back.
    /// </summary>
    public void Cells(FrameworkElement? cells)
    {
        if (_cells is not null)
        {
            Children.Remove(_cells);
        }

        _cells = cells;
        _texts.Visibility = cells is null ? Visibility.Visible : Visibility.Collapsed;
        if (cells is not null)
        {
            cells.VerticalAlignment = VerticalAlignment.Center;
            SetColumn(cells, 1);
            SetColumnSpan(cells, 2);
            Children.Add(cells);
        }
    }

    private FrameworkElement? _cells;

    /// <summary>[S-17332] The item row standing as this row's face; null: the row's own parts.</summary>
    private FrameworkElement? _face;
    private TextBlock? _faceWords;
    private double _faceLead;

    /// <summary>
    /// [S-17332] The row's face is the item base's one row (an <c>ItemView</c> in a density, owner 2026-12-08: "One row component
    /// with two densities"): its own lead, texts, meter and value stand down and take no room, its side inset goes (the item
    /// carries the card's inset as its own padding), and the face spans it edge to edge. The row stays what a kit list holds:
    /// its keyboard ring, its divider, its height. <paramref name="words"/> is the face's title (a rename box stands in its box),
    /// <paramref name="lead"/> its lead's side (its ink). Null gives the row its own parts back.
    /// </summary>
    public void Face(FrameworkElement? face, TextBlock? words = null, double lead = 0)
    {
        if (_face is not null)
        {
            Children.Remove(_face);
        }

        _face = face;
        _faceWords = face is null ? null : words;
        _faceLead = face is null ? 0 : lead;
        var own = face is null ? Visibility.Visible : Visibility.Collapsed;
        _texts.Visibility = own;
        _lead.Visibility = face is null && _lead.Width > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (face is not null)
        {
            ValueText.Visibility = Visibility.Collapsed;
            _meter.Visibility = Visibility.Collapsed;
            SetColumnSpan(face, 4);
            Children.Insert(0, face);
        }

        Padding = face is null ? Family.SideInset : default;
        Apply();
    }

    /// <summary>[S-13950] [S-17332] The words a rename box stands in: the face's title, else the row's name.</summary>
    public TextBlock Words => _faceWords ?? NameText;

    /// <summary>
    /// [S-1288] The keyboard's ring on the row: a stroke-2 outline over the row's whole width (its side
    /// inset included), in the accent while focused, clear otherwise, so focusing a row moves nothing.
    /// </summary>
    public bool Focused
    {
        get => _ring is { } ring && ReferenceEquals(ring.BorderBrush, Family.Brush(ColourRole.Accent));
        set
        {
            if (_ring is null)
            {
                if (!value)
                {
                    return;
                }

                _ring = new Border
                {
                    BorderThickness = new Thickness(FamilyShape.Stroke),
                    CornerRadius = Family.Radius,
                    Margin = new Thickness(-Padding.Left, 0, -Padding.Right, 0),
                    IsHitTestVisible = false,
                };
                SetColumnSpan(_ring, 4);
                Children.Add(_ring);
            }

            _ring.BorderBrush = Family.Brush(value ? ColourRole.Accent : ColourRole.Clear);
            if (value)
            {
                StartBringIntoView();
            }
        }
    }

    /// <summary>A row the pointer lights and the user selects: the item layer's row fill, hover included.</summary>
    public bool Interactive
    {
        get => _interactive;
        set
        {
            if (value == _interactive)
            {
                return;
            }

            _interactive = value;
            if (value)
            {
                ItemFill.Paint(this, ItemRole.Row);
                PointerPreview.Register(this, pressed => ItemFill.Paint(this, ItemRole.Row, pressed ? ItemState.Pressed : ItemState.Hover));
                PointerEntered += OnEntered;
                PointerExited += OnGone;
                PointerCaptureLost += OnGone;
                PointerCanceled += OnGone;
            }
            else
            {
                PointerPreview.Forget(this);
                PointerEntered -= OnEntered;
                PointerExited -= OnGone;
                PointerCaptureLost -= OnGone;
                PointerCanceled -= OnGone;
                Background = Family.Brush(ColourRole.Clear);
            }
        }
    }

    // Four events, as Fluent.Hover: PointerExited alone strands a row lit when the list scrolls under it.
    private void OnEntered(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs args) => ItemFill.Paint(this, ItemRole.Row, ItemState.Hover);

    private void OnGone(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs args) => ItemFill.Paint(this, ItemRole.Row);

    /// <summary>Unhook the hover, if any.</summary>
    public void Detach() => Interactive = false;

    /// <summary>[S-2139] Every live row, so a change of the design's dividers reaches the rows already drawn (<see cref="RestyleRows"/>).</summary>
    private static readonly ConditionalWeakTable<RowBlock, object> Live = [];

    /// <summary>[S-2139] The hairline over a row that follows another in its list; null while the design draws none.</summary>
    private Microsoft.UI.Xaml.Shapes.Rectangle? _divider;

    /// <summary>
    /// [S-2139] The design's dividers between a list's rows (<see cref="FamilyLook.Rows"/>): none (the family's own), a
    /// hairline over the row from inset to inset, or one from the text edge (iOS's and macOS's inset separator), in the
    /// track's role, over every row but the first of its list. A hairline at the row's top edge, inside its height: the
    /// row's size never changes.
    /// </summary>
    private void ApplyDivider()
    {
        var mode = FamilyLook.Rows;
        var show = mode != RowDivider.None && !FirstInList();
        if (!show)
        {
            if (_divider is not null)
            {
                _divider.Visibility = Visibility.Collapsed;
            }

            return;
        }

        if (_divider is null)
        {
            _divider = new Microsoft.UI.Xaml.Shapes.Rectangle
            {
                Height = FamilyShape.Hairline,
                VerticalAlignment = VerticalAlignment.Top,
                IsHitTestVisible = false,
                Fill = Family.Brush(ColourRole.Track),
            };
            Children.Add(_divider);
        }

        SetColumn(_divider, mode == RowDivider.Inset ? 1 : 0);
        SetColumnSpan(_divider, mode == RowDivider.Inset ? 3 : 4);
        _divider.Visibility = Visibility.Visible;
    }

    /// <summary>Whether this row (or the one element holding it, a row's border) is the first of the panel listing it; a row in no panel counts as first.</summary>
    private bool FirstInList()
    {
        FrameworkElement at = this;
        for (var depth = 0; depth < 3; depth++)
        {
            switch (at.Parent)
            {
                case Panel panel:
                    return panel.Children.IndexOf(at) <= 0;
                case FrameworkElement up:
                    at = up;
                    break;
                default:
                    return true;
            }
        }

        return true;
    }

    /// <summary>[S-2139] Bring every live row to the dividers now in force: the host calls it once when they change. UI thread only.</summary>
    internal static void RestyleRows()
    {
        foreach (var (row, _) in Live)
        {
            row.ApplyDivider();
        }
    }

    private void Apply()
    {
        var roles = RowRules.Roles(_kind, _available, _quiet);
        if (_lead.Child is FontIcon lead)
        {
            lead.Foreground = Family.Brush(roles.Lead);
        }

        Family.Step(NameText, _strong ? FamilyType.BodyStrong : FamilyType.Body);
        NameText.Foreground = Family.Brush(roles.Name);
        ValueText.Foreground = Family.Brush(roles.Value);
        Second.Foreground = Family.Brush(roles.Second);
        Third.Foreground = Family.Brush(roles.Third);
        Second.Visibility = _lines >= 2 && Second.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        Third.Visibility = _lines >= 3 && Third.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

        // [S-12807] Its natural height by its lines, growing to what its list gives it (its texts stay centred); a face is as
        // tall as its list gives it.
        MinHeight = _face is null ? FamilyShape.RowHeight(_lines) : 0;
    }

    /// <inheritdoc />
    public bool IsRow => true;

    /// <summary>
    /// [S-12807] [S-14200] The room inside its text over its first ink and under its last: its first line's and its last
    /// line's as they are drawn (<see cref="InkMeter"/>; unmeasured, the family's model, <see cref="LineInk.Row"/>), or its
    /// lead's room where that reaches further.
    /// </summary>
    public LineInk Ink
    {
        get
        {
            var lines = Math.Clamp(_lines, 1, 3);
            var name = Words;
            var last = _face is not null ? name : lines switch { 1 => NameText, 2 => Second, _ => Third };
            var font = Themia.App.Widgets.Ink.FontOf(name.FontFamily);
            var over = InkMeter.Line(FamilyType.Body, name.Text, font, name.FontWeight.Weight).Over;
            var under = InkMeter.Line(lines == 1 ? FamilyType.Body : FamilyType.Caption, last.Text, Themia.App.Widgets.Ink.FontOf(last.FontFamily), last.FontWeight.Weight).Under;
            var lead = _face is not null ? _faceLead : _lead.Visibility == Visibility.Visible && _lead.Child is not null ? _lead.Width : 0;
            return new LineInk(over, under).With(lead, FamilyType.BodyLine + ((lines - 1) * FamilyType.CaptionLine));
        }
    }
}

/// <summary>
/// [S-6713] <c>Row.Cell</c>: one item of a grid (a folder's icons) — its lead (32 or 48, as
/// its widget's config states) over its name in Caption, primary, centred,
/// 4 apart. Cells stand 12 apart; the grid that lays them out is the widget's.
/// </summary>
public sealed partial class RowCell : StackPanel
{
    private readonly Border _lead;

    public RowCell(double icon = FamilyShape.IconLarge)
    {
        _lead = new Border { Width = icon, Height = icon, HorizontalAlignment = HorizontalAlignment.Center };
        NameText = Family.Text(FamilyType.Caption, ColourRole.TextPrimary);
        // Stretched and centred in it, not centred alone: a name wider than the cell is cut with its
        // ellipsis at the cell's edge, never clipped mid-letter or past the card's inset.
        NameText.HorizontalAlignment = HorizontalAlignment.Stretch;
        NameText.TextAlignment = TextAlignment.Center;
        Spacing = FamilySpace.S1;
        Children.Add(_lead);
        Children.Add(NameText);
    }

    /// <summary>The cell's name; empty hides it (a cell on a tile too small for names).</summary>
    public TextBlock NameText { get; }

    /// <summary>The lead's size.</summary>
    public double Icon
    {
        get => _lead.Width;
        set
        {
            _lead.Width = value;
            _lead.Height = value;
        }
    }

    /// <summary>Fill the cell: its lead element and name.</summary>
    public void Show(FrameworkElement lead, string name)
    {
        _lead.Child = lead;
        NameText.Text = name;
        NameText.Visibility = name.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Lead the cell with a glyph at its size.</summary>
    public void Show(string glyph, string name) => Show(Family.Glyph(glyph, _lead.Width, ColourRole.TextSecondary), name);
}
