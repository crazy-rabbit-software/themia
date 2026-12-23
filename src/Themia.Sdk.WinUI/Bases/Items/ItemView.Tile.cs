using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-18646] The tile's face of an item (the Grid's cell, and a single item in the Tile base): its parts placed where the tile's
/// one rule puts them (<see cref="TileLayout.Slots"/>): the lead at the top left, the end at the top right, the title over the
/// subtitle under them, the bar along the foot. [S-18693] An item with a control has it at the top right and its value under the
/// title (WR-68). A part the kind draws keeps its place, empty on an item without it.
/// </summary>
public sealed partial class ItemView
{
    /// <summary>[S-18646] Whether it is drawn as the tile (the Grid's cell on the base's cells).</summary>
    private bool _tile;

    /// <summary>[S-18646] The tile: every part from its top-left, nothing centred.</summary>
    private void BuildTile()
    {
        foreach (var text in new[] { _title, _subtitle })
        {
            text.TextAlignment = TextAlignment.Left;
        }

        _figure.TextAlignment = TextAlignment.Right;

        // [S-18649] A value wider than its kind's one size allows (a kind whose widest does not fit at the smallest step) is cut
        // with its ellipsis, its size kept.
        _figure.TextTrimming = TextTrimming.CharacterEllipsis;
        foreach (var part in new FrameworkElement[] { _figure, _ends, _action })
        {
            part.HorizontalAlignment = HorizontalAlignment.Right;
            part.VerticalAlignment = VerticalAlignment.Center;
        }

        _block.VerticalAlignment = VerticalAlignment.Center;
        _bar.HorizontalAlignment = HorizontalAlignment.Stretch;
        _bar.Height = Themia.Sdk.Kit.FamilyShape.Track;
        _bar.Margin = default;
        Children.Add(new TilePanel { Children = { _lead, _block, _title, _subtitle, _bar } });
    }

    /// <summary>
    /// [S-18685] Whether its tile is a single item's drawn alone, scaled as one to its box (WR-60); a list's tile keeps its cell.
    /// No effect on another face.
    /// </summary>
    internal bool ScalesTile
    {
        set
        {
            if (Children.OfType<TilePanel>().FirstOrDefault() is { } panel)
            {
                panel.Fitting = value ? FitTile : null;
            }
        }
    }

    /// <summary>[S-20700] What was drawn by the last <see cref="Show"/>, before a form hid any of it; null: not read yet.</summary>
    private TileParts? _tileParts;
    private TileFit _tileFit;
    private TextBlock? _tileProbe;
    private readonly ScaleTransform _tileLead = new();

    /// <summary>
    /// [S-20700] The form a card of <paramref name="width"/> by <paramref name="height"/> holds, its parts shown and set in its
    /// type; <paramref name="mark"/>: the room of the status mark in the card's corner.
    /// </summary>
    private (TileFit Fit, TilePlan? Plan) FitTile(double width, double height, double mark)
    {
        var read = _tileParts is null;
        var parts = _tileParts ??= ReadTile();
        var fit = TileForms.Fit(parts, width, height, mark);
        var plan = fit.Form.Shape == TileShape.Tile ? null : TileForms.Lay(fit.Now ? parts.Now : parts, fit.Form);
        if (read || fit.Form != _tileFit.Form)
        {
            DressTile(fit.Form, plan, parts);
        }

        _tileFit = fit;
        return (fit, plan);
    }

    /// <summary>[S-18681] Whether its kind's tile draws the number without its unit.</summary>
    private bool TileBare => _drawn?.Widest is { } widest && string.IsNullOrWhiteSpace(widest.Unit);

    /// <summary>Whether its tile holds its control's place (the value then stands under the name).</summary>
    private bool TileControlled => _drawn?.Shape.Controls > 0;

    /// <summary>[S-6026] Whether the tile's own shape draws its lead: a kind whose value needs the whole band states none there.</summary>
    private bool TileLeads => _drawnLead && _drawn is { Shape.Lead: true };

    private TypeStep TileStep => TileLayout.ValueStep(_drawn?.Widest, TileLeads, TileControlled);

