using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-12481] [S-6710] A tool line: [label, Body, secondary, ellipsis] … [trailing], one line of 20, the first
/// line of a widget's own content where its kind offers tools there: the calendar's month and its arrows, a
/// folder's way back and up, the screen time's day and its arrows (its parts also make the note's pill, [S-14771]). Never a card's
/// header and never the widget's name (no card has a header, [S-12480]; a title is a Header widget of its
/// own, [S-9600]): the label says what the tools act on now ("November 2026", "Documents"). The view lays it
/// in its own first row at its side inset. [S-12834] The line is a band of whole grid cells: its 20 and the gap
/// under it grown to end on a grid line counted from the card's top edge (<see cref="LineRules.Band"/>), its label's
/// box filling the band (its words on the line's top), so whatever stands under it starts right under it, on a grid
/// line, with no space between (WR-1, WR-5). With no label and no part to show it is collapsed and takes no room.
/// The trailing <see cref="LineParts"/> of family parts (<see cref="Button"/>, <see cref="Count"/>, a problem
/// glyph, a ring, a label) fold by <see cref="LineRules"/>.
/// </summary>
public sealed partial class ToolLine : Grid, IInked
{
    private readonly TextBlock _label;

    public ToolLine()
    {
        _label = Family.Text(FamilyType.Body, ColourRole.TextSecondary, string.Empty);

        // [S-12834] The label's box is the band: its words on the line's top, its box down to the band's grid line.
        _label.VerticalAlignment = VerticalAlignment.Top;

        // [S-640] A label that does not fit ends in an ellipsis: a Grid does not clip a child to its cell.
        _label.TextTrimming = TextTrimming.CharacterEllipsis;
        _label.TextWrapping = TextWrapping.NoWrap;

        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Children.Add(_label);

        // The parts stand on the line of 20 at the band's top, beside the label's words.
        Parts.VerticalAlignment = VerticalAlignment.Top;
        Parts.Height = FamilySpace.HeaderLine;
        SetColumn(Parts, 1);
        Children.Add(Parts);
        Parts.Changed += Decide;
        Decide();
    }

    /// <summary>[S-13950] The label's words: what a search opened on the line stands in for (<c>SearchBox.StandIn</c>), in their own box.</summary>
    public TextBlock Words => _label;

    /// <summary>The line's trailing parts: the view adds its buttons, labels and state here.</summary>
    public LineParts Parts { get; } = new();

    /// <summary>What the tools act on now ("November 2026"); empty for none.</summary>
    public string Label
    {
        get => _label.Text;
        set
        {
            if (_label.Text != (value ?? string.Empty))
            {
                _label.Text = value ?? string.Empty;
                Decide();
            }
        }
    }

    /// <summary>
    /// [S-14284] Where its ink stands, read by a block that scales the line with its reading (the screen-time day line,
    /// <c>ReadingFit</c>): its words as drawn on the line's top (<see cref="InkMeter"/>; unmeasured, their capitals) and their
    /// baseline on the line, the band's gap under it. [S-14301] A button's glyph (16 in a 24 button standing 2 over the
    /// line) where it inks higher than the words: a chevron's points stand over the capitals, and read as the capitals
    /// they stood the screen-time donut's block 6 off centre at 520x600.
    /// </summary>
    public LineInk Ink
    {
        get
        {
            var model = LineInk.Of(FamilyType.Body);
            return new LineInk(Math.Max(0, Over()), Math.Max(0, DesiredSize.Height - FamilySpace.HeaderLine) + model.Under);
        }
    }

    /// <summary>The room over its first ink as laid without a lift: the label's words' or a shown button's glyph's.</summary>
    private double Over()
    {
        var over = _label.Text.Length > 0
            ? InkMeter.Line(FamilyType.Body, _label.Text, Themia.App.Widgets.Ink.FontOf(_label.FontFamily), _label.FontWeight.Weight).Over
            : LineInk.Of(FamilyType.Body).Over;
        foreach (var button in Parts.Children.OfType<Border>().Where(b => b.Visibility == Visibility.Visible))
        {
            if (button.Child is FontIcon { Visibility: Visibility.Visible } glyph && double.IsFinite(button.Height)
                && InkMeter.Measure(new InkText(glyph.Glyph, Themia.App.Widgets.Ink.FontOf(glyph.FontFamily), glyph.FontSize, glyph.FontWeight.Weight, 0)) is { } ink)
            {
                over = Math.Min(over, button.Margin.Top + ((button.Height - glyph.FontSize) / 2) + ink.Over);
            }
        }

        return over;
    }