    /// <summary>The parts' widths at scale 1, the value at its kind's widest (WR-15).</summary>
    private TileParts ReadTile()
    {
        var item = Item!;
        var end = _drawnBlock ? ShownEnd() : null;
        var button = end == _action;
        var reading = item.End is { Kind: ItemEndKind.Reading } && end is not null;
        var bare = TileBare;

        double Wide(string text, string unit, TypeStep step, bool line = true)
        {
            _tileProbe ??= new TextBlock { TextWrapping = TextWrapping.NoWrap };
            _tileProbe.FontFamily = _figure.FontFamily;
            Family.Step(_tileProbe, step);
            Family.Figures(_tileProbe);
            Runs(_tileProbe, text, unit, line);
            _tileProbe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            // One more than it asks: at a scale of no whole number a rounded box could cut its last letter.
            return text.Length > 0 || unit.Length > 0 ? Math.Ceiling(_tileProbe.DesiredSize.Width) + 1 : 0;
        }

        // A text end ("Local disk") is the item's value too, its second text after it.
        var shown = item.End is not { } value || end is null || button ? default
            : new ReadoutText(reading || value.Second.Length == 0 ? value.Value : value.Value + "  " + value.Second, bare ? string.Empty : value.Unit);
        var widest = _drawn?.Widest is { } stated && reading ? stated : shown;
        double Value(TypeStep step) => end is null || button ? 0
            : Math.Max(Wide(shown.Value ?? string.Empty, shown.Unit ?? string.Empty, step), Wide(widest.Value ?? string.Empty, widest.Unit ?? string.Empty, step));
        double Figure(string? text) => reading ? Wide(RowForms.Number(text), string.Empty, TileForms.Small) : 0;
        double Unit(string? text) => reading && text?.Trim() is { Length: > 0 } unit ? Wide(unit, string.Empty, TileForms.Small) : 0;

        var controls = _controls is { Shown.Count: > 0 } ? _controls : null;
        FrameworkElement? pressed = button ? _action : controls;
        pressed?.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var title = _drawnTitle ? Wide(_title.Text, string.Empty, item.Strong ? FamilyType.BodyStrong : FamilyType.Body, line: false) : 0;
        var subtitle = _drawnSubtitle && _subtitle.Text.Length > 0 ? Wide(_subtitle.Text, string.Empty, FamilyType.Caption, line: false) : 0;
        var arrow = _drawnArrow && reading ? ItemLayout.ArrowRoom : 0;

        // [S-20701] What the tile's own shape cuts: a value past its band, a name past its lines, a subtitle past the inset.
        var inner = TileLayout.Width - (2 * FamilySpace.Inset);
        var room = TileControlled ? inner : TileLayout.EndRoom(TileLayout.Width, TileLeads);
        var step = TileStep;
        var cut = Value(step) + arrow > room + 1 + LayoutMath.Tolerance || subtitle > inner + 1 || TitleCut(inner);

        var parts = new TileParts
        {
            Lead = !_drawnLead || item.Lead is null ? 0 : _lead.ShowsPicture ? TileLayout.LeadSide : TileLayout.LeadGlyph,
            TileLead = TileLeads,
            Value = Value(TileForms.Large),
            Text = Value(TileForms.Small),
            Figure = Math.Max(Figure(shown.Value), Figure(widest.Value)),
            Unit = Math.Max(Unit(shown.Unit), Unit(widest.Unit)),
            NowText = end is null || button ? 0 : Wide(shown.Value ?? string.Empty, shown.Unit ?? string.Empty, TileForms.Small),
            NowFigure = Figure(shown.Value),
            Title = title,
            Subtitle = subtitle,
            Bar = _drawnBar && _bar.Opacity > 0,
            Control = pressed is null ? 0 : Math.Ceiling(pressed.DesiredSize.Width),
            ControlHeight = pressed is null ? 0 : Math.Ceiling(pressed.DesiredSize.Height),
            ControlGlyph = pressed is null ? 0 : button ? _action.FontSize * ScaleFloor.Glyph / ScaleFloor.Text
                : controls!.Shown.Any(c => c.IsSwitch) ? pressed.DesiredSize.Height : FamilyShape.Icon,
            Arrow = arrow,
            TileText = step.FontSize,
            Cut = cut,
        };

        // Measured whole here, out of the panel's own pass, which measures it again in the room its form gives.
        pressed?.InvalidateMeasure();
        return parts;

        bool TitleCut(double inside)
        {
            if (title <= inside + 1)
            {
                return false;
            }

            if (_title.MaxLines < 2)
            {
                return true;
            }

            // Its own words wrapped as the title's: whole where two lines hold them and no word is wider than the tile.
            _tileProbe!.TextWrapping = TextWrapping.WrapWholeWords;
            Family.Step(_tileProbe, item.Strong ? FamilyType.BodyStrong : FamilyType.Body);
            Runs(_tileProbe, _title.Text, string.Empty, false);
            _tileProbe.Measure(new Size(inside, double.PositiveInfinity));
            var lines = _tileProbe.DesiredSize.Height / FamilyType.Body.LineHeight;
            _tileProbe.TextWrapping = TextWrapping.NoWrap;
            return lines > 2.5 || _title.Text.Split(' ').Any(word => Wide(word, string.Empty, FamilyType.Body, line: false) > inside + 1);
        }
    }