    public bool IsRow => false;

    /// <summary>The line stands while it has a label or a part to show; collapsed it takes no room.</summary>
    private void Decide() => Visibility = _label.Text.Length > 0 || Parts.Any ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>[S-6710] Fold the trailing parts to the width the layout offers, in the measure pass.</summary>
    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size availableSize)
    {
        if (double.IsFinite(availableSize.Width))
        {
            Parts.Fold(availableSize.Width, LabelWidth());
        }

        var band = LineRules.Band(ItemGrids.Of(this));

        SectionHeading.Fill(_label, band, top: true);
        var desired = base.MeasureOverride(availableSize);
        return new Windows.Foundation.Size(desired.Width, band);
    }

    /// <summary>The label's whole width, as it would stand with room to spare.</summary>
    private double LabelWidth()
    {
        if (_label.Text.Length == 0)
        {
            return 0;
        }

        var copy = new TextBlock { Text = _label.Text, FontSize = _label.FontSize, FontWeight = _label.FontWeight, FontFamily = _label.FontFamily };
        copy.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        return copy.DesiredSize.Width;
    }

    /// <summary>
    /// [S-6710] A line button: 24 × 24, a 16 glyph in the secondary role, the one radius, the subtle fills
    /// on hover and press (a control, never the item layer's). It stands 2 over the line either way, so a
    /// line with buttons is still one line of 20 and its label does not move.
    /// </summary>
    public static Border Button(string glyph, string tooltip, Action run)
    {
        ArgumentNullException.ThrowIfNull(run);

        var element = Tool(Family.Glyph(glyph), FamilyShape.LineButton, tooltip, run);
        element.Margin = new Thickness(0, -FamilySpace.ButtonOverflow, 0, -FamilySpace.ButtonOverflow);
        return element;
    }

    /// <summary>
    /// [S-6704] [S-6710] Any widget's tool button, the line's and a tool bar's alike (the scratchpad's 32 tools): a
    /// <paramref name="side"/> square holding <paramref name="content"/> centred, the one radius, no border, the subtle
    /// fills on hover and press (a control's, never the item layer's); a tap runs <paramref name="run"/>, two quick taps
    /// are two taps. A tool can be on (<see cref="SetOn"/>) or have nothing to do (<see cref="SetEnabled"/>).
    /// </summary>
    public static Border Tool(FrameworkElement content, double side, string tooltip, Action run)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(run);

        content.HorizontalAlignment = HorizontalAlignment.Center;
        content.VerticalAlignment = VerticalAlignment.Center;
        var element = new Border
        {
            Child = content,
            Width = side,
            Height = side,
            CornerRadius = Family.Radius,
            Background = Family.Brush(ColourRole.Clear),
        };

        Acts(element, tooltip, run);
        element.DoubleTapped += (_, args) => args.Handled = true;
        return element;
    }

    /// <summary>[S-22487] A tool on a card's edge: its box ends there (nothing is drawn past a card), its glyph at the box's end instead of its middle.</summary>
    public static void Flush(Border tool, bool flush)
    {
        ArgumentNullException.ThrowIfNull(tool);
        var at = flush ? HorizontalAlignment.Right : HorizontalAlignment.Center;
        if (tool.Child is FrameworkElement content && content.HorizontalAlignment != at)
        {
            content.HorizontalAlignment = at;
        }
    }

    /// <summary>[S-6706] A toggled tool: on is the accent's fill with its glyph on it; the hover fills leave it be.</summary>
    public static void SetOn(Border tool, bool on)
    {
        ArgumentNullException.ThrowIfNull(tool);
        tool.Background = Family.Brush(on ? ColourRole.Accent : ColourRole.Clear);
        if (tool.Child is FontIcon glyph)
        {
            glyph.Foreground = Family.Brush(on ? ColourRole.TextOnAccent : ColourRole.TextPrimary);
        }
    }

    /// <summary>
    /// [S-20513] A tool with nothing to do now: its glyph in the disabled role (else <paramref name="rest"/>), a tap ignored and no
    /// fill under the pointer (WR-92).
    /// </summary>
    public static void SetEnabled(Border tool, bool enabled, ColourRole rest = ColourRole.TextPrimary)
    {
        ArgumentNullException.ThrowIfNull(tool);
        tool.Tag = enabled;
        if (!enabled)
        {
            // It may be under the pointer: the last page's arrow was just pressed.
            Rest(tool, ColourRole.Clear);
        }

        if (tool.Child is FontIcon glyph)
        {
            glyph.Foreground = Family.Brush(enabled ? rest : ColourRole.TextDisabled);
        }
    }

    /// <summary>Retell a tool's tooltip (and what a screen reader says), in the language now current.</summary>
    public static void Retip(FrameworkElement tool, string tooltip)
    {
        ArgumentNullException.ThrowIfNull(tool);
        ToolTipService.SetToolTip(tool, tooltip);
        AutomationProperties.SetName(tool, tooltip);
    }

    private static bool IsOn(Border tool) => ReferenceEquals(tool.Background, Family.Brush(ColourRole.Accent));

    /// <summary>Whether a tap on the tool does anything now (<see cref="SetEnabled"/>).</summary>
    private static bool Acts(Border tool) => tool.Tag is not false;

    private static void Rest(Border tool, ColourRole role)
    {
        if (!IsOn(tool))
        {
            tool.Background = Family.Brush(role);
        }
    }

    /// <summary>[S-6710] A line button's name, its subtle fills on hover and press, and its one action on a tap.</summary>
    private static void Acts(Border element, string tooltip, Action run)
    {
        Retip(element, tooltip);
        element.PointerEntered += (_, _) => Rest(element, Acts(element) ? ColourRole.Subtle : ColourRole.Clear);
        element.PointerExited += (_, _) => Rest(element, ColourRole.Clear);
        element.PointerCanceled += (_, _) => Rest(element, ColourRole.Clear);
        element.PointerPressed += (_, _) => Rest(element, Acts(element) ? ColourRole.SubtlePressed : ColourRole.Clear);

        // [S-12831] The same looks for a render's --hover and --pressed: without them a button's fill was in no picture.
        PointerPreview.Register(element, pressed => Rest(element, !Acts(element) ? ColourRole.Clear : pressed ? ColourRole.SubtlePressed : ColourRole.Subtle));
        element.Tapped += (_, args) =>
        {
            args.Handled = true;
            if (Acts(element))
            {
                run();
            }
        };
    }

    /// <summary>
    /// [S-6706] The count pill: Caption in the primary role on the subtle fill, round, 16 tall — neutral,
    /// never the accent.
    /// </summary>
    public static Border Count(TextBlock text)
    {
        ArgumentNullException.ThrowIfNull(text);

        Family.Step(text, FamilyType.Caption);
        text.Foreground = Family.Brush(ColourRole.TextPrimary);
        text.HorizontalAlignment = HorizontalAlignment.Center;
        text.VerticalAlignment = VerticalAlignment.Center;

        var pill = new Border
        {
            Child = text,
            Height = FamilyShape.PillHeight,
            MinWidth = FamilyShape.PillHeight,
            CornerRadius = Family.Round(FamilyShape.PillHeight, FamilyShape.PillHeight),
            Background = Family.Brush(ColourRole.Subtle),
            VerticalAlignment = VerticalAlignment.Center,
        };

        // The pill is its text and 6 either side ([S-6706]), as a size the text sets rather than a
        // padding: a padding of 6 is off the space scale the render walk holds every padding to.
        text.SizeChanged += (_, args) => pill.Width = Math.Max(FamilyShape.PillHeight, args.NewSize.Width + (2 * FamilyShape.PillPadding));
        return pill;
    }

    /// <summary>[S-6710] The problem glyph: the caution warning, its lines in the tooltip.</summary>
    public static FontIcon Problem(string lines)
    {
        var icon = Family.Glyph(Themia.App.Shell.Glyphs.Warning, FamilyShape.Icon, ColourRole.Caution);
        ToolTipService.SetToolTip(icon, lines);
        return icon;
    }

    /// <summary>[S-6710] The busy ring: 16, while a fetch is out.</summary>
    public static ProgressRing Busy() => new()
    {
        Width = FamilyShape.Icon,
        Height = FamilyShape.Icon,
        IsActive = true,
        VerticalAlignment = VerticalAlignment.Center,
    };

    /// <summary>[S-6710] An informing label (an age, "by CPU"): Caption, secondary, the first part to give way.</summary>
    public static TextBlock Note(string text) => Family.Text(FamilyType.Caption, ColourRole.TextSecondary, text);
}