    /// <summary>Show the parts of <paramref name="form"/>, hide the rest, and set the ones shown in its type.</summary>
    private void DressTile(TileForm form, TilePlan? plan, TileParts parts)
    {
        var end = _drawnBlock ? ShownEndDrawn() : null;
        var button = end == _action;
        _lead.Visibility = If(plan is null ? _drawnLead && (TileLeads || Item!.Lead is null) : plan.Lead.Width > 0);
        _title.Visibility = If(plan is null || plan.Title.Width > 0);
        _subtitle.Visibility = If(plan is null ? _drawnSubtitle : plan.Subtitle.Width > 0);
        _bar.Visibility = If(plan is null ? _drawnBar : plan.Bar.Width > 0);
        _block.Visibility = If(_drawnBlock && (plan is null || (button ? plan.Control : plan.Value).Width > 0));
        _arrow.Visibility = If(_drawnArrow && TileForms.Arrow(form.Shows));
        if (_controls is not null)
        {
            _controls.Visibility = If(_controls.Shown.Count > 0 && (plan is null || plan.Control.Width > 0));
        }

        _tileLead.ScaleX = _tileLead.ScaleY = plan is { Lead.Width: > 0 } && parts.Lead > 0 ? plan.Lead.Width / parts.Lead : 1;
        _lead.RenderTransformOrigin = new Point(0.5, 0.5);
        _lead.RenderTransform = _tileLead;

        // The texts: from the tile's left, or centred under each other.
        var text = plan is { Centred: true } ? TextAlignment.Center : TextAlignment.Left;
        (_title.TextAlignment, _subtitle.TextAlignment) = (text, text);
        if (plan is null)
        {
            TitleLines(TileControlled);
        }
        else
        {
            _title.MaxLines = plan.TitleLines;
            _title.TextWrapping = plan.TitleLines > 1 ? TextWrapping.WrapWholeWords : TextWrapping.NoWrap;
        }

        // The value: at the band's end in the tile, from its box's start or its middle in the other shapes.
        var across = plan is null ? HorizontalAlignment.Right : plan.Centred ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        _line.HorizontalAlignment = plan is null ? HorizontalAlignment.Stretch : across;
        foreach (var part in new FrameworkElement[] { _figure, _ends, _action })
        {
            part.HorizontalAlignment = across;
        }

        _figure.TextAlignment = plan is null ? TextAlignment.Right : text;
        var step = plan is null ? TileStep : TileForms.ValueStep(form.Shape);
        Family.Step(_figure, step);
        foreach (var words in new[] { _end, _second })
        {
            Family.Step(words, plan is null ? FamilyType.Body : FamilyType.Regular(step));
        }

        if (Item!.End is { Kind: ItemEndKind.Reading } reading)
        {
            var figure = form.Shows == TileShows.Figure || TileForms.Split(parts, form.Shape);
            Runs(_figure, figure ? RowForms.Number(reading.Value) : reading.Value, figure ? string.Empty : reading.Unit, !figure && !TileBare);
            _figure.MaxLines = 1;
            if (TileForms.Split(parts, form.Shape) && !TileBare && reading.Unit.Trim() is { Length: > 0 } unit)
            {
                _figure.MaxLines = 2;
                _figure.Inlines.Add(new LineBreak());
                _figure.Inlines.Add(UnitRun(unit));
            }
        }
    }

    /// <summary>The end's part the item has, whatever a form hid.</summary>
    private FrameworkElement? ShownEndDrawn() => Item?.End switch
    {
        null => null,
        { Kind: ItemEndKind.Action } => _action,
        { Kind: ItemEndKind.Reading } => _figure,
        _ => _ends,
    };

    /// <summary>[S-18646] The title on two lines where the item has no subtitle (<see cref="TileLayout.TitleLines"/>), else one.</summary>
    private void TileTitle(bool control)
    {
        // [S-20700] Another item, or other parts of it: its form is read again.
        _tileParts = null;
        Children.OfType<TilePanel>().FirstOrDefault()?.InvalidateMeasure();
        TitleLines(control);
    }

    private void TitleLines(bool control)
    {
        // [S-18693] A tile with a control has its value under the title: the title keeps its one line.
        var lines = control ? 1 : TileLayout.TitleLines(_subtitle.Text.Length > 0);
        _title.MaxLines = lines;
        _title.TextWrapping = lines > 1 ? TextWrapping.WrapWholeWords : TextWrapping.NoWrap;
    }
}

/// <summary>
/// [S-18646] The tile's parts laid by <see cref="TileLayout.Slots"/>: the lead centred in its slot, the end's block right-aligned
/// in the head band and centred down it (no wider than the band left of the lead), the title and the subtitle across (a
/// two-line title over both their lines), the bar along the foot.
/// </summary>
internal sealed partial class TilePanel : Panel
{
    /// <summary>[S-18676] The status mark's room at the head band's end: the end stands that much further in (0: none).</summary>
    public double Mark
    {
        get => _mark;
        set
        {
            if (!_mark.Equals(value))
            {
                _mark = value;
                InvalidateArrange();
            }
        }
    }

    private double _mark;

    /// <summary>
    /// [S-18685] [S-20700] A single item's tile, drawn alone (WR-60): the form its card holds, from the card's size and the status
    /// mark's room; it is drawn as one at that form's scale. Null for a list's tile, whose cell is fixed.
    /// </summary>
    public Func<double, double, double, (TileFit Fit, TilePlan? Plan)>? Fitting
    {
        get => _fitting;
        set
        {
            if (value is null != _fitting is null)
            {
                _fitting = value;
                InvalidateMeasure();
            }
        }
    }

    private Func<double, double, double, (TileFit Fit, TilePlan? Plan)>? _fitting;
    private TileFit _fit = new(default, 1);

    /// <summary>[S-20700] Where the parts stand in a form of another shape than the tile's own; null in the tile's.</summary>
    private TilePlan? _plan;

    /// <summary>[S-20702] The status mark's room in the card's corner, which a form of another shape makes way for.</summary>
    public double MarkRoom
    {
        get => _markRoom;
        set
        {
            if (!_markRoom.Equals(value))
            {
                _markRoom = value;
                InvalidateMeasure();
            }
        }
    }

    private double _markRoom;

    /// <summary>[S-20702] Whether it stands in the tile's own shape, whose head band places the mark.</summary>
    public bool OwnShape => _plan is null;

    /// <summary>[S-20702] The part the status mark stands before; null where it keeps the card's corner.</summary>
    public FrameworkElement? Marked => _plan is null || !_fit.Marked ? null
        : _fit.Form.Shape is TileShape.Side or TileShape.Line && _plan.Lead.Width > 0 ? (FrameworkElement)Children[0]
        : _plan.Title.Width > 0 && _fit.Form.Shape == TileShape.Line ? (FrameworkElement)Children[2]
        : _plan.Value.Width > 0 ? (FrameworkElement)Children[1] : (FrameworkElement)Children[0];

    private double _scale = 1;
    private double _laidWidth = TileLayout.Width;
    private readonly Microsoft.UI.Xaml.Media.CompositeTransform _transform = new();

    public TilePanel() => RenderTransform = _transform;

    /// <summary>
    /// [S-19847] Where a mark of <paramref name="room"/> (card DIPs) stands in the head band and whether the lead stays
    /// (<see cref="TileLayout.MarkPlace"/>), from the end's width as laid beside the lead.
    /// </summary>
    public TileMarkPlace Place(double room)
        => Children.Count < 5 ? new TileMarkPlace(Leads, Corner: false)
            : Controls ? new TileMarkPlace(Leads, Corner: room > 0 && Children[1].DesiredSize.Width <= EndRoom(_laidWidth) - (room / _scale))
            : TileLayout.MarkPlace(_laidWidth, Children[1].DesiredSize.Width, room / _scale, Leads);