/// <summary>
/// [S-6710] A tool line's trailing parts, in their order (problem, ring, label, buttons, count), folded
/// to the line's width by <see cref="LineRules"/>: the label first, then the buttons from the
/// last, then the count; the name is cut only when nothing is left to give way.
/// </summary>
public sealed partial class LineParts : StackPanel
{
    private readonly List<(LinePartKind Kind, FrameworkElement Element)> _parts = [];

    public LineParts()
    {
        Orientation = Orientation.Horizontal;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>A part came, went or now has something to say, or nothing: the line decides again whether it stands.</summary>
    public event Action? Changed;

    /// <summary>[S-16232] The line's buttons are a pair that means nothing alone (back and forward): they give way together.</summary>
    public bool ButtonsPaired { get; set; }

    /// <summary>
    /// [S-16232] The line's name is cut with its ellipsis before a button gives way (the calendar's period: "Nov…" and both
    /// arrows beat "November 2026" with none). The buttons still give way when they alone do not fit.
    /// </summary>
    public bool NameGivesWayFirst { get; set; }

    /// <summary>Whether any part has something to say now.</summary>
    public bool Any => _parts.Exists(p => !_unwanted.Contains(p.Element));

    /// <summary>Whether every part that has something to say stands: none is folded away.</summary>
    public bool Whole => _parts.TrueForAll(p => _unwanted.Contains(p.Element) || p.Element.Visibility == Visibility.Visible);

    /// <summary>How many buttons have something to do now, folded away or not.</summary>
    public int Buttons => _parts.Count(p => p.Kind == LinePartKind.Button && !_unwanted.Contains(p.Element));

    /// <summary>[S-22486] Whether a button that has something to do is folded away.</summary>
    public bool ButtonLeft => _parts.Exists(p => p.Kind == LinePartKind.Button && !_unwanted.Contains(p.Element) && p.Element.Visibility != Visibility.Visible);

    /// <summary>
    /// Whether a last button reaches past the inset (its glyph on the inset, the line's own end). [S-18800] Off in a head,
    /// whose search icon stands after the parts and ends the row.
    /// </summary>
    public bool Overhangs { get; set; } = true;

    /// <summary>[S-18800] Whether the last part shown is a button (what follows stands right beside it).</summary>
    public bool EndsInButton { get; private set; }

    /// <summary>Add a part of <paramref name="kind"/> in its place in the line's order; returns it.</summary>
    public T Add<T>(LinePartKind kind, T element)
        where T : FrameworkElement
    {
        ArgumentNullException.ThrowIfNull(element);
        var at = LineRules.InsertAt([.. _parts.Select(p => p.Kind)], kind);
        var child = at < _parts.Count ? Children.IndexOf(_parts[at].Element) : -1;
        _parts.Insert(at, (kind, element));
        if (child >= 0)
        {
            Children.Insert(child, element);
        }
        else
        {
            Children.Add(element);
        }

        Space();
        Changed?.Invoke();
        return element;
    }

    private TextBlock? _about;

    /// <summary>
    /// [S-2260] The informing label that says where or which the widget is about (a place, an adapter, a
    /// host), beside the name that says what it is: added the first time there is something to say,
    /// not wanted while there is none (<see cref="LineRules.About"/>). The first part to give way.
    /// </summary>
    public void SetAbout(string? text)
    {
        var shown = LineRules.About(text);
        if (_about is null)
        {
            if (shown is null)
            {
                return;
            }

            _about = Add(LinePartKind.Label, ToolLine.Note(shown));
        }
        else if (_about.Text != (shown ?? string.Empty))
        {
            _about.Text = shown ?? string.Empty;
            InvalidateMeasure();
            (Parent as UIElement)?.InvalidateMeasure();
        }

        Want(_about, shown is not null);
    }

    /// <summary>[S-2260] Whether the label of <see cref="SetAbout"/> has something to say now.</summary>
    public bool Informs => _about is not null && !_unwanted.Contains(_about);

    /// <summary>
    /// Whether <paramref name="element"/> (one of the parts) has anything to say now: a problem glyph only
    /// while there is a problem. A part that is not wanted is collapsed and takes no room; the fold
    /// decides among the wanted ones.
    /// </summary>
    public void Want(FrameworkElement element, bool wanted)
    {
        if (wanted ? _unwanted.Remove(element) : _unwanted.Add(element))
        {
            // Shown at once (the line's fold decides again in its measure pass).
            element.Visibility = wanted ? Visibility.Visible : Visibility.Collapsed;
            Space();
            InvalidateMeasure();
            (Parent as UIElement)?.InvalidateMeasure();
            Changed?.Invoke();
        }
    }

    private readonly HashSet<FrameworkElement> _unwanted = [];

    /// <summary>
    /// Show the parts that fit a line <paramref name="width"/> wide whose label needs <paramref name="nameWidth"/>; [S-22486] in a line whose name
    /// gives way first, a label only where all of it stands in <paramref name="labels"/>. [S-22485] The buttons take the room of a <paramref name="phrase"/>
    /// after the label, no other part does.
    /// </summary>
    public void Fold(double width, double nameWidth, double labels = double.PositiveInfinity, double phrase = 0)
    {
        // Only the wanted parts are folded: one with nothing to say takes no room and no gap.
        var wanted = _parts.Select(p => !_unwanted.Contains(p.Element)).ToList();
        var shown = LineRules.Shown(width, nameWidth, [.. _parts.Select((p, i) => new LinePart(p.Kind, wanted[i] ? Measured(p.Element) : 0, ButtonsPaired && p.Kind == LinePartKind.Button))], wanted, NameGivesWayFirst, labels, phrase);
        var any = false;
        for (var i = 0; i < _parts.Count; i++)
        {
            var element = _parts[i].Element;
            var visible = shown[i];
            any |= visible;
            var visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            if (element.Visibility != visibility)
            {
                element.Visibility = visibility;
            }
        }

        // With every part folded away the gap before them goes too, as LineRules.Needs counts it.
        var margin = new Thickness(any ? FamilySpace.S2 : 0, 0, 0, 0);
        if (Margin != margin)
        {
            Margin = margin;
        }

        Space();
    }

    /// <summary>[S-22487] The last button's glyph at its box's end (the line ends on a card's edge) or in its middle, as every other's.</summary>
    public void EndsFlush(bool flush)
    {
        var last = _parts.FindLast(p => p.Element.Visibility == Visibility.Visible);
        foreach (var (kind, element) in _parts)
        {
            if (kind == LinePartKind.Button && element is Border button)
            {
                ToolLine.Flush(button, flush && ReferenceEquals(element, last.Element));
            }
        }
    }

    /// <summary>The gaps between the shown parts, and the last button's glyph on the inset.</summary>
    private void Space()
    {
        LinePartKind? previous = null;
        FrameworkElement? last = null;
        var margins = new Dictionary<FrameworkElement, Thickness>();
        foreach (var (kind, element) in _parts)
        {
            if (element.Visibility != Visibility.Visible)
            {
                continue;
            }

            margins[element] = new Thickness(previous is { } before ? LineRules.Gap(before, kind) : 0, kind == LinePartKind.Button ? -FamilySpace.ButtonOverflow : 0, 0, kind == LinePartKind.Button ? -FamilySpace.ButtonOverflow : 0);
            previous = kind;
            last = element;
        }

        EndsInButton = previous == LinePartKind.Button;
        if (last is not null && EndsInButton && Overhangs)
        {
            var m = margins[last];
            margins[last] = new Thickness(m.Left, m.Top, -LineRules.ButtonOverhang, m.Bottom);
        }

        // Set only what changed: this runs in the line's measure pass.
        foreach (var (element, margin) in margins)
        {
            if (element.Margin != margin)
            {
                element.Margin = margin;
            }
        }
    }

    /// <summary>A part's width, measured while it shows and remembered while it is folded away.</summary>
    private double Measured(FrameworkElement element)
    {
        if (!double.IsNaN(element.Width))
        {
            return element.Width;
        }

        if (element.Visibility == Visibility.Visible)
        {
            element.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            _widths[element] = Math.Max(0, element.DesiredSize.Width - element.Margin.Left - element.Margin.Right);
        }

        return _widths.TryGetValue(element, out var width) ? width : 0;
    }

    private readonly Dictionary<FrameworkElement, double> _widths = [];
}