    /// <summary>Whether the tile draws a lead (its item has one).</summary>
    public bool Leads => Children.Count >= 5 && Children[0].Visibility == Visibility.Visible;

    /// <summary>[S-19847] Whether the lead gives way to the mark: not drawn, its room the end's.</summary>
    public bool LeadGives
    {
        get => _leadGives;
        set
        {
            if (value != _leadGives)
            {
                _leadGives = value;
                InvalidateMeasure();
            }
        }
    }

    private bool _leadGives;

    /// <summary>[S-18685] The box the parts are laid in and the scale they are drawn at, for a box of <paramref name="size"/>.</summary>
    private (double Width, double Height, double Scale) Laid(Size size)
    {
        var width = double.IsFinite(size.Width) ? size.Width : TileLayout.Width;
        var height = double.IsFinite(size.Height) ? size.Height : TileLayout.Natural;
        // WR-90: the tile's own box, scaled as one and centred in the card (TileLayout.Centred).
        return _fitting is null ? (width, height, 1) : (TileLayout.Width, TileLayout.Natural, _fit.Scale);
    }

    /// <summary>[S-20700] The parts of another shape than the tile's own, each with its box; the end's button in the control's.</summary>
    private IEnumerable<(UIElement Part, TileBox Box)> Placed(TilePlan plan)
    {
        yield return (Children[0], plan.Lead);
        yield return (Children[1], plan.Value.Width > 0 || Controls ? plan.Value : plan.Control);
        yield return (Children[2], plan.Title);
        yield return (Children[3], plan.Subtitle);
        yield return (Children[4], plan.Bar);
        if (Controls)
        {
            yield return (Children[5], plan.Control);
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (_fitting is not null && Children.Count >= 5)
        {
            var card = (Width: double.IsFinite(availableSize.Width) ? availableSize.Width : TileLayout.Width, Height: double.IsFinite(availableSize.Height) ? availableSize.Height : TileLayout.Natural);
            (_fit, _plan) = _fitting(card.Width, card.Height, _markRoom);
            if (_plan is { } plan)
            {
                foreach (var (part, box) in Placed(plan))
                {
                    part.Measure(part == Children[0] ? new Size(TileLayout.LeadSide, TileLayout.LeadSide) : new Size(box.Width, box.Height));
                }

                return new Size(card.Width, card.Height);
            }
        }

        var (width, height, _) = Laid(availableSize);
        var outer = new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : width, double.IsFinite(availableSize.Height) ? availableSize.Height : height);
        var slots = TileLayout.Slots(width, height);
        if (Children.Count < 5)
        {
            return outer;
        }

        if (Controls)
        {
            Children[5].Measure(new Size(EndRoom(width), slots.Band.Height));
        }

        Children[0].Measure(new Size(slots.Lead.Width, slots.Lead.Height));
        Children[1].Measure(Controls ? new Size(slots.Value.Width, slots.Value.Height) : new Size(EndRoom(width), slots.Band.Height));
        var title = TitleBox(slots);
        Children[2].Measure(new Size(title.Width, title.Height));
        Children[3].Measure(new Size(slots.Subtitle.Width, slots.Subtitle.Height));
        Children[4].Measure(new Size(slots.Bar.Width, slots.Bar.Height));
        return outer;
    }

    /// <summary>[S-20700] The block of another shape than the tile's own, drawn as one in the middle of the card (of what the mark leaves of it).</summary>
    private Size ArrangePlan(TilePlan plan, Size card)
    {
        var scale = _fit.Scale;
        (_transform.ScaleX, _transform.ScaleY) = (scale, scale);
        _transform.TranslateX = _fit.Shift + ((card.Width - _fit.Shift - (plan.Width * scale)) / 2);
        _transform.TranslateY = (card.Height - (plan.Height * scale)) / 2;
        Children[0].Opacity = 1;
        foreach (var (part, box) in Placed(plan))
        {
            if (part == Children[0] && box.Width > 0)
            {
                // The slot round the glyph's place: its own transform draws it at the form's size.
                const double side = TileLayout.LeadSide;
                part.Arrange(new Rect(box.X + ((box.Width - side) / 2), box.Y + ((box.Height - side) / 2), side, side));
                continue;
            }

            part.Arrange(Rect(box));
        }

        return card;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_plan is { } plan && Children.Count >= 5)
        {
            return ArrangePlan(plan, finalSize);
        }

        var (width, height, scale) = Laid(finalSize);
        (_scale, _laidWidth) = (scale, width);

        // [S-18685] Drawn scale times larger from the inset's corner: the inset stays the family's; the whole face
        // centred in the card where the card is wider or taller than its shape (WR-90, WR-88).
        var shift = Themia.Sdk.Kit.FamilySpace.Inset * (1 - scale);
        var (x, y) = _fitting is not null ? TileLayout.Centred(finalSize.Width, finalSize.Height, scale) : (0, 0);
        (_transform.ScaleX, _transform.ScaleY, _transform.TranslateX, _transform.TranslateY) = (scale, scale, shift + x, shift + y);
        if (Children.Count < 5)
        {
            return finalSize;
        }

        var mark = _mark / scale;
        var slots = TileLayout.Slots(width, height);
        var (lead, end, title, subtitle, bar) = (Children[0], Children[1], Children[2], Children[3], Children[4]);
        // [S-19847] A lead that gives way to the mark is not drawn.
        lead.Opacity = _leadGives ? 0 : 1;
        var leadSize = lead.DesiredSize;
        lead.Arrange(new Rect(slots.Lead.X + ((slots.Lead.Width - leadSize.Width) / 2), slots.Lead.Y + ((slots.Lead.Height - leadSize.Height) / 2), leadSize.Width, leadSize.Height));
        if (Controls)
        {
            // [S-18693] WR-68: the one control at the top right, where the end stood; the value on the texts' second line, from
            // the inset's start, in the subtitle's place.
            var control = Children[5];
            var controlWidth = Math.Min(control.DesiredSize.Width, EndRoom(width));
            var controlHeight = Math.Min(control.DesiredSize.Height, slots.Band.Height);
            control.Arrange(new Rect(slots.Band.X + slots.Band.Width - controlWidth, slots.Band.Y + ((slots.Band.Height - controlHeight) / 2), controlWidth, controlHeight));
            var valueWidth = Math.Min(end.DesiredSize.Width, slots.Value.Width);
            var valueHeight = Math.Min(end.DesiredSize.Height, slots.Value.Height);
            end.Arrange(new Rect(slots.Value.X, slots.Value.Y + ((slots.Value.Height - valueHeight) / 2), valueWidth, valueHeight));
            title.Arrange(Rect(slots.Title));
            subtitle.Arrange(new Rect(slots.Subtitle.X, slots.Subtitle.Y, 0, 0));
            bar.Arrange(Rect(slots.Bar));
            return finalSize;
        }

        var endWidth = Math.Max(0, Math.Min(end.DesiredSize.Width, EndRoom(width) - mark));
        var endHeight = Math.Min(end.DesiredSize.Height, slots.Band.Height);
        end.Arrange(new Rect(slots.Band.X + slots.Band.Width - mark - endWidth, slots.Band.Y + ((slots.Band.Height - endHeight) / 2), endWidth, endHeight));
        title.Arrange(Rect(TitleBox(slots)));
        subtitle.Arrange(Rect(slots.Subtitle));
        bar.Arrange(Rect(slots.Bar));
        return finalSize;
    }

    /// <summary>The title's box: its line, or the texts' whole room where it takes two lines.</summary>
    private TileBox TitleBox(TileSlots slots) => !Controls && Children[2] is TextBlock { MaxLines: > 1 } ? slots.Texts : slots.Title;

    /// <summary>The head band's room for the end: right of the lead (and its gap) where a lead is drawn ([S-19847]: and kept).</summary>
    private double EndRoom(double width) => TileLayout.EndRoom(width, Leads && !_leadGives);

    private static Rect Rect(TileBox box) => new(box.X, box.Y, box.Width, box.Height);

    /// <summary>[S-18693] Whether the tile has a control (its sixth part), at its top right (WR-68).</summary>
    private bool Controls => Children.Count > 5;
}
